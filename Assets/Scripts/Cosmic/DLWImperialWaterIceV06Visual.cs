using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Local presentation for the Imperial water/ice carrier; entity mechanics remain authoritative.
    [DisallowMultipleComponent]
    internal sealed class DLWImperialWaterIceV06Visual : MonoBehaviour
    {
        private const string Resource = "DynastyLegacy/ImperialWaterIceV06";
        [Serializable] private sealed class Layer { public string file; public float flightDx, flightDy; public bool flame; }
        [Serializable] private sealed class Manifest
        {
            public int artVersion, width, height, hullHeight;
            public float transitionSeconds;
            public Layer[] layers;
        }

        private Manifest config;
        private RectTransform vessel, artwork;
        private RectTransform[] pieces;
        private DLWVectorStationGraphic[] graphics;
        private Image fallback;
        private Vector2 previousPosition;
        private float progress, suppliedSpeed;
        private int suppliedFrame = -10;
        private Color tint;
        private float appliedProgress = float.NaN;
        private Color appliedTint;
        private Vector2 appliedArtworkSize;
        private bool selected = true;

        internal static DLWImperialWaterIceV06Visual TryCreate(RectTransform root, Image body)
        {
            if (root == null || body == null) return null;
            var existing = root.GetComponent<DLWImperialWaterIceV06Visual>();
            if (existing != null)
            {
                existing.SetSelected(true);
                return existing;
            }

            var text = global::DownloadedResources.Load<TextAsset>(Resource + "/imperial_water_ice_v06_manifest");
            var material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (text == null || material == null) return null;
            Manifest m;
            try { m = JsonUtility.FromJson<Manifest>(text.text); }
            catch (ArgumentException) { return null; }
            var sprites = global::DownloadedResources.LoadAll<Sprite>(Resource);
            if (m == null || m.artVersion != 6 || m.width != 1000 || m.height != 1680 || m.hullHeight != 1600 ||
                m.layers == null || m.layers.Length != 24 || sprites.Length != 24 ||
                !Finite(m.transitionSeconds) || m.transitionSeconds <= 0f) return null;
            Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            for (int i = 0; i < sprites.Length; i++)
            {
                Layer l = m.layers[i];
                if (l == null || string.IsNullOrEmpty(l.file) || !l.file.EndsWith(".svg", StringComparison.Ordinal) ||
                    !Finite(l.flightDx) || !Finite(l.flightDy)) return null;
                string stem = l.file.Substring(0, l.file.Length - 4);
                if (sprites[i] == null || (sprites[i].name != stem && sprites[i].name != stem + "Sprite") ||
                    sprites[i].vertices.Length == 0 || sprites[i].vertices.Length >= 65000) return null;
            }

            var v = root.gameObject.AddComponent<DLWImperialWaterIceV06Visual>();
            v.config = m;
            v.vessel = root;
            v.fallback = body;
            v.tint = body.color;
            v.previousPosition = root.anchoredPosition;
            v.artwork = Center(root, "ImperialWaterIceVectorV06");
            v.pieces = new RectTransform[24];
            v.graphics = new DLWVectorStationGraphic[24];
            for (int i = 0; i < 24; i++)
            {
                RectTransform rect = Center(v.artwork, sprites[i].name);
                var g = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                g.sprite = sprites[i];
                g.material = material;
                g.color = v.tint;
                g.preserveAspect = false;
                g.raycastTarget = false;
                v.pieces[i] = rect;
                v.graphics[i] = g;
            }
            v.Fit();
            v.ApplyPose();
            body.enabled = false;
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
            suppliedSpeed = Finite(speed) ? Mathf.Max(0f, speed) : 0f;
            suppliedFrame = Time.frameCount;
        }

        internal void SetTint(Color value) { tint = value; }

        internal void SetSelected(bool value)
        {
            if (selected == value) return;
            selected = value;
            if (artwork != null) artwork.gameObject.SetActive(value);
            if (fallback != null) fallback.enabled = !value;
            if (value && vessel != null)
            {
                previousPosition = vessel.anchoredPosition;
                progress = 0f;
                suppliedFrame = -10;
                ApplyPose();
            }
        }

        private void OnEnable()
        {
            if (vessel != null) previousPosition = vessel.anchoredPosition;
            progress = 0f;
            suppliedFrame = -10;
        }

        private void LateUpdate()
        {
            if (config == null || vessel == null) return;
            if (!selected)
            {
                previousPosition = vessel.anchoredPosition;
                return;
            }
            Vector2 delta = vessel.anchoredPosition - previousPosition;
            previousPosition = vessel.anchoredPosition;
            float dt = Mathf.Max(.001f, Time.unscaledDeltaTime);
            float speed = suppliedFrame >= Time.frameCount - 1 ? suppliedSpeed :
                delta.sqrMagnitude > 1000000f ? 0f : delta.magnitude / dt;
            float target = Mathf.InverseLerp(2f, 180f, speed);
            progress = Mathf.MoveTowards(progress, target, Mathf.Min(dt, .1f) / config.transitionSeconds);
            if (fallback != null) tint = fallback.color;
            ApplyPose();
        }

        private void OnRectTransformDimensionsChange() { Fit(); }

        private void Fit()
        {
            if (artwork == null || vessel == null || config == null) return;
            float s = Mathf.Min(vessel.rect.width / config.width, vessel.rect.height / config.hullHeight);
            artwork.sizeDelta = new Vector2(config.width, config.height) * s;
            artwork.anchoredPosition = new Vector2(0f, -(config.height - config.hullHeight) * .5f * s);
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (pieces == null || artwork == null) return;
            Vector2 artworkSize = artwork.sizeDelta;
            if (appliedProgress == progress &&
                appliedTint.r == tint.r && appliedTint.g == tint.g && appliedTint.b == tint.b && appliedTint.a == tint.a &&
                appliedArtworkSize.x == artworkSize.x && appliedArtworkSize.y == artworkSize.y) return;
            appliedProgress = progress;
            appliedTint = tint;
            appliedArtworkSize = artworkSize;
            float e = progress * progress * (3f - 2f * progress);
            float s = artworkSize.x / config.width;
            for (int i = 0; i < pieces.Length; i++)
            {
                Layer l = config.layers[i];
                Vector2 offset = new Vector2(l.flightDx * e, -l.flightDy * e);
                Color c = tint;
                pieces[i].sizeDelta = artworkSize;
                if (l.flame)
                {
                    float k = .10f + 1.9f * e;
                    pieces[i].localScale = new Vector3(1f, k, 1f);
                    offset.y += (1f - k) * (config.height * .5f - 1458f) + 3f;
                    c.a *= .06f + .94f * e;
                }
                else pieces[i].localScale = Vector3.one;
                pieces[i].anchoredPosition = offset * s;
                graphics[i].color = c;
            }
        }
    }
}
