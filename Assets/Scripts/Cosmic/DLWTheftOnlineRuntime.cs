using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWTheftInventorySnapshot
    {
        public string scanId;
        public string targetEntityId;
        public long revision;
        public int slotCount;
        public string[] resourceIds;
        public int[] amounts;
        public string expiresAt;
    }

    [Serializable]
    internal sealed class DLWTheftActionResponse
    {
        public bool success;
        public string error;
        public string resourceId;
        public int stolenAmount;
        public int retryAfterMs;
        public string serverTime;
        public DLWTheftInventorySnapshot inventory;
        public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        public DLWOnlinePlayerHangarSnapshot playerHangar;
    }

    [DisallowMultipleComponent]
    internal sealed class DLWTheftOnlineRuntime : MonoBehaviour
    {
        private const string ScanPath = "/dynasty/world/theft/scan";
        private const string StealPath = "/dynasty/world/theft/steal";

        [Serializable]
        private sealed class ScanPayload
        {
            public string token;
            public string connectionId;
            public string transactionId;
            public string characterId;
            public string targetEntityId;
        }

        [Serializable]
        private sealed class StealPayload
        {
            public string token;
            public string connectionId;
            public string transactionId;
            public string characterId;
            public string scanId;
            public int slotIndex;
        }

        internal static DLWTheftOnlineRuntime I { get; private set; }
        internal static bool IsBusy => I != null && I.requestInFlight;

        private bool requestInFlight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWTheftOnlineRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_TheftOnlineRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWTheftOnlineRuntime>();
        }

        private void Awake()
        {
            I = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (I == this) I = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            StopAllCoroutines();
            requestInFlight = false;
        }

        internal static bool TryScan(string targetEntityId, Action<DLWTheftActionResponse> completed)
        {
            if (!CanSendRequest() || string.IsNullOrWhiteSpace(targetEntityId))
                return false;
            I.StartCoroutine(I.Send(ScanPath, JsonUtility.ToJson(new ScanPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                characterId = DLWOnlineCharacterRosterService.ActiveCharacterId,
                targetEntityId = targetEntityId.Trim()
            }), completed));
            return true;
        }

        internal static bool TrySteal(string scanId, int slotIndex, Action<DLWTheftActionResponse> completed)
        {
            if (!CanSendRequest() || string.IsNullOrWhiteSpace(scanId) || slotIndex < 0)
                return false;
            I.StartCoroutine(I.Send(StealPath, JsonUtility.ToJson(new StealPayload
            {
                token = ProfileService.I.CurrentSessionToken,
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                characterId = DLWOnlineCharacterRosterService.ActiveCharacterId,
                scanId = scanId.Trim(),
                slotIndex = slotIndex
            }), completed));
            return true;
        }

        private static bool CanSendRequest()
        {
            return I != null && !I.requestInFlight && DLWOnlineWorldRuntime.HasFreshServerSnapshot &&
                !string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentConnectionId) &&
                !string.IsNullOrWhiteSpace(DLWOnlineCharacterRosterService.ActiveCharacterId) &&
                ProfileService.I != null && !string.IsNullOrWhiteSpace(ProfileService.I.CurrentSessionToken);
        }

        private IEnumerator Send(string path, string json, Action<DLWTheftActionResponse> completed)
        {
            requestInFlight = true;
            DLWTheftActionResponse response = null;
            using (UnityWebRequest request = CreateRequest(path, json))
            {
                yield return request.SendWebRequest();
                response = Parse(request);
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success)
                {
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    if (response.capsuleCargo != null)
                        DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                    if (response.playerHangar != null)
                        DLWPlayerShipHangarService.ApplyServer(response.playerHangar);
                }
                else if (response == null)
                {
                    response = new DLWTheftActionResponse
                    {
                        success = false,
                        error = request.result == UnityWebRequest.Result.ConnectionError
                            ? "connection-error" : "http-" + request.responseCode
                    };
                }
            }
            requestInFlight = false;
            completed?.Invoke(response);
        }

        private static DLWTheftActionResponse Parse(UnityWebRequest request)
        {
            if (string.IsNullOrWhiteSpace(request?.downloadHandler?.text)) return null;
            try { return JsonUtility.FromJson<DLWTheftActionResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private static UnityWebRequest CreateRequest(string path, string json)
        {
            UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request);
            request.timeout = 8;
            return request;
        }
    }
}
