using System;
using UnityEngine;

namespace MahjongGame.Content
{
    [Serializable]
    internal sealed class RemoteContentPilotManifest
    {
        public const string ResourcesPath = "Content/remote-content-pilot-manifest";

        public string version;
        public string standaloneWindows64CatalogUrl;
        public string androidCatalogUrl;
        public string packLabel;
        public string[] spriteAddresses;

        public string CatalogUrl
        {
            get
            {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                return standaloneWindows64CatalogUrl;
#elif UNITY_ANDROID
                return androidCatalogUrl;
#else
                return string.Empty;
#endif
            }
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(version) &&
                                    !string.IsNullOrWhiteSpace(CatalogUrl) &&
                                    !string.IsNullOrWhiteSpace(packLabel) &&
                                    spriteAddresses != null && spriteAddresses.Length > 0;

        public static RemoteContentPilotManifest Load()
        {
            TextAsset asset = Resources.Load<TextAsset>(ResourcesPath);
            if (asset == null || string.IsNullOrWhiteSpace(asset.text))
                return null;

            try { return JsonUtility.FromJson<RemoteContentPilotManifest>(asset.text); }
            catch (ArgumentException exception)
            {
                Debug.LogWarning("[RemoteContentService] Invalid pilot manifest: " + exception.Message);
                return null;
            }
        }
    }

    public enum RemoteContentPilotState { Skipped, Initializing, LoadingCatalog, Downloading, Preloading, Ready, Failed }
}
