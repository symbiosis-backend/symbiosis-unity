using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWPlayerConstructionBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

        private static void Ensure(Scene scene)
        {
            if (!DLWPlayerConstructionRuntime.IsSupportedScene(scene.name) ||
                UnityEngine.Object.FindAnyObjectByType<DLWPlayerConstructionRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_PlayerConstructionRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWPlayerConstructionRuntime>();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerConstructionRuntime : MonoBehaviour
    {
        private const string OutpostResourcePath = "DynastyLegacy/dlw_player_outpost_v3";
        private const float PlacementDistance = 1800f;
        private static readonly Vector2 FootprintHalfSize = new Vector2(470f, 470f);
        private static readonly Color ValidTint = new Color(0.25f, 1f, 0.52f, 0.58f);
        private static readonly Color InvalidTint = new Color(1f, 0.2f, 0.16f, 0.58f);
        private static readonly Color PendingTint = new Color(1f, 0.72f, 0.22f, 0.62f);

        private readonly List<RaycastResult> raycastResults = new List<RaycastResult>(12);
        private DLWSalvageInventoryState inventory;
        private DLWSalvageInventoryHud inventoryHud;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private RectTransform worldRoot;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private RectTransform ghostRoot;
        private Image ghostImage;
        private Canvas placementCanvas;
        private TMP_Text statusText;
        private Button confirmButton;
        private Button cancelButton;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;
        private bool placing;
        private bool requestPending;
        private bool currentValid;
        private bool inputArmed;
        private bool dragging;

        internal static bool IsSupportedScene(string sceneName)
        {
            // Тестовый режим строительства доступен в орбитальных сценах, кроме очищенного
            // сектора №20 и пока полностью пустой Пустоши. Сам запуск требует локальную
            // капсулу и свежий online snapshot.
            return !string.IsNullOrWhiteSpace(sceneName) &&
                sceneName != DynastyDistrictCatalog.PlanetarySpaceportScene &&
                sceneName != DynastyDistrictCatalog.WastelandScene;
        }

        internal static bool TryBeginOutpostPlacement(DLWSalvageInventoryState state,
            DLWSalvageInventoryHud hud, int slotIndex)
        {
            DLWPlayerConstructionRuntime runtime =
                UnityEngine.Object.FindAnyObjectByType<DLWPlayerConstructionRuntime>();
            return runtime != null && runtime.BeginOutpostPlacement(state, hud, slotIndex);
        }

        private bool BeginOutpostPlacement(DLWSalvageInventoryState state,
            DLWSalvageInventoryHud hud, int slotIndex)
        {
            if (placing || state == null || hud == null || !DLWOnlineWorldRuntime.HasFreshServerSnapshot ||
                state.GetSlotAmount(slotIndex) <= 0 ||
                state.GetSlotResourceId(slotIndex) != DLWSalvageInventoryState.OutpostBlueprintResourceId)
                return false;

            capsule = FindAnyObjectByType<DLWPlayerCapsuleController>();
            capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
            worldRoot = capsuleRect != null ? capsuleRect.parent as RectTransform : null;
            if (worldRoot == null)
                return false;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(OutpostResourcePath);
            if (sprite == null)
                return false;

            inventory = state;
            inventoryHud = hud;
            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;

            ghostRoot = new GameObject("OutpostPlacementGhost", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            ghostRoot.SetParent(worldRoot, false);
            ghostRoot.anchorMin = ghostRoot.anchorMax = ghostRoot.pivot = new Vector2(0.5f, 0.5f);
            ghostRoot.sizeDelta = new Vector2(1080f, 1080f);
            ghostRoot.anchoredPosition = capsuleRect.anchoredPosition + new Vector2(0f, 900f);
            ghostImage = ghostRoot.GetComponent<Image>();
            ghostImage.sprite = sprite;
            ghostImage.preserveAspect = true;
            ghostImage.raycastTarget = false;
            ghostRoot.SetAsLastSibling();
            capsuleRect.SetAsLastSibling();
            BuildPlacementUi();
            placing = true;
            requestPending = false;
            inputArmed = false;
            dragging = false;
            RefreshValidity();
            return true;
        }

        private RectTransform placementSafeArea;
        private Rect previousPlacementSafeArea;
        private Vector2 previousPlacementScreen;
        private void FitPlacementSafeArea()
        {
            if (placementSafeArea == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = Screen.safeArea;
            Vector2 screen = new Vector2(Screen.width, Screen.height);
            if (safe == previousPlacementSafeArea && screen == previousPlacementScreen) return;
            previousPlacementSafeArea = safe; previousPlacementScreen = screen;
            placementSafeArea.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            placementSafeArea.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            placementSafeArea.offsetMin = placementSafeArea.offsetMax = Vector2.zero;
        }

        private void BuildPlacementUi()
        {
            GameObject canvasObject = new GameObject("DLW_OutpostPlacementUI", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            placementCanvas = canvasObject.GetComponent<Canvas>();
            placementCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            placementCanvas.sortingOrder = 320;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            Stretch(canvasRect);
            placementSafeArea = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            placementSafeArea.SetParent(canvasRect, false);
            FitPlacementSafeArea();
            canvasRect = placementSafeArea;

            Image statusPanel = CreateImage(canvasRect, "PlacementStatus", new Color(0.01f, 0.04f, 0.045f, 0.94f));
            SetAnchors(statusPanel.rectTransform, new Vector2(0.25f, 0.89f), new Vector2(0.75f, 0.97f));
            statusPanel.raycastTarget = false;
            Outline outline = statusPanel.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.3f, 1f, 0.62f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);
            statusText = CreateText(statusPanel.rectTransform, "Status", string.Empty, 19f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(statusText.rectTransform);

            confirmButton = CreateButton(canvasRect, "ConfirmPlacement", "Построить форпост", ConfirmPlacement);
            confirmButton.image.color = new Color(.78f, 1f, .9f, 1f);
            SetAnchors(confirmButton.image.rectTransform, new Vector2(0.54f, 0.035f), new Vector2(0.755f, 0.16f));
            cancelButton = CreateButton(canvasRect, "CancelPlacement", "Отменить", CancelPlacement);
            SetAnchors(cancelButton.image.rectTransform, new Vector2(0.765f, 0.035f), new Vector2(0.965f, 0.16f));
        }

        private void Update()
        {
            FitPlacementSafeArea();
            if (!placing || ghostRoot == null || worldRoot == null)
                return;
            Touchscreen touch = Touchscreen.current;
            Mouse mouse = Mouse.current;
            bool touchPressed = touch != null && touch.primaryTouch.press.isPressed;
            bool mousePressed = mouse != null && mouse.leftButton.isPressed;
            if (!inputArmed)
            {
                if (!touchPressed && !mousePressed)
                    inputArmed = true;
                return;
            }
            if (requestPending)
                return;

            if (touch != null)
            {
                Vector2 position = touch.primaryTouch.position.ReadValue();
                if (touch.primaryTouch.press.wasPressedThisFrame && !IsOverScreenUi(position))
                {
                    dragging = true;
                    MoveGhost(position);
                }
                if (dragging && touch.primaryTouch.press.isPressed)
                    MoveGhost(position);
                if (dragging && touch.primaryTouch.press.wasReleasedThisFrame)
                {
                    MoveGhost(position);
                    dragging = false;
                    RefreshValidity();
                }
                if (touchPressed || touch.primaryTouch.press.wasReleasedThisFrame)
                    return;
            }

            if (mouse == null)
                return;
            Vector2 mousePosition = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && !IsOverScreenUi(mousePosition))
            {
                dragging = true;
                MoveGhost(mousePosition);
            }
            if (dragging && mouse.leftButton.isPressed)
                MoveGhost(mousePosition);
            if (dragging && mouse.leftButton.wasReleasedThisFrame)
            {
                MoveGhost(mousePosition);
                dragging = false;
                RefreshValidity();
            }
        }

        private void MoveGhost(Vector2 screenPosition)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(worldRoot, screenPosition, null, out Vector2 local))
                ghostRoot.anchoredPosition = local;
            RefreshValidity();
        }

        private void RefreshValidity()
        {
            Vector2 position = ghostRoot.anchoredPosition;
            currentValid = DLWOnlineWorldRuntime.HasFreshServerSnapshot && capsuleRect != null &&
                Math.Abs(position.x) <= 5000f && Math.Abs(position.y) <= 2600f &&
                Vector2.Distance(position, capsuleRect.anchoredPosition) <= PlacementDistance;
            if (currentValid)
            {
                DLWOrbitalObstacle[] obstacles = worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true);
                for (int i = 0; i < obstacles.Length; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle == null || !obstacle.IsActive)
                        continue;
                    RectTransform obstacleRect = obstacle.transform as RectTransform;
                    float largestSide = obstacleRect != null
                        ? Mathf.Max(Mathf.Abs(obstacleRect.rect.width), Mathf.Abs(obstacleRect.rect.height)) : 0f;
                    float clearance = obstacle.name.StartsWith("PlayerOutpost", StringComparison.Ordinal)
                        ? 430f : largestSide >= 500f ? 220f : 90f;
                    if (obstacle.OverlapsConstruction(position, FootprintHalfSize, clearance))
                    {
                        currentValid = false;
                        break;
                    }
                }
            }
            if (ghostImage != null)
                ghostImage.color = requestPending ? PendingTint : currentValid ? ValidTint : InvalidTint;
            if (confirmButton != null)
                confirmButton.interactable = currentValid && inputArmed && !dragging && !requestPending;
            if (statusText != null && !requestPending)
            {
                statusText.text = currentValid
                    ? dragging ? "МЕСТО СВОБОДНО  ·  ОТПУСТИТЕ, ЗАТЕМ ПОДТВЕРДИТЕ СТРОИТЕЛЬСТВО"
                        : "МЕСТО СВОБОДНО  ·  НАЖМИТЕ «ПОДТВЕРДИТЬ СТРОИТЕЛЬСТВО»"
                    : "УСТАНОВКА НЕВОЗМОЖНА  ·  ПРЕПЯТСТВИЕ, ГРАНИЦА ИЛИ СЛИШКОМ ДАЛЕКО";
                statusText.color = currentValid ? new Color(0.42f, 1f, 0.68f, 1f) :
                    new Color(1f, 0.38f, 0.28f, 1f);
            }
        }

        private void ConfirmPlacement()
        {
            if (!currentValid || ghostRoot == null)
                return;
            requestPending = true;
            confirmButton.interactable = false;
            cancelButton.interactable = false;
            statusText.text = "СЕРВЕР ПРОВЕРЯЕТ МЕСТО И РАЗВОРАЧИВАЕТ ФОРПОСТ...";
            statusText.color = new Color(1f, 0.76f, 0.3f, 1f);
            ghostImage.color = PendingTint;
            bool started = DLWOnlineWorldRuntime.TryPlaceOutpost(ghostRoot.anchoredPosition,
                ghostRoot.localEulerAngles.z, FinishPlacementRequest);
            if (!started)
                FinishPlacementRequest(false);
        }

        private void FinishPlacementRequest(bool accepted)
        {
            if (this == null)
                return;
            requestPending = false;
            if (accepted)
            {
                inventoryHud?.ShowNotice("ФОРПОСТ УСТАНОВЛЕН И ДОБАВЛЕН В ОБЩИЙ ОНЛАЙН-МИР",
                    new Color(0.32f, 1f, 0.62f, 1f));
                EndPlacement();
                return;
            }
            if (cancelButton != null) cancelButton.interactable = true;
            if (confirmButton != null) confirmButton.interactable = currentValid;
            if (statusText != null)
            {
                statusText.text = "СЕРВЕР ОТКЛОНИЛ МЕСТО  ·  ВЫБЕРИТЕ ДРУГУЮ ПОЗИЦИЮ";
                statusText.color = new Color(1f, 0.38f, 0.28f, 1f);
            }
            RefreshValidity();
        }

        private void CancelPlacement()
        {
            if (!requestPending)
                EndPlacement();
        }

        private void EndPlacement()
        {
            placing = false;
            requestPending = false;
            if (ghostRoot != null) Destroy(ghostRoot.gameObject);
            if (placementCanvas != null) Destroy(placementCanvas.gameObject);
            ghostRoot = null;
            ghostImage = null;
            placementCanvas = null;
            statusText = null;
            confirmButton = null;
            cancelButton = null;
            if (capsule != null) capsule.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
            capsule?.RefreshObstacles();
            inventory = null;
            inventoryHud = null;
        }

        private bool IsOverScreenUi(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;
            raycastResults.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screenPosition }, raycastResults);
            for (int i = 0; i < raycastResults.Count; i++)
            {
                GameObject hit = raycastResults[i].gameObject;
                if (hit != null && (worldRoot == null || !hit.transform.IsChildOf(worldRoot)))
                    return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (placing)
                EndPlacement();
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.transform.SetParent(parent, false);
            Image image = root.GetComponent<Image>();
            image.color = color;
            DLWPhoneHudStyle.LegacyImage(image); return image;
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
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action)
        {
            Image image = CreateImage(parent, name, new Color(0.22f, 0.065f, 0.045f, 0.98f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 16f, FontStyles.Bold, TextAlignmentOptions.Center);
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
