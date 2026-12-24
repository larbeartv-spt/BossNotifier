//
// BossNotifier, unofficial port to SPT 5.0 (IL2CPP). MIT, see LICENSE.txt.
// Original: https://github.com/Mattexe21/BossNotifier
//
// The 4.1 mod patched BossLocationSpawn.Init, BotBoss's constructor and GameWorld.OnGameStarted.
// This port patches nothing: it reads the same data from the running raid twice a second, so there
// is no hook that can silently fail to run. Left out: Fika (co-op) support and custom_bosses.json,
// which named bosses from three add-on mods. Markers are drawn as screen text instead of 3D text.
//

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace BossNotifier;

[BepInPlugin("Mattexe.BossNotifier", "BossNotifier", "1.2.1-spt5.3")]
public class Plugin : BasePlugin
{
    internal static ManualLogSource Logger;

    internal static ConfigEntry<KeyboardShortcut> ShowBossesKey;
    internal static ConfigEntry<bool> ShowOnRaidStart;
    internal static ConfigEntry<int> IntelLevel;
    internal static ConfigEntry<int> IntelLocationLevel;
    internal static ConfigEntry<int> IntelDetectedLevel;
    internal static ConfigEntry<bool> EnableMarkers;
    internal static ConfigEntry<KeyboardShortcut> ToggleMarkersKey;
    internal static ConfigEntry<bool> ShowThroughWalls;
    internal static ConfigEntry<string> MarkerCharacter;
    internal static ConfigEntry<bool> ShowBossName;
    internal static ConfigEntry<bool> ShowDistance;
    internal static ConfigEntry<int> MarkerSize;
    internal static ConfigEntry<float> BaseScale;
    internal static ConfigEntry<float> MaxScale;
    internal static ConfigEntry<int> VisibilityDistance;
    internal static ConfigEntry<Color> MarkerColor;
    internal static ConfigEntry<bool> ShowDeadBosses;
    internal static ConfigEntry<bool> HideInScope;

    public override void Load()
    {
        Logger = Log;
        RegisterConfigTypes();

        // Names and defaults match the 4.1 mod, so its settings file carries over.
        const string general = "1. General";
        ShowBossesKey = Config.Bind(general, "Keyboard Shortcut", new KeyboardShortcut(KeyCode.O), "Key to show boss notifications.");
        ShowOnRaidStart = Config.Bind(general, "Show Bosses on Raid Start", true, "Show boss notifications on raid start.");

        const string intel = "2. Intel Center Unlocks (4 means Disabled)";
        var levels = new AcceptableValueRange<int>(0, 4);
        IntelLevel = Config.Bind(intel, "1. Intel Center Level Requirement", 0, new ConfigDescription("Level to unlock plain notifications at.", levels));
        IntelLocationLevel = Config.Bind(intel, "2. Intel Center Location Level Requirement", 0, new ConfigDescription("Unlocks showing boss spawn location in notification.", levels));
        IntelDetectedLevel = Config.Bind(intel, "3. Intel Center Detection Requirement", 0, new ConfigDescription("Unlocks showing boss detected notification.", levels));

        const string markers = "3. Boss Markers";
        EnableMarkers = Config.Bind(markers, "1. Enable Markers", true, "Show markers above boss heads.");
        ToggleMarkersKey = Config.Bind(markers, "2. Toggle Markers Key", new KeyboardShortcut(KeyCode.P), "Key to toggle marker visibility.");
        ShowThroughWalls = Config.Bind(markers, "3. Show Through Walls", true, "If enabled, markers are visible through walls. If disabled, markers only show when you have line of sight to the boss.");
        MarkerCharacter = Config.Bind(markers, "4. Marker Character", "▼", new ConfigDescription("Character to display as marker.",
            new AcceptableValueList<string>("▼", "▽", "↓", "●", "◆", "★", "☠", "◉", "▲")));
        ShowBossName = Config.Bind(markers, "5. Show Boss Name", true, "Show boss name on marker.");
        ShowDistance = Config.Bind(markers, "6. Show Distance", true, "Show distance to boss on marker.");
        MarkerSize = Config.Bind(markers, "7. Marker Size", 64, new ConfigDescription("Font size of the marker.", new AcceptableValueRange<int>(32, 128)));
        BaseScale = Config.Bind(markers, "8. Base Scale", 0.04f, new ConfigDescription("Base scale of markers.", new AcceptableValueRange<float>(0.01f, 0.2f)));
        MaxScale = Config.Bind(markers, "9. Max Scale", 0.3f, new ConfigDescription("Maximum scale at far distances.", new AcceptableValueRange<float>(0.1f, 1f)));
        VisibilityDistance = Config.Bind(markers, "10. Visibility Distance", 200, new ConfigDescription("Maximum distance (meters) to show markers.", new AcceptableValueRange<int>(50, 500)));
        MarkerColor = Config.Bind(markers, "11. Marker Color", new Color { r = 1f, g = 0f, b = 0f, a = 1f }, "Color of boss markers (red by default).");
        ShowDeadBosses = Config.Bind(markers, "12. Show Dead Bosses", true, "Keep a grey marker on a boss's body, so you can find it to loot.");
        HideInScope = Config.Bind(markers, "13. Hide In Scope", true, "While looking through a magnified scope, hide markers that would cover the scope's view.");

        ClassInjector.RegisterTypeInIl2Cpp<BossNotifierBehaviour>();
        AddComponent<BossNotifierBehaviour>();
        Logger.LogInfo($"[diag] Loaded. Keys: bosses {ShowBossesKey.Value}, markers {ToggleMarkersKey.Value}. Markers {(EnableMarkers.Value ? "on" : "off")}, up to {VisibilityDistance.Value} m");
    }

