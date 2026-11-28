using System;
using System.Collections;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    [Serializable] internal sealed class DLWCharacterSelfCareStep
    {
        public string activityId, title, needId, station;
        public float gain, durationSeconds;
        public int priceSolars, waterCost;
    }
    [Serializable] internal sealed class DLWCharacterSelfCarePlan
    {
        public DLWCharacterSelfCareStep[] steps;
        public int priceSolars, waterCost, rationCost;
    }
    [Serializable] internal sealed class DLWCharacterSelfCareActivity
    {
        public string transactionId, characterId, phase, station, title;
        public float remainingSeconds;
        public bool cancelRequested;
    }
    [Serializable] internal sealed class DLWCharacterSelfCareResult { public string status, error; }
    [Serializable] internal sealed class DLWCharacterSelfCareResponse
    {
        public bool success;
        public string error, characterId;
        public bool autoEnabled;
        public int modeRevision;
        public string autoWaitReason;
        public DLWCharacterSelfCarePlan plan;
        public DLWCharacterSelfCareActivity currentActivity;
        public DLWCharacterSelfCareResult lastResult;
        public bool HasCurrentActivity => success && currentActivity != null &&
            !string.IsNullOrWhiteSpace(currentActivity.transactionId) &&
            string.Equals(currentActivity.characterId, characterId, StringComparison.Ordinal) &&
            (currentActivity.phase == "travel" || currentActivity.phase == "service");
    }
    [Serializable] internal sealed class DLWCharacterSelfCareRequest { public string transactionId; public bool enabled; public int expectedRevision; }
    internal static class DLWCharacterSelfCareService
    {
        internal static IEnumerator Send(string characterId, string action, string transactionId,
            Action<DLWCharacterSelfCareResponse> completed, bool enabled = false, int expectedRevision = 0)
        {
            string token = ProfileService.GetCurrentSessionToken();
            string path = "/dynasty/world/characters/" + UnityWebRequest.EscapeURL(characterId) + "/selfcare" +
                (string.IsNullOrEmpty(action) ? "" : "/" + action);
            bool post = !string.IsNullOrEmpty(action);
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), post ? "POST" : "GET");
            request.downloadHandler = new DownloadHandlerBuffer();
            if (post)
            {
                request.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(
                    new DLWCharacterSelfCareRequest { transactionId = transactionId, enabled = enabled, expectedRevision = expectedRevision })));
                request.SetRequestHeader("Content-Type", "application/json");
            }
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            request.timeout = 10;
            yield return request.SendWebRequest();
            DLWCharacterSelfCareResponse response = null;
            try { response = JsonUtility.FromJson<DLWCharacterSelfCareResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            if (!string.Equals(token, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal))
                response = new DLWCharacterSelfCareResponse { error = "invalid-session" };
            if (BackendEndpoints.RequestFailed(request) || response == null || !response.success || response.characterId != characterId)
                response = new DLWCharacterSelfCareResponse { error = response?.error ?? "selfcare-unavailable" };
            // Unity may materialize a default inline object for a JSON null.
            // Only a server receipt with a valid phase represents an active outing.
            if (!response.HasCurrentActivity) response.currentActivity = null;
            completed(response);
        }
        internal static string Message(string error) => error switch
        {
            "invalid-session" => "Сессия завершена. Войдите снова.",
            "character-not-owned" => "Персонаж больше не входит в ваш род.",
            "character-busy" => "Персонаж занят. Сначала завершите текущее дело.",
            "social-presence-required" => "Ожидаем позицию персонажа в мире.",
            "selfcare-not-needed" => "Потребности уже в норме.",
            "selfcare-mode-conflict" => "Режим уже изменился. Повторите переключение.",
            "not-enough-sol" => "Недостаточно соляров для услуг.",
            "water-stock-empty" => "Недостаточно воды на складе сектора 3.",
            "ration-stock-empty" => "В таверне закончились пайки.",
            "resident-status-required" => "Для услуг нужен статус резидента.",
            "selfcare-housing-required" => "Для ухода и сна нужна прописка в Сотах.",
            "character-busy-selfcare" => "Персонаж уже восстанавливает потребности.",
            "selfcare-not-found" => "Выход уже завершён. Обновляем состояние.",
            "selfcare-no-route" => "Нет доступного маршрута к станции.",
            "social-route-unavailable" => "Нет доступного маршрута к станции.",
            _ => "Не удалось восстановить потребности. Попробуйте ещё раз."
        };
    }
}
