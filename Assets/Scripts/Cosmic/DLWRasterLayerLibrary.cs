using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    // Authored SVG remains the source identity. Baked atlas quads preserve its full viewport.
    internal static class DLWRasterLayerLibrary
    {
        [Serializable] internal sealed class Layer
        {
            public string[] names;
            public string texture;
            public float cropX, cropY, cropWidth, cropHeight;
            public float uvX, uvY, uvWidth, uvHeight;
            public bool empty;
        }
        [Serializable] private sealed class Manifest { public Layer[] layers; }
        private static Dictionary<string, Layer> layers;
        private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            layers = null;
            textures.Clear();
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }
        private static void OnSceneUnloaded(Scene scene) => textures.Clear();

        internal static bool TryResolve(Sprite sprite, out Layer layer, out Texture2D texture)
        {
            layer = null;
            texture = null;
            if (sprite == null) return false;
            if (layers == null)
            {
                layers = new Dictionary<string, Layer>(StringComparer.Ordinal);
                TextAsset asset = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/RasterRuntimeV1/layers");
                Manifest manifest = asset != null ? JsonUtility.FromJson<Manifest>(asset.text) : null;
                if (manifest?.layers != null)
                    foreach (Layer item in manifest.layers)
                        if (item?.names != null)
                            foreach (string name in item.names)
                                layers.Add(name, item);
            }
            if (!layers.TryGetValue(sprite.name, out layer)) return false;
            if (layer.empty) return true;
            if (!textures.TryGetValue(layer.texture, out texture))
            {
                texture = global::DownloadedResources.Load<Texture2D>(layer.texture);
                if (texture != null) textures.Add(layer.texture, texture);
            }
            if (texture != null) return true;
            Debug.LogError("[DynastyLegacy] Missing baked raster atlas: " + layer.texture);
            layer = null;
            return false;
        }
    }
}
