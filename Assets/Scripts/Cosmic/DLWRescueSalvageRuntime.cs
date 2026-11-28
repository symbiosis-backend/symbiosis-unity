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
    internal static class DLWProfessionFieldService
    {
        private const string BasePath = "/dynasty/world/profession-field/";

        [Serializable]
        internal sealed class Mission
        {
            public string missionId;
            public string kind;
            public string status;
            public string targetEntityId;
            public string targetLocationId;
            public float targetX;
            public float targetY;
            public string expiresAt;
        }

        [Serializable]
        internal sealed class StateResponse
        {
            public bool success;
            public string activeCharacterId;
            public bool atRescueProvider;
            public bool atSalvageProvider;
            public DLWProfessionSkillProgress[] skills;
            public Mission[] missions;
            public string serverTime;
            public string error;
        }

        [Serializable]
        internal sealed class ProfessionReward
        {
            public string characterId;
            public DLWProfessionSkillProgress progress;
        }

        [Serializable]
        internal sealed class MutationResponse
        {
            public bool success;
            public bool replayed;
            public DLWProfessionSkillProgress progress;
            public ProfessionReward professionReward;
            public Mission mission;
            public string targetPlayerId;
            public float repairedAmount;
            public float targetHealth;
            public float targetMaximumHealth;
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
            public string missionId;
            public string targetPlayerId;
        }

        internal static IEnumerator State(Action<StateResponse> completed) =>
            Send(BasePath + "state", CreateRequest(false), completed);

        internal static IEnumerator Train(string skillId, Action<MutationResponse> completed) =>
            Mutation("train", new Request { skillId = skillId }, completed);

        internal static IEnumerator AcceptSalvage(Action<MutationResponse> completed) =>
            Mutation("salvage-accept", new Request(), completed);

        internal static IEnumerator CancelSalvage(string missionId, Action<MutationResponse> completed) =>
            Mutation("salvage-cancel", new Request { missionId = missionId }, completed);

        internal static IEnumerator DebriefSalvage(string missionId, Action<MutationResponse> completed) =>
            Mutation("salvage-debrief", new Request { missionId = missionId }, completed);

        internal static IEnumerator RepairPlayer(string targetPlayerId, Action<MutationResponse> completed) =>
            Mutation("rescue-repair", new Request { targetPlayerId = targetPlayerId }, completed);

        private static IEnumerator Mutation(string operation, Request values,
            Action<MutationResponse> completed)
        {
            Request request = CreateRequest(true);
            request.skillId = values.skillId;
            request.missionId = values.missionId;
            request.targetPlayerId = values.targetPlayerId;
            yield return Send(BasePath + operation, request, completed);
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

        private static IEnumerator Send<T>(string path, Request payload, Action<T> completed)
            where T : class
        {
            string session = ProfileService.GetCurrentSessionToken();
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld || string.IsNullOrWhiteSpace(session) ||
                string.IsNullOrWhiteSpace(characterId))
            {
                completed?.Invoke(null);
                yield break;
            }

            using var request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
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
                    ? null : JsonUtility.FromJson<T>(request.downloadHandler.text));
            }
            catch (ArgumentException)
            {
                completed?.Invoke(null);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWRescueSalvageRuntime : MonoBehaviour
    {
        private const float RescueProviderRange = 1150f;
        private const float SalvageProviderRange = 1650f;

        private RectTransform worldRoot;
        private RectTransform safeArea;
        private RectTransform repairStation;
        private RectTransform parking;
        private GameObject rescueWindow;
        private GameObject salvageWindow;
        private TMP_Text rescueStatus;
        private TMP_Text rescueSkill;
        private TMP_Text rescueBody;
        private TMP_Text salvageStatus;
        private TMP_Text salvageSkill;
        private TMP_Text salvageBody;
        private Button rescuePrimary;
        private Button rescueRefresh;
        private Button salvagePrimary;
        private Button salvageCancel;
        private DLWProfessionFieldService.StateResponse state;
        private string notice = string.Empty;
        private bool rescueOpened;
        private bool rescueMinimized;
        private bool salvageOpened;
        private bool salvageMinimized;
        private bool loading;

        internal static void Create(RectTransform worldRoot, RectTransform safeArea,
            RectTransform repairStation, RectTransform parking)
        {
            if (worldRoot == null || safeArea == null || repairStation == null || parking == null ||
                parking.GetComponent<DLWRescueSalvageRuntime>() != null) return;
            var runtime = parking.gameObject.AddComponent<DLWRescueSalvageRuntime>();
            runtime.worldRoot = worldRoot;
            runtime.safeArea = safeArea;
            runtime.repairStation = repairStation;
            runtime.parking = parking;
            runtime.Build();
        }

        private void OnEnable()
        {
            DLWWorldInteractionSelection.Selected += OnTargetSelected;
        }

        private void OnDisable()
        {
            DLWWorldInteractionSelection.Selected -= OnTargetSelected;
        }

        private void Build()
        {
            BuildRescueWindow();
            BuildSalvageWindow();

            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => repairStation,
                "СПАСАТЕЛЬНАЯ СЛУЖБА", OpenRescue,
                () => !rescueOpened && Near(repairStation, RescueProviderRange),
                "Обучение спасательному ремонту и работа с выбранным повреждённым кораблём игрока.",
                "repair",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "ПОЛЕВОЙ РЕМОНТ", IconKey = "info",
                    Description = "После допуска выберите корабль другого игрока. Сервер проверит расстояние, повреждение, cooldown и спишет один repair_kit."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => repairStation,
                "СПАСАТЕЛЬНАЯ СЛУЖБА", RestoreRescue,
                () => rescueOpened && rescueMinimized && Near(repairStation, RescueProviderRange),
                "Развернуть окно спасательной службы.");

            DLWObjectActionRuntime.CreateWorldAction(safeArea, () => parking,
                "БЮРО СПАСАТЕЛЬНОГО СБОРА", OpenSalvage,
                () => !salvageOpened && Near(parking, SalvageProviderRange),
                "Серверные задания на возврат реального груза из космоса.",
                "package",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "ЦИКЛ ЗАДАНИЯ", IconKey = "navigation",
                    Description = "Примите цель, заберите указанный loot cargo существующей механикой и вернитесь на парковку для отчёта. Отменить можно только ещё не подобранную цель."
                });
            DLWObjectActionRuntime.CreateRestoreAction(safeArea, () => parking,
                "БЮРО СПАСАТЕЛЬНОГО СБОРА", RestoreSalvage,
                () => salvageOpened && salvageMinimized && Near(parking, SalvageProviderRange),
                "Развернуть задание спасательного сбора.");

            DLWObjectActionRuntime.CreateWorldAction(safeArea, SelectedPlayerRoot,
                "ПОЛЕВОЙ РЕМОНТ", RepairSelectedFromWorld,
                () => !loading && HasUnlocked("rescue") && SelectedPlayerTarget() != null,
                "Потратить один repair_kit и восстановить повреждённый активный корабль выбранного игрока.",
                "repair",
                new DLWObjectActionRuntime.InformationCard
                {
                    Title = "СЕРВЕРНАЯ ПРОВЕРКА", IconKey = "info",
                    Description = "Цель должна быть другим активным игроком рядом, иметь повреждённый, но не уничтоженный корабль и не находиться на cooldown."
                });
        }

        private void BuildRescueWindow()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "RescueServiceWindow",
                "СПАСАТЕЛЬНАЯ СЛУЖБА «ЛАНТЕР»", CloseRescue, MinimizeRescue);
            rescueWindow = frame.gameObject;
            rescueStatus = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));
            RectTransform skillPanel = Panel(frame, "RescueSkill", new Vector2(.035f, .18f),
                new Vector2(.35f, .775f));
            rescueSkill = DLWObjectWindowUi.ScrollText(skillPanel, "Skill", 22f);
            RectTransform targetPanel = Panel(frame, "RescueTarget", new Vector2(.37f, .18f),
                new Vector2(.965f, .775f));
            rescueBody = DLWObjectWindowUi.ScrollText(targetPanel, "Target", 22f);
            rescuePrimary = DLWObjectWindowUi.Button(frame, "RescuePrimaryAction", "ОБУЧИТЬ",
                RescuePrimary, new Vector2(.035f, .045f), new Vector2(.70f, .145f));
            rescueRefresh = DLWObjectWindowUi.Button(frame, "RescueRefresh", "ОБНОВИТЬ",
                Refresh, new Vector2(.72f, .045f), new Vector2(.965f, .145f));
            rescueWindow.SetActive(false);
        }

        private void BuildSalvageWindow()
        {
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "SalvageMissionWindow",
                "БЮРО СПАСАТЕЛЬНОГО СБОРА", CloseSalvage, MinimizeSalvage);
            salvageWindow = frame.gameObject;
            salvageStatus = DLWObjectWindowUi.Label(frame, "Status", "ЗАГРУЗКА…", 22f,
                new Vector2(.035f, .80f), new Vector2(.965f, .875f));
            RectTransform skillPanel = Panel(frame, "SalvageSkill", new Vector2(.035f, .18f),
                new Vector2(.35f, .775f));
            salvageSkill = DLWObjectWindowUi.ScrollText(skillPanel, "Skill", 22f);
            RectTransform missionPanel = Panel(frame, "SalvageMission", new Vector2(.37f, .18f),
                new Vector2(.965f, .775f));
            salvageBody = DLWObjectWindowUi.ScrollText(missionPanel, "Mission", 22f);
            salvagePrimary = DLWObjectWindowUi.Button(frame, "SalvagePrimaryAction", "ПРИНЯТЬ ЗАДАНИЕ",
                SalvagePrimary, new Vector2(.035f, .045f), new Vector2(.70f, .145f));
            salvageCancel = DLWObjectWindowUi.Button(frame, "SalvageCancel", "ОТМЕНИТЬ",
                CancelSalvage, new Vector2(.72f, .045f), new Vector2(.965f, .145f));
            salvageWindow.SetActive(false);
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

        private bool Near(RectTransform provider, float range)
        {
            DLWPlayerCapsuleController capsule = worldRoot != null
                ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            return player != null && provider != null &&
                Vector2.Distance(player.anchoredPosition, provider.anchoredPosition) <= range;
        }

        private void OpenRescue()
        {
            if (rescueOpened || !Near(repairStation, RescueProviderRange)) return;
            CloseSalvage();
            ShowRescueWindow();
            Refresh();
        }

        private void ShowRescueWindow()
        {
            rescueOpened = true;
            rescueMinimized = false;
            notice = string.Empty;
            rescueWindow.SetActive(true);
            rescueWindow.transform.SetAsLastSibling();
            RenderRescue();
        }

        private void CloseRescue()
        {
            if (loading) return;
            rescueOpened = false;
            rescueMinimized = false;
            rescueWindow.SetActive(false);
        }

        private void MinimizeRescue()
        {
            if (!rescueOpened || loading) return;
            rescueMinimized = true;
            rescueWindow.SetActive(false);
        }

        private void RestoreRescue()
        {
            if (!rescueOpened || !Near(repairStation, RescueProviderRange)) return;
            rescueMinimized = false;
            rescueWindow.SetActive(true);
            rescueWindow.transform.SetAsLastSibling();
            Refresh();
        }

        private void OpenSalvage()
        {
            if (salvageOpened || !Near(parking, SalvageProviderRange)) return;
            CloseRescue();
            salvageOpened = true;
            salvageMinimized = false;
            notice = string.Empty;
            salvageWindow.SetActive(true);
            salvageWindow.transform.SetAsLastSibling();
            Refresh();
        }

        private void CloseSalvage()
        {
            if (loading) return;
            salvageOpened = false;
            salvageMinimized = false;
            salvageWindow.SetActive(false);
        }

        private void MinimizeSalvage()
        {
            if (!salvageOpened || loading) return;
            salvageMinimized = true;
            salvageWindow.SetActive(false);
        }

        private void RestoreSalvage()
        {
            if (!salvageOpened || !Near(parking, SalvageProviderRange)) return;
            salvageMinimized = false;
            salvageWindow.SetActive(true);
            salvageWindow.transform.SetAsLastSibling();
            Refresh();
        }

        private void Refresh()
        {
            if (loading) return;
            loading = true;
            SetButtons(false);
            if (rescueOpened) rescueStatus.text = "СИНХРОНИЗАЦИЯ СПАСАТЕЛЬНОЙ СЛУЖБЫ…";
            if (salvageOpened) salvageStatus.text = "СИНХРОНИЗАЦИЯ РЕЕСТРА ЗАДАНИЙ…";
            StartCoroutine(DLWProfessionFieldService.State(response =>
            {
                loading = false;
                state = response != null && response.success ? response : null;
                if (response == null) notice = "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ";
                else if (!response.success) notice = ErrorText(response.error);
                else DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                Render();
            }));
        }

        private void Render()
        {
            RenderRescue();
            RenderSalvage();
        }

        private void RenderRescue()
        {
            if (rescueStatus == null) return;
            DLWProfessionSkillProgress skill = FindSkill("rescue");
            bool unlocked = skill?.unlocked ?? HasUnlockedLocally("rescue");
            DLWWorldInteractionTarget target = SelectedPlayerTarget();
            rescueSkill.text = "СПАСАТЕЛЬНОЕ ДЕЛО\n\n" + (unlocked ? "● ДОПУСК ОТКРЫТ" : "○ ТРЕБУЕТСЯ ОБУЧЕНИЕ") +
                SkillProgress(skill) + "\n\nРАСХОД НА ВЫЕЗД\nrepair_kit × 1\n\nРЕЗУЛЬТАТ И ОПЫТ ПОДТВЕРЖДАЕТ ТОЛЬКО СЕРВЕР.";
            rescueBody.text = target == null
                ? "ПОЛЕВОЙ РЕМОНТ\n\nВыберите корабль другого игрока в общем мире. Над выбранной целью появится действие ремонта.\n\nЦель должна находиться рядом и иметь повреждённый, но не уничтоженный активный корабль."
                : "ВЫБРАННАЯ ЦЕЛЬ\n\n" + target.DisplayName + "\nID: " + target.TargetId +
                    "\n\nСервер проверит расстояние, состояние корабля, комплект и cooldown перед списанием.";
            rescueStatus.text = !string.IsNullOrEmpty(notice) ? notice : state == null
                ? "СОСТОЯНИЕ СЛУЖБЫ НЕ ЗАГРУЖЕНО"
                : state.atRescueProvider ? "ДОК ПОДТВЕРДИЛ ДОСТУП К ОБУЧЕНИЮ"
                : "ПОЛЕВОЙ РЕМОНТ ДОСТУПЕН ПОСЛЕ ПОЛУЧЕНИЯ ДОПУСКА";
            Label(rescuePrimary, !unlocked ? "ОБУЧИТЬ · СПАСАТЕЛЬНОЕ ДЕЛО" :
                target != null ? "ПОЧИНИТЬ · " + target.DisplayName : "ВЫБЕРИТЕ ИГРОКА");
            rescuePrimary.interactable = !loading && (!unlocked
                ? state != null && state.atRescueProvider : target != null);
            rescueRefresh.interactable = !loading;
        }

        private void RenderSalvage()
        {
            if (salvageStatus == null) return;
            DLWProfessionSkillProgress skill = FindSkill("salvage");
            bool unlocked = skill?.unlocked ?? HasUnlockedLocally("salvage");
            DLWProfessionFieldService.Mission mission = ActiveMission();
            salvageSkill.text = "СПАСАТЕЛЬНЫЙ СБОР\n\n" + (unlocked ? "● ДОПУСК ОТКРЫТ" : "○ ТРЕБУЕТСЯ ОБУЧЕНИЕ") +
                SkillProgress(skill) + "\n\nЗАДАНИЕ РЕЗЕРВИРУЕТ РЕАЛЬНЫЙ ГРУЗ. ЛОКАЛЬНЫЕ НАГРАДЫ НЕ СОЗДАЮТСЯ.";
            salvageBody.text = MissionText(mission);
            salvageStatus.text = !string.IsNullOrEmpty(notice) ? notice : state == null
                ? "РЕЕСТР ЗАДАНИЙ НЕ ЗАГРУЖЕН"
                : state.atSalvageProvider ? "ПАРКОВКА ПОДТВЕРДИЛА ДОСТУП К БЮРО"
                : "ДЛЯ ОПЕРАЦИИ ВЕРНИТЕСЬ НА СТОЛИЧНУЮ ПАРКОВКУ";

            if (!unlocked)
            {
                Label(salvagePrimary, "ОБУЧИТЬ · СПАСАТЕЛЬНЫЙ СБОР");
                salvagePrimary.interactable = !loading && state != null && state.atSalvageProvider;
            }
            else if (mission == null)
            {
                Label(salvagePrimary, "ПРИНЯТЬ ЗАДАНИЕ");
                salvagePrimary.interactable = !loading && state != null && state.atSalvageProvider;
            }
            else if (mission.status == "recovered")
            {
                Label(salvagePrimary, "СДАТЬ ОТЧЁТ");
                salvagePrimary.interactable = !loading && state != null && state.atSalvageProvider;
            }
            else
            {
                Label(salvagePrimary, "ОБНОВИТЬ СОСТОЯНИЕ");
                salvagePrimary.interactable = !loading;
            }
            salvageCancel.interactable = !loading && state != null && state.atSalvageProvider &&
                mission != null && mission.status == "accepted";
        }

        private void RescuePrimary()
        {
            if (loading) return;
            if (!HasUnlocked("rescue"))
            {
                Mutate(done => DLWProfessionFieldService.Train("rescue", done),
                    _ => "ДОПУСК СПАСАТЕЛЯ ОТКРЫТ");
                return;
            }
            RepairSelected();
        }

        private void SalvagePrimary()
        {
            if (loading) return;
            if (!HasUnlocked("salvage"))
            {
                Mutate(done => DLWProfessionFieldService.Train("salvage", done),
                    _ => "ДОПУСК СПАСАТЕЛЬНОГО СБОРА ОТКРЫТ");
                return;
            }
            DLWProfessionFieldService.Mission mission = ActiveMission();
            if (mission == null)
                Mutate(DLWProfessionFieldService.AcceptSalvage,
                    response => "ЦЕЛЬ НАЗНАЧЕНА · СЕКТОР " + response.mission?.targetLocationId);
            else if (mission.status == "recovered")
                Mutate(done => DLWProfessionFieldService.DebriefSalvage(mission.missionId, done),
                    _ => "ГРУЗ ПРИНЯТ · ОТЧЁТ ПОДТВЕРЖДЁН СЕРВЕРОМ");
            else Refresh();
        }

        private void CancelSalvage()
        {
            DLWProfessionFieldService.Mission mission = ActiveMission();
            if (!loading && mission != null && mission.status == "accepted")
                Mutate(done => DLWProfessionFieldService.CancelSalvage(mission.missionId, done),
                    _ => "ЗАДАНИЕ ОТМЕНЕНО");
        }

        private void RepairSelectedFromWorld()
        {
            if (loading || SelectedPlayerTarget() == null) return;
            if (!rescueOpened) ShowRescueWindow();
            RepairSelected();
        }

        private void RepairSelected()
        {
            DLWWorldInteractionTarget target = SelectedPlayerTarget();
            if (loading || target == null) return;
            string targetId = target.TargetId;
            Mutate(done => DLWProfessionFieldService.RepairPlayer(targetId, done), response =>
                "РЕМОНТ +" + response.repairedAmount.ToString("0") + " · КОРПУС " +
                response.targetHealth.ToString("0") + "/" + response.targetMaximumHealth.ToString("0"));
        }

        private void Mutate(Func<Action<DLWProfessionFieldService.MutationResponse>, IEnumerator> request,
            Func<DLWProfessionFieldService.MutationResponse, string> successMessage)
        {
            if (loading || request == null) return;
            loading = true;
            SetButtons(false);
            if (rescueOpened) rescueStatus.text = "СЕРВЕР ПРОВЕРЯЕТ ОПЕРАЦИЮ…";
            if (salvageOpened) salvageStatus.text = "СЕРВЕР ПРОВЕРЯЕТ ОПЕРАЦИЮ…";
            StartCoroutine(WaitMutation(request, successMessage));
        }

        private IEnumerator WaitMutation(
            Func<Action<DLWProfessionFieldService.MutationResponse>, IEnumerator> request,
            Func<DLWProfessionFieldService.MutationResponse, string> successMessage)
        {
            DLWProfessionFieldService.MutationResponse response = null;
            yield return request(value => response = value);
            loading = false;
            if (response != null && response.success)
            {
                DLWCharacterCharacteristicsRuntime.RefreshInventoryIfOpen();
                if (response.capsuleCargo != null)
                    DLWOnlineCapsuleCargoRuntime.Apply(response.capsuleCargo);
                DLWProfessionSkillProgress progress = response.progress ?? response.professionReward?.progress;
                if (progress != null)
                    DLWOnlineCharacterRosterService.ApplyProfessionProgress(
                        string.IsNullOrWhiteSpace(response.professionReward?.characterId)
                            ? DLWOnlineCharacterRosterService.ActiveCharacterId
                            : response.professionReward.characterId,
                        progress,
                        ProfileService.GetCurrentSessionToken());
                DLWImperialWorldClock.ApplyServerIso8601(response.serverTime);
                notice = successMessage != null ? successMessage(response) : "ОПЕРАЦИЯ ПОДТВЕРЖДЕНА";
            }
            else notice = response == null ? "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ" : ErrorText(response.error);

            if (rescueOpened || salvageOpened) Refresh();
        }

        private void OnTargetSelected(DLWWorldInteractionTarget target)
        {
            if (rescueOpened) RenderRescue();
        }

        private RectTransform SelectedPlayerRoot()
        {
            return SelectedPlayerTarget()?.PositionRoot;
        }

        private static DLWWorldInteractionTarget SelectedPlayerTarget()
        {
            DLWWorldInteractionTarget target = DLWWorldInteractionSelection.Current;
            if (target == null || target.Kind != DLWInteractionTargetKind.Player ||
                string.IsNullOrWhiteSpace(target.TargetId)) return null;
            PlayerProfile profile = ProfileService.I != null ? ProfileService.I.Current : null;
            return profile != null && string.Equals(profile.PublicPlayerId?.Trim(), target.TargetId.Trim(),
                StringComparison.OrdinalIgnoreCase) ? null : target;
        }

        private bool HasUnlocked(string skillId)
        {
            DLWProfessionSkillProgress skill = FindSkill(skillId);
            return skill?.unlocked ?? HasUnlockedLocally(skillId);
        }

        private static bool HasUnlockedLocally(string skillId)
        {
            return DLWOnlineCharacterRosterService.TryGetActive(out DLWOnlineCharacterRecord character) &&
                DLWProfessionProgress.IsUnlocked(character.professionSkills, skillId);
        }

        private DLWProfessionSkillProgress FindSkill(string skillId)
        {
            if (state?.skills == null) return null;
            for (int i = 0; i < state.skills.Length; i++)
                if (state.skills[i] != null && state.skills[i].skillId == skillId) return state.skills[i];
            return null;
        }

        private DLWProfessionFieldService.Mission ActiveMission()
        {
            if (state?.missions == null) return null;
            for (int i = 0; i < state.missions.Length; i++)
                if (state.missions[i] != null && (state.missions[i].status == "accepted" ||
                    state.missions[i].status == "recovered")) return state.missions[i];
            return null;
        }

        private static string MissionText(DLWProfessionFieldService.Mission mission)
        {
            if (mission == null)
                return "НОВОЕ ЗАДАНИЕ\n\nБюро выберет существующий свободный loot cargo, созданный уничтожением NPC. После назначения летите к указанной точке и подберите груз обычным способом.";
            string stage = mission.status == "recovered" ? "ГРУЗ ПОДОБРАН" : "ЦЕЛЬ НАЗНАЧЕНА";
            return stage + "\n\nСЕКТОР: " + mission.targetLocationId +
                "\nКООРДИНАТЫ: [" + mission.targetX.ToString("0") + "; " + mission.targetY.ToString("0") + "]" +
                "\nОБЪЕКТ: " + mission.targetEntityId + "\nСРОК: " + mission.expiresAt +
                (mission.status == "recovered"
                    ? "\n\nВернитесь на CapitalSpaceportParking и сдайте отчёт."
                    : "\n\nЗаберите весь указанный груз существующей механикой pickup. Затем обновите состояние.");
        }

        private static string SkillProgress(DLWProfessionSkillProgress skill)
        {
            return skill == null ? string.Empty : "\nМАСТЕРСТВО: " + skill.mastery.ToString("0") +
                "\nXP: " + skill.xp.ToString("0.##");
        }

        private void SetButtons(bool enabled)
        {
            if (rescuePrimary != null) rescuePrimary.interactable = enabled;
            if (rescueRefresh != null) rescueRefresh.interactable = enabled;
            if (salvagePrimary != null) salvagePrimary.interactable = enabled;
            if (salvageCancel != null) salvageCancel.interactable = enabled;
        }

        private static void Label(Button button, string text)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = text;
        }

        private static string ErrorText(string error)
        {
            return error switch
            {
                "provider-out-of-range" => "СЕРВЕР НЕ ПОДТВЕРДИЛ ПРИБЛИЖЕНИЕ К ПРОВАЙДЕРУ",
                "character-busy" => "ПЕРСОНАЖ ЗАНЯТ ДРУГИМ ДЕЙСТВИЕМ",
                "child-activity-restricted" => "ПОЛЕВАЯ РАБОТА ДОСТУПНА ТОЛЬКО ВЗРОСЛОМУ",
                "skill-locked" => "СНАЧАЛА ПОЛУЧИТЕ ПРОФЕССИОНАЛЬНЫЙ ДОПУСК",
                "salvage-target-unavailable" => "СВОБОДНЫХ РЕАЛЬНЫХ ЦЕЛЕЙ СБОРА СЕЙЧАС НЕТ",
                "mission-already-active" => "У ВАС УЖЕ ЕСТЬ АКТИВНОЕ ЗАДАНИЕ",
                "mission-not-cancellable" => "ПОДОБРАННЫЙ ИЛИ ЗАВЕРШЁННЫЙ ГРУЗ ОТМЕНИТЬ НЕЛЬЗЯ",
                "mission-not-recovered" => "ЦЕЛЕВОЙ ГРУЗ ЕЩЁ НЕ ПОДОБРАН",
                "rescue-target-required" => "ВЫБЕРИТЕ КОРАБЛЬ ДРУГОГО ИГРОКА",
                "rescue-target-invalid" => "ВЫБРАННАЯ ЦЕЛЬ НЕДОСТУПНА ДЛЯ СПАСЕНИЯ",
                "rescue-target-out-of-range" => "КОРАБЛЬ ЦЕЛИ СЛИШКОМ ДАЛЕКО",
                "rescue-target-no-active-ship" => "У ЦЕЛИ НЕТ АКТИВНОГО КОРАБЛЯ",
                "rescue-target-not-damaged" => "КОРАБЛЬ НЕ НУЖДАЕТСЯ В ДОПУСТИМОМ РЕМОНТЕ",
                "rescue-target-cooldown" => "ПОВТОРНЫЙ РЕМОНТ ЭТОЙ ЦЕЛИ ЕЩЁ НА COOLDOWN",
                "rescue-target-busy" => "СОСТОЯНИЕ ЦЕЛИ СЕЙЧАС ОБНОВЛЯЕТСЯ",
                "rescue-kit-required" => "В ГРУЗОВОМ ОТСЕКЕ НЕТ REPAIR_KIT",
                _ => "ОПЕРАЦИЯ ОТКЛОНЕНА: " +
                    (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error)
            };
        }
    }
}
