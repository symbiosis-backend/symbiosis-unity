#if UNITY_EDITOR
using System;
using MahjongGame.Content;
using UnityEditor;
using UnityEngine;

public static class LocalContentEditorCheck
{
    [MenuItem("Tools/Dynasty Legacy/Remote Content/Validate local Editor assets")]
    public static void Validate()
    {
        if (FullGameContentService.Enabled || !FullGameContentService.IsReady || !RemoteContentService.IsPilotReady)
            throw new InvalidOperationException("Editor is waiting for downloaded content.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Entry.unity") == null)
            throw new InvalidOperationException("Local Entry scene is missing.");
        FullGameResourceProvider.Register();
        string[] keys = {
            "DynastyLegacy/UI/dlw_home_entry_interior_v30",
            "DynastyLegacy/UI/dlw_home_management_interior_v82",
            "DynastyLegacy/dlw_lastlight_rest_interior_v117",
            "DynastyLegacy/dlw_slums_hygiene_interior_v173",
            "DynastyLegacy/UI/dlw_personal_storage_interior_v71",
            "DynastyLegacy/UI/dlw_home_management_empty_shelf_v1"
        };
        foreach (string key in keys)
            if (DownloadedResources.Load<Sprite>(key) == null)
                throw new InvalidOperationException("Local Editor sprite unavailable: " + key);
        Debug.Log("[LocalContentEditorCheck] PASS: full/pilot gates bypassed, local Entry and six housing sprites available. No player download performed.");
    }
}
#endif
