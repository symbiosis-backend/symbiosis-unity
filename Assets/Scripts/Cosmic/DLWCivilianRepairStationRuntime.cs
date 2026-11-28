using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWCivilianRepairStationRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1150f;
        private const float FullRepairDuration = 12.5f;
        private const float MinimumRepairDuration = 2.5f;
        private static readonly Vector2 ApproachOffset = new Vector2(0f, -1080f);
        private static readonly Vector2 GateOffset = new Vector2(0f, -680f);
        private static readonly Vector2 BerthOffset = new Vector2(0f, -40f);
        private static readonly Vector2 ExitOffset = new Vector2(0f, -1220f);
        private static readonly Color Cyan = new Color(0.16f, 0.88f, 1f, 1f);
        private static readonly Color Amber = new Color(1f, 0.58f, 0.16f, 1f);
        private static readonly Color Pale = new Color(0.9f, 0.96f, 0.98f, 1f);
        private static readonly Color Dark = new Color(0.008f, 0.026f, 0.038f, 0.985f);

        private RectTransform station;
        private RectTransform worldRoot;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private RectTransform capsuleRect;
        private RectTransform capsuleTrailRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Image stationImage;
        private Color stationBaseColor = Color.white;
        private GameObject prompt;
        private GameObject repairWindow;
        private Button repairButton;
        private TMP_Text repairButtonLabel;
        private TMP_Text promptHint;
        private TMP_Text shipName;
        private TMP_Text healthText;
        private TMP_Text repairStatus;
        private Image progressFill;
        private bool docking;
        private bool repairing;
        private bool undocking;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;
        private bool serverReplyReceived;
        private bool serverRepairAccepted;
        private string serverRepairError = string.Empty;

        internal static void Create(RectTransform stationRoot, RectTransform worldObjectsRoot,
            RectTransform uiRoot)
        {
            if (stationRoot == null || worldObjectsRoot == null || uiRoot == null ||
                stationRoot.GetComponent<DLWCivilianRepairStationRuntime>() != null)
                return;

            DLWCivilianRepairStationRuntime runtime =
                stationRoot.gameObject.AddComponent<DLWCivilianRepairStationRuntime>();
            runtime.station = stationRoot;
            runtime.worldRoot = worldObjectsRoot;
            runtime.safeArea = uiRoot;
            runtime.stationImage = stationRoot.GetComponent<Image>();
            if (runtime.stationImage != null)
                runtime.stationBaseColor = runtime.stationImage.color;
            runtime.StartCoroutine(runtime.InitializeWhenReady());
        }

        private IEnumerator InitializeWhenReady()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                capsule = worldRoot != null
                    ? worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true)
                    : null;
                capsuleRect = capsule != null ? capsule.transform as RectTransform : null;
                if (capsuleRect != null && safeArea != null)
                    break;
                yield return null;
            }

            if (capsuleRect == null || safeArea == null)
            {
                Debug.LogWarning("[DynastyLegacy] Repair station could not find the player vessel or SafeArea.");
                yield break;
            }

            zoom = worldRoot.GetComponent<DLWOrbitalZoomController>();
            transit = worldRoot.GetComponent<DLWOrbitalTransitSystem>();
            DLWCapsuleLightTrail trail = worldRoot.GetComponentInChildren<DLWCapsuleLightTrail>(true);
            capsuleTrailRect = trail != null ? trail.transform as RectTransform : null;
            BuildPrompt();
            BuildRepairWindow();
            DLWPlayerShipHangarService.Changed += RefreshPrompt;
            RefreshPrompt();
        }

        private void Update()
        {
            if (prompt == null || capsuleRect == null || station == null)
                return;

            bool inRange = Vector2.Distance(capsuleRect.anchoredPosition, station.anchoredPosition) <=
                InteractionDistance;
            prompt.SetActive(inRange && !docking && !repairing && !undocking &&
                (repairWindow == null || !repairWindow.activeSelf));
            if (prompt.activeSelf)
                RefreshPrompt();

            if (stationImage != null && repairing)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
                stationImage.color = Color.Lerp(stationBaseColor,
                    new Color(0.72f, 0.95f, 1f, stationBaseColor.a), pulse * 0.18f);
            }
        }

        private void BuildPrompt()
        {
            Image panel = DLWMarketUi.CreatePanel(safeArea, "CivilianRepairStationPrompt",
                new Color(0.008f, 0.04f, 0.055f, 0.98f), Cyan);
            prompt = panel.gameObject;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.32f, 0.17f),
                new Vector2(0.68f, 0.36f));

            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title",
                "РЕМОНТНЫЙ ДОК «ЛАНТЕР»", 19f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.04f, 0.69f),
                new Vector2(0.96f, 0.92f));
            title.color = Cyan;

            promptHint = DLWMarketUi.CreateText(panel.rectTransform, "Hint", string.Empty, 13f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(promptHint.rectTransform, new Vector2(0.05f, 0.48f),
                new Vector2(0.95f, 0.69f));

            repairButton = DLWMarketUi.CreateButton(panel.rectTransform, "BeginRepair",
                "ПРИНЯТЬ НА РЕМОНТ", new Color(0.05f, 0.28f, 0.24f, 1f), Pale,
                BeginRepair, 17f);
            DLWMarketUi.SetAnchors(repairButton.image.rectTransform, new Vector2(0.15f, 0.09f),
                new Vector2(0.85f, 0.43f));
            repairButtonLabel = repairButton.GetComponentInChildren<TMP_Text>(true);
            DLWObjectActionRuntime.Bind(prompt, repairButton, safeArea, station,
                "Ремонтный док «Лантер»", "Приём гражданского корабля в ремонтный док и восстановление корпуса.");
            prompt.SetActive(false);
        }

        private void BuildRepairWindow()
        {
            Image panel = DLWMarketUi.CreatePanel(safeArea, "CivilianRepairStationWindow", Dark, Amber);
            repairWindow = panel.gameObject;
            DLWGameplayModalGuard.Attach(repairWindow);
            panel.raycastTarget = true;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.655f, 0.28f),
                new Vector2(0.965f, 0.72f));
            Canvas modalCanvas = panel.gameObject.AddComponent<Canvas>();
            modalCanvas.overrideSorting = true;
            modalCanvas.sortingOrder = 1250;
            panel.gameObject.AddComponent<GraphicRaycaster>();

            TMP_Text eyebrow = DLWMarketUi.CreateText(panel.rectTransform, "Eyebrow",
                "СТОЛИЧНЫЙ КОСМОПОРТ · СЕРВИСНЫЙ КОНТУР", 12f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(eyebrow.rectTransform, new Vector2(0.06f, 0.86f),
                new Vector2(0.94f, 0.95f));
            eyebrow.color = Amber;

            TMP_Text title = DLWMarketUi.CreateText(panel.rectTransform, "Title",
                "РЕМОНТНЫЙ ДОК «ЛАНТЕР»", 23f, FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.06f, 0.72f),
                new Vector2(0.94f, 0.86f));
            title.color = Pale;

            shipName = DLWMarketUi.CreateText(panel.rectTransform, "ShipName", string.Empty, 17f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(shipName.rectTransform, new Vector2(0.06f, 0.59f),
                new Vector2(0.94f, 0.71f));
            shipName.color = Cyan;

            Image track = DLWMarketUi.CreatePanel(panel.rectTransform, "RepairProgressTrack",
                new Color(0.02f, 0.07f, 0.08f, 1f), new Color(Cyan.r, Cyan.g, Cyan.b, 0.58f));
            DLWMarketUi.SetAnchors(track.rectTransform, new Vector2(0.06f, 0.43f),
                new Vector2(0.94f, 0.54f));
            progressFill = DLWMarketUi.CreateImage(track.rectTransform, "RepairProgressFill",
                new Color(0.05f, 0.72f, 0.52f, 1f));
            SetProgress(0f);

            healthText = DLWMarketUi.CreateText(panel.rectTransform, "Health", string.Empty, 15f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(healthText.rectTransform, new Vector2(0.08f, 0.31f),
                new Vector2(0.92f, 0.42f));
            healthText.color = Pale;

            repairStatus = DLWMarketUi.CreateText(panel.rectTransform, "Status", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(repairStatus.rectTransform, new Vector2(0.06f, 0.08f),
                new Vector2(0.94f, 0.28f));
            repairStatus.color = Amber;
            repairWindow.SetActive(false);
        }

        private void RefreshPrompt()
        {
            if (repairButton == null || promptHint == null)
                return;

            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            bool hasShip = record != null && definition != null;
            bool damaged = hasShip && record.health + 0.5f < definition.MaximumHealth;
            repairButton.interactable = damaged && !DLWOnlineWorldRuntime.IsHangarActionInFlight;
            if (repairButtonLabel != null)
                repairButtonLabel.text = damaged ? "ПРИНЯТЬ НА РЕМОНТ" :
                    hasShip ? "РЕМОНТ НЕ ТРЕБУЕТСЯ" : "НУЖЕН АКТИВНЫЙ КОРАБЛЬ";
            promptHint.text = !hasShip
                ? "АВАРИЙНАЯ КАПСУЛА НЕ ОБСЛУЖИВАЕТСЯ"
                : damaged
                    ? "КОРПУС: " + Mathf.CeilToInt(record.health) + " / " +
                      Mathf.CeilToInt(definition.MaximumHealth) + " HP"
                    : "КОРПУС УЖЕ ВОССТАНОВЛЕН ПОЛНОСТЬЮ";
            promptHint.color = damaged ? Pale : new Color(0.65f, 0.72f, 0.74f, 1f);
        }

        private void BeginRepair()
        {
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            if (docking || repairing || undocking || capsule == null || capsuleRect == null ||
                station == null || record == null || definition == null ||
                record.health + 0.5f >= definition.MaximumHealth ||
                Vector2.Distance(capsuleRect.anchoredPosition, station.anchoredPosition) > InteractionDistance)
                return;
            StartCoroutine(RepairSequence(record.health, definition));
        }

        private IEnumerator RepairSequence(float startingHealth, DLWPlayerShipDefinition definition)
        {
            docking = true;
            prompt?.SetActive(false);
            CaptureControls();
            PlaceVesselAboveStation();
            Vector2 center = station.anchoredPosition;
            yield return MoveVessel(center + ApproachOffset, 0.68f, 1f, 0f);
            yield return MoveVessel(center + GateOffset, 0.72f, 0.86f, 0f);
            PlaceVesselBelowStation();
            DLWWorldAudioRuntime.PlayAirlock();
            yield return MoveVessel(center + BerthOffset, 0.92f, 0.68f, 0f);
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(false);
            docking = false;
            repairing = true;
            repairWindow.transform.SetAsLastSibling();
            repairWindow.SetActive(true);
            shipName.text = definition.DisplayName;

            float maximumHealth = Mathf.Max(1f, definition.MaximumHealth);
            float safeStartingHealth = Mathf.Clamp(startingHealth, 0f, maximumHealth);
            float missingFraction = 1f - safeStartingHealth / maximumHealth;
            float duration = Mathf.Max(MinimumRepairDuration, FullRepairDuration * missingFraction);
            float elapsed = 0f;
            repairStatus.text = "ДИАГНОСТИКА КОРПУСА";
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float progress = Mathf.Clamp01(elapsed / duration);
                float visualHealth = Mathf.Lerp(safeStartingHealth, maximumHealth,
                    Mathf.SmoothStep(0f, 1f, progress));
                SetProgress((visualHealth - safeStartingHealth) /
                    Mathf.Max(1f, maximumHealth - safeStartingHealth));
                healthText.text = "HP  " + Mathf.CeilToInt(visualHealth) + " / " +
                    Mathf.CeilToInt(maximumHealth);
                repairStatus.text = progress < 0.14f
                    ? "ДИАГНОСТИКА КОРПУСА"
                    : progress < 0.82f
                        ? "ВОССТАНОВЛЕНИЕ БРОНИ И СИЛОВОГО КАРКАСА"
                        : "КОНТРОЛЬ ГЕРМЕТИЧНОСТИ";
                yield return null;
            }

            SetProgress(1f);
            healthText.text = "HP  " + Mathf.CeilToInt(maximumHealth) + " / " +
                Mathf.CeilToInt(maximumHealth);
            yield return CommitRepairToAuthority();
            repairStatus.text = "РЕМОНТ ЗАВЕРШЁН · КОРАБЛЬ ГОТОВ К ВЫЛЕТУ";
            repairStatus.color = new Color(0.42f, 1f, 0.68f, 1f);
            yield return new WaitForSecondsRealtime(0.9f);

            repairing = false;
            repairWindow.SetActive(false);
            StartCoroutine(UndockSequence());
        }

        private IEnumerator CommitRepairToAuthority()
        {
            if (!DLWPlayerShipHangarService.HasServerState && !DLWOnlineWorldRuntime.CanUseServerWorld)
            {
                DLWPlayerShipHangarService.TryCompleteActiveShipRepair(out _, out _, out _);
                yield break;
            }

            repairStatus.text = "ПОДТВЕРЖДЕНИЕ ONLINE-СЕРВЕРА";
            while (true)
            {
                while (!DLWOnlineWorldRuntime.CanUseServerWorld ||
                       DLWOnlineWorldRuntime.IsHangarActionInFlight)
                    yield return null;

                serverReplyReceived = false;
                serverRepairAccepted = false;
                serverRepairError = string.Empty;
                bool started = DLWOnlineWorldRuntime.TryRepairActivePlayerShip(OnServerRepairCompleted);
                if (!started)
                {
                    yield return new WaitForSecondsRealtime(0.5f);
                    continue;
                }

                while (!serverReplyReceived)
                    yield return null;
                if (serverRepairAccepted)
                    yield break;

                repairStatus.text = string.IsNullOrWhiteSpace(serverRepairError)
                    ? "СВЯЗЬ С СЕРВЕРОМ · ПОВТОР ПОДТВЕРЖДЕНИЯ"
                    : serverRepairError + " · ПОВТОР";
                yield return new WaitForSecondsRealtime(2f);
            }
        }

        private void OnServerRepairCompleted(bool accepted, int _, string error)
        {
            serverRepairAccepted = accepted;
            serverRepairError = error ?? string.Empty;
            serverReplyReceived = true;
        }

        private IEnumerator UndockSequence()
        {
            undocking = true;
            DLWWorldAudioRuntime.PlayAirlock();
            Vector2 center = station.anchoredPosition;
            PlaceVesselBelowStation();
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(true);
            yield return MoveVessel(center + GateOffset, 0.9f, 0.86f, 180f);
            PlaceVesselAboveStation();
            yield return MoveVessel(center + ApproachOffset, 0.72f, 1f, 180f);
            yield return MoveVessel(center + ExitOffset, 0.45f, 1f, 180f);
            capsule.SetVisualHeading(180f);
            capsule.SetInitialSpawnPosition(center + ExitOffset);
            capsule.HoldPosition();
            undocking = false;
            RestoreControls();
        }

        private IEnumerator MoveVessel(Vector2 destination, float duration, float destinationScale,
            float destinationAngle)
        {
            Vector2 start = capsuleRect.anchoredPosition;
            Quaternion startRotation = capsuleRect.localRotation;
            Quaternion destinationRotation = Quaternion.Euler(0f, 0f, destinationAngle);
            float startScale = capsuleRect.localScale.x;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                capsuleRect.anchoredPosition = Vector2.LerpUnclamped(start, destination, t);
                capsuleRect.localRotation = Quaternion.Slerp(startRotation, destinationRotation, t);
                capsuleRect.localScale = Vector3.one * Mathf.Lerp(startScale, destinationScale, t);
                yield return null;
            }
            capsuleRect.anchoredPosition = destination;
            capsuleRect.localRotation = destinationRotation;
            capsuleRect.localScale = Vector3.one * destinationScale;
        }

        private void SetProgress(float progress)
        {
            if (progressFill == null)
                return;
            progressFill.rectTransform.anchorMin = Vector2.zero;
            progressFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
            progressFill.rectTransform.offsetMin = new Vector2(4f, 4f);
            progressFill.rectTransform.offsetMax = new Vector2(-4f, -4f);
        }

        private void CaptureControls()
        {
            if (controlsCaptured)
                return;
            controlsCaptured = true;
            capsule.HoldPosition();
            capsule.SetMovementLocked(true);
            previousZoomEnabled = zoom != null && zoom.enabled;
            previousTransitEnabled = transit != null && transit.enabled;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
        }

        private void RestoreControls()
        {
            if (!controlsCaptured)
                return;
            controlsCaptured = false;
            if (stationImage != null)
                stationImage.color = stationBaseColor;
            if (capsuleRect != null)
                capsuleRect.localScale = Vector3.one;
            if (capsuleTrailRect != null)
                capsuleTrailRect.gameObject.SetActive(true);
            PlaceVesselAboveStation();
            capsule?.SetMovementLocked(false);
            if (zoom != null) zoom.enabled = previousZoomEnabled;
            if (transit != null) transit.enabled = previousTransitEnabled;
        }

        private void PlaceVesselBelowStation()
        {
            PlaceBelowStation(capsuleTrailRect);
            PlaceBelowStation(capsuleRect);
        }

        private void PlaceBelowStation(RectTransform visual)
        {
            if (visual == null || station == null || visual.parent != station.parent)
                return;
            visual.SetSiblingIndex(Mathf.Max(0, station.GetSiblingIndex()));
        }

        private void PlaceVesselAboveStation()
        {
            if (capsuleTrailRect != null)
                capsuleTrailRect.SetAsLastSibling();
            if (capsuleRect != null)
                capsuleRect.SetAsLastSibling();
        }

        private void OnDestroy()
        {
            DLWPlayerShipHangarService.Changed -= RefreshPrompt;
            StopAllCoroutines();
            if (repairWindow != null)
                repairWindow.SetActive(false);
            if (capsuleRect != null && station != null && (docking || repairing || undocking))
            {
                capsuleRect.anchoredPosition = station.anchoredPosition + ExitOffset;
                capsule.SetInitialSpawnPosition(capsuleRect.anchoredPosition);
                capsule.HoldPosition();
            }
            RestoreControls();
        }
    }
}
