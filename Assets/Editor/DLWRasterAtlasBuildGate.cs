using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Prevent a renamed/updated SVG from silently using an old raster layer at build time.
internal sealed class DLWRasterAtlasBuildGate : IPreprocessBuildWithReport
{
    [Serializable] private sealed class Layer
    {
        public string[] names;
        public string source, sourceSHA256, texture;
    }
    [Serializable] private sealed class Manifest { public Layer[] layers; }
    public int callbackOrder => -100;
    public void OnPreprocessBuild(BuildReport report)
    {
        ValidateForCurrentLayout();
    }

    // Exposed for an isolated snapshot check after selected Resources folders are moved.
    // It validates the same importer, hash and Sprite-alias guards as the player callback.
    public static void ValidateForCurrentLayout()
    {
        bool thin = string.Equals(Environment.GetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD"), "1", StringComparison.Ordinal) ||
            DLWRasterAtlasImporter.HasRelocatedStationAssets();
        // UBA builds content before exporting the player, so station textures can already
        // reside in DownloadedContent even without the Android-only thin-build variable.
        // ValidateProfiles resolves that moved importer and keeps the profile guard active.
        DLWRasterAtlasImporter.ValidateProfiles();
        string path = Remap("Assets/Resources/DynastyLegacy/RasterRuntimeV1/layers.json", thin);
        if (!File.Exists(path)) throw new BuildFailedException("Raster layer manifest is missing.");
        Manifest manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
        if (manifest?.layers == null) throw new BuildFailedException("Raster layer manifest is invalid.");
        foreach (Layer layer in manifest.layers)
        {
            if (layer == null || string.IsNullOrEmpty(layer.source) ||
                !layer.source.StartsWith("Assets/Resources/DynastyLegacy/", StringComparison.Ordinal)) throw new BuildFailedException("Raster layer source is invalid.");
            string source = Remap(layer.source, thin);
            if (!File.Exists(source)) throw new BuildFailedException("Raster layer source is missing: " + source);
            string hash;
            using (SHA256 sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(source)))
                    .Replace("-", "").ToLowerInvariant();
            if (!string.Equals(hash, layer.sourceSHA256, StringComparison.OrdinalIgnoreCase))
                throw new BuildFailedException("Rebake changed SVG before building: " + layer.source);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(source);
            if (sprite == null || layer.names == null || Array.IndexOf(layer.names, sprite.name) < 0)
                throw new BuildFailedException("Imported Sprite name is not mapped to raster: " + layer.source);
            if (string.IsNullOrEmpty(layer.texture) ||
                !File.Exists(Remap("Assets/Resources/" + layer.texture + ".png", thin)))
                throw new BuildFailedException("Raster atlas is missing: " + layer.texture);
        }
        Debug.Log("[DLW.RasterArt] Verified current source hashes and imported Sprite aliases for " +
                  manifest.layers.Length + " baked layers.");
    }

    private static string Remap(string resourcePath, bool thin)
    {
        const string oldRoot = "Assets/Resources/";
        const string payloadRoot = "Assets/DownloadedContent/Payload/";
        if (thin && !File.Exists(resourcePath) && resourcePath.StartsWith(oldRoot, StringComparison.OrdinalIgnoreCase))
            return payloadRoot + resourcePath.Substring(oldRoot.Length);
        return resourcePath;
    }
}
