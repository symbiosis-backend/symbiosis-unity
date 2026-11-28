using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWImperialUnityChamberRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 800f;
        private const string StatePath = "/imperial/unity-share";
        private const string ClaimPath = "/imperial/unity-share/claim";

        private static readonly Color Ink = new Color(0.008f, 0.018f, 0.03f, 0.995f);
        private static readonly Color Panel = new Color(0.025f, 0.055f, 0.075f, 0.98f);
        private static readonly Color Gold = new Color(1f, 0.69f, 0.18f, 1f);
        private static readonly Color Cyan = new Color(0.22f, 0.82f, 0.96f, 1f);
        private static readonly Color Ivory = new Color(0.94f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.3f, 0.88f, 0.55f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.27f, 1f);

        [Serializable]
        private sealed class ClaimRequest
        {
            public string token;
            public string connectionId;
            public string operationId;
        }

        [Serializable]
        private sealed class DutyWeightsDto
        {
            public int delivery;
            public int mining;
            public int patrol;
        }

        [Serializable]
        private sealed class UnityShareResponse
        {
            public bool success;
            public string error;
            public string systemName;
            public string stationName;
            public string unitName;
            public string status;
            public bool isCitizen;
            public long balance;
            public int characterCount;
            public int requiredDutyPoints;
            public int earnedDutyPoints;
            public int claimUnits;
            public bool dutyMet;
            public bool timeReady;
            public bool canClaim;
            public string lastClaimedAt;
            public long nextClaimUnix;
            public int secondsUntilClaim;
            public bool dutyCanBeCompletedBySingleCharacter;
            public DutyWeightsDto dutyWeights;
            public bool claimed;
            public bool duplicate;
            public int grantedUnits;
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
        private TMP_Text balanceText;
        private TMP_Text lineageText;
        private TMP_Text dutyText;
        private TMP_Text timerText;
        private TMP_Text notice;
        private Button claimButton;
        private UnityShareResponse current;
        private bool requestInFlight;
        private UnityWebRequest activeRequest;
        private int requestGeneration;
        private float nextTimerRefresh;
        private const int RequestTimeoutSeconds = 10;

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot,
            RectTransform safeAreaRoot)
        {
            if (stationRoot == null || worldRoot == null || safeAreaRoot == null) return;
            DLWImperialUnityChamberRuntime runtime =
                stationRoot.gameObject.AddComponent<DLWImperialUnityChamberRuntime>();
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
            if (window.activeSelf && Time.unscaledTime >= nextTimerRefresh)
            {
                nextTimerRefresh = Time.unscaledTime + 1f;
                RenderTimer();
                RefreshControls();
            }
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
            Button button = CreateButton(safeArea, "OpenImperialUnityChamber",
                "ПАЛАТА ЕДИНСТВА · ПОЛУЧИТЬ ДОЛЮ", OpenWindow, Gold);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(560f, 72f);
            proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, station, GameLocalization.Text("dlw.sector12.unity.title"),
                GameLocalization.Text("dlw.sector12.unity.description"));
            proximityButton.SetActive(false);
        }

        private void BuildWindow()
        {
            Image background = CreatePanel(safeArea, "ImperialUnityChamberWindow", Ink, Gold);
            Anchor(background.rectTransform, new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.965f));
            window = background.gameObject;
            DLWGameplayModalGuard.Attach(window);

            TMP_Text title = CreateText(background.rectTransform, "Title", "ПАЛАТА ЕДИНСТВА", 32f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(0.035f, 0.875f), new Vector2(0.66f, 0.96f));
            TMP_Text subtitle = CreateText(background.rectTransform, "Subtitle",
                "ДОЛЯ ЕДИНСТВА · ИМПЕРСКОЕ ОБЕСПЕЧЕНИЕ ГРАЖДАНСКИХ РОДОВ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(subtitle.rectTransform, new Vector2(0.035f, 0.815f), new Vector2(0.74f, 0.885f));
            Button close = CreateButton(background.rectTransform, "Close", "ЗАКРЫТЬ  ×", CloseWindow, Red);
            Anchor(close.image.rectTransform, new Vector2(0.79f, 0.85f), new Vector2(0.965f, 0.98f));

            Image account = CreatePanel(background.rectTransform, "LineageShare", Panel, Gold);
            Anchor(account.rectTransform, new Vector2(0.035f, 0.24f), new Vector2(0.47f, 0.78f));
            TMP_Text accountTitle = CreateText(account.rectTransform, "Title", "ДОЛЯ РОДА", 21f,
                FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(accountTitle.rectTransform, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.94f));
            balanceText = CreateText(account.rectTransform, "Balance", "—", 38f,
                FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            Anchor(balanceText.rectTransform, new Vector2(0.06f, 0.57f), new Vector2(0.94f, 0.81f));
            lineageText = CreateText(account.rectTransform, "Lineage", "СИНХРОНИЗАЦИЯ...", 17f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(lineageText.rectTransform, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.54f));

            Image duty = CreatePanel(background.rectTransform, "CivicDuty", Panel, Cyan);
            Anchor(duty.rectTransform, new Vector2(0.5f, 0.24f), new Vector2(0.965f, 0.78f));
            TMP_Text dutyTitle = CreateText(duty.rectTransform, "Title", "ГРАЖДАНСКИЙ ДОЛГ РОДА", 21f,
                FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(dutyTitle.rectTransform, new Vector2(0.055f, 0.82f), new Vector2(0.945f, 0.94f));
            dutyText = CreateText(duty.rectTransform, "Progress", "СИНХРОНИЗАЦИЯ...", 20f,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(dutyText.rectTransform, new Vector2(0.055f, 0.32f), new Vector2(0.945f, 0.8f));
            timerText = CreateText(duty.rectTransform, "Timer", "", 17f,
                FontStyles.Bold, TextAlignmentOptions.TopLeft, Gold);
            Anchor(timerText.rectTransform, new Vector2(0.055f, 0.07f), new Vector2(0.945f, 0.31f));

            claimButton = CreateButton(background.rectTransform, "ClaimUnityShare",
                "ПОЛУЧИТЬ ДОЛЮ ЕДИНСТВА", HandlePrimaryAction, Green);
            Anchor(claimButton.image.rectTransform, new Vector2(0.27f, 0.10f), new Vector2(0.73f, 0.23f));
            notice = CreateText(background.rectTransform, "Notice", "", 15f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, new Vector2(0.045f, 0.025f), new Vector2(0.955f, 0.1f));
            DLWPhoneHudStyle.ReadingText(lineageText);
            DLWPhoneHudStyle.ReadingText(dutyText);
            window.SetActive(false);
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
            window.transform.SetAsLastSibling();
            proximityButton.SetActive(false);
            StartCoroutine(LoadState(true));
        }

        private void CloseWindow()
        {
            CancelActiveRequest();
            DLWPhoneHudStyle.ReadingText(lineageText);
            DLWPhoneHudStyle.ReadingText(dutyText);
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
            if (!current.canClaim) return;
            if (!DLWOnlineWorldRuntime.CanUseServerWorld ||
                string.IsNullOrWhiteSpace(DLWOnlineWorldRuntime.CurrentConnectionId))
            {
                SetNotice("НУЖНО АКТИВНОЕ СОЕДИНЕНИЕ С ONLINE-МИРОМ", Red);
                return;
            }
            ClaimRequest payload = new ClaimRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                operationId = Guid.NewGuid().ToString("N")
            };
            StartCoroutine(SendClaim(payload));
        }

        private IEnumerator LoadState(bool showProgress)
        {
            if (showProgress) SetNotice("СИНХРОНИЗАЦИЯ РЕЕСТРА ЕДИНСТВА...", Gold);
            using UnityWebRequest request = UnityWebRequest.Get(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, StatePath));
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            int generation = BeginRequest(request);
            RefreshControls();
            yield return request.SendWebRequest();
            if (!CompleteRequest(request, generation)) yield break;
            current = ParseResponse(request);
            if (showProgress) Render(); else RefreshControls();
        }

        private IEnumerator SendClaim(ClaimRequest payload)
        {
            SetNotice("ПАЛАТА ПОДТВЕРЖДАЕТ ИСПОЛНЕНИЕ ДОЛГА...", Gold);
            byte[] body = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ClaimPath), "POST");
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
                SetNotice("ДОЛЯ ПОЛУЧЕНА · +" + current.grantedUnits + " МЕР ЕДИНСТВА", Green);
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

        private void Render(bool clearNotice = true)
        {
            bool ok = current != null && current.success;
            if (!ok)
            {
                balanceText.text = "—";
                lineageText.text = "ИМПЕРСКИЙ РЕЕСТР НЕДОСТУПЕН";
                dutyText.text = "—";
                timerText.text = "";
                if (clearNotice) SetNotice(ErrorMessage(current != null ? current.error : ""), Red);
                RefreshControls();
                return;
            }
            balanceText.text = current.balance + " МЕР";
            lineageText.text = "ПЕРСОНАЖЕЙ В РОДЕ: " + current.characterCount + "\n\n" +
                "СЛЕДУЮЩАЯ ДОЛЯ: " + current.claimUnits + " МЕР\n\n" +
                "ДОЛЯ ПРИНАДЛЕЖИТ РОДУ, А НЕ ОТДЕЛЬНОМУ ПЕРСОНАЖУ.";
            dutyText.text = (current.dutyMet ? "✓ " : "○ ") + "ИСПОЛНЕНО: " +
                current.earnedDutyPoints + "/" + current.requiredDutyPoints + "\n\n" +
                "ДОСТАВКА: 1 ОЧКО ЗА РЕЙС\n" +
                "ДОБЫЧА: 1 ОЧКО ЗА ВЫПЛАТУ\n" +
                "ПАТРУЛЬ: 2 ОЧКА ЗА ЦИКЛ";
            dutyText.color = current.dutyMet ? Green : Ivory;
            RenderTimer();
            if (clearNotice)
                SetNotice(!current.isCitizen ? "ДОЛЯ ДОСТУПНА ТОЛЬКО ГРАЖДАНСКИМ РОДАМ" :
                    current.canClaim ? "ДОЛГ ИСПОЛНЕН · ДОЛЯ ГОТОВА К ВЫДАЧЕ" :
                    !current.dutyMet ? "ДОЛГ МОЖЕТ ПОЛНОСТЬЮ ИСПОЛНИТЬ ЛЮБОЙ ПЕРСОНАЖ РОДА" :
                    "СЛЕДУЮЩАЯ ВЫДАЧА ЕЩЁ НЕ НАСТУПИЛА",
                    current.canClaim ? Green : Gold);
            RefreshControls();
        }

        private void RenderTimer()
        {
            if (timerText == null || current == null || !current.success) return;
            long remaining = current.nextClaimUnix > 0
                ? Math.Max(0L, current.nextClaimUnix - DateTimeOffset.UtcNow.ToUnixTimeSeconds()) : 0L;
            bool ready = remaining == 0L;
            current.timeReady = ready;
            current.secondsUntilClaim = (int)Math.Min(int.MaxValue, remaining);
            current.canClaim = current.isCitizen && current.dutyMet && ready;
            timerText.text = ready ? "ВЫДАЧА ПО ВРЕМЕНИ ДОСТУПНА" :
                "ДО СЛЕДУЮЩЕЙ ВЫДАЧИ: " + FormatDuration(remaining);
            timerText.color = ready ? Green : Gold;
        }

        private void RefreshControls()
        {
            if (claimButton == null) return;
            bool retry = current == null || !current.success;
            claimButton.interactable = !requestInFlight && (retry || current.canClaim);
            TMP_Text label = claimButton.GetComponentInChildren<TMP_Text>();
            if (label == null) return;
            label.text = requestInFlight ? "СИНХРОНИЗАЦИЯ..." : retry ? "ПОВТОРИТЬ СИНХРОНИЗАЦИЮ" :
                !current.isCitizen ? "ТРЕБУЕТСЯ ГРАЖДАНСТВО ИМПЕРИИ" :
                !current.dutyMet ? "ГРАЖДАНСКИЙ ДОЛГ ЕЩЁ НЕ ИСПОЛНЕН" :
                !current.timeReady ? "ОЖИДАЕТСЯ СЛЕДУЮЩАЯ ВЫДАЧА" :
                "ПОЛУЧИТЬ ДОЛЮ ЕДИНСТВА · " + current.claimUnits + " МЕР";
        }

        private UnityShareResponse ParseResponse(UnityWebRequest request)
        {
            string json = request.downloadHandler != null ? request.downloadHandler.text : "";
            if (!string.IsNullOrWhiteSpace(json))
            {
                try { return JsonUtility.FromJson<UnityShareResponse>(json); }
                catch (Exception exception)
                {
                    Debug.LogWarning("[DynastyLegacy] Unity Share response parse failed: " + exception.Message);
                }
            }
            return new UnityShareResponse { success = false,
                error = request.error ?? "unity-share-unavailable" };
        }

        private static string ErrorMessage(string error)
        {
            switch (error)
            {
                case "citizen-status-required": return "ДОЛЯ ДОСТУПНА ТОЛЬКО ГРАЖДАНАМ ИМПЕРИИ";
                case "unity-share-duty-required": return "СНАЧАЛА ИСПОЛНИТЕ ГРАЖДАНСКИЙ ДОЛГ РОДА";
                case "unity-share-cooldown-active": return "НОВАЯ ДОЛЯ ВЫДАЁТСЯ ОДИН РАЗ В 24 ЧАСА";
                case "unity-chamber-required": return "ДОЛЮ МОЖНО ПОЛУЧИТЬ ТОЛЬКО В ПАЛАТЕ ЕДИНСТВА";
                case "unity-chamber-too-far": return "ПОДЛЕТИТЕ БЛИЖЕ К ПАЛАТЕ ЕДИНСТВА";
                case "invalid-session": return "СЕССИЯ ИГРОКА НЕ ПОДТВЕРЖДЕНА";
                default: return "РЕЕСТР ДОЛИ ЕДИНСТВА ВРЕМЕННО НЕДОСТУПЕН";
            }
        }

        private static string FormatDuration(long seconds)
        {
            long safe = Math.Max(0L, seconds);
            return (safe / 3600L).ToString("00") + ":" +
                ((safe % 3600L) / 60L).ToString("00") + ":" + (safe % 60L).ToString("00");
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
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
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
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label,
            UnityEngine.Events.UnityAction action, Color accent)
        {
            Image image = CreatePanel(parent, name, new Color(0.035f, 0.1f, 0.13f, 1f), accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 16f, FontStyles.Bold,
                TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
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
