using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Displays the reviewed, locale-specific menu lettering while the original TMP
    /// component remains the single source for localization and reveal counters.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DLWMenuAuthoredLettering : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/MenuLetteringV02";
        private const string ManifestResource = Folder + "/manifest";

        [Serializable] private sealed class Manifest { public Entry[] entries; }
        [Serializable] private sealed class Entry
        {
            public string kind;
            public int locale;
            public string resource;
            public int width;
            public int height;
            public int[] ends;
        }

        private static Manifest manifest;
        private static bool manifestLoaded;

        private TMP_Text source;
        private string kind;
        private float requestedHeight;
        private bool centered;
        private RectTransform clip;
        private RectTransform artwork;
        private Image image;
        private Entry entry;
        private Sprite sprite;
        private int lastVisible = int.MinValue;
        private Color lastColor = new Color(-1f, -1f, -1f, -1f);
        private Vector2 lastRect = new Vector2(-1f, -1f);

        internal static void Attach(TMP_Text text, string letteringKind, float tileHeight, bool center)
        {
            if (text == null || string.IsNullOrEmpty(letteringKind)) return;
            var lettering = text.GetComponent<DLWMenuAuthoredLettering>();
            if (lettering == null) lettering = text.gameObject.AddComponent<DLWMenuAuthoredLettering>();
            lettering.Initialize(text, letteringKind, tileHeight, center);
        }

        private void Initialize(TMP_Text text, string letteringKind, float tileHeight, bool center)
        {
            source = text;
            kind = letteringKind;
            requestedHeight = tileHeight;
            centered = center;
            EnsureVisuals();
            Reload();
        }

        private void OnEnable()
        {
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            if (source != null) Reload();
        }

        private void OnDisable()
        {
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(GameLanguage language)
        {
            Reload();
        }

        private void LateUpdate()
        {
            if (source == null || image == null || !image.enabled) return;
            Vector2 size = ((RectTransform)transform).rect.size;
            int visible = source.maxVisibleCharacters;
            Color color = source.color;
            if (size != lastRect)
            {
                lastRect = size;
                LayoutArtwork();
                lastVisible = int.MinValue;
            }
            if (color != lastColor)
            {
                lastColor = color;
                image.color = new Color(1f, 1f, 1f, color.a);
            }
            if (visible != lastVisible)
            {
                lastVisible = visible;
                UpdateReveal(visible);
            }
        }

        private void EnsureVisuals()
        {
            if (clip != null) return;
            clip = new GameObject("AuthoredLetteringClip", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            clip.SetParent(transform, false);
            artwork = new GameObject("AuthoredLettering", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            artwork.SetParent(clip, false);
            image = artwork.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
        }

        private void Reload()
        {
            EnsureVisuals();
            entry = FindEntry(kind, CurrentLocale());
            sprite = entry == null || string.IsNullOrEmpty(entry.resource) ? null : global::DownloadedResources.Load<Sprite>(entry.resource);
            image.sprite = sprite;
            image.enabled = sprite != null;
            // Keep the hidden TMP object as the localization/typewriter authority.
            source.enabled = sprite == null;
            lastRect = new Vector2(-1f, -1f);
            lastVisible = int.MinValue;
            if (sprite != null)
            {
                LayoutArtwork();
                image.color = new Color(1f, 1f, 1f, source.color.a);
                lastColor = source.color;
                UpdateReveal(source.maxVisibleCharacters);
            }
        }

        private void LayoutArtwork()
        {
            if (source == null || sprite == null || artwork == null || clip == null) return;
            Rect target = ((RectTransform)transform).rect;
            float sourceWidth = entry != null && entry.width > 0 ? entry.width : sprite.rect.width;
            float sourceHeight = entry != null && entry.height > 0 ? entry.height : sprite.rect.height;
            if (sourceWidth <= 0f || sourceHeight <= 0f) return;
            float height = Mathf.Min(requestedHeight, target.height);
            float width = height * sourceWidth / sourceHeight;
            if (width > target.width)
            {
                width = target.width;
                height = width * sourceHeight / sourceWidth;
            }

            clip.anchorMin = clip.anchorMax = centered ? new Vector2(.5f, .5f) : new Vector2(0f, .5f);
            clip.pivot = centered ? new Vector2(.5f, .5f) : new Vector2(0f, .5f);
            clip.anchoredPosition = Vector2.zero;
            clip.sizeDelta = centered ? new Vector2(width, height) : new Vector2(0f, height);
            artwork.anchorMin = artwork.anchorMax = centered ? new Vector2(.5f, .5f) : new Vector2(0f, .5f);
            artwork.pivot = centered ? new Vector2(.5f, .5f) : new Vector2(0f, .5f);
            artwork.anchoredPosition = Vector2.zero;
            artwork.sizeDelta = new Vector2(width, height);
        }

        private void UpdateReveal(int visibleCharacters)
        {
            if (clip == null || artwork == null || sprite == null) return;
            if (centered)
            {
                clip.sizeDelta = artwork.sizeDelta;
                return;
            }
            int glyphCount = entry?.ends == null ? 0 : entry.ends.Length;
            if (visibleCharacters == int.MaxValue || glyphCount == 0 || visibleCharacters >= glyphCount)
            {
                clip.sizeDelta = artwork.sizeDelta;
                return;
            }
            if (visibleCharacters <= 0)
            {
                clip.sizeDelta = new Vector2(0f, artwork.sizeDelta.y);
                return;
            }
            float sourceWidth = entry.width > 0 ? entry.width : sprite.rect.width;
            float progress = Mathf.Clamp01(entry.ends[visibleCharacters - 1] / sourceWidth);
            clip.sizeDelta = new Vector2(artwork.sizeDelta.x * progress, artwork.sizeDelta.y);
        }

        private static Entry FindEntry(string letteringKind, int locale)
        {
            EnsureManifest();
            if (manifest?.entries == null) return null;
            for (int i = 0; i < manifest.entries.Length; i++)
            {
                Entry candidate = manifest.entries[i];
                if (candidate != null && candidate.kind == letteringKind && candidate.locale == locale)
                    return candidate;
            }
            return null;
        }

        internal static float GetAspect(string letteringKind)
        {
            Entry current = FindEntry(letteringKind, CurrentLocale());
            return current == null || current.width <= 0 || current.height <= 0
                ? 0f
                : (float)current.width / current.height;
        }

        private static void EnsureManifest()
        {
            if (manifestLoaded) return;
            manifestLoaded = true;
            TextAsset asset = global::DownloadedResources.Load<TextAsset>(ManifestResource);
            if (asset == null) return;
            try { manifest = JsonUtility.FromJson<Manifest>(asset.text); }
            catch (ArgumentException) { manifest = null; }
        }

        private static int CurrentLocale()
        {
            switch (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.English)
            {
                case GameLanguage.Russian: return 0;
                case GameLanguage.English: return 1;
                case GameLanguage.Turkish: return 2;
                case GameLanguage.German: return 3;
                default: return 1;
            }
        }
    }
}
