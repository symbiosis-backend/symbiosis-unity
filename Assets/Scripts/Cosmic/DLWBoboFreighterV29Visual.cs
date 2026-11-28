using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only; route, velocity, cargo, health and identity stay server-owned.
    [DisallowMultipleComponent]
    internal sealed class DLWBoboFreighterV29Visual : MonoBehaviour
    {
        private const string Resource = "DynastyLegacy/BoboFreighterV29";
        [Serializable] private sealed class Layer { public string file; public float dx, dy; }
        [Serializable] private sealed class Manifest
        {
            public int artVersion, motionVersion, width, height;
            public float transitionSeconds;
            public Layer[] layers;
        }
        private RectTransform artwork;
        private RectTransform[] pieces;
        private Manifest manifest;
        private RectTransform vessel;
        private float progress;
        private bool travelling;

        internal static DLWBoboFreighterV29Visual TryCreate(RectTransform root, Image fallback)
        {
            if (root == null || fallback == null) return null;
            var existing = root.GetComponent<DLWBoboFreighterV29Visual>();
            if (existing != null) return existing;
            var data = global::DownloadedResources.Load<TextAsset>(Resource + "/bobo_freighter_v29_manifest");
            var material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (data == null || material == null) return null;
            Manifest config;
            try { config = JsonUtility.FromJson<Manifest>(data.text); }
            catch (ArgumentException) { return null; }
            var sprites = global::DownloadedResources.LoadAll<Sprite>(Resource);
            if (config == null || config.artVersion != 29 || config.motionVersion != 11 ||
                config.width != 1008 || config.height != 1561 || config.layers == null ||
                config.layers.Length != 18 || sprites.Length != config.layers.Length ||
                !IsFinite(config.transitionSeconds) || config.transitionSeconds <= 0f) return null;
            Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            for (int i = 0; i < sprites.Length; i++)
            {
                Layer entry = config.layers[i];
                if (entry == null || !IsFinite(entry.dx) || !IsFinite(entry.dy)) return null;
                string filename = entry.file;
                if (string.IsNullOrEmpty(filename) || !filename.EndsWith(".svg", StringComparison.Ordinal)) return null;
                string stem = filename.Substring(0, filename.Length - 4);
                if (sprites[i] == null || (sprites[i].name != stem && sprites[i].name != stem + "Sprite") ||
                    sprites[i].vertices.Length == 0 || sprites[i].vertices.Length >= 65000) return null;
            }
            var visual = root.gameObject.AddComponent<DLWBoboFreighterV29Visual>();
            visual.manifest = config;
            visual.vessel = root;
            visual.artwork = new GameObject("BoboFreighterVectorV29", typeof(RectTransform)).GetComponent<RectTransform>();
            visual.artwork.SetParent(root, false);
            visual.artwork.anchorMin = visual.artwork.anchorMax = visual.artwork.pivot = new Vector2(.5f, .5f);
            visual.pieces = new RectTransform[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                var rect = new GameObject("Vector_" + sprites[i].name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(visual.artwork, false);
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                graphic.sprite = sprites[i]; graphic.material = material;
                graphic.color = Color.white; graphic.preserveAspect = false; graphic.raycastTarget = false;
                visual.pieces[i] = rect;
            }
            visual.Fit(); visual.ApplyPose();
            fallback.enabled = false;
            return visual;
        }

        private static bool IsFinite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }

        internal void SetTravelling(bool value) { travelling = value; }
        private void Update()
        {
            float next = Mathf.MoveTowards(progress, travelling ? 1f : 0f,
                Time.unscaledDeltaTime / Mathf.Max(.01f, manifest.transitionSeconds));
            if (next != progress) { progress = next; ApplyPose(); }
        }
        private void OnRectTransformDimensionsChange() { Fit(); }
        private void Fit()
        {
            if (artwork == null || vessel == null || manifest == null) return;
            Vector2 available = vessel.rect.size;
            float scale = Mathf.Min(available.x / manifest.width, available.y / manifest.height);
            artwork.sizeDelta = new Vector2(manifest.width, manifest.height) * scale;
            ApplyPose();
        }
        private void ApplyPose()
        {
            if (pieces == null || artwork == null) return;
            float eased = progress * progress * (3f - 2f * progress);
            Vector2 size = artwork.sizeDelta;
            for (int i = 0; i < pieces.Length; i++)
                pieces[i].anchoredPosition = new Vector2(manifest.layers[i].dx * size.x / manifest.width,
                    -manifest.layers[i].dy * size.y / manifest.height) * eased;
        }
    }
}
