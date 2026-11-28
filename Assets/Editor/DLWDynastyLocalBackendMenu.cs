#if UNITY_EDITOR
using MahjongGame.Networking;
using UnityEditor;
using UnityEngine;

internal static class DLWDynastyLocalBackendMenu
{
    private const string MenuPath = "Tools/Dynasty Legacy/Use Local World Backend in Play Mode";

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        BackendEndpoints.UseLocalDynastyBackendInPlayMode =
            !BackendEndpoints.UseLocalDynastyBackendInPlayMode;
        Menu.SetChecked(MenuPath, BackendEndpoints.UseLocalDynastyBackendInPlayMode);
        Debug.Log("[Dynasty Legacy] Play Mode world backend: " +
            (BackendEndpoints.UseLocalDynastyBackendInPlayMode
                ? BackendEndpoints.DynastyLocalBaseUrl
                : BackendEndpoints.PrimaryBaseUrl));
    }

    [MenuItem(MenuPath, true)]
    private static bool Validate()
    {
        Menu.SetChecked(MenuPath, BackendEndpoints.UseLocalDynastyBackendInPlayMode);
        return true;
    }
}
#endif
