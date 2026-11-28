using System;
using System.Collections;
using System.Globalization;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWAnomalyResearchService
    {
        private const string BasePath = "/dynasty/world/profession-science/anomalies/";

        [Serializable]
        internal sealed class CaseState
        {
            public string caseId;
            public string status;
            public string startedAt;
            public string readyAt;
            public string reportedAt;
        }

        [Serializable]
        internal sealed class Response
        {
            public bool success;
            public bool replayed;
            public bool atProvider;
            public string activeCharacterId;
            public string serverTime;
            public string error;
            public CaseState activeCase;
            public DLWProfessionSkillProgress progress;
        }

        [Serializable]
        private sealed class Request
        {
            public string token;
            public string characterId;
            public string transactionId;
            public string caseId;
        }

        internal static IEnumerator State(Action<Response> completed) =>
            Send("state", string.Empty, string.Empty, completed);

        internal static IEnumerator Start(Action<Response> completed) =>
            Send("start", Guid.NewGuid().ToString("N"), string.Empty, completed);

        internal static IEnumerator Complete(string caseId, Action<Response> completed) =>
            Send("complete", Guid.NewGuid().ToString("N"), caseId, completed);

        private static IEnumerator Send(string operation, string transactionId, string caseId,
            Action<Response> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrWhiteSpace(session) ||
                string.IsNullOrWhiteSpace(character))
            {
                completed?.Invoke(null);
                yield break;
            }

            var payload = new Request
            {
                token = session,
                characterId = character,
                transactionId = transactionId,
                caseId = caseId
            };
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, BasePath + operation), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 10;
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            yield return request.SendWebRequest();

            if (session != ProfileService.GetCurrentSessionToken() ||
                character != DLWOnlineCharacterRosterService.ActiveCharacterId)
            {
                completed?.Invoke(null);
                yield break;
            }
            try
            {
                completed?.Invoke(string.IsNullOrWhiteSpace(request.downloadHandler?.text)
                    ? null : JsonUtility.FromJson<Response>(request.downloadHandler.text));
            }
            catch (ArgumentException)
            {
                completed?.Invoke(null);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWAnomalyResearchRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1500f;
        private RectTransform provider, safeArea, worldRoot;
        private GameObject window;
        private TMP_Text status, body;
        private Button primary, refresh;
        private bool opened, minimized, loading;
        private DLWAnomalyResearchService.Response state;
        private string notice = string.Empty;

        internal static void Create(RectTransform provider, RectTransform safeArea, RectTransform worldRoot)
        {
            if (provider == null || safeArea == null || worldRoot == null ||
                provider.GetComponent<DLWAnomalyResearchRuntime>() != null) return;
            var runtime = provider.gameObject.AddComponent<DLWAnomalyResearchRuntime>();
            runtime.provider = provider;
            runtime.safeArea = safeArea;
            runtime.worldRoot = worldRoot;
            runtime.Build();
        }

        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "AnomalyResearchWindow",
                "ИССЛЕДОВАНИЕ АНОМАЛИИ", Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));
            body = DLWObjectWindowUi.ScrollText(frame, "AnomalyResearchBody", 23f);
            RectTransform bodyRect = body.transform.parent as RectTransform;
            if (bodyRect != null) DLWMarketUi.SetAnchors(bodyRect,
                new Vector2(.035f, .19f), new Vector2(.965f, .775f));
            primary = DLWObjectWindowUi.Button(frame, "AnomalyResearchPrimary", "НАЧАТЬ НАБЛЮДЕНИЕ",
                Act, new Vector2(.035f, .045f), new Vector2(.70f, .145f));
            refresh = DLWObjectWindowUi.Button(frame, "AnomalyResearchRefresh", "ОБНОВИТЬ",
                Refresh, new Vector2(.72f, .045f), new Vector2(.965f, .145f));
            window.SetActive(false);

            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => provider,
                "НАУЧНОЕ НАБЛЮДЕНИЕ", Open, () => !opened && Near(),
                "Наблюдение, анализ и серверная регистрация отчёта без магического результата.",
                "activity", new DLWObjectActionRuntime.InformationCard
                {
                    Title = "НАУЧНЫЙ ЦИКЛ",
                    IconKey = "info",
                    Description = "Опыт возникает только после завершения серверного наблюдения и сдачи отчёта."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => provider,
                "ИССЛЕДОВАНИЕ АНОМАЛИИ", Restore,
                () => opened && minimized && Near(), "Развернуть научный отчёт.");
        }

        private bool Near()
        {
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && provider != null &&
                Vector2.Distance(player.anchoredPosition, provider.anchoredPosition) <= InteractionRange;
        }

        private void Open()
        {
            if (opened || !Near()) return;
            opened = true;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }

        private void Close()
        {
            if (loading) return;
            opened = minimized = false;
            window.SetActive(false);
        }

        private void Minimize()
        {
            if (!opened || loading) return;
            minimized = true;
            window.SetActive(false);
        }

        private void Restore()
        {
            if (!opened || !Near()) return;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }

        private void Refresh()
        {
            if (loading) return;
            loading = true;
            Render();
            StartCoroutine(DLWAnomalyResearchService.State(Apply));
        }

        private void Act()
        {
            if (loading || state == null || !state.atProvider || state.progress?.unlocked != true) return;
            loading = true;
            Render();
            StartCoroutine(state.activeCase == null
                ? DLWAnomalyResearchService.Start(Apply)
                : DLWAnomalyResearchService.Complete(state.activeCase.caseId, Apply));
        }

        private void Apply(DLWAnomalyResearchService.Response response)
        {
            loading = false;
            if (response != null && response.success)
            {
                state = response;
                notice = response.activeCase != null && response.activeCase.status == "reported"
                    ? "ОТЧЁТ ПРИНЯТ СЕРВЕРОМ" : string.Empty;
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                if (response.progress != null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(response.activeCharacterId,
                        response.progress, ProfileService.GetCurrentSessionToken());
            }
            else notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
            Render();
        }

        private void Render()
        {
            if (status == null || body == null) return;
            bool unlocked = state?.progress?.unlocked == true;
            bool active = state?.activeCase != null && state.activeCase.status == "observing";
            status.text = loading ? "СЕРВЕР ПРОВЕРЯЕТ НАУЧНЫЙ ЦИКЛ…" :
                !string.IsNullOrWhiteSpace(notice) ? notice : state == null ? "СОСТОЯНИЕ НЕ ЗАГРУЖЕНО" :
                !state.atProvider ? "ПОДОЙДИТЕ К НАУЧНОМУ ЦЕНТРУ" : active ?
                "НАБЛЮДЕНИЕ ЗАРЕГИСТРИРОВАНО" : "ЛАБОРАТОРИЯ ГОТОВА";
            string timing = active ? "\nГОТОВНОСТЬ ОТЧЁТА: " + LocalTime(state.activeCase.readyAt) : string.Empty;
            body.text = (unlocked ? "● ДОПУСК ОТКРЫТ" : "○ СНАЧАЛА ОТКРОЙТЕ ДОПУСК") +
                "\n\nЦИКЛ\nНаблюдение → анализ → научный отчёт." + timing +
                "\n\nРаннее завершение, смена персонажа, выход из радиуса и повтор отчёта XP не дают.";
            TMP_Text label = primary.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = active ? "АНАЛИЗ И ОТЧЁТ" : "НАЧАТЬ НАБЛЮДЕНИЕ";
            primary.interactable = !loading && unlocked && state != null && state.atProvider &&
                (state.activeCase == null || active);
            refresh.interactable = !loading;
        }

        private static string LocalTime(string value)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime parsed)
                ? parsed.ToLocalTime().ToString("HH:mm:ss") : "—";
        }

        private static string ErrorText(string error) => error switch
        {
            "anomaly-observation-incomplete" => "НАБЛЮДЕНИЕ ЕЩЁ НЕ ЗАВЕРШЕНО",
            "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ НАУЧНЫЙ ЦЕНТР",
            "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
            "skill-locked" => "СНАЧАЛА ОТКРОЙТЕ ДОПУСК",
            "character-inactive" => "АКТИВНЫЙ ПЕРСОНАЖ ИЗМЕНИЛСЯ",
            _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " + (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
        };
    }
}
