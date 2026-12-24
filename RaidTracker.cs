using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BepInEx.Unity.IL2CPP.Configuration;
using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.UI;
using SPTushonka.Reflection.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BossNotifier;

internal class TrackedBoss
{
    public Player Player;
    public string Name;
    public bool Dead;
    public Vector3 LastPosition;

    /// <summary>Where it stands, or where its body lies. Keeps the last known spot if the game removes the body.</summary>
    public Vector3 Position
    {
        get
        {
            if (Player == null) return LastPosition;
            var body = Dead && Player.Corpse != null ? Player.Corpse.TrackableTransform : null;
            return LastPosition = body != null ? body.position : Player.Position;
        }
    }
}

/// <summary>Follows the current raid: which bosses are due, which are here, and which have died.</summary>
internal static class RaidTracker
{
    private const float PollSeconds = 0.5f;
    private const float NotifyDelaySeconds = 2f;

    // Announced together as "X have ..."
    private static readonly HashSet<string> Plural = new() { "Goons", "Cultists", "Blood Hounds", "Crazy Scavs", "Rogues" };
    private static readonly HashSet<string> Goons = new() { "Knight", "Big Pipe", "Birdeye" };

    private static LocalGame _raid;
    private static float _nextPoll;
    private static float _notifyAt = -1f;
    private static int _intelLevel;

    private static readonly Dictionary<string, string> BossesInRaid = new();  // name -> location, "" if unknown
    private static readonly HashSet<string> Spawned = new();
    private static readonly Dictionary<string, int> Seen = new();
    private static readonly Dictionary<string, int> Dead = new();
    private static readonly HashSet<string> Announced = new();
    private static readonly HashSet<string> CheckedPlayers = new();
    private static readonly Dictionary<string, TrackedBoss> Alive = new();     // by profile id

    private static readonly List<TrackedBoss> Bodies = new();

    public static bool MarkersVisible { get; private set; } = true;
    public static GameWorld World { get; private set; }
    public static IEnumerable<TrackedBoss> Bosses => Plugin.ShowDeadBosses.Value ? Alive.Values.Concat(Bodies) : Alive.Values;
    public static bool HasBosses => Alive.Count > 0 || Bodies.Count > 0;

    public static void Update()
    {
        var now = Time.unscaledTime;
        if (now >= _nextPoll)
        {
            _nextPoll = now + PollSeconds;
            Poll(now);
        }

        if (_raid == null) return;

        if (_notifyAt >= 0f && now >= _notifyAt)
        {
            _notifyAt = -1f;
            if (Plugin.ShowOnRaidStart.Value) ShowBosses();
        }

        if (IsPressed(Plugin.ShowBossesKey.Value))
        {
            Plugin.Logger.LogInfo("[diag] Show-bosses key pressed");
            ShowBosses();
        }

        if (IsPressed(Plugin.ToggleMarkersKey.Value))
        {
            MarkersVisible = !MarkersVisible;
            Plugin.Logger.LogInfo($"[diag] Markers toggled {(MarkersVisible ? "on" : "off")}");
            Notify($"Boss Markers: {(MarkersVisible ? "ON" : "OFF")}", ENotificationDurationType.Default);
        }
    }

    private static void Poll(float now)
    {
        var raid = CurrentRaid(out var world);
        if (raid == null)
        {
            if (_raid != null) EndRaid();
            return;
        }

        if (_raid == null || _raid.Pointer != raid.Pointer)
        {
            if (_raid != null) EndRaid();
            StartRaid(raid, world, now);
        }

        World = world;
        ScanPlayers(world);
    }

    /// <summary>Null unless a raid is under way. Every solo raid is a LocalGame; the hideout is not.</summary>
    private static LocalGame CurrentRaid(out GameWorld world)
    {
        world = null;
        if (!Singleton<AbstractGame>.Instantiated || !Singleton<GameWorld>.Instantiated) return null;

        var game = Singleton<AbstractGame>.Instance;
        if (game == null || game.Status != GameStatus.Started) return null;

        world = Singleton<GameWorld>.Instance;
        if (world == null || world.MainPlayer == null) return null;
        return game.TryCast<LocalGame>();
    }

    private static void StartRaid(LocalGame raid, GameWorld world, float now)
    {
        _raid = raid;
        _notifyAt = now + NotifyDelaySeconds;
        MarkersVisible = Plugin.EnableMarkers.Value;
        _intelLevel = ReadIntelLevel();
        Plugin.Logger.LogInfo($"[diag] Raid started on {world.LocationId}, Intel Center level {_intelLevel}");

        try { ReadPlannedBosses(raid); }
        catch (Exception ex) { Plugin.LogErrorOnce("reading the boss list", ex); }
    }

