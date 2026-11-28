using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWFuelSynthesisTerminal : MonoBehaviour
    {
        private const float InteractionDistance = 680f;
        private const int RawIceStorageCapacity = 10000;
        private const int FinishedFuelStorageCapacity = 5000;
        private static readonly Color Amber = new Color(1f, 0.53f, 0.11f, 1f);
        private static readonly Color Cyan = new Color(0.22f, 0.86f, 1f, 1f);
        private static readonly Color Pale = new Color(0.93f, 0.95f, 0.9f, 1f);
        private static readonly Color Dark = new Color(0.008f, 0.026f, 0.032f, 0.99f);

        private RectTransform station;
        private DLWPlayerCapsuleController player;
        private DLWCentralProcessorService service;
        private DLWCentralProcessingRecipe recipe;
        private GameObject prompt;
        private GameObject window;
        private TMP_Text balances;
        private TMP_Text state;
        private TMP_Text notice;
        private TMP_Text actionLabel;
        private Image progress;
        private Button action;
        private float nextRefreshAt;

        internal static void Create(RectTransform safeArea, RectTransform fuelStation, DLWPlayerCapsuleController capsule)
        {
            if (safeArea == null || fuelStation == null || capsule == null)
                return;
            GameObject host = new GameObject("ImperialFuelSynthesisTerminal");
            host.transform.SetParent(safeArea, false);
            DLWFuelSynthesisTerminal terminal = host.AddComponent<DLWFuelSynthesisTerminal>();
            terminal.station = fuelStation;
            terminal.player = capsule;
            terminal.service = DLWCentralProcessorService.Ensure();
            terminal.recipe = DLWCentralProcessorCatalog.Find("dlw.central_processor.gas");
            terminal.service.Changed += terminal.Refresh;
            terminal.Build(safeArea);
        }

        private void OnDestroy()
        {
            if (service != null)
                service.Changed -= Refresh;
            if (window != null && window.activeSelf)
                player?.SetMovementLocked(false);
        }

        private void Update()
        {
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            bool near = capsule != null && station != null &&
                Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) <= InteractionDistance;
            if (prompt != null)
                prompt.SetActive(near && (window == null || !window.activeSelf));
            if (window != null && window.activeSelf && Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.25f;
                Refresh();
            }
            if (window != null && window.activeSelf && Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        private void Build(RectTransform safeArea)
        {
            Image promptPanel = DLWMarketUi.CreatePanel(safeArea, "FuelSynthesisPrompt", Dark, Amber);
            DLWMarketUi.SetAnchors(promptPanel.rectTransform, new Vector2(0.31f, 0.055f), new Vector2(0.69f, 0.205f));
            prompt = promptPanel.gameObject;
            TMP_Text promptTitle = DLWMarketUi.CreateText(promptPanel.rectTransform, "Title",
                "ТОПЛИВНО-СИНТЕЗИРУЮЩИЙ КОМПЛЕКС", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptTitle.rectTransform, new Vector2(0.04f, 0.62f), new Vector2(0.96f, 0.9f));
            promptTitle.color = Amber;
            Button open = DLWMarketUi.CreateButton(promptPanel.rectTransform, "Open", "ПЕРЕРАБОТКА ТОПЛИВА",
                new Color(0.19f, 0.09f, 0.025f, 1f), Amber, Open, 17f);
            DLWMarketUi.SetAnchors(open.image.rectTransform, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.53f));
            DLWObjectActionRuntime.Bind(prompt, open, safeArea, station,
                "Топливно-синтезирующий комплекс", "Переработка сырья и производство топлива.");
            prompt.SetActive(false);

            Image overlay = DLWMarketUi.CreatePanel(safeArea, "FuelSynthesisWindow", Dark, Amber);
            DLWMarketUi.Stretch(overlay.rectTransform, Vector2.zero, Vector2.zero);
            window = overlay.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = DLWMarketUi.CreateText(overlay.rectTransform, "Title",
                "ИМПЕРСКИЙ ТОПЛИВНО-СИНТЕЗИРУЮЩИЙ КОМПЛЕКС", 30f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.035f, 0.89f), new Vector2(0.79f, 0.965f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(overlay.rectTransform, "Subtitle",
                "СЕКТОР 11 · КЛАТРАТНЫЙ ЛЁД → СТАНДАРТНЫЕ РАСХОДУЕМЫЕ ТОПЛИВНЫЕ ЯЧЕЙКИ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.036f, 0.845f), new Vector2(0.82f, 0.895f));
            subtitle.color = Amber;
            Button close = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ ×",
                new Color(0.17f, 0.055f, 0.03f, 1f), new Color(1f, 0.45f, 0.28f, 1f), Close, 17f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.83f, 0.9f), new Vector2(0.965f, 0.96f));

            Image inputCard = ResourceCard(overlay.rectTransform, "Input", "КЛАТРАТНЫЙ ЛЁД",
                "DynastyLegacy/dlw_icon_raw_clathrate_ice_v1", Cyan);
            DLWMarketUi.SetAnchors(inputCard.rectTransform, new Vector2(0.07f, 0.31f), new Vector2(0.35f, 0.77f));
            TMP_Text arrow = DLWMarketUi.CreateText(overlay.rectTransform, "Arrow", "→", 70f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(0.39f, 0.46f), new Vector2(0.49f, 0.64f));
            arrow.color = Amber;
            Image outputCard = ResourceCard(overlay.rectTransform, "Output", "ТОПЛИВНАЯ ЯЧЕЙКА",
                "DynastyLegacy/dlw_icon_fuel_gas_concentrate_manual_v19", Amber);
            DLWMarketUi.SetAnchors(outputCard.rectTransform, new Vector2(0.53f, 0.31f), new Vector2(0.81f, 0.77f));

            balances = DLWMarketUi.CreateText(overlay.rectTransform, "Balances", string.Empty, 19f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(balances.rectTransform, new Vector2(0.07f, 0.205f), new Vector2(0.81f, 0.3f));
            balances.color = Pale;
            state = DLWMarketUi.CreateText(overlay.rectTransform, "State", string.Empty, 18f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(state.rectTransform, new Vector2(0.07f, 0.15f), new Vector2(0.81f, 0.205f));
            state.color = Amber;
            Image track = DLWMarketUi.CreatePanel(overlay.rectTransform, "ProgressTrack",
                new Color(0.02f, 0.045f, 0.05f, 1f), new Color(0.4f, 0.5f, 0.52f, 0.7f));
            DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(0.07f, 0.12f), new Vector2(0.81f, 0.142f));
            progress = DLWMarketUi.CreateImage(track.rectTransform, "Progress", Amber);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillOrigin = (int)Image.OriginHorizontal.Left;
            DLWMarketUi.Stretch(progress.rectTransform, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            action = DLWMarketUi.CreateButton(overlay.rectTransform, "Action", "ЗАПУСТИТЬ ЦИКЛ",
                new Color(0.22f, 0.105f, 0.025f, 1f), Amber, InvokeAction, 19f);
            DLWMarketUi.SetAnchors(action.image.rectTransform, new Vector2(0.825f, 0.31f), new Vector2(0.955f, 0.49f));
            actionLabel = action.GetComponentInChildren<TMP_Text>();
            notice = DLWMarketUi.CreateText(overlay.rectTransform, "Notice", string.Empty, 16f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(notice.rectTransform, new Vector2(0.07f, 0.045f), new Vector2(0.95f, 0.105f));
            notice.color = Amber;
            window.SetActive(false);
        }

        private static Image ResourceCard(Transform parent, string name, string caption, string iconPath, Color accent)
        {
            Image card = DLWMarketUi.CreatePanel(parent, name, new Color(0.015f, 0.055f, 0.06f, 1f), accent);
            Image icon = DLWMarketUi.CreateImage(card.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.1f, 0.19f), new Vector2(0.9f, 0.9f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(iconPath);
            icon.preserveAspect = true;
            TMP_Text label = DLWMarketUi.CreateText(card.rectTransform, "Label", caption, 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.19f));
            label.color = accent;
            return card;
        }

        private void Open()
        {
            RectTransform capsule = player != null ? player.transform as RectTransform : null;
            if (capsule == null || station == null ||
                Vector2.Distance(capsule.anchoredPosition, station.anchoredPosition) > InteractionDistance)
                return;
            player.HoldPosition();
            player.SetMovementLocked(true);
            window.transform.SetAsLastSibling();
            window.SetActive(true);
            prompt.SetActive(false);
            notice.text = string.Empty;
            Refresh();
        }

        private void Close()
        {
            player?.SetMovementLocked(false);
            window.SetActive(false);
        }

        private void InvokeAction()
        {
            if (DLWOnlineWorldRuntime.CanUseServerWorld && DLWOnlineFuelProductionRuntime.HasServerState)
            {
                notice.text = "ОНЛАЙН-ЛИНИЯ РАБОТАЕТ АВТОМАТИЧЕСКИ";
                return;
            }
            DLWCentralProcessingOrder order = service.GetActiveOrder();
            string result;
            if (order != null && order.State == DLWCentralProcessingOrderState.ReadyForPickup)
                service.TryCollect(out result);
            else
                service.TryStart(recipe, out result);
            notice.text = result;
            Refresh();
        }

        private void Refresh()
        {
            if (service == null || recipe == null || balances == null)
                return;
            if (DLWOnlineWorldRuntime.CanUseServerWorld && DLWOnlineFuelProductionRuntime.HasServerState)
            {
                int rawOnline = DLWOnlineFuelProductionRuntime.RawClathrateIce;
                int fuelOnline = DLWOnlineFuelProductionRuntime.FuelGasConcentrate;
                balances.text = "БУНКЕР КЛАТРАТНОГО ЛЬДА:  " + rawOnline.ToString("N0") + " / " +
                    RawIceStorageCapacity.ToString("N0") +
                    "  ·  СКЛАД ТОПЛИВА:  " + fuelOnline.ToString("N0") + " / " +
                    FinishedFuelStorageCapacity.ToString("N0") +
                    "\nПОСТАВКА СЫРЬЯ: СЕКТОР 31  ·  ВЫВОЗ ТОПЛИВА: СЕКТОР 3" +
                    "\nОДИН ЦИКЛ:  " + recipe.inputAmount + " СЫРЬЯ → " + recipe.outputAmount + " ЕДИНИЦ ТОПЛИВА";
                bool processingOnline = !string.IsNullOrEmpty(DLWOnlineFuelProductionRuntime.ProcessingResourceId);
                if (processingOnline)
                {
                    int remainingOnline = Mathf.Max(0, Mathf.CeilToInt((float)(
                        DLWOnlineFuelProductionRuntime.ProcessingEndsUnix - DLWImperialWorldClock.UtcNowSeconds)));
                    state.text = "АВТОМАТИЧЕСКИЙ СИНТЕЗ · ОСТАЛОСЬ " +
                        string.Format("{0:00}:{1:00}", remainingOnline / 60, remainingOnline % 60);
                    progress.fillAmount = DLWOnlineFuelProductionRuntime.Progress01;
                }
                else
                {
                    state.text = rawOnline >= recipe.inputAmount
                        ? "ЛИНИЯ ГОТОВИТ СЛЕДУЮЩИЙ ЦИКЛ"
                        : "ОЖИДАНИЕ КЛАТРАТНОГО ЛЬДА ИЗ СЕКТОРА 31";
                    progress.fillAmount = 0f;
                }
                actionLabel.text = "АВТОМАТИЧЕСКИЙ РЕЖИМ";
                action.interactable = false;
                notice.text = "ЕДИНАЯ ОНЛАЙН-ЦЕПОЧКА 31 → 11 → 3";
                return;
            }
            service.RefreshMaterials();
            int raw = service.Materials.GetResourceTotal(recipe.rawResourceId);
            int fuel = service.Materials.GetResourceTotal(recipe.outputResourceId);
            balances.text = "В КАПСУЛЕ:  КЛАТРАТНЫЙ ЛЁД " + raw + "  ·  ТОПЛИВНЫЕ ЯЧЕЙКИ " + fuel +
                "\nБУНКЕР ЛЬДА: 0 / " + RawIceStorageCapacity.ToString("N0") +
                "  ·  СКЛАД ТОПЛИВА: 0 / " + FinishedFuelStorageCapacity.ToString("N0") +
                "\nОДИН ЦИКЛ:  " + recipe.inputAmount + " СЫРЬЯ → " + recipe.outputAmount + " ЕДИНИЦ ТОПЛИВА";
            DLWCentralProcessingOrder order = service.GetActiveOrder();
            action.interactable = false;
            if (order == null)
            {
                state.text = "ЛИНИЯ ГОТОВА · ТОПЛИВО ЯВЛЯЕТСЯ РАСХОДУЕМЫМ РЕСУРСОМ";
                actionLabel.text = "ЗАПУСТИТЬ СИНТЕЗ";
                action.interactable = service.CanStart(recipe, out _);
                progress.fillAmount = 0f;
                return;
            }
            DLWCentralProcessingRecipe active = DLWCentralProcessorCatalog.Find(order.recipeId);
            if (active == null || active.recipeId != recipe.recipeId)
            {
                state.text = "ЦЕНТРАЛЬНАЯ ПРОИЗВОДСТВЕННАЯ ЛИНИЯ ЗАНЯТА ДРУГИМ ЗАКАЗОМ";
                actionLabel.text = "ЛИНИЯ ЗАНЯТА";
                progress.fillAmount = 0f;
                return;
            }
            if (order.State == DLWCentralProcessingOrderState.ReadyForPickup)
            {
                state.text = "ПАРТИЯ ТОПЛИВНЫХ ЯЧЕЕК ГОТОВА";
                actionLabel.text = "ЗАБРАТЬ ПАРТИЮ";
                action.interactable = true;
                progress.fillAmount = 1f;
                return;
            }
            int remaining = service.GetRemainingSeconds(order);
            state.text = "СИНТЕЗ · ОСТАЛОСЬ " + string.Format("{0:00}:{1:00}", remaining / 60, remaining % 60);
            actionLabel.text = "СИНТЕЗ ВЫПОЛНЯЕТСЯ";
            progress.fillAmount = 1f - Mathf.Clamp01(remaining / (float)Mathf.Max(1, recipe.durationSeconds));
        }
    }
}
