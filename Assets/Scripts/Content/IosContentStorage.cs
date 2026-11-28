using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MahjongGame.Content
{
    // iOS persistentDataPath is Documents. Downloaded packs are recoverable and must
    // never be accepted for backup if the native exclusion cannot be applied.
    internal static class IosContentStorage
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "SymbiosisContentStorageExcludeFromBackup")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool ExcludeFromBackupNative(string path);
#endif

        internal static bool TryExcludeFromBackup(string path)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                if (ExcludeFromBackupNative(path)) return true;
                Debug.LogWarning("[FullContent] iOS could not exclude downloadable content from backup.");
            }
            catch (Exception error)
            {
                Debug.LogWarning("[FullContent] iOS backup exclusion unavailable: " + error.GetType().Name);
            }
            return false;
#else
            return true;
#endif
        }
    }
}
