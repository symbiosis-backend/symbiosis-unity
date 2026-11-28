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
    [DisallowMultipleComponent]
    internal sealed class DLWDynastyStationRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1500f;
        private const string StatePath = "/dynasties/me";
        private const string RegistrationRightPath = "/dynasties/registration-right";
        private const string RegisterPath = "/dynasties/register";
        private const string DisbandPath = "/dynasties/disband";
        private const string SearchPath = "/dynasties/by-code/";

        private static readonly Color Ink = new Color(0.008f, 0.018f, 0.03f, 0.995f);
        private static readonly Color Panel = new Color(0.025f, 0.055f, 0.075f, 0.98f);
        private static readonly Color Gold = new Color(1f, 0.69f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.22f, 0.82f, 0.96f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);

        [Serializable]
        private class StationRequest
        {
            public string token;
            public string connectionId;
            public string transactionId;
            public string name;
            public string confirmationCode;
            public DLWDynastyEmblemConfig emblem;
        }

        [Serializable]
        private sealed class DynastyDto
        {
            public long id;
            public string code;
            public string name;
            public string status;
            public long founderProfileId;
            public string founderName;
            public int memberCount;
            public int taxRateBasisPoints;
            public long treasurySolars;
            public DLWDynastyEmblemConfig emblem;
        }

        [Serializable]
        private sealed class WalletDto
        {
            public long solars;
            public long revision;
        }

        [Serializable]
        private sealed class StationResponse
        {
            public bool success;
            public string error;
            public int registrationPriceSolars;
            public bool hasRegistrationRight;
            public bool canRegister;
            public bool hasDynasty;
            public DynastyDto dynasty;
            public DynastyDto disbandedDynasty;
            public WalletDto wallet;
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
        private TMP_Text stateText;
        private TMP_Text dynastyCard;
        private TMP_Text notice;
        private TMP_Text searchResult;
        private TMP_InputField nameInput;
        private TMP_InputField codeInput;
        private Button acquireButton;
        private Button registerButton;
        private Button disbandButton;
        private Button confirmDisbandButton;
        private Button copyButton;
        private Button searchButton;
        private Button emblemButton;
        private DLWDynastyEmblemView emblemPreview;
        private DLWDynastyEmblemEditorRuntime emblemEditor;
        private GameObject disbandConfirmation;
        private TMP_Text disbandConfirmationText;
        private StationResponse current;
        private DLWDynastyEmblemConfig selectedEmblem = DLWDynastyEmblemCatalog.Default();
        private bool requestInFlight;

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            if (stationRoot == null || safeAreaRoot == null) return;
            DLWDynastyStationRuntime runtime = stationRoot.gameObject.AddComponent<DLWDynastyStationRuntime>();
            runtime.Configure(stationRoot, worldRoot, safeAreaRoot);
        }

        private void Configure(RectTransform stationRoot, RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            station = stationRoot;
            world = worldRoot;
            safeArea = safeAreaRoot;
            ResolveRuntimeReferences();
            BuildProximityButton();
            BuildWindow();
        }

        private void Update()
        {
            ResolveRuntimeReferences();
            if (station == null || capsule == null || proximityButton == null || window == null) return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null &&
                (player.anchoredPosition - station.anchoredPosition).sqrMagnitude <= InteractionDistance * InteractionDistance;
            bool show = nearby && !window.activeSelf;
            if (proximityButton.activeSelf != show) proximityButton.SetActive(show);
        }

        private void OnDestroy() => RestoreControls();

        private void ResolveRuntimeReferences()
        {
            if (world == null) return;
            if (capsule == null) capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (zoom == null) zoom = world.GetComponent<DLWOrbitalZoomController>();
            if (transit == null) transit = world.GetComponent<DLWOrbitalTransitSystem>();
            if (mapButton != null || safeArea == null) return;
            Button[] buttons = safeArea.GetComponentsInChildren<Button>(true);
            for (int index = 0; index < buttons.Length; index++)
            {
                if (buttons[index].name != "OpenImperialMap") continue;
                mapButton = buttons[index];
                break;
            }
        }

        private void BuildProximityButton()
        {
            Button button = CreateButton(safeArea, "OpenDynastyStation", "СТАНЦИЯ ДИНАСТИЙ · РЕГИСТРАЦИЯ",
                OpenWindow, Gold);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(540f, 72f);
            proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, station,
                "Станция династий", "Имперский реестр: создание династии, вступление и управление родом.");
            proximityButton.SetActive(false);
        }

        private void BuildWindow()
        {
            Image background = CreatePanel(safeArea, "DynastyStationWindow", Ink, Gold);
            Stretch(background.rectTransform, new Vector2(34f, 26f), new Vector2(-34f, -26f));
            window = background.gameObject;
            DLWGameplayModalGuard.Attach(window);

            TMP_Text title = CreateText(background.rectTransform, "Title", "СТАНЦИЯ ДИНАСТИЙ", 34f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(0.04f, 0.89f), new Vector2(0.65f, 0.965f));
            TMP_Text subtitle = CreateText(background.rectTransform, "Subtitle",
                "ИМПЕРСКИЙ РЕЕСТР · СЕКТОР №5", 16f, FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(subtitle.rectTransform, new Vector2(0.04f, 0.84f), new Vector2(0.65f, 0.895f));
            Button close = CreateButton(background.rectTransform, "Close", "ЗАКРЫТЬ  ×", CloseWindow, Red);
            Anchor(close.image.rectTransform, new Vector2(0.79f, 0.86f), new Vector2(0.96f, 0.985f));

            Image registrationPanel = CreatePanel(background.rectTransform, "Registration", Panel, Gold);
            Anchor(registrationPanel.rectTransform, new Vector2(0.04f, 0.16f), new Vector2(0.62f, 0.82f));
            TMP_Text registrationTitle = CreateText(registrationPanel.rectTransform, "RegistrationTitle",
                "РЕГИСТРАЦИЯ ДИНАСТИИ", 23f, FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(registrationTitle.rectTransform, new Vector2(0.055f, 0.86f), new Vector2(0.94f, 0.96f));
            stateText = CreateText(registrationPanel.rectTransform, "State", "СИНХРОНИЗАЦИЯ...", 18f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(stateText.rectTransform, new Vector2(0.055f, 0.68f), new Vector2(0.94f, 0.84f));

            nameInput = CreateInput(registrationPanel.rectTransform, "DynastyName", "Название династии");
            Anchor(nameInput.GetComponent<RectTransform>(), new Vector2(0.055f, 0.48f), new Vector2(0.69f, 0.66f));
            nameInput.characterLimit = 32;
            emblemButton = CreateButton(registrationPanel.rectTransform, "ChooseEmblem",
                "ВЫБРАТЬ ГЕРБ", OpenEmblemEditor, Gold);
            Anchor(emblemButton.image.rectTransform, new Vector2(0.71f, 0.48f), new Vector2(0.94f, 0.66f));
            acquireButton = CreateButton(registrationPanel.rectTransform, "AcquireRight",
                "ПОЛУЧИТЬ ПРАВО · 0 SOL", AcquireRegistrationRight, Cyan);
            Anchor(acquireButton.image.rectTransform, new Vector2(0.055f, 0.27f), new Vector2(0.47f, 0.45f));
            registerButton = CreateButton(registrationPanel.rectTransform, "RegisterDynasty",
                "ЗАРЕГИСТРИРОВАТЬ", RegisterDynasty, Green);
            Anchor(registerButton.image.rectTransform, new Vector2(0.52f, 0.27f), new Vector2(0.94f, 0.45f));

            dynastyCard = CreateText(registrationPanel.rectTransform, "DynastyCard", "", 20f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(dynastyCard.rectTransform, new Vector2(0.27f, 0.035f), new Vector2(0.71f, 0.23f));
            RectTransform emblemHost = CreateRect(registrationPanel.rectTransform, "EmblemPreview");
            Anchor(emblemHost, new Vector2(0.055f, 0.035f), new Vector2(0.25f, 0.23f));
            emblemPreview = DLWDynastyEmblemView.Create(emblemHost, "Emblem");
            Stretch((RectTransform)emblemPreview.transform);
            emblemPreview.Apply(selectedEmblem);
            copyButton = CreateButton(registrationPanel.rectTransform, "CopyCode", "КОД", CopyCode, Gold);
            Anchor(copyButton.image.rectTransform, new Vector2(0.72f, 0.04f), new Vector2(0.94f, 0.23f));
            disbandButton = CreateButton(registrationPanel.rectTransform, "DisbandDynasty",
                "РАСФОРМИРОВАТЬ", BeginDisband, Red);
            Anchor(disbandButton.image.rectTransform, new Vector2(0.055f, 0.27f), new Vector2(0.47f, 0.45f));

            Image searchPanel = CreatePanel(background.rectTransform, "Search", Panel, Cyan);
            Anchor(searchPanel.rectTransform, new Vector2(0.65f, 0.16f), new Vector2(0.96f, 0.82f));
            TMP_Text searchTitle = CreateText(searchPanel.rectTransform, "SearchTitle", "ПОИСК ПО КОДУ", 23f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(searchTitle.rectTransform, new Vector2(0.075f, 0.86f), new Vector2(0.92f, 0.96f));
            TMP_Text searchHint = CreateText(searchPanel.rectTransform, "SearchHint",
                "Введите постоянный код вида DY-7K4M-9P2Q.", 16f, FontStyles.Normal,
                TextAlignmentOptions.TopLeft, Ivory);
            Anchor(searchHint.rectTransform, new Vector2(0.075f, 0.71f), new Vector2(0.92f, 0.84f));
            codeInput = CreateInput(searchPanel.rectTransform, "DynastyCode", "DY-XXXX-XXXX");
            Anchor(codeInput.GetComponent<RectTransform>(), new Vector2(0.075f, 0.49f), new Vector2(0.92f, 0.68f));
            codeInput.characterLimit = 16;
            searchButton = CreateButton(searchPanel.rectTransform, "SearchButton", "НАЙТИ ДИНАСТИЮ", SearchDynasty, Cyan);
            Anchor(searchButton.image.rectTransform, new Vector2(0.075f, 0.28f), new Vector2(0.92f, 0.46f));
            searchResult = CreateText(searchPanel.rectTransform, "SearchResult", "", 18f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(searchResult.rectTransform, new Vector2(0.075f, 0.035f), new Vector2(0.92f, 0.25f));

            notice = CreateText(background.rectTransform, "Notice", "", 16f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, new Vector2(0.08f, 0.02f), new Vector2(0.92f, 0.13f));

            Image confirmation = CreatePanel(background.rectTransform, "DisbandConfirmation", Ink, Red);
            Anchor(confirmation.rectTransform, new Vector2(0.25f, 0.31f), new Vector2(0.75f, 0.69f));
            disbandConfirmation = confirmation.gameObject;
            TMP_Text confirmationTitle = CreateText(confirmation.rectTransform, "Title",
                "РАСФОРМИРОВАНИЕ ДИНАСТИИ", 25f, FontStyles.Bold, TextAlignmentOptions.Center, Red);
            Anchor(confirmationTitle.rectTransform, new Vector2(0.06f, 0.74f), new Vector2(0.94f, 0.92f));
            disbandConfirmationText = CreateText(confirmation.rectTransform, "Warning", "", 18f,
                FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
            Anchor(disbandConfirmationText.rectTransform, new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.72f));
            Button cancelDisband = CreateButton(confirmation.rectTransform, "CancelDisband", "ОТМЕНА",
                CancelDisband, Cyan);
            Anchor(cancelDisband.image.rectTransform, new Vector2(0.08f, 0.1f), new Vector2(0.46f, 0.27f));
            confirmDisbandButton = CreateButton(confirmation.rectTransform, "ConfirmDisband",
                "ПОДТВЕРДИТЬ", ConfirmDisband, Red);
            Anchor(confirmDisbandButton.image.rectTransform, new Vector2(0.54f, 0.1f), new Vector2(0.92f, 0.27f));
            disbandConfirmation.SetActive(false);
            emblemEditor = DLWDynastyEmblemEditorRuntime.Create(background.rectTransform, ApplySelectedEmblem);
            disbandButton.gameObject.SetActive(false);
            copyButton.gameObject.SetActive(false);
            emblemButton.gameObject.SetActive(false);
            emblemHost.gameObject.SetActive(false);
            DLWPhoneHudStyle.ReadingText(stateText);
            DLWPhoneHudStyle.ReadingText(dynastyCard);
            DLWPhoneHudStyle.ReadingText(searchResult);
            window.SetActive(false);
        }

        private void OpenWindow()
        {
            if (requestInFlight || window == null || capsule == null) return;
            RectTransform player = capsule.transform as RectTransform;
            if (player == null || (player.anchoredPosition - station.anchoredPosition).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            proximityButton.SetActive(false);
            SetNotice("СИНХРОНИЗАЦИЯ С ИМПЕРСКИМ РЕЕСТРОМ...", Gold);
            StartCoroutine(LoadState());
        }

        private void CloseWindow()
        {
            if (requestInFlight) return;
            CancelDisband();
            if (emblemEditor != null) emblemEditor.gameObject.SetActive(false);
            if (window != null) window.SetActive(false);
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

        private IEnumerator LoadState()
        {
            requestInFlight = true;
            RefreshControls();
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            yield return request.SendWebRequest();
            current = ParseResponse(request);
            requestInFlight = false;
            RenderState();
        }

        private void AcquireRegistrationRight()
        {
            if (!CanMutate()) return;
            StationRequest payload = CreateRequest();
            StartCoroutine(SendMutation(RegistrationRightPath, payload,
                "ОФОРМЛЕНИЕ ПРАВА НА РЕГИСТРАЦИЮ..."));
        }

        private void RegisterDynasty()
        {
            if (!CanMutate()) return;
            string dynastyName = nameInput != null ? nameInput.text.Trim() : string.Empty;
            if (dynastyName.Length < 3)
            {
                SetNotice("НАЗВАНИЕ ДОЛЖНО СОДЕРЖАТЬ НЕ МЕНЕЕ 3 СИМВОЛОВ", Red);
                return;
            }
            StationRequest payload = CreateRequest();
            payload.name = dynastyName;
            payload.emblem = DLWDynastyEmblemCatalog.Normalize(selectedEmblem);
            StartCoroutine(SendMutation(RegisterPath, payload, "ВНЕСЕНИЕ ДИНАСТИИ В ИМПЕРСКИЙ РЕЕСТР..."));
        }

        private void OpenEmblemEditor()
        {
            if (requestInFlight || emblemEditor == null || HasDynasty(current)) return;
            emblemEditor.Open(selectedEmblem);
        }

        private void ApplySelectedEmblem(DLWDynastyEmblemConfig value)
        {
            selectedEmblem = DLWDynastyEmblemCatalog.Normalize(value);
            if (emblemPreview != null) emblemPreview.Apply(selectedEmblem);
            SetNotice("ГЕРБ ВЫБРАН. ОН БУДЕТ ЗАПИСАН ПРИ РЕГИСТРАЦИИ ДИНАСТИИ.", Green);
        }

        private bool CanMutate()
        {
            if (requestInFlight) return false;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentConnectionId))
            {
                SetNotice("НУЖНО АКТИВНОЕ СОЕДИНЕНИЕ С ONLINE-МИРОМ", Red);
                return false;
            }
            return true;
        }

        private StationRequest CreateRequest()
        {
            return new StationRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"),
                name = string.Empty,
                confirmationCode = string.Empty,
                emblem = null
            };
        }

        private void BeginDisband()
        {
            if (requestInFlight || !HasDynasty(current) || disbandConfirmation == null)
                return;
            DynastyDto dynasty = current.dynasty;
            disbandConfirmationText.text = "Династия <b>" + Escape(dynasty.name) + "</b> будет исключена из " +
                                              "активного реестра.\nКод <color=#F5AD2E>" + Escape(dynasty.code) +
                                              "</color> останется в истории и не будет выдан повторно.";
            disbandConfirmation.SetActive(true);
            disbandConfirmation.transform.SetAsLastSibling();
        }

        private void CancelDisband()
        {
            if (disbandConfirmation != null)
                disbandConfirmation.SetActive(false);
        }

        private void ConfirmDisband()
        {
            if (!CanMutate() || !HasDynasty(current))
                return;
            StationRequest payload = CreateRequest();
            payload.confirmationCode = current.dynasty.code;
            StartCoroutine(SendMutation(DisbandPath, payload,
                "РАСФОРМИРОВАНИЕ ДИНАСТИИ И ОБНОВЛЕНИЕ РЕЕСТРА..."));
        }

        private IEnumerator SendMutation(string path, StationRequest payload, string progress)
        {
            requestInFlight = true;
            SetNotice(progress, Gold);
            RefreshControls();
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            yield return request.SendWebRequest();
            StationResponse response = ParseResponse(request);
            requestInFlight = false;
            if (response != null && response.success)
            {
                bool hadDynasty = HasDynasty(current);
                bool hasDynasty = HasDynasty(response);
                bool registeredNow = !hadDynasty && hasDynasty;
                current = response;
                if (path == DisbandPath && hadDynasty && !hasDynasty)
                {
                    CancelDisband();
                    SetNotice("ДИНАСТИЯ РАСФОРМИРОВАНА И ИСКЛЮЧЕНА ИЗ АКТИВНОГО РЕЕСТРА.", Green);
                }
                else if (registeredNow) SetNotice("ДИНАСТИЯ ЗАРЕГИСТРИРОВАНА. КОД СОХРАНЁН НАВСЕГДА.", Green);
                else if (response.hasRegistrationRight) SetNotice("ПРАВО ПОЛУЧЕНО. ВВЕДИТЕ НАЗВАНИЕ ДИНАСТИИ.", Green);
                else SetNotice("ДАННЫЕ ИМПЕРСКОГО РЕЕСТРА ОБНОВЛЕНЫ", Green);
            }
            else
            {
                SetNotice(TranslateError(response?.error), Red);
            }
            RenderState(false);
        }

        private void SearchDynasty()
        {
            if (requestInFlight) return;
            string code = codeInput != null ? codeInput.text.Trim() : string.Empty;
            if (code.Length < 8)
            {
                searchResult.color = Red;
                searchResult.text = "УКАЖИТЕ ПОЛНЫЙ КОД ДИНАСТИИ";
                return;
            }
            StartCoroutine(Search(code));
        }

        private IEnumerator Search(string code)
        {
            requestInFlight = true;
            RefreshControls();
            string path = SearchPath + UnityWebRequest.EscapeURL(code);
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            yield return request.SendWebRequest();
            StationResponse response = ParseResponse(request);
            requestInFlight = false;
            if (response != null && response.success && response.dynasty != null)
            {
                DynastyDto found = response.dynasty;
                searchResult.color = Ivory;
                searchResult.text = "<b>" + Escape(found.name) + "</b>\n<color=#F5AD2E>" + Escape(found.code) +
                    "</color>\nОснователь: " + Escape(string.IsNullOrWhiteSpace(found.founderName) ? "—" : found.founderName) +
                    "\nУчастников: " + found.memberCount;
            }
            else
            {
                searchResult.color = Red;
                searchResult.text = TranslateError(response?.error);
            }
            RefreshControls();
        }

        private void CopyCode()
        {
            string code = current?.dynasty?.code;
            if (string.IsNullOrWhiteSpace(code)) return;
            GUIUtility.systemCopyBuffer = code;
            SetNotice("КОД " + code + " СКОПИРОВАН", Green);
        }

        private void RenderState(bool replaceNotice = true)
        {
            if (current == null || !current.success)
            {
                stateText.text = "РЕЕСТР НЕДОСТУПЕН";
                dynastyCard.text = string.Empty;
                if (replaceNotice) SetNotice(TranslateError(current?.error), Red);
                RefreshControls();
                return;
            }

            bool hasDynasty = HasDynasty(current);
            if (hasDynasty)
            {
                DynastyDto dynasty = current.dynasty;
                selectedEmblem = DLWDynastyEmblemCatalog.Normalize(dynasty.emblem);
                if (emblemPreview != null) emblemPreview.Apply(selectedEmblem);
                stateText.text = "<color=#4DDF8C>ДИНАСТИЯ ЗАРЕГИСТРИРОВАНА</color>\n" +
                    "Постоянный код можно передавать другим игрокам для поиска.";
                dynastyCard.text = "<b>" + Escape(dynasty.name) + "</b>\n<color=#F5AD2E>" +
                    Escape(dynasty.code) + "</color>\nУчастников: " + dynasty.memberCount +
                    "   ·   Казна: " + dynasty.treasurySolars + " SOL";
                nameInput.gameObject.SetActive(false);
            }
            else if (current.hasRegistrationRight)
            {
                stateText.text = "<color=#4DDF8C>ПРАВО НА РЕГИСТРАЦИЮ ПОЛУЧЕНО</color>\n" +
                    "Выберите уникальное имя. Код будет создан сервером автоматически.";
                dynastyCard.text = "Стоимость регистрации: <b>0 SOL</b>";
                nameInput.gameObject.SetActive(true);
            }
            else
            {
                stateText.text = "Получите одноразовое право на регистрацию.\n" +
                    "Текущая стоимость: <b>0 SOL</b>.";
                dynastyCard.text = "После регистрации имя и код войдут в Имперский реестр.";
                nameInput.gameObject.SetActive(false);
            }
            acquireButton.gameObject.SetActive(!hasDynasty);
            registerButton.gameObject.SetActive(!hasDynasty);
            disbandButton.gameObject.SetActive(hasDynasty);
            copyButton.gameObject.SetActive(hasDynasty);
            bool showEmblem = hasDynasty || current.hasRegistrationRight;
            emblemButton.gameObject.SetActive(!hasDynasty && current.hasRegistrationRight);
            if (emblemPreview != null) emblemPreview.transform.parent.gameObject.SetActive(showEmblem);
            if (replaceNotice) SetNotice("ИМПЕРСКИЙ РЕЕСТР СИНХРОНИЗИРОВАН", Gold);
            RefreshControls();
        }

        private void RefreshControls()
        {
            bool loaded = current != null && current.success;
            bool hasDynasty = loaded && HasDynasty(current);
            acquireButton.interactable = loaded && !requestInFlight && !hasDynasty && !current.hasRegistrationRight;
            registerButton.interactable = loaded && !requestInFlight && !hasDynasty && current.canRegister;
            disbandButton.interactable = loaded && !requestInFlight && hasDynasty;
            if (confirmDisbandButton != null) confirmDisbandButton.interactable = !requestInFlight && hasDynasty;
            copyButton.interactable = loaded && !requestInFlight && hasDynasty;
            searchButton.interactable = !requestInFlight;
            if (emblemButton != null) emblemButton.interactable = loaded && !requestInFlight &&
                !hasDynasty && current.hasRegistrationRight;
            if (emblemEditor != null) emblemEditor.SetInteractable(!requestInFlight);
            if (nameInput != null) nameInput.interactable = !requestInFlight;
            if (codeInput != null) codeInput.interactable = !requestInFlight;
        }

        private StationResponse ParseResponse(UnityWebRequest request)
        {
            string json = request?.downloadHandler?.text;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    StationResponse response = JsonUtility.FromJson<StationResponse>(json);
                    if (JsonFieldIsNull(json, "dynasty")) response.dynasty = null;
                    else if (response.dynasty != null) response.hasDynasty = true;
                    return response;
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[DynastyLegacy] Dynasty Station response parse failed: " + exception.Message);
                }
            }
            return new StationResponse { success = false, error = request?.error ?? "dynasty-state-unavailable" };
        }

        private void SetNotice(string value, Color color)
        {
            if (notice == null) return;
            notice.color = color;
            notice.text = value ?? string.Empty;
        }

        private static string TranslateError(string error)
        {
            string value = String.IsNullOrWhiteSpace(error) ? "" : error.ToLowerInvariant();
            if (value.Contains("name-taken")) return "ЭТО НАЗВАНИЕ ДИНАСТИИ УЖЕ ЗАНЯТО";
            if (value.Contains("name-length")) return "НАЗВАНИЕ ДОЛЖНО СОДЕРЖАТЬ ОТ 3 ДО 32 СИМВОЛОВ";
            if (value.Contains("name-characters")) return "В НАЗВАНИИ ДОПУСТИМЫ БУКВЫ, ЦИФРЫ, ПРОБЕЛ, ДЕФИС И АПОСТРОФ";
            if (value.Contains("not-found")) return "ДИНАСТИЯ С ТАКИМ КОДОМ НЕ НАЙДЕНА";
            if (value.Contains("invalid-dynasty-code")) return "НЕВЕРНЫЙ ФОРМАТ КОДА ДИНАСТИИ";
            if (value.Contains("right-required")) return "СНАЧАЛА ПОЛУЧИТЕ ПРАВО НА РЕГИСТРАЦИЮ";
            if (value.Contains("not-enough-solars")) return "НЕДОСТАТОЧНО SOL ДЛЯ РЕГИСТРАЦИИ";
            if (value.Contains("too-far") || value.Contains("station-required")) return "ПОДЛЕТИТЕ БЛИЖЕ К СТАНЦИИ ДИНАСТИЙ";
            if (value.Contains("connection-stale")) return "СВЯЗЬ С ONLINE-МИРОМ УСТАРЕЛА. ПОДОЖДИТЕ СИНХРОНИЗАЦИЮ";
            if (value.Contains("registered-account")) return "РЕГИСТРАЦИЯ ДОСТУПНА ТОЛЬКО ПОСТОЯННОМУ АККАУНТУ";
            if (value.Contains("founder-required")) return "РАСФОРМИРОВАТЬ ДИНАСТИЮ МОЖЕТ ТОЛЬКО ОСНОВАТЕЛЬ";
            if (value.Contains("members-present")) return "СНАЧАЛА ИСКЛЮЧИТЕ ОСТАЛЬНЫХ УЧАСТНИКОВ ДИНАСТИИ";
            if (value.Contains("treasury-not-empty")) return "СНАЧАЛА ВЫВЕДИТЕ ВСЕ SOL ИЗ КАЗНЫ ДИНАСТИИ";
            if (value.Contains("disband-confirmation")) return "НЕ УДАЛОСЬ ПОДТВЕРДИТЬ КОД РАСФОРМИРОВАНИЯ";
            if (value.Contains("disband-unavailable")) return "РАСФОРМИРОВАНИЕ ВРЕМЕННО НЕДОСТУПНО";
            if (value.Contains("invalid-session")) return "СЕССИЯ ЗАВЕРШЕНА. ВОЙДИТЕ В ПРОФИЛЬ СНОВА";
            return string.IsNullOrWhiteSpace(error) ? "ИМПЕРСКИЙ РЕЕСТР ВРЕМЕННО НЕДОСТУПЕН" : error.ToUpperInvariant();
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private static bool HasDynasty(StationResponse response)
        {
            return response != null && response.hasDynasty && response.dynasty != null;
        }

        private static bool JsonFieldIsNull(string json, string field)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(field)) return false;
            int fieldIndex = json.IndexOf("\"" + field + "\"", StringComparison.Ordinal);
            if (fieldIndex < 0) return false;
            int colonIndex = json.IndexOf(':', fieldIndex + field.Length + 2);
            if (colonIndex < 0) return false;
            int valueIndex = colonIndex + 1;
            while (valueIndex < json.Length && char.IsWhiteSpace(json[valueIndex])) valueIndex++;
            return valueIndex + 4 <= json.Length &&
                   string.Compare(json, valueIndex, "null", 0, 4, StringComparison.OrdinalIgnoreCase) == 0;
        }

        private static TMP_InputField CreateInput(Transform parent, string name, string placeholderValue)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            root.transform.SetParent(parent, false);
            Image background = root.GetComponent<Image>();
            background.color = new Color(0.008f, 0.025f, 0.04f, 1f);
            Outline outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.75f);
            outline.effectDistance = new Vector2(1f, -1f);

            TMP_Text text = CreateText(root.transform, "Text", "", 19f, FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft, Ivory);
            Stretch(text.rectTransform, new Vector2(18f, 7f), new Vector2(-18f, -7f));
            TMP_Text placeholder = CreateText(root.transform, "Placeholder", placeholderValue, 19f,
                FontStyles.Italic, TextAlignmentOptions.MidlineLeft, new Color(0.65f, 0.72f, 0.75f, 0.8f));
            Stretch(placeholder.rectTransform, new Vector2(18f, 7f), new Vector2(-18f, -7f));
            TMP_InputField input = root.GetComponent<TMP_InputField>();
            input.textComponent = text;
            input.placeholder = placeholder;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.targetGraphic = background;
            return input;
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(2f, -2f);
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.overflowMode = TextOverflowModes.Ellipsis;
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color accent)
        {
            Image image = CreatePanel(parent, name, new Color(0.035f, 0.1f, 0.13f, 1f), accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 17f, FontStyles.Bold,
                TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            DLWPhoneHudStyle.LegacyButton(button); return button;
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
