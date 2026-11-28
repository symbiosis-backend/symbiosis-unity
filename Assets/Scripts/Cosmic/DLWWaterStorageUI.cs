using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWWaterResourceVaultWindow : MonoBehaviour
    {
        private static readonly string[] ResourceIds =
        {
            DLWSalvageInventoryState.PurifiedTechnicalWaterResourceId,
            DLWSalvageInventoryState.AmmoniaRefrigerantResourceId
        };

        private static readonly string[] IconPaths =
        {
            "DynastyLegacy/dlw_icon_purified_water_v1",
            "DynastyLegacy/dlw_icon_ammonia_refrigerant_manual_v31"
        };

        private static readonly Color Cyan = new Color(0.18f, 0.88f, 1f, 1f);
        private static readonly Color Blue = new Color(0.28f, 0.64f, 1f, 1f);
        private static readonly Color Lime = new Color(0.78f, 1f, 0.48f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.7f, 0.22f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.96f, 1f, 1f);
        private static readonly Color Dark = new Color(0.006f, 0.024f, 0.043f, 0.995f);

        private readonly TMP_Text[] amountTexts = new TMP_Text[ResourceIds.Length];
        private readonly TMP_Text[] availabilityTexts = new TMP_Text[ResourceIds.Length];
        private DLWImperialStorageService service;
        private DLWPlayerCapsuleController player;
        private TMP_Text summaryText;
        private TMP_Text deliveryText;
        private TMP_Text synchronizationText;
        private float nextRefreshAt;

        internal bool IsOpen => gameObject.activeSelf;

        internal static DLWWaterResourceVaultWindow Create(RectTransform parent,
            DLWImperialStorageService storageService, DLWPlayerCapsuleController capsule)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "WaterResourceVaultWindow", Dark, Cyan);
            DLWGameplayModalGuard.Attach(background.gameObject);
            DLWMarketUi.Stretch(background.rectTransform, Vector2.zero, Vector2.zero);
            DLWWaterResourceVaultWindow window = background.gameObject.AddComponent<DLWWaterResourceVaultWindow>();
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
            Image header = DLWMarketUi.CreatePanel(root, "Header", new Color(0.01f, 0.055f, 0.075f, 1f), Cyan);
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(0.025f, 0.82f), new Vector2(0.975f, 0.965f));
            TMP_Text title = DLWMarketUi.CreateText(header.rectTransform, "Title", "ВОДНЫЙ РЕЗЕРВ И ТЕХНИЧЕСКИЕ ЖИДКОСТИ",
                30f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.025f, 0.45f), new Vector2(0.62f, 0.88f));
            title.color = Pale;
            TMP_Text subtitle = DLWMarketUi.CreateText(header.rectTransform, "Subtitle",
                "ИМПЕРСКОЕ ХРАНИЛИЩЕ №3  ·  ПОСТАВКИ ИЗ ЛЕДЯНЫХ РЕЗЕРВУАРОВ №31", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(subtitle.rectTransform, new Vector2(0.026f, 0.1f), new Vector2(0.62f, 0.46f));
            subtitle.color = Gold;
            synchronizationText = DLWMarketUi.CreateText(header.rectTransform, "Sync", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(synchronizationText.rectTransform, new Vector2(0.65f, 0.08f), new Vector2(0.88f, 0.93f));
            DLWPhoneHudStyle.ReadingText(synchronizationText);
            synchronizationText.color = Cyan;
            Button close = DLWMarketUi.CreateButton(header.rectTransform, "Close", "×",
                new Color(0.16f, 0.055f, 0.04f, 1f), new Color(1f, 0.42f, 0.29f, 1f), Close, 31f);
            DLWMarketUi.SetAnchors(close.image.rectTransform, new Vector2(0.90f, 0.04f), new Vector2(0.995f, 0.96f));

            for (int i = 0; i < ResourceIds.Length; i++)
                BuildResourceCard(root, i);

            Image footer = DLWMarketUi.CreatePanel(root, "Footer", new Color(0.01f, 0.047f, 0.06f, 1f), Cyan);
            DLWMarketUi.SetAnchors(footer.rectTransform, new Vector2(0.025f, 0.055f), new Vector2(0.975f, 0.205f));
            summaryText = DLWMarketUi.CreateText(footer.rectTransform, "Summary", string.Empty, 19f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(summaryText.rectTransform, new Vector2(0.025f, 0.18f), new Vector2(0.49f, 0.82f));
            summaryText.color = Pale;
            deliveryText = DLWMarketUi.CreateText(footer.rectTransform, "Delivery", string.Empty, 15f,
                FontStyles.Bold, TextAlignmentOptions.Right);
            DLWMarketUi.SetAnchors(deliveryText.rectTransform, new Vector2(0.48f, 0.18f), new Vector2(0.965f, 0.82f));
            deliveryText.color = Gold;
        }

        private void BuildResourceCard(RectTransform root, int index)
        {
            float left = 0.045f + index * 0.48f;
            Color accent = index == 0 ? Cyan : Lime;
            Image card = DLWMarketUi.CreatePanel(root, "WaterResource_" + ResourceIds[index],
                new Color(0.012f, 0.05f, 0.065f, 1f), accent);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(left, 0.245f), new Vector2(left + 0.43f, 0.77f));
            Image icon = DLWMarketUi.CreateImage(card.rectTransform, "Icon", Color.white);
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(0.24f, 0.48f), new Vector2(0.76f, 0.9f));
            icon.sprite = global::DownloadedResources.Load<Sprite>(IconPaths[index]);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            TMP_Text name = DLWMarketUi.CreateText(card.rectTransform, "Name",
                DLWSalvageInventoryState.GetResourceDisplayName(ResourceIds[index]), 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(0.05f, 0.34f), new Vector2(0.95f, 0.48f));
            name.color = accent;
            amountTexts[index] = DLWMarketUi.CreateText(card.rectTransform, "Amount", "0", 43f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(amountTexts[index].rectTransform, new Vector2(0.05f, 0.15f), new Vector2(0.95f, 0.35f));
            amountTexts[index].color = Pale;
            availabilityTexts[index] = DLWMarketUi.CreateText(card.rectTransform, "Availability", "НА СКЛАДЕ", 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(availabilityTexts[index].rectTransform, new Vector2(0.05f, 0.045f), new Vector2(0.95f, 0.16f));
            availabilityTexts[index].color = accent;
        }

        private void Refresh()
        {
            if (service == null || amountTexts[0] == null)
                return;
            DLWStorageCompartmentState reserve = service.WaterReserve;
            int total = 0;
            for (int i = 0; i < ResourceIds.Length; i++)
            {
                int amount = reserve.GetAmount(ResourceIds[i]);
                total += amount;
                amountTexts[i].text = amount.ToString("N0") + " ЕД.";
                availabilityTexts[i].text = amount > 0 ? "НАКОПЛЕНО" : "ПОСТАВОК ПОКА НЕТ";
                availabilityTexts[i].color = amount > 0 ? (i == 0 ? Cyan : Lime) :
                    new Color(0.55f, 0.68f, 0.74f, 1f);
            }
            synchronizationText.text = "ЛОКАЛЬНЫЙ РЕЕСТР РЕЗЕРВА  ·  СОХРАНЕНО";
            summaryText.text = "ОБЩИЙ ВОДНЫЙ РЕЗЕРВ  ·  " + total.ToString("N0") + " ЕД.\n" +
                "ВМЕСТИМОСТЬ  ·  БЕЗ ОГРАНИЧЕНИЯ";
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
                deliveryText.text = "ПОСЛЕДНЯЯ ПОСТАВКА  ·  " + time.ToString("dd.MM.yyyy HH:mm") +
                    "\nМАРШРУТ 31 → ARGUS CRYO → ARGUS FERRUM → 11 → 3";
            }
            else
            {
                deliveryText.text = "ОЖИДАНИЕ ПЕРВОЙ ПОСТАВКИ\nМАРШРУТ 31 → ARGUS CRYO → ARGUS FERRUM → 11 → 3";
            }
        }
    }
}
