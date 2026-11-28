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
    internal static class DLWProfessionConstructionService
    {
        private const string BasePath = "/dynasty/world/profession-construction/";

        [Serializable]
        internal sealed class ResourceAmount
        {
            public string resourceId;
            public int amount;
        }

        [Serializable]
        internal sealed class Project
        {
            public string projectId;
            public string blueprintId;
            public string status;
            public string targetLocationId;
            public int designVersion;
            public string designerCharacterId;
            public string supplierCharacterId;
            public string assemblerCharacterId;
            public string commissionerCharacterId;
            public string entityId;
            public ResourceAmount[] reservedInputs;
            public long revision;
            public string createdAt;
            public string updatedAt;
        }

        [Serializable]
        internal sealed class StateResponse
        {
            public bool success;
            public string activeCharacterId;
            public bool atDirectorate;
            public Project[] projects;
            public DLWProfessionSkillProgress[] skills;
            public string serverTime;
            public string error;
        }

        [Serializable]
        internal sealed class OutpostState
        {
            public string constructionProjectId;
            public bool commissioned;
        }

        [Serializable]
        internal sealed class MutationResponse
        {
            public bool success;
            public bool replayed;
            public string skillId;
            public bool alreadyUnlocked;
            public DLWProfessionSkillProgress progress;
            public Project project;
            public OutpostState outpost;
            public DLWOnlineCapsuleCargoSnapshot capsuleCargo;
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
            public string targetLocationId;
            public string projectId;
            public string entityId;
        }

        internal static IEnumerator State(Action<StateResponse> completed)
        {
            var payload = CreateRequest(false);
            yield return Send(BasePath + "state", payload, response => completed?.Invoke(response as StateResponse));
        }

        internal static IEnumerator Train(string skillId, Action<MutationResponse> completed) =>
            SendMutation("train", new Request { skillId = skillId }, completed);

        internal static IEnumerator Design(string targetLocationId, Action<MutationResponse> completed) =>
            SendMutation("design", new Request { targetLocationId = targetLocationId }, completed);

        internal static IEnumerator Supply(string projectId, Action<MutationResponse> completed) =>
            SendMutation("supply", new Request { projectId = projectId }, completed);

        internal static IEnumerator Cancel(string projectId, Action<MutationResponse> completed) =>
            SendMutation("cancel", new Request { projectId = projectId }, completed);

        internal static IEnumerator Commission(string entityId, Action<MutationResponse> completed) =>
            SendMutation("commission", new Request { entityId = entityId }, completed);

        private static IEnumerator SendMutation(string operation, Request payload,
            Action<MutationResponse> completed)
        {
            Request request = CreateRequest(true);
            request.skillId = payload.skillId;
            request.targetLocationId = payload.targetLocationId;
            request.projectId = payload.projectId;
            request.entityId = payload.entityId;
            yield return Send(BasePath + operation, request,
                response => completed?.Invoke(response as MutationResponse));
        }

        private static Request CreateRequest(bool mutation)
        {
            return new Request
            {
                token = ProfileService.GetCurrentSessionToken(),
                characterId = DLWOnlineCharacterRosterService.ActiveCharacterId,
                transactionId = mutation ? Guid.NewGuid().ToString("N") : string.Empty
            };
        }

        private static IEnumerator Send(string path, Request payload, Action<object> completed)
        {
            string session = ProfileService.GetCurrentSessionToken();
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrWhiteSpace(session) ||
                string.IsNullOrWhiteSpace(characterId))
            {
                completed?.Invoke(null);
                yield break;
            }

            string json = JsonUtility.ToJson(payload);
            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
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

            object response = path.EndsWith("/state", StringComparison.Ordinal)
                ? Parse<StateResponse>(request)
                : Parse<MutationResponse>(request);
            completed?.Invoke(response);
        }

        private static T Parse<T>(UnityWebRequest request) where T : class
        {
            try
            {
                return string.IsNullOrWhiteSpace(request.downloadHandler?.text)
                    ? null
                    : JsonUtility.FromJson<T>(request.downloadHandler.text);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWProfessionConstructionRuntime : MonoBehaviour
    {
        private const float InteractionRange = 1500f;
        private static readonly string[] TrainableSkills =
        {
            "construction-design", "orbital-assembly", "construction-supply", "commissioning"
        };
        private static readonly string[] TargetLocations = { "16", "31", "33" };

        private RectTransform worldRoot;
        private RectTransform safeArea;
        private RectTransform station;
        private GameObject window;
        private TMP_Text status;
        private TMP_Text skills;
        private TMP_Text projectDetails;
        private Button primary;
        private Button cancel;
        private Button[] targetButtons;
        private DLWProfessionConstructionService.StateResponse state;
        private DLWProfessionConstructionService.Project project;
        private string selectedTarget = "16";
        private string notice = string.Empty;
        private bool opened;
        private bool minimized;
        private bool loading;

        internal static void Create(RectTransform worldRoot, RectTransform safeArea, RectTransform station)
        {
            if (worldRoot == null || safeArea == null || station == null ||
                station.GetComponent<DLWProfessionConstructionRuntime>() != null)
                return;
            var runtime = station.gameObject.AddComponent<DLWProfessionConstructionRuntime>();
            runtime.worldRoot = worldRoot;
            runtime.safeArea = safeArea;
            runtime.station = station;
            runtime.Build();
        }

        private void Build()
        {
            const string title = "УПРАВЛЕНИЕ ПРОЕКТИРОВАНИЯ И ПРИЁМКИ";
            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => station, title, Open,
                () => !opened && Near() && DLWOnlineWorldRuntime.CanUseServerWorld,
                "Серверный строительный цикл: допуск, проект, снабжение, монтаж и приёмка.",
                "abilities",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "ЭТАПЫ", IconKey = "info",
                    Description = "Откройте четыре строительных навыка, выберите сектор, создайте проект, снабдите его и разместите существующий чертёж аванпоста. Приёмка выполняется у готового аванпоста."
                },
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "СЕКТОРА", IconKey = "navigation",
                    Description = "Разрешённые площадки первого этапа: Каменное Сердце 16, Белое Безмолвие 31 и Аграрная зона 33."
                });

            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "ProfessionConstructionWindow",
                title, Close, Minimize);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 23f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));

            RectTransform left = Panel(frame, "ConstructionSkills", new Vector2(.035f, .235f),
                new Vector2(.37f, .775f));
            skills = DLWObjectWindowUi.ScrollText(left, "Skills", 22f);

            RectTransform right = Panel(frame, "ConstructionProject", new Vector2(.39f, .235f),
                new Vector2(.965f, .775f));
            projectDetails = DLWObjectWindowUi.ScrollText(right, "Project", 22f);

            targetButtons = new Button[TargetLocations.Length];
            for (int i = 0; i < TargetLocations.Length; i++)
            {
                string target = TargetLocations[i];
                int index = i;
                targetButtons[i] = DLWObjectWindowUi.Button(frame, "Target" + target,
                    TargetTitle(target), () => SelectTarget(index),
                    new Vector2(.035f + i * .315f, .155f),
                    new Vector2(.335f + i * .315f, .22f));
            }

            primary = DLWObjectWindowUi.Button(frame, "PrimaryConstructionAction", "ОБНОВИТЬ",
                Primary, new Vector2(.035f, .045f), new Vector2(.65f, .13f));
            cancel = DLWObjectWindowUi.Button(frame, "CancelConstructionProject", "ОТМЕНИТЬ ПРОЕКТ",
                CancelProject, new Vector2(.67f, .045f), new Vector2(.965f, .13f));

            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => station, title, Restore,
                () => opened && minimized && Near(), "Развернуть строительный проект.");
            window.SetActive(false);
        }

        private static RectTransform Panel(Transform parent, string name, Vector2 min, Vector2 max)
        {
            RectTransform panel = new GameObject(name, typeof(RectTransform), typeof(Image))
                .GetComponent<RectTransform>();
            panel.SetParent(parent, false);
            DLWMarketUi.SetAnchors(panel, min, max);
            panel.GetComponent<Image>().color = new Color(.02f, .06f, .08f, .92f);
            return panel;
        }

        private bool Near()
        {
            DLWPlayerCapsuleController capsule = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)
                : null;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && station != null &&
                Vector2.Distance(player.anchoredPosition, station.anchoredPosition) <= InteractionRange;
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
            status.text = "СИНХРОНИЗАЦИЯ СТРОИТЕЛЬНОГО РЕЕСТРА…";
            SetButtons(false);
            StartCoroutine(DLWProfessionConstructionService.State(response =>
            {
                loading = false;
                if (!opened) return;
                state = response != null && response.success ? response : null;
                if (response == null)
                    notice = "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ";
                else if (!response.success)
                    notice = ErrorText(response.error);
                else
                    DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                if (state != null && state.projects != null)
                {
                    DLWProfessionConstructionService.Project active = FirstActiveProject(state.projects);
                    if (active != null && Array.IndexOf(TargetLocations, active.targetLocationId) >= 0)
                        selectedTarget = active.targetLocationId;
                }
                SelectProject();
                Render();
            }));
        }

        private void SelectTarget(int index)
        {
            if (loading || index < 0 || index >= TargetLocations.Length) return;
            selectedTarget = TargetLocations[index];
            notice = string.Empty;
            SelectProject();
            Render();
        }

        private void SelectProject()
        {
            project = null;
            if (state?.projects == null) return;
            for (int i = 0; i < state.projects.Length; i++)
            {
                DLWProfessionConstructionService.Project candidate = state.projects[i];
                if (candidate != null && candidate.targetLocationId == selectedTarget &&
                    IsActive(candidate.status))
                {
                    project = candidate;
                    return;
                }
            }
        }

        private void Render()
        {
            if (state == null)
            {
                status.text = string.IsNullOrEmpty(notice) ? "СТРОИТЕЛЬНЫЙ РЕЕСТР НЕДОСТУПЕН" : notice;
                skills.text = "Проверьте соединение и активного взрослого персонажа.";
                projectDetails.text = "Клиент не создаёт локальные проекты, материалы или опыт.";
                Label(primary, "ОБНОВИТЬ");
                primary.interactable = true;
                cancel.interactable = false;
                SetTargetButtons(false);
                return;
            }

            status.text = !string.IsNullOrEmpty(notice) ? notice : state.atDirectorate
                ? "СЕРВЕР ПОДТВЕРДИЛ ДОСТУП К УПРАВЛЕНИЮ"
                : "ПОДЛЕТИТЕ К УПРАВЛЕНИЮ ПРОЕКТИРОВАНИЯ";
            skills.text = SkillsText();
            projectDetails.text = ProjectText();
            SetTargetButtons(!loading && state.atDirectorate);

            string locked = FirstLockedSkill();
            if (!string.IsNullOrEmpty(locked))
            {
                Label(primary, "ОБУЧИТЬ · " + SkillTitle(locked));
                primary.interactable = state.atDirectorate;
            }
            else if (project == null)
            {
                Label(primary, "СОЗДАТЬ ПРОЕКТ · СЕКТОР " + selectedTarget);
                primary.interactable = state.atDirectorate;
            }
            else if (project.status == "designed")
            {
                Label(primary, "СНАБДИТЬ ПРОЕКТ");
                primary.interactable = state.atDirectorate;
            }
            else if (project.status == "supplied")
            {
                Label(primary, "РАЗМЕСТИТЕ ЧЕРТЕЖ В СЕКТОРЕ " + selectedTarget);
                primary.interactable = false;
            }
            else
            {
                Label(primary, "ПРИЁМКА У ПОСТРОЕННОГО АВАНПОСТА");
                primary.interactable = false;
            }
            cancel.interactable = state.atDirectorate && project != null &&
                (project.status == "designed" || project.status == "supplied");
        }

        private string SkillsText()
        {
            var text = new StringBuilder("ДОПУСКИ\n\n");
            for (int i = 0; i < TrainableSkills.Length; i++)
            {
                string id = TrainableSkills[i];
                DLWProfessionSkillProgress progress = FindSkill(id);
                text.Append(progress != null && progress.unlocked ? "● " : "○ ")
                    .Append(SkillTitle(id)).Append('\n');
                if (progress != null)
                    text.Append("  ").Append(progress.mastery.ToString("0"))
                        .Append(" · XP ").Append(progress.xp.ToString("0.##")).Append('\n');
                text.Append('\n');
            }
            return text.ToString();
        }

        private string ProjectText()
        {
            if (project == null)
                return "НОВЫЙ ПРОЕКТ\n\nЦЕЛЕВОЙ СЕКТОР: " + TargetTitle(selectedTarget) +
                    "\n\nДля проектирования нужен существующий чертёж аванпоста в грузовом отсеке. Чертёж расходуется только при размещении в целевом секторе.\n\nСНАБЖЕНИЕ\nmetal_concentrate × 3\nvacuum_quartz_glass × 1\nmechatronic_kit × 1";

            string stage = StageTitle(project.status);
            var text = new StringBuilder();
            text.Append("ПРОЕКТ ").Append(ShortId(project.projectId)).Append('\n')
                .Append("СЕКТОР: ").Append(TargetTitle(project.targetLocationId)).Append('\n')
                .Append("ЭТАП: ").Append(stage).Append("\n\n")
                .Append(StageHint(project.status));
            if (!string.IsNullOrWhiteSpace(project.entityId))
                text.Append("\n\nАВАНПОСТ: ").Append(project.entityId);
            return text.ToString();
        }

        private void Primary()
        {
            if (loading) return;
            if (state == null)
            {
                Refresh();
                return;
            }
            string locked = FirstLockedSkill();
            if (!string.IsNullOrEmpty(locked))
            {
                Mutate(done => DLWProfessionConstructionService.Train(locked, done));
                return;
            }
            if (project == null)
            {
                Mutate(done => DLWProfessionConstructionService.Design(selectedTarget, done));
                return;
            }
            if (project.status == "designed")
                Mutate(done => DLWProfessionConstructionService.Supply(project.projectId, done));
        }

        private void CancelProject()
        {
            if (!loading && project != null &&
                (project.status == "designed" || project.status == "supplied"))
                Mutate(done => DLWProfessionConstructionService.Cancel(project.projectId, done));
        }

        private void Mutate(Func<Action<DLWProfessionConstructionService.MutationResponse>, IEnumerator> request)
        {
            if (request == null || loading) return;
            loading = true;
            status.text = "СЕРВЕР ПОДТВЕРЖДАЕТ ОПЕРАЦИЮ…";
            SetButtons(false);
            StartCoroutine(WaitMutation(request));
        }

        private IEnumerator WaitMutation(
            Func<Action<DLWProfessionConstructionService.MutationResponse>, IEnumerator> request)
        {
            DLWProfessionConstructionService.MutationResponse result = null;
            yield return request(response => result = response);
            loading = false;
            if (result != null && result.success)
            {
                if (result.capsuleCargo != null)
                    DLWOnlineCapsuleCargoRuntime.Apply(result.capsuleCargo);
                if (result.progress != null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(
                        DLWOnlineCharacterRosterService.ActiveCharacterId, result.progress,
                        ProfileService.GetCurrentSessionToken());
                DLWImperialWorldClock.ApplyServerIso8601(result.serverTime);
                notice = result.replayed ? "ОПЕРАЦИЯ УЖЕ БЫЛА ПОДТВЕРЖДЕНА СЕРВЕРОМ" : string.Empty;
            }
            else
                notice = result == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(result.error);
            if (opened) Refresh();
        }

        private string FirstLockedSkill()
        {
            for (int i = 0; i < TrainableSkills.Length; i++)
                if (!(FindSkill(TrainableSkills[i])?.unlocked ?? false)) return TrainableSkills[i];
            return string.Empty;
        }

        private DLWProfessionSkillProgress FindSkill(string skillId)
        {
            if (state?.skills == null) return null;
            for (int i = 0; i < state.skills.Length; i++)
                if (state.skills[i] != null && state.skills[i].skillId == skillId) return state.skills[i];
            return null;
        }

        private void SetButtons(bool enabled)
        {
            primary.interactable = enabled;
            cancel.interactable = enabled;
            SetTargetButtons(enabled);
        }

        private void SetTargetButtons(bool enabled)
        {
            if (targetButtons == null) return;
            for (int i = 0; i < targetButtons.Length; i++)
            {
                targetButtons[i].interactable = enabled;
                ColorBlock colors = targetButtons[i].colors;
                colors.normalColor = TargetLocations[i] == selectedTarget
                    ? new Color(.22f, .8f, 1f, 1f)
                    : Color.white;
                targetButtons[i].colors = colors;
            }
        }

        private static DLWProfessionConstructionService.Project FirstActiveProject(
            DLWProfessionConstructionService.Project[] projects)
        {
            if (projects == null) return null;
            for (int i = 0; i < projects.Length; i++)
                if (projects[i] != null && IsActive(projects[i].status)) return projects[i];
            return null;
        }

        private static bool IsActive(string status) => status == "designed" || status == "supplied" ||
            status == "assembled";

        private static string TargetTitle(string locationId)
        {
            return locationId switch
            {
                "16" => "16 · КАМЕННОЕ СЕРДЦЕ",
                "31" => "31 · БЕЛОЕ БЕЗМОЛВИЕ",
                "33" => "33 · АГРАРНАЯ ЗОНА",
                _ => "СЕКТОР " + locationId
            };
        }

        private static string SkillTitle(string skillId)
        {
            return skillId switch
            {
                "construction-design" => "ПРОЕКТИРОВАНИЕ",
                "orbital-assembly" => "ОРБИТАЛЬНЫЙ МОНТАЖ",
                "construction-supply" => "СНАБЖЕНИЕ",
                "commissioning" => "ПУСКОНАЛАДКА",
                _ => skillId
            };
        }

        private static string StageTitle(string stage)
        {
            return stage switch
            {
                "designed" => "СПРОЕКТИРОВАН",
                "supplied" => "СНАБЖЁН",
                "assembled" => "СОБРАН",
                "commissioned" => "ВВЕДЁН В ЭКСПЛУАТАЦИЮ",
                "cancelled" => "ОТМЕНЁН",
                _ => stage?.ToUpperInvariant() ?? "НЕИЗВЕСТНО"
            };
        }

        private static string StageHint(string stage)
        {
            return stage switch
            {
                "designed" => "Следующий шаг: передайте проекту материалы снабжения.",
                "supplied" => "Следующий шаг: летите в целевой сектор, откройте существующий строительный режим и разместите чертёж аванпоста.",
                "assembled" => "Следующий шаг: войдите в построенный аванпост и выполните серверную приёмку.",
                "commissioned" => "Цикл завершён. Аванпост принят и введён в эксплуатацию.",
                _ => "Обновите состояние проекта."
            };
        }

        private static string ShortId(string value) => string.IsNullOrWhiteSpace(value)
            ? "—" : value.Substring(0, Mathf.Min(8, value.Length)).ToUpperInvariant();

        private static void Label(Button button, string value)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = value;
        }

        private static string ErrorText(string error)
        {
            return error switch
            {
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ ПРИБЛИЖЕНИЕ К УПРАВЛЕНИЮ",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "child-activity-restricted" => "СТРОИТЕЛЬНАЯ РАБОТА ДОСТУПНА ТОЛЬКО ВЗРОСЛОМУ",
                "outpost-blueprint-required" => "В ГРУЗОВОМ ОТСЕКЕ НЕТ ЧЕРТЕЖА АВАНПОСТА",
                "insufficient-resource:metal_concentrate" => "НЕ ХВАТАЕТ МЕТАЛЛИЧЕСКОГО КОНЦЕНТРАТА",
                "insufficient-resource:vacuum_quartz_glass" => "НЕ ХВАТАЕТ ВАКУУМНОГО КВАРЦЕСТЕКЛА",
                "insufficient-resource:mechatronic_kit" => "НЕ ХВАТАЕТ МЕХАТРОННОГО КОМПЛЕКТА",
                "connection-error" => "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " + (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
