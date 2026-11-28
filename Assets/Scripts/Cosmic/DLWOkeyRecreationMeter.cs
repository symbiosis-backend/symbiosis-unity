using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Bridges paid active Öz Okey play to the server-authoritative recreation meter.
    /// The predicate must be true only during live gameplay, never in lobby, rules, result, focus loss or paused screens. Rewards use server time (60 seconds).
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWOkeyRecreationMeter : MonoBehaviour
    {
        private const string ArcadeId = "oz-okey";
        private const string RouteRoot = "/dynasty/world/oz-okey/recreation/";
        private const float HeartbeatSeconds = 10f;
        private const float RetrySeconds = 5f;

        [Serializable]
        private sealed class RequestBody
        {
            public string token;
            public string connectionId;
            public string arcadeId;
            public string gameSessionId;
            public string tableId;
            public string gameKind;
            public string phase;
            public string sessionId;
            public int sequence;
        }

        [Serializable]
        private sealed class ResponseBody
        {
            public bool success;
            public string error;
            public string sessionId;
            public string characterId;
            public string status;
            public int sequence;
            public int recreation;
            public int appliedGain;
        }

        private readonly struct TransportResult
        {
            internal readonly long StatusCode;
            internal readonly ResponseBody Response;
            internal TransportResult(long statusCode, ResponseBody response)
            {
                StatusCode = statusCode;
                Response = response;
            }
        }

        private sealed class Transport : MonoBehaviour
        {
            private static Transport instance;

            internal static Transport Instance
            {
                get
                {
                    if (instance != null) return instance;
                    var host = new GameObject("DLWArcadeRecreationTransport");
                    host.hideFlags = HideFlags.HideAndDontSave;
                    DontDestroyOnLoad(host);
                    instance = host.AddComponent<Transport>();
                    return instance;
                }
            }

            internal void Send(string operation, RequestBody body, Action<TransportResult> completed)
            {
                StartCoroutine(SendRoutine(operation, body, completed));
            }

            private static IEnumerator SendRoutine(string operation, RequestBody body, Action<TransportResult> completed)
            {
                using var request = new UnityWebRequest(
                    BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, RouteRoot + operation), "POST");
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                ProfileService.ApplySessionAuthorization(request, body.token);
                BackendEndpoints.ApplyClientVersionHeaders(request);
                request.timeout = 8;
                yield return request.SendWebRequest();
                ResponseBody response = null;
                if (!string.IsNullOrWhiteSpace(request.downloadHandler.text))
                {
                    try { response = JsonUtility.FromJson<ResponseBody>(request.downloadHandler.text); }
                    catch (ArgumentException) { }
                }
                completed?.Invoke(new TransportResult(request.responseCode, response));
            }

            private void OnDestroy()
            {
                if (instance == this) instance = null;
            }
        }

        private float endpointRetryAt;
        private Func<bool> activePredicate;
        private string sessionId;
        private string sessionToken;
        private string connectionId;
        private string characterId;
        private string paidSessionId, paidTableId;
        private Func<string> gameSession;
        private Func<string> tableSession;
        private int confirmedSequence;
        private int pendingSequence;
        private bool desiredActive;
        private bool sessionReady;
        private bool requestInFlight;
        private bool ending;
        private float nextRequestAt;
        private int sessionGeneration;

        internal static DLWOkeyRecreationMeter Attach(GameObject overlay, Func<bool> active, Func<string> gameSession, Func<string> tableSession)
        {
            if (overlay == null) return null;
            var meter = overlay.GetComponent<DLWOkeyRecreationMeter>();
            if (meter == null) meter = overlay.AddComponent<DLWOkeyRecreationMeter>();
            meter.activePredicate = active;
            meter.gameSession=gameSession;meter.tableSession=tableSession;
            return meter;
        }

        private void Update()
        {
            if (Time.unscaledTime < endpointRetryAt) return;
            bool active = false;
            try { active = activePredicate != null && activePredicate(); }
            catch (Exception) { active = false; }
            if (active != desiredActive)
            {
                desiredActive = active;
                if (!active) RequestEnd();
            }
            if (!desiredActive || requestInFlight || Time.unscaledTime < nextRequestAt) return;
            if (!sessionReady) RequestBegin();
            else RequestHeartbeat();
        }

        private RequestBody Body(int sequence = 0)
        {
            return new RequestBody
            {
                token = sessionToken,
                connectionId = connectionId,
                arcadeId = ArcadeId,
                gameSessionId = paidSessionId,
                tableId = paidTableId,
                gameKind = string.IsNullOrEmpty(paidTableId)?"solo":"multiplayer",
                phase = "active",
                sessionId = sessionId,
                sequence = sequence
            };
        }

        private bool CaptureContext(bool createSession)
        {
            string token = ProfileService.GetCurrentSessionToken();
            string connection = DLWOnlineWorldRuntime.CurrentConnectionId;
            string activeCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(connection) ||
                string.IsNullOrWhiteSpace(activeCharacter)) return false;
            if (createSession)
            {
                paidSessionId=gameSession?.Invoke();paidTableId=tableSession?.Invoke();
                if(string.IsNullOrEmpty(paidSessionId) && string.IsNullOrEmpty(paidTableId))return false;
                sessionId = Guid.NewGuid().ToString("N");
                sessionToken = token;
                connectionId = connection;
                characterId = activeCharacter;
                confirmedSequence = pendingSequence = 0;
            }
            return token == sessionToken && connection == connectionId && activeCharacter == characterId && paidSessionId==gameSession?.Invoke() && paidTableId==tableSession?.Invoke();
        }

        private void RequestBegin()
        {
            if (!CaptureContext(string.IsNullOrEmpty(sessionId)))
            {
                ClearSession();
                nextRequestAt = Time.unscaledTime + RetrySeconds;
                return;
            }
            requestInFlight = true;
            int generation = sessionGeneration;
            RequestBody requestBody = Body();
            var owner = this;
            Transport.Instance.Send("begin", requestBody, result =>
            {
                if (owner == null)
                {
                    if (result.Response != null && result.Response.success)
                        SendDetachedEnd(requestBody.token, requestBody.connectionId, requestBody.sessionId);
                    return;
                }
                // Closing/focus loss clears the local session before this request can
                // finish. A successful late begin must be closed with the captured
                // context; otherwise the server keeps its active lease after the UI
                // has already left gameplay.
                if (generation != sessionGeneration || !owner.isActiveAndEnabled)
                {
                    if (result.Response != null && result.Response.success)
                        SendDetachedEnd(requestBody.token, requestBody.connectionId, requestBody.sessionId);
                    return;
                }
                requestInFlight = false;
                if (result.StatusCode == 404) { endpointRetryAt = Time.unscaledTime + 30f; ClearSession(); return; }
                if (result.Response != null && result.Response.success)
                {
                    sessionReady = true;
                    nextRequestAt = Time.unscaledTime + HeartbeatSeconds;
                    if (!desiredActive) RequestEnd();
                }
                else nextRequestAt = Time.unscaledTime + RetrySeconds;
            });
        }

        private void RequestHeartbeat()
        {
            if (!CaptureContext(false)) { RequestEnd(); return; }
            requestInFlight = true;
            pendingSequence = confirmedSequence + 1;
            int generation = sessionGeneration;
            RequestBody requestBody = Body(pendingSequence);
            var owner = this;
            Transport.Instance.Send("heartbeat", requestBody, result =>
            {
                if (owner == null) return;
                if (generation != sessionGeneration) return;
                requestInFlight = false;
                if (result.StatusCode == 404) { endpointRetryAt = Time.unscaledTime + 30f; ClearSession(); return; }
                if (result.Response != null && result.Response.success)
                {
                    confirmedSequence = pendingSequence;
                    nextRequestAt = Time.unscaledTime + HeartbeatSeconds;
                    if (!desiredActive) RequestEnd();
                    return;
                }
                if (result.StatusCode == 409)
                {
                    ClearSession();
                    nextRequestAt = Time.unscaledTime + RetrySeconds;
                }
                else nextRequestAt = Time.unscaledTime + RetrySeconds;
            });
        }

        private void RequestEnd()
        {
            if (requestInFlight || ending || string.IsNullOrEmpty(sessionId)) return;
            if (!sessionReady) { ClearSession(); return; }
            ending = requestInFlight = true;
            int generation = sessionGeneration;
            RequestBody requestBody = Body();
            var owner = this;
            Transport.Instance.Send("end", requestBody, result =>
            {
                if (owner == null) return;
                if (generation != sessionGeneration) return;
                requestInFlight = ending = false;
                if (result.StatusCode == 404) endpointRetryAt = Time.unscaledTime + 30f;
                ClearSession();
                if (desiredActive) nextRequestAt = Mathf.Max(Time.unscaledTime,endpointRetryAt);
            });
        }

        private void ClearSession()
        {
            sessionGeneration++;
            sessionId = sessionToken = connectionId = characterId = null;
            confirmedSequence = pendingSequence = 0;
            sessionReady = false;
            ending = requestInFlight = false;
        }

        private static void SendDetachedEnd(string token, string connection, string session)
        {
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(connection) || string.IsNullOrWhiteSpace(session)) return;
            Transport.Instance.Send("end", new RequestBody
            {
                token = token,
                connectionId = connection,
                arcadeId = ArcadeId,
                sessionId = session
            }, null);
        }

        private void OnDisable()
        {
            desiredActive = false;
            if (sessionReady)
                SendDetachedEnd(sessionToken, connectionId, sessionId);
            ClearSession();
        }

        private void OnDestroy()
        {
            activePredicate = null;
            desiredActive = false;
            if (sessionReady)
                SendDetachedEnd(sessionToken, connectionId, sessionId);
            ClearSession();
        }
    }
}
