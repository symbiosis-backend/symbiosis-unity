using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWImperialStorageWindow : MonoBehaviour
    {
        private enum Tab
        {
            Personal,
            Reserve,
            Cargo,
            History,
            Locked
        }

        private static readonly Color Gold = new Color(0.94f, 0.7f, 0.22f, 1f);
        private static readonly Color Green = new Color(0.27f, 0.9f, 0.62f, 1f);
        private static readonly Color Cyan = new Color(0.19f, 0.88f, 0.94f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.94f, 0.9f, 1f);
        private static readonly Color Dark = new Color(0.01f, 0.03f, 0.043f, 0.992f);
        private static readonly Color Error = new Color(1f, 0.39f, 0.25f, 1f);

        private readonly Button[] tabButtons = new Button[5];
        private readonly GameObject[] tabPanels = new GameObject[5];
        private readonly Button[] resourceButtons = new Button[4];
        private readonly TMP_Text[] resourceLabels = new TMP_Text[4];
        private readonly TMP_Text[] cargoSlotTexts = new TMP_Text[DLWSalvageInventoryState.SlotCount];
        private readonly TMP_Text[] storageCargoTexts = new TMP_Text[4];
        private readonly TMP_Text[] historyTexts = new TMP_Text[8];

        private DLWImperialStorageService service;
        private DLWPlayerCapsuleController player;
        private GameObject root;
        private TMP_Text titleText;
        private TMP_Text accessText;
        private TMP_Text capacityText;
        private TMP_Text quoteText;
        private TMP_Text personalQuantityText;
        private TMP_Text reserveQuantityText;
        private TMP_Text resultText;
        private TMP_Text reserveStatusText;
        private TMP_Text dynastyStatusText;
        private TMP_Text cargoSummaryText;
        private RectTransform shipCargoDropArea;
        private RectTransform stationCargoDropArea;
        private Button confirmDepositButton;
        private Button confirmWithdrawButton;
        private Button reserveConfirmButton;
        private Tab activeTab;
        private int selectedResourceIndex;
        private int quantity = 1;
        private bool operationArmed = true;

        internal bool IsOpen => root != null && root.activeSelf;

        internal static DLWImperialStorageWindow Create(RectTransform parent,
            DLWImperialStorageService storageService, DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "ImperialStorageFullscreenWindow", Dark, Green);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.SetAnchors(background.rectTransform, new Vector2(0.01f, 0.015f), new Vector2(0.99f, 0.99f));
            background.raycastTarget = true;
            DLWImperialStorageWindow window = background.gameObject.AddComponent<DLWImperialStorageWindow>();
            window.root = background.gameObject;
            window.service = storageService;
            window.player = capsule;
            window.Build(background.rectTransform);
            window.root.SetActive(false);
            return window;
        }

        private void OnEnable()
        {
            if (service != null)
                service.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (service != null)
                service.Changed -= Refresh;
        }

        private void OnDestroy()
        {
            player?.SetMovementLocked(false);
        }

        internal void Open()
        {
            DLWStorageAccessDecision access = service.GeneralAccess;
            if (!access.IsAllowed || root == null)
                return;
            player?.SetMovementLocked(true);
            root.SetActive(true);
            root.transform.SetAsLastSibling();
            quantity = 1;
            operationArmed = true;
            SetTab(Tab.Personal);
        }

        private void Close()
        {
            if (root != null)
                root.SetActive(false);
            player?.SetMovementLocked(false);
        }

        private void Build(RectTransform parent)
        {
            TMP_Text eyebrow = DLWMarketUi.CreateText(parent, "Eyebrow",
                "ИМПЕРСКАЯ СЛУЖБА МАТЕРИАЛЬНЫХ РЕЗЕРВОВ", 14f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.022f, 0.94f), new Vector2(0.56f, 0.98f));
            eyebrow.color = Green;
            titleText = DLWMarketUi.CreateText(parent, "Title", "ЛИЧНЫЙ СКЛАД ГРАЖДАНИНА", 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(titleText.rectTransform, new Vector2(0.022f, 0.882f), new Vector2(0.56f, 0.945f));
            titleText.color = Pale;
            accessText = DLWMarketUi.CreateText(parent, "Access", string.Empty, 15f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(accessText.rectTransform, new Vector2(0.56f, 0.9f), new Vector2(0.86f, 0.96f));
            Button close = DLWMarketUi.CreateButton(parent, "CloseStorage", "ЗАКРЫТЬ  ×",
                new Color(0.16f, 0.04f, 0.035f, 1f), Pale, Close, 17f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.81f, 0.865f), new Vector2(0.974f, 0.985f));

            string[] names = { "ЛИЧНЫЙ СКЛАД", "ИМПЕРСКИЙ РЕЗЕРВ", "ГРУЗ КАПСУЛЫ", "ИСТОРИЯ ОПЕРАЦИЙ", "ЗАКРЫТЫЕ СЕКЦИИ" };
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int captured = i;
                tabButtons[i] = DLWMarketUi.CreateButton(parent, "StorageTab_" + i, names[i],
                    new Color(0.02f, 0.07f, 0.075f, 1f), Pale, () => SetTab((Tab)captured), 15f);
                float x = 0.022f + i * 0.176f;
                DLWMarketUi.SetAnchors(tabButtons[i].image.rectTransform, new Vector2(x, 0.81f),
                    new Vector2(x + 0.164f, 0.868f));
            }

            for (int i = 0; i < tabPanels.Length; i++)
                tabPanels[i] = CreateContentRoot(parent, "StorageContent_" + i);
            BuildPersonalTab(tabPanels[(int)Tab.Personal].transform as RectTransform);
            BuildReserveTab(tabPanels[(int)Tab.Reserve].transform as RectTransform);
            BuildCargoTab(tabPanels[(int)Tab.Cargo].transform as RectTransform);
            BuildHistoryTab(tabPanels[(int)Tab.History].transform as RectTransform);
            BuildLockedTab(tabPanels[(int)Tab.Locked].transform as RectTransform);

            resultText = DLWMarketUi.CreateText(parent, "Result", "Выберите ресурс, количество и проверьте итог.",
                16f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(resultText.rectTransform, new Vector2(0.12f, 0.016f), new Vector2(0.88f, 0.07f));
            resultText.color = Cyan;
        }

        private void BuildPersonalTab(RectTransform parent)
        {
            Image resources = DLWMarketUi.CreatePanel(parent, "SupportedResources",
                new Color(0.018f, 0.055f, 0.06f, 1f), Green);
            DLWMarketUi.SetAnchors(resources.rectTransform, new Vector2(0.015f, 0.035f), new Vector2(0.31f, 0.97f));
            CreateCardTitle(resources.rectTransform, "ОТКРЫТЫЕ РЕСУРСНЫЕ СЕКЦИИ", Green);
            for (int i = 0; i < resourceButtons.Length; i++)
            {
                int captured = i;
                resourceButtons[i] = DLWMarketUi.CreateButton(resources.rectTransform, "Resource_" + i,
                    string.Empty, new Color(0.025f, 0.09f, 0.085f, 1f), Pale, () => SelectResource(captured), 17f);
                float top = 0.81f - i * 0.18f;
                DLWMarketUi.SetAnchors(resourceButtons[i].image.rectTransform, new Vector2(0.07f, top - 0.13f),
                    new Vector2(0.93f, top));
                resourceLabels[i] = resourceButtons[i].GetComponentInChildren<TMP_Text>();
            }

            Image transfer = DLWMarketUi.CreatePanel(parent, "Transfer",
                new Color(0.014f, 0.045f, 0.058f, 1f), Cyan);
            DLWMarketUi.SetAnchors(transfer.rectTransform, new Vector2(0.325f, 0.035f), new Vector2(0.685f, 0.97f));
            CreateCardTitle(transfer.rectTransform, "ПЕРЕДАЧА РЕСУРСА", Cyan);
            quoteText = DLWMarketUi.CreateText(transfer.rectTransform, "Quote", string.Empty, 20f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(quoteText.rectTransform, new Vector2(0.06f, 0.56f), new Vector2(0.94f, 0.82f));
            quoteText.color = Pale;
            personalQuantityText = BuildQuantityControls(transfer.rectTransform, 0.4f);
            confirmDepositButton = DLWMarketUi.CreateButton(transfer.rectTransform, "ConfirmDeposit",
                "ПОДТВЕРДИТЬ ПЕРЕДАЧУ НА СКЛАД", new Color(0.045f, 0.17f, 0.11f, 1f), Green,
                () => Execute(DLWStorageOperationType.Deposit), 16f);
            DLWMarketUi.SetAnchors(confirmDepositButton.image.rectTransform, new Vector2(0.08f, 0.19f), new Vector2(0.92f, 0.3f));
            confirmWithdrawButton = DLWMarketUi.CreateButton(transfer.rectTransform, "ConfirmWithdraw",
                "ПОДТВЕРДИТЬ ВЫДАЧУ В КАПСУЛУ", new Color(0.035f, 0.11f, 0.15f, 1f), Cyan,
                () => Execute(DLWStorageOperationType.Withdraw), 16f);
            DLWMarketUi.SetAnchors(confirmWithdrawButton.image.rectTransform, new Vector2(0.08f, 0.065f), new Vector2(0.92f, 0.175f));

            Image capacity = DLWMarketUi.CreatePanel(parent, "Capacity",
                new Color(0.018f, 0.05f, 0.047f, 1f), Gold);
            DLWMarketUi.SetAnchors(capacity.rectTransform, new Vector2(0.7f, 0.035f), new Vector2(0.985f, 0.97f));
            CreateCardTitle(capacity.rectTransform, "ВМЕСТИМОСТЬ И ВЛАДЕЛЕЦ", Gold);
            capacityText = DLWMarketUi.CreateText(capacity.rectTransform, "CapacityText", string.Empty, 19f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(capacityText.rectTransform, new Vector2(0.07f, 0.22f), new Vector2(0.93f, 0.82f));
            capacityText.color = Pale;
        }

        private void BuildReserveTab(RectTransform parent)
        {
            Image order = DLWMarketUi.CreatePanel(parent, "WallReserveOrder",
                new Color(0.022f, 0.055f, 0.052f, 1f), Gold);
            DLWMarketUi.SetAnchors(order.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.66f, 0.95f));
            CreateCardTitle(order.rectTransform, "РЕЗЕРВ ДЛЯ ВОССТАНОВЛЕНИЯ ИМПЕРСКОЙ СТЕНЫ", Gold);
            TMP_Text body = DLWMarketUi.CreateText(order.rectTransform, "Body",
                "Имперский резерв принимает строительный камень. Вклад необратим: материал становится собственностью Империи и будет доступен будущим глобальным событиям и строительным заказам.\n\n" +
                "НАГРАДА ЗА ПАРТИЮ  ·  +2 СЛАВЫ  ·  +1 РЕПУТАЦИИ",
                20f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(body.rectTransform, new Vector2(0.07f, 0.51f), new Vector2(0.93f, 0.8f));
            body.color = Pale;
            reserveQuantityText = BuildQuantityControls(order.rectTransform, 0.38f);
            reserveConfirmButton = DLWMarketUi.CreateButton(order.rectTransform, "ConfirmContribution",
                "ПОДТВЕРДИТЬ НЕОБРАТИМЫЙ ВКЛАД", new Color(0.08f, 0.18f, 0.09f, 1f), Gold,
                () => Execute(DLWStorageOperationType.ContributeToImperialReserve), 18f);
            DLWMarketUi.SetAnchors(reserveConfirmButton.image.rectTransform, new Vector2(0.2f, 0.11f), new Vector2(0.8f, 0.25f));

            Image status = DLWMarketUi.CreatePanel(parent, "ReserveStatus",
                new Color(0.014f, 0.045f, 0.06f, 1f), Cyan);
            DLWMarketUi.SetAnchors(status.rectTransform, new Vector2(0.69f, 0.08f), new Vector2(0.96f, 0.95f));
            CreateCardTitle(status.rectTransform, "УЧЁТ РЕЗЕРВА", Cyan);
            reserveStatusText = DLWMarketUi.CreateText(status.rectTransform, "Reserve", string.Empty, 20f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(reserveStatusText.rectTransform, new Vector2(0.08f, 0.45f), new Vector2(0.92f, 0.78f));
            reserveStatusText.color = Green;
            dynastyStatusText = DLWMarketUi.CreateText(status.rectTransform, "Dynasty", string.Empty, 18f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(dynastyStatusText.rectTransform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.45f));
            dynastyStatusText.color = Pale;
        }

        private void BuildCargoTab(RectTransform parent)
        {
            cargoSummaryText = DLWMarketUi.CreateText(parent, "CargoSummary", string.Empty, 24f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(cargoSummaryText.rectTransform, new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.98f));
            cargoSummaryText.color = Cyan;

            Image shipPane = DLWMarketUi.CreatePanel(parent, "ShipCargoPane",
                new Color(0.012f, 0.05f, 0.065f, 1f), Cyan);
            DLWMarketUi.SetAnchors(shipPane.rectTransform, new Vector2(0.025f, 0.055f), new Vector2(0.48f, 0.86f));
            shipCargoDropArea = shipPane.rectTransform;
            CreateCardTitle(shipPane.rectTransform, "ГРУЗОВОЙ ОТСЕК КОРАБЛЯ", Cyan);
            Image stationPane = DLWMarketUi.CreatePanel(parent, "StationCargoPane",
                new Color(0.018f, 0.055f, 0.045f, 1f), Green);
            DLWMarketUi.SetAnchors(stationPane.rectTransform, new Vector2(0.52f, 0.055f), new Vector2(0.975f, 0.86f));
            stationCargoDropArea = stationPane.rectTransform;
            CreateCardTitle(stationPane.rectTransform, "ЛИЧНЫЙ СКЛАД", Green);
            for (int i = 0; i < cargoSlotTexts.Length; i++)
            {
                int row = i / 2;
                int column = i % 2;
                float x = 0.05f + column * 0.48f;
                float y = 0.52f - row * 0.31f;
                Image slot = DLWMarketUi.CreatePanel(shipPane.rectTransform, "CargoSlot_" + (i + 1),
                    new Color(0.018f, 0.065f, 0.065f, 1f), i % 2 == 0 ? Green : Gold);
                DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(x, y), new Vector2(x + 0.42f, y + 0.24f));
                cargoSlotTexts[i] = DLWMarketUi.CreateText(slot.rectTransform, "Label", string.Empty, 21f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.Stretch(cargoSlotTexts[i].rectTransform, new Vector2(16f, 12f), new Vector2(-16f, -12f));
                cargoSlotTexts[i].color = Pale;
                DLWStorageCargoDragHandle drag = slot.gameObject.AddComponent<DLWStorageCargoDragHandle>();
                drag.Configure(this, true, i);
            }
            for (int i = 0; i < storageCargoTexts.Length; i++)
            {
                int row = i / 2;
                int column = i % 2;
                float x = 0.05f + column * 0.48f;
                float y = 0.52f - row * 0.31f;
                Image slot = DLWMarketUi.CreatePanel(stationPane.rectTransform, "StorageCargo_" + (i + 1),
                    new Color(0.025f, 0.085f, 0.065f, 1f), i % 2 == 0 ? Green : Gold);
                DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(x, y), new Vector2(x + 0.42f, y + 0.24f));
                storageCargoTexts[i] = DLWMarketUi.CreateText(slot.rectTransform, "Label", string.Empty, 18f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.Stretch(storageCargoTexts[i].rectTransform, new Vector2(12f, 10f), new Vector2(-12f, -10f));
                storageCargoTexts[i].color = Pale;
                DLWStorageCargoDragHandle drag = slot.gameObject.AddComponent<DLWStorageCargoDragHandle>();
                drag.Configure(this, false, i);
            }
            TMP_Text hint = DLWMarketUi.CreateText(parent, "CargoDragHint",
                "ПЕРЕТАЩИТЕ ГРУЗ МЕЖДУ КОРАБЛЁМ И СКЛАДОМ · ПЕРЕНОСИТСЯ ОДНА СТОПКА",
                13f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(hint.rectTransform, new Vector2(0.15f, 0.005f), new Vector2(0.85f, 0.05f));
            hint.color = Gold;
        }

        internal void CompleteCargoDrag(bool fromShip, int index, Vector2 screenPosition, Camera eventCamera)
        {
            RectTransform target = fromShip ? stationCargoDropArea : shipCargoDropArea;
            if (target == null || !RectTransformUtility.RectangleContainsScreenPoint(target, screenPosition, eventCamera))
            { Refresh(); return; }
            string resourceId;
            int amount;
            DLWStorageOperationType operation;
            if (fromShip)
            {
                resourceId = service.CapsuleCargo.GetSlotResourceId(index);
                amount = service.CapsuleCargo.GetSlotAmount(index);
                operation = DLWStorageOperationType.Deposit;
            }
            else
            {
                resourceId = DLWImperialStorageResourceCatalog.SupportedResourceIds[index];
                amount = Mathf.Min(DLWSalvageInventoryState.GetStackCapacity(resourceId),
                    service.PersonalStorage.GetAvailableAmount(resourceId));
                operation = DLWStorageOperationType.Withdraw;
            }
            int maximum = service.GetMaximumTransferAmount(operation, resourceId);
            amount = Mathf.Min(amount, maximum);
            if (amount <= 0)
            { SetResult("Перенос невозможен: источник пуст или в приёмнике нет места.", Error); Refresh(); return; }
            DLWStorageTransferRequest request = new DLWStorageTransferRequest(Guid.NewGuid().ToString("N"),
                operation, resourceId, amount);
            DLWStorageTransactionResult result = service.Execute(request);
            SetResult(result.Message, result.Success ? Green : Error);
            Refresh();
        }

        private void BuildHistoryTab(RectTransform parent)
        {
            TMP_Text hint = DLWMarketUi.CreateText(parent, "HistoryHint",
                "Последние подтверждённые операции. Полный журнал также направляется в хронику династии.",
                17f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(hint.rectTransform, new Vector2(0.12f, 0.87f), new Vector2(0.88f, 0.96f));
            hint.color = Cyan;
            for (int i = 0; i < historyTexts.Length; i++)
            {
                int row = i / 2;
                int column = i % 2;
                float x = 0.045f + column * 0.475f;
                float top = 0.82f - row * 0.19f;
                Image card = DLWMarketUi.CreatePanel(parent, "HistoryRecord_" + i,
                    new Color(0.017f, 0.052f, 0.058f, 1f), i % 2 == 0 ? Green : Cyan);
                DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(x, top - 0.145f), new Vector2(x + 0.43f, top));
                historyTexts[i] = DLWMarketUi.CreateText(card.rectTransform, "Label", string.Empty, 14f,
                    FontStyles.Normal, TextAlignmentOptions.Left);
                DLWMarketUi.Stretch(historyTexts[i].rectTransform, new Vector2(16f, 9f), new Vector2(-16f, -9f));
                historyTexts[i].color = Pale;
            }
        }

        private void BuildLockedTab(RectTransform parent)
        {
            string[] titles = { "РЕДКИЕ МЕТАЛЛЫ", "ТЕХНОМАГИЧЕСКИЕ АРТЕФАКТЫ", "СТРАТЕГИЧЕСКИЕ КРИСТАЛЛЫ" };
            for (int i = 0; i < titles.Length; i++)
            {
                float x = 0.07f + i * 0.31f;
                Image card = DLWMarketUi.CreatePanel(parent, "LockedSection_" + i,
                    new Color(0.035f, 0.04f, 0.045f, 1f), new Color(0.45f, 0.5f, 0.52f, 1f));
                DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(x, 0.22f), new Vector2(x + 0.25f, 0.78f));
                TMP_Text label = DLWMarketUi.CreateText(card.rectTransform, "Label",
                    "ЭНЕРГЕТИЧЕСКИЙ ЗАМОК\n\n" + titles[i] + "\n\nДОСТУП ЗАКРЫТ",
                    19f, FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.Stretch(label.rectTransform, new Vector2(20f, 20f), new Vector2(-20f, -20f));
                label.color = new Color(0.65f, 0.7f, 0.72f, 1f);
            }
        }

        private TMP_Text BuildQuantityControls(RectTransform parent, float y)
        {
            Button minusTen = DLWMarketUi.CreateButton(parent, "QuantityMinusTen", "−10",
                new Color(0.04f, 0.08f, 0.09f, 1f), Pale, () => ChangeQuantity(-10), 17f);
            Button minusOne = DLWMarketUi.CreateButton(parent, "QuantityMinusOne", "−",
                new Color(0.04f, 0.08f, 0.09f, 1f), Pale, () => ChangeQuantity(-1), 21f);
            TMP_Text quantityLabel = DLWMarketUi.CreateText(parent, "Quantity", "1", 28f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Button plusOne = DLWMarketUi.CreateButton(parent, "QuantityPlusOne", "+",
                new Color(0.04f, 0.08f, 0.09f, 1f), Pale, () => ChangeQuantity(1), 21f);
            Button plusTen = DLWMarketUi.CreateButton(parent, "QuantityPlusTen", "+10",
                new Color(0.04f, 0.08f, 0.09f, 1f), Pale, () => ChangeQuantity(10), 17f);
            Button maximum = DLWMarketUi.CreateButton(parent, "QuantityMaximum", "МАКС",
                new Color(0.04f, 0.1f, 0.08f, 1f), Green, SetMaximumQuantity, 15f);
            Button[] controls = { minusTen, minusOne, plusOne, plusTen, maximum };
            float[] xs = { 0.07f, 0.22f, 0.59f, 0.74f, 0.84f };
            float[] widths = { 0.13f, 0.13f, 0.13f, 0.09f, 0.1f };
            for (int i = 0; i < controls.Length; i++)
                DLWMarketUi.SetAnchors(controls[i].image.rectTransform, new Vector2(xs[i], y), new Vector2(xs[i] + widths[i], y + 0.105f));
            DLWMarketUi.SetAnchors(quantityLabel.rectTransform, new Vector2(0.37f, y), new Vector2(0.57f, y + 0.105f));
            quantityLabel.color = Gold;
            return quantityLabel;
        }

        private void SetTab(Tab tab)
        {
            activeTab = tab;
            quantity = 1;
            operationArmed = true;
            for (int i = 0; i < tabPanels.Length; i++)
            {
                tabPanels[i].SetActive(i == (int)tab);
                tabButtons[i].image.color = i == (int)tab
                    ? new Color(0.09f, 0.16f, 0.11f, 1f)
                    : new Color(0.02f, 0.07f, 0.075f, 1f);
            }
            titleText.text = tab == Tab.Personal ? "ЛИЧНЫЙ СКЛАД ГРАЖДАНИНА" :
                tab == Tab.Reserve ? "ИМПЕРСКИЙ РЕЗЕРВ" :
                tab == Tab.Cargo ? "ГРУЗ КАПСУЛЫ" :
                tab == Tab.History ? "ИСТОРИЯ СКЛАДСКИХ ОПЕРАЦИЙ" : "ЗАКРЫТЫЕ СЕКЦИИ";
            Refresh();
        }

        private void SelectResource(int index)
        {
            selectedResourceIndex = Mathf.Clamp(index, 0, resourceButtons.Length - 1);
            quantity = 1;
            operationArmed = true;
            SetResult("Ресурс выбран. Проверьте вес и итоговые остатки перед подтверждением.", Cyan);
            Refresh();
        }

        private void ChangeQuantity(int delta)
        {
            quantity = Mathf.Clamp(quantity + delta, 1, 1000);
            operationArmed = true;
            Refresh();
        }

        private void SetMaximumQuantity()
        {
            string resourceId = SelectedResourceId();
            DLWStorageOperationType operation = activeTab == Tab.Reserve
                ? DLWStorageOperationType.ContributeToImperialReserve
                : DLWStorageOperationType.Deposit;
            quantity = Mathf.Max(1, service.GetMaximumTransferAmount(operation, resourceId));
            operationArmed = true;
            Refresh();
        }

        private void Execute(DLWStorageOperationType operationType)
        {
            if (!operationArmed)
            {
                SetResult("Эта операция уже подтверждена. Измените ресурс или количество для новой передачи.", Gold);
                return;
            }
            string resourceId = operationType == DLWStorageOperationType.ContributeToImperialReserve
                ? DLWSalvageInventoryState.StoneResourceId
                : SelectedResourceId();
            string operationId = Guid.NewGuid().ToString("N");
            DLWStorageTransferRequest request = new DLWStorageTransferRequest(operationId, operationType,
                resourceId, quantity);
            DLWStorageTransactionResult result = service.Execute(request);
            SetResult(result.Message, result.Success ? Green : Error);
            if (result.Success || result.Code == DLWStorageResultCode.DuplicateOperation)
                operationArmed = false;
            Refresh();
        }

        private void Refresh()
        {
            if (service == null)
                return;
            DLWStorageAccessDecision access = activeTab == Tab.Locked ? service.SpecialAccess : service.GeneralAccess;
            if (accessText != null)
            {
                accessText.text = access.Status;
                accessText.color = access.IsAllowed ? Green : Error;
            }

            if (resourceLabels[0] != null)
            {
                for (int i = 0; i < resourceLabels.Length; i++)
                {
                    string id = DLWImperialStorageResourceCatalog.SupportedResourceIds[i];
                    resourceLabels[i].text = DLWImperialStorageResourceCatalog.GetDisplayName(id) + "\n" +
                        "КАПСУЛА " + service.CapsuleCargo.GetResourceTotal(id) + "  ·  СКЛАД " + service.PersonalStorage.GetAmount(id);
                    resourceButtons[i].image.color = i == selectedResourceIndex
                        ? new Color(0.09f, 0.17f, 0.11f, 1f)
                        : new Color(0.025f, 0.09f, 0.085f, 1f);
                }
            }

            string selected = SelectedResourceId();
            int unitWeight = DLWImperialStorageResourceCatalog.GetUnitWeight(selected);
            int cargoBefore = service.CapsuleCargo.GetResourceTotal(selected);
            int storageBefore = service.PersonalStorage.GetAmount(selected);
            if (quoteText != null)
                quoteText.text = DLWImperialStorageResourceCatalog.GetDisplayName(selected) + "  ×  " + quantity +
                    "\nВЕС ПАРТИИ  ·  " + quantity * unitWeight +
                    "\nПОСЛЕ ПЕРЕДАЧИ  ·  КАПСУЛА " + Mathf.Max(0, cargoBefore - quantity) +
                    "  ·  СКЛАД " + (storageBefore + quantity) +
                    "\nПОСЛЕ ВЫДАЧИ  ·  КАПСУЛА " + (cargoBefore + quantity) +
                    "  ·  СКЛАД " + Mathf.Max(0, storageBefore - quantity);
            if (personalQuantityText != null)
                personalQuantityText.text = quantity.ToString();
            if (reserveQuantityText != null)
                reserveQuantityText.text = quantity.ToString();

            if (capacityText != null)
            {
                DLWStorageCompartmentState personal = service.PersonalStorage;
                capacityText.text = "ТИП  ·  ЛИЧНЫЙ СКЛАД ГРАЖДАНИНА\n" +
                    "ВЛАДЕЛЕЦ  ·  ТЕКУЩИЙ ПРОФИЛЬ\n" +
                    "УРОВЕНЬ ДОСТУПА  ·  ГРАЖДАНСКИЙ\n\n" +
                    "СЛОТЫ  ·  " + personal.OccupiedSlots + "/" + personal.maximumSlots + "\n" +
                    "ВЕС  ·  " + personal.OccupiedWeight + "/" + personal.maximumWeight + "\n" +
                    "СВОБОДНЫЙ ВЕС  ·  " + Mathf.Max(0, personal.maximumWeight - personal.OccupiedWeight) + "\n\n" +
                    "Вместимость хранится в данных и не зависит от числа карточек интерфейса.";
            }

            if (confirmDepositButton != null)
            {
                confirmDepositButton.interactable = operationArmed &&
                    service.GetMaximumTransferAmount(DLWStorageOperationType.Deposit, selected) >= quantity;
                confirmWithdrawButton.interactable = operationArmed &&
                    service.GetMaximumTransferAmount(DLWStorageOperationType.Withdraw, selected) >= quantity;
            }

            if (reserveStatusText != null)
            {
                int reserveStone = service.ImperialReserve.GetAmount(DLWSalvageInventoryState.StoneResourceId);
                reserveStatusText.text = "ЗАПАС ИМПЕРИИ\nКАМЕНЬ  ·  " + reserveStone +
                    "\n\nЛИЧНЫЙ ВКЛАД\nКАМЕНЬ  ·  " + service.PlayerContributedStone;
                DynastyLegacyState dynasty = service.DynastyState;
                dynastyStatusText.text = dynasty.dynastyName + "\n\nСЛАВА  ·  " + dynasty.glory +
                    "\nРЕПУТАЦИЯ  ·  " + dynasty.reputation;
                reserveConfirmButton.interactable = operationArmed &&
                    service.GetMaximumTransferAmount(DLWStorageOperationType.ContributeToImperialReserve,
                        DLWSalvageInventoryState.StoneResourceId) >= quantity;
            }

            RefreshCargo();
            RefreshHistory();
        }

        private void RefreshCargo()
        {
            if (cargoSummaryText != null)
                cargoSummaryText.text = "ЕДИНАЯ ГРУЗОВАЯ СЕТКА  ·  ВЕС " + service.CapsuleCargo.CurrentWeight + "/" +
                    service.CapsuleCargo.ActiveMaximumWeight + "  ·  ЯЧЕЕК " +
                    service.CapsuleCargo.OccupiedGridCellCount + "/" + service.CapsuleCargo.ActiveGridCellCount;
            for (int i = 0; i < cargoSlotTexts.Length; i++)
            {
                if (cargoSlotTexts[i] == null)
                    continue;
                int amount = service.CapsuleCargo.GetSlotAmount(i);
                string resource = DLWImperialStorageResourceCatalog.GetDisplayName(service.CapsuleCargo.GetSlotResourceId(i));
                cargoSlotTexts[i].text = "СЛОТ " + (i + 1) + "\n" + resource + "  ·  " + amount + "/" +
                    DLWSalvageInventoryState.StackCapacity + "\nВЕС  ·  " + service.CapsuleCargo.GetSlotWeight(i);
            }
            for (int i = 0; i < storageCargoTexts.Length; i++)
            {
                if (storageCargoTexts[i] == null) continue;
                string id = DLWImperialStorageResourceCatalog.SupportedResourceIds[i];
                storageCargoTexts[i].text = DLWImperialStorageResourceCatalog.GetDisplayName(id) + "\n" +
                    service.PersonalStorage.GetAvailableAmount(id) + " ЕД.\nПЕРЕТАЩИТЬ В КОРАБЛЬ";
            }
        }

        private void RefreshHistory()
        {
            for (int i = 0; i < historyTexts.Length; i++)
            {
                if (historyTexts[i] == null)
                    continue;
                if (i >= service.Operations.Count)
                {
                    historyTexts[i].text = "Операций пока нет.";
                    continue;
                }
                DLWStorageOperationRecord operation = service.Operations[i];
                DateTime time = operation.occurredUtcTicks > 0
                    ? new DateTime(operation.occurredUtcTicks, DateTimeKind.Utc).ToLocalTime()
                    : DateTime.MinValue;
                historyTexts[i].text = OperationName(operation.operationType) + "  ·  " +
                    DLWImperialStorageResourceCatalog.GetDisplayName(operation.resourceId) + " × " + operation.quantity +
                    "\nВЕС " + operation.totalWeight + "  ·  " + time.ToString("dd.MM.yyyy HH:mm") +
                    "  ·  " + (operation.confirmed ? "ПОДТВЕРЖДЕНО" : "ОЖИДАЕТ");
            }
        }

        private int UsedCargoSlots()
        {
            int count = 0;
            for (int i = 0; i < DLWSalvageInventoryState.SlotCount; i++)
            {
                if (service.CapsuleCargo.GetSlotAmount(i) > 0)
                    count++;
            }
            return count;
        }

        private string SelectedResourceId() => DLWImperialStorageResourceCatalog.SupportedResourceIds[
            Mathf.Clamp(selectedResourceIndex, 0, DLWImperialStorageResourceCatalog.SupportedResourceIds.Count - 1)];

        private void SetResult(string message, Color color)
        {
            if (resultText == null)
                return;
            resultText.text = message;
            resultText.color = color;
        }

        private static string OperationName(DLWStorageOperationType type)
        {
            switch (type)
            {
                case DLWStorageOperationType.Deposit: return "ПОЛОЖИТЬ";
                case DLWStorageOperationType.Withdraw: return "ЗАБРАТЬ";
                case DLWStorageOperationType.ContributeToImperialReserve: return "ВКЛАД В РЕЗЕРВ";
                case DLWStorageOperationType.ReceiveOrder: return "ПОЛУЧИТЬ ПО ЗАКАЗУ";
                case DLWStorageOperationType.SendToProduction: return "ОТПРАВИТЬ НА ПРОИЗВОДСТВО";
                case DLWStorageOperationType.ReceiveResourceBeltShipment: return "ПОСТАВКА ИЗ РЕСУРСНОГО ПОЯСА";
                case DLWStorageOperationType.ReceiveFarmlandsShipment: return "ПОСТАВКА ИЗ АГРАРНОЙ ЗОНЫ";
                case DLWStorageOperationType.ReceiveIceReservoirShipment: return "ПОСТАВКА ИЗ ЛЕДЯНЫХ РЕЗЕРВУАРОВ";
                default: return "ОТМЕНИТЬ РЕЗЕРВИРОВАНИЕ";
            }
        }

        private static GameObject CreateContentRoot(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            DLWMarketUi.SetAnchors(rect, new Vector2(0.012f, 0.074f), new Vector2(0.988f, 0.8f));
            return rect.gameObject;
        }

        private static void CreateCardTitle(RectTransform parent, string value, Color color)
        {
            TMP_Text text = DLWMarketUi.CreateText(parent, "CardTitle", value, 17f, FontStyles.Bold,
                TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(text.rectTransform, new Vector2(0.04f, 0.86f), new Vector2(0.96f, 0.96f));
            text.color = color;
        }
    }

    internal sealed class DLWStorageCargoDragHandle : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private DLWImperialStorageWindow owner;
        private RectTransform rect;
        private CanvasGroup group;
        private Vector3 originalPosition;
        private bool fromShip;
        private int index;

        internal void Configure(DLWImperialStorageWindow window, bool sourceIsShip, int sourceIndex)
        {
            owner = window;
            fromShip = sourceIsShip;
            index = sourceIndex;
            rect = transform as RectTransform;
            group = gameObject.GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (rect == null) return;
            originalPosition = rect.position;
            group.alpha = 0.72f;
            group.blocksRaycasts = false;
            rect.SetAsLastSibling();
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (rect != null) rect.position = eventData.position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (rect != null) rect.position = originalPosition;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            owner?.CompleteCargoDrag(fromShip, index, eventData.position, eventData.pressEventCamera);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWConstructionMaterialVaultWindow : MonoBehaviour
    {
        private static readonly string[] ResourceIds =
        {
            DLWSalvageInventoryState.ConstructionStoneResourceId,
            DLWSalvageInventoryState.MetalConcentrateResourceId,
            DLWSalvageInventoryState.MineralConcentrateResourceId,
            "vacuum_geocement",
            "imperial_ferrocrete",
            "vacuum_quartz_glass"
        };

        private static readonly string[] DisplayNames =
        {
            "СТРОИТЕЛЬНЫЙ КАМЕНЬ",
            "МЕТАЛЛИЧЕСКИЙ КОНЦЕНТРАТ",
            "МИНЕРАЛЬНЫЙ КОНЦЕНТРАТ",
            "ВАКУУМНЫЙ ГЕОЦЕМЕНТ",
            "ИМПЕРСКИЙ ФЕРРОКРИТ",
            "ВАКУУМНОЕ КВАРЦЕСТЕКЛО"
        };

        private static readonly string[] IconPaths =
        {
            "DynastyLegacy/dlw_icon_construction_stone_v1",
            "DynastyLegacy/dlw_icon_metal_concentrate_v1",
            "DynastyLegacy/dlw_icon_mineral_concentrate_v1",
            "DynastyLegacy/dlw_icon_vacuum_geocement_v2",
            "DynastyLegacy/dlw_icon_imperial_ferrocrete_v1",
            "DynastyLegacy/dlw_icon_vacuum_quartz_glass_v1"
        };

        private static readonly Color Green = new Color(0.27f, 0.9f, 0.62f, 1f);
        private static readonly Color Cyan = new Color(0.19f, 0.88f, 0.94f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.7f, 0.22f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.94f, 0.9f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.019f, 0.027f, 0.998f);

        private readonly TMP_Text[] amountTexts = new TMP_Text[ResourceIds.Length];
        private readonly TMP_Text[] availabilityTexts = new TMP_Text[ResourceIds.Length];
        private DLWImperialStorageService service;
        private DLWPlayerCapsuleController player;
        private TMP_Text synchronizationText;
        private TMP_Text summaryText;
        private TMP_Text deliveryText, carbonStocks;
        private float nextRefreshAt;

        internal bool IsOpen => gameObject.activeSelf;

        internal static DLWConstructionMaterialVaultWindow Create(RectTransform parent,
            DLWImperialStorageService storageService, DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "ConstructionMaterialVaultWindow", Dark, Gold);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            DLWConstructionMaterialVaultWindow window = background.gameObject.AddComponent<DLWConstructionMaterialVaultWindow>();
            window.Initialize(storageService, capsule);
            background.gameObject.SetActive(false);
            return window;
        }

        private void Initialize(DLWImperialStorageService storageService, DLWPlayerCapsuleController capsule)
        {
            service = storageService;
            player = capsule;
            Build(transform as RectTransform);
            if (service != null)
                service.Changed += Refresh;
            DLWOnlineImperialStorageRuntime.Changed += Refresh;
            DLWOnlineConstructionMaterialsStorageRuntime.Changed += Refresh;
        }

        private void OnDestroy()
        {
            if (service != null)
                service.Changed -= Refresh;
            DLWOnlineImperialStorageRuntime.Changed -= Refresh;
            DLWOnlineConstructionMaterialsStorageRuntime.Changed -= Refresh;
            if (IsOpen)
                player?.SetMovementLocked(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (Time.unscaledTime >= nextRefreshAt)
            {
                nextRefreshAt = Time.unscaledTime + 0.5f;
                Refresh();
            }
        }

        internal void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            player?.SetMovementLocked(true);
            nextRefreshAt = 0f;
            Refresh();
        }

        private void Close()
        {
            player?.SetMovementLocked(false);
            gameObject.SetActive(false);
        }

        private void Build(RectTransform root)
        {
            Image header = DLWMarketUi.CreatePanel(root, "VaultHeader", new Color(0.012f, 0.055f, 0.055f, 1f), Green);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.025f, 0.82f), new Vector2(0.975f, 0.965f));
            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title",
                "ХРАНИЛИЩЕ СТРОИТЕЛЬНЫХ МАТЕРИАЛОВ", 31f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.025f, 0.45f), new Vector2(0.62f, 0.88f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(header.rectTransform, "Subtitle",
                "ИМПЕРСКОЕ ХРАНИЛИЩЕ №3  ·  ОБЩИЙ ЗАПАС МИРА", 16f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.026f, 0.12f), new Vector2(0.62f, 0.46f));
            subtitle.color = Gold;
            synchronizationText = DLWMarketUi.CreateText(header.rectTransform, "Synchronization", string.Empty,
                15f, FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(synchronizationText.rectTransform, new Vector2(0.65f, 0.08f), new Vector2(0.88f, 0.93f));
            DLWPhoneHudStyle.ReadingText(synchronizationText);
            Button close = DLWMarketUi.CreateButton(header.rectTransform, "Close", "×",
                new Color(0.16f, 0.055f, 0.04f, 1f), new Color(1f, 0.42f, 0.29f, 1f), Close, 31f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.90f, 0.04f), new Vector2(0.995f, 0.96f));

            for (int i = 0; i < ResourceIds.Length; i++)
                BuildResourceCard(root, i);

            carbonStocks = DLWMarketUi.CreateText(root, "CarbonConcentrateStocks", "", 16f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(carbonStocks.rectTransform, new Vector2(.025f,.205f), new Vector2(.975f,.24f));
            carbonStocks.color = Gold;
            Image footer = DLWMarketUi.CreatePanel(root, "VaultFooter", new Color(0.012f, 0.047f, 0.052f, 1f), Cyan);
            DLWMarketUi.SetAnchors(footer.rectTransform, new Vector2(0.025f, 0.055f), new Vector2(0.975f, 0.205f));
            summaryText = DLWMarketUi.CreateText(footer.rectTransform, "Summary", string.Empty,
                20f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(summaryText.rectTransform, new Vector2(0.025f, 0.18f), new Vector2(0.45f, 0.82f));
            summaryText.color = Pale;
            deliveryText = DLWMarketUi.CreateText(footer.rectTransform, "Delivery", string.Empty,
                15f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(deliveryText.rectTransform, new Vector2(0.41f, 0.18f), new Vector2(0.76f, 0.82f));
            deliveryText.color = Cyan;
            Button done = DLWMarketUi.CreateButton(footer.rectTransform, "Done", "ЗАКРЫТЬ",
                new Color(0.045f, 0.16f, 0.11f, 1f), Green, Close, 18f);
            DLWMarketUi.SetAnchors(done.image.rectTransform, new Vector2(0.79f, 0.2f), new Vector2(0.965f, 0.8f));
        }

        private void BuildResourceCard(RectTransform root, int index)
        {
            float left = 0.025f + index * 0.158f;
            Color accent = index == 0 || index == 3 ? Gold : index == 1 || index == 4 ? Green : Cyan;
            Image card = DLWMarketUi.CreatePanel(root, "Resource_" + ResourceIds[index],
                new Color(0.013f, 0.052f, 0.058f, 1f), accent);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(left, 0.245f), new Vector2(left + 0.147f, 0.77f));

            Image iconBack = DLWMarketUi.CreatePanel(card.rectTransform, "IconBack",
                new Color(0.006f, 0.025f, 0.032f, 1f), new Color(accent.r, accent.g, accent.b, 0.5f));
            DLWMarketUi.SetAnchors(iconBack.rectTransform, new Vector2(0.22f, 0.47f), new Vector2(0.78f, 0.9f));
            Image icon = DLWMarketUi.CreateImage(iconBack.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(IconPaths[index]);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TMP_Text name = DLWMarketUi.CreateText(card.rectTransform, "Name",
                DisplayNames[index], 16f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.47f));
            name.color = accent;
            amountTexts[index] = DLWMarketUi.CreateText(card.rectTransform, "Amount", "0",
                30f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(amountTexts[index].rectTransform, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.35f));
            amountTexts[index].color = Pale;
            availabilityTexts[index] = DLWMarketUi.CreateText(card.rectTransform, "Availability", "НА СКЛАДЕ",
                14f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(availabilityTexts[index].rectTransform, new Vector2(0.06f, 0.055f), new Vector2(0.94f, 0.17f));
            availabilityTexts[index].color = Green;
        }

        private void Refresh()
        {
            if (service == null || amountTexts[0] == null)
                return;
            bool online = DLWOnlineImperialStorageRuntime.IsFresh;
            bool constructionOnline = DLWOnlineConstructionMaterialsStorageRuntime.HasServerState;
            carbonStocks.text = online ? "КОНЦЕНТРАТЫ №19 · УГЛЕРОДНЫЙ: " + DLWOnlineImperialStorageRuntime.CarbonConcentrate +
                "   ·   СУЛЬФИДНЫЙ: " + DLWOnlineImperialStorageRuntime.SulfideConcentrate +
                "   ·   ФОСФАТНЫЙ: " + DLWOnlineImperialStorageRuntime.PhosphateConcentrate : "КОНЦЕНТРАТЫ №19 · ОЖИДАНИЕ ДАННЫХ";
            int total = 0;
            for (int i = 0; i < ResourceIds.Length; i++)
            {
                int amount;
                int capacity = 0;
                bool itemOnline;
                if (i == 3)
                {
                    amount = constructionOnline ? DLWOnlineConstructionMaterialsStorageRuntime.VacuumGeocement : 0;
                    capacity = DLWOnlineConstructionMaterialsStorageRuntime.GeocementCapacity;
                    itemOnline = constructionOnline;
                }
                else if (i == 4)
                {
                    amount = constructionOnline ? DLWOnlineConstructionMaterialsStorageRuntime.ImperialFerrocrete : 0;
                    capacity = DLWOnlineConstructionMaterialsStorageRuntime.FerrocreteCapacity;
                    itemOnline = constructionOnline;
                }
                else if (i == 5)
                {
                    amount = constructionOnline ? DLWOnlineConstructionMaterialsStorageRuntime.VacuumQuartzGlass : 0;
                    capacity = DLWOnlineConstructionMaterialsStorageRuntime.QuartzGlassCapacity;
                    itemOnline = constructionOnline;
                }
                else
                {
                    amount = online
                        ? DLWOnlineImperialStorageRuntime.GetAmount(ResourceIds[i])
                        : service.ImperialReserve.GetAmount(ResourceIds[i]);
                    itemOnline = online || !DLWOnlineWorldRuntime.CanUseServerWorld;
                }
                total += amount;
                amountTexts[i].text = amount.ToString("N0") + (capacity > 0
                    ? " / " + capacity.ToString("N0") : " ЕД.");
                availabilityTexts[i].text = !itemOnline ? "ОЖИДАНИЕ ONLINE" :
                    amount > 0 ? "НА СКЛАДЕ" : "ЗАПАС ИСЧЕРПАН";
                availabilityTexts[i].color = !itemOnline ? Gold :
                    amount > 0 ? Green : new Color(1f, 0.4f, 0.27f, 1f);
            }

            if (online && constructionOnline)
            {
                synchronizationText.text = "МИР СИНХРОНИЗИРОВАН  ·  СЫРЬЁ R" +
                    DLWOnlineImperialStorageRuntime.ServerRevision + "  ·  КОМПОЗИТЫ R" +
                    DLWOnlineConstructionMaterialsStorageRuntime.Revision;
                synchronizationText.color = Green;
            }
            else if (DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                synchronizationText.text = "ОЖИДАНИЕ МИРА  ·  ПОКАЗАН ЛОКАЛЬНЫЙ КЭШ";
                synchronizationText.color = Gold;
            }
            else
            {
                synchronizationText.text = "АВТОНОМНЫЙ РЕЖИМ  ·  ЛОКАЛЬНЫЙ КЭШ";
                synchronizationText.color = Gold;
            }

            if (online) total += DLWOnlineImperialStorageRuntime.CarbonConcentrate + DLWOnlineImperialStorageRuntime.SulfideConcentrate + DLWOnlineImperialStorageRuntime.PhosphateConcentrate;
            summaryText.text = "ВСЕГО НА СКЛАДЕ  ·  " + total.ToString("N0") + " ЕД.\n" +
                "РЕСУРСНЫХ ПОЗИЦИЙ  ·  " + (ResourceIds.Length + 3);
            long lastDeliveryUnix = Math.Max(DLWOnlineImperialStorageRuntime.LastDeliveryUnix,
                DLWOnlineConstructionMaterialsStorageRuntime.LastDeliveryUnix);
            if (online && constructionOnline && lastDeliveryUnix > 0)
            {
                DateTimeOffset delivery = DateTimeOffset.FromUnixTimeSeconds(
                    lastDeliveryUnix).ToLocalTime();
                deliveryText.text = "ПОСЛЕДНЯЯ ПОСТАВКА\n" + delivery.ToString("dd.MM.yyyy  HH:mm");
            }
            else
            {
                deliveryText.text = online ? "ПОСТАВОК ПОКА НЕТ" : "ДАННЫЕ ОБНОВЯТСЯ ПОСЛЕ СВЯЗИ С МИРОМ";
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWAgriculturalProductVaultWindow : MonoBehaviour
    {
        private static readonly string[] ResourceIds =
        {
            DLWSalvageInventoryState.FoodResourceId,
            DLWSalvageInventoryState.MedicinalConcentrateResourceId,
            DLWSalvageInventoryState.PlantFiberResourceId
        };

        private static readonly string[] IconPaths =
        {
            "DynastyLegacy/dlw_icon_food_v1",
            "DynastyLegacy/dlw_icon_medicinal_concentrate_v1",
            "DynastyLegacy/dlw_icon_plant_fiber_v1"
        };

        private static readonly Color Green = new Color(0.38f, 0.94f, 0.5f, 1f);
        private static readonly Color Cyan = new Color(0.19f, 0.88f, 0.94f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.7f, 0.22f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.94f, 0.9f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.022f, 0.024f, 0.998f);

        private readonly TMP_Text[] amountTexts = new TMP_Text[ResourceIds.Length];
        private readonly TMP_Text[] availabilityTexts = new TMP_Text[ResourceIds.Length];
        private DLWImperialStorageService service;
        private DLWPlayerCapsuleController player;
        private TMP_Text synchronizationText;
        private TMP_Text summaryText;
        private TMP_Text deliveryText;
        private float nextRefreshTime;

        internal bool IsOpen => gameObject.activeSelf;

        internal static DLWAgriculturalProductVaultWindow Create(RectTransform parent,
            DLWImperialStorageService storageService, DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "AgriculturalProductVaultWindow", Dark, Green);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            DLWAgriculturalProductVaultWindow window = background.gameObject.AddComponent<DLWAgriculturalProductVaultWindow>();
            window.service = storageService;
            window.player = capsule;
            window.Build(background.rectTransform);
            if (storageService != null)
                storageService.Changed += window.Refresh;
            DLWOnlineImperialStorageRuntime.Changed += window.Refresh;
            background.gameObject.SetActive(false);
            return window;
        }

        private void OnDestroy()
        {
            if (service != null)
                service.Changed -= Refresh;
            DLWOnlineImperialStorageRuntime.Changed -= Refresh;
            if (IsOpen)
                player?.SetMovementLocked(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
                return;
            }
            if (Time.unscaledTime >= nextRefreshTime)
            {
                nextRefreshTime = Time.unscaledTime + 0.5f;
                Refresh();
            }
        }

        internal void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            player?.SetMovementLocked(true);
            nextRefreshTime = 0f;
            Refresh();
        }

        private void Close()
        {
            player?.SetMovementLocked(false);
            gameObject.SetActive(false);
        }

        private void Build(RectTransform root)
        {
            Image header = DLWMarketUi.CreatePanel(root, "VaultHeader", new Color(0.012f, 0.06f, 0.04f, 1f), Green);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.025f, 0.82f), new Vector2(0.975f, 0.965f));
            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title",
                "ХРАНИЛИЩЕ РАСТИТЕЛЬНОЙ ПРОДУКЦИИ", 30f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.025f, 0.45f), new Vector2(0.62f, 0.88f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(header.rectTransform, "Subtitle",
                "ИМПЕРСКОЕ ХРАНИЛИЩЕ №3  ·  ПОСТАВКИ ИЗ АГРАРНОЙ ЗОНЫ №33", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.026f, 0.1f), new Vector2(0.62f, 0.46f));
            subtitle.color = Gold;
            synchronizationText = DLWMarketUi.CreateText(header.rectTransform, "Synchronization",
                "ЛОКАЛЬНЫЙ РЕЕСТР РЕЗЕРВА", 14f, FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(synchronizationText.rectTransform, new Vector2(0.65f, 0.08f), new Vector2(0.88f, 0.93f));
            DLWPhoneHudStyle.ReadingText(synchronizationText);
            synchronizationText.color = Green;
            Button close = DLWMarketUi.CreateButton(header.rectTransform, "Close", "×",
                new Color(0.16f, 0.055f, 0.04f, 1f), new Color(1f, 0.42f, 0.29f, 1f), Close, 31f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.90f, 0.04f), new Vector2(0.995f, 0.96f));

            for (int i = 0; i < ResourceIds.Length; i++)
                BuildResourceCard(root, i);

            Image footer = DLWMarketUi.CreatePanel(root, "VaultFooter", new Color(0.012f, 0.052f, 0.045f, 1f), Cyan);
            DLWMarketUi.SetAnchors(footer.rectTransform, new Vector2(0.025f, 0.055f), new Vector2(0.975f, 0.205f));
            summaryText = DLWMarketUi.CreateText(footer.rectTransform, "Summary", string.Empty,
                19f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(summaryText.rectTransform, new Vector2(0.025f, 0.18f), new Vector2(0.49f, 0.82f));
            summaryText.color = Pale;
            deliveryText = DLWMarketUi.CreateText(footer.rectTransform, "Delivery", string.Empty,
                15f, FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(deliveryText.rectTransform, new Vector2(0.48f, 0.18f), new Vector2(0.965f, 0.82f));
            deliveryText.color = Gold;
        }

        private void BuildResourceCard(RectTransform root, int index)
        {
            float left = 0.035f + index * 0.32f;
            Color accent = index == 0 ? Gold : index == 1 ? Green : Cyan;
            Image card = DLWMarketUi.CreatePanel(root, "Resource_" + ResourceIds[index],
                new Color(0.013f, 0.052f, 0.045f, 1f), accent);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(left, 0.245f), new Vector2(left + 0.29f, 0.77f));
            Image iconBack = DLWMarketUi.CreatePanel(card.rectTransform, "IconBack",
                new Color(0.006f, 0.025f, 0.025f, 1f), new Color(accent.r, accent.g, accent.b, 0.5f));
            DLWMarketUi.SetAnchors(iconBack.rectTransform, new Vector2(0.22f, 0.47f), new Vector2(0.78f, 0.9f));
            Image icon = DLWMarketUi.CreateImage(iconBack.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(IconPaths[index]);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text name = DLWMarketUi.CreateText(card.rectTransform, "Name",
                DLWImperialStorageResourceCatalog.GetDisplayName(ResourceIds[index]), 21f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.06f, 0.35f), new Vector2(0.94f, 0.47f));
            name.color = accent;
            amountTexts[index] = DLWMarketUi.CreateText(card.rectTransform, "Amount", "0",
                44f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(amountTexts[index].rectTransform, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.35f));
            amountTexts[index].color = Pale;
            availabilityTexts[index] = DLWMarketUi.CreateText(card.rectTransform, "Availability", "НА СКЛАДЕ",
                14f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(availabilityTexts[index].rectTransform, new Vector2(0.06f, 0.055f), new Vector2(0.94f, 0.17f));
            availabilityTexts[index].color = Green;
        }

        private void Refresh()
        {
            if (service == null || amountTexts[0] == null)
                return;
            bool online = DLWOnlineImperialStorageRuntime.IsAgriculturalFresh;
            int total = 0;
            for (int i = 0; i < ResourceIds.Length; i++)
            {
                int amount = online ? DLWOnlineImperialStorageRuntime.GetAmount(ResourceIds[i]) :
                    service.AgriculturalReserve.GetAmount(ResourceIds[i]);
                total += amount;
                amountTexts[i].text = amount.ToString("N0") + " ЕД.";
                availabilityTexts[i].text = amount > 0 ? "НА СКЛАДЕ" : "ЗАПАС ИСЧЕРПАН";
                availabilityTexts[i].color = amount > 0 ? Green : new Color(1f, 0.4f, 0.27f, 1f);
            }
            summaryText.text = "ВСЕГО НА СКЛАДЕ · " + total.ToString("N0") + " ЕД.\n" +
                "ВМЕСТИМОСТЬ · БЕЗ ОГРАНИЧЕНИЯ";
            synchronizationText.text = online
                ? "ЖИВОЙ МИР  ·  СЕРВЕРНАЯ РЕВИЗИЯ " + DLWOnlineImperialStorageRuntime.AgriculturalServerRevision
                : "ЛОКАЛЬНЫЙ КЭШ РЕЗЕРВА";
            DLWStorageOperationRecord last = null;
            DLWFarmlandsProcessingService logistics = DLWFarmlandsProcessingRuntime.Service;
            if (DLWOnlineAgriculturalCargoRuntime.HasServerState &&
                DLWOnlineAgriculturalCargoRuntime.RouteStage != "waiting_farmlands")
            {
                deliveryText.text = "КОНВОЙ В ПУТИ · ГРУЗ " + DLWOnlineAgriculturalCargoRuntime.CargoTotal + "\n" +
                    DLWFarmlandsProcessorController.RouteLabel(DLWOnlineAgriculturalCargoRuntime.RouteStage) + " · " +
                    Mathf.RoundToInt(DLWOnlineAgriculturalCargoRuntime.Progress01 * 100f) + "%\n" +
                    "33 → ARGUS VITA ⇢ ARGUS FERRUM → 11 → 3 → 11 → ARGUS FERRUM ⇢ ARGUS VITA → 33";
                return;
            }
            if (!online && logistics.HasPendingShipment)
            {
                deliveryText.text = "КОНВОЙ В ПУТИ · ГРУЗ " + logistics.PendingShipmentTotal + "\n" +
                    DLWFarmlandsProcessorController.RouteLabel(logistics.ShipmentRouteStage) + " · " +
                    Mathf.RoundToInt(logistics.ShipmentProgress01 * 100f) + "%\n" +
                    "33 → ARGUS VITA ⇢ ARGUS FERRUM → 11 → 3";
                return;
            }
            if (online && DLWOnlineImperialStorageRuntime.AgriculturalLastDeliveryUnix > 0L)
            {
                DateTime serverDelivery = DateTimeOffset.FromUnixTimeSeconds(
                    DLWOnlineImperialStorageRuntime.AgriculturalLastDeliveryUnix).ToLocalTime().DateTime;
                deliveryText.text = "ПОСЛЕДНЯЯ СЕРВЕРНАЯ ПОСТАВКА ИЗ №33\n" +
                    serverDelivery.ToString("dd.MM.yyyy HH:mm") + " · КОНВОЙ ВЕРНУЛСЯ В ЦИКЛ";
                return;
            }
            for (int i = 0; i < service.Operations.Count; i++)
            {
                if (service.Operations[i].operationType == DLWStorageOperationType.ReceiveFarmlandsShipment)
                {
                    last = service.Operations[i];
                    break;
                }
            }
            if (last == null)
            {
                deliveryText.text = "ПОСТАВОК ИЗ №33 ПОКА НЕТ\nМАРШРУТ: 33 → ARGUS VITA ⇢ ARGUS FERRUM → 11 → 3";
                return;
            }
            DateTime delivery = last.occurredUtcTicks > 0
                ? new DateTime(last.occurredUtcTicks, DateTimeKind.Utc).ToLocalTime()
                : DateTime.MinValue;
            deliveryText.text = "ПОСЛЕДНЯЯ ПОСТАВКА ИЗ №33\n" + delivery.ToString("dd.MM.yyyy HH:mm");
        }
    }
}
