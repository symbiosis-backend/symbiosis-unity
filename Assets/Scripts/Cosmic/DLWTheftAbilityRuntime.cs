using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWTheftAbilityRuntime : MonoBehaviour
    {
        private const string ShadowSectorLocationId = "34";
        private const float ScanRange = 1200f;
        private const int InventorySlotCount = 8;

        private static readonly Color Dark = new Color(0.006f, 0.015f, 0.025f, 0.985f);
        private static readonly Color Panel = new Color(0.025f, 0.035f, 0.055f, 0.995f);
        private static readonly Color Violet = new Color(0.72f, 0.26f, 0.92f, 1f);
        private static readonly Color Cyan = new Color(0.18f, 0.88f, 1f, 1f);
        private static readonly Color Gold = new Color(1f, 0.67f, 0.2f, 1f);
        private static readonly Color Red = new Color(1f, 0.32f, 0.27f, 1f);

        private RectTransform safeArea;
        private RectTransform layer;
        private DLWPlayerCapsuleController player;
        private RectTransform playerRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button abilitiesButton;
        private TMP_Text abilitiesButtonLabel;
        private GameObject abilitiesPanel;
        private Button scanButton;
        private TMP_Text abilityStatus;
        private GameObject modalBlocker;
        private GameObject inventoryWindow;
        private Button inventoryCloseButton;
        private TMP_Text inventoryTitle;
        private TMP_Text inventoryStatus;
        private readonly Button[] slotButtons = new Button[InventorySlotCount];
        private readonly TMP_Text[] slotLabels = new TMP_Text[InventorySlotCount];
        private DLWTheftInventorySnapshot currentInventory;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;
        private string boundScene = string.Empty;
        private string scannedTargetName = string.Empty;
        private bool scanning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWTheftAbilityRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_TheftAbilityRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWTheftAbilityRuntime>();
        }

        private void Awake()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            BeginBinding(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CancelScanning(false);
            RestoreControls();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BeginBinding(scene);

        private void BeginBinding(Scene scene)
        {
            StopAllCoroutines();
            CancelScanning(false);
            RestoreControls();
            boundScene = scene.name;
            safeArea = null;
            layer = null;
            player = null;
            playerRect = null;
            abilitiesButton = null;
            abilitiesPanel = null;
            modalBlocker = null;
            inventoryWindow = null;
            currentInventory = null;
            scannedTargetName = string.Empty;
            StartCoroutine(BindWhenReady(scene.name));
        }

        private IEnumerator BindWhenReady(string sceneName)
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
                for (int index = 0; index < rects.Length; index++)
                    if (rects[index] != null && rects[index].gameObject.scene.name == sceneName &&
                        rects[index].name == "SafeArea") { safeArea = rects[index]; break; }
                DLWPlayerCapsuleController[] players =
                    FindObjectsByType<DLWPlayerCapsuleController>(FindObjectsInactive.Exclude);
                for (int index = 0; index < players.Length; index++)
                    if (players[index] != null && players[index].gameObject.scene.name == sceneName)
                    { player = players[index]; break; }
                if (safeArea != null && player != null) break;
                yield return null;
            }
            if (safeArea == null || player == null || boundScene != sceneName) yield break;
            playerRect = player.transform as RectTransform;
            RectTransform world = playerRect != null ? playerRect.parent as RectTransform : null;
            zoom = world != null ? world.GetComponent<DLWOrbitalZoomController>() : null;
            transit = world != null ? world.GetComponent<DLWOrbitalTransitSystem>() : null;
            BuildInterface();
        }

        private void Update()
        {
            if (abilitiesButton == null) return;
            bool worldAvailable = DLWOnlineWorldRuntime.HasBoundRealtimeLocation &&
                DLWOnlineWorldRuntime.CurrentLocationId == ShadowSectorLocationId;
            worldAvailable &= DLWOnlineCharacterRosterService.TryGetActive(out var character) &&
                character.cargoScannerUnlocked;
            bool menuOpen = DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen;
            if (!worldAvailable || menuOpen)
            {
                if (scanning) CancelScanning(false);
                CloseAbilities();
            }
            worldAvailable &= !menuOpen;
            abilitiesButton.gameObject.SetActive(worldAvailable);
            abilitiesButton.interactable = worldAvailable && !DLWTheftOnlineRuntime.IsBusy &&
                (modalBlocker == null || !modalBlocker.activeSelf);
            if (scanButton != null)
                scanButton.interactable = DLWOnlineWorldRuntime.HasFreshServerSnapshot &&
                    !DLWTheftOnlineRuntime.IsBusy && !scanning;
            if (inventoryCloseButton != null)
                inventoryCloseButton.interactable = !DLWTheftOnlineRuntime.IsBusy;
        }

        private void BuildInterface()
        {
            layer = new GameObject("TheftAbilityScreenLayer", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster)).GetComponent<RectTransform>();
            layer.SetParent(safeArea, false);
            DLWMarketUi.Stretch(layer, Vector2.zero, Vector2.zero);
            Canvas canvas = layer.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 365;

            abilitiesButton = DLWMarketUi.CreateButton(layer, "AbilitiesButton", "СПОСОБНОСТИ",
                new Color(0.11f, 0.025f, 0.16f, 0.98f), Violet, ToggleAbilities, 16f);
            DLWMarketUi.SetAnchors(abilitiesButton.image.rectTransform,
                new Vector2(0.75f, 0.018f), new Vector2(0.9f, 0.082f));
            abilitiesButtonLabel = abilitiesButton.GetComponentInChildren<TMP_Text>();
            abilitiesButton.gameObject.SetActive(false);
            BuildAbilitiesPanel();
            BuildInventoryWindow();
        }

        private void BuildAbilitiesPanel()
        {
            Image panel = DLWMarketUi.CreatePanel(layer, "AbilitiesPanel", Dark, Violet);
            abilitiesPanel = panel.gameObject;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.35f, 0.105f), new Vector2(0.65f, 0.39f));
            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title", "БОРТОВЫЕ СПОСОБНОСТИ", 23f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.94f));
            title.color = Violet;
            scanButton = DLWMarketUi.CreateButton(panel.rectTransform, "CargoScanner", "СКАНЕР ТРЮМА",
                new Color(0.025f, 0.2f, 0.24f, 1f), Cyan, BeginScanning, 19f);
            DLWMarketUi.SetAnchors(scanButton.image.rectTransform,
                new Vector2(0.12f, 0.43f), new Vector2(0.88f, 0.68f));
            abilityStatus = DLWMarketUi.CreateText(panel.rectTransform, "Status",
                "Включите сканер, затем выберите объект в мире.", 14f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(abilityStatus.rectTransform,
                new Vector2(0.08f, 0.13f), new Vector2(0.82f, 0.37f));
            abilityStatus.color = new Color(0.75f, 0.85f, 0.92f, 1f);
            Button close = DLWMarketUi.CreateButton(panel.rectTransform, "Close", "×",
                new Color(0.25f, 0.04f, 0.08f, 1f), Red, CloseAbilities, 22f);
            DLWMarketUi.SetAnchors(close.image.rectTransform,
                new Vector2(0.84f, 0.08f), new Vector2(0.95f, 0.28f));
            abilitiesPanel.SetActive(false);
        }

        private void BuildInventoryWindow()
        {
            Image blocker = DLWMarketUi.CreateImage(layer, "TheftModalBlocker", new Color(0f, 0f, 0f, 0.72f));
            blocker.raycastTarget = true;
            DLWMarketUi.Stretch(blocker.rectTransform, Vector2.zero, Vector2.zero);
            modalBlocker = blocker.gameObject;
            Image overlay = DLWMarketUi.CreatePanel(blocker.rectTransform, "ScannedInventoryWindow", Dark, Cyan);
            overlay.raycastTarget = true;
            inventoryWindow = overlay.gameObject;
            DLWGameplayModalGuard.Attach(inventoryWindow);
            DLWMarketUi.SetAnchors(overlay.rectTransform, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
            inventoryTitle = DLWMarketUi.CreateText(overlay.rectTransform, "Title", "СКАНИРОВАННЫЙ ТРЮМ", 28f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(inventoryTitle.rectTransform,
                new Vector2(0.045f, 0.88f), new Vector2(0.78f, 0.96f));
            inventoryTitle.color = Cyan;
            TMP_Text hint = DLWMarketUi.CreateText(overlay.rectTransform, "Hint",
                "Нажмите на заполненный слот, чтобы похитить 1 единицу груза.", 15f,
                FontStyles.Normal, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(hint.rectTransform,
                new Vector2(0.045f, 0.81f), new Vector2(0.8f, 0.87f));
            hint.color = new Color(0.7f, 0.82f, 0.88f, 1f);
            inventoryCloseButton = DLWMarketUi.CreateButton(overlay.rectTransform, "Close", "ЗАКРЫТЬ",
                new Color(0.25f, 0.04f, 0.08f, 1f), Red, CloseInventory, 16f);
            DLWMarketUi.SetAnchors(inventoryCloseButton.image.rectTransform,
                new Vector2(0.82f, 0.895f), new Vector2(0.96f, 0.96f));

            for (int index = 0; index < InventorySlotCount; index++)
            {
                int captured = index;
                int column = index % 4;
                int row = index / 4;
                float left = 0.045f + column * 0.238f;
                float top = row == 0 ? 0.76f : 0.48f;
                slotButtons[index] = DLWMarketUi.CreateButton(overlay.rectTransform, "TargetSlot_" + index,
                    string.Empty, Panel, Violet, () => StealSlot(captured), 15f);
                DLWMarketUi.SetAnchors(slotButtons[index].image.rectTransform,
                    new Vector2(left, top - 0.22f), new Vector2(left + 0.205f, top));
                slotLabels[index] = slotButtons[index].GetComponentInChildren<TMP_Text>();
            }
            inventoryStatus = DLWMarketUi.CreateText(overlay.rectTransform, "Status", string.Empty, 16f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(inventoryStatus.rectTransform,
                new Vector2(0.08f, 0.09f), new Vector2(0.92f, 0.18f));
            inventoryStatus.color = Gold;
            inventoryWindow.SetActive(false);
            modalBlocker.SetActive(false);
        }

        private void ToggleAbilities()
        {
            if (modalBlocker != null && modalBlocker.activeSelf) return;
            if (scanning)
            {
                CancelScanning(true);
                return;
            }
            abilitiesPanel.SetActive(!abilitiesPanel.activeSelf);
            if (abilitiesPanel.activeSelf)
            {
                abilityStatus.text = "Включите сканер, затем выберите объект в мире.";
                abilityStatus.color = new Color(0.75f, 0.85f, 0.92f, 1f);
                abilitiesPanel.transform.SetAsLastSibling();
            }
        }

        private void CloseAbilities()
        {
            if (abilitiesPanel != null) abilitiesPanel.SetActive(false);
        }

        private void BeginScanning()
        {
            if (!DLWOnlineWorldRuntime.HasFreshServerSnapshot)
            {
                abilityStatus.text = "НЕТ СВЕЖЕЙ СВЯЗИ С ONLINE-МИРОМ";
                abilityStatus.color = Red;
                return;
            }
            if (!DLWWorldInteractionSelection.SetInterceptor(this, HandleScannedTarget))
            {
                abilityStatus.text = "ДРУГОЙ РЕЖИМ ВЫБОРА УЖЕ АКТИВЕН";
                abilityStatus.color = Red;
                return;
            }
            DLWWorldInteractionSelection.Clear();
            scanning = true;
            abilitiesPanel.SetActive(false);
            SetAbilitiesButtonText("СКАНЕР: ВЫБЕРИТЕ ЦЕЛЬ");
        }

        private bool HandleScannedTarget(DLWWorldInteractionTarget target)
        {
            if (!scanning) return false;
            if (target.Kind != DLWInteractionTargetKind.Npc)
            {
                SetAbilitiesButtonText("СКАНЕР: НУЖЕН ОБЪЕКТ");
                return true;
            }
            float distance = playerRect != null && target.PositionRoot != null
                ? Vector2.Distance(playerRect.anchoredPosition, target.PositionRoot.anchoredPosition)
                : float.MaxValue;
            if (distance > ScanRange)
            {
                SetAbilitiesButtonText("СКАНЕР: ЦЕЛЬ ДАЛЕКО");
                return true;
            }
            scannedTargetName = target.DisplayName;
            scanning = false;
            DLWWorldInteractionSelection.ClearInterceptor(this);
            SetAbilitiesButtonText("СКАНИРОВАНИЕ…");
            if (!DLWTheftOnlineRuntime.TryScan(target.TargetId, FinishScan))
            {
                ShowAbilityError("НЕТ СВЕЖЕЙ СВЯЗИ С ONLINE-МИРОМ");
            }
            return true;
        }

        private void FinishScan(DLWTheftActionResponse response)
        {
            SetAbilitiesButtonText("СПОСОБНОСТИ");
            if (response == null || !response.success || response.inventory == null)
            {
                ShowAbilityError(ResolveError(response != null ? response.error : "scan-failed"));
                return;
            }
            currentInventory = response.inventory;
            CloseAbilities();
            DLWWorldInteractionSelection.Clear();
            inventoryTitle.text = "СКАНИРОВАННЫЙ ТРЮМ  ·  " + scannedTargetName;
            inventoryStatus.text = "СКАН ЗАВЕРШЁН · ВЫБЕРИТЕ ГРУЗ";
            inventoryStatus.color = Cyan;
            RefreshSlots();
            modalBlocker.SetActive(true);
            inventoryWindow.SetActive(true);
            modalBlocker.transform.SetAsLastSibling();
            CaptureControls();
        }

        private void StealSlot(int slotIndex)
        {
            if (currentInventory == null || DLWTheftOnlineRuntime.IsBusy) return;
            inventoryStatus.text = "ПОПЫТКА КРАЖИ…";
            inventoryStatus.color = Gold;
            SetSlotsInteractable(false);
            if (!DLWTheftOnlineRuntime.TrySteal(currentInventory.scanId, slotIndex, FinishSteal))
            {
                inventoryStatus.text = "НЕТ СВЕЖЕЙ СВЯЗИ С ONLINE-МИРОМ";
                inventoryStatus.color = Red;
                RefreshSlots();
            }
        }

        private void FinishSteal(DLWTheftActionResponse response)
        {
            if (response == null || !response.success)
            {
                string error = response != null ? response.error : "steal-failed";
                if (error == "scan-expired" || error == "inventory-changed-rescan" ||
                    error == "target-out-of-steal-range")
                {
                    InvalidateScan(ResolveError(error));
                    return;
                }
                inventoryStatus.text = ResolveError(error);
                inventoryStatus.color = Red;
                if (error == "steal-cooldown")
                    StartCoroutine(ResumeSlotsAfterCooldown(response != null ? response.retryAfterMs : 650));
                else
                    RefreshSlots();
                return;
            }
            currentInventory = response.inventory;
            inventoryStatus.text = "УКРАДЕНО: " +
                DLWSalvageInventoryState.GetResourceDisplayName(response.resourceId) + "  ×" + response.stolenAmount;
            inventoryStatus.color = new Color(0.38f, 1f, 0.62f, 1f);
            RefreshSlots();
        }

        private void RefreshSlots()
        {
            for (int index = 0; index < InventorySlotCount; index++)
            {
                string resourceId = currentInventory != null && currentInventory.resourceIds != null &&
                    index < currentInventory.resourceIds.Length ? currentInventory.resourceIds[index] : string.Empty;
                int amount = currentInventory != null && currentInventory.amounts != null &&
                    index < currentInventory.amounts.Length ? Mathf.Max(0, currentInventory.amounts[index]) : 0;
                bool occupied = amount > 0 && !string.IsNullOrWhiteSpace(resourceId);
                slotLabels[index].text = occupied
                    ? "СЛОТ " + (index + 1) + "\n" + DLWSalvageInventoryState.GetResourceDisplayName(resourceId) +
                      "\n×" + amount + "\nУКРАСТЬ 1"
                    : "СЛОТ " + (index + 1) + "\nПУСТО";
                slotLabels[index].color = occupied ? Color.white : new Color(0.45f, 0.52f, 0.58f, 1f);
                slotButtons[index].interactable = occupied && !DLWTheftOnlineRuntime.IsBusy;
            }
        }

        private void SetSlotsInteractable(bool value)
        {
            for (int index = 0; index < slotButtons.Length; index++)
                if (slotButtons[index] != null) slotButtons[index].interactable = value;
        }

        private void CloseInventory()
        {
            if (DLWTheftOnlineRuntime.IsBusy) return;
            if (inventoryWindow != null) inventoryWindow.SetActive(false);
            if (modalBlocker != null) modalBlocker.SetActive(false);
            currentInventory = null;
            RestoreControls();
        }

        private void CancelScanning(bool showPanel)
        {
            scanning = false;
            DLWWorldInteractionSelection.ClearInterceptor(this);
            SetAbilitiesButtonText("СПОСОБНОСТИ");
            if (showPanel && abilitiesPanel != null)
            {
                abilitiesPanel.SetActive(true);
                abilityStatus.text = "СКАНИРОВАНИЕ ОТМЕНЕНО";
                abilityStatus.color = Gold;
                abilitiesPanel.transform.SetAsLastSibling();
            }
        }

        private void ShowAbilityError(string message)
        {
            SetAbilitiesButtonText("СПОСОБНОСТИ");
            if (abilitiesPanel == null || abilityStatus == null) return;
            abilitiesPanel.SetActive(true);
            abilityStatus.text = message;
            abilityStatus.color = Red;
            abilitiesPanel.transform.SetAsLastSibling();
        }

        private void InvalidateScan(string message)
        {
            if (inventoryWindow != null) inventoryWindow.SetActive(false);
            if (modalBlocker != null) modalBlocker.SetActive(false);
            currentInventory = null;
            RestoreControls();
            ShowAbilityError(message);
        }

        private IEnumerator ResumeSlotsAfterCooldown(int retryAfterMs)
        {
            float wait = Mathf.Clamp(retryAfterMs / 1000f, 0.1f, 2f);
            float until = Time.unscaledTime + wait;
            while (Time.unscaledTime < until)
            {
                inventoryStatus.text = "МАНИПУЛЯТОР: " + Mathf.CeilToInt(until - Time.unscaledTime) + " С";
                yield return null;
            }
            inventoryStatus.text = "МАНИПУЛЯТОР ГОТОВ";
            inventoryStatus.color = Cyan;
            RefreshSlots();
        }

        private void SetAbilitiesButtonText(string value)
        {
            if (abilitiesButtonLabel != null) abilitiesButtonLabel.text = value;
        }

        private void CaptureControls()
        {
            if (controlsCaptured || player == null) return;
            controlsCaptured = true;
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            player.HoldPosition();
            player.SetMovementLocked(true);
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured) return;
            controlsCaptured = false;
            if (player != null) player.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
        }

        private static string ResolveError(string error)
        {
            switch (error)
            {
                case "target-not-scannable": return "У ОБЪЕКТА НЕТ ДОСТУПНОГО ДЛЯ СКАНА ТРЮМА";
                case "target-out-of-scan-range": return "ПОДЛЕТИТЕ БЛИЖЕ ДЛЯ СКАНИРОВАНИЯ";
                case "target-out-of-steal-range": return "ЦЕЛЬ УШЛА ИЗ ЗОНЫ КРАЖИ";
                case "inventory-changed-rescan": return "ГРУЗ ИЗМЕНИЛСЯ · НУЖНО СКАНИРОВАТЬ СНОВА";
                case "scan-expired": return "РЕЗУЛЬТАТ СКАНА УСТАРЕЛ";
                case "slot-empty": return "ЭТОТ СЛОТ УЖЕ ПУСТ";
                case "cargo-full-or-unavailable": return "В ВАШЕМ КОРАБЛЕ НЕТ МЕСТА ДЛЯ ГРУЗА";
                case "steal-cooldown": return "МАНИПУЛЯТОР ПЕРЕЗАРЯЖАЕТСЯ";
                case "world-connection-stale": return "ONLINE-СВЯЗЬ УСТАРЕЛА";
                case "connection-error": return "НЕТ СОЕДИНЕНИЯ С СЕРВЕРОМ";
                default: return "ОПЕРАЦИЯ НЕ ВЫПОЛНЕНА";
            }
        }
    }
}
