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
    internal static class DLWScienceLabService
    {
        [Serializable]
        internal sealed class CaseState
        {
            public string caseId;
            public string skillId;
            public string status;
            public string startedAt;
            public string readyAt;
            public string completedAt;
        }

        [Serializable]
        internal sealed class Reward
        {
            public string characterId;
            public DLWProfessionSkillProgress progress;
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
            public CaseState @case;
            public Reward professionReward;
            public DLWProfessionSkillProgress progress;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
        }

        [Serializable]
        private sealed class Request
        {
            public string token;
            public string characterId;
            public string transactionId;
            public string caseId;
        }

        internal static IEnumerator Send(string skillId, string operation, string caseId,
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
                transactionId = operation == "state" ? string.Empty : Guid.NewGuid().ToString("N"),
                caseId = caseId
            };
            string path = "/dynasty/world/profession-science/" + skillId + "/" + operation;
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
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
    internal sealed class DLWScienceLabRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1500f;
        private RectTransform provider, safeArea, worldRoot;
        private string skillId, windowTitle, actionTitle, providerTitle, cycleText, inputText;
        private string startLabel, completeLabel, completionNotice;
        private GameObject window;
        private TMP_Text status, body;
        private Button primary, refresh;
        private bool opened, minimized, loading;
        private DLWScienceLabService.Response state;
        private string notice = string.Empty;

        internal static void Create(RectTransform provider, RectTransform safeArea, RectTransform worldRoot,
            string skillId, string windowTitle, string actionTitle, string providerTitle,
            string cycleText, string inputText, string startLabel, string completeLabel,
            string completionNotice)
        {
            if (provider == null || safeArea == null || worldRoot == null ||
                provider.GetComponent<DLWScienceLabRuntime>() != null) return;
            var runtime = provider.gameObject.AddComponent<DLWScienceLabRuntime>();
            runtime.provider = provider;
            runtime.safeArea = safeArea;
            runtime.worldRoot = worldRoot;
            runtime.skillId = skillId;
            runtime.windowTitle = windowTitle;
            runtime.actionTitle = actionTitle;
            runtime.providerTitle = providerTitle;
            runtime.cycleText = cycleText;
            runtime.inputText = inputText;
            runtime.startLabel = startLabel;
            runtime.completeLabel = completeLabel;
            runtime.completionNotice = completionNotice;
            runtime.Build();
        }

        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ScienceLabWindow_" + skillId,
                windowTitle, Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));
            body = DLWObjectWindowUi.ScrollText(frame, "ScienceLabBody", 23f);
            if (body.transform.parent is RectTransform bodyRect)
                DLWMarketUi.SetAnchors(bodyRect, new Vector2(.035f, .19f), new Vector2(.965f, .775f));
            primary = DLWObjectWindowUi.Button(frame, "ScienceLabPrimary", startLabel,
                Act, new Vector2(.035f, .045f), new Vector2(.70f, .145f));
            refresh = DLWObjectWindowUi.Button(frame, "ScienceLabRefresh", "ОБНОВИТЬ",
                Refresh, new Vector2(.72f, .045f), new Vector2(.965f, .145f));
            window.SetActive(false);

            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => provider,
                actionTitle, Open, () => !opened && Near(), cycleText, "activity",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = windowTitle,
                    IconKey = "info",
                    Description = "Материалы списывает сервер при запуске. Опыт выдаётся только после принятого результата."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => provider,
                windowTitle, Restore, () => opened && minimized && Near(),
                "Развернуть лабораторный цикл.");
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
            notice = string.Empty;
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
            StartCoroutine(DLWScienceLabService.Send(skillId, "state", string.Empty, Apply));
        }

        private void Act()
        {
            if (loading || state == null || !state.atProvider || state.progress?.unlocked != true) return;
            loading = true;
            Render();
            StartCoroutine(DLWScienceLabService.Send(skillId, IsActive(state.activeCase) ? "complete" : "start",
                state.activeCase?.caseId ?? string.Empty, Apply));
        }

        private void Apply(DLWScienceLabService.Response response)
        {
            loading = false;
            if (response != null && response.success)
            {
                state = response;
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                DLWProfessionSkillProgress progress = response.professionReward?.progress ?? response.progress;
                if (progress != null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(response.activeCharacterId,
                        progress, ProfileService.GetCurrentSessionToken());
                notice = response.@case != null && !IsActive(response.@case)
                    ? completionNotice : string.Empty;
            }
            else notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
            Render();
        }

        private void Render()
        {
            if (status == null || body == null) return;
            bool unlocked = state?.progress?.unlocked == true;
            bool active = IsActive(state?.activeCase);
            status.text = loading ? "СЕРВЕР ПРОВЕРЯЕТ ЛАБОРАТОРНЫЙ ЦИКЛ…" :
                !string.IsNullOrWhiteSpace(notice) ? notice : state == null ? "СОСТОЯНИЕ НЕ ЗАГРУЖЕНО" :
                !state.atProvider ? "ПОДОЙДИТЕ К ОБЪЕКТУ: " + providerTitle :
                active ? "МАТЕРИАЛ ПРИНЯТ · ЦИКЛ ВЫПОЛНЯЕТСЯ" : "ЛАБОРАТОРИЯ ГОТОВА";
            string timing = active ? "\nГОТОВНОСТЬ РЕЗУЛЬТАТА: " + LocalTime(state.activeCase.readyAt) : string.Empty;
            body.text = (unlocked ? "● ДОПУСК ОТКРЫТ" : "○ СНАЧАЛА ОТКРОЙТЕ ДОПУСК") +
                "\n\nЦИКЛ\n" + cycleText + timing + "\n\nМАТЕРИАЛЫ\n" + inputText +
                "\n\nСписание выполняется атомарно. Нехватка материала, раннее завершение, смена персонажа, выход из радиуса и replay XP не дают.";
            TMP_Text label = primary.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = active ? completeLabel : startLabel;
            primary.interactable = !loading && unlocked && state != null && state.atProvider &&
                (state.activeCase == null || active);
            refresh.interactable = !loading;
        }

        private static bool IsActive(DLWScienceLabService.CaseState value)
        {
            if (value == null) return false;
            string status = value.status ?? string.Empty;
            return status != "archived" && status != "assessed" && status != "completed" && status != "reported";
        }

        private static string LocalTime(string value)
        {
            return DateTime.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime parsed)
                ? parsed.ToLocalTime().ToString("HH:mm:ss") : "—";
        }

        private static string ErrorText(string error)
        {
            if (!string.IsNullOrWhiteSpace(error) && error.StartsWith("insufficient-capsule-resource:",
                    StringComparison.Ordinal))
                return "В ГРУЗЕ НЕТ ПОЛНОГО НАБОРА МАТЕРИАЛОВ";
            return error switch
            {
                "science-case-incomplete" => "ЛАБОРАТОРНЫЙ ЦИКЛ ЕЩЁ НЕ ЗАВЕРШЁН",
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ ПРОВАЙДЕРА",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "skill-locked" => "СНАЧАЛА ОТКРОЙТЕ ДОПУСК",
                "character-inactive" => "АКТИВНЫЙ ПЕРСОНАЖ ИЗМЕНИЛСЯ",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " +
                    (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
