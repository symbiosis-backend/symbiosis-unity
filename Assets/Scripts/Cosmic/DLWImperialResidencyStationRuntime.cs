using System;
using System.Collections;
using System.Collections.Generic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWImperialResidencyStationRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 900f;
        private const string StatePath = "/imperial/residency";
        private const string RegisterPath = "/imperial/residency/register";

        private static readonly Color Ink = new Color(0.025f, 0.045f, 0.065f, 1f);
        private static readonly Color Panel = new Color(0.045f, 0.075f, 0.095f, 0.96f);
        private static readonly Color Gold = new Color(0.82f, 0.72f, 0.49f, 1f);
        private static readonly Color Cyan = new Color(0.56f, 0.79f, 0.84f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.56f, 0.83f, 0.71f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);

        [Serializable]
        private sealed class RegisterRequest
        {
            public string token;
            public string connectionId;
            public string transactionId;
        }

        [Serializable]
        private sealed class RightsDto
        {
            public bool publicSectorAccess;
            public bool residentialHiveAccess;
            public string residentialZoneId;
            public int residentialCellSlots;
            public bool residentialCellAssigned;
            public int freeCapitalShipStorageSlots;
            public bool citizenContractAccess;
            public bool restrictedBeltAccess;
            public bool imperialTeleportAccess;
        }

        [Serializable]
        private sealed class WalletDto
        {
            public long solars;
            public long revision;
        }

        [Serializable]
        private sealed class ResidencyResponse
        {
            public bool success;
            public string error;
            public string status;
            public string displayStatus;
            public bool canRegister;
            public int registrationPriceSolars;
            public RightsDto rights;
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
        private RectTransform phoneFrame;
        private Vector2 lastSafeSize;
        private static Sprite windowSurface;
        private static Sprite cardSurface;
        private TMP_Text statusText;
        private TMP_Text rightsText;
        private TMP_Text walletText;
        private TMP_Text notice;
        private Button registerButton;
        private ResidencyResponse current;
        private bool requestInFlight;
        private UnityWebRequest activeRequest;
        private int requestGeneration;
        private const int RequestTimeoutSeconds = 10;
        private sealed class ReadingScroll
        {
            internal ScrollRect scroll;
            internal float resumeAt;
            internal bool held;
            internal bool atEnd;
        }
        private readonly List<ReadingScroll> readingScrolls = new List<ReadingScroll>();

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            if (stationRoot == null || worldRoot == null || safeAreaRoot == null) return;
            DLWImperialResidencyStationRuntime runtime =
                stationRoot.gameObject.AddComponent<DLWImperialResidencyStationRuntime>();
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
            FitPhoneFrame();
            UpdateReadingScrolls();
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
            Button button = CreateButton(safeArea, "OpenImperialRegistry",
                "Палата гражданства · Имперский реестр", OpenWindow, Gold);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(600f, 72f);
            button.GetComponentInChildren<TMP_Text>().fontSize = 28f;
            proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, station, "ПАЛАТА ГРАЖДАНСТВА · ИМПЕРСКИЙ РЕЕСТР",
                "Регистрация и подтверждение имперского статуса персонажа.");
            proximityButton.SetActive(false);
        }

        private void BuildWindow()
        {
            phoneFrame = new GameObject("RegistryPhoneLayout", typeof(RectTransform)).GetComponent<RectTransform>();
            phoneFrame.SetParent(safeArea, false);
            phoneFrame.anchorMin = phoneFrame.anchorMax = new Vector2(0.5f, 0.5f);
            FitPhoneFrame();
            Image background = CreatePanel(phoneFrame, "ImperialResidencyWindow", Ink, new Color(.38f, .49f, .56f, .7f));
            DLWGameplayModalGuard.Attach(background.gameObject);
            Stretch(background.rectTransform, new Vector2(10f, 10f), new Vector2(-10f, -10f));
            // Opaque rounded backing blocks the HUD even where the painted glass has alpha.
            Image glass = CreatePanel(background.rectTransform, "GlassSurface", Color.white, Color.clear);
            Stretch(glass.rectTransform);
            ApplySurface(glass, true);
            glass.raycastTarget = false;
            window = background.gameObject;
            TMP_Text title = CreateText(background.rectTransform, "Title", "Имперский реестр личности",
                21f, FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Top(title.rectTransform, 20f, 150f, 12f, 30f);
            TMP_Text subtitle = CreateText(background.rectTransform, "Subtitle",
                "Палата гражданства  ·  " + DynastyOrbitCatalog.MainGateDisplayName, 14f,
                FontStyles.Normal, TextAlignmentOptions.Left, Gold);
            Top(subtitle.rectTransform, 20f, 150f, 43f, 22f);
            Button close = CreateButton(background.rectTransform, "Close", "Закрыть ×", CloseWindow, Ivory);
            RectTransform closeRect = close.image.rectTransform;
            closeRect.anchorMin = closeRect.anchorMax = Vector2.one;
            closeRect.pivot = Vector2.one;
            closeRect.anchoredPosition = new Vector2(-14f, -14f);
            closeRect.sizeDelta = new Vector2(132f, 44f);
            TMP_Text closeLabel = close.GetComponentInChildren<TMP_Text>();
            closeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            closeLabel.enableAutoSizing = true;
            closeLabel.fontSizeMin = 15f;
            closeLabel.fontSizeMax = 17f;

            Image identity = CreatePanel(background.rectTransform, "Identity", Panel, new Color(.55f, .49f, .35f, .5f));
            ApplySurface(identity, false);
            Anchor(identity.rectTransform, new Vector2(0f, 0f), new Vector2(.5f, 1f));
            identity.rectTransform.offsetMin = new Vector2(14f, 50f);
            identity.rectTransform.offsetMax = new Vector2(-6f, -78f);
            TMP_Text identityTitle = CreateText(identity.rectTransform, "Title", "Статус в империи", 16f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Top(identityTitle.rectTransform, 42f, 12f, 10f, 26f);
            AddIcon(identity.rectTransform, "profile", Gold, 12f, 12f);
            statusText = CreateText(identity.rectTransform, "Status", "Синхронизация…", 19f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Top(statusText.rectTransform, 14f, 14f, 40f, 48f);
            RectTransform explanationBody = ScrollBody(identity.rectTransform, "ExplanationScroll", 94f, 88f, 124f);
            TMP_Text explanation = CreateText(explanationBody, "Explanation",
                "Неучтённый — личность ещё не внесена в гражданский реестр.\n\n" +
                "Резидент — первый официальный статус на пути к гражданству империи.",
                15f, FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Stretch(explanation.rectTransform);
            walletText = CreateText(identity.rectTransform, "Wallet", "Баланс: —", 16f,
                FontStyles.Normal, TextAlignmentOptions.Left, Cyan);
            Anchor(walletText.rectTransform, Vector2.zero, Vector2.right);
            walletText.rectTransform.offsetMin = new Vector2(14f, 62f);
            walletText.rectTransform.offsetMax = new Vector2(-14f, 86f);
            registerButton = CreateButton(identity.rectTransform, "Register", "Получить статус · 1 SOL", HandlePrimaryAction, Green);
            Anchor(registerButton.image.rectTransform, Vector2.zero, Vector2.right);
            registerButton.image.rectTransform.offsetMin = new Vector2(10f, 10f);
            registerButton.image.rectTransform.offsetMax = new Vector2(-10f, 56f);

            Image rights = CreatePanel(background.rectTransform, "Rights", Panel, new Color(.34f, .5f, .57f, .5f));
            ApplySurface(rights, false);
            Anchor(rights.rectTransform, new Vector2(.5f, 0f), Vector2.one);
            rights.rectTransform.offsetMin = new Vector2(6f, 50f);
            rights.rectTransform.offsetMax = new Vector2(-14f, -78f);
            TMP_Text rightsTitle = CreateText(rights.rectTransform, "Title", "Права резидента", 16f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Top(rightsTitle.rectTransform, 42f, 12f, 10f, 26f);
            AddIcon(rights.rectTransform, "shield", Cyan, 12f, 12f);
            RectTransform rightsBody = ScrollBody(rights.rectTransform, "RightsScroll", 44f, 12f, 306f);
            rightsText = CreateText(rightsBody, "RightsList", "Получение сведений о правах…",
                16f, FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Top(rightsText.rectTransform, 0f, 0f, 0f, 174f);
            Image limits = CreatePanel(rightsBody, "Restrictions", new Color(.075f, .09f, .105f, 1f), new Color(.5f, .46f, .35f, .3f));
            ApplySurface(limits, false);
            Top(limits.rectTransform, 0f, 0f, 178f, 128f);
            TMP_Text future = CreateText(limits.rectTransform, "Future",
                "Ограничения\nОранжевый пояс и имперские телепорты закрыты.\n\nГражданство: заявление в секторе 12.", 14f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Gold);
            Stretch(future.rectTransform, new Vector2(10f, 8f), new Vector2(-10f, -8f));
            notice = CreateText(background.rectTransform, "Notice", "", 14f, FontStyles.Normal,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, Vector2.zero, Vector2.right);
            notice.rectTransform.offsetMin = new Vector2(20f, 6f);
            notice.rectTransform.offsetMax = new Vector2(-20f, 44f);
            window.SetActive(false);
        }

        private static void ApplySurface(Image image, bool modal)
        {
            Sprite sprite = modal ? windowSurface : cardSurface;
            if (sprite == null)
            {
                Sprite source = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Panels/" +
                    (modal ? "dlw_registry_window_v1" : "dlw_registry_card_v1"));
                if (source == null) return;
                Texture2D texture = source.texture;
                // Trim transparent generator padding in UVs, preserving the original PNG and alpha.
                Rect crop = modal ? new Rect(12f, 20f, 1646f, 905f) : new Rect(12f, 108f, 1424f, 930f);
                float sx = texture.width / (modal ? 1672f : 1448f);
                float sy = texture.height / (modal ? 941f : 1086f);
                crop = new Rect(crop.x * sx, crop.y * sy, crop.width * sx, crop.height * sy);
                sprite = Sprite.Create(texture, crop, new Vector2(.5f, .5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(100f * sx, 100f * sy, 100f * sx, 100f * sy));
                sprite.hideFlags = HideFlags.HideAndDontSave;
                if (modal) windowSurface = sprite; else cardSurface = sprite;
            }
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = 6f * sprite.texture.width / (modal ? 1672f : 1448f);
            Outline outline = image.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
        }

        private void FitPhoneFrame()
        {
            if (phoneFrame == null || safeArea == null) return;
            Vector2 size = safeArea.rect.size;
            if (size == lastSafeSize || size.y <= 0f) return;
            lastSafeSize = size;
            float scale = size.y / 390f;
            phoneFrame.localScale = Vector3.one * scale;
            phoneFrame.sizeDelta = size / scale;
        }

        private static void Top(RectTransform rect, float left, float right, float top, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void AddIcon(RectTransform parent, string key, Color color, float left, float top)
        {
            Image icon = DLWPhoneHudStyle.Icon(parent, key, color, 22f, left);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 1f);
            icon.rectTransform.pivot = new Vector2(0f, 1f);
            icon.rectTransform.anchoredPosition = new Vector2(left, -top);
        }

        private RectTransform ScrollBody(RectTransform parent, string name, float top, float bottom, float height)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            root.transform.SetParent(parent, false);
            RectTransform viewport = (RectTransform)root.transform;
            Stretch(viewport, new Vector2(14f, bottom), new Vector2(-14f, -top));
            root.GetComponent<Image>().color = Color.clear;
            RectTransform content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            Top(content, 0f, 0f, 0f, height);
            ScrollRect scroll = root.GetComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            ReadingScroll reading = new ReadingScroll { scroll = scroll };
            readingScrolls.Add(reading);
            EventTrigger touch = root.AddComponent<EventTrigger>();
            AddReadingEvent(touch, EventTriggerType.PointerDown, () => reading.held = true);
            AddReadingEvent(touch, EventTriggerType.PointerUp, () =>
            {
                reading.held = false;
                reading.resumeAt = Time.unscaledTime + 5f;
            });
            AddReadingEvent(touch, EventTriggerType.BeginDrag, () => reading.held = true);
            AddReadingEvent(touch, EventTriggerType.EndDrag, () =>
            {
                reading.held = false;
                reading.resumeAt = Time.unscaledTime + 5f;
            });
            AddReadingEvent(touch, EventTriggerType.Scroll, () => reading.resumeAt = Time.unscaledTime + 5f);
            return content;
        }

        private static void AddReadingEvent(EventTrigger trigger, EventTriggerType type, Action action)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        private void UpdateReadingScrolls()
        {
            if (window == null || !window.activeInHierarchy) return;
            foreach (ReadingScroll reading in readingScrolls)
            {
                ScrollRect scroll = reading.scroll;
                if (reading.held || Time.unscaledTime < reading.resumeAt) continue;
                float overflow = scroll.content.rect.height - scroll.viewport.rect.height;
                if (overflow <= 1f) continue;
                scroll.StopMovement();
                if (reading.atEnd)
                {
                    scroll.verticalNormalizedPosition = 1f;
                    reading.atEnd = false;
                    reading.resumeAt = Time.unscaledTime + 3f;
                    continue;
                }
                // Logical phone pixels per second; independent of resolution and time scale.
                scroll.verticalNormalizedPosition = Mathf.Max(0f,
                    scroll.verticalNormalizedPosition - 7f * Time.unscaledDeltaTime / overflow);
                if (scroll.verticalNormalizedPosition <= .001f)
                {
                    reading.atEnd = true;
                    reading.resumeAt = Time.unscaledTime + 4f;
                }
            }
        }

        private void OpenWindow()
        {
            if (DLWOnlineWorldRuntime.IsObservingContract) return;
            if (requestInFlight || capsule == null) return;
            RectTransform player = capsule.transform as RectTransform;
            if (player == null || (player.anchoredPosition - station.anchoredPosition).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true);
            Canvas.ForceUpdateCanvases();
            foreach (ReadingScroll reading in readingScrolls)
            {
                reading.scroll.StopMovement();
                reading.scroll.verticalNormalizedPosition = 1f;
                reading.held = reading.atEnd = false;
                reading.resumeAt = Time.unscaledTime + 3f;
            }
            phoneFrame.SetAsLastSibling();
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

        private void Register()
        {
            if (requestInFlight || !DLWOnlineWorldRuntime.CanUseServerWorld ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentConnectionId))
            {
                SetNotice("НУЖНО АКТИВНОЕ СОЕДИНЕНИЕ С ONLINE-МИРОМ", Red);
                return;
            }
            RegisterRequest payload = new RegisterRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N")
            };
            StartCoroutine(SendRegistration(payload));
        }

        private void HandlePrimaryAction()
        {
            if (requestInFlight)
                return;

            if (current == null || !current.success)
            {
                StartCoroutine(LoadState(true));
                return;
            }

            if (current.canRegister)
                Register();
        }

        private IEnumerator LoadState(bool showProgress)
        {
            if (showProgress) SetNotice("СИНХРОНИЗАЦИЯ С ИМПЕРСКИМ РЕЕСТРОМ...", Gold);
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

        private IEnumerator SendRegistration(RegisterRequest payload)
        {
            SetNotice("ВНЕСЕНИЕ ЛИЧНОСТИ В ИМПЕРСКИЙ РЕЕСТР...", Gold);
            byte[] body = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, RegisterPath), "POST");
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
                ApplyAccess(current);
                SetNotice("СТАТУС ПРИСВОЕН · ПРАВА РЕЗИДЕНТА АКТИВИРОВАНЫ", Green);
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

        private void ApplyAccess(ResidencyResponse response)
        {
            bool citizen = response != null && response.status == "citizen";
            bool resident = response != null && (response.status == "resident" || citizen);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.CitizenKey, citizen ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.TemporaryPermitKey, resident && !citizen ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ImperialAffiliationKey, resident ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ResidentKey, resident && !citizen ? 1 : 0);
            PlayerPrefs.SetInt(DLWTransitAccessProfileProvider.ObjectStatusKey,
                citizen ? (int)DLWTransitObjectStatus.Citizen :
                resident ? (int)DLWTransitObjectStatus.TemporaryVisitor : (int)DLWTransitObjectStatus.Unknown);
            PlayerPrefs.Save();
        }

        private void Render(bool clearNotice = true)
        {
            bool ok = current != null && current.success;
            bool citizen = ok && current.status == "citizen";
            bool resident = ok && (current.status == "resident" || citizen);
            statusText.text = ok ? SentenceCase(current.displayStatus) : "Статус недоступен";
            statusText.color = citizen ? Cyan : resident ? Green : (ok ? Gold : Red);
            walletText.text = ok && current.wallet != null ? "Баланс: " + current.wallet.solars + " SOL" : "Баланс: —";
            string mark = resident ? "Да" : "Нет";
            rightsText.text = mark + " · Публичные секторы\n\n" +
                mark + " · Жилая сота — сектор 12\n\n" +
                mark + " · 1 место для корабля\nКосмопорт — сектор 20";
            rightsText.color = resident ? Green : Ivory;
            if (clearNotice) SetNotice(ok ? (citizen ? "ГРАЖДАНСТВО ПОДТВЕРЖДЕНО ИМПЕРСКИМ РЕЕСТРОМ" :
                resident ? "ЗАПИСЬ В РЕЕСТРЕ ПОДТВЕРЖДЕНА" :
                "ДЛЯ РЕГИСТРАЦИИ ТРЕБУЕТСЯ 1 SOL") : ErrorMessage(current != null ? current.error : ""),
                ok ? (resident ? Green : Gold) : Red);
            RefreshControls();
        }

        private void RefreshControls()
        {
            if (registerButton == null) return;
            bool stateAvailable = current != null && current.success;
            bool citizen = stateAvailable && current.status == "citizen";
            bool resident = stateAvailable && (current.status == "resident" || citizen);
            bool canRegister = stateAvailable && current.canRegister;
            bool canRetry = current == null || !current.success;
            registerButton.interactable = !requestInFlight && (canRegister || canRetry);
            TMP_Text label = registerButton.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = requestInFlight
                    ? "Синхронизация…"
                    : canRetry
                        ? "Повторить запрос"
                        : citizen
                            ? "Гражданин империи"
                        : resident
                            ? "Статус уже получен"
                            : "Получить статус · 1 SOL";
            }
        }

        private ResidencyResponse ParseResponse(UnityWebRequest request)
        {
            string json = request.downloadHandler != null ? request.downloadHandler.text : "";
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { return JsonUtility.FromJson<ResidencyResponse>(json); }
                catch (Exception exception) { Debug.LogWarning("[DynastyLegacy] Residency response parse failed: " + exception.Message); }
            }
            return new ResidencyResponse { success = false, error = request.error ?? "imperial-residency-unavailable" };
        }

        private static string ErrorMessage(string error)
        {
            switch (error)
            {
                case "not-enough-sol": return "НЕДОСТАТОЧНО SOL ДЛЯ РЕГИСТРАЦИИ";
                case "registration-station-required": return "РЕГИСТРАЦИЯ ДОСТУПНА ТОЛЬКО У ПАЛАТЫ ГРАЖДАНСТВА";
                case "registration-station-too-far": return "ПОДЛЕТИТЕ БЛИЖЕ К ТЕРМИНАЛУ ПАЛАТЫ";
                case "invalid-session": return "СЕССИЯ ИГРОКА НЕ ПОДТВЕРЖДЕНА";
                default: return "ИМПЕРСКИЙ РЕЕСТР ВРЕМЕННО НЕДОСТУПЕН";
            }
        }

        private static string SentenceCase(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            return (char.ToUpperInvariant(value[0]) + value.Substring(1).ToLowerInvariant()).Replace(" sol", " SOL");
        }

        private void SetNotice(string value, Color color)
        {
            if (notice == null) return;
            notice.text = SentenceCase(value);
            notice.color = color;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            DLWPhoneHudStyle.Round(image, 14f, border);
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            text.color = color;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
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
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            DLWPhoneHudStyle.ApplyGlass(image);
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(.74f, .83f, .88f, 1f);
            colors.disabledColor = new Color(.65f, .7f, .74f, 1f);
            button.colors = colors;
            text.color = accent;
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
