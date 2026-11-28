#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using MahjongGame.Content;
using UnityEngine;

// Build-time regression guard for SVG Sprite subassets in downloaded bundles.
public static class FullGameResourceCompatibilityCheck
{
    public static void BuildThinTestApkWithPublishedContent()
    {
        Validate();
        FullGameContentBuild.BuildThinTestApkWithPublishedContent();
    }

    public static void Validate()
    {
        Check(typeof(GameObject), "art.svg", typeof(Sprite), true);
        Check(typeof(GameObject), "art.SVG", typeof(Sprite), true);
        Check(typeof(Texture2D), "art.png", typeof(Sprite), true);
        Check(typeof(Sprite), "art.asset", typeof(Sprite), true);
        Check(typeof(GameObject), "object.prefab", typeof(Sprite), false);
        Check(typeof(AudioClip), "audio.wav", typeof(Sprite), false);
        Check(typeof(GameObject), "object.prefab", typeof(Transform), true);
        string path = "ServerData/content/full-game-v1/Android/manifest.json";
        var manifest = JsonUtility.FromJson<FullGameContentManifest>(File.ReadAllText(path));
        var svgEntries = manifest.resources.Where(entry =>
            entry.key.StartsWith("DynastyLegacy/FirstPageV08/", StringComparison.Ordinal) &&
            entry.assetPath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (svgEntries.Length == 0) throw new InvalidOperationException("No published language SVG entries found.");
        foreach (var entry in svgEntries)
            if (!Compatible(entry, typeof(Sprite)))
                throw new InvalidOperationException("Published language SVG rejected: " + entry.key);
        Debug.Log("[FullGameResourceCompatibilityCheck] PASS cases=7 publishedLanguageSvg=" + svgEntries.Length +
            ". Metadata/type checks only; device rendering still requires verification.");
    }

    private static void Check(Type actual, string path, Type requested, bool expected)
    {
        var entry = new FullGameContentResource { assetType = actual.AssemblyQualifiedName, assetPath = path };
        if (Compatible(entry, requested) != expected)
            throw new InvalidOperationException("Resource compatibility failed: " + actual.Name + " " + path + " -> " + requested.Name);
    }

    private static bool Compatible(FullGameContentResource entry, Type requested)
    {
        var method = typeof(FullGameResourceProvider).GetMethod("Compatible", BindingFlags.Static | BindingFlags.NonPublic);
        if (method == null) throw new MissingMethodException("FullGameResourceProvider.Compatible");
        return (bool)method.Invoke(null, new object[] { entry, requested });
    }
}
#endif
