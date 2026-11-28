using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal static class DLWDeveloperProfessionService
    {
        [Serializable] private sealed class Payload
        { public string token, characterId, skillId, transactionId; public int delta; }
        [Serializable] private sealed class UnlockPayload
        { public string token, characterId, skillId, transactionId; public bool setUnlocked; }
        [Serializable] private sealed class Response
        { public bool success; public string characterId, skillId; public DLWProfessionSkillProgress progress; }
        internal static bool Available => ProfileService.I != null && ProfileService.I.HasVerifiedOzkullarDeveloperSession;

        internal static IEnumerator Adjust(string skillId, int delta, Action<bool> completed)
            => Change(skillId,delta,null,completed);
        internal static IEnumerator SetUnlocked(string skillId, bool unlocked, Action<bool> completed)
            => Change(skillId,0,unlocked,completed);
        private static IEnumerator Change(string skillId, int delta, bool? unlocked, Action<bool> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!Available || string.IsNullOrEmpty(character)) { completed(false); yield break; }
            var payload = new Payload { token = session, characterId = character, skillId = skillId,
                delta = delta, transactionId = Guid.NewGuid().ToString("N") };
            string json=unlocked.HasValue ? JsonUtility.ToJson(new UnlockPayload {token=session,characterId=character,
                skillId=skillId,transactionId=payload.transactionId,setUnlocked=unlocked.Value}) : JsonUtility.ToJson(payload);
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                    "/dynasty/world/developer/professions/adjust"), "POST");
                request.uploadHandler = new UploadHandlerRaw(bytes);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                BackendEndpoints.ApplyClientVersionHeaders(request);
                ProfileService.ApplySessionAuthorization(request, session);
                request.timeout = 8;
                yield return request.SendWebRequest();
                if (session != ProfileService.GetCurrentSessionToken() || character != DLWOnlineCharacterRosterService.ActiveCharacterId)
                { completed(false); yield break; }
                Response response = null;
                try { response = JsonUtility.FromJson<Response>(request.downloadHandler.text); }
                catch (ArgumentException) { }
                if (!BackendEndpoints.RequestFailed(request) && response != null && response.success &&
                    response.characterId == character && response.skillId == skillId && response.progress != null &&
                    response.progress.skillId == skillId)
                {
                    var progress = response.progress;
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(character, progress, session);
                    var pilot = DLWPilotingService.Current;
                    if (skillId == "piloting" && pilot != null)
                        DLWPilotingService.Apply(new DLWPilotingSnapshot { characterId = character, skillId = skillId,
                            mastery = progress.mastery, xp = progress.xp, nextPointXp = progress.nextPointXp,
                            unlocked=progress.unlocked,
                            revision = progress.revision, trainingCeiling = pilot.trainingCeiling,
                            minimumMastery = pilot.minimumMastery, rules = pilot.rules,
                            reason = !progress.unlocked ? "skill-locked" : progress.mastery < pilot.minimumMastery ? "skill-required" : "idle" }, session, character);
                    completed(true); yield break;
                }
                if (request.result != UnityWebRequest.Result.ConnectionError && request.responseCode < 500) break;
            }
            completed(false);
        }
    }
}
