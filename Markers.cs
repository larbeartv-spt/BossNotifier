using System;
using EFT.CameraControl;
using UnityEngine;

namespace BossNotifier;

/// <summary>Draws a marker over each living boss, sized like the original's 3D text.</summary>
internal static class Markers
{
    private const float HeadHeight = 2.2f;
    private const int WallLayers = (1 << 12) | (1 << 11) | (1 << 16);

    private static GUIStyle _style;
    private static bool _logged;
    private static Color _color;

    private const float BodyHeight = 0.8f;
    private const float LootDistance = 3f;   // a body this close doesn't need a marker over it
    private const float ScopeRadius = 0.4f;  // of the screen's height, around the middle
    private static readonly Color DeadColor = new() { r = 0.75f, g = 0.75f, b = 0.75f, a = 1f };

    public static void ResetLog() => _logged = false;

    public static void Draw()
    {
        if (!RaidTracker.HasBosses || !RaidTracker.MarkersVisible || !Plugin.EnableMarkers.Value) return;
        if (Event.current.type != EventType.Repaint) return;

        var world = RaidTracker.World;
        var me = world == null ? null : world.MainPlayer;
        if (me == null || me.IsInventoryOpened) return;

        var camera = GameCamera();
        if (camera == null) return;

        _style ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            clipping = TextClipping.Overflow,
        };

        var eye = camera.transform.position;
        float screenWidth = Screen.width, screenHeight = Screen.height;
        // With upscaling the camera can render at a lower resolution than the screen.
        float scaleX = screenWidth / camera.pixelWidth, scaleY = screenHeight / camera.pixelHeight;
        var focal = screenHeight / 2f / (float)Math.Tan(camera.fieldOfView * Math.PI / 360.0);

        var scoped = Plugin.HideInScope.Value && IsScoped(me);

        foreach (var boss in RaidTracker.Bosses)
        {
            if (boss.Player == null && !boss.Dead) continue;

            var feet = boss.Position;
            float dx = feet.x - eye.x, dy = feet.y - eye.y, dz = feet.z - eye.z;
            var distance = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
            if (distance > Plugin.VisibilityDistance.Value) continue;
            if (boss.Dead && distance < LootDistance) continue;
            if (!Plugin.ShowThroughWalls.Value && IsHidden(eye, feet, distance)) continue;

            var head = new Vector3 { x = feet.x, y = feet.y + (boss.Dead ? BodyHeight : HeadHeight), z = feet.z };
            var point = camera.WorldToScreenPoint(head);
            if (point.z <= 0f) continue;  // behind the player

            float offX = point.x * scaleX - screenWidth / 2f, offY = point.y * scaleY - screenHeight / 2f;
            var scopeRadius = screenHeight * ScopeRadius;
            if (scoped && offX * offX + offY * offY < scopeRadius * scopeRadius) continue;

            var scale = Math.Clamp(Plugin.BaseScale.Value * (1f + distance / 50f), Plugin.BaseScale.Value, Math.Max(Plugin.BaseScale.Value, Plugin.MaxScale.Value));
            var pixels = 0.1f * scale * focal / Math.Max(point.z, 1f);  // TextMesh: 10 font units to the metre
            var symbolSize = FontSize(Plugin.MarkerSize.Value * pixels);
            var textSize = FontSize(48f * pixels);

            var x = point.x * scaleX;
            var y = screenHeight - point.y * scaleY;
            var symbolHeight = symbolSize * 1.2f;
            _color = boss.Dead ? DeadColor : Plugin.MarkerColor.Value;
            Text(boss.Dead ? "☠" : Plugin.MarkerCharacter.Value, x, y - symbolHeight / 2f, symbolSize, symbolHeight);

            var line = textSize * 1.3f;
            var top = y - symbolHeight;
            if (Plugin.ShowDistance.Value) Text($"{distance:0}m", x, top -= line / 2f, textSize, line);
            if (Plugin.ShowBossName.Value) Text(boss.Name, x, top - (Plugin.ShowDistance.Value ? line : line / 2f), textSize, line);

            if (!_logged)
            {
                _logged = true;
                Plugin.Logger.LogInfo($"[diag] First marker drawn: {boss.Name} at {distance:0} m, screen {x:0},{y:0} of {screenWidth:0}x{screenHeight:0}, camera '{camera.name}' {camera.pixelWidth}x{camera.pixelHeight}");
            }
        }
    }

    /// <summary>Looking through a lens with its own zoomed picture; red dots and iron sights don't count.</summary>
    private static bool IsScoped(EFT.Player me)
    {
        var weapon = me.ProceduralWeaponAnimation;
        return weapon != null && weapon.IsAiming && weapon.CurrentScope is { IsOptic: true };
    }

    private static Camera GameCamera()
    {
        var manager = CameraManager.Exist ? CameraManager.Instance : null;
        var camera = manager?.Camera;
        return camera != null ? camera : Camera.main;
    }

    private static int FontSize(float pixels) => (int)Math.Clamp(pixels, 14f, 90f);

    private static bool IsHidden(Vector3 eye, Vector3 feet, float distance)
    {
        var direction = new Vector3 { x = feet.x - eye.x, y = feet.y + 1.5f - eye.y, z = feet.z - eye.z };
        return Physics.Raycast(eye, direction, out var hit, distance, WallLayers) && hit.distance < distance - 1f;
    }

    /// <summary>Text centered on a point, with a dark shadow so it reads against anything.</summary>
    private static void Text(string text, float x, float y, int size, float height)
    {
        _style.fontSize = size;
        _style.normal.textColor = new Color { r = 0f, g = 0f, b = 0f, a = 0.8f };
        GUI.Label(new Rect(x - 199f, y - height / 2f + 1f, 400f, height), text, _style);
        _style.normal.textColor = _color;
        GUI.Label(new Rect(x - 200f, y - height / 2f, 400f, height), text, _style);
    }
}
