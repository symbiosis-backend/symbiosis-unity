using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only: route, collision, identity and combat stay in the patrol entity.
    [DisallowMultipleComponent]
    internal sealed class DLWImperialPatrolV27Visual : MonoBehaviour
    {
        private const string Resource = "DynastyLegacy/ImperialPatrolV27";
        [Serializable] private sealed class Layer
        {
            public string file;
            public float flightDx, flightDy, restDy, maskX, maskY, maskWidth, maskHeight;
            public bool flame, masked;
        }
        [Serializable] private sealed class Manifest
        {
            public int artVersion, width, height, hullHeight;
            public float transitionSeconds;
            public Layer[] layers;
        }
        private Manifest manifest;
        private RectTransform vessel, artwork;
        private RectTransform[] pieces, masks;
        private DLWVectorStationGraphic[] graphics;
        private Color tint;
        private float progress, target;

        internal static DLWImperialPatrolV27Visual TryCreate(RectTransform root, Image fallback)
        {
            if (root == null || fallback == null) return null;
            var existing = root.GetComponent<DLWImperialPatrolV27Visual>();
            if (existing != null) return existing;
            var data = global::DownloadedResources.Load<TextAsset>(Resource + "/imperial_patrol_v27_manifest");
            var material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (data == null || material == null) return null;
            Manifest config;
            try { config = JsonUtility.FromJson<Manifest>(data.text); }
            catch (ArgumentException) { return null; }
            var sprites = global::DownloadedResources.LoadAll<Sprite>(Resource);
            if (config == null || config.artVersion != 27 || config.width != 1000 ||
                config.height != 1750 || config.hullHeight != 1500 || config.layers == null ||
                config.layers.Length != 76 || sprites.Length != config.layers.Length ||
                !Finite(config.transitionSeconds) || config.transitionSeconds <= 0f) return null;
            Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            for (int i = 0; i < sprites.Length; i++)
            {
                Layer l = config.layers[i];
                if (l == null || string.IsNullOrEmpty(l.file) || !l.file.EndsWith(".svg", StringComparison.Ordinal) ||
                    !Finite(l.flightDx) || !Finite(l.flightDy) || !Finite(l.restDy) ||
                    !Finite(l.maskX) || !Finite(l.maskY) || !Finite(l.maskWidth) || !Finite(l.maskHeight) ||
                    (l.masked && (l.maskWidth <= 0f || l.maskHeight <= 0f))) return null;
                string stem = l.file.Substring(0, l.file.Length - 4);
                if (sprites[i] == null || (sprites[i].name != stem && sprites[i].name != stem + "Sprite") ||
                    sprites[i].vertices.Length == 0 || sprites[i].vertices.Length >= 65000) return null;
            }
            var v = root.gameObject.AddComponent<DLWImperialPatrolV27Visual>();
            v.manifest = config; v.vessel = root; v.tint = fallback.color;
            v.artwork = Center(root, "ImperialPatrolVectorV27");
            v.pieces = new RectTransform[sprites.Length];
            v.masks = new RectTransform[sprites.Length];
            v.graphics = new DLWVectorStationGraphic[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                RectTransform parent = v.artwork;
                if (config.layers[i].masked)
                {
                    parent = Center(v.artwork, "FixedBarrelReceiver_" + i);
                    parent.gameObject.AddComponent<RectMask2D>();
                    v.masks[i] = parent;
                }
                var piece = Center(parent, sprites[i].name);
                var graphic = piece.gameObject.AddComponent<DLWVectorStationGraphic>();
                graphic.sprite = sprites[i]; graphic.material = material;
                graphic.color = v.tint; graphic.preserveAspect = false; graphic.raycastTarget = false;
                v.pieces[i] = piece; v.graphics[i] = graphic;
            }
            v.Fit(); v.ApplyPose();
            fallback.enabled = false;
            return v;
        }
        private static bool Finite(float x) { return !float.IsNaN(x) && !float.IsInfinity(x); }
        private static RectTransform Center(RectTransform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            return r;
        }
        internal void SetSpeed(float speed)
        {
            target = Finite(speed) ? Mathf.InverseLerp(1f, 65f, speed) : 0f;
        }
        internal void SetTint(Color value)
        {
            if (tint == value) return;
            tint = value;
            if (graphics != null) foreach (var graphic in graphics) graphic.color = tint;
            ApplyPose();
        }
        private void Update()
        {
            if (manifest == null) return;
            float next = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / manifest.transitionSeconds);
            if (Mathf.Approximately(next, progress)) return;
            progress = next; ApplyPose();
        }
        private void OnRectTransformDimensionsChange() { Fit(); }
        private void Fit()
        {
            if (artwork == null || vessel == null || manifest == null) return;
            // Fit hull to the original 1000x1500 footprint. Extra exhaust viewport extends below it.
            float s = Mathf.Min(vessel.rect.width / manifest.width, vessel.rect.height / manifest.hullHeight);
            artwork.sizeDelta = new Vector2(manifest.width, manifest.height) * s;
            artwork.anchoredPosition = new Vector2(0f, -(manifest.height - manifest.hullHeight) * .5f * s);
            ApplyPose();
        }
        private void ApplyPose()
        {
            if (pieces == null || artwork == null) return;
            float e = progress * progress * (3f - 2f * progress);
            float s = artwork.sizeDelta.x / manifest.width;
            for (int i = 0; i < pieces.Length; i++)
            {
                Layer l = manifest.layers[i];
                Vector2 motion = new Vector2(l.flightDx * e, -l.flightDy * e - l.restDy * (1f - e));
                pieces[i].sizeDelta = artwork.sizeDelta;
                pieces[i].localScale = Vector3.one;
                if (l.masked)
                {
                    Vector2 center = new Vector2(l.maskX + l.maskWidth * .5f - manifest.width * .5f,
                        manifest.height * .5f - l.maskY - l.maskHeight * .5f);
                    masks[i].sizeDelta = new Vector2(l.maskWidth, l.maskHeight) * s;
                    masks[i].anchoredPosition = (center + new Vector2(l.flightDx * e, -l.flightDy * e)) * s;
                    pieces[i].anchoredPosition = (-center + new Vector2(0f, -l.restDy * (1f - e))) * s;
                }
                else
                {
                    if (l.flame)
                    {
                        float k = .12f + 2.58f * e;
                        pieces[i].localScale = new Vector3(1f, k, 1f);
                        motion.y += (1f - k) * (manifest.height * .5f - 1338f) + 12f;
                        Color c = tint; c.a *= .08f + .92f * e; graphics[i].color = c;
                    }
                    pieces[i].anchoredPosition = motion * s;
                }
            }
        }
    }
}

