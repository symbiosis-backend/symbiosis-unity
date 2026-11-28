using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only: preserves the existing SpyGuildStation transform, navigation and PNG fallback.
    internal static class DLWWarmCircuitExteriorArt
    {
        private const string RasterPath = "DynastyLegacy/dlw_spy_guild_station_top_v1";

        internal static void Apply(RectTransform station, Image fallback)
        {
            if (station == null || fallback == null) return;
            Sprite png = global::DownloadedResources.Load<Sprite>(RasterPath);
            if (png != null) fallback.sprite = png;
            fallback.color = Color.white;
            fallback.enabled = true;
        }
    }
}
