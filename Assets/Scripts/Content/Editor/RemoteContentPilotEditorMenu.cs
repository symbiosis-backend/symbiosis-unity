#if UNITY_EDITOR
using MahjongGame.Content;
using UnityEditor;
using UnityEngine;

namespace MahjongGame.Content.Editor
{
    internal static class RemoteContentPilotEditorMenu
    {
        private const string MenuRoot = "Tools/Dynasty Legacy/Remote Content/Pilot/";

        [MenuItem(MenuRoot + "Log diagnostics")]
        private static void LogDiagnostics()
        {
            Debug.Log("[RemoteContentPilot] " + RemoteContentService.PilotDiagnostics);
        }

        [MenuItem(MenuRoot + "Clear pilot pack cache and retry", true)]
        private static bool ValidateClearPilotPackCacheAndRetry()
        {
            return Application.isPlaying;
        }

        [MenuItem(MenuRoot + "Clear pilot pack cache and retry")]
        private static void ClearPilotPackCacheAndRetry()
        {
            RemoteContentService.ClearPilotCacheAndRetryForTesting();
        }
    }
}
#endif
