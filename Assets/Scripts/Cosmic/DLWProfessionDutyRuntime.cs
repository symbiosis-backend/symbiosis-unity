using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWProfessionDutyService
    {
        private const string BasePath = "/dynasty/world/profession-duty/";

        [Serializable]
        internal sealed class Response
        {
            public bool success;
            public bool replayed;
            public bool atProvider;
            public string activeCharacterId;
            public string skillId;
            public DLWProfessionSkillProgress progress;
            public string serverTime;
            public string error;
        }

        [Serializable]
        private sealed class Request
        {
            public string token;
            public string characterId;
            public string transactionId;
            public string skillId;
        }

        internal static IEnumerator State(string skillId, Action<Response> completed) =>
            Send("state", skillId, string.Empty, completed);

        internal static IEnumerator Train(string skillId, Action<Response> completed) =>
            Send("train", skillId, Guid.NewGuid().ToString("N"), completed);

        private static IEnumerator Send(string operation, string skillId, string transactionId,
            Action<Response> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrWhiteSpace(session) ||
                string.IsNullOrWhiteSpace(characterId))
            {
                completed?.Invoke(null);
                yield break;
            }

            var payload = new Request
            {
                token = session,
                characterId = characterId,
                transactionId = transactionId,
                skillId = skillId
            };
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, BasePath + operation), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 8;
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, session);
            yield return request.SendWebRequest();

            if (!string.Equals(session, ProfileService.GetCurrentSessionToken(), StringComparison.Ordinal) ||
                !string.Equals(characterId, DLWOnlineCharacterRosterService.ActiveCharacterId,
                    StringComparison.Ordinal))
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
    internal sealed class DLWProfessionDutyRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1500f;

        private RectTransform provider;
        private RectTransform worldRoot;
        private RectTransform safeArea;
        private string[] skillIds;
        private string[] titles;
        private string[] resultDescriptions;
        private int selectedSkillIndex;
        private string windowTitle;
        private GameObject window;
        private TMP_Text status;
        private TMP_Text body;
        private Button primary;
        private Button nextSkill;
        private Button refresh;
        private bool opened;
        private bool minimized;
        private bool loading;
        private bool embedded;
        private DLWProfessionDutyService.Response state;
        private string notice = string.Empty;

        internal static void Create(RectTransform provider, RectTransform safeArea, RectTransform worldRoot,
            string skillId, string title, string resultDescription)
        {
            CreateMany(provider, safeArea, worldRoot, title,
                new[] { skillId }, new[] { title }, new[] { resultDescription });
        }

        internal static void CreateMany(RectTransform provider, RectTransform safeArea, RectTransform worldRoot,
            string windowTitle, string[] skillIds, string[] titles, string[] resultDescriptions)
        {
            if (provider == null || safeArea == null || worldRoot == null ||
                skillIds == null || titles == null || resultDescriptions == null ||
                skillIds.Length == 0 || skillIds.Length != titles.Length ||
                skillIds.Length != resultDescriptions.Length ||
                provider.GetComponent<DLWProfessionDutyRuntime>() != null) return;
            var runtime = provider.gameObject.AddComponent<DLWProfessionDutyRuntime>();
            runtime.provider = provider;
            runtime.safeArea = safeArea;
            runtime.worldRoot = worldRoot;
            runtime.skillIds = skillIds;
            runtime.titles = titles;
            runtime.resultDescriptions = resultDescriptions;
            runtime.windowTitle = windowTitle;
            runtime.Build();
        }

        private string SkillId => skillIds[selectedSkillIndex];
        private string SkillTitle => titles[selectedSkillIndex];
        private string ResultDescription => resultDescriptions[selectedSkillIndex];

        internal static DLWProfessionDutyRuntime CreateEmbedded(RectTransform provider, RectTransform panel,
            string skillId, string title, string resultDescription)
        {
            var runtime = provider.gameObject.AddComponent<DLWProfessionDutyRuntime>();
            runtime.embedded = true;
            runtime.skillIds = new[] { skillId };
            runtime.titles = new[] { title };
            runtime.resultDescriptions = new[] { resultDescription };
            runtime.window = panel.gameObject;
            runtime.BuildContent(panel);
            runtime.Render();
            return runtime;
        }

        internal void RefreshEmbedded()
        {
            if (embedded && window.activeInHierarchy) Refresh();
        }

        private void Build()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ProfessionDutyWindow_" + SkillId,
                windowTitle, Close, Minimize);
            window = frame.gameObject;
            BuildContent(frame);
            window.SetActive(false);

            if (provider.name == "SpyGuildStation" || provider.name == "ThievesGuildStation")
            {
                DLWObjectActionRuntime.TryBindStoryQuest(provider, "ShadowProfessionDuty",
                    () => !opened && NearProvider() && DLWSpyContracts.ThievesUnlocked,
                    Open, icon: "abilities", description: windowTitle);
                DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => provider, windowTitle, Restore,
                    () => opened && minimized && NearProvider() && DLWSpyContracts.ThievesUnlocked);
                return;
            }

            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => provider,
                windowTitle, Open,
                () => !opened && NearProvider(), ResultDescription, "abilities",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = windowTitle,
                    IconKey = "info",
                    Description = "Допуск открывается здесь. Опыт выдаёт только сервер после подтверждённого результата, а не за открытие окна или запуск действия."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => provider, windowTitle, Restore,
                () => opened && minimized && NearProvider(), "Развернуть окно профессионального допуска.");
        }

        private void BuildContent(RectTransform frame)
        {
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, embedded ? .98f : .875f));
            var scroll = new GameObject("ProfessionDutyScroll", typeof(RectTransform)).GetComponent<RectTransform>();
            scroll.SetParent(frame, false);
            DLWMarketUi.SetAnchors(scroll, new Vector2(.035f, .22f), new Vector2(.965f, .775f));
            body = DLWObjectWindowUi.ScrollText(scroll, "ProfessionDutyBody", 23f);
            primary = DLWObjectWindowUi.Button(frame, "ProfessionDutyPrimary", "ОТКРЫТЬ ДОПУСК",
                Train, new Vector2(.035f, .045f), new Vector2(embedded ? .64f : .54f, embedded ? .19f : .145f));
            nextSkill = DLWObjectWindowUi.Button(frame, "ProfessionDutyNext", "ДРУГОЙ НАВЫК",
                SelectNextSkill, new Vector2(.56f, .045f), new Vector2(.75f, .145f));
            refresh = DLWObjectWindowUi.Button(frame, "ProfessionDutyRefresh", "ОБНОВИТЬ",
                Refresh, new Vector2(embedded ? .66f : .77f, .045f), new Vector2(.965f, embedded ? .19f : .145f));
            nextSkill.gameObject.SetActive(skillIds.Length > 1);
        }

        private bool NearProvider()
        {
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && provider != null &&
                Vector2.Distance(player.anchoredPosition, provider.anchoredPosition) <= InteractionRange;
        }

        private void Open()
        {
            if (opened || !NearProvider()) return;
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
            opened = false;
            minimized = false;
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
            if (!opened || !NearProvider()) return;
            minimized = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            Refresh();
        }

        private void Refresh()
        {
            if (loading) return;
            loading = true;
            SetButtons(false);
            status.text = "СЕРВЕР ПРОВЕРЯЕТ ПРОВАЙДЕРА…";
            StartCoroutine(DLWProfessionDutyService.State(SkillId, response =>
            {
                loading = false;
                state = response != null && response.success ? response : null;
                notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" :
                    response.success ? string.Empty : ErrorText(response.error);
                if (response != null && response.success)
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                Render();
            }));
        }

        private void Train()
        {
            if (loading || state == null || !state.atProvider || state.progress?.unlocked == true) return;
            loading = true;
            SetButtons(false);
            status.text = "СЕРВЕР ОТКРЫВАЕТ ДОПУСК…";
            StartCoroutine(DLWProfessionDutyService.Train(SkillId, response =>
            {
                loading = false;
                if (response != null && response.success)
                {
                    state = response;
                    notice = "ДОПУСК ОТКРЫТ · РЕЗУЛЬТАТЫ ТЕПЕРЬ УЧИТЫВАЮТСЯ";
                    if (response.progress != null)
                        DLWOnlineCharacterRosterService.ApplyProfessionProgress(
                            response.activeCharacterId, response.progress,
                            ProfileService.GetCurrentSessionToken());
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                    Render();
                }
                else
                {
                    notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);
                    Render();
                }
            }));
        }

        private void SelectNextSkill()
        {
            if (loading || skillIds.Length < 2) return;
            selectedSkillIndex = (selectedSkillIndex + 1) % skillIds.Length;
            state = null;
            notice = string.Empty;
            Refresh();
        }

        private void Render()
        {
            if (status == null || body == null) return;
            DLWProfessionSkillProgress progress = state?.progress;
            bool unlocked = progress?.unlocked == true ||
                DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord character) &&
                DLWProfessionProgress.IsUnlocked(character.professionSkills, SkillId);
            status.text = !string.IsNullOrWhiteSpace(notice) ? notice : state == null
                ? "СОСТОЯНИЕ НЕ ЗАГРУЖЕНО"
                : state.atProvider ? "ПРОВАЙДЕР ПОДТВЕРЖДЁН СЕРВЕРОМ" : "ПОДОЙДИТЕ К ПРОВАЙДЕРУ";
            body.text = SkillTitle + "\n" +
                (unlocked ? "● ДОПУСК ОТКРЫТ" : "○ ДОПУСК ЗАКРЫТ") +
                (progress == null ? string.Empty : "\nМАСТЕРСТВО: " + progress.mastery.ToString("0") +
                    "\nXP: " + progress.xp.ToString("0.##")) +
                "\n\nПОДТВЕРЖДЁННАЯ ПРАКТИКА\n" + ResultDescription +
                "\n\nЗапуск, отмена и просмотр интерфейса не дают опыта. Повтор результата защищён серверным receipt.";
            TMP_Text label = primary.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = unlocked ? "ДОПУСК УЖЕ ОТКРЫТ" : "ОТКРЫТЬ ДОПУСК";
            primary.interactable = !loading && !unlocked && state != null && state.atProvider;
            nextSkill.interactable = !loading;
            refresh.interactable = !loading;
        }

        private void SetButtons(bool enabled)
        {
            if (primary != null) primary.interactable = enabled;
            if (nextSkill != null) nextSkill.interactable = enabled;
            if (refresh != null) refresh.interactable = enabled;
        }

        private static string ErrorText(string error)
        {
            return error switch
            {
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ ПРИБЛИЖЕНИЕ К ПРОВАЙДЕРУ",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "child-activity-restricted" => "ПРОФЕССИОНАЛЬНЫЙ ДОПУСК ДОСТУПЕН ТОЛЬКО ВЗРОСЛОМУ",
                "skill-not-trainable" => "ЭТОТ ДОПУСК НЕЛЬЗЯ ОТКРЫТЬ ЗДЕСЬ",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " +
                    (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
