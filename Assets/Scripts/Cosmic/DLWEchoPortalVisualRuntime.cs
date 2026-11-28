using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWEchoPortalVisualRegistry
    {
        private const string PortalResource = "DynastyLegacy/dlw_vfx_echo_portal_open_v1";
        private static readonly Dictionary<string, DLWEchoPortalView> Views =
            new Dictionary<string, DLWEchoPortalView>();
        private static readonly HashSet<string> Seen = new HashSet<string>();

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(Transform parent, string entityId, string role, float x, float y,
            long startedAtUnixMs, long completesAtUnixMs, long expiresAtUnixMs, float portalDiameter)
        {
            if (parent == null || string.IsNullOrWhiteSpace(entityId)) return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out DLWEchoPortalView view) || view == null)
            {
                RectTransform root = new GameObject("EchoPortal_" + entityId,
                    typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                root.SetParent(parent, false);
                root.anchorMin = root.anchorMax = new Vector2(.5f, .5f);
                view = root.gameObject.AddComponent<DLWEchoPortalView>();
                view.Build(global::DownloadedResources.Load<Sprite>(PortalResource));
                Views[entityId] = view;
            }
            view.Configure(role, new Vector2(x, y), startedAtUnixMs, completesAtUnixMs,
                expiresAtUnixMs, portalDiameter);
        }

        internal static void EndSnapshot()
        {
            List<string> stale = null;
            foreach (KeyValuePair<string, DLWEchoPortalView> pair in Views)
            {
                if (Seen.Contains(pair.Key) && pair.Value != null) continue;
                stale ??= new List<string>();
                stale.Add(pair.Key);
            }
            if (stale == null) return;
            for (int i = 0; i < stale.Count; i++)
            {
                if (Views.TryGetValue(stale[i], out DLWEchoPortalView view) && view != null)
                    UnityEngine.Object.Destroy(view.gameObject);
                Views.Remove(stale[i]);
            }
        }

        internal static void PlayLocalArrival(DLWPlayerCapsuleController capsule)
        {
            if (capsule == null) return;
            DLWEchoPortalArrivalEffect effect = capsule.GetComponent<DLWEchoPortalArrivalEffect>();
            if (effect == null) effect = capsule.gameObject.AddComponent<DLWEchoPortalArrivalEffect>();
            effect.Restart();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWEchoPortalView : MonoBehaviour
    {
        private RectTransform rect;
        private RectTransform spriteRect;
        private CanvasGroup group;
        private string role = string.Empty;
        private long startedAtUnixMs;
        private long completesAtUnixMs;
        private long expiresAtUnixMs;

        internal void Build(Sprite sprite)
        {
            rect = GetComponent<RectTransform>();
            group = GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            Image portal = CreateImage(rect, "OpenedEchoSphere", sprite, Color.white);
            spriteRect = portal.rectTransform;
        }

        internal void Configure(string portalRole, Vector2 position, long started, long completes, long expires,
            float portalDiameter)
        {
            role = portalRole ?? string.Empty;
            startedAtUnixMs = started;
            completesAtUnixMs = Math.Max(started + 1000, completes);
            expiresAtUnixMs = Math.Max(completesAtUnixMs, expires);
            rect.anchoredPosition = position;
            float diameter = Mathf.Clamp(portalDiameter > 0f ? portalDiameter : 128f, 110f, 420f);
            rect.sizeDelta = Vector2.one * diameter;
            if (spriteRect != null) spriteRect.sizeDelta = Vector2.one * diameter;
        }

        private void Update()
        {
            double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (expiresAtUnixMs > 0 && now >= expiresAtUnixMs)
            {
                Destroy(gameObject);
                return;
            }
            float duration = Mathf.Max(1000f, completesAtUnixMs - startedAtUnixMs);
            float progress = Mathf.Clamp01((float)((now - startedAtUnixMs) / duration));
            float opening = Smooth01(Mathf.Clamp01(progress / .45f));
            float scale = Mathf.Lerp(.035f, 1f, opening);
            float alpha = Mathf.Clamp01(progress * 8f);
            if (now >= completesAtUnixMs)
            {
                float closing = Mathf.Clamp01((float)((now - completesAtUnixMs) /
                    Math.Max(1000d, expiresAtUnixMs - completesAtUnixMs)));
                scale = Mathf.Lerp(1f, .12f, Smooth01(closing));
                alpha = 1f - Smooth01(closing);
            }
            group.alpha = alpha;
            rect.localScale = Vector3.one * scale;
            if (spriteRect != null)
                spriteRect.localRotation = Quaternion.Euler(0f, 0f, -Time.unscaledTime * 24f);
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
            image.rectTransform.anchoredPosition = Vector2.zero;
            return image;
        }

        private static float Smooth01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWEchoPortalArrivalEffect : MonoBehaviour
    {
        private RectTransform rect;
        private CanvasGroup group;
        private Vector3 normalScale;
        private float startedAt;
        private bool active;

        internal void Restart()
        {
            rect = GetComponent<RectTransform>();
            group = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            normalScale = rect.localScale.sqrMagnitude > .001f ? rect.localScale : Vector3.one;
            startedAt = Time.unscaledTime;
            active = true;
            group.alpha = 0f;
            rect.localScale = normalScale * .12f;
        }

        private void Update()
        {
            if (!active || rect == null || group == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - startedAt) / 1.65f);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            group.alpha = eased;
            rect.localScale = Vector3.Lerp(normalScale * .12f, normalScale, eased);
            if (t < 1f) return;
            group.alpha = 1f;
            rect.localScale = normalScale;
            active = false;
            Destroy(this);
        }
    }
}
