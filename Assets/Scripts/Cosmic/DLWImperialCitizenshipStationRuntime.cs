using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWImperialCitizenshipVisualState
    {
        internal static event Action Changed;

        internal static bool IsCitizen =>
            PlayerPrefs.GetInt(DLWTransitAccessProfileProvider.CitizenKey, 0) != 0;

        internal static void SetCitizen(bool citizen, bool save)
        {
            bool changed = IsCitizen != citizen;
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.CitizenKey, citizen ? 1 : 0);
            if (save) PlayerPrefs.Save();
            if (changed) Changed?.Invoke();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialCitizenshipStationRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 900f;
        private const string StatePath = "/imperial/citizenship";
        private const string ApplyPath = "/imperial/citizenship/apply";

        private static readonly Color Ink = new Color(0.008f, 0.018f, 0.03f, 0.995f);
        private static readonly Color Panel = new Color(0.025f, 0.055f, 0.075f, 0.98f);
        private static readonly Color Gold = new Color(.82f, .72f, .49f, 1f);
        private static readonly Color Cyan = new Color(.56f, .79f, .84f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);

        [Serializable]
        private sealed class ApplyRequest
        {
            public string token;
            public string connectionId;
            public string operationId;
        }

        [Serializable]
        private sealed class RequirementsDto
        {
            public long currentReputation;
            public int requiredReputation;
            public int currentContracts;
            public int requiredContracts;
            public long currentEarnedSolars;
            public long currentEarnedMilliSolars;
            public int requiredEarnedSolars;
            public int currentDeliveries;
            public int requiredDeliveries;
            public int currentMiningCycles;
            public int requiredMiningCycles;
            public int currentPatrolCycles;
            public int requiredPatrolCycles;
            public bool hasResidentialHive;
            public bool applicantAvailable;
            public bool reputationMet;
            public bool contractsMet;
            public bool earnedSolarsMet;
            public bool deliveriesMet;
            public bool miningMet;
            public bool patrolMet;
            public bool allRequirementsMet;
        }

        [Serializable]
        private sealed class CitizenshipResponse
        {
            public bool success;
            public string error;
            public string status;
            public string displayStatus;
            public bool isCitizen;
            public bool isResident;
            public bool canApply;
            public string citizenshipGrantedAt;
            public RequirementsDto requirements;
        }

        private RectTransform station;
        private RectTransform world;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button mapButton;
        private GameObject proximityButton;
        private GameObject window;
        private RectTransform citizenshipPage, questPage;
        private Button citizenshipTab, questTab;
        private DLWMissingChildQuest Story => world?.GetComponent<DLWMissingChildQuest>();
        private TMP_Text statusText;
        private TMP_Text summaryText;
        private TMP_Text requirementsText;
        private TMP_Text rightsText;
        private TMP_Text notice;
        private Button applyButton;
        private CitizenshipResponse current;
        private bool requestInFlight;
        private UnityWebRequest activeRequest;
        private int requestGeneration;
        private const int RequestTimeoutSeconds = 10;

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot,
            RectTransform safeAreaRoot)
        {
            if (stationRoot == null || worldRoot == null || safeAreaRoot == null) return;
            DLWImperialCitizenshipStationRuntime runtime =
                stationRoot.gameObject.AddComponent<DLWImperialCitizenshipStationRuntime>();
            runtime.station = stationRoot;
            runtime.world = worldRoot;
            runtime.safeArea = safeAreaRoot;
            runtime.ResolveRuntimeReferences();
            runtime.BuildProximityButton();
            runtime.BuildWindow();
            runtime.StartCoroutine(runtime.LoadState(false));
        }

        private void Update()
        {
            ResolveRuntimeReferences();
            if (station == null || capsule == null || proximityButton == null || window == null) return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null &&
                (player.anchoredPosition - station.anchoredPosition).sqrMagnitude <=
                InteractionDistance * InteractionDistance;
            bool show = nearby && !window.activeSelf && !DLWOnlineWorldRuntime.IsObservingContract;
            if (proximityButton.activeSelf != show) proximityButton.SetActive(show);
        }

        private void OnDestroy()
        {
            CancelActiveRequest();
            RestoreControls();
        }

        private void ResolveRuntimeReferences()
        {
            if (world == null) return;
            if (capsule == null) capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (zoom == null) zoom = world.GetComponent<DLWOrbitalZoomController>();
            if (transit == null) transit = world.GetComponent<DLWOrbitalTransitSystem>();
            if (mapButton != null || safeArea == null) return;
            Button[] buttons = safeArea.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].name != "OpenImperialMap") continue;
                mapButton = buttons[i];
                break;
            }
        }

        private void BuildProximityButton()
        {
            Button button = CreateButton(safeArea, "OpenImperialCitizenship",
                "БЮРО СТАТУСА · ГРАЖДАНСТВО", OpenWindow, Green);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(560f, 72f);
            proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, station, GameLocalization.Text("dlw.sector12.status.title"),
                GameLocalization.Text("dlw.sector12.status.description"));
            proximityButton.SetActive(false);
        }

        private void BuildWindow()
        {
            Image background = CreatePanel(safeArea, "ImperialCitizenshipWindow", Ink, Gold);
            Stretch(background.rectTransform, new Vector2(28f, 22f), new Vector2(-28f, -22f));
            window = background.gameObject;
            DLWGameplayModalGuard.Attach(window);

            TMP_Text title = CreateText(background.rectTransform, "Title",
                "БЮРО СТАТУСА", 32f, FontStyles.Bold,
                TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(0.035f, 0.89f), new Vector2(0.75f, 0.97f));
            TMP_Text subtitle = CreateText(background.rectTransform, "Subtitle",
                "СЕКТОР 12 · ИМПЕРИЯ СОЛАРИС", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(subtitle.rectTransform, new Vector2(0.035f, 0.835f), new Vector2(0.75f, 0.9f));
            Button close = CreateButton(background.rectTransform, "Close", "Закрыть ×", CloseWindow, Red);
            Anchor(close.image.rectTransform, new Vector2(0.82f, 0.845f), new Vector2(0.965f, 0.96f));

            citizenshipTab = DLWObjectWindowUi.Button(background.rectTransform, "CitizenshipTab", "Гражданство",
                ShowCitizenship, new Vector2(.035f,.735f), new Vector2(.31f,.82f));
            questTab = DLWObjectWindowUi.Button(background.rectTransform, "QuestTab", "Задания",
                ShowStory, new Vector2(.335f,.735f), new Vector2(.61f,.82f));
            DLWObjectActionRuntime.BindQuestTab(questTab, () => false, () => Story?.StatusQuestAvailable == true);
            citizenshipPage = MakePage(background.rectTransform, "CitizenshipPage");
            questPage = MakePage(background.rectTransform, "QuestPage");
            Image identity = CreatePanel(citizenshipPage, "Identity", Panel, Gold);
            Anchor(identity.rectTransform, new Vector2(0.03f, 0.2f), new Vector2(0.315f, 0.8f));
            TMP_Text identityTitle = CreateText(identity.rectTransform, "Title", "ЛИЧНОЕ ДЕЛО", 21f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(identityTitle.rectTransform, new Vector2(0.07f, 0.84f), new Vector2(0.93f, 0.95f));
            statusText = CreateText(identity.rectTransform, "Status", "СИНХРОНИЗАЦИЯ...", 23f,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(statusText.rectTransform, new Vector2(0.07f, 0.66f), new Vector2(0.93f, 0.83f));
            summaryText = CreateText(identity.rectTransform, "Summary", "ДАННЫЕ ЗАГРУЖАЮТСЯ", 17f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(summaryText.rectTransform, new Vector2(0.07f, 0.09f), new Vector2(0.93f, 0.64f));

            Image requirements = CreatePanel(citizenshipPage, "Requirements", Panel, Cyan);
            Anchor(requirements.rectTransform, new Vector2(0.335f, 0.2f), new Vector2(0.665f, 0.8f));
            TMP_Text requirementsTitle = CreateText(requirements.rectTransform, "Title",
                "УСЛОВИЯ ГРАЖДАНСТВА", 21f, FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(requirementsTitle.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.95f));
            requirementsText = CreateText(requirements.rectTransform, "List", "СИНХРОНИЗАЦИЯ...", 16f,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(requirementsText.rectTransform, new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.83f));

            Image rights = CreatePanel(citizenshipPage, "CitizenRights", Panel, Green);
            Anchor(rights.rectTransform, new Vector2(0.685f, 0.2f), new Vector2(0.97f, 0.8f));
            TMP_Text rightsTitle = CreateText(rights.rectTransform, "Title", "ПРАВА ГРАЖДАНИНА", 21f,
                FontStyles.Bold, TextAlignmentOptions.Left, Green);
            Anchor(rightsTitle.rectTransform, new Vector2(0.07f, 0.84f), new Vector2(0.93f, 0.95f));
            rightsText = CreateText(rights.rectTransform, "List",
                "○ ВСЕ ПРАВА РЕЗИДЕНТА\n\n" +
                "○ +1 МЕСТО ПЕРСОНАЖА В СОТАХ\n\n" +
                "○ ДОСТУП К ГРАЖДАНСКИМ КОНТРАКТАМ\n\n" +
                "○ ДОПУСК В ОГРАНИЧЕННЫЙ ПОЯС\n\n" +
                "○ ИМПЕРСКИЕ ТЕЛЕПОРТЫ\n\n" +
                "○ ПРАВО НА СЛУЖЕБНУЮ КАРЬЕРУ\n\n" +
                "○ ДОЛЯ ЕДИНСТВА ЗА ГРАЖДАНСКИЙ ДОЛГ", 16f,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(rightsText.rectTransform, new Vector2(0.07f, 0.08f), new Vector2(0.93f, 0.82f));
            rightsText.text = rightsText.text.Replace("\n\n", "\n");
            rightsText.enableAutoSizing = true;
            rightsText.fontSizeMin = 22f;
            rightsText.fontSizeMax = 32f;

            applyButton = CreateButton(citizenshipPage, "Apply",
                "ПРИНЕСТИ ПРИСЯГУ И ПОЛУЧИТЬ ГРАЖДАНСТВО", HandlePrimaryAction, Green);
            Anchor(applyButton.image.rectTransform, new Vector2(0.15f, 0.065f), new Vector2(0.85f, 0.18f));
            notice = CreateText(citizenshipPage, "Notice", "", 15f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, new Vector2(0.05f, 0.012f), new Vector2(0.95f, 0.055f));
            ShowCitizenship();
            window.SetActive(false);
        }

        private static RectTransform MakePage(RectTransform parent, string name)
        {
            var page = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            page.SetParent(parent, false);
            Anchor(page, new Vector2(0f,.025f), new Vector2(1f,.72f));
            return page;
        }

        private void ShowCitizenship()
        {
            questPage.gameObject.SetActive(false);
            citizenshipPage.gameObject.SetActive(true);
            citizenshipTab.GetComponentInChildren<TMP_Text>().color = Gold;
            questTab.GetComponentInChildren<TMP_Text>().color = Ivory;
        }

        private void ShowStory()
        {
            citizenshipPage.gameObject.SetActive(false);
            questPage.gameObject.SetActive(true);
            citizenshipTab.GetComponentInChildren<TMP_Text>().color = Ivory;
            questTab.GetComponentInChildren<TMP_Text>().color = Gold;
            if (Story?.StatusQuestAvailable == true)
            {
                Story.ShowBureauQuest(questPage, ShowCitizenship);
                return;
            }
            foreach (Transform child in questPage)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
            DLWObjectWindowUi.Label(questPage, "Empty", "У Элины сейчас нет сюжетных заданий.", 30,
                new Vector2(.04f,.55f), new Vector2(.96f,.8f));
        }

        private void OpenWindow()
        {
            if (DLWOnlineWorldRuntime.IsObservingContract || requestInFlight || capsule == null) return;
            RectTransform player = capsule.transform as RectTransform;
            if (player == null || (player.anchoredPosition - station.anchoredPosition).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true);
            ShowCitizenship();
            window.transform.SetAsLastSibling();
            proximityButton.SetActive(false);
            StartCoroutine(LoadState(true));
        }

        private void CloseWindow()
        {
            CancelActiveRequest();
            window.SetActive(false);
            RestoreControls();
        }

        private void RestoreControls()
        {
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = true;
            }
            if (zoom != null) zoom.enabled = true;
            if (transit != null) transit.enabled = true;
            if (mapButton != null) mapButton.interactable = true;
        }

        private void HandlePrimaryAction()
        {
            if (requestInFlight) return;
            if (current == null || !current.success)
            {
                StartCoroutine(LoadState(true));
                return;
            }
            if (!current.canApply) return;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentConnectionId))
            {
                SetNotice("НУЖНО АКТИВНОЕ СОЕДИНЕНИЕ С ONLINE-МИРОМ", Red);
                return;
            }
            ApplyRequest payload = new ApplyRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                operationId = Guid.NewGuid().ToString("N")
            };
            StartCoroutine(SendApplication(payload));
        }

        private IEnumerator LoadState(bool showProgress)
        {
            if (showProgress) SetNotice("СИНХРОНИЗАЦИЯ ЛИЧНОГО ДЕЛА...", Gold);
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            int generation = BeginRequest(request);
            RefreshControls();
            yield return request.SendWebRequest();
            if (!CompleteRequest(request, generation)) yield break;
            current = ParseResponse(request);
            if (current != null && current.success) ApplyAccess(current);
            if (showProgress) Render(); else RefreshControls();
        }

        private IEnumerator SendApplication(ApplyRequest payload)
        {
            SetNotice("ПРИСЯГА ПЕРЕДАЁТСЯ В ИМПЕРСКИЙ РЕЕСТР...", Gold);
            byte[] body = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ApplyPath), "POST");
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            int generation = BeginRequest(request);
            RefreshControls();
            yield return request.SendWebRequest();
            if (!CompleteRequest(request, generation)) yield break;
            current = ParseResponse(request);
            if (current != null && current.success)
            {
                SetNotice("ПРИСЯГА ПРИНЯТА · ГРАЖДАНСТВО И +1 МЕСТО В СОТАХ", Green);
                if (capsule != null && capsule.IsUsingCapsule)
                    yield return StartCoroutine(PlayCitizenshipCeremony(current));
                else
                    ApplyAccess(current);
            }
            else SetNotice(ErrorMessage(current != null ? current.error : ""), Red);
            Render(false);
        }

        private int BeginRequest(UnityWebRequest request)
        {
            activeRequest = request;
            request.timeout = RequestTimeoutSeconds;
            requestInFlight = true;
            return ++requestGeneration;
        }

        private bool CompleteRequest(UnityWebRequest request, int generation)
        {
            if (generation != requestGeneration || !ReferenceEquals(activeRequest, request)) return false;
            activeRequest = null;
            requestInFlight = false;
            return true;
        }

        private void CancelActiveRequest()
        {
            ++requestGeneration;
            if (activeRequest != null) activeRequest.Abort();
            activeRequest = null;
            requestInFlight = false;
        }

        private IEnumerator PlayCitizenshipCeremony(CitizenshipResponse response)
        {
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            if (player == null || station == null)
            {
                ApplyAccess(response);
                yield break;
            }

            window.SetActive(false);
            proximityButton.SetActive(false);
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            capsule.enabled = false;

            CanvasGroup group = player.GetComponent<CanvasGroup>();
            if (group == null) group = player.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            Vector3 originalScale = player.localScale;
            Vector2 start = player.anchoredPosition;
            Vector2 chamberCenter = station.anchoredPosition;
            Vector2 inbound = chamberCenter - start;
            if (inbound.sqrMagnitude > 0.01f)
                capsule.SetVisualHeading(Mathf.Atan2(inbound.y, inbound.x) * Mathf.Rad2Deg - 90f);

            const float entryDuration = 0.9f;
            for (float elapsed = 0f; elapsed < entryDuration; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / entryDuration);
                player.anchoredPosition = Vector2.Lerp(start, chamberCenter, t);
                player.localScale = Vector3.Lerp(originalScale, originalScale * 0.28f, t);
                group.alpha = 1f - Mathf.SmoothStep(0.72f, 1f, t);
                yield return null;
            }

            player.anchoredPosition = chamberCenter;
            player.localScale = originalScale * 0.28f;
            group.alpha = 0f;
            ApplyAccess(response);
            yield return new WaitForSecondsRealtime(0.65f);

            Vector2 exit = chamberCenter + new Vector2(0f, -760f);
            capsule.SetVisualHeading(180f);
            const float exitDuration = 1.05f;
            for (float elapsed = 0f; elapsed < exitDuration; elapsed += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / exitDuration);
                player.anchoredPosition = Vector2.Lerp(chamberCenter, exit, t);
                player.localScale = Vector3.Lerp(originalScale * 0.28f, originalScale, t);
                group.alpha = Mathf.SmoothStep(0f, 0.3f, t);
                yield return null;
            }

            player.localScale = originalScale;
            group.alpha = 1f;
            capsule.SetInitialSpawnPosition(exit);
            capsule.SetMovementLocked(false);
            capsule.enabled = true;
            RestoreControls();
        }

        private static void ApplyAccess(CitizenshipResponse response)
        {
            if (response == null) return;
            bool citizen = response.status == "citizen";
            bool resident = response.status == "resident" || citizen;
            DLWImperialCitizenshipVisualState.SetCitizen(citizen, false);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.TemporaryPermitKey, resident && !citizen ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ImperialAffiliationKey, resident ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ResidentKey, resident && !citizen ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ObjectStatusKey,
                citizen ? (int)DLWTransitObjectStatus.Citizen :
                resident ? (int)DLWTransitObjectStatus.TemporaryVisitor : (int)DLWTransitObjectStatus.Unknown);
            if (response.requirements != null)
                PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ReputationKey,
                    (int)Math.Min(int.MaxValue, response.requirements.currentReputation));
            PlayerPrefs.Save();
        }

        private void Render(bool clearNotice = true)
        {
            bool ok = current != null && current.success;
            RequirementsDto value = ok ? current.requirements : null;
            statusText.text = ok ? current.displayStatus : "СТАТУС НЕДОСТУПЕН";
            statusText.color = ok && current.isCitizen ? Green : ok ? Gold : Red;
            if (value == null)
            {
                summaryText.text = "ИМПЕРСКИЙ РЕЕСТР НЕ ПЕРЕДАЛ ЛИЧНОЕ ДЕЛО";
                requirementsText.text = "—";
            }
            else
            {
                summaryText.text = "РЕПУТАЦИЯ: " + value.currentReputation + "\n\n" +
                    "ВЫПОЛНЕНО: " + value.currentContracts + "\n\n" +
                    "ЗАРАБОТАНО НА СЛУЖБЕ: " + FormatSol(value.currentEarnedMilliSolars > 0
                        ? value.currentEarnedMilliSolars : value.currentEarnedSolars * 1000L) + "\n\n" +
                    (current.isCitizen ? "ГРАЖДАНСТВО ПОДТВЕРЖДЕНО" :
                    current.isResident ? "ДОСЬЕ ДОПУЩЕНО К РАССМОТРЕНИЮ" :
                    "СНАЧАЛА ПОЛУЧИТЕ СТАТУС РЕЗИДЕНТА");
                requirementsText.text =
                    Mark(value.reputationMet) + " РЕПУТАЦИЯ  " + value.currentReputation + "/" + value.requiredReputation + "\n\n" +
                    Mark(value.contractsMet) + " КОНТРАКТЫ  " + value.currentContracts + "/" + value.requiredContracts + "\n\n" +
                    Mark(value.earnedSolarsMet) + " ДОХОД  " + value.currentEarnedSolars + "/" + value.requiredEarnedSolars + " SOL\n\n" +
                    Mark(value.deliveriesMet) + " ДОСТАВКА  " + value.currentDeliveries + "/" + value.requiredDeliveries + "\n\n" +
                    Mark(value.miningMet) + " ДОБЫЧА  " + value.currentMiningCycles + "/" + value.requiredMiningCycles + "\n\n" +
                    Mark(value.patrolMet) + " ПАТРУЛЬ  " + value.currentPatrolCycles + "/" + value.requiredPatrolCycles + "\n\n" +
                    Mark(value.hasResidentialHive) + " ЖИЛАЯ СОТА\n\n" +
                    Mark(value.applicantAvailable) + " ЗАЯВИТЕЛЬ СВОБОДЕН ОТ КОНТРАКТА";
                requirementsText.color = value.allRequirementsMet ? Green : Ivory;
            }
            rightsText.color = ok && current.isCitizen ? Green : Ivory;
            if (clearNotice)
                SetNotice(!ok ? ErrorMessage(current != null ? current.error : "") :
                    current.isCitizen ? "ГРАЖДАНСТВО ЗАРЕГИСТРИРОВАНО" :
                    current.canApply ? "ВСЕ УСЛОВИЯ ВЫПОЛНЕНЫ · МОЖНО ПРИНЕСТИ ПРИСЯГУ" :
                    "ВЫПОЛНИТЕ ОТМЕЧЕННЫЕ УСЛОВИЯ", ok && current.canApply || ok && current.isCitizen ? Green : Gold);
            RefreshControls();
        }

        private void RefreshControls()
        {
            if (applyButton == null) return;
            bool retry = current == null || !current.success;
            applyButton.interactable = !requestInFlight && (retry || current.canApply);
            TMP_Text label = applyButton.GetComponentInChildren<TMP_Text>();
            if (label == null) return;
            label.text = requestInFlight ? "СИНХРОНИЗАЦИЯ..." : retry ? "ПОВТОРИТЬ СИНХРОНИЗАЦИЮ" :
                current.isCitizen ? "ГРАЖДАНСТВО УЖЕ ПОЛУЧЕНО" :
                !current.isResident ? "СНАЧАЛА ПОЛУЧИТЕ СТАТУС РЕЗИДЕНТА" :
                current.canApply ? "ПРИНЕСТИ ПРИСЯГУ И ПОЛУЧИТЬ ГРАЖДАНСТВО" :
                "УСЛОВИЯ ЕЩЁ НЕ ВЫПОЛНЕНЫ";
        }

        private static string Mark(bool met) => met ? "✓" : "○";

        private CitizenshipResponse ParseResponse(UnityWebRequest request)
        {
            string json = request.downloadHandler != null ? request.downloadHandler.text : "";
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { return JsonUtility.FromJson<CitizenshipResponse>(json); }
                catch (Exception exception)
                {
                    Debug.LogWarning("[DynastyLegacy] Citizenship response parse failed: " + exception.Message);
                }
            }
            return new CitizenshipResponse { success = false,
                error = request.error ?? "imperial-citizenship-unavailable" };
        }

        private static string ErrorMessage(string error)
        {
            switch (error)
            {
                case "resident-status-required": return "СНАЧАЛА ПОЛУЧИТЕ СТАТУС РЕЗИДЕНТА ИМПЕРИИ";
                case "citizenship-requirements-not-met": return "УСЛОВИЯ ГРАЖДАНСТВА ЕЩЁ НЕ ВЫПОЛНЕНЫ";
                case "citizenship-station-required": return "ЗАЯВЛЕНИЕ ПРИНИМАЕТСЯ ТОЛЬКО В БЮРО СТАТУСА СЕКТОРА 12";
                case "citizenship-station-too-far": return "ПОДЛЕТИТЕ БЛИЖЕ К ТЕРМИНАЛУ БЮРО СТАТУСА";
                case "invalid-session": return "СЕССИЯ ИГРОКА НЕ ПОДТВЕРЖДЕНА";
                default: return "СЕРВИС ГРАЖДАНСТВА ВРЕМЕННО НЕДОСТУПЕН";
            }
        }

        private static string FormatSol(long milliSolars)
        {
            long safe = Math.Max(0L, milliSolars);
            return (safe / 1000L).ToString("N0") + "." + (safe % 1000L).ToString("000") + " SOL";
        }

        private void SetNotice(string value, Color color)
        {
            if (notice == null) return;
            notice.text = value;
            notice.color = color;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image), typeof(Outline));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            Outline outline = root.GetComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(1.4f, -1.4f);
            DLWPhoneHudStyle.GlassPanel(image, 34f); return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = Mathf.Max(32f, size);
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.color = color;
            MainLobbyButtonStyle.ApplyFont(text);
            text.raycastTarget = false;
            if (name == "CaptainDetails" || name == "Details" || name == "List" || name == "Summary" ||
                name == "Description" || name == "Checklist" || name == "Text" || name == "Notice" || name == "Hint" || name == "Status")
                DLWPhoneHudStyle.ReadingText(text);
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color accent)
        {
            Image image = CreatePanel(parent, name, new Color(0.035f, 0.1f, 0.13f, 1f), accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image; DLWPhoneHudStyle.StationButton(button);
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 16f, FontStyles.Bold,
                TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            return button;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2? min = null, Vector2? max = null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min ?? Vector2.zero;
            rect.offsetMax = max ?? Vector2.zero;
        }
    }
}
