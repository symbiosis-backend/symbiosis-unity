using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace MahjongGame.Content
{
    public sealed class RemoteContentService : MonoBehaviour
    {
        private static RemoteContentService instance;

        [SerializeField] private float initialDelaySeconds = 0.8f;
        [SerializeField] private bool checkCatalogOnStartup = true;
        [Tooltip("Labels required before gameplay. Leave empty unless a caller explicitly configures remote gameplay content.")]
        [SerializeField] private List<string> requiredLabels = new List<string>();

        public bool IsChecking { get; private set; }
        public bool IsDownloading { get; private set; }
        public bool LastCheckSucceeded { get; private set; }
        public string LastError { get; private set; }
        public RemoteContentDownloadProgress CurrentDownloadProgress { get; } = new RemoteContentDownloadProgress();

        private RemoteContentProgressOverlay progressOverlay;
        private readonly Queue<string> pendingLabels = new Queue<string>();
        private readonly HashSet<string> queuedLabels = new HashSet<string>(StringComparer.Ordinal);
        private bool catalogPreparationComplete;
        private bool queueRunning;
        private bool lastDownloadSucceeded;
        private bool catalogCheckDeferred;
        private RemoteContentPilotManifest pilotManifest;
        private AsyncOperationHandle<IResourceLocator> pilotCatalogHandle;
        private AsyncOperationHandle pilotInitializeHandle;
        private bool pilotBusy;
        private static readonly Dictionary<string, AsyncOperationHandle<Sprite>> pilotSprites = new Dictionary<string, AsyncOperationHandle<Sprite>>(StringComparer.Ordinal);

        public RemoteContentPilotState PilotState { get; private set; } = RemoteContentPilotState.Skipped;
        public string PilotError { get; private set; } = string.Empty;
        public string PilotCatalogUrl => pilotManifest != null ? pilotManifest.CatalogUrl : string.Empty;
        public string PilotPackLabel => pilotManifest != null ? pilotManifest.packLabel : string.Empty;
        public float PilotProgress { get; private set; }
        public static bool IsPilotReady => FullGameContentService.Enabled ? FullGameContentService.IsReady : !IsPilotRequired() || (instance != null && instance.PilotState == RemoteContentPilotState.Ready);
        public static int PilotSpriteCount => pilotSprites.Count;
        public static string PilotDiagnostics => instance == null
            ? "RemoteContentService: not bootstrapped"
            : "State=" + instance.PilotState +
              ", Platform=" + Application.platform +
              ", Catalog=" + instance.PilotCatalogUrl +
              ", Label=" + instance.PilotPackLabel +
              ", CachedSprites=" + pilotSprites.Count +
              ", Progress=" + instance.PilotProgress.ToString("P0") +
              (string.IsNullOrEmpty(instance.PilotError) ? string.Empty : ", Error=" + instance.PilotError);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticPilotState()
        {
            if (instance != null)
                instance.ReleasePilotHandles();
            instance = null;
            pilotSprites.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (FullGameContentService.Enabled) return;
            if (Application.isBatchMode)
                return;

            if (ShouldSkipRemoteContent())
                return;

            if (instance != null)
                return;

            GameObject serviceObject = new GameObject("RemoteContentService");
            instance = serviceObject.AddComponent<RemoteContentService>();
            PersistentObjectUtility.DontDestroyOnLoad(serviceObject);
        }

        private void Awake()
        {
            if (ShouldSkipRemoteContent())
            {
                Destroy(gameObject);
                return;
            }

            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            catalogPreparationComplete = !checkCatalogOnStartup;
            pilotManifest = RemoteContentPilotManifest.Load();
            if (pilotManifest != null && pilotManifest.IsConfigured)
                PilotState = RemoteContentPilotState.Initializing;
            PersistentObjectUtility.DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            if (pilotManifest != null && pilotManifest.IsConfigured)
                StartCoroutine(LoadPilotGate());
            else
                StartCoroutine(PrepareStartupContent());
        }

        public static bool TryGetSprite(string address, out Sprite sprite)
        {
            sprite = null;
            if (string.IsNullOrWhiteSpace(address) || !pilotSprites.TryGetValue(address, out AsyncOperationHandle<Sprite> handle) || !HandleSucceeded(handle))
                return false;
            sprite = handle.Result;
            return sprite != null;
        }

        public static bool IsPilotSpriteAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                return false;
            RemoteContentPilotManifest manifest = instance != null ? instance.pilotManifest : RemoteContentPilotManifest.Load();
            if (manifest == null || manifest.spriteAddresses == null)
                return false;
            for (int i = 0; i < manifest.spriteAddresses.Length; i++)
            {
                if (string.Equals(manifest.spriteAddresses[i], address, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public static IEnumerator WaitForPilotReadiness()
        {
            if (FullGameContentService.Enabled)
            {
                yield return FullGameContentService.WaitForReadiness();
                yield break;
            }
            if (!IsPilotRequired())
                yield break;
            if (instance == null)
                Bootstrap();
            while (instance == null || instance.PilotState != RemoteContentPilotState.Ready)
                yield return null;
        }

        /// <summary>Play-mode test hook. Clears only the configured pilot label, never the global Addressables cache.</summary>
        public static void ClearPilotCacheAndRetryForTesting()
        {
            if (!Application.isPlaying || instance == null || !IsPilotRequired())
            {
                Debug.LogWarning("[RemoteContentService] Pilot cache reset is available only for a configured pilot in Play Mode.");
                return;
            }
            if (instance.pilotBusy || instance.IsDownloading || instance.queueRunning)
            {
                Debug.LogWarning("[RemoteContentService] Pilot cache reset is unavailable while content work is active.");
                return;
            }
            instance.StartCoroutine(instance.ClearPilotDependenciesAndRetry());
        }

        public static void CheckNow()
        {
            if (Application.isBatchMode)
                return;

            if (ShouldSkipRemoteContent())
                return;

            if (instance == null)
                Bootstrap();

            if (instance != null)
                instance.RequestCatalogCheck();
        }

        /// <summary>
        /// Starts downloads for explicitly required labels. Empty input is intentionally a no-op.
        /// Call this from the owning launch/gameplay flow only after it has chosen real labels.
        /// </summary>
        public static void EnsureRequiredContent(params string[] labels)
        {
            if (Application.isBatchMode || ShouldSkipRemoteContent() || labels == null || labels.Length == 0)
                return;

            if (instance == null)
                Bootstrap();

            if (instance == null)
                return;

            instance.EnqueueLabels(labels);
        }

        public IEnumerator DownloadLabel(string label)
        {
            if (ShouldSkipRemoteContent())
                yield break;

            if (string.IsNullOrWhiteSpace(label))
                yield break;

            if (IsDownloading)
            {
                Debug.LogWarning("[RemoteContentService] A content download is already active; request ignored for label: " + label);
                yield break;
            }

            LastError = string.Empty;
            lastDownloadSucceeded = false;
            IsDownloading = true;
            CurrentDownloadProgress.Reset();
            ShowProgressOverlay();

            AsyncOperationHandle<long> sizeHandle = Addressables.GetDownloadSizeAsync(label);
            yield return sizeHandle;

            if (!HandleSucceeded(sizeHandle))
            {
                LastError = "Could not check remote content size for label: " + label;
                Debug.LogWarning("[RemoteContentService] " + LastError);
                ReleaseIfValid(sizeHandle);
                IsDownloading = false;
                progressOverlay.ShowError(() => RetryFailedLabel(label));
                yield break;
            }

            long size = sizeHandle.Result;
            ReleaseIfValid(sizeHandle);

            if (size <= 0)
            {
                IsDownloading = false;
                lastDownloadSucceeded = true;
                HideProgressOverlay();
                yield break;
            }

            AsyncOperationHandle downloadHandle = Addressables.DownloadDependenciesAsync(label);
            while (!downloadHandle.IsDone)
            {
                DownloadStatus status = downloadHandle.GetDownloadStatus();
                CurrentDownloadProgress.Update(status.DownloadedBytes, status.TotalBytes > 0 ? status.TotalBytes : size, Time.realtimeSinceStartupAsDouble);
                progressOverlay.ShowProgress(CurrentDownloadProgress);
                yield return null;
            }

            DownloadStatus finalStatus = downloadHandle.GetDownloadStatus();
            CurrentDownloadProgress.Update(finalStatus.DownloadedBytes, finalStatus.TotalBytes > 0 ? finalStatus.TotalBytes : size, Time.realtimeSinceStartupAsDouble);
            progressOverlay.ShowProgress(CurrentDownloadProgress);
            IsDownloading = false;

            if (!HandleSucceeded(downloadHandle))
            {
                LastError = "Could not download remote content label: " + label;
                Debug.LogWarning("[RemoteContentService] " + LastError);
                progressOverlay.ShowError(() => RetryFailedLabel(label));
            }
            else
            {
                lastDownloadSucceeded = true;
                HideProgressOverlay();
            }

            ReleaseIfValid(downloadHandle);
            RunDeferredCatalogCheckIfReady();
        }

        private IEnumerator PrepareStartupContent()
        {
            if (checkCatalogOnStartup)
                yield return CheckCatalogAfterDelay();

            catalogPreparationComplete = true;
            // The bootstrap object has no inspector configuration by default. An empty list remains non-blocking.
            EnqueueLabels(requiredLabels);
        }

        private IEnumerator LoadPilotGate()
        {
            if (pilotBusy || pilotManifest == null || !pilotManifest.IsConfigured)
                yield break;

            pilotBusy = true;
            PilotError = string.Empty;
            PilotProgress = 0f;
            PilotState = RemoteContentPilotState.Initializing;
            ShowProgressOverlay();
            progressOverlay.ShowStatus(RemoteContentText.GateTitle, RemoteContentText.Initializing);

            if (!pilotInitializeHandle.IsValid())
            {
                pilotInitializeHandle = Addressables.InitializeAsync(false);
                yield return pilotInitializeHandle;
            }
            if (!HandleSucceeded(pilotInitializeHandle))
            {
                FailPilot("Addressables initialization failed.");
                yield break;
            }

            PilotState = RemoteContentPilotState.LoadingCatalog;
            progressOverlay.ShowStatus(RemoteContentText.GateTitle, RemoteContentText.LoadingCatalog);
            if (!pilotCatalogHandle.IsValid())
            {
                pilotCatalogHandle = Addressables.LoadContentCatalogAsync(pilotManifest.CatalogUrl, false, pilotManifest.version);
                yield return pilotCatalogHandle;
            }
            if (!HandleSucceeded(pilotCatalogHandle))
            {
                FailPilot("Could not load pilot catalog: " + pilotManifest.CatalogUrl);
                yield break;
            }

            catalogPreparationComplete = true;
            PilotState = RemoteContentPilotState.Downloading;
            yield return DownloadLabel(pilotManifest.packLabel);
            PilotProgress = CurrentDownloadProgress.HasKnownSize ? (float)CurrentDownloadProgress.Progress01 : 0f;
            if (!lastDownloadSucceeded)
            {
                FailPilot("Could not download pilot pack: " + pilotManifest.packLabel);
                yield break;
            }

            PilotState = RemoteContentPilotState.Preloading;
            progressOverlay.gameObject.SetActive(true);
            progressOverlay.ShowStatus(RemoteContentText.GateTitle, RemoteContentText.Preloading);
            string[] addresses = pilotManifest.spriteAddresses;
            for (int i = 0; i < addresses.Length; i++)
            {
                string address = addresses[i] == null ? string.Empty : addresses[i].Trim();
                if (string.IsNullOrEmpty(address))
                    continue;
                if (!pilotSprites.TryGetValue(address, out AsyncOperationHandle<Sprite> spriteHandle))
                {
                    // Editor's AssetDatabase locator can contain the same address.
                    // Resolve against the downloaded catalog to prove remote delivery.
                    if (!pilotCatalogHandle.Result.Locate(address, typeof(Sprite), out var locations) || locations.Count == 0)
                    {
                        FailPilot("Pilot catalog has no sprite location: " + address);
                        yield break;
                    }
                    spriteHandle = Addressables.LoadAssetAsync<Sprite>(locations[0]);
                    yield return spriteHandle;
                    if (!HandleSucceeded(spriteHandle) || spriteHandle.Result == null)
                    {
                        ReleaseIfValid(spriteHandle);
                        FailPilot("Could not preload pilot sprite: " + address);
                        yield break;
                    }
                    pilotSprites.Add(address, spriteHandle);
                }
                PilotProgress = addresses.Length == 0 ? 1f : (float)(i + 1) / addresses.Length;
            }

            PilotState = RemoteContentPilotState.Ready;
            PilotProgress = 1f;
            pilotBusy = false;
            HideProgressOverlay();
            StartQueueIfReady();
        }

        private void FailPilot(string error)
        {
            PilotError = error;
            LastError = error;
            PilotState = RemoteContentPilotState.Failed;
            pilotBusy = false;
            Debug.LogWarning("[RemoteContentService] " + error);
            progressOverlay.ShowError(RetryPilotGate);
        }

        private void RetryPilotGate()
        {
            if (!pilotBusy)
            {
                if (pilotInitializeHandle.IsValid() && !HandleSucceeded(pilotInitializeHandle))
                {
                    ReleaseIfValid(pilotInitializeHandle);
                    pilotInitializeHandle = default;
                }
                if (pilotCatalogHandle.IsValid() && !HandleSucceeded(pilotCatalogHandle))
                {
                    ReleaseIfValid(pilotCatalogHandle);
                    pilotCatalogHandle = default;
                }
                StartCoroutine(LoadPilotGate());
            }
        }

        private IEnumerator ClearPilotDependenciesAndRetry()
        {
            pilotBusy = true;
            PilotState = RemoteContentPilotState.Initializing;
            PilotError = string.Empty;
            PilotProgress = 0f;
            ShowProgressOverlay();
            progressOverlay.ShowStatus(RemoteContentText.GateTitle, RemoteContentText.ClearingCache);
            ReleasePilotSpriteHandles();

            AsyncOperationHandle<bool> clearHandle = Addressables.ClearDependencyCacheAsync(pilotManifest.packLabel, false);
            yield return clearHandle;
            bool cleared = HandleSucceeded(clearHandle) && clearHandle.Result;
            ReleaseIfValid(clearHandle);
            pilotBusy = false;
            if (!cleared)
            {
                FailPilot("Could not clear cached pilot dependencies: " + pilotManifest.packLabel);
                yield break;
            }

            StartCoroutine(LoadPilotGate());
        }

        private void OnApplicationQuit()
        {
            ReleasePilotHandles();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                ReleasePilotHandles();
                instance = null;
            }
        }

        private void ReleasePilotHandles()
        {
            ReleasePilotSpriteHandles();
            ReleaseIfValid(pilotCatalogHandle);
            ReleaseIfValid(pilotInitializeHandle);
            pilotCatalogHandle = default;
            pilotInitializeHandle = default;
        }

        private static void ReleasePilotSpriteHandles()
        {
            foreach (AsyncOperationHandle<Sprite> handle in pilotSprites.Values)
                ReleaseIfValid(handle);
            pilotSprites.Clear();
        }

        private void EnqueueLabels(IEnumerable<string> labels)
        {
            if (labels == null)
                return;

            foreach (string label in labels)
            {
                if (!string.IsNullOrWhiteSpace(label))
                {
                    string normalized = label.Trim();
                    if (queuedLabels.Add(normalized))
                        pendingLabels.Enqueue(normalized);
                }
            }

            StartQueueIfReady();
        }

        private void StartQueueIfReady()
        {
            if (catalogPreparationComplete && !queueRunning && pendingLabels.Count > 0)
            {
                queueRunning = true;
                StartCoroutine(DownloadPendingLabels());
            }
        }

        private IEnumerator DownloadPendingLabels()
        {
            while (pendingLabels.Count > 0)
            {
                string label = pendingLabels.Peek();
                yield return DownloadLabel(label);

                // Keep the failed label at the head. Retry resumes this same label before later labels.
                if (!lastDownloadSucceeded)
                {
                    queueRunning = false;
                    RunDeferredCatalogCheckIfReady();
                    yield break;
                }

                pendingLabels.Dequeue();
                queuedLabels.Remove(label);
            }

            queueRunning = false;
            RunDeferredCatalogCheckIfReady();
        }

        private void RetryFailedLabel(string label)
        {
            if (queuedLabels.Contains(label))
            {
                StartQueueIfReady();
                return;
            }

            StartCoroutine(DownloadLabel(label));
        }

        private void RequestCatalogCheck()
        {
            if (IsDownloading || queueRunning)
            {
                catalogCheckDeferred = true;
                return;
            }

            StartCoroutine(CheckAndUpdateCatalogs());
        }

        private void RunDeferredCatalogCheckIfReady()
        {
            if (!catalogCheckDeferred || IsDownloading || queueRunning)
                return;

            catalogCheckDeferred = false;
            StartCoroutine(CheckAndUpdateCatalogs());
        }

        private void ShowProgressOverlay()
        {
            if (progressOverlay == null)
                progressOverlay = RemoteContentProgressOverlay.Create(transform);
            progressOverlay.gameObject.SetActive(true);
            progressOverlay.ShowProgress(CurrentDownloadProgress);
        }

        private void HideProgressOverlay()
        {
            if (progressOverlay != null)
                progressOverlay.gameObject.SetActive(false);
        }

        private IEnumerator CheckCatalogAfterDelay()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, initialDelaySeconds));
            yield return CheckAndUpdateCatalogs();
        }

        private IEnumerator CheckAndUpdateCatalogs()
        {
            if (IsChecking)
                yield break;

            IsChecking = true;
            LastCheckSucceeded = false;
            LastError = string.Empty;

            AsyncOperationHandle initHandle = Addressables.InitializeAsync(false);
            yield return initHandle;

            if (!HandleSucceeded(initHandle))
            {
                LastError = "Addressables initialization failed.";
#if UNITY_EDITOR
                Debug.Log("[RemoteContentService] Addressables initialization skipped in Editor. Remote content checks will run in builds.");
#else
                Debug.LogWarning("[RemoteContentService] " + LastError);
#endif
                ReleaseIfValid(initHandle);
                IsChecking = false;
                yield break;
            }

            ReleaseIfValid(initHandle);

            AsyncOperationHandle<List<string>> checkHandle = Addressables.CheckForCatalogUpdates(false);
            yield return checkHandle;

            if (!HandleSucceeded(checkHandle))
            {
                LastError = "Remote catalog check failed.";
                Debug.LogWarning("[RemoteContentService] " + LastError);
                ReleaseIfValid(checkHandle);
                IsChecking = false;
                yield break;
            }

            List<string> catalogs = checkHandle.Result;
            if (catalogs == null || catalogs.Count == 0)
            {
                LastCheckSucceeded = true;
                ReleaseIfValid(checkHandle);
                IsChecking = false;
                yield break;
            }

            ReleaseIfValid(checkHandle);

            AsyncOperationHandle<List<IResourceLocator>> updateHandle = Addressables.UpdateCatalogs(catalogs, false);
            yield return updateHandle;

            LastCheckSucceeded = HandleSucceeded(updateHandle);
            if (!LastCheckSucceeded)
            {
                LastError = "Remote catalog update failed.";
                Debug.LogWarning("[RemoteContentService] " + LastError);
            }

            ReleaseIfValid(updateHandle);
            IsChecking = false;
        }

        private static bool HandleSucceeded(AsyncOperationHandle handle)
        {
            return handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded;
        }

        private static bool HandleSucceeded<T>(AsyncOperationHandle<T> handle)
        {
            return handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded;
        }

        private static void ReleaseIfValid(AsyncOperationHandle handle)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        private static void ReleaseIfValid<T>(AsyncOperationHandle<T> handle)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        private static bool IsDirectSymbiozLaunch()
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-symbioz-direct", StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool ShouldSkipRemoteContent()
        {
            if (Application.isEditor) return true;
            if (FullGameContentService.Enabled) return true;
            if (IsDirectSymbiozLaunch())
                return true;

#if UNITY_STANDALONE
            if (!Application.isEditor && !HasCommandLineArg("-enable-remote-content") && !HasConfiguredPilotManifest())
                return true;
#endif

            return false;
        }

        private static bool HasConfiguredPilotManifest()
        {
            RemoteContentPilotManifest manifest = instance != null ? instance.pilotManifest : RemoteContentPilotManifest.Load();
            return manifest != null && manifest.IsConfigured;
        }

        private static bool IsPilotRequired()
        {
            return !Application.isEditor && !Application.isBatchMode && !IsDirectSymbiozLaunch() && HasConfiguredPilotManifest();
        }

        private static bool HasCommandLineArg(string arg)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], arg, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }
}
