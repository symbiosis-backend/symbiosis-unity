#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

// Explicit read-only snapshot: no control reset, background scan, or account data.
internal static class DLWMovementLockProbe
{
    private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    [MenuItem("Tools/DLW/Report movement lock")]
    private static void Report()
    {
        if (!EditorApplication.isPlaying) { Debug.Log("[DLWMovementProbe] Start Play before reporting."); return; }
        var output = new StringBuilder();
        output.AppendLine("UTC=" + DateTime.UtcNow.ToString("O") + " focused=" + Application.isFocused);
        foreach (var value in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (value == null || !value.gameObject.scene.IsValid()) continue;
            Type type = value.GetType();
            if (type.Namespace != "MahjongGame.Cosmic") continue;
            bool controller = type.Name == "DLWPlayerCapsuleController";
            bool modal = type.Name == "DLWGameplayModalGuard" && value.isActiveAndEnabled;
            bool captured = ReadBool(value, "controlsCaptured") || ReadBool(value, "held") ||
                ReadBool(value, "captured");
            bool online = type.Name == "DLWOnlineWorldRuntime";
            if (!controller && !modal && !captured && !online) continue;
            output.AppendLine(type.Name + " object=" + value.name + " scene=" + value.gameObject.scene.name +
                " enabled=" + value.enabled + " active=" + value.gameObject.activeInHierarchy);
            string[] names = controller ? new[] { "movementLocked", "contractObserverMode", "maximumSpeed",
                "combatSpeedMultiplier", "targetPosition", "velocity", "touchTracking", "mouseTracking", "recoveringFromObstacle" } :
                modal ? new[] { "holdsFlight" } : online ? new[] { "contractObserverMode", "requestInFlight", "developerTeleportInFlight" } :
                new[] { "controlsCaptured", "held", "wasLocked", "captured", "docked", "requestInFlight" };
            foreach (string name in names)
            {
                FieldInfo field = type.GetField(name, Fields);
                if (field != null) output.AppendLine("  " + name + "=" + field.GetValue(value));
            }
            if (modal)
                foreach (var group in value.GetComponentsInParent<CanvasGroup>(true))
                    output.AppendLine("  group=" + group.name + " alpha=" + group.alpha + " raycasts=" + group.blocksRaycasts);
        }
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/dlw-movement-lock.txt", output.ToString());
        Debug.Log("[DLWMovementProbe] Saved Temp/dlw-movement-lock.txt");
    }
    private static bool ReadBool(MonoBehaviour value, string name) =>
        value.GetType().GetField(name, Fields)?.GetValue(value) is bool state && state;
}
#endif
