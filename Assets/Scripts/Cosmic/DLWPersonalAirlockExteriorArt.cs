using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Authored SVG28. This replaces presentation only, not navigation or hangar state.
    internal static class DLWPersonalAirlockExteriorArt
    {
        private const string FallbackPath = "DynastyLegacy/dlw_personal_airlock_manual_v28";
        private const string OriginalPath = "DynastyLegacy/dlw_env_slums_personal_airlock_v1";

        internal static Sprite LoadFallbackSprite()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(FallbackPath);
            return sprite != null ? sprite : global::DownloadedResources.Load<Sprite>(OriginalPath);
        }

        internal static void Apply(Image fallback)
        {
            if (fallback == null) return;
            Sprite png = LoadFallbackSprite();
            if (png != null) fallback.sprite = png;
            fallback.color = Color.white;
            fallback.enabled = true;
        }
    }
}
