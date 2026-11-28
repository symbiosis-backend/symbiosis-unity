using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Authored exterior108; preserves the station's existing navigation and transform.
    internal static class DLWLastLightExteriorArt
    {
        internal const string StationId = "DerelictHabitat_1";
        internal static void Apply(RectTransform station, Image fallback)
        {
            Sprite png = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_last_light_exterior_v108");
            if (png != null) fallback.sprite = png;
            fallback.color = Color.white;
            fallback.enabled = true;
        }

        internal static Vector3 PadLocalPosition(RectTransform station)
        {
            // SVG(864,457) in1200x800 -> centred Unity coordinates(264,-57).
            return new Vector3(station.rect.width * .22f, station.rect.height * -.07125f, 0f);
        }
    }
}
