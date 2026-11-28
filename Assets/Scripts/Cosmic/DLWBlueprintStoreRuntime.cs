using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWBlueprintStoreRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 760f;
        private const int OutpostPrice = 0;
        private const string OutpostResourcePath = "DynastyLegacy/dlw_player_outpost_v3";
        private RectTransform center;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private DLWSalvageInventoryState inventory;
        private GameObject prompt;
        private GameObject window;
        private TMP_Text balanceText;
        private TMP_Text noticeText;
        private Button buyButton;
        private bool purchasePending;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;

        private IEnumerator Start()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                GameObject centerObject = GameObject.Find("ImperialBlueprintEngineeringCenter");
                center = centerObject != null ? centerObject.transform as RectTransform : null;
                capsule = FindAnyObjectByType<DLWPlayerCapsuleController>();
                capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
                safeArea = FindSafeArea();
                if (center != null && capsuleRect != null && safeArea != null)
                    break;
                yield return null;
            }
            if (center == null || capsuleRect == null || safeArea == null)
                yield break;
            inventory = DLWSalvageInventoryState.Load();
            DLWOnlineCapsuleCargoRuntime.Bind(inventory);
            RectTransform worldRoot = capsuleRect.parent as RectTransform;
            zoom = worldRoot != null ? worldRoot.GetComponent<DLWOrbitalZoomController>() : null;
            transit = worldRoot != null ? worldRoot.GetComponent<DLWOrbitalTransitSystem>() : null;
            BuildPrompt();
            BuildWindow();
            DLWImperialCurrencyService.CurrencyChanged += RefreshBalance;
        }

        private void Update()
        {
            if (prompt == null || window == null || capsuleRect == null || center == null)
                return;
            prompt.SetActive(!window.activeSelf &&
                Vector2.Distance(capsuleRect.anchoredPosition, center.anchoredPosition) <= InteractionDistance);
        }

        private void BuildPrompt()
        {
            Image panel = CreatePanel(safeArea, "BlueprintCenterInteraction", new Color(0.01f, 0.045f, 0.055f, 0.97f),
                new Color(0.2f, 0.86f, 1f, 0.9f));
            prompt = panel.gameObject;
            SetAnchors(panel.rectTransform, new Vector2(0.32f, 0.23f), new Vector2(0.68f, 0.35f));
            TMP_Text title = CreateText(panel.rectTransform, "Title", "ИМПЕРСКИЙ ЦЕНТР ЧЕРТЕЖЕЙ И ИНЖЕНЕРИИ", 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.04f, 0.6f), new Vector2(0.96f, 0.92f));
            title.color = new Color(0.32f, 0.92f, 1f, 1f);
            Button open = CreateButton(panel.rectTransform, "Open", "ОТКРЫТЬ КАТАЛОГ ЧЕРТЕЖЕЙ",
                new Color(0.035f, 0.22f, 0.26f, 1f), OpenWindow);
            SetAnchors(open.image.rectTransform, new Vector2(0.14f, 0.1f), new Vector2(0.86f, 0.55f));
            DLWObjectActionRuntime.Bind(prompt, open, safeArea, center,
                "Имперский центр чертежей и инженерии", "Каталог строительных чертежей и инженерных проектов.");
            prompt.SetActive(false);
        }

        private void BuildWindow()
        {
            Image overlay = CreatePanel(safeArea, "BlueprintCatalogWindow", new Color(0.008f, 0.025f, 0.035f, 0.992f),
                new Color(0.2f, 0.86f, 1f, 0.95f));
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            SetAnchors(overlay.rectTransform, new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.965f));

            TMP_Text title = CreateText(overlay.rectTransform, "Title", "ИМПЕРСКИЙ КАТАЛОГ СТРОИТЕЛЬНЫХ ЧЕРТЕЖЕЙ", 29f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(title.rectTransform, new Vector2(0.035f, 0.895f), new Vector2(0.72f, 0.97f));
            title.color = new Color(0.92f, 0.96f, 1f, 1f);
            Button close = CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ  ×",
                new Color(0.2f, 0.065f, 0.045f, 1f), CloseWindow);
            SetAnchors(close.image.rectTransform, new Vector2(0.80f, 0.86f), new Vector2(0.965f, 0.98f));

            Image card = CreatePanel(overlay.rectTransform, "OutpostBlueprint", new Color(0.02f, 0.065f, 0.075f, 0.98f),
                new Color(0.32f, 1f, 0.65f, 0.85f));
            SetAnchors(card.rectTransform, new Vector2(0.05f, 0.18f), new Vector2(0.95f, 0.835f));
            Image preview = CreateImage(card.rectTransform, "Preview", Color.white);
            preview.sprite = global::DownloadedResources.Load<Sprite>(OutpostResourcePath);
            preview.preserveAspect = true;
            preview.raycastTarget = false;
            SetAnchors(preview.rectTransform, new Vector2(0.035f, 0.1f), new Vector2(0.48f, 0.9f));

            TMP_Text name = CreateText(card.rectTransform, "Name", "ЧЕРТЁЖ: ИМПЕРСКИЙ ФОРПОСТ", 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(name.rectTransform, new Vector2(0.52f, 0.75f), new Vector2(0.95f, 0.9f));
            name.color = new Color(0.36f, 1f, 0.66f, 1f);
            TMP_Text description = CreateText(card.rectTransform, "Description",
                "Восьмигранная орбитальная мини-крепость.\n\n• внутренние ангары для кораблей\n• базовое грузовое хранилище\n• энергетическое ядро\n• подготовка к будущим оборонительным модулям\n\nПосле покупки строительный пакет занимает область 3×2 в грузовом отсеке.",
                20f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchors(description.rectTransform, new Vector2(0.52f, 0.40f), new Vector2(0.95f, 0.73f));
            description.color = new Color(0.78f, 0.9f, 0.92f, 1f);

            balanceText = CreateText(card.rectTransform, "Balance", string.Empty, 19f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            SetAnchors(balanceText.rectTransform, new Vector2(0.52f, 0.29f), new Vector2(0.95f, 0.39f));
            buyButton = CreateButton(card.rectTransform, "Buy", "ПОЛУЧИТЬ ДЛЯ ТЕСТА  ·  0 SOL",
                new Color(0.045f, 0.3f, 0.18f, 1f), BuyOutpostBlueprint);
            SetAnchors(buyButton.image.rectTransform, new Vector2(0.52f, 0.055f), new Vector2(0.95f, 0.245f));

            noticeText = CreateText(overlay.rectTransform, "Notice", string.Empty, 18f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(noticeText.rectTransform, new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.15f));
            noticeText.color = new Color(1f, 0.66f, 0.25f, 1f);
            window.SetActive(false);
            RefreshBalance();
        }

        private void OpenWindow()
        {
            if (capsuleRect == null || center == null ||
                Vector2.Distance(capsuleRect.anchoredPosition, center.anchoredPosition) > InteractionDistance)
                return;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            controlsCaptured = true;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            noticeText.text = DLWOnlineWorldRuntime.HasFreshServerSnapshot ? string.Empty :
                "ОЖИДАНИЕ СИНХРОНИЗАЦИИ С ОБЩИМ МИРОМ...";
            window.transform.SetAsLastSibling();
            window.SetActive(true);
            prompt.SetActive(false);
            RefreshBalance();
        }

        private void CloseWindow()
        {
            if (purchasePending)
                return;
            window?.SetActive(false);
            RestoreControls();
        }

        private void BuyOutpostBlueprint()
        {
            if (purchasePending)
                return;
            if (!DLWOnlineWorldRuntime.HasFreshServerSnapshot)
            {
                noticeText.text = "НЕТ СВЕЖЕЙ СВЯЗИ С ОНЛАЙН-МИРОМ";
                return;
            }
            if (DLWImperialCurrencyService.Solars < OutpostPrice)
            {
                noticeText.text = "НЕДОСТАТОЧНО SOL ДЛЯ ПОКУПКИ ЧЕРТЕЖА";
                return;
            }
            if (inventory == null || inventory.GetAcceptableAmount(
                DLWSalvageInventoryState.OutpostBlueprintResourceId, 1) < 1)
            {
                noticeText.text = "В ГРУЗОВОМ ОТСЕКЕ НЕТ СВОБОДНОЙ ОБЛАСТИ 3×2";
                return;
            }
            purchasePending = true;
            buyButton.interactable = false;
            noticeText.text = "СЕРВЕР РАЗМЕЩАЕТ ПАКЕТ В ГРУЗОВОМ ОТСЕКЕ...";
            DLWOnlineCapsuleCargoRuntime.Bind(inventory);
            if (!DLWOnlineWorldRuntime.TryPurchaseOutpostBlueprint(FinishPurchase))
                FinishPurchase(false, 0, "request-not-started");
        }

        private void FinishPurchase(bool accepted, int price, string error)
        {
            if (this == null)
                return;
            purchasePending = false;
            buyButton.interactable = true;
            noticeText.text = accepted
                ? "ПАКЕТ ФОРПОСТА ДОБАВЛЕН В ГРУЗОВОЙ ОТСЕК  ·  СПИСАНО " + price + " SOL"
                : ResolvePurchaseError(error);
            noticeText.color = accepted ? new Color(0.36f, 1f, 0.66f, 1f) : new Color(1f, 0.4f, 0.28f, 1f);
            RefreshBalance();
        }

        private static string ResolvePurchaseError(string error)
        {
            switch (string.IsNullOrWhiteSpace(error) ? string.Empty : error.Trim())
            {
                case "Capsule cargo has no empty slot":
                    return "ПОКУПКА ОТКЛОНЕНА: В ГРУЗОВОМ ОТСЕКЕ НЕТ МЕСТА";
                case "Enter Blueprint Center 11 first":
                    return "ПОКУПКА ОТКЛОНЕНА: СЕРВЕР НЕ ВИДИТ КАПСУЛУ В ЛОКАЦИИ 11";
                case "Blueprint Center is out of range":
                    return "ПОКУПКА ОТКЛОНЕНА: ПОДЛЕТИТЕ БЛИЖЕ К ЦЕНТРУ ЧЕРТЕЖЕЙ";
                case "Not enough solars":
                    return "ПОКУПКА ОТКЛОНЕНА: НЕДОСТАТОЧНО SOL";
                case "Invalid session":
                    return "ПОКУПКА ОТКЛОНЕНА: СЕССИЯ ИГРОКА НЕ АВТОРИЗОВАНА";
                case "connection-error":
                    return "ПОКУПКА ОТКЛОНЕНА: НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ";
                case "request-not-started":
                    return "ПОКУПКА ОТКЛОНЕНА: ОНЛАЙН-МИР ЕЩЁ НЕ СИНХРОНИЗИРОВАН";
                default:
                    return "ПОКУПКА ОТКЛОНЕНА: " + (string.IsNullOrWhiteSpace(error) ? "НЕИЗВЕСТНАЯ ОШИБКА" : error);
            }
        }

        private void RefreshBalance()
        {
            if (balanceText != null)
                balanceText.text = "БАЛАНС: " + DLWImperialCurrencyService.Solars + " SOL";
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            controlsCaptured = false;
            if (capsule != null) capsule.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
        }

        private void OnDestroy()
        {
            DLWImperialCurrencyService.CurrencyChanged -= RefreshBalance;
            RestoreControls();
        }

        private static RectTransform FindSafeArea()
        {
            RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
            for (int i = 0; i < rects.Length; i++)
                if (rects[i] != null && rects[i].name == "SafeArea") return rects[i];
            return null;
        }

        private static Image CreatePanel(Transform parent, string name, Color fill, Color outlineColor)
        {
            Image image = CreateImage(parent, name, fill);
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(2f, -2f);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color color,
            UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(parent, name, color);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
