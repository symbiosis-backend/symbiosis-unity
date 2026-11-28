using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWWorldNpcRelationshipTier
    {
        public string id, title;
    }

    [Serializable]
    internal sealed class DLWWorldNpcFriendship
    {
        public bool isFriend;
        public int progress, requiredScore, requiredFamiliarity;
    }

    [Serializable]
    internal sealed class DLWWorldNpcRelationship
    {
        public int score, familiarity, conversationCount;
        public DLWWorldNpcRelationshipTier tier;
        public DLWWorldNpcFriendship friendship;
    }

    [Serializable]
    internal sealed class DLWWorldNpcIdentity
    {
        public string npcId, displayName, factionId, roleId, portraitId, biography;
    }

    [Serializable]
    internal sealed class DLWWorldNpcTalkResponse
    {
        public bool success;
        public string error, line;
        public int reputationDelta;
        public DLWWorldNpcIdentity npc;
        public DLWWorldNpcRelationship relationship;
    }

    [Serializable]
    internal sealed class DLWWorldNpcTalkRequest
    {
        public string characterId, transactionId;
    }

    internal static class DLWWorldNpcSocialService
    {
        internal static IEnumerator Talk(string npcId, string characterId, string transactionId,
            Action<DLWWorldNpcTalkResponse> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string path = "/dynasty/world/npcs/" + UnityWebRequest.EscapeURL(npcId) + "/talk";
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                new DLWWorldNpcTalkRequest { characterId = characterId, transactionId = transactionId })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            request.timeout = 8;
            yield return request.SendWebRequest();
            DLWWorldNpcTalkResponse response = null;
            try { response = JsonUtility.FromJson<DLWWorldNpcTalkResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (!string.Equals(session, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal))
                response = new DLWWorldNpcTalkResponse { error = "invalid-session" };
            if (BackendEndpoints.RequestFailed(request) || response == null || !response.success ||
                response.npc == null || response.npc.npcId != npcId)
                response = new DLWWorldNpcTalkResponse { error = response?.error ?? "npc-social-unavailable" };
            completed?.Invoke(response);
        }

        internal static string ErrorMessage(string error)
        {
            return error switch
            {
                "npc-social-too-far" => "ПОДЛЕТИТЕ БЛИЖЕ, ЧТОБЫ ВЫЙТИ НА ЛИЧНУЮ СВЯЗЬ",
                "npc-social-different-sector" => "NPC НАХОДИТСЯ В ДРУГОМ СЕКТОРЕ",
                "npc-social-npc-unavailable" => "NPC СЕЙЧАС НЕДОСТУПЕН",
                "npc-social-active-character-required" => "НУЖЕН АКТИВНЫЙ ПЕРСОНАЖ",
                "invalid-session" => "СЕССИЯ ЗАВЕРШЕНА",
                _ => "ЛИЧНАЯ СВЯЗЬ НЕДОСТУПНА"
            };
        }
    }
}
