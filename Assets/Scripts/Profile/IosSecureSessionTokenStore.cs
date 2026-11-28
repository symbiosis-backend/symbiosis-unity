using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MahjongGame
{
    // The native bridge owns the Keychain query and never exposes a PlayerPrefs fallback.
    internal static class IosSecureSessionTokenStore
    {
        private const int ItemNotFound = -25300;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal", EntryPoint = "SymbiosisKeychainLoad")]
        private static extern int LoadNative(string account, out IntPtr token);

        [DllImport("__Internal", EntryPoint = "SymbiosisKeychainSave")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool SaveNative(string account, string token);

        [DllImport("__Internal", EntryPoint = "SymbiosisKeychainClear")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool ClearNative(string account);

        [DllImport("__Internal", EntryPoint = "SymbiosisKeychainFree")]
        private static extern void FreeNative(IntPtr value);
#endif

        internal static bool TryLoad(string account, out string token)
        {
            token = string.Empty;
#if UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(account)) return false;
            IntPtr nativeToken = IntPtr.Zero;
            try
            {
                int status = LoadNative(account, out nativeToken);
                if (status == ItemNotFound) return true;
                if (status != 0)
                {
                    Debug.LogWarning("[ProfileService] iOS secure session load failed: " + status);
                    return false;
                }

                token = nativeToken == IntPtr.Zero ? string.Empty : Marshal.PtrToStringUTF8(nativeToken) ?? string.Empty;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfileService] iOS secure session load unavailable: " + error.GetType().Name);
                return false;
            }
            finally
            {
                if (nativeToken != IntPtr.Zero) FreeNative(nativeToken);
            }
#else
            return false;
#endif
        }

        internal static bool TryStore(string account, string token)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(account) || string.IsNullOrWhiteSpace(token)) return false;
            try { return SaveNative(account, token); }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfileService] iOS secure session save unavailable: " + error.GetType().Name);
                return false;
            }
#else
            return false;
#endif
        }

        internal static bool TryClear(string account)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrWhiteSpace(account)) return false;
            try { return ClearNative(account); }
            catch (Exception error)
            {
                Debug.LogWarning("[ProfileService] iOS secure session clear unavailable: " + error.GetType().Name);
                return false;
            }
#else
            return false;
#endif
        }
    }
}
