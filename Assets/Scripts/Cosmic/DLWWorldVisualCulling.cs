using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Unity.Profiling;

namespace MahjongGame.Cosmic
{
    // One view-only scheduler per sector. Gameplay, obstacles and server state stay active.
    [DisallowMultipleComponent]
    internal sealed class DLWWorldVisualCulling : MonoBehaviour
    {
        private static readonly ProfilerMarker RefreshMarker = new ProfilerMarker("DLW.WorldVisibility.Refresh");
        private static readonly ProfilerMarker ShowMarker = new ProfilerMarker("DLW.WorldVisibility.Show");
        private static readonly ProfilerMarker HideMarker = new ProfilerMarker("DLW.WorldVisibility.Hide");

        private sealed class Entry
        {
            internal RectTransform Root;
            internal Graphic[] Graphics;
            internal bool[] EnabledBeforeHide;
            internal Canvas OwnedCanvas;
            internal bool Visible = true;
            internal int HierarchyCount;
        }

        private readonly List<Entry> entries = new();
        private readonly List<Graphic> graphicsScratch = new();
        private readonly Vector3[] corners = new Vector3[4];
        private RectTransform world;
        private float nextCheck;
        internal int TrackedObjectCount => entries.Count;
        internal int VisibleObjectCount { get; private set; }

        internal static void Register(RectTransform root, RectTransform worldRoot)
        {
            if (root == null || worldRoot == null || root == worldRoot ||
                root.GetComponent<DLWPlayerCapsuleController>() != null) return;
            DLWWorldVisualCulling controller = worldRoot.GetComponent<DLWWorldVisualCulling>();
            if (controller == null) controller = worldRoot.gameObject.AddComponent<DLWWorldVisualCulling>();
            controller.world = worldRoot;
            for (int i = controller.entries.Count - 1; i >= 0; i--)
            {
                Entry existing = controller.entries[i];
                if (existing.Root == null) { controller.entries.RemoveAt(i); continue; }
                if (root == existing.Root || root.IsChildOf(existing.Root)) return;
                if (existing.Root.IsChildOf(root))
                {
                    Restore(existing);
                    controller.entries.RemoveAt(i);
                }
            }
            // Capture Graphics in LateUpdate, after the synchronous builder finishes its labels/hit area.
            controller.entries.Add(new Entry { Root = root });
            controller.nextCheck = 0f;
        }

        private void LateUpdate()
        {
            if (world == null || Time.unscaledTime < nextCheck) return;
            using var visibilityRefresh = RefreshMarker.Auto();
            nextCheck = Time.unscaledTime + .2f;
            int visibleCount = 0;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                Entry entry = entries[i];
                if (entry.Root == null) { entries.RemoveAt(i); continue; }
                int hierarchyCount = entry.Root.hierarchyCount;
                if (entry.Graphics == null || entry.HierarchyCount != hierarchyCount)
                {
                    // A late label or hit area must join the same visibility ownership.
                    // hierarchyCount may also change for siblings. Reuse a collection and
                    // allocate new ownership arrays only when this object's Graphics changed.
                    graphicsScratch.Clear();
                    entry.Root.GetComponentsInChildren<Graphic>(true, graphicsScratch);
                    bool changed = entry.Graphics == null || entry.Graphics.Length != graphicsScratch.Count;
                    if (!changed) for (int graphic = 0; graphic < graphicsScratch.Count; graphic++)
                        if (entry.Graphics[graphic] != graphicsScratch[graphic]) { changed = true; break; }
                    if (changed)
                    {
                        Restore(entry);
                        entry.Graphics = graphicsScratch.ToArray();
                        entry.EnabledBeforeHide = new bool[entry.Graphics.Length];
                        EnsureVectorCanvas(entry);
                    }
                    entry.HierarchyCount = hierarchyCount;
                }
                entry.Root.GetWorldCorners(corners);
                Vector3 first = world.InverseTransformPoint(corners[0]);
                Vector2 min = first, max = first;
                for (int corner = 1; corner < corners.Length; corner++)
                {
                    Vector3 point = world.InverseTransformPoint(corners[corner]);
                    min = Vector2.Min(min, point); max = Vector2.Max(max, point);
                }
                bool visible = DLWWorldViewBudget.IsVisible(world, (min + max) * .5f,
                    (max - min) * .5f, entry.Visible);
                if (visible) visibleCount++;
                if (visible != entry.Visible)
                {
                    if (visible) Restore(entry);
                    else
                    {
                        using var visibilityHide = HideMarker.Auto();
                        if (entry.OwnedCanvas != null)
                            entry.OwnedCanvas.enabled = false;
                        else for (int graphic = 0; graphic < entry.Graphics.Length; graphic++)
                        {
                            Graphic item = entry.Graphics[graphic];
                            entry.EnabledBeforeHide[graphic] = item != null && item.enabled;
                            if (item != null && item.enabled) item.enabled = false;
                        }
                        entry.Visible = false;
                    }
                }
            }
            VisibleObjectCount = visibleCount;
        }

        private static void EnsureVectorCanvas(Entry entry)
        {
            if (entry == null || entry.Root == null || entry.Graphics == null) return;

            bool hasVectorGraphic = false;
            bool needsRaycaster = false;
            for (int i = 0; i < entry.Graphics.Length; i++)
            {
                Graphic graphic = entry.Graphics[i];
                if (graphic == null) continue;
                hasVectorGraphic |= graphic is DLWVectorStationGraphic;
                needsRaycaster |= graphic.raycastTarget;
            }
            if (entry.OwnedCanvas != null)
            {
                if (needsRaycaster && entry.Root.GetComponent<GraphicRaycaster>() == null)
                    entry.Root.gameObject.AddComponent<GraphicRaycaster>();
                return;
            }
            if (entry.Root.GetComponent<Canvas>() != null) return;
            if (!hasVectorGraphic) return;

            Canvas isolated = entry.Root.gameObject.AddComponent<Canvas>();
            isolated.overrideSorting = false;
            isolated.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord2;
            if (needsRaycaster && entry.Root.GetComponent<GraphicRaycaster>() == null)
                entry.Root.gameObject.AddComponent<GraphicRaycaster>();
            entry.OwnedCanvas = isolated;
        }

        private static void Restore(Entry entry)
        {
            if (entry.Visible) return;
            using var visibilityShow = ShowMarker.Auto();
            if (entry.OwnedCanvas != null)
                entry.OwnedCanvas.enabled = true;
            else if (entry.Graphics != null)
                for (int i = 0; i < entry.Graphics.Length; i++)
                    if (entry.Graphics[i] != null) entry.Graphics[i].enabled = entry.EnabledBeforeHide[i];
            entry.Visible = true;
        }

        private void OnDisable()
        {
            for (int i = 0; i < entries.Count; i++) Restore(entries[i]);
        }
    }
}