    /// <summary>BepInEx 6 can't store Unity's types by itself.</summary>
    private static void RegisterConfigTypes()
    {
        // Its static constructor registers the KeyboardShortcut converter.
        RuntimeHelpers.RunClassConstructor(typeof(KeyboardShortcut).TypeHandle);

        if (TomlTypeConverter.CanConvert(typeof(Color))) return;
        TomlTypeConverter.AddConverter(typeof(Color), new TypeConverter
        {
            ConvertToString = (value, _) =>
            {
                var c = (Color)value;
                return $"{ToByte(c.r):X2}{ToByte(c.g):X2}{ToByte(c.b):X2}{ToByte(c.a):X2}";
            },
            ConvertToObject = (text, _) =>
            {
                var hex = text.Trim().TrimStart('#').PadRight(8, 'F');
                float Part(int i) => Convert.ToByte(hex.Substring(i * 2, 2), 16) / 255f;
                return new Color { r = Part(0), g = Part(1), b = Part(2), a = Part(3) };
            },
        });
    }

    private static int ToByte(float value) => (int)Math.Round(Math.Clamp(value, 0f, 1f) * 255f);

    private static readonly HashSet<string> LoggedErrors = new();

    /// <summary>Logs only the first error in each place: these run every frame.</summary>
    internal static void LogErrorOnce(string where, Exception ex)
    {
        if (LoggedErrors.Add(where)) Logger.LogError($"[diag] ERROR in {where} (repeats are not logged): {ex}");
    }
}

/// <summary>Lets Unity drive the mod. Nothing may throw out of these: native code calls them.</summary>
public class BossNotifierBehaviour(IntPtr pointer) : MonoBehaviour(pointer)
{
    public void Update()
    {
        try { RaidTracker.Update(); }
        catch (Exception ex) { Plugin.LogErrorOnce("update", ex); }
    }

    public void OnGUI()
    {
        try { Markers.Draw(); }
        catch (Exception ex) { Plugin.LogErrorOnce("drawing markers", ex); }
    }
}
