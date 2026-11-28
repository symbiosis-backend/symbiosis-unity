using MahjongGame.Content;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    // Existing resource keys remain stable, but migrated art must come from the downloaded pack.
    internal static class DLWHomeContentSprites
    {
        internal static Sprite Load(string resource)
        {
#if UNITY_EDITOR
            return global::DownloadedResources.Load<Sprite>(resource);
#else
            if (FullGameContentService.Enabled) return global::DownloadedResources.Load<Sprite>(resource);
            if (RemoteContentService.TryGetSprite(resource, out Sprite sprite)) return sprite;
            if (RemoteContentService.IsPilotSpriteAddress(resource))
            {
                Debug.LogWarning("[DLW.HomeContent] Sprite requested before the content gate was ready: " + resource);
                return null;
            }
            return Resources.Load<Sprite>(resource);
#endif
        }
    }
}