    private static void EndRaid()
    {
        Plugin.Logger.LogInfo("[diag] Raid ended");
        _raid = null;
        World = null;
        _notifyAt = -1f;
        BossesInRaid.Clear();
        Spawned.Clear();
        Seen.Clear();
        Dead.Clear();
        Announced.Clear();
        CheckedPlayers.Clear();
        Alive.Clear();
        Bodies.Clear();
        Markers.ResetLog();
    }

    /// <summary>The game rolls each boss's spawn chance while the raid loads. ShallSpawn is the result.</summary>
    private static void ReadPlannedBosses(LocalGame raid)
    {
        var waves = raid.BossSpawnScenario?.BossSpawnWaves;
        if (waves == null)
        {
            Plugin.Logger.LogWarning("[diag] The raid has no boss list");
            return;
        }

        var known = 0;
        for (var i = 0; i < waves.Length; i++)
        {
            var wave = waves[i];
            if (wave == null || !Names.Bosses.TryGetValue(wave.BossType, out var name)) continue;
            known++;

            // These wait for something to happen in the raid, so they may never come. They are announced
            // once they appear. Partisan works this way too, but the original always listed him.
            var triggered = !string.IsNullOrEmpty(wave.TriggerName) && wave.BossType != WildSpawnType.bossPartisan;
            var listed = wave.ShallSpawn && !triggered;
            Plugin.Logger.LogInfo($"[diag] Boss entry {name}: chance {wave.BossChance:0}%, spawns {wave.ShallSpawn}, zone '{wave.BornZone}' of '{wave.BossZone}', time {wave.Time:0}, trigger '{wave.TriggerName}' -> {(listed ? "listed" : "not listed")}");
            if (listed) AddBoss(name, ZoneNames(wave.BornZone));
        }

        Plugin.Logger.LogInfo($"[diag] Boss list read: {waves.Length} entries, {known} for known bosses");
    }

    private static void AddBoss(string name, string location)
    {
        if (!BossesInRaid.TryGetValue(name, out var current) || current == "")
            BossesInRaid[name] = location;
        else if (location != "" && !current.Contains(location))
            BossesInRaid[name] = current + ", " + location;
    }

    private static void ScanPlayers(GameWorld world)
    {
        var players = world.AllAlivePlayersList;
        if (players == null) return;

        var present = new HashSet<string>();
        for (var i = 0; i < players.Count; i++)
        {
            var player = players[i];
            if (player == null || player.IsYourPlayer) continue;

            var id = player.ProfileId;
            if (id == null) continue;

            if (CheckedPlayers.Contains(id))
            {
                if (Alive.ContainsKey(id) && player.HealthController is { IsAlive: true }) present.Add(id);
                continue;
            }

            // Not ready yet: look again on the next poll.
            var settings = player.Profile?.Info?.Settings;
            if (settings == null) continue;

            CheckedPlayers.Add(id);
            if (!Names.Bosses.TryGetValue(settings.Role, out var name)) continue;

            Alive[id] = new TrackedBoss { Player = player, Name = name };
            present.Add(id);
            OnBossSpawned(name, player, settings.Role);
        }

        foreach (var id in Alive.Keys.Where(id => !present.Contains(id)).ToList())
        {
            var boss = Alive[id];
            var name = boss.Name;
            Alive.Remove(id);

            // Only real deaths leave a body; a boss the game removed has nothing to mark.
            var died = boss.Player != null && boss.Player.HealthController is { IsAlive: false };
            if (died)
            {
                boss.Dead = true;
                Bodies.Add(boss);
            }
            Dead[name] = Dead.GetValueOrDefault(name) + 1;
            Plugin.Logger.LogInfo($"[diag] Boss {(died ? "died, body marked" : "despawned")}: {name}");
        }
    }

    private static void OnBossSpawned(string name, Player player, WildSpawnType role)
    {
        var p = player.Position;
        Plugin.Logger.LogInfo($"[diag] Boss spawned: {name} ({role}) at {p.x:0}, {p.y:0}, {p.z:0}");

        Spawned.Add(name);
        Seen[name] = Seen.GetValueOrDefault(name) + 1;
        if (!BossesInRaid.ContainsKey(name)) BossesInRaid[name] = "";

        var group = Goons.Contains(name) ? "Goons" : name;
        if (Announced.Add(group) && _intelLevel >= Plugin.IntelDetectedLevel.Value)
            Notify($"{group} {Have(group)} been detected in your vicinity.", ENotificationDurationType.Long);
    }

