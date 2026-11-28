using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWFuelVaultWindow : MonoBehaviour
    {
        private static readonly Color Amber = new Color(1f, 0.53f, 0.11f, 1f);
        private static readonly Color Cyan = new Color(0.22f, 0.86f, 1f, 1f);
        private static readonly Color Pale = new Color(0.92f, 0.95f, 0.91f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.021f, 0.03f, 0.995f);

        private DLWImperialStorageService service;
        private DLWPlayerCapsuleController player;
        private TMP_Text amount;
        private TMP_Text capacity;
        private TMP_Text delivery;
        private float nextRefreshAt;

        internal bool IsOpen => gameObject.activeSelf;

        internal static DLWFuelVaultWindow Create(RectTransform parent, DLWImperialStorageService storageService,
            DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "FuelVaultWindow", Dark, Amber);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            DLWFuelVaultWindow window = background.gameObject.AddComponent<DLWFuelVaultWindow>();
            window.service = storageService;
            window.player = capsule;
            window.Build(background.rectTransform);
            if (storageService != null)
                storageService.Changed += window.Refresh;
            background.gameObject.SetActive(false);
            return window;
        }

        private void OnDestroy()
        {
            if (service != null)
                service.Changed -= Refresh;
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
            Image header = DLWMarketUi.CreatePanel(root, "Header", new Color(0.045f, 0.03f, 0.02f, 1f), Amber);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.035f, 0.82f), new Vector2(0.965f, 0.955f));
            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title",
                "СТРАТЕГИЧЕСКОЕ ХРАНИЛИЩЕ ТОПЛИВА", 30f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.025f, 0.48f), new Vector2(0.78f, 0.9f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(header.rectTransform, "Subtitle",
                "СЕКТОР 3 · РАСХОДУЕМЫЕ ТОПЛИВНЫЕ ЯЧЕЙКИ · СТРАТЕГИЧЕСКИЙ РЕЗЕРВ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.026f, 0.1f), new Vector2(0.78f, 0.48f));
            subtitle.color = Amber;
            Button close = DLWMarketUi.CreateButton(header.rectTransform, "Close", "×",
                new Color(0.17f, 0.055f, 0.03f, 1f), new Color(1f, 0.45f, 0.28f, 1f), Close, 31f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.92f, 0.18f), new Vector2(0.98f, 0.82f));

            Image card = DLWMarketUi.CreatePanel(root, "FuelReserve", new Color(0.018f, 0.045f, 0.05f, 1f), Amber);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.76f));
            Image icon = DLWMarketUi.CreateImage(card.rectTransform, "FuelCellIcon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.055f, 0.15f), new Vector2(0.46f, 0.88f));
            icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_fuel_gas_concentrate_manual_v19");
            icon.preserveAspect = true;
            TMP_Text name = DLWMarketUi.CreateText(card.rectTransform, "Name", "ТОПЛИВНЫЕ ЯЧЕЙКИ", 23f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.94f, 0.86f));
            name.color = Amber;
            amount = DLWMarketUi.CreateText(card.rectTransform, "Amount", "0 ЕД.", 58f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(amount.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.94f, 0.72f));
            amount.color = Pale;
            capacity = DLWMarketUi.CreateText(card.rectTransform, "Capacity", string.Empty, 18f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(capacity.rectTransform, new Vector2(0.5f, 0.27f), new Vector2(0.94f, 0.46f));
            capacity.color = Cyan;
            TMP_Text rule = DLWMarketUi.CreateText(card.rectTransform, "Rule",
                "Каждая единица топлива является расходником. Запас уменьшается при работе двигателей и энергетических систем.",
                16f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            DLWMarketUi.SetAnchors(rule.rectTransform, new Vector2(0.5f, 0.08f), new Vector2(0.94f, 0.27f));
            rule.color = new Color(Pale.r, Pale.g, Pale.b, 0.82f);

            delivery = DLWMarketUi.CreateText(root, "Delivery", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(delivery.rectTransform, new Vector2(0.12f, 0.09f), new Vector2(0.88f, 0.2f));
            delivery.color = Amber;
        }

        private void Refresh()
        {
            if (service == null || amount == null)
                return;
            DLWStorageCompartmentState reserve = service.WaterReserve;
            int fuel = reserve.GetAmount(DLWSalvageInventoryState.FuelGasConcentrateResourceId);
            amount.text = fuel.ToString("N0") + " ЕД.";
            capacity.text = "ВМЕСТИМОСТЬ ТОПЛИВА · БЕЗ ОГРАНИЧЕНИЯ";
            DLWStorageOperationRecord last = null;
            for (int i = 0; i < service.Operations.Count; i++)
            {
                if (service.Operations[i].destinationStorageId == DLWImperialStorageCatalog.WaterResourceVaultId)
                {
                    last = service.Operations[i];
                    break;
                }
            }
            if (last != null && last.occurredUtcTicks > 0)
            {
                DateTime time = new DateTime(last.occurredUtcTicks, DateTimeKind.Utc).ToLocalTime();
                delivery.text = "ПОСЛЕДНЯЯ ПОСТАВКА · " + time.ToString("dd.MM.yyyy HH:mm") +
                    "   ·   МАРШРУТ 31 → ARGUS CRYO → ARGUS FERRUM → 11 → 3";
            }
            else
            {
                delivery.text = "ОЖИДАНИЕ ПЕРВОЙ ПОСТАВКИ · МАРШРУТ 31 → ARGUS CRYO → ARGUS FERRUM → 11 → 3";
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWOxygenVaultWindow : MonoBehaviour
    {
        private static readonly Color Cyan = new Color(0.18f, 0.9f, 1f, 1f);
        private static readonly Color Pale = new Color(0.92f, 0.97f, 1f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.025f, 0.042f, 0.995f);

        private DLWImperialStorageService service;
        private DLWPlayerCapsuleController player;
        private TMP_Text amount;
        private TMP_Text synchronization;
        private TMP_Text delivery;
        private float nextRefreshAt;

        internal bool IsOpen => gameObject.activeSelf;

        internal static DLWOxygenVaultWindow Create(RectTransform parent,
            DLWImperialStorageService storageService, DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "OxygenVaultWindow", Dark, Cyan);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            DLWOxygenVaultWindow window = background.gameObject.AddComponent<DLWOxygenVaultWindow>();
            window.service = storageService;
            window.player = capsule;
            window.Build(background.rectTransform);
            if (storageService != null)
                storageService.Changed += window.Refresh;
            background.gameObject.SetActive(false);
            return window;
        }

        private void OnDestroy()
        {
            if (service != null) service.Changed -= Refresh;
            if (IsOpen) player?.SetMovementLocked(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (Time.unscaledTime < nextRefreshAt) return;
            nextRefreshAt = Time.unscaledTime + 0.5f;
            Refresh();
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
            Image header = DLWMarketUi.CreatePanel(root, "Header", new Color(0.01f, 0.055f, 0.08f, 1f), Cyan);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.035f, 0.82f), new Vector2(0.965f, 0.955f));
            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title",
                "ИМПЕРСКОЕ ХРАНИЛИЩЕ КИСЛОРОДА", 30f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.025f, 0.48f), new Vector2(0.78f, 0.9f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(header.rectTransform, "Subtitle",
                "СЕКТОР 3 · АТМОСФЕРНЫЙ РЕЗЕРВ ДЛЯ ЭКСПАНСИИ И КОЛОНИЗАЦИИ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.026f, 0.1f), new Vector2(0.72f, 0.48f));
            subtitle.color = Cyan;
            synchronization = DLWMarketUi.CreateText(header.rectTransform, "Sync", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(synchronization.rectTransform, new Vector2(0.66f, 0.13f), new Vector2(0.91f, 0.84f));
            synchronization.color = Cyan;
            Button close = DLWMarketUi.CreateButton(header.rectTransform, "Close", "×",
                new Color(0.16f, 0.055f, 0.04f, 1f), new Color(1f, 0.42f, 0.29f, 1f), Close, 31f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.90f, 0.04f), new Vector2(0.995f, 0.96f));

            Image card = DLWMarketUi.CreatePanel(root, "OxygenReserve", new Color(0.012f, 0.05f, 0.075f, 1f), Cyan);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(0.12f, 0.24f), new Vector2(0.88f, 0.76f));
            Image icon = DLWMarketUi.CreateImage(card.rectTransform, "OxygenIcon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.055f, 0.15f), new Vector2(0.46f, 0.88f));
            icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_compressed_oxygen_manual_v10");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text name = DLWMarketUi.CreateText(card.rectTransform, "Name", "СЖАТЫЙ КИСЛОРОД", 23f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.5f, 0.72f), new Vector2(0.94f, 0.86f));
            name.color = Cyan;
            amount = DLWMarketUi.CreateText(card.rectTransform, "Amount", "0 ЕД.", 58f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(amount.rectTransform, new Vector2(0.5f, 0.45f), new Vector2(0.94f, 0.72f));
            amount.color = Pale;
            TMP_Text capacity = DLWMarketUi.CreateText(card.rectTransform, "Capacity",
                "ВМЕСТИМОСТЬ · БЕЗ ОГРАНИЧЕНИЯ", 18f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(capacity.rectTransform, new Vector2(0.5f, 0.27f), new Vector2(0.94f, 0.46f));
            capacity.color = Cyan;
            TMP_Text rule = DLWMarketUi.CreateText(card.rectTransform, "Rule",
                "Стратегический запас дыхательной смеси хранится отдельно от воды и топлива.",
                16f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            DLWMarketUi.SetAnchors(rule.rectTransform, new Vector2(0.5f, 0.08f), new Vector2(0.94f, 0.27f));
            rule.color = new Color(Pale.r, Pale.g, Pale.b, 0.82f);

            delivery = DLWMarketUi.CreateText(root, "Delivery", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(delivery.rectTransform, new Vector2(0.12f, 0.09f), new Vector2(0.88f, 0.2f));
            delivery.color = Cyan;
        }

        private void Refresh()
        {
            if (service == null || amount == null) return;
            int oxygen = service.OxygenReserve.GetAmount(DLWSalvageInventoryState.CompressedOxygenResourceId);
            amount.text = oxygen.ToString("N0") + " ЕД.";
            synchronization.text = DLWOnlineImperialStorageRuntime.IsOxygenFresh ? "ЖИВОЙ МИР" : "ЛОКАЛЬНЫЙ КЭШ";
            DLWStorageOperationRecord last = null;
            for (int i = 0; i < service.Operations.Count; i++)
            {
                if (service.Operations[i].destinationStorageId != DLWImperialStorageCatalog.OxygenResourceVaultId)
                    continue;
                last = service.Operations[i];
                break;
            }
            if (last != null && last.occurredUtcTicks > 0)
            {
                DateTime time = new DateTime(last.occurredUtcTicks, DateTimeKind.Utc).ToLocalTime();
                delivery.text = "ПОСЛЕДНЯЯ ПОСТАВКА · " + time.ToString("dd.MM.yyyy HH:mm") +
                    "   ·   ЗАВОД 11 → ХРАНИЛИЩЕ 3";
            }
            else delivery.text = "ОЖИДАНИЕ ПЕРВОЙ ПОСТАВКИ · ЗАВОД 11 → ХРАНИЛИЩЕ 3";
        }
    }
}
