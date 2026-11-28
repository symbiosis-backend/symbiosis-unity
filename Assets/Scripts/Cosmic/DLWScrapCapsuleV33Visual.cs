using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only; route, velocity, cargo, health and identity stay server-owned.
    [DisallowMultipleComponent]
    internal sealed class DLWScrapCapsuleV33Visual : MonoBehaviour
    {
        private const string Resource = "DynastyLegacy/ScrapCapsuleV33";
        [Serializable] private sealed class Layer { public string file; public float restDx, restDy, thrustPivotY; }
        [Serializable] private sealed class Manifest
        {
            public int artVersion, width, height;
            public float transitionSeconds;
            public Layer[] layers;
        }
        private RectTransform artwork;
        private RectTransform[] pieces;
        private Manifest manifest;
        private RectTransform vessel;
        private float progress;
        private bool travelling;

        internal static DLWScrapCapsuleV33Visual TryCreate(RectTransform root, Image fallback)
        {
            if (root == null || fallback == null) return null;
            var existing = root.GetComponent<DLWScrapCapsuleV33Visual>();
            if (existing != null) return existing;
            var data = global::DownloadedResources.Load<TextAsset>(Resource + "/scrap_capsule_v33_manifest");
            var material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (data == null || material == null) return null;
            Manifest config;
            try { config = JsonUtility.FromJson<Manifest>(data.text); }
            catch (ArgumentException) { return null; }
            var sprites = global::DownloadedResources.LoadAll<Sprite>(Resource);
            if (config == null || config.artVersion != 33 ||
                config.width != 800 || config.height != 1200 || config.layers == null ||
                config.layers.Length != 41 || sprites.Length != config.layers.Length ||
                !IsFinite(config.transitionSeconds) || config.transitionSeconds <= 0f) return null;
            Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            for (int i = 0; i < sprites.Length; i++)
            {
                Layer entry = config.layers[i];
                if (entry == null || !IsFinite(entry.restDx) || !IsFinite(entry.restDy) || !IsFinite(entry.thrustPivotY) || entry.thrustPivotY < -1f || entry.thrustPivotY > 1200f) return null;
                string filename = entry.file;
                if (string.IsNullOrEmpty(filename) || !filename.EndsWith(".svg", StringComparison.Ordinal)) return null;
                string stem = filename.Substring(0, filename.Length - 4);
                if (sprites[i] == null || (sprites[i].name != stem && sprites[i].name != stem + "Sprite") ||
                    sprites[i].vertices.Length == 0 || sprites[i].vertices.Length >= 65000) return null;
            }
            var visual = root.gameObject.AddComponent<DLWScrapCapsuleV33Visual>();
            visual.manifest = config;
            visual.vessel = root;
            visual.artwork = new GameObject("ScrapCapsuleVectorV33", typeof(RectTransform)).GetComponent<RectTransform>();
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
                graphic.color = fallback.color; graphic.preserveAspect = false; graphic.raycastTarget = false;
                visual.pieces[i] = rect;
            }
            visual.travelling = true;
            visual.Fit(); visual.ApplyPose();
            fallback.enabled = false;
            return visual;
        }

        private static bool IsFinite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }

        internal void SetTravelling(bool value) { travelling = value; }
        private void OnEnable()
        {
            if (manifest == null) return;
            progress = 0f;
            ApplyPose();
        }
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
            {
                Layer layer = manifest.layers[i];
                float remaining = 1f - eased;
                float scaleY = layer.thrustPivotY >= 0f ? .3f + .7f * eased : 1f;
                float pivotOffset = layer.thrustPivotY >= 0f
                    ? (1f - scaleY) * (manifest.height * .5f - layer.thrustPivotY) : 0f;
                pieces[i].localScale = new Vector3(1f, scaleY, 1f);
                pieces[i].anchoredPosition = new Vector2(layer.restDx * remaining * size.x / manifest.width,
                    (-layer.restDy * remaining + pivotOffset) * size.y / manifest.height);
            }
        }
    }
}
