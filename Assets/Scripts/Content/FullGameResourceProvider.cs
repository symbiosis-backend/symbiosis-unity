using System;
using System.Collections.Generic;
using System.Linq;
using MahjongGame.Content;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using System.IO;
#endif

// One compatibility seam for existing synchronous gameplay loaders. Network work
// finishes before Entry; this class only reads already mounted local bundles.
public static class FullGameResourceProvider
{
    public static void Register() => DownloadedResources.SetProviders(Load, LoadAll);

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    private static void RegisterEditor() => Register();
#endif

    public static UnityEngine.Object Load(string path, Type type)
    {
        path = Normalize(path);
#if UNITY_EDITOR
        if (Application.isEditor)
            return UnityEngine.Resources.Load(path, type) ?? EditorAssets(path, type).FirstOrDefault();
#endif
        if (!FullGameContentService.Enabled)
            return UnityEngine.Resources.Load(path, type);
        if (!FullGameContentService.IsReady)
            return IsBootResource(path, type) ? UnityEngine.Resources.Load(path, type) : null;
        bool indexed = false;
        foreach (var entry in FullGameContentService.ResourceCandidates(path))
        {
            indexed = true;
            if (!Compatible(entry, type) || !FullGameContentService.TryGetBundle(entry.bundle, out var bundle)) continue;
            if (typeof(Component).IsAssignableFrom(type))
            {
                var prefab = bundle.LoadAsset<GameObject>(entry.assetPath);
                var component = prefab != null ? prefab.GetComponent(type) : null;
                if (component != null) return component;
            }
            else
            {
                var asset = type == typeof(Sprite) ? bundle.LoadAssetWithSubAssets<Sprite>(entry.assetPath).FirstOrDefault() : bundle.LoadAsset(entry.assetPath, type);
                if (asset != null) return asset;
            }
        }
        return indexed ? null : UnityEngine.Resources.Load(path, type);
    }

    public static UnityEngine.Object[] LoadAll(string path, Type type)
    {
        path = Normalize(path);
#if UNITY_EDITOR
        if (Application.isEditor)
        {
            var local = UnityEngine.Resources.LoadAll(path, type);
            return local.Length > 0 ? local : EditorAssets(path, type);
        }
#endif
        if (!FullGameContentService.Enabled)
            return UnityEngine.Resources.LoadAll(path, type);
        if (!FullGameContentService.IsReady)
            return IsBootResource(path, type) ? UnityEngine.Resources.LoadAll(path, type) : Array.Empty<UnityEngine.Object>();
        var result = new List<UnityEngine.Object>();
        bool indexed = false;
        foreach (var entry in FullGameContentService.MatchingResources(path))
        {
            indexed = true;
            if (Compatible(entry, type) && FullGameContentService.TryGetBundle(entry.bundle, out var bundle))
                result.AddRange(bundle.LoadAssetWithSubAssets(entry.assetPath, type));
        }
        return indexed ? result.Distinct().ToArray() : UnityEngine.Resources.LoadAll(path, type);
    }

    private static string Normalize(string path) => (path ?? string.Empty).Replace('\\', '/').Trim('/');
    private static readonly Dictionary<string, Type> assetTypes = new Dictionary<string, Type>(StringComparer.Ordinal);
    private static bool Compatible(FullGameContentResource entry, Type requested)
    {
        if (requested == typeof(UnityEngine.Object)) return true;
        if (string.IsNullOrEmpty(entry.assetType)) return false;
        if (!assetTypes.TryGetValue(entry.assetType, out var actual))
        {
            try { actual = Type.GetType(entry.assetType, false); }
            catch { actual = null; }
            assetTypes[entry.assetType] = actual;
        }
        if (actual == null) return false;
        if (requested == typeof(Sprite) && (actual == typeof(Texture2D) || actual == typeof(Sprite))) return true;
        // SVG importers can expose a GameObject as their main asset while the
        // drawable Sprite is a subasset. Load/LoadAll already query subassets;
        // do not reject that query based only on the manifest's main type.
        if (requested == typeof(Sprite) && actual == typeof(GameObject) &&
            !string.IsNullOrEmpty(entry.assetPath) &&
            entry.assetPath.EndsWith(".svg", StringComparison.OrdinalIgnoreCase)) return true;
        if (typeof(Component).IsAssignableFrom(requested) && actual == typeof(GameObject)) return true;
        return requested.IsAssignableFrom(actual);
    }
    private static bool IsBootResource(string path, Type type) =>
        path.StartsWith("Content/", StringComparison.Ordinal) || path.StartsWith("IntroSprites/", StringComparison.Ordinal) || type == typeof(Font) ||
        type == typeof(TMPro.TMP_FontAsset) || type == typeof(Shader) ||
        path == "Orbiosis/Audio/PartPickup" || path == "Mahjong/Sounds/MainButtonSound" ||
        path == "Mahjong/Sounds/MahLobby" || path == "Mahjong/Sounds/MahjongBattleButtonSound";

#if UNITY_EDITOR
    private static UnityEngine.Object[] EditorAssets(string path, Type type)
    {
        string file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library/FullGameContent/resource-index.json");
        var result = new List<UnityEngine.Object>();
        var index = File.Exists(file) ? JsonUtility.FromJson<FullGameContentManifest>(File.ReadAllText(file)) : null;
        foreach (var entry in index?.resources ?? Array.Empty<FullGameContentResource>())
        {
            if (entry.key != path && !entry.key.StartsWith(path.Length == 0 ? string.Empty : path + "/", StringComparison.Ordinal)) continue;
            result.AddRange(AssetDatabase.LoadAllAssetsAtPath(entry.assetPath).Where(o => o != null && type.IsInstanceOfType(o)));
        }
        // The main authoring project keeps migrated housing art outside Resources.
        // Resolve its existing addresses without copying assets or making network requests.
        var pilot = RemoteContentPilotManifest.Load();
        foreach (string key in pilot?.spriteAddresses ?? Array.Empty<string>())
        {
            if (key != path && !key.StartsWith(path.Length == 0 ? string.Empty : path + "/", StringComparison.Ordinal)) continue;
            string assetPath = "Assets/RemoteContent/HomeInteriors/" + Path.GetFileName(key) + ".png";
            result.AddRange(AssetDatabase.LoadAllAssetsAtPath(assetPath).Where(o => o != null && type.IsInstanceOfType(o)));
        }
        return result.Distinct().ToArray();
    }
#endif
}
