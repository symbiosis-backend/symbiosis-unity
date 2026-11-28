using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal static class DLWWarmCircuitMentorService
    {
        internal const string Electronics = "electronics";
        internal const string Diagnostics = "diagnostics";
        internal const string Materials = "materials";

        [Serializable]
        internal sealed class ProfessionState
        {
            public string professionId;
            public bool unlocked, accepted, lessonCompleted, rewardPending;
            public DLWProfessionSkillProgress progress;
        }

        [Serializable]
        internal sealed class ProfessionSet
        {
            public ProfessionState electronics, diagnostics, materials;

            internal ProfessionState Get(string skillId) => skillId switch
            {
                Electronics => electronics,
                Diagnostics => diagnostics,
                Materials => materials,
                _ => null
            };
        }

        [Serializable]
        internal sealed class Response
        {
            public bool success, replayed;
            public string error, characterId;
            public DLWOnlineImperialWalletSnapshot wallet;
            public int sectorReputation, requiredSectorReputation, solCost;
            public ProfessionSet professions;
            public DLWProfessionSkillProgress progress;

            internal ProfessionState Get(string skillId) => professions?.Get(skillId);
        }

        [Serializable]
        private sealed class Request
        {
            public string token, characterId, skillId, method, transactionId;
        }

        private const string Route = "/dynasty/world/professions/warm-circuit/";
        private static readonly Dictionary<string, string> PendingTransactions = new();
        private static Response currentResponse;
        private static string currentCharacter, currentToken;
        private static int requestSequence, lastAppliedSequence, mutationGeneration, mutationsInFlight;

        internal static ProfessionSet Current => IsCurrent ? currentResponse?.professions : null;
        internal static Response CurrentResponse => IsCurrent ? currentResponse : null;
        internal static bool Supports(string skillId) =>
            skillId is Electronics or Diagnostics or Materials;
        private static bool IsCurrent => currentCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
            currentToken == ProfileService.GetCurrentSessionToken();

        internal static int Stage(string skillId)
        {
            ProfessionState state = Current?.Get(skillId);
            if (state == null || !state.accepted) return 0;
            if (state.unlocked) return 4;
            if (state.rewardPending || state.lessonCompleted) return 3;
            return state.accepted ? 1 : 0;
        }

        internal static IEnumerator Refresh(Action<Response> completed = null) =>
            Status(Electronics, completed);

        internal static IEnumerator Status(string skillId, Action<Response> completed) =>
            Send("status", skillId, null, false, completed);

        internal static IEnumerator Offer(string skillId, string method, Action<Response> completed) =>
            Send("offer", skillId, method, true, completed);

        internal static IEnumerator Lesson(string skillId, Action<Response> completed) =>
            Send("lesson", skillId, null, true, completed);

        internal static IEnumerator Claim(string skillId, Action<Response> completed) =>
            Send("claim", skillId, null, true, completed);

        private static IEnumerator Send(string operation, string skillId, string method, bool mutation,
            Action<Response> completed)
        {
            string token = ProfileService.GetCurrentSessionToken();
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(characterId) ||
                !Supports(skillId))
            {
                completed?.Invoke(null);
                yield break;
            }

            int sequence = ++requestSequence;
            int generationAtStart = mutationGeneration;
            if (mutation) { mutationGeneration++; mutationsInFlight++; }
            string transactionKey = token + "|" + characterId + "|" + skillId + "|" + operation + "|" + method;
            string transactionId = null;
            if (mutation)
            {
                if (!PendingTransactions.TryGetValue(transactionKey, out transactionId))
                {
                    transactionId = Guid.NewGuid().ToString("N");
                    PendingTransactions[transactionKey] = transactionId;
                }
            }

            var payload = new Request
            {
                token = token,
                characterId = characterId,
                skillId = skillId,
                method = method,
                transactionId = transactionId
            };
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, Route + operation), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (mutation) mutationsInFlight = Math.Max(0, mutationsInFlight - 1);

            if (token != ProfileService.GetCurrentSessionToken() ||
                characterId != DLWOnlineCharacterRosterService.ActiveCharacterId)
            {
                completed?.Invoke(null);
                yield break;
            }

            Response response = null;
            try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
            catch (ArgumentException) { }

            bool uncertain = request.result == UnityWebRequest.Result.ConnectionError ||
                request.responseCode >= 500 || response == null;
            if (mutation && !uncertain)
            {
                PendingTransactions.Remove(transactionKey);
                mutationGeneration++;
            }

            bool applySnapshot = response?.success == true && sequence > lastAppliedSequence &&
                (mutation || generationAtStart == mutationGeneration && mutationsInFlight == 0);
            if (applySnapshot)
            {
                lastAppliedSequence = sequence;
                currentResponse = response;
                currentCharacter = characterId;
                currentToken = token;
                if (response.wallet != null) DLWImperialCurrencyService.ApplyServer(response.wallet);
                Apply(response.professions?.electronics?.progress);
                Apply(response.professions?.diagnostics?.progress);
                Apply(response.professions?.materials?.progress);
                if (response.progress != null && response.Get(skillId)?.progress == null)
                    Apply(response.progress);
            }
            completed?.Invoke(response);

            void Apply(DLWProfessionSkillProgress progress)
            {
                if (progress != null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(characterId, progress, token);
            }
        }
    }
}
