#if UNITY_EDITOR
// Full thin-client content builder. This file is deliberately Editor-only: it moves
// project assets only in an isolated release snapshot and never builds a player except
// through the explicit BuildThinTestApk entry point below.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FullGameContentBuild
{
    public const string Version = "full-game-v1";
    private const string ResourcesRoot = "Assets/Resources";
    // Must not contain a Resources segment: Unity embeds every such folder in the player.
    private const string DownloadedRoot = "Assets/DownloadedContent/Payload";
    private const string OutputRoot = "ServerData/content/" + Version;
    private const string StatePath = "Library/FullGameContentBuild/original-scenes.json";
    private const int ChunkBytes = 32 * 1024 * 1024;
    private const long UnexpectedLocalBulkLimitBytes = 100L * 1024L * 1024L;
    private static readonly string[] EarlySoundKeys =
    {
        "Orbiosis/Audio/PartPickup", "Mahjong/Sounds/MainButtonSound", "Mahjong/Sounds/MahLobby", "Mahjong/Sounds/MahjongBattleButtonSound"
    };
    private static readonly HashSet<string> BuildGeneratedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "PerformanceTestRunInfo", "PerformanceTestRunSettings"
    };

    [MenuItem("Symbiosis/Content/Configure Full Thin Client")]
    public static void ConfigureFullThinClient() => Prepare();

    [MenuItem("Symbiosis/Content/Build Full Download for Windows")]
    public static void BuildWindows() => BuildFor(BuildTarget.StandaloneWindows64);

    [MenuItem("Symbiosis/Content/Build Full Download for Android")]
    public static void BuildAndroid() => BuildFor(BuildTarget.Android);

    [MenuItem("Symbiosis/Content/Build Full Download for iOS")]
    public static void BuildIos() => BuildFor(BuildTarget.iOS);

    // Intended for a disposable, isolated snapshot. AndroidCiBuild performs the player build.
    [MenuItem("Symbiosis/Content/Build Thin Test APK")]
    public static void BuildThinTestApk()
    {
        Prepare();
        BuildFor(BuildTarget.Android);
        ValidateLayout();
        WriteThinSizeReceipt();
        string originalThinBuild = Environment.GetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD");
        try
        {
            Environment.SetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD", "1");
            AndroidCiBuild.BuildDeviceTestApk();
        }
        finally { Environment.SetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD", originalThinBuild); }
    }

    // Code/loading-screen-only update: preserve the published bundle manifest and
    // hash cache so an installed client can resume its existing first download.
    public static void BuildThinTestApkWithPublishedContent()
    {
        Prepare();
        ValidateLayout();
        WriteThinSizeReceipt();
        AndroidCiBuild.BuildDeviceTestApk();
    }

    // Production player-only release. Published bundles are deliberately reused:
    // rebuilding them would invalidate the existing full-game-v1 download cache.
    public static void BuildThinPlayReleaseWithPublishedContent()
    {
        FullGameResourceCompatibilityCheck.Validate();
        Prepare();
        ValidateLayout();
        WriteThinSizeReceipt();
        string originalThinBuild = Environment.GetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD");
        try
        {
            Environment.SetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD", "1");
            AndroidCiBuild.BuildAab();
        }
        finally
        {
            Environment.SetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD", originalThinBuild);
        }
    }

    [MenuItem("Symbiosis/Content/Validate Full Thin Client")]
    public static void Validate() => ValidateLayout();

    // Called immediately before an iOS player export. It intentionally does not migrate
    // assets or rebuild bundles: an iOS player must consume a previously published,
    // versioned iOS pack set from its isolated release snapshot.
    public static void PrepareIosPlayerExport()
    {
        AssertIsolatedSnapshotForPlayerExport();
        EnsureEmbeddedManifest();
        ValidateLayout();
        ValidateExistingContent(BuildTarget.iOS);
    }

    // Read-only verification for a completed Windows content directory. This deliberately
    // does not Prepare, migrate, change Build Settings, or call BuildAssetBundles.
    [MenuItem("Symbiosis/Content/Validate Existing Windows Full Download")]
    public static void ValidateExistingWindows()
    {
        string folder = ValidateExistingContent(BuildTarget.StandaloneWindows64);
        string manifestPath = Path.Combine(folder, "manifest.json");
        PublicManifest manifest = JsonUtility.FromJson<PublicManifest>(File.ReadAllText(manifestPath));
        var map = new BuildMap();
        map.resources.AddRange(manifest.resources);
        map.scenes.AddRange(manifest.scenes);
        VerifyWindowsBundles(folder, map);
    }

    [MenuItem("Symbiosis/Content/Validate Existing iOS Full Download")]
    public static void ValidateExistingIos() => ValidateExistingContent(BuildTarget.iOS);

    private static void Prepare()
    {
        AssertIsolatedBuild();
        SceneState sceneState = ReadOrCaptureOriginalScenes();
        // Raster import settings can generate/reimport Resources assets. Do it once, before
        // the first migration only; later platform builds must not repopulate Resources.
        if (!AssetDatabase.IsValidFolder(DownloadedRoot))
        {
            DLWRasterAtlasImporter.Ensure();
            DLWRasterAtlasImporter.ValidateProfiles();
        }
        EnsureBootstrapScene();
        EnsureEmbeddedManifest();
        RestoreNewCoreResourcesFromPayload();
        // The editor-side Resources wrapper can consult this before OnValidate observes moves.
        WriteEditorResourceIndex(ResourcesRoot, sceneState);
        MoveBulkResources();
        ConfigurePlayerStripping();
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/ContentBootstrap.unity", true) };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        ValidateLayout();
        WriteThinSizeReceipt();
    }

    private static void BuildFor(BuildTarget target)
    {
        Prepare();
        if (EditorUserBuildSettings.activeBuildTarget != target)
            throw new InvalidOperationException("Switch Unity's active target before content build: " + target);

        string output = Path.GetFullPath(Path.Combine(OutputRoot, target.ToString()));
        Directory.CreateDirectory(output);
        BuildMap map = CreateBuildMap(ReadOrCaptureOriginalScenes());
        AssetBundleManifest bundleManifest = BuildPipeline.BuildAssetBundles(output, map.Builds.ToArray(),
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode |
            BuildAssetBundleOptions.DisableLoadAssetByFileName | BuildAssetBundleOptions.DisableLoadAssetByFileNameWithExtension,
            target);
        if (bundleManifest == null) throw new InvalidOperationException("BuildAssetBundles returned no manifest.");
        WriteManifest(output, target, map, bundleManifest);
        if (target == BuildTarget.StandaloneWindows64) VerifyWindowsBundles(output, map);
        Debug.Log("[FullGameContentBuild] CONTENT_ONLY_SUCCESS " + target + " " + output);
    }

    private static void AssertIsolatedBuild()
    {
        string root = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
        if (!IsCloudBuildBatch() && !IsReleaseSnapshot(root))
            throw new InvalidOperationException("Full content migration is allowed only in an isolated -release- snapshot or Unity Build Automation batch context: " + root);
    }

    private static void AssertIsolatedSnapshotForPlayerExport()
    {
        string root = Directory.GetParent(Application.dataPath).FullName.Replace('\\', '/');
        if (!IsCloudBuildBatch() && !IsReleaseSnapshot(root))
            throw new InvalidOperationException("iOS thin export is allowed only from an isolated release snapshot, never the authored main project: " + root);
    }

    private static bool IsReleaseSnapshot(string root)
    {
        string snapshotName = Path.GetFileName(root.TrimEnd('/'));
        return snapshotName.IndexOf("-release-", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsCloudBuildBatch()
    {
#if UNITY_CLOUD_BUILD
        return Application.isBatchMode;
#else
        return false;
#endif
    }

    private static SceneState ReadOrCaptureOriginalScenes()
    {
        if (File.Exists(StatePath))
        {
            SceneState saved = JsonUtility.FromJson<SceneState>(File.ReadAllText(StatePath));
            if (saved != null && saved.scenes != null && saved.scenes.Length > 0) return saved;
        }
        SceneState state = new SceneState { scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray() };
        if (state.scenes.Length == 0) throw new InvalidOperationException("No enabled gameplay scenes in original Build Settings.");
        Directory.CreateDirectory(Path.GetDirectoryName(StatePath));
        File.WriteAllText(StatePath, JsonUtility.ToJson(state, true));
        return state;
    }

    private static void EnsureBootstrapScene()
    {
        const string path = "Assets/Scenes/ContentBootstrap.unity";
        Scene bootstrap;
        if (File.Exists(path))
        {
            bootstrap = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            if (UnityEngine.Object.FindAnyObjectByType<MahjongGame.Content.FullGameContentBoot>() == null)
            {
                new GameObject("FullGameContentBoot").AddComponent(typeof(MahjongGame.Content.FullGameContentBoot));
            }
        }
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            bootstrap = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("FullGameContentBoot").AddComponent(typeof(MahjongGame.Content.FullGameContentBoot));
        }
        CopyCanonicalEntryIntro(bootstrap);
        EditorSceneManager.SaveScene(bootstrap, path);
    }

    // The intro has authored inspector tuning and direct sprite references. Preserve the
    // canonical Entry component verbatim instead of allowing a runtime AddComponent default.
    private static void CopyCanonicalEntryIntro(Scene bootstrap)
    {
        const string entryPath = "Assets/Scenes/Entry.unity";
        if (!File.Exists(entryPath)) throw new FileNotFoundException("Canonical Entry scene missing", entryPath);
        Scene sourceScene = EditorSceneManager.OpenScene(entryPath, OpenSceneMode.Additive);
        try
        {
            MahjongGame.EntryCinematicIntro source = sourceScene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MahjongGame.EntryCinematicIntro>(true)).FirstOrDefault();
            if (source == null) throw new InvalidOperationException("Entry scene has no EntryCinematicIntro to preserve.");
            MahjongGame.EntryCinematicIntro target = bootstrap.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MahjongGame.EntryCinematicIntro>(true)).FirstOrDefault();
            if (target == null)
            {
                GameObject host = bootstrap.GetRootGameObjects().FirstOrDefault(root => root.GetComponent<MahjongGame.Content.FullGameContentBoot>() != null);
                if (host == null) throw new InvalidOperationException("ContentBootstrap has no FullGameContentBoot host.");
                target = host.AddComponent<MahjongGame.EntryCinematicIntro>();
            }
            EditorUtility.CopySerialized(source, target);
            EditorSceneManager.MarkSceneDirty(bootstrap);
        }
        finally { EditorSceneManager.CloseScene(sourceScene, true); }
    }

    private static void EnsureEmbeddedManifest()
    {
        const string path = "Assets/Resources/Content/full-game-content.json";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var config = new EmbeddedConfig
        {
            version = Version,
            windowsManifestUrl = "https://dlsymbiosis.com/downloads/content/full-game-v1/StandaloneWindows64/manifest.json",
            androidManifestUrl = "https://dlsymbiosis.com/downloads/content/full-game-v1/Android/manifest.json",
            iosManifestUrl = "https://dlsymbiosis.com/downloads/content/full-game-v1/iOS/manifest.json",
            entryScene = "Entry"
        };
        File.WriteAllText(path, JsonUtility.ToJson(config, true));
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
    }

    private static void MoveBulkResources()
    {
        List<string> resources = EnumerateResourceAssets(ResourcesRoot).ToList();
        AssertNoAmbiguousResourceKeys(resources, "before migration");
        HashSet<string> keep = FindCoreResources(resources);
        var moved = new List<MigrationEntry>();
        List<string> bulk = resources.Where(x => !keep.Contains(x)).OrderBy(x => x, StringComparer.Ordinal).ToList();
        // Let AssetDatabase import destination folders before its GUID-preserving moves.
        foreach (string path in bulk)
            Directory.CreateDirectory(Path.GetDirectoryName(DownloadedRoot + "/" + path.Substring(ResourcesRoot.Length).TrimStart('/')));
        AssetDatabase.Refresh();
        foreach (string path in bulk)
        {
            string relative = path.Substring(ResourcesRoot.Length).TrimStart('/');
            string destination = DownloadedRoot + "/" + relative;
            string error = AssetDatabase.MoveAsset(path, destination);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException("Cannot migrate " + path + ": " + error);
            moved.Add(new MigrationEntry { key = ResourceKey(path), source = path, destination = destination, guid = AssetDatabase.AssetPathToGUID(destination) });
        }
        if (moved.Count > 0)
        {
            Directory.CreateDirectory(Path.GetFullPath(OutputRoot));
            File.WriteAllText(Path.GetFullPath(Path.Combine(OutputRoot, "resource-migration-receipt.json")), JsonUtility.ToJson(new MigrationReceipt { version = Version, moved = moved.ToArray() }, true));
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }

    // Core rules can grow after an initial isolated migration. Move, never copy, so the
    // original .meta GUID and all serialized references remain authoritative.
    private static void RestoreNewCoreResourcesFromPayload()
    {
        List<string> payload = EnumerateResourceAssets(DownloadedRoot).ToList();
        if (payload.Count == 0) return;
        List<string> all = EnumerateResourceAssets(ResourcesRoot).Concat(payload).ToList();
        HashSet<string> core = FindCoreResources(all);
        List<string> restore = payload.Where(core.Contains).OrderBy(path => path, StringComparer.Ordinal).ToList();
        if (restore.Count == 0) return;
        foreach (string source in restore)
            Directory.CreateDirectory(Path.GetDirectoryName(ResourcesRoot + "/" + source.Substring(DownloadedRoot.Length).TrimStart('/')));
        AssetDatabase.Refresh();
        foreach (string source in restore)
        {
            string destination = ResourcesRoot + "/" + source.Substring(DownloadedRoot.Length).TrimStart('/');
            if (AssetDatabase.LoadMainAssetAtPath(destination) != null)
                throw new InvalidOperationException("Cannot restore core asset because a different local asset already occupies " + destination + ". Resolve the GUID conflict instead of copying it.");
            string error = AssetDatabase.MoveAsset(source, destination);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException("Cannot restore new core resource " + source + ": " + error);
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static HashSet<string> FindCoreResources(List<string> resources)
    {
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in resources)
        {
            string key = ResourceKey(path);
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (BuildGeneratedKeys.Contains(key) || key.StartsWith("Content/", StringComparison.OrdinalIgnoreCase) || key.StartsWith("IntroSprites/", StringComparison.OrdinalIgnoreCase) || key.StartsWith("DynastyLegacy/WideLogoV05/", StringComparison.OrdinalIgnoreCase) || key == "DynastyLegacy/UI/MainMenuTitleGlint" || key == "DynastyLegacy/UI/ImperialCardAtlas/window-frame-slums" || key == "DynastyLegacy/UI/SlumsQuestJournalV01/button" || EarlySoundKeys.Contains(key) ||
                key == "DynastyLegacy/CharacterSelectionV01/card-shell" ||
                type == typeof(Font) || type == typeof(TMP_FontAsset) || type == typeof(TMP_Settings) || type == typeof(Shader)) keep.Add(path);
        }
        // A retained font/config may reference Materials, textures or other Resources.
        bool changed;
        do
        {
            changed = false;
            foreach (string dep in keep.ToArray().SelectMany(path => AssetDatabase.GetDependencies(path, true)).Where(IsUnderContentRoots).ToArray())
                if (keep.Add(dep)) changed = true;
        } while (changed);
        return keep;
    }

    private static BuildMap CreateBuildMap(SceneState scenes)
    {
        var paths = EnumerateResourceAssets(DownloadedRoot).OrderBy(ResourceKey, StringComparer.Ordinal).ThenBy(path => path, StringComparer.Ordinal).ToList();
        AssertNoAmbiguousResourceKeys(paths, "after migration");
        var map = new BuildMap();
        foreach (ResourceChunk chunk in BuildResourceChunks(paths))
            AddResourceBundle(map, chunk.name, chunk.assets);
        AddHomeBundle(map);
        map.Builds.Add(new AssetBundleBuild { assetBundleName = "scenes", assetBundleVariant = "bundle", assetNames = scenes.scenes });
        foreach (string scene in scenes.scenes)
            if (!File.Exists(scene)) throw new FileNotFoundException("Original gameplay scene disappeared", scene);

        foreach (string scene in scenes.scenes)
            map.scenes.Add(new SceneItem { name = Path.GetFileNameWithoutExtension(scene), path = scene.ToLowerInvariant(), bundle = "scenes.bundle" });
        return map;
    }

    private static void AddResourceBundle(BuildMap map, string bundle, List<string> assets)
    {
        map.Builds.Add(new AssetBundleBuild { assetBundleName = bundle, assetBundleVariant = "bundle", assetNames = assets.ToArray() });
        foreach (string asset in assets)
            map.resources.Add(ResourceEntry(ResourceKey(asset), asset, bundle + ".bundle"));
    }

    private static void AddHomeBundle(BuildMap map)
    {
        string[] assets = DLWHomeContentBuild.Addresses.Select(key => "Assets/RemoteContent/HomeInteriors/" + Path.GetFileName(key) + ".png").ToArray();
        foreach (string asset in assets)
            if (!File.Exists(asset)) throw new FileNotFoundException("Full content home sprite is missing", asset);
        map.Builds.Add(new AssetBundleBuild { assetBundleName = "home-interiors", assetBundleVariant = "bundle", assetNames = assets });
        for (int i = 0; i < assets.Length; i++)
            map.resources.Add(ResourceEntry(DLWHomeContentBuild.Addresses[i], assets[i], "home-interiors.bundle"));
    }

    // This is intentionally a resource-array JSON document, not a second runtime manifest.
    // It is a pre-migration lookup for edit-mode wrappers that react to AssetDatabase moves.
    private static void WriteEditorResourceIndex(string sourceRoot, SceneState scenes)
    {
        List<string> all = EnumerateResourceAssets(sourceRoot).ToList();
        HashSet<string> core = FindCoreResources(all);
        var paths = all.Where(path => !core.Contains(path)).Concat(EnumerateResourceAssets(DownloadedRoot))
            // Deduplicate only the same physical target during a resumed migration;
            // Resources.Load<T> legitimately permits foo.json + foo.png for distinct T.
            .GroupBy(path => path.StartsWith(DownloadedRoot + "/", StringComparison.OrdinalIgnoreCase)
                ? path : DownloadedRoot + "/" + path.Substring(ResourcesRoot.Length).TrimStart('/'), StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(ResourceKey, StringComparer.Ordinal).ThenBy(path => path, StringComparer.Ordinal).ToList();
        var entries = new List<ResourceItem>();
        foreach (ResourceChunk chunk in BuildResourceChunks(paths))
        {
            foreach (string path in chunk.assets)
            {
                string relocated = path.StartsWith(DownloadedRoot + "/", StringComparison.OrdinalIgnoreCase)
                    ? path : DownloadedRoot + "/" + path.Substring(ResourcesRoot.Length).TrimStart('/');
                entries.Add(ResourceEntry(ResourceKey(path), relocated, chunk.name + ".bundle", path));
            }
        }
        foreach (string key in DLWHomeContentBuild.Addresses)
            entries.Add(ResourceEntry(key, "Assets/RemoteContent/HomeInteriors/" + Path.GetFileName(key) + ".png", "home-interiors.bundle"));
        string directory = Path.GetFullPath("Library/FullGameContent");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "resource-index.json"), JsonUtility.ToJson(new ResourceIndex { version = Version, resources = entries.OrderBy(x => x.key).ToArray() }, true));
    }

    // A key stays in the same bucket as content grows. Only an overfull bucket gets a
    // new subchunk, avoiding the global reshuffle caused by one sorted 32 MiB stream.
    private static IEnumerable<ResourceChunk> BuildResourceChunks(IEnumerable<string> source)
    {
        foreach (IGrouping<string, string> bucket in source.GroupBy(path => ResourceBucket(ResourceKey(path)), StringComparer.Ordinal)
                     .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            int subchunk = 0;
            int bytes = 0;
            var assets = new List<string>();
            var fileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string path in bucket.OrderBy(ResourceKey, StringComparer.OrdinalIgnoreCase).ThenBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                int size = File.Exists(path) ? (int)Math.Min(int.MaxValue, new FileInfo(path).Length) : 0;
                // Unity's deterministic imported-object IDs can collide on a shared
                // basename. Keep those imports in different packs without renaming.
                string fileName = Path.GetFileName(path);
                if (assets.Count > 0 && (bytes + size > ChunkBytes || fileNames.Contains(fileName)))
                {
                    yield return new ResourceChunk("resources-" + bucket.Key + "-" + subchunk.ToString("D3"), assets);
                    subchunk++;
                    assets = new List<string>();
                    bytes = 0;
                    fileNames.Clear();
                }
                assets.Add(path);
                fileNames.Add(fileName);
                bytes += size;
            }
            if (assets.Count > 0)
                yield return new ResourceChunk("resources-" + bucket.Key + "-" + subchunk.ToString("D3"), assets);
        }
    }

    private static string ResourceBucket(string key)
    {
        using (SHA256 hash = SHA256.Create())
        {
            byte[] value = hash.ComputeHash(Encoding.UTF8.GetBytes(key.ToUpperInvariant()));
            return value[0].ToString("x2");
        }
    }

    private static void WriteManifest(string folder, BuildTarget target, BuildMap map, AssetBundleManifest dependencies)
    {
        var packs = new List<PackItem>();
        foreach (AssetBundleBuild build in map.Builds)
        {
            string fileName = build.assetBundleName + ".bundle";
            string file = Path.Combine(folder, fileName);
            if (!File.Exists(file)) throw new FileNotFoundException("Expected bundle missing", file);
            packs.Add(new PackItem { name = fileName, url = "https://dlsymbiosis.com/downloads/content/" + Version + "/" + target + "/" + fileName,
                bytes = new FileInfo(file).Length, sha256 = Sha256(file), dependencies = dependencies.GetAllDependencies(fileName).OrderBy(x => x).ToArray() });
        }
        var manifest = new PublicManifest { version = Version, platform = target.ToString(), packs = packs.ToArray(), resources = map.resources.OrderBy(x => x.key).ToArray(), scenes = map.scenes.OrderBy(x => x.name).ToArray() };
        string json = JsonUtility.ToJson(manifest, true);
        string manifestPath = Path.Combine(folder, "manifest.json");
        File.WriteAllText(manifestPath, json);
        File.WriteAllText(manifestPath + ".sha256", Sha256(manifestPath));
        File.WriteAllText(Path.Combine(folder, "content-build.json"), JsonUtility.ToJson(new ContentReceipt { version = Version, platform = target.ToString(), packs = packs.Select(x => x.name).ToArray() }, true));
    }

    private static void VerifyWindowsBundles(string folder, BuildMap map)
    {
        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        PublicManifest manifest = JsonUtility.FromJson<PublicManifest>(File.ReadAllText(Path.Combine(folder, "manifest.json")));
        if (manifest == null || manifest.packs == null) throw new InvalidDataException("Windows manifest is invalid.");
        var representatives = new[] { typeof(TextAsset), typeof(Texture2D), typeof(AudioClip), typeof(Material), typeof(GameObject) }
            .Select(type => map.resources.FirstOrDefault(item => AssetDatabase.GetMainAssetTypeAtPath(item.assetPath) == type))
            .Where(item => item != null).ToArray();
        foreach (PackItem pack in manifest.packs)
        {
            Debug.Log("[FullGameContentBuild] WINDOWS_VERIFY_PACK " + pack.name);
            AssetBundle bundle = AssetBundle.LoadFromFile(Path.Combine(folder, pack.name));
            if (bundle == null) throw new InvalidOperationException("Cannot load Windows content bundle " + pack.name);
            try
            {
                foreach (string asset in bundle.GetAllAssetNames()) found.Add(asset.ToLowerInvariant());
                foreach (SceneItem scene in map.scenes.Where(scene => string.Equals(scene.bundle, pack.name, StringComparison.OrdinalIgnoreCase)))
                    if (!bundle.GetAllScenePaths().Any(path => string.Equals(path, scene.path, StringComparison.OrdinalIgnoreCase)))
                        throw new InvalidOperationException("Windows scene bundle missing indexed scene: " + scene.name);
                foreach (ResourceItem item in representatives.Where(item => string.Equals(item.bundle, pack.name, StringComparison.OrdinalIgnoreCase)))
                    if (bundle.LoadAsset(item.assetPath) == null) throw new InvalidOperationException("Cannot load representative asset: " + item.key);
                if (string.Equals(pack.name, "home-interiors.bundle", StringComparison.OrdinalIgnoreCase) && bundle.LoadAllAssets<Sprite>().Length < DLWHomeContentBuild.Addresses.Length)
                    throw new InvalidOperationException("Home sprite sheet/subasset verification failed.");
            }
            finally { bundle.Unload(true); }
        }
        foreach (ResourceItem item in map.resources)
            if (!found.Contains(item.assetPath)) throw new InvalidOperationException("Windows bundle metadata missing indexed asset: " + item.key);
        Debug.Log("[FullGameContentBuild] WINDOWS_BUNDLE_VERIFY metadata=" + found.Count + " resources=" + map.resources.Count);
    }

    private static string ValidateExistingContent(BuildTarget target)
    {
        string folder = Path.GetFullPath(Path.Combine(OutputRoot, target.ToString()));
        string manifestPath = Path.Combine(folder, "manifest.json");
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException(target + " full-content manifest not found", manifestPath);

        PublicManifest manifest = JsonUtility.FromJson<PublicManifest>(File.ReadAllText(manifestPath));
        if (manifest == null || manifest.version != Version || manifest.platform != target.ToString() ||
            manifest.packs == null || manifest.packs.Length == 0 || manifest.resources == null || manifest.scenes == null)
            throw new InvalidDataException("Invalid " + target + " full-content manifest: " + manifestPath);

        var names = new HashSet<string>(StringComparer.Ordinal);
        var hashes = new HashSet<string>(StringComparer.Ordinal);
        foreach (PackItem pack in manifest.packs)
        {
            string expectedPrefix = "https://dlsymbiosis.com/downloads/content/" + Version + "/" + target + "/";
            string packPath = Path.Combine(folder, pack?.name ?? string.Empty);
            if (pack == null || string.IsNullOrWhiteSpace(pack.name) || !names.Add(pack.name) ||
                pack.bytes <= 0 || string.IsNullOrWhiteSpace(pack.sha256) || pack.sha256.Length != 64 ||
                !pack.sha256.All(Uri.IsHexDigit) || !hashes.Add(pack.sha256) ||
                string.IsNullOrWhiteSpace(pack.url) || !pack.url.StartsWith(expectedPrefix, StringComparison.Ordinal) ||
                !File.Exists(packPath) || new FileInfo(packPath).Length != pack.bytes ||
                !string.Equals(Sha256(packPath), pack.sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Invalid " + target + " content pack: " + (pack?.name ?? "<null>"));
        }
        if (manifest.resources.Any(item => item == null || string.IsNullOrWhiteSpace(item.key) ||
                                           string.IsNullOrWhiteSpace(item.assetPath) || string.IsNullOrWhiteSpace(item.assetType) ||
                                           !names.Contains(item.bundle)) ||
            manifest.scenes.Any(item => item == null || string.IsNullOrWhiteSpace(item.name) ||
                                        string.IsNullOrWhiteSpace(item.path) || !names.Contains(item.bundle)) ||
            !manifest.scenes.Any(item => string.Equals(item.name, "Entry", StringComparison.Ordinal)))
            throw new InvalidDataException("Invalid " + target + " full-content index: " + manifestPath);

        Debug.Log("[FullGameContentBuild] CONTENT_VERIFY_SUCCESS " + target + " " + folder);
        return folder;
    }

    private static void ValidateLayout()
    {
        List<string> remaining = EnumerateResourceAssets(ResourcesRoot).ToList();
        HashSet<string> core = FindCoreResources(remaining);
        foreach (string path in remaining)
        {
            if (!core.Contains(path))
                throw new InvalidOperationException("Bulk resource still local: " + path);
        }
        if (EditorBuildSettings.scenes.Any(x => x.enabled && !string.Equals(x.path, "Assets/Scenes/ContentBootstrap.unity", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Gameplay scenes must not remain in Build Settings.");
    }

    private static void WriteThinSizeReceipt()
    {
        List<string> local = EnumerateResourceAssets(ResourcesRoot).ToList();
        HashSet<string> core = FindCoreResources(local);
        long coreBytes = local.Where(core.Contains).Sum(SourceBytes);
        long unexpectedBytes = local.Where(path => !core.Contains(path)).Sum(SourceBytes);
        long payloadBytes = EnumerateResourceAssets(DownloadedRoot).Sum(SourceBytes);
        var receipt = new ThinSizeReceipt { version = Version, coreLocalSourceBytes = coreBytes, unexpectedLocalResourceSourceBytes = unexpectedBytes, remotePayloadSourceBytes = payloadBytes };
        Directory.CreateDirectory(Path.GetFullPath(OutputRoot));
        File.WriteAllText(Path.GetFullPath(Path.Combine(OutputRoot, "thin-player-size-receipt.json")), JsonUtility.ToJson(receipt, true));
        if (unexpectedBytes > UnexpectedLocalBulkLimitBytes)
            throw new InvalidOperationException("Thin player rejected: local non-core Resources source is " + unexpectedBytes + " bytes (limit " + UnexpectedLocalBulkLimitBytes + "). See ServerData/content/" + Version + "/thin-player-size-receipt.json. Core fonts remain exempt.");
    }

    private static IEnumerable<string> EnumerateResourceAssets(string root)
    {
        if (!AssetDatabase.IsValidFolder(root)) yield break;
        foreach (string guid in AssetDatabase.FindAssets("", new[] { root }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            // Unity's performance package regenerates these at every player build.
            // They are tiny local build metadata, never downloadable gameplay data.
            if (root == DownloadedRoot && BuildGeneratedKeys.Contains(ResourceKey(path))) continue;
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path) || type == null || type == typeof(MonoScript) || type == typeof(DefaultAsset)) continue;
            yield return path;
        }
    }

    private static bool IsUnderContentRoots(string path) => path.StartsWith(ResourcesRoot + "/", StringComparison.OrdinalIgnoreCase) || path.StartsWith(DownloadedRoot + "/", StringComparison.OrdinalIgnoreCase);
    private static void AssertNoAmbiguousResourceKeys(IEnumerable<string> paths, string phase)
    {
        foreach (IGrouping<string, string> keyGroup in paths.GroupBy(ResourceKey, StringComparer.OrdinalIgnoreCase))
        {
            IGrouping<string, string> conflict = keyGroup.GroupBy(AssetTypeName, StringComparer.Ordinal)
                .FirstOrDefault(group => group.Count() > 1);
            if (conflict != null)
                throw new InvalidOperationException("Ambiguous Resources.Load key " + keyGroup.Key + " for type " + conflict.Key + " " + phase + ": " + string.Join(", ", conflict));
        }
    }
    private static ResourceItem ResourceEntry(string key, string assetPath, string bundle, string typePath = null)
    {
        return new ResourceItem
        {
            key = key,
            assetPath = assetPath.ToLowerInvariant(),
            bundle = bundle,
            assetType = AssetTypeName(typePath ?? assetPath)
        };
    }
    private static string AssetTypeName(string path)
    {
        Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
        if (type == null) throw new InvalidOperationException("Cannot identify main asset type: " + path);
        return type.AssemblyQualifiedName;
    }
    private static string ResourceKey(string path)
    {
        string relative;
        if (path.StartsWith(ResourcesRoot + "/", StringComparison.OrdinalIgnoreCase)) relative = path.Substring(ResourcesRoot.Length).TrimStart('/');
        else if (path.StartsWith(DownloadedRoot + "/", StringComparison.OrdinalIgnoreCase)) relative = path.Substring(DownloadedRoot.Length).TrimStart('/');
        else throw new ArgumentException("Not a full-content resource path: " + path, nameof(path));
        return Path.ChangeExtension(relative, null).Replace('\\', '/');
    }
    private static string Sha256(string file) { using (var hash = SHA256.Create()) using (var stream = File.OpenRead(file)) return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant(); }
    private static long SourceBytes(string path) { return File.Exists(path) ? new FileInfo(path).Length : 0L; }
    private static void ConfigurePlayerStripping()
    {
        var addressables = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
        if (addressables != null)
        {
            addressables.BuildAddressablesWithPlayerBuild = UnityEditor.AddressableAssets.Settings.AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
            EditorUtility.SetDirty(addressables);
        }
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Minimal);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.iOS, ManagedStrippingLevel.Minimal);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Minimal);
        string link = "<linker>" + string.Join("", CompilationPipeline.GetAssemblies(AssembliesType.Player).Select(x => "<assembly fullname=\"" + x.name + "\" preserve=\"all\" ignoreIfMissing=\"1\"/>")) + "</linker>";
        const string linkPath = "Assets/DownloadedContent/link.xml";
        Directory.CreateDirectory(Path.GetDirectoryName(linkPath));
        File.WriteAllText(linkPath, link);
        AssetDatabase.ImportAsset(linkPath, ImportAssetOptions.ForceUpdate);
    }

    private sealed class BuildMap { public readonly List<AssetBundleBuild> Builds = new List<AssetBundleBuild>(); public readonly List<ResourceItem> resources = new List<ResourceItem>(); public readonly List<SceneItem> scenes = new List<SceneItem>(); }
    private sealed class ResourceChunk { public readonly string name; public readonly List<string> assets; public ResourceChunk(string name, List<string> assets) { this.name = name; this.assets = assets; } }
    [Serializable] private sealed class SceneState { public string[] scenes; }
    [Serializable] private sealed class EmbeddedConfig { public string version, windowsManifestUrl, androidManifestUrl, iosManifestUrl, entryScene; }
    [Serializable] private sealed class PublicManifest { public string version, platform; public PackItem[] packs; public ResourceItem[] resources; public SceneItem[] scenes; }
    [Serializable] private sealed class PackItem { public string name, url, sha256; public long bytes; public string[] dependencies; }
    [Serializable] private sealed class ResourceItem { public string key, assetPath, bundle, assetType; }
    [Serializable] private sealed class ResourceIndex { public string version; public ResourceItem[] resources; }
    [Serializable] private sealed class SceneItem { public string name, path, bundle; }
    [Serializable] private sealed class MigrationEntry { public string key, source, destination, guid; }
    [Serializable] private sealed class MigrationReceipt { public string version; public MigrationEntry[] moved; }
    [Serializable] private sealed class ContentReceipt { public string version, platform; public string[] packs; }
    [Serializable] private sealed class ThinSizeReceipt { public string version; public long coreLocalSourceBytes, unexpectedLocalResourceSourceBytes, remotePayloadSourceBytes; }
}
#endif
