#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Read-only, opt-in probe for the actual loaded Game view hierarchy.
[InitializeOnLoad]
internal static class DLWSocialClickDiagnostic
{
    private static double next;
    static DLWSocialClickDiagnostic() { EditorApplication.update += Tick; }
    private static void Tick()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 2;
        if (!File.Exists("Temp/dlw-social-click-probe.request")) return;
        var report = new StringBuilder("Playing=" + EditorApplication.isPlaying + "\n");
        foreach (var button in Resources.FindObjectsOfTypeAll<Button>())
        {
            report.AppendLine("FOUND " + PathOf(button.transform) + " active=" + button.gameObject.activeInHierarchy);
            if (!button.gameObject.activeInHierarchy || (!button.name.Contains("Talk") && !PathOf(button.transform).Contains("Relationship"))) continue;
            report.AppendLine("BUTTON " + PathOf(button.transform) + " interactable=" + button.IsInteractable() + " raycast=" + button.image.raycastTarget);
            var calls = typeof(UnityEngine.Events.UnityEventBase).GetField("m_Calls", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(button.onClick);
            var listeners = calls?.GetType().GetField("m_RuntimeCalls", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(calls) as System.Collections.ICollection;
            report.AppendLine("RuntimeListeners=" + listeners?.Count);
            foreach (var host in button.GetComponentsInParent<MonoBehaviour>(true))
            {
                if (host == null || host.GetType().Name != "DLWCharacterSwitcherRuntime") continue;
                foreach (var name in new[] { "socialActionInFlight", "characterSectionGeneration", "relationshipsRequestGeneration" })
                    report.AppendLine(name + "=" + host.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(host));
            }
            foreach (var group in button.GetComponentsInParent<CanvasGroup>(true))
                report.AppendLine("GROUP " + PathOf(group.transform) + " interact=" + group.interactable + " blocks=" + group.blocksRaycasts);
            var canvas = button.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var rect = (RectTransform)button.transform;
            var position = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            if (EventSystem.current == null) { report.AppendLine("NO EVENT SYSTEM"); continue; }
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            report.AppendLine("CENTER " + position + " module=" + EventSystem.current.currentInputModule);
            foreach (var hit in hits) report.AppendLine("HIT " + PathOf(hit.gameObject.transform));
        }
        File.WriteAllText("Temp/dlw-social-click-probe.txt", report.ToString());
    }
    private static string PathOf(Transform item)
    {
        string path = item.name;
        while (item.parent != null) { item = item.parent; path = item.name + "/" + path; }
        return path;
    }
}
#endif
