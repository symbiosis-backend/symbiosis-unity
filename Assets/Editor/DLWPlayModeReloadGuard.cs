#if UNITY_EDITOR
using UnityEditor;

// Runtime services and FishNet sessions cannot survive a hot assembly reload.
// Keep this policy local to this editor process; never change global EditorPrefs.
[InitializeOnLoad]
internal static class DLWPlayModeReloadGuard
{
    private static bool held;

    static DLWPlayModeReloadGuard()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        EditorApplication.quitting += Release;
        if (EditorApplication.isPlaying)
            Acquire();
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            Acquire();
        else if (state == PlayModeStateChange.EnteredEditMode)
            Release();
    }

    private static void Acquire()
    {
        if (held)
            return;
        AssetDatabase.DisallowAutoRefresh();
        try
        {
            EditorApplication.LockReloadAssemblies();
            held = true;
        }
        catch
        {
            AssetDatabase.AllowAutoRefresh();
            throw;
        }
    }

    private static void Release()
    {
        if (!held)
            return;
        held = false;
        try
        {
            AssetDatabase.AllowAutoRefresh();
        }
        finally
        {
            EditorApplication.UnlockReloadAssemblies();
        }
    }
}
#endif
