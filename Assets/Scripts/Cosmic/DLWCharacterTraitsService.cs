using System;
using System.Collections;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    [Serializable] internal sealed class DLWCharacterTraitRecord
    { public string id, title, group, icon, description; }
    [Serializable] internal sealed class DLWCharacterTraitsResponse
    { public bool success; public string characterId, error; public DLWCharacterTraitRecord[] traits; }
    internal static class DLWCharacterTraitsService
    {
        internal static IEnumerator Fetch(string characterId, Action<DLWCharacterTraitsResponse> completed)
        {
            string token = ProfileService.GetCurrentSessionToken();
            using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/characters/" + UnityWebRequest.EscapeURL(characterId) + "/traits"));
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 10;
            yield return request.SendWebRequest();
            DLWCharacterTraitsResponse result = null;
            try { result = JsonUtility.FromJson<DLWCharacterTraitsResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (!string.Equals(token, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal))
                result = new DLWCharacterTraitsResponse { error = "invalid-session" };
            if (BackendEndpoints.RequestFailed(request) || result == null || !result.success || result.characterId != characterId || result.traits == null)
                result = new DLWCharacterTraitsResponse { error = result?.error ?? "character-traits-unavailable" };
            completed(result);
        }
    }
}
