using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Content
{
    // Network and integrity work belongs here. Gameplay only accesses mounted files.
    public sealed partial class FullGameContentService : MonoBehaviour
    {
        private static FullGameContentService instance;
        private static FullGameContentConfig config;
        private static bool configRead;
        private static readonly Dictionary<string, AssetBundle> bundles = new Dictionary<string, AssetBundle>(StringComparer.Ordinal);
        private static readonly Dictionary<string, List<FullGameContentResource>> resources = new Dictionary<string, List<FullGameContentResource>>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<Action> readyCallbacks = new List<Action>();
        private FullGameContentManifest manifest;
        private FullGameLoadingOverlay overlay;
        private readonly RemoteContentDownloadProgress progress = new RemoteContentDownloadProgress();
        private bool ready, busy;
        private long totalBytes;
        public string LastError { get; private set; }
        public static bool StartupIntroPlayed { get; private set; }
        public static bool Enabled
        {
            get
            {
#if UNITY_EDITOR
                // Play Mode uses authored project assets, never the published player packs.
                return false;
#else
                return !Application.isBatchMode && Config != null && !string.IsNullOrEmpty(ManifestUrl);
#endif
            }
        }
        public static bool IsReady => !Enabled || (instance != null && instance.ready);
        public static string EntryScene => Config != null && !string.IsNullOrWhiteSpace(Config.entryScene) ? Config.entryScene : "Entry";
        public static string Diagnostics => "FullContent enabled=" + Enabled + " ready=" + IsReady + " bundles=" + bundles.Count + " resources=" + resources.Count + " manifest=" + ManifestUrl;

        private static FullGameContentConfig Config
        {
            get
            {
                if (!configRead)
                {
                    configRead = true;
                    var text = UnityEngine.Resources.Load<TextAsset>("Content/full-game-content");
                    if (text != null) config = JsonUtility.FromJson<FullGameContentConfig>(text.text);
                }
                return config;
            }
        }
        private static string ManifestUrl
        {
            get
            {
                if (Config == null) return string.Empty;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                return Config.windowsManifestUrl;
#elif UNITY_ANDROID
                return Config.androidManifestUrl;
#elif UNITY_IOS
                return Config.iosManifestUrl;
#else
                return string.Empty;
#endif
            }
        }
        private string CacheDirectory => Path.Combine(Application.persistentDataPath, "DownloadedContent", Config.version, PlatformName);
        // Content-addressed files are shared by manifest versions, so updates only
        // download changed packs rather than duplicating the whole game again.
        private string BundleCacheDirectory => Path.Combine(Application.persistentDataPath, "DownloadedContent", "packs", PlatformName);
        private static string PlatformName
        {
            get
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                return "StandaloneWindows64";
#elif UNITY_IOS
                return "iOS";
#else
                return "Android";
#endif
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            foreach (var bundle in bundles.Values) if (bundle != null) bundle.Unload(true);
            bundles.Clear(); resources.Clear(); readyCallbacks.Clear();
            instance = null; config = null; configRead = false;
            StartupIntroPlayed = false;
            FullGameResourceProvider.Register();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (!Enabled || instance != null) return;
            var host = new GameObject("FullGameContentService");
            instance = host.AddComponent<FullGameContentService>();
            DontDestroyOnLoad(host);
        }
        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        private IEnumerator Start()
        {
            if (!Enabled) yield break;
            var intro = UnityEngine.Object.FindAnyObjectByType<MahjongGame.EntryCinematicIntro>();
            bool fallbackIntro = intro == null;
            if (fallbackIntro) intro = gameObject.AddComponent<MahjongGame.EntryCinematicIntro>();
            yield return intro.Play();
            StartupIntroPlayed = true;
            intro.ReleaseHeavyReferences();
            if (fallbackIntro) Destroy(intro);
            yield return Guard(Prepare());
        }
        public static IEnumerator WaitForReadiness()
        {
            if (!Enabled) yield break;
            Bootstrap();
            while (!IsReady) yield return null;
        }
        public static void WhenReady(Action callback)
        {
            if (callback == null) return;
            if (IsReady) callback();
            else { if (!readyCallbacks.Contains(callback)) readyCallbacks.Add(callback); Bootstrap(); }
        }
        public static bool TryGetResource(string key, out FullGameContentResource entry, out AssetBundle bundle)
        {
            entry = null; bundle = null;
            if (!resources.TryGetValue(key, out var entries) || entries.Count == 0) return false;
            entry = entries[0];
            return TryGetBundle(entry.bundle, out bundle);
        }
        public static bool TryGetBundle(string name, out AssetBundle bundle) => bundles.TryGetValue(name, out bundle) && bundle != null;
        public static IEnumerable<FullGameContentResource> ResourceCandidates(string key) => resources.TryGetValue(key, out var entries) ? entries : Enumerable.Empty<FullGameContentResource>();
        public static IEnumerable<FullGameContentResource> MatchingResources(string prefix)
        {
            string folder = prefix.Length == 0 ? string.Empty : prefix + "/";
            return resources.Values.SelectMany(entries => entries).Where(e => string.Equals(e.key, prefix, StringComparison.OrdinalIgnoreCase) || e.key.StartsWith(folder, StringComparison.OrdinalIgnoreCase));
        }

        // Unity otherwise logs an iterator I/O exception and silently leaves the
        // input-blocking gate stuck. Guard nested iterators as well as the root.
        private IEnumerator Guard(IEnumerator routine)
        {
            while (true)
            {
                object current = null;
                bool moved = false;
                Exception failure = null;
                try { moved = routine.MoveNext(); if (moved) current = routine.Current; }
                catch (Exception error) { failure = error; }
                if (failure != null) { Fail(failure.Message); yield break; }
                if (!moved) yield break;
                if (current is IEnumerator nested) yield return Guard(nested);
                else yield return current;
                if (!busy && !ready) yield break;
            }
        }

        private IEnumerator Prepare()
        {
            if (busy) yield break;
            busy = true; ready = false; LastError = string.Empty;
            if (overlay == null) overlay = FullGameLoadingOverlay.Create(transform);
            overlay.gameObject.SetActive(true);
            overlay.ShowStatus(RemoteContentText.GateTitle, RemoteContentText.LoadingCatalog);
            string downloadedContentRoot = Path.Combine(Application.persistentDataPath, "DownloadedContent");
            Directory.CreateDirectory(downloadedContentRoot);
            if (!IosContentStorage.TryExcludeFromBackup(downloadedContentRoot))
            {
                Fail("iOS could not exclude downloadable content from device backup; refusing to download recoverable packs.");
                yield break;
            }
            Directory.CreateDirectory(CacheDirectory);
            Directory.CreateDirectory(BundleCacheDirectory);
            string manifestCache = Path.Combine(CacheDirectory, "manifest.json");
            string json = null;
            using (var request = UnityWebRequest.Get(ManifestUrl))
            {
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success) json = request.downloadHandler.text;
            }
            if (json == null && File.Exists(manifestCache)) json = File.ReadAllText(manifestCache);
            try
            {
                manifest = json == null ? null : JsonUtility.FromJson<FullGameContentManifest>(json);
                ValidateManifest();
                foreach (var bundle in bundles.Values) if (bundle != null) bundle.Unload(true);
                bundles.Clear();
                File.WriteAllText(manifestCache + ".tmp", json);
                if (File.Exists(manifestCache)) File.Delete(manifestCache);
                File.Move(manifestCache + ".tmp", manifestCache);
            }
            catch (Exception error) { Fail("Manifest: " + error.Message); }
            if (!busy) yield break;

            resources.Clear();
            foreach (var entry in manifest.resources)
            {
                if (!resources.TryGetValue(entry.key, out var entries)) resources.Add(entry.key, entries = new List<FullGameContentResource>());
                entries.Add(entry);
            }
            totalBytes = manifest.packs.Sum(pack => pack.bytes);
#if UNITY_ANDROID && !UNITY_EDITOR
            yield return DownloadAndroidPacks();
#else
            yield return DownloadAllPacks();
#endif
            if (!busy) yield break;

            overlay.ShowStatus(RemoteContentText.GateTitle, RemoteContentText.Preloading);
            foreach (var pack in manifest.packs)
            {
                if (bundles.ContainsKey(pack.name)) continue;
                var load = AssetBundle.LoadFromFileAsync(PackFile(pack));
                yield return load;
                if (load.assetBundle == null)
                {
                    DeleteIfPresent(PackFile(pack) + ".ok");
                    DeleteIfPresent(PackFile(pack));
                    Fail("Cannot mount downloaded pack: " + pack.name);
                    yield break;
                }
                bundles.Add(pack.name, load.assetBundle);
            }
            foreach (var scene in manifest.scenes)
            {
                if (!bundles[scene.bundle].GetAllScenePaths().Contains(scene.path, StringComparer.OrdinalIgnoreCase))
                {
                    Fail("Scene missing from downloaded pack: " + scene.name);
                    yield break;
                }
            }
            if (FullGameContentFirstInstallRestart.TryBegin(Config.version))
            {
                Debug.Log("[FullContent] Restarting the content bootstrap before publishing first readiness.");
                busy = false;
                yield return Guard(Prepare());
                yield break;
            }
            ready = true; busy = false;
            foreach (var callback in readyCallbacks.ToArray())
            {
                try { callback(); } catch (Exception error) { Debug.LogException(error); }
            }
            readyCallbacks.Clear();
            overlay.gameObject.SetActive(false);
            Debug.Log("[FullContent] READY packs=" + bundles.Count + " resources=" + resources.Count + " scenes=" + manifest.scenes.Length);
        }

        private void ValidateManifest()
        {
            if (manifest == null || manifest.version != Config.version || manifest.platform != PlatformName || manifest.packs == null || manifest.packs.Length == 0 || manifest.resources == null || manifest.scenes == null)
                throw new InvalidDataException("Wrong or missing content version/platform");
            var names = new HashSet<string>(StringComparer.Ordinal);
            var hashes = new HashSet<string>(StringComparer.Ordinal);
            string prefix = new Uri(ManifestUrl).GetLeftPart(UriPartial.Path);
            prefix = prefix.Substring(0, prefix.LastIndexOf('/') + 1);
            foreach (var pack in manifest.packs)
            {
                string normalizedHash = pack.sha256 == null ? null : pack.sha256.ToLowerInvariant();
                if (string.IsNullOrEmpty(pack.name) || !names.Add(pack.name) || pack.bytes <= 0 || normalizedHash == null || normalizedHash.Length != 64 || !normalizedHash.All(Uri.IsHexDigit) || !hashes.Add(normalizedHash) || pack.url == null || !pack.url.StartsWith(prefix, StringComparison.Ordinal))
                    throw new InvalidDataException("Invalid pack entry");
                pack.sha256 = normalizedHash;
            }
            if (manifest.resources.Any(e => e == null || string.IsNullOrEmpty(e.key) || string.IsNullOrEmpty(e.assetPath) || string.IsNullOrEmpty(e.assetType) || !names.Contains(e.bundle)) || manifest.resources.Select(e => e.assetPath).Distinct(StringComparer.Ordinal).Count() != manifest.resources.Length)
                throw new InvalidDataException("Invalid resource index");
            if (manifest.scenes.Any(e => e == null || string.IsNullOrEmpty(e.path) || !names.Contains(e.bundle)) || !manifest.scenes.Any(e => e.name == EntryScene))
                throw new InvalidDataException("Entry scene missing");
            if (manifest.packs.Any(p => p.dependencies != null && p.dependencies.Any(d => !names.Contains(d))))
                throw new InvalidDataException("Unknown pack dependency");
        }
        private string PackFile(FullGameContentPack pack) => Path.Combine(BundleCacheDirectory, pack.sha256 + ".bundle");
        private bool Cached(FullGameContentPack pack)
        {
            string file = PackFile(pack);
            return File.Exists(file) && new FileInfo(file).Length == pack.bytes && File.Exists(file + ".ok") && File.ReadAllText(file + ".ok") == pack.sha256;
        }
        private static void Promote(string part, string final, string hash)
        {
            DeleteIfPresent(final); File.Move(part, final); File.WriteAllText(final + ".ok", hash);
        }
        private static void DeleteIfPresent(string file) { if (File.Exists(file)) File.Delete(file); }
        private void Fail(string error)
        {
            busy = false; ready = false; LastError = error;
            Debug.LogWarning("[FullContent] " + error);
            if (overlay != null) overlay.ShowError(() => { if (!busy) StartCoroutine(Guard(Prepare())); });
        }
        private void OnDestroy()
        {
            if (instance != this) return;
            CancelActiveDownloadBatch();
            foreach (var bundle in bundles.Values) if (bundle != null) bundle.Unload(true);
            bundles.Clear(); resources.Clear(); instance = null;
        }
    }
}
