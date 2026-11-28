using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWImperialTeleportV13Art
    {
        private const string ResourceFolder = "DynastyLegacy/ImperialTeleportV13/";
        private const int MovingLayerCount = 8;

        internal static void Apply(RectTransform platform, Image body, RectTransform capsule)
        {
            if (platform == null || body == null)
                return;

            Sprite[] layers = new Sprite[MovingLayerCount + 1];
            for (int i = 0; i < layers.Length; i++)
            {
                layers[i] = global::DownloadedResources.Load<Sprite>(ResourceFolder + "teleport_v13_" + i.ToString("000"));
                if (layers[i] == null || !DLWRasterLayerLibrary.TryResolve(layers[i], out _, out _))
                {
                    Debug.LogWarning("[DynastyLegacy] Imperial teleport raster layers are incomplete; keeping the legacy platform art.");
                    return;
                }
            }
            for (int i = 0; i < layers.Length; i++)
            {
                string resourceName = "teleport_v13_" + i.ToString("000");
                RectTransform layer = new GameObject(resourceName, typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(DLWVectorStationGraphic)).GetComponent<RectTransform>();
                layer.SetParent(platform, false);
                layer.anchorMin = Vector2.zero;
                layer.anchorMax = Vector2.one;
                layer.offsetMin = Vector2.zero;
                layer.offsetMax = Vector2.zero;

                DLWVectorStationGraphic image = layer.GetComponent<DLWVectorStationGraphic>();
                image.sprite = layers[i];
                image.color = Color.white;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            body.enabled = false;
        }
    }
}
