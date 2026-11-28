using System;
using System.Text;
using System.Threading.Tasks;
using MahjongGame.Networking;
using Unity.Services.Core;
using Unity.Services.Vivox;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWProximityVoiceRuntime : MonoBehaviour, IVivoxTokenProvider
    {
        [Serializable]
        private sealed class Request
        {
            public string action, connectionId, fromUserUri, channelUri;
        }

        [Serializable]
        private sealed class Reply
        {
            public string endpoint, domain, issuer, playerId, channelName, token;
            public int audibleDistance, conversationalDistance;
        }

        private const string Path = "/dynasty/world/voice/session";
        private const float WorldUnitsPerVoiceUnit = 32f;
        private string binding, channel;
        private string sessionToken, connectionId;
        private bool initialized, loggedIn, syncing, suspended, transmitting;
        private bool renderedReady;
        private float nextSyncAt;
        internal const string ShortcutId = "proximity-voice";
        private static DLWProximityVoiceRuntime instance;
        private Button control;
        private Transform positionProxy;
#if UNITY_ANDROID && !UNITY_EDITOR
        private bool requestingMicrophone;
        private string pendingMicrophoneBinding;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || instance != null) return;
            var root = new GameObject("DLWProximityVoice");
            DontDestroyOnLoad(root);
            instance = root.AddComponent<DLWProximityVoiceRuntime>();
            instance.positionProxy = new GameObject("Voice position").transform;
            instance.positionProxy.SetParent(root.transform, false);
        }

        private void Update()
        {
            bool inWorld = TryReadWorld(out string current, out Vector2 position);
            bool ready = inWorld && current == binding && channel != null;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (pendingMicrophoneBinding != null && Application.isFocused && !suspended)
            {
                string requestedBinding = pendingMicrophoneBinding;
                pendingMicrophoneBinding = null;
                if (ready && current == requestedBinding) StartTransmission();
            }
#endif
            if (transmitting && (!ready || !CanTransmit())) Mute();
            if (renderedReady != ready)
            {
                renderedReady = ready;
                DLWCharacterQuickSlotsRuntime.RefreshVoiceShortcut();
            }
            if (inWorld && control == null) control = DLWCollapsibleHudColumns.RegisterVoiceShortcut();
            if (!syncing && Time.unscaledTime >= nextSyncAt)
            {
                nextSyncAt = Time.unscaledTime + (channel == null ? 3f : .3f);
                Sync(inWorld ? current : null, position);
            }
        }

        private bool TryReadWorld(out string current, out Vector2 position)
        {
            current = null;
            position = default;
            var token = ProfileService.GetCurrentSessionToken();
            var connection = DLWOnlineWorldRuntime.CurrentConnectionId;
            if (suspended || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(connection) ||
                !DLWOnlineWorldRuntime.TryCaptureFishNetMotion(out _, out _, out _, out string scene,
                    out string sector, out _, out position, out _, out _))
                return false;
            current = token + "\n" + connection + "\n" + scene + "\n" + sector;
            return true;
        }

        private async void Sync(string current, Vector2 position)
        {
            string stage = "disconnect";
            syncing = true;
            try
            {
                if (current != binding || (current != null && !HasActiveChannel))
                {
                    Mute();
                    if (loggedIn) await VivoxService.Instance.LogoutAsync();
                    loggedIn = false;
                    channel = null;
                    binding = null;
                    if (current == null || !DLWOnlineWorldRuntime.HasFreshServerSnapshot ||
                        !TryReadWorld(out string latest, out _) || latest != current) return;
                    sessionToken = ProfileService.GetCurrentSessionToken();
                    connectionId = DLWOnlineWorldRuntime.CurrentConnectionId;
                    stage = "configure";
                    var config = await Post("configure");
                    if (config == null)
                    {
                        nextSyncAt = Time.unscaledTime + 15f;
                        return;
                    }
                    if (!TryReadWorld(out latest, out _) || latest != current) return;
                    if (!initialized)
                    {
                        stage = "unity-services";
                        await UnityServices.InitializeAsync(new InitializationOptions()
                            .SetVivoxCredentials(config.endpoint, config.domain, config.issuer));
                        stage = "vivox-initialize";
                        VivoxService.Instance.SetTokenProvider(this);
                        await VivoxService.Instance.InitializeAsync();
                        initialized = true;
                    }
                    stage = "vivox-login";
                    Mute();
                    await VivoxService.Instance.LoginAsync(new LoginOptions { PlayerId = config.playerId });
                    loggedIn = true;
                    Mute();
                    if (!TryReadWorld(out latest, out _) || latest != current)
                    {
                        await VivoxService.Instance.LogoutAsync();
                        loggedIn = false;
                        return;
                    }
                    stage = "vivox-join";
                    await VivoxService.Instance.JoinPositionalChannelAsync(config.channelName,
                        ChatCapability.AudioOnly, new Channel3DProperties(config.audibleDistance,
                            config.conversationalDistance, 1f, AudioFadeModel.InverseByDistance));
                    if (!TryReadWorld(out latest, out _) || latest != current)
                    {
                        await VivoxService.Instance.LogoutAsync();
                        loggedIn = false;
                        return;
                    }
                    channel = config.channelName;
                    binding = current;

                }
                if (channel != null && TryReadWorld(out string active, out position) && active == binding)
                {
                    stage = "position";
                    positionProxy.position = new Vector3(position.x, 0f, position.y) / WorldUnitsPerVoiceUnit;
                    VivoxService.Instance.Set3DPosition(positionProxy.gameObject, channel);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning($"DLW voice {stage} failed: {error.GetType().Name}.");
                Mute();
                binding = null;
                channel = null;
                nextSyncAt = Time.unscaledTime + 10f;
            }
            finally { syncing = false; }
        }

        private async Task<Reply> Post(string action, string from = null, string to = null)
        {
            var body = JsonUtility.ToJson(new Request
            {
                action = action, connectionId = connectionId, fromUserUri = from, channelUri = to,
            });
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 8;
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + sessionToken);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            var operation = request.SendWebRequest();
            while (!operation.isDone) await Task.Yield();
            if (!BackendEndpoints.RequestFailed(request))
                return JsonUtility.FromJson<Reply>(request.downloadHandler.text);
            Debug.LogWarning($"DLW voice {action} failed (HTTP {request.responseCode}).");
            return null;
        }

        public async Task<string> GetTokenAsync(string issuer = null, TimeSpan? expiration = null,
            string targetUserUri = null, string action = null, string channelUri = null,
            string fromUserUri = null, string realm = null)
        {
            var reply = await Post(action, fromUserUri, channelUri);
            if (string.IsNullOrEmpty(reply?.token)) throw new InvalidOperationException("Voice authorization unavailable.");
            return reply.token;
        }

        internal enum ShortcutState { None, Unavailable, Muted, Transmitting }
        internal static ShortcutState State => instance == null || !instance.renderedReady
            ? ShortcutState.Unavailable
            : instance.transmitting ? ShortcutState.Transmitting : ShortcutState.Muted;
        private bool HasActiveChannel => initialized && channel != null &&
            VivoxService.Instance.ActiveChannels.ContainsKey(channel);

        internal static void ToggleShortcut()
        {
            if (instance == null) return;
            if (instance.transmitting) instance.Mute();
            else instance.StartTransmission();
        }

        private static bool CanTransmit() => DLWCharacterQuickSlotsRuntime.HasVoiceShortcut &&
            !DLWCharacterQuickSlotsRuntime.IsDraggingShortcut &&
            !DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen && !DLWGameplayModalGuard.HasVisibleModal;

        private void StartTransmission()
        {
            if (!HasActiveChannel || !Application.isFocused || !CanTransmit() ||
                !TryReadWorld(out string active, out _) || active != binding) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                if (requestingMicrophone) return;
                requestingMicrophone = true;
                string requestedBinding = binding;
                var callbacks = new UnityEngine.Android.PermissionCallbacks();
                callbacks.PermissionGranted += _ =>
                {
                    requestingMicrophone = false;
                    pendingMicrophoneBinding = requestedBinding;
                };
                callbacks.PermissionDenied += _ =>
                {
                    requestingMicrophone = false;
                    Debug.LogWarning("DLW voice Android microphone permission denied.");
                };
                UnityEngine.Android.Permission.RequestUserPermission(
                    UnityEngine.Android.Permission.Microphone, callbacks);
                return;
            }
#endif
            VivoxService.Instance.UnmuteInputDevice();
            if (VivoxService.Instance.IsInputDeviceMuted)
            {
                Debug.LogWarning("DLW voice input remains muted.");
                return;
            }
            transmitting = true;
            DLWCharacterQuickSlotsRuntime.RefreshVoiceShortcut();
        }

        private void OnApplicationFocus(bool focused) { if (!focused && transmitting) Mute(); }
        private void OnApplicationPause(bool paused) { suspended = paused; if (paused && transmitting) Mute(); }
        private void Mute()
        {
            if (initialized) VivoxService.Instance.MuteInputDevice();
            if (!transmitting) return;
            transmitting = false;
            DLWCharacterQuickSlotsRuntime.RefreshVoiceShortcut();
        }
    }
}
