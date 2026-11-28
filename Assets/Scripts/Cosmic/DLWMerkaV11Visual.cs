using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only; entity identity, movement, collision and quest actions are unchanged.
    [DisallowMultipleComponent]
    internal sealed class DLWMerkaV11Visual : MonoBehaviour
    {
        internal const string RestResource = "DynastyLegacy/MerkaV11/rest";
        [Serializable] private sealed class Layer
        {
            public string file, kind;
            public float x, y, w, h, dx, dy, angle, px, py;
        }
        [Serializable] private sealed class Manifest { public Layer[] layers; }
        private RectTransform vessel, artwork;
        private RectTransform[] parts;
        private Layer[] layers;
        private Image fallback;
        private Vector2 previous;
        private float progress;
        private bool selected = true;

        internal static DLWMerkaV11Visual TryCreate(RectTransform root, Image body)
        {
            if (root == null || body == null) return null;
            var existing = root.GetComponent<DLWMerkaV11Visual>();
            if (existing != null) return existing;
            var text = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/MerkaV11/manifest");
            if (text == null) return null;
            Manifest data;
            try { data = JsonUtility.FromJson<Manifest>(text.text); }
            catch (ArgumentException) { return null; }
            if (data?.layers == null || data.layers.Length != 15) return null;
            var sprites = new Sprite[data.layers.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                sprites[i] = global::DownloadedResources.Load<Sprite>("DynastyLegacy/MerkaV11/" + data.layers[i].file);
                if (sprites[i] == null) return null;
            }
            var v = root.gameObject.AddComponent<DLWMerkaV11Visual>();
            v.vessel = root; v.fallback = body; v.layers = data.layers;
            v.previous = root.anchoredPosition;
            v.artwork = Center(root, "MerkaAuthoredV11");
            v.artwork.SetAsFirstSibling();
            v.parts = new RectTransform[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                var r = Center(v.artwork, data.layers[i].file);
                var image = r.gameObject.AddComponent<Image>();
                image.sprite = sprites[i]; image.raycastTarget = false;
                image.color = body.color;
                v.parts[i] = r;
            }
            body.enabled = false;
            v.Apply();
            return v;
        }
        private static RectTransform Center(RectTransform parent, string name)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            return r;
        }
        internal void SetSelected(bool value)
        {
            selected = value;
            if (artwork != null) artwork.gameObject.SetActive(value);
            if (fallback != null) fallback.enabled = !value;
            if (vessel != null) previous = vessel.anchoredPosition;
        }
        private void OnEnable() { if (vessel != null) previous = vessel.anchoredPosition; }
        private void LateUpdate()
        {
            if (!selected || vessel == null) return;
            Vector2 now = vessel.anchoredPosition;
            float distance = Vector2.Distance(now, previous);
            previous = now;
            float dt = Mathf.Max(.0001f, Time.unscaledDeltaTime);
            // Scene placement/teleports are not flight. Smooth only the authored visual pose.
            float target = distance > 1000f ? 0f : Mathf.InverseLerp(2f, 65f, distance / dt);
            progress = Mathf.MoveTowards(progress, target, dt / 2.4f);
            Apply();
        }
        private void Apply()
        {
            if (artwork == null || vessel == null || parts == null) return;
            float s = Mathf.Min(vessel.rect.width / 1000f, vessel.rect.height / 1080f);
            artwork.sizeDelta = new Vector2(1000f, 1320f) * s;
            artwork.anchoredPosition = new Vector2(0f, 60f * s);
            float u = progress * progress * (3f - 2f * progress);
            for (int i = 0; i < parts.Length; i++)
            {
                Layer l = layers[i];
                float x = l.x + l.w * .5f, y = l.y + l.h * .5f - 180f;
                float angle = l.angle * u;
                if (l.kind == "rotate")
                {
                    float a = angle * Mathf.Deg2Rad;
                    float dx = x - l.px, dy = y - l.py;
                    x = l.px + Mathf.Cos(a) * dx - Mathf.Sin(a) * dy;
                    y = l.py + Mathf.Sin(a) * dx + Mathf.Cos(a) * dy;
                }
                else { x += l.dx * u; y += l.dy * u; }
                parts[i].sizeDelta = new Vector2(l.w, l.h) * s;
                parts[i].anchoredPosition = new Vector2(x - 500f, 480f - y) * s;
                parts[i].localRotation = Quaternion.Euler(0f, 0f, -angle);
            }
        }
    }
}
