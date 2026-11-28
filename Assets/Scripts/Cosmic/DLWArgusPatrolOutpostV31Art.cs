using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Created automatically by DLWImperialPatrolOutpostRuntime.Create; no Inspector setup.
    public sealed class DLWArgusPatrolOutpostV31Art : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/ArgusPatrolOutpostV31";
        private const int LayerCount = 4;
        [Serializable] private sealed class Layer { public string file; }
        [Serializable] private sealed class Manifest
        {
            public int artVersion;
            public int width;
            public int height;
            public string runtimeId;
            public Layer[] layers;
        }

        private Image tintSource;
        private DLWVectorStationGraphic[] graphics;
        private Color lastTint;

        internal static void Apply(RectTransform station, Image fallback)
        {
            if (station == null || fallback == null || station.GetComponent<DLWArgusPatrolOutpostV31Art>() != null) return;
            Sprite raster = global::DownloadedResources.Load<Sprite>(Folder + "/argus_patrol_outpost_v31_raster");
            if (raster != null)
            {
                fallback.sprite = raster;
                fallback.enabled = true;
                return;
            }

            TextAsset asset = global::DownloadedResources.Load<TextAsset>(Folder + "/argus_patrol_outpost_v31_manifest");
            Manifest manifest = null;
            if (asset != null)
            {
                try { manifest = JsonUtility.FromJson<Manifest>(asset.text); }
                catch (ArgumentException) { }
            }
            Sprite[] layers = global::DownloadedResources.LoadAll<Sprite>(Folder);
            Array.Sort(layers, (a, b) => string.CompareOrdinal(a.name, b.name));
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            bool valid = manifest != null && manifest.artVersion == 31 &&
                manifest.width == 900 && manifest.height == 900 &&
                manifest.runtimeId == "ImperialPatrolOutpost" &&
                manifest.layers != null && manifest.layers.Length == LayerCount &&
                layers.Length == LayerCount && material != null;
            for (int i = 0; i < layers.Length && valid; i++)
            {
                string name = "argus_patrol_outpost_v31_" + i.ToString("D3");
                valid = manifest.layers[i] != null && manifest.layers[i].file == name + ".svg" &&
                    layers[i] != null && (layers[i].name == name || layers[i].name == name + "Sprite") &&
                    layers[i].vertices.Length > 0 && layers[i].vertices.Length < 65000;
            }
            if (!valid)
            {
                Debug.LogWarning("[DynastyLegacy] Patrol outpost v31 SVG layers unavailable; retaining original PNG fallback.");
                return;
            }
            var controller = station.gameObject.AddComponent<DLWArgusPatrolOutpostV31Art>();
            controller.tintSource = fallback;
            controller.lastTint = fallback.color;
            controller.graphics = new DLWVectorStationGraphic[LayerCount];
            for (int i = 0; i < layers.Length; i++)
            {
                RectTransform rect = new GameObject("ArgusPatrolOutpostV31_" + i.ToString("D3"), typeof(RectTransform))
                    .GetComponent<RectTransform>();
                rect.SetParent(station, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                graphic.sprite = layers[i];
                graphic.material = material;
                graphic.color = fallback.color;
                graphic.preserveAspect = true;
                graphic.raycastTarget = false;
                controller.graphics[i] = graphic;
            }
            fallback.enabled = false;
        }

        private void LateUpdate()
        {
            // Gate damage/repair continues to tint its original Graphic; relay only changes.
            if (tintSource == null || graphics == null || tintSource.color == lastTint) return;
            lastTint = tintSource.color;
            foreach (var graphic in graphics)
                if (graphic != null) graphic.color = lastTint;
        }
    }
}