    private static void ShowBosses()
    {
        if (_intelLevel < Plugin.IntelLevel.Value) return;

        var messages = BuildMessages();
        if (messages.Count == 0) messages.Add("No Bosses Located");
        foreach (var message in messages) Notify(message, ENotificationDurationType.Long);
    }

    private static List<string> BuildMessages()
    {
        var messages = new List<string>();
        var isDay = IsDay();
        var goonsAdded = false;

        foreach (var (boss, location) in BossesInRaid)
        {
            if (isDay && boss == "Cultists") continue;

            var name = boss;
            bool detected, dead;
            if (Goons.Contains(boss))
            {
                if (goonsAdded) continue;
                goonsAdded = true;
                name = "Goons";
                detected = Goons.Any(Spawned.Contains);
                dead = Goons.All(AllDead);
            }
            else
            {
                detected = Spawned.Contains(boss);
                dead = AllDead(boss);
            }

            if (dead)
            {
                messages.Add($"{name} {Have(name)} been eliminated. ☠");
                continue;
            }

            var where = location != "" && _intelLevel >= Plugin.IntelLocationLevel.Value ? $" near {location}" : "";
            var tick = detected && _intelLevel >= Plugin.IntelDetectedLevel.Value ? " ✓" : "";
            messages.Add($"{name} {Have(name)} been located{where}.{tick}");
        }

        return messages;
    }

    private static string Have(string name) => Plural.Contains(name) ? "have" : "has";

    private static bool AllDead(string name) =>
        Seen.TryGetValue(name, out var seen) && Dead.GetValueOrDefault(name) >= seen;

    private static void Notify(string message, ENotificationDurationType duration)
    {
        try
        {
            NotificationManager.DisplayMessageNotification(message, duration);
            Plugin.Logger.LogInfo($"[diag] Notified: {message}");
        }
        catch (Exception ex)
        {
            Plugin.LogErrorOnce("showing a notification", ex);
        }
    }

    private static bool IsDay()
    {
        var time = World?.GameDateTime;
        if (time == null) return false;
        var hour = time.Calculate().Hour;
        return hour >= 7 && hour < 22;
    }

    private static int ReadIntelLevel()
    {
        try
        {
            var session = ClientAppUtils.GetMainApp()?.GetClientBackEndSession();
            var areas = session?.Profile?.Hideout?.Areas;
            for (var i = 0; areas != null && i < areas.Length; i++)
                if (areas[i].AreaType == EAreaType.IntelligenceCenter) return areas[i].Level;
        }
        catch (Exception ex)
        {
            Plugin.LogErrorOnce("reading the Intel Center level", ex);
        }

        return 0;
    }

    private static bool IsPressed(KeyboardShortcut key)
    {
        if (key.MainKey == KeyCode.None || !Input.GetKeyDown(key.MainKey)) return false;
        return key.Modifiers.All(m => Input.GetKey(m)) && !IsTyping();
    }

    /// <summary>The keys are ordinary letters, so ignore them in the console and in text boxes.</summary>
    private static bool IsTyping()
    {
        if (MonoBehaviourSingleton<PreloaderUI>.Instantiated)
        {
            var console = MonoBehaviourSingleton<PreloaderUI>.Instance.Console;
            if (console != null && console.IsConsoleVisible) return true;
        }

        var events = EventSystem.current;
        var selected = events == null ? null : events.currentSelectedGameObject;
        var field = selected == null ? null : selected.GetComponent<TMP_InputField>();
        return field != null && field.isFocused;
    }

    /// <summary>BornZone may be one zone or, if the game has not picked yet, several.</summary>
    private static string ZoneNames(string zones) =>
        string.Join(" or ", (zones ?? "").Split(',').Select(z => ZoneName(z.Trim())).Where(z => z != "").Distinct());

    private static string ZoneName(string zone)
    {
        if (Names.Zones.TryGetValue(zone, out var name)) return name;

        // Unknown zone: make its id readable.
        var text = zone.Replace("Bot", "").Replace("Zone", "");
        var result = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (i > 0 && i < text.Length - 1 && char.IsUpper(text[i]) && !char.IsUpper(text[i + 1]) && !char.IsDigit(text[i + 1]))
                result.Append(' ');
            result.Append(text[i]);
        }

        return result.ToString().Replace("_", " ").Trim();
    }
}
