#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

// Explicit, read-only geometry report. Never scan the scene in the background.
internal static class DLWHudLayoutProbe
{
    [MenuItem("Tools/DLW/Report HUD geometry")]
    private static void Report()
    {
        if (!EditorApplication.isPlaying) return;
        var report = new StringBuilder();
        report.AppendLine($"Screen={Screen.width}x{Screen.height} Safe={Screen.safeArea}");
        foreach (var rect in Resources.FindObjectsOfTypeAll<RectTransform>())
        {
            if (!rect.gameObject.scene.IsValid() || !rect.gameObject.activeInHierarchy) continue;
            if (rect.name != "Phone390Layout" && rect.name != "CharacterQuickSlotsLeft" &&
                rect.name != "CharacterQuickSlotsRight" && rect.name != "QuickSlot_0" &&
                rect.name != "QuickSlot_7") continue;
            var canvas = rect.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            report.AppendLine($"{rect.name}: min={RectTransformUtility.WorldToScreenPoint(camera, corners[0])} max={RectTransformUtility.WorldToScreenPoint(camera, corners[2])} anchored={rect.anchoredPosition} scale={rect.lossyScale}");
        }
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/dlw-hud-geometry.txt", report.ToString());
    }
}
#endif
