using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Authored exterior56; preserves the existing Blind Beacon station identity and geometry.
    internal static class DLWBlindBeaconExteriorArt
    {
        private const string VectorFolder = "DynastyLegacy/BlindBeaconExteriorV56";
        private const int LayerCount = 14;

        internal static void Apply(RectTransform station, Image fallback)
        {
            Sprite png = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_blind_beacon_exterior_v56");
            if (png != null)
            {
                fallback.sprite = png;
                fallback.color = Color.white;
                fallback.enabled = true;
                return;
            }

            fallback.color = Color.white;
            Sprite[] layers = global::DownloadedResources.LoadAll<Sprite>(VectorFolder);
            Array.Sort(layers, (left, right) => string.CompareOrdinal(left.name, right.name));
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            bool valid = layers.Length == LayerCount && material != null;
            for (int i = 0; i < layers.Length && valid; i++)
            {
                Sprite layer = layers[i];
                string expected = "blind_beacon_layer_" + i.ToString("D3");
                valid = layer != null && (layer.name == expected || layer.name == expected + "Sprite") &&
                    layer.vertices.Length > 0 && layer.vertices.Length < 65000;
            }
            if (!valid)
            {
                Debug.LogWarning("[DynastyLegacy] Blind Beacon vector layers are not ready; using exterior PNG fallback.");
                return;
            }
            foreach (Sprite layer in layers)
            {
                RectTransform rect = new GameObject("BlindBeacon_" + layer.name, typeof(RectTransform))
                    .GetComponent<RectTransform>();
                rect.SetParent(station, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                DLWVectorStationGraphic graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                graphic.sprite = layer;
                graphic.material = material;
                graphic.color = Color.white;
                graphic.preserveAspect = true;
                graphic.raycastTarget = false;
            }
            fallback.enabled = false;
        }
    }
}
