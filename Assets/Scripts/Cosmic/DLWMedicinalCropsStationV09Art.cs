using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Authored medicinal-crops station v09; preserves the existing station root and mechanics.
    internal static class DLWMedicinalCropsStationV09Art
    {
        internal const string StationId = "FarmlandsStation_02_MedicinalCrops";
        private const string VectorFolder = "DynastyLegacy/MedicinalCropsStationV09";
        private const int LayerCount = 25;

        [Serializable]
        private sealed class ManifestLayer
        {
            public string file;
        }

        [Serializable]
        private sealed class Manifest
        {
            public int artVersion;
            public int width;
            public int height;
            public string runtimeId;
            public ManifestLayer[] layers;
        }

        internal static void Apply(RectTransform station, Image fallback)
        {
            if (station == null || fallback == null) return;
            Sprite raster = global::DownloadedResources.Load<Sprite>(VectorFolder + "/medicinal_crops_v09_raster");
            if (raster != null)
            {
                fallback.sprite = raster;
                fallback.enabled = true;
                return;
            }

            Manifest manifest = null;
            TextAsset manifestAsset = global::DownloadedResources.Load<TextAsset>(VectorFolder + "/medicinal_crops_v09_manifest");
            if (manifestAsset != null)
            {
                try { manifest = JsonUtility.FromJson<Manifest>(manifestAsset.text); }
                catch (ArgumentException) { }
            }

            Sprite[] layers = global::DownloadedResources.LoadAll<Sprite>(VectorFolder);
            Array.Sort(layers, (left, right) => string.CompareOrdinal(left.name, right.name));
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            bool valid = manifest != null && manifest.artVersion == 9 &&
                manifest.width == 1600 && manifest.height == 1600 &&
                manifest.runtimeId == StationId && manifest.layers != null &&
                manifest.layers.Length == LayerCount && layers.Length == LayerCount && material != null;
            for (int i = 0; i < layers.Length && valid; i++)
            {
                Sprite layer = layers[i];
                string expected = "medicinal_crops_v09_" + i.ToString("D3");
                valid = manifest.layers[i] != null && manifest.layers[i].file == expected + ".svg" &&
                    layer != null && (layer.name == expected || layer.name == expected + "Sprite") &&
                    layer.vertices.Length > 0 && layer.vertices.Length < 65000;
            }
            if (!valid)
            {
                Debug.LogWarning("[DynastyLegacy] Medicinal-crops station v09 vector layers are unavailable or invalid; using preserved PNG fallback.");
                return;
            }

            foreach (Sprite layer in layers)
            {
                RectTransform rect = new GameObject("MedicinalCropsV09_" + layer.name, typeof(RectTransform))
                    .GetComponent<RectTransform>();
                rect.SetParent(station, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                DLWVectorStationGraphic graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                graphic.sprite = layer;
                graphic.material = material;
                graphic.color = fallback.color;
                graphic.preserveAspect = true;
                graphic.raycastTarget = false;
            }
            fallback.enabled = false;
        }
    }
}
