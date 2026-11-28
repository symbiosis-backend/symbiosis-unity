#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets.ResourceLocators;

// Content bundles only: these entry points never invoke BuildPipeline.BuildPlayer.
public static class DLWHomeContentBuild
{
    public const string Label = "dlw-home-interiors-v1";
    public const string Version = "home-interiors-v1";
    public static readonly string[] Addresses =
    {
        "DynastyLegacy/UI/dlw_home_entry_interior_v30",
        "DynastyLegacy/UI/dlw_home_management_interior_v82",
        "DynastyLegacy/UI/dlw_personal_storage_interior_v71",
        "DynastyLegacy/UI/dlw_home_management_empty_shelf_v1",
        "DynastyLegacy/dlw_lastlight_rest_interior_v117",
        "DynastyLegacy/dlw_slums_hygiene_interior_v173"
    };

    [MenuItem("Symbiosis/Content/Configure Home Download")]
    public static void Configure()
    {
        RemoteContentAddressablesSetup.ConfigureRemoteContent();
        AddressableAssetSettings settings = RemoteContentAddressablesSetup.GetOrCreateSettings();
        settings.EnableJsonCatalog = false;
        settings.OverridePlayerVersion = Version;
        settings.CatalogRequestsTimeout = 30;
        AddressableAssetGroup group = settings.FindGroup("RemoteContent");
        var schema = group.GetSchema<BundledAssetGroupSchema>();
        schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
        schema.Timeout = 60;
        schema.RetryCount = 2;
        schema.UseAssetBundleCache = true;
        schema.UseAssetBundleCrc = true;
        foreach (string address in Addresses)
        {
            string path = "Assets/RemoteContent/HomeInteriors/" + Path.GetFileName(address) + ".png";
            if (!File.Exists(path)) throw new FileNotFoundException("Remote home sprite missing", path);
            if (File.Exists("Assets/Resources/" + address + ".png"))
                throw new InvalidOperationException("Remote sprite is still duplicated in Resources: " + address);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid)) throw new InvalidOperationException("Sprite has not imported: " + path);
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
            entry.address = address;
            entry.SetLabel(Label, true, true);
        }
        EditorUtility.SetDirty(settings);
        EditorUtility.SetDirty(group);
        AssetDatabase.SaveAssets();
        Debug.Log("[DLW.HomeContent] Configured " + Addresses.Length + " sprites; cached local Resources duplicates forbidden.");
    }

    [MenuItem("Symbiosis/Content/Build Home Download for Unity Windows")]
    public static void BuildForEditor() => Build(BuildTarget.StandaloneWindows64);

    [MenuItem("Symbiosis/Content/Build Home Download for Android")]
    public static void BuildForAndroid() => Build(BuildTarget.Android);

    [MenuItem("Symbiosis/Content/Validate Home Catalogs")]
    public static void ValidateCatalogs()
    {
        foreach (string platform in new[] { "StandaloneWindows64", "Android" })
        {
            string folder = Path.GetFullPath("ServerData/content/" + Version + "/" + platform);
            // Addressables 2.9 exposes its binary deserializer internally.
            Type type = typeof(ContentCatalogData);
            var load = type.GetMethod("LoadFromFile", BindingFlags.Static | BindingFlags.NonPublic, null, new[] { typeof(string), typeof(bool) }, null);
            var create = type.GetMethod("CreateCustomLocator", BindingFlags.Instance | BindingFlags.NonPublic);
            if (load == null || create == null) throw new InvalidOperationException("Addressables binary validation API changed.");
            object catalog = load.Invoke(null, new object[] { Path.Combine(folder, "catalog.bin"), true });
            var locator = (IResourceLocator)create.Invoke(catalog, new object[] { Version, Version });
            string prefix = "https://dlsymbiosis.com/downloads/content/" + Version + "/" + platform + "/";
            foreach (string address in Addresses)
            {
                if (!locator.Locate(address, typeof(Sprite), out var locations) || locations.Count == 0)
                    throw new InvalidOperationException("Catalog missing Sprite location: " + address);
                foreach (var location in locations)
                foreach (var dependency in location.Dependencies)
                {
                    if (!dependency.InternalId.StartsWith(prefix, StringComparison.Ordinal))
                        throw new InvalidOperationException("Unexpected remote bundle URL: " + dependency.InternalId);
                    if (!File.Exists(Path.Combine(folder, Path.GetFileName(dependency.InternalId))))
                        throw new FileNotFoundException("Catalog dependency missing", dependency.InternalId);
                }
            }
            Debug.Log("[DLW.HomeContent] CATALOG_VERIFY_SUCCESS " + platform + " sprites=" + Addresses.Length);
        }
    }

    private static void Build(BuildTarget target)
    {
        if (EditorUserBuildSettings.activeBuildTarget != target)
            throw new InvalidOperationException("Switch the build target before invoking this content-only build: " + target);
        Configure();
        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
        if (!string.IsNullOrEmpty(result.Error)) throw new InvalidOperationException(result.Error);
        string folder = Path.GetFullPath("ServerData/content/" + Version + "/" + target);
        string catalog = Path.Combine(folder, "catalog_" + Version + ".bin");
        string hash = Path.Combine(folder, "catalog_" + Version + ".hash");
        if (!File.Exists(catalog) || !File.Exists(hash))
            throw new FileNotFoundException("Content catalog was not generated in " + folder);
        File.Copy(catalog, Path.Combine(folder, "catalog.bin"), true);
        File.Copy(hash, Path.Combine(folder, "catalog.hash"), true);
        File.WriteAllText(Path.Combine(folder, "content-build.json"), JsonUtility.ToJson(new ContentReceipt
        { version = Version, platform = target.ToString(), label = Label, addresses = Addresses }, true));
        if (target == BuildTarget.StandaloneWindows64) VerifyEditorBundles(folder);
        Debug.Log("[DLW.HomeContent] CONTENT_ONLY_SUCCESS " + target + " " + folder);
    }

    private static void VerifyEditorBundles(string folder)
    {
        int sprites = 0;
        foreach (string file in Directory.GetFiles(folder, "*.bundle", SearchOption.AllDirectories))
        {
            AssetBundle bundle = AssetBundle.LoadFromFile(file);
            if (bundle == null) throw new InvalidOperationException("Cannot open Windows content bundle: " + file);
            try { sprites += bundle.LoadAllAssets<Sprite>().Length; }
            finally { bundle.Unload(true); }
        }
        if (sprites < Addresses.Length)
            throw new InvalidOperationException("Missing sprite subassets in Windows bundle: " + sprites);
        Debug.Log("[DLW.HomeContent] WINDOWS_BUNDLE_VERIFY sprites=" + sprites);
    }

    [Serializable] private sealed class ContentReceipt
    {
        public string version, platform, label;
        public string[] addresses;
    }
}
#endif
