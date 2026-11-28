using System;
using System.Security.Cryptography;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWCharacterSelectionMenuSkin
    {
        private const string ResourceRoot = "DynastyLegacy/CharacterSelectionV01/";
        private const string FontPath = "DynastyLegacy/FirstPageV08/FirstPageSans";
        private const string FavoritePrefix = "DynastyLegacy.CharacterSelection.Favorite.";
        private static TMP_FontAsset menuFont;

        internal static readonly Color Graphite = new Color(.018f, .035f, .052f, .99f);
        internal static readonly Color Blue = new Color(.25f, .66f, .82f, 1f);
        internal static readonly Color Copper = new Color(.86f, .49f, .25f, 1f);
        internal static readonly Color Ivory = new Color(.91f, .9f, .84f, 1f);

        internal static Sprite Sprite(string name) =>
            string.IsNullOrWhiteSpace(name) ? null : global::DownloadedResources.Load<Sprite>(ResourceRoot + name);

        internal static void ApplySurface(Image image, string spriteName, Color fallback)
        {
            if (image == null) return;
            Sprite sprite = Sprite(spriteName);
            image.overrideSprite = null;
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f
                ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = sprite != null ? Color.white : fallback;
            // LegacyPanel creates a separate overlay. Replacing image.sprite
            // alone leaves that old rounded glass painted above the new shell.
            Transform glass = image.transform.Find("GlassSurface");
            if (glass != null) glass.gameObject.SetActive(false);
            foreach (Shadow effect in image.GetComponents<Shadow>())
                effect.enabled = false;
        }

        internal static void ApplyIcon(Image image, string spriteName, Color tint)
        {
            if (image == null) return;
            image.sprite = Sprite(spriteName);
            image.preserveAspect = true;
            image.color = image.sprite != null ? tint : Color.clear;
            image.raycastTarget = false;
        }

        internal static void ApplyFont(TMP_Text text)
        {
            if (text == null) return;
            if (menuFont == null)
            {
                Font source = global::DownloadedResources.Load<Font>(FontPath);
                if (source != null)
                {
                    menuFont = TMP_FontAsset.CreateFontAsset(source);
                    menuFont.name = "Character Selection First Page Sans Runtime";
                    menuFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    LocalizedTextStyle.EnsureRuntimeFallbacks(menuFont);
                }
            }
            if (menuFont == null) return;
            text.font = menuFont;
            text.fontSharedMaterial = menuFont.material;
        }

        internal static void FillAperture(Image image)
        {
            if (image == null) return;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f,.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            image.preserveAspect = false;
            if (image.sprite == null) return;
            // The parent PictureWindow clips the excess. EnvelopeParent keeps
            // the source proportions while covering the aperture on both axes.
            AspectRatioFitter fitter = image.GetComponent<AspectRatioFitter>();
            if (fitter == null) fitter = image.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = image.sprite.rect.width / Mathf.Max(1f,image.sprite.rect.height);
        }

        internal static bool IsFavorite(string characterId) =>
            !string.IsNullOrWhiteSpace(characterId) && PlayerPrefs.GetInt(FavoriteKey(characterId), 0) == 1;

        internal static bool ToggleFavorite(string characterId)
        {
            bool value = !IsFavorite(characterId);
            PlayerPrefs.SetInt(FavoriteKey(characterId), value ? 1 : 0);
            PlayerPrefs.Save();
            return value;
        }

        private static string FavoriteKey(string characterId)
        {
            string account = ProfileService.I?.Current?.PublicPlayerId ?? string.Empty;
            string session = ProfileService.GetCurrentSessionToken() ?? string.Empty;
            string scope = !string.IsNullOrWhiteSpace(account) ? "account:" + account : "session:" + session;
            return FavoritePrefix + Hash(scope) + "." + Hash(characterId ?? string.Empty);
        }

        private static string Hash(string value)
        {
            using SHA256 sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(value ?? string.Empty));
            var result = new StringBuilder(16);
            for (int i = 0; i < 8; i++) result.Append(bytes[i].ToString("x2"));
            return result.ToString();
        }
    }
}
