using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace MahjongGame
{
    public sealed class GoogleIdentityService : MonoBehaviour
    {
        [Serializable]
        private sealed class GoogleAuthConfig
        {
            public string webClientId;
        }

        private static GoogleIdentityService instance;
        private readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();
        private Action<bool, string, string> pendingCallback;
#if UNITY_ANDROID && !UNITY_EDITOR
        private object pendingProxy;
#endif

        public static bool IsPlatformSupported
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return true;
#else
                return false;
#endif
            }
        }

        public static void SignIn(string nonce, Action<bool, string, string> completed)
        {
            EnsureInstance().BeginSignIn(nonce, completed);
        }

        public static void SignOut(Action<bool, string> completed = null)
        {
            EnsureInstance().BeginSignOut(completed);
        }

        private static GoogleIdentityService EnsureInstance()
        {
            if (instance != null)
                return instance;

            GameObject serviceObject = new GameObject("GoogleIdentityService");
            DontDestroyOnLoad(serviceObject);
            instance = serviceObject.AddComponent<GoogleIdentityService>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            while (mainThreadActions.TryDequeue(out Action action))
                action?.Invoke();
        }

        private void BeginSignIn(string nonce, Action<bool, string, string> completed)
        {
            if (pendingCallback != null)
            {
                completed?.Invoke(false, string.Empty, "Google sign-in is already running.");
                return;
            }

            string webClientId = LoadWebClientId();
            if (string.IsNullOrWhiteSpace(webClientId))
            {
                completed?.Invoke(false, string.Empty, "Google Web client ID is not configured.");
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            pendingCallback = completed;
            pendingProxy = new GoogleSignInProxy(this);
            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaClass bridge = new AndroidJavaClass("com.ozkullar.symbiosis.auth.GoogleIdentityBridge");
                bridge.CallStatic("signIn", activity, webClientId.Trim(), nonce ?? string.Empty, pendingProxy);
            }
            catch (Exception ex)
            {
                Complete(false, string.Empty, "Google sign-in could not start: " + ex.Message);
            }
#else
            completed?.Invoke(false, string.Empty, "Google sign-in is available in the Android build.");
#endif
        }

        private void BeginSignOut(Action<bool, string> completed)
        {
            if (pendingCallback != null)
            {
                completed?.Invoke(false, "Google authentication is already running.");
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            pendingCallback = (success, _, error) => completed?.Invoke(success, error);
            pendingProxy = new GoogleSignInProxy(this);
            try
            {
                using AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using AndroidJavaClass bridge = new AndroidJavaClass("com.ozkullar.symbiosis.auth.GoogleIdentityBridge");
                bridge.CallStatic("signOut", activity, pendingProxy);
            }
            catch (Exception ex)
            {
                Complete(false, string.Empty, "Google sign-out could not start: " + ex.Message);
            }
#else
            completed?.Invoke(true, string.Empty);
#endif
        }

        private static string LoadWebClientId()
        {
            TextAsset configAsset = global::DownloadedResources.Load<TextAsset>("GoogleAuthConfig");
            if (configAsset == null || string.IsNullOrWhiteSpace(configAsset.text))
                return string.Empty;

            try
            {
                GoogleAuthConfig config = JsonUtility.FromJson<GoogleAuthConfig>(configAsset.text);
                return config != null ? config.webClientId ?? string.Empty : string.Empty;
            }
            catch (Exception ex)
            {
                Debug.LogError("[GoogleIdentityService] Invalid GoogleAuthConfig.json: " + ex.Message);
                return string.Empty;
            }
        }

        private void QueueComplete(bool success, string idToken, string error)
        {
            mainThreadActions.Enqueue(() => Complete(success, idToken, error));
        }

        private void Complete(bool success, string idToken, string error)
        {
            Action<bool, string, string> callback = pendingCallback;
            pendingCallback = null;
#if UNITY_ANDROID && !UNITY_EDITOR
            pendingProxy = null;
#endif
            callback?.Invoke(success, idToken ?? string.Empty, error ?? string.Empty);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private sealed class GoogleSignInProxy : AndroidJavaProxy
        {
            private readonly GoogleIdentityService owner;

            public GoogleSignInProxy(GoogleIdentityService owner)
                : base("com.ozkullar.symbiosis.auth.GoogleIdentityCallback")
            {
                this.owner = owner;
            }

            public void onSuccess(string idToken)
            {
                owner.QueueComplete(true, idToken, string.Empty);
            }

            public void onError(string code, string message)
            {
                string error = string.IsNullOrWhiteSpace(message) ? code : message;
                owner.QueueComplete(false, string.Empty, error);
            }
        }
#endif
    }
}
