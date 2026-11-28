using System;

namespace MahjongGame.Content
{
    [Serializable] public sealed class FullGameContentConfig
    {
        public string version;
        public string windowsManifestUrl;
        public string androidManifestUrl;
        public string iosManifestUrl;
        public string entryScene = "Entry";
    }
    [Serializable] public sealed class FullGameContentManifest
    {
        public string version;
        public string platform;
        public FullGameContentPack[] packs;
        public FullGameContentResource[] resources;
        public FullGameContentScene[] scenes;
    }
    [Serializable] public sealed class FullGameContentPack
    {
        public string name, url, sha256;
        public long bytes;
        public string[] dependencies;
    }
    [Serializable] public sealed class FullGameContentResource
    {
        public string key, assetPath, bundle, assetType;
    }
    [Serializable] public sealed class FullGameContentScene
    {
        public string name, path, bundle;
    }
}
