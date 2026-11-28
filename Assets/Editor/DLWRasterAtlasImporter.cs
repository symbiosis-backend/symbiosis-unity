using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Only the new migration atlases. Existing source/import settings are not rewritten.
internal sealed class DLWRasterAtlasImporter : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/DynastyLegacy/RasterRuntimeV1/";
    private const string StationList = "Assets/Editor/DLWRasterStationImportPaths.json";
    [Serializable] private sealed class Paths { public string[] paths; }
    private static HashSet<string> stationPaths;
    private static DateTime listWriteTime;
    private static HashSet<string> StationPaths
    {
        get
        {
            DateTime writeTime = File.Exists(StationList) ? File.GetLastWriteTimeUtc(StationList) : DateTime.MinValue;
            if (stationPaths == null || listWriteTime != writeTime)
            {
                Paths list = File.Exists(StationList) ? JsonUtility.FromJson<Paths>(File.ReadAllText(StationList)) : null;
                stationPaths = new HashSet<string>(list?.paths ?? Array.Empty<string>(), StringComparer.Ordinal);
                listWriteTime = writeTime;
            }
            return stationPaths;
        }
    }
    private void OnPreprocessTexture()
    {
        bool atlas = assetPath.StartsWith(Folder) && assetPath.EndsWith(".png");
        if (!atlas && !StationPaths.Contains(assetPath)) return;
        Configure((TextureImporter)assetImporter, atlas);
    }
    private static void Configure(TextureImporter importer, bool atlas)
    {
        importer.textureType = atlas ? TextureImporterType.Default : TextureImporterType.Sprite;
        if (!atlas) importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaSource = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = true;
        importer.isReadable = false;
        // No automatic atlas mips: they can blend unrelated animated layers.
        importer.mipmapEnabled = !atlas;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
        {
            name = "Android", overridden = true, maxTextureSize = 2048,
            format = TextureImporterFormat.ASTC_6x6, compressionQuality = 75
        });
    }
    [InitializeOnLoadMethod]
    private static void Schedule() => EditorApplication.delayCall += Ensure;
    internal static bool ProfileMatches(TextureImporter importer, bool atlas)
    {
        if (importer == null) return false;
        TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
        return importer.textureType == (atlas ? TextureImporterType.Default : TextureImporterType.Sprite) &&
            (atlas || importer.spriteImportMode == SpriteImportMode.Single) &&
            importer.mipmapEnabled == !atlas && !importer.isReadable &&
            importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.alphaIsTransparency &&
            importer.wrapMode == TextureWrapMode.Clamp && importer.filterMode == FilterMode.Bilinear &&
            importer.maxTextureSize == 2048 && importer.textureCompression == TextureImporterCompression.CompressedHQ &&
            android.overridden && android.format == TextureImporterFormat.ASTC_6x6 &&
            android.maxTextureSize == 2048 && android.compressionQuality == 75;
    }
    internal static void ValidateProfiles()
    {
        foreach (string path in StationPaths)
            if (!ProfileMatches(AssetImporter.GetAtPath(path) as TextureImporter, false))
                throw new UnityEditor.Build.BuildFailedException("Station raster import profile is stale: " + path);
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!ProfileMatches(AssetImporter.GetAtPath(path) as TextureImporter, true))
                throw new UnityEditor.Build.BuildFailedException("Animation atlas import profile is stale: " + path);
        }
    }
    internal static void Ensure()
    {
        string[] atlasGuids = AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))
            ? AssetDatabase.FindAssets("t:Texture2D", new[] { Folder.TrimEnd('/') }) : Array.Empty<string>();
        foreach (string guid in atlasGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (ProfileMatches(importer, true)) continue;
            Configure(importer, true);
            importer.SaveAndReimport();
        }
        foreach (string path in StationPaths)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            if (ProfileMatches(importer, false)) continue;
            Configure(importer, false);
            importer.SaveAndReimport();
        }
    }
}
