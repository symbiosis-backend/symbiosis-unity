using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame
{
    internal static class DLWAccountMenuStyle
    {
        private const string ResourceRoot = "DynastyLegacy/CharacterSelectionV01/";
        private const string FontPath = "DynastyLegacy/FirstPageV08/FirstPageSans";
        private static TMP_FontAsset font;

        internal static readonly Color Graphite = new Color(.025f, .085f, .11f, .99f);
        internal static readonly Color Ivory = new Color(.89f, .91f, .86f, 1f);
        internal static readonly Color Muted = new Color(.59f, .69f, .66f, 1f);
        internal static readonly Color Copper = new Color(.69f, .61f, .43f, 1f);

        internal static void Surface(Image image, string shell = "panel-shell")
        {
            if (image == null) return;
            HideLegacyOverlays(image);
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ResourceRoot + shell);
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f
                ? Image.Type.Sliced : Image.Type.Simple;
            image.color = sprite != null ? Color.white : Graphite;
            image.preserveAspect = false;
        }

        internal static void Text(TMP_Text text, float size, Color? color = null)
        {
            if (text == null) return;
            if (font == null)
            {
                Font source = global::DownloadedResources.Load<Font>(FontPath);
                if (source != null)
                {
                    font = TMP_FontAsset.CreateFontAsset(source);
                    font.name = "Account Menu First Page Sans Runtime";
                    font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    LocalizedTextStyle.EnsureRuntimeFallbacks(font);
                }
            }
            if (font != null)
            {
                text.font = font;
                text.fontSharedMaterial = font.material;
            }
            text.fontSize = size;
            text.fontSizeMax = size;
            text.color = color ?? Ivory;
        }

        internal static void Icon(Image image, string asset)
        {
            if (image == null) return;
            image.overrideSprite = null;
            image.sprite = global::DownloadedResources.Load<Sprite>(ResourceRoot + asset);
            image.color = image.sprite != null ? Color.white : Color.clear;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        internal static Image HeaderLogo(RectTransform parent)
        {
            if (parent == null) return null;
            Transform existing = parent.Find("AccountProfileLogo");
            Image image = existing != null ? existing.GetComponent<Image>() : null;
            if (image == null)
            {
                GameObject logo = new GameObject("AccountProfileLogo", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image));
                logo.transform.SetParent(parent, false);
                image = logo.GetComponent<Image>();
            }
            Icon(image, "dls-compact");
            return image;
        }

        internal static void HideLegacyOverlays(Image image)
        {
            if (image == null) return;
            image.overrideSprite = null;
            image.pixelsPerUnitMultiplier = 1f;
            string[] overlays = { "GlassSurface", "TabletScreen", "TabletBackdrop" };
            for (int i = 0; i < overlays.Length; i++)
            {
                Transform overlay = image.transform.Find(overlays[i]);
                if (overlay != null) overlay.gameObject.SetActive(false);
            }
            Shadow[] effects = image.GetComponents<Shadow>();
            for (int i = 0; i < effects.Length; i++) effects[i].enabled = false;
        }

        internal static void FitDisplay(RectTransform host)
        {
            if (host == null) return;
            host.anchorMin = Vector2.zero;
            host.anchorMax = Vector2.one;
            host.pivot = new Vector2(.5f, .5f);
            host.anchoredPosition = Vector2.zero;
            host.offsetMin = Vector2.zero;
            host.offsetMax = Vector2.zero;
            host.localScale = Vector3.one;
        }
    }
}
