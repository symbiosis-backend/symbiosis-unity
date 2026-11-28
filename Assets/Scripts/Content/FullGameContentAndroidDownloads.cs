using System;
using System.Collections;
using MahjongGame;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace MahjongGame.Content
{
    public sealed partial class FullGameContentService
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string NativeDownloaderClass = "com.ozkullar.symbiosis.content.FullGameDownloadService";
        private static bool requestedDownloadNotifications;

        [Serializable]
        private sealed class AndroidDownloadRequest
        {
            public string cacheDirectory;
            public string language;
            public FullGameContentPack[] packs;
        }

        [Serializable]
        private sealed class AndroidDownloadSnapshot
        {
            public string status;
            public string error;
            public long downloadedBytes;
            public long totalBytes;
            public long wireBytes;
            public int completedPackages;
            public int totalPackages;
        }

        // Android owns networking for the entire batch. Unity only observes progress;
        // pausing its rendering loop must never pause the queue or create a second writer.
        private IEnumerator DownloadAndroidPacks()
        {
            progress.Reset();
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") >= 33 && !requestedDownloadNotifications)
                {
                    requestedDownloadNotifications = true;
                    const string notificationPermission = "android.permission.POST_NOTIFICATIONS";
                    if (!Permission.HasUserAuthorizedPermission(notificationPermission))
                        Permission.RequestUserPermission(notificationPermission);
                }
            }

            var request = new AndroidDownloadRequest
            {
                cacheDirectory = BundleCacheDirectory,
                language = AndroidDownloadLanguage(),
                packs = manifest.packs
            };
            using (var bridge = new AndroidJavaClass(NativeDownloaderClass))
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                bridge.CallStatic("start", activity, JsonUtility.ToJson(request));
                double previousPoll = Time.realtimeSinceStartupAsDouble;
                var interval = new WaitForSecondsRealtime(.25f);
                while (busy)
                {
                    string json = bridge.CallStatic<string>("snapshot");
                    AndroidDownloadSnapshot state = string.IsNullOrEmpty(json)
                        ? null : JsonUtility.FromJson<AndroidDownloadSnapshot>(json);
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (state != null)
                    {
                        // After returning from a paused Unity player, re-sample the current
                        // transfer instead of displaying a burst of accumulated background bytes.
                        if (now - previousPoll > 2d) progress.Reset();
                        progress.UpdateWithWireBytes(state.downloadedBytes, state.totalBytes, state.wireBytes, now);
                        progress.UpdatePackageCounts(state.completedPackages, state.totalPackages);
                        overlay.ShowProgress(progress);
                        if (state.status == "complete")
                        {
                            if (state.totalBytes != totalBytes || state.totalPackages != manifest.packs.Length ||
                                state.completedPackages != manifest.packs.Length)
                            {
                                Fail("Android download returned an incomplete manifest");
                                yield break;
                            }
                            foreach (var pack in manifest.packs)
                            {
                                if (Cached(pack)) continue;
                                Fail("Android download cache was not verified: " + pack.name);
                                yield break;
                            }
                            Debug.Log("[FullGameContent] Android background download verified: " + state.completedPackages);
                            yield break;
                        }
                        if (state.status == "failed" || state.status == "paused")
                        {
                            Fail("Android download " + state.status + ": " + state.error);
                            yield break;
                        }
                    }
                    previousPoll = now;
                    yield return interval;
                }
            }
        }

        private static string AndroidDownloadLanguage()
        {
            if (AppSettings.I != null)
            {
                switch (AppSettings.I.Language)
                {
                    case GameLanguage.Russian: return "ru";
                    case GameLanguage.Turkish: return "tr";
                    case GameLanguage.German: return "de";
                    default: return "en";
                }
            }
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.German: return "de";
                default: return "en";
            }
        }
#endif
    }
}
