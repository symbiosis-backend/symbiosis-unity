using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame
{
    public sealed class ProfilePresenceHeartbeat : MonoBehaviour
    {
        private const float IntervalSeconds = 20f;
        private const string PresencePath = "/presence/heartbeat";

        private float nextSendTime;
        private bool sending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode)
                return;

            if (FindAnyObjectByType<ProfilePresenceHeartbeat>() != null)
                return;

            GameObject root = new GameObject("ProfilePresenceHeartbeat");
            PersistentObjectUtility.DontDestroyOnLoad(root);
            root.AddComponent<ProfilePresenceHeartbeat>();
        }

        private void Update()
        {
            if (sending || Time.unscaledTime < nextSendTime)
                return;

            ProfileService service = ProfileService.I;
            PlayerProfile profile = service != null ? service.Current : null;
            string token = service != null ? service.CurrentSessionToken : string.Empty;
            if (profile == null || string.IsNullOrWhiteSpace(token))
            {
                nextSendTime = Time.unscaledTime + 3f;
                return;
            }

            nextSendTime = Time.unscaledTime + IntervalSeconds;
            StartCoroutine(SendHeartbeat(token, profile));
        }

        private IEnumerator SendHeartbeat(string token, PlayerProfile profile)
        {
            sending = true;

            PresenceHeartbeatPayload payload = new PresenceHeartbeatPayload
            {
                token = token,
                state = "online",
                mode = "symbiosis",
                screen = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                characterId = profile != null ? profile.OnlinePlayerId : string.Empty,
                dynastyName = profile != null ? profile.DynastyName : string.Empty,
                cosmicWorld = Cosmic.CosmicPresenceService.I != null ? Cosmic.CosmicPresenceService.I.CurrentWorldKey : Cosmic.CosmicPresenceService.CoreWorld,
                cosmicStarLevel = Cosmic.CosmicPresenceService.I != null ? Cosmic.CosmicPresenceService.I.StarLevel : 1,
                cosmicStarCharge = Cosmic.CosmicPresenceService.I != null ? Cosmic.CosmicPresenceService.I.StarCharge01 : 0f,
                cosmicPresenceSeconds = Cosmic.CosmicPresenceService.I != null ? Cosmic.CosmicPresenceService.I.TotalPresenceSeconds : 0d,
                clientVersionCode = BackendEndpoints.GetClientVersionCode()
            };

            string json = JsonUtility.ToJson(payload);
            using UnityWebRequest request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, PresencePath), "POST");
            byte[] body = Encoding.UTF8.GetBytes(json);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 8;

            yield return request.SendWebRequest();

            if (BackendEndpoints.RequestFailed(request))
                Debug.LogWarning("[ProfilePresenceHeartbeat] Heartbeat failed: " + request.error);
            else
            {
                PresenceHeartbeatResponse response = JsonUtility.FromJson<PresenceHeartbeatResponse>(request.downloadHandler.text);
                if (response != null && response.success)
                {
                    Cosmic.DLWImperialWorldClock.ApplyServerIso8601(response.checkedAt);
                    if (response.cosmicStarLevel > 0)
                    {
                        Cosmic.CosmicPresenceService.Ensure().ApplyServerState(
                            response.cosmicWorld,
                            response.cosmicPresenceSeconds,
                            response.cosmicStarLevel);
                    }
                }
            }

            sending = false;
        }

        [Serializable]
        private sealed class PresenceHeartbeatPayload
        {
            public string token;
            public string state;
            public string mode;
            public string screen;
            public string matchId;
            public string characterId;
            public string dynastyName;
            public string cosmicWorld;
            public int cosmicStarLevel;
            public float cosmicStarCharge;
            public double cosmicPresenceSeconds;
            public int clientVersionCode;
        }

        [Serializable]
        private sealed class PresenceHeartbeatResponse
        {
            public bool success;
            public string cosmicWorld;
            public int cosmicStarLevel;
            public double cosmicPresenceSeconds;
            public string checkedAt;
        }
    }
}
