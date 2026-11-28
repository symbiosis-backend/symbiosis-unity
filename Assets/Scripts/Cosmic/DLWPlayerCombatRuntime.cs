using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWOnlineCombatEvent
    {
        public string eventId;
        public int targetCombatEntityId;
        public string targetPlayerId;
        public float startX;
        public float startY;
        public float directionX;
        public float directionY;
        public float speed;
        public float travelDistance;
        public float damage;
        public bool isSelf;
        public string startedAt;
        public string expiresAt;
    }

    [Serializable]
    internal sealed class DLWOnlineCombatFireResult
    {
        public bool success;
        public string error;
        public float appliedDamage;
        public float targetHealth;
        public float targetMaximumHealth;
        public string targetPlayerId;
        public string serverTime;
        public DLWOnlineCombatEvent combatEvent;
    }

    internal static class DLWUnifiedShipModesPanel
    {
        private const string PanelName = "ShipModesPanel";
        private const string MovementSlotName = "MovementModes";
        private const string CombatSlotName = "CombatModes";

        internal static RectTransform GetMovementSlot(RectTransform uiRoot)
        {
            return GetSlot(uiRoot, MovementSlotName, new Vector2(0.02f, 0.72f), new Vector2(0.98f, 0.98f));
        }

        internal static RectTransform GetCombatSlot(RectTransform uiRoot)
        {
            return GetSlot(uiRoot, CombatSlotName, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.68f));
        }

        private static RectTransform GetSlot(RectTransform uiRoot, string slotName,
            Vector2 anchorMin, Vector2 anchorMax)
        {
            if (uiRoot == null)
                return null;
            RectTransform panel = EnsurePanel(uiRoot);
            RectTransform existing = panel.Find(slotName) as RectTransform;
            if (existing != null)
                return existing;
            GameObject host = new GameObject(slotName, typeof(RectTransform));
            RectTransform slot = host.GetComponent<RectTransform>();
            slot.SetParent(panel, false);
            DLWMarketUi.SetAnchors(slot, anchorMin, anchorMax);
            return slot;
        }

        private static RectTransform EnsurePanel(RectTransform uiRoot)
        {
            RectTransform existing = DLWCollapsibleHudColumns.FindPanel(uiRoot, PanelName);
            if (existing != null)
                return existing;
            Image panel = DLWMarketUi.CreatePanel(uiRoot, PanelName,
                new Color(0.005f, 0.018f, 0.027f, 0.94f), new Color(0.12f, 0.82f, 0.94f, 0.78f));
            RectTransform rect = panel.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-28f, -112f);
            rect.sizeDelta = new Vector2(454f, 190f);
            panel.color = new Color(0.035f, 0.075f, 0.105f, 1f);
            DLWCollapsibleHudColumns.RegisterPanel(uiRoot, rect, "Режим корабля");
            return rect;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWPlayerCombatRuntime : MonoBehaviour
    {
        internal const float PureDamage = 12f;
        internal const float ShotCooldown = 0.65f;
        internal const float MaximumRange = 2400f;
        internal const float ProjectileSpeed = 1650f;
        private const string ProjectileResourcePath = "DynastyLegacy/dlw_projectile_combat_corvette_v1";

        private static readonly Color PeaceColor = new Color(0.72f, 1f, 0.85f, 1f);
        private static readonly Color CombatColor = new Color(1f, 0.73f, 0.69f, 1f);
        private static readonly Color DisabledColor = new Color(0.7f, 0.77f, 0.82f, 1f);
        private readonly HashSet<string> seenEvents = new HashSet<string>(StringComparer.Ordinal);

        private RectTransform worldRoot;
        private RectTransform vesselRoot;
        private DLWPlayerCapsuleController vessel;
        private Image peaceButtonImage;
        private Image combatButtonImage;
        private Button combatButton;
        private TMP_Text statusText;
        private RectTransform healthBarRoot;
        private Image healthBarFrame;
        private DLWAsyaCollectorHudArt collectorHud;
        private RectTransform healthFill;
        private Image healthFillImage;
        private RectTransform hullReadout, cargoReadout, cargoFill;
        private TMP_Text cargoText;
        private DLWSalvageInventoryState cargoInventory;
        private RectTransform shieldFill;
        private TMP_Text healthText;
        private DLWWorldInteractionTarget selectedTarget;
        private IDLWCombatTarget selectedCombatTarget;
        private string selectedPlayerId = string.Empty;
        private bool combatMode;
        private bool attackCommitted;
        private bool shotInFlight;
        private bool twinStickWasAiming;
        private float nextShotAt;

        internal static DLWPlayerCombatRuntime I { get; private set; }
        internal static bool IsCombatMode => I != null && I.combatMode;
        internal static event Action<bool> CombatModeChanged;

        internal static bool IsAttackable(DLWWorldInteractionTarget target)
        {
            if (I == null || DLWOnlineWorldRuntime.IsObservingContract ||
                !I.combatMode || !I.HasCombatShip || target == null)
                return false;
            if (target.Kind == DLWInteractionTargetKind.Player)
                return target.PlayerCombatEligible && !string.IsNullOrWhiteSpace(target.TargetId);
            IDLWCombatTarget combatTarget = ResolveCombatTarget(target);
            return combatTarget != null && !combatTarget.IsDestroyed;
        }

        internal static bool TryBeginAttack(DLWWorldInteractionTarget target)
        {
            if (!IsAttackable(target))
                return false;
            I.BeginAttack(target);
            return true;
        }

        internal static DLWPlayerCombatRuntime Create(RectTransform world, RectTransform uiRoot,
            DLWPlayerCapsuleController controller)
        {
            if (world == null || uiRoot == null || controller == null)
                return null;
            DLWPlayerCombatRuntime existing = world.GetComponent<DLWPlayerCombatRuntime>();
            if (existing != null)
                return existing;
            DLWPlayerCombatRuntime runtime = world.gameObject.AddComponent<DLWPlayerCombatRuntime>();
            runtime.worldRoot = world;
            runtime.vessel = controller;
            runtime.vesselRoot = controller.transform as RectTransform;
            runtime.BuildHealthBar(uiRoot);
            runtime.BuildHud(uiRoot);
            runtime.RefreshHealthBar();
            return runtime;
        }

        private void Awake()
        {
            I = this;
        }

        private void OnEnable()
        {
            DLWWorldInteractionSelection.Selected += OnTargetSelected;
            DLWPlayerShipHangarService.Changed += OnActiveShipChanged;
            AppSettings.OnLanguageChanged += OnReadoutLanguageChanged;
            if (cargoInventory != null)
            {
                cargoInventory.Changed += RefreshCargoBar;
                RefreshCargoBar();
            }
        }

        private void Start()
        {
            SelectPeaceMode();
            OnTargetSelected(DLWWorldInteractionSelection.Current);
        }

        private void OnDisable()
        {
            DLWWorldInteractionSelection.Selected -= OnTargetSelected;
            DLWPlayerShipHangarService.Changed -= OnActiveShipChanged;
            AppSettings.OnLanguageChanged -= OnReadoutLanguageChanged;
            if (cargoInventory != null) cargoInventory.Changed -= RefreshCargoBar;
            selectedTarget?.SetCombatMarked(false);
            vessel?.SetCombatTargeting(false);
            if (I == this) I = null;
        }

        private void BuildHud(RectTransform uiRoot)
        {
            RectTransform rect = DLWUnifiedShipModesPanel.GetCombatSlot(uiRoot);
            if (rect == null)
                return;

            Button peace = DLWMarketUi.CreateButton(rect, "PeaceMode", "МИРНЫЙ РЕЖИМ",
                PeaceColor, new Color(0.76f, 1f, 0.84f, 1f), SelectPeaceMode, 17f);
            RectTransform peaceRect = peace.transform as RectTransform;
            DLWMarketUi.SetAnchors(peaceRect, new Vector2(0.02f, 0.60f), new Vector2(0.98f, 0.98f));
            peaceButtonImage = peace.targetGraphic as Image;

            combatButton = DLWMarketUi.CreateButton(rect, "CombatMode", "БОЕВОЙ РЕЖИМ",
                CombatColor, new Color(1f, 0.84f, 0.8f, 1f), SelectCombatMode, 17f);
            RectTransform combatRect = combatButton.transform as RectTransform;
            DLWMarketUi.SetAnchors(combatRect, new Vector2(0.02f, 0.18f), new Vector2(0.98f, 0.56f));
            combatButtonImage = combatButton.targetGraphic as Image;

            statusText = DLWMarketUi.CreateText(rect, "CombatStatus", "МИРНЫЙ РЕЖИМ · ОГОНЬ ЗАПРЕЩЁН",
                12f, FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(statusText.rectTransform, new Vector2(0.02f, 0f), new Vector2(0.98f, 0.16f));
            statusText.color = new Color(0.58f, 0.92f, 0.96f, 1f);
            rect.parent.SetAsLastSibling();
            RefreshButtons();
        }

        private void BuildHealthBar(RectTransform uiRoot)
        {
            Image frame = DLWMarketUi.CreateImage(uiRoot,"PlayerShipHealthBar",new Color(.025f,.045f,.065f,1f));
            DLWPhoneHudStyle.Round(frame,14f,new Color(.31f,.49f,.60f,.92f));
            frame.raycastTarget = true;
            healthBarFrame = frame;
            healthBarRoot = frame.rectTransform;
            healthBarRoot.anchorMin = healthBarRoot.anchorMax = healthBarRoot.pivot = new Vector2(0.5f, 0f);
            healthBarRoot.anchoredPosition = new Vector2(0f,DLWCharacterQuickSlotsRuntime.FlightReadoutOffset(uiRoot));
            healthBarRoot.sizeDelta = new Vector2(384f,72f);
            frame.gameObject.AddComponent<DLWFlightReadoutDragRuntime>();

            hullReadout = Readout("HullReadout");
            cargoReadout = Readout("CargoReadout");
            Image track = DLWMarketUi.CreateImage(hullReadout, "Track", new Color(.10f,.16f,.21f,1f));
            DLWMarketUi.SetAnchors(track.rectTransform,new Vector2(.18f,.22f),new Vector2(.96f,.41f));
            track.raycastTarget = false;
            Image fill = DLWMarketUi.CreateImage(track.rectTransform, "HealthFill",
                new Color(0.3f, 0.86f, 0.55f, 0.92f));
            healthFillImage = fill;
            fill.raycastTarget = false;
            healthFill = fill.rectTransform;
            healthFill.anchorMin = Vector2.zero;
            healthFill.anchorMax = Vector2.one;
            healthFill.offsetMin = Vector2.zero;
            healthFill.offsetMax = Vector2.zero;

            for (int index = 1; index < 10; index++)
            {
                Image tick = DLWMarketUi.CreateImage(track.rectTransform, "HullTick" + index, new Color(.025f,.045f,.065f,.8f));
                float position = index / 10f;
                DLWMarketUi.SetAnchors(tick.rectTransform, new Vector2(position - .003f,0f), new Vector2(position + .003f,1f));
                tick.raycastTarget = false;
            }

            Image badge = DLWPhoneHudStyle.Icon(hullReadout, "shield", new Color(.46f,.84f,.97f), 31f, 0f);
            DLWMarketUi.SetAnchors(badge.rectTransform, new Vector2(.025f,.24f), new Vector2(.15f,.77f));
            badge.preserveAspect = true;
            badge.raycastTarget = false;
            healthText = DLWMarketUi.CreateText(hullReadout, "HealthLabel", string.Empty,
                30f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(healthText.rectTransform,new Vector2(.18f,.44f),new Vector2(.96f,.98f));
            healthText.color = new Color(.87f,.95f,1f);
            healthText.raycastTarget = false;
            Image shieldTrack = DLWMarketUi.CreateImage(hullReadout, "ShieldTrack",
                new Color(0.015f, 0.08f, 0.12f, 0.98f));
            DLWMarketUi.SetAnchors(shieldTrack.rectTransform,new Vector2(.18f,.075f),new Vector2(.96f,.14f));
            shieldTrack.raycastTarget = false;
            Image shield = DLWMarketUi.CreateImage(shieldTrack.rectTransform, "ShieldFill",
                new Color(0.2f, 0.72f, 0.94f, 0.95f));
            shieldFill = shield.rectTransform;
            shield.raycastTarget = false;
            shieldFill.anchorMin = Vector2.zero;
            shieldFill.anchorMax = Vector2.one;
            shieldFill.offsetMin = Vector2.zero;
            shieldFill.offsetMax = Vector2.zero;

            var cargoIcon = DLWPhoneHudStyle.Icon(cargoReadout, "package", new Color(1f,.77f,.34f), 31f, 0f);
            DLWMarketUi.SetAnchors(cargoIcon.rectTransform, new Vector2(.025f,.24f), new Vector2(.15f,.77f));
            cargoIcon.preserveAspect = true;
            cargoIcon.raycastTarget = false;
            var cargoTrack = DLWMarketUi.CreateImage(cargoReadout, "CargoTrack", new Color(.10f,.16f,.21f));
            DLWMarketUi.SetAnchors(cargoTrack.rectTransform, new Vector2(.18f,.22f), new Vector2(.96f,.41f));
            cargoTrack.raycastTarget = false;
            var cargoBar = DLWMarketUi.CreateImage(cargoTrack.rectTransform, "CargoFill", new Color(1f,.70f,.26f));
            cargoBar.raycastTarget = false;
            cargoFill = cargoBar.rectTransform;
            cargoText = DLWMarketUi.CreateText(cargoReadout, "CargoLabel", "", 30f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(cargoText.rectTransform, new Vector2(.18f,.44f), new Vector2(.96f,.98f));
            cargoText.color = new Color(1f,.84f,.55f);
            cargoText.raycastTarget = false;
            collectorHud = DLWAsyaCollectorHudArt.TryCreate(healthBarRoot);
            cargoInventory = DLWSalvageInventoryState.Load();
            if (isActiveAndEnabled) cargoInventory.Changed += RefreshCargoBar;
            RefreshCargoBar();
            healthBarRoot.SetAsLastSibling();

            RectTransform Readout(string name)
            {
                var section = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                section.SetParent(healthBarRoot, false);
                return section;
            }

        }

        private void RefreshCargoBar()
        {
            if (cargoReadout == null || cargoInventory == null) return;
            bool hasHold = cargoInventory.ActiveSlotCount > 0 && cargoInventory.ActiveGridCellCount > 0 &&
                cargoInventory.ActiveMaximumWeight > 0;
            if (cargoReadout.gameObject.activeSelf != hasHold) cargoReadout.gameObject.SetActive(hasHold);
            healthBarRoot.sizeDelta = new Vector2(hasHold ? 665f : 384f, 72f);
            DLWMarketUi.SetAnchors(hullReadout, new Vector2(.018f,0f), new Vector2(hasHold ? .515f : .982f,1f));
            if (!hasHold)
            {
                RefreshCollectorReadout();
                return;
            }
            DLWMarketUi.SetAnchors(cargoReadout, new Vector2(.532f,0f), new Vector2(.982f,1f));
            float ratio = cargoInventory.CargoFillRatio;
            DLWMarketUi.SetAnchors(cargoFill, Vector2.zero, new Vector2(ratio, 1f));
            cargoText.text = $"{Mathf.FloorToInt(ratio * 100f)}%";
            RefreshCollectorReadout();
        }

        private void OnReadoutLanguageChanged(GameLanguage language)
        {
            RefreshHealthBar();
            RefreshCargoBar();
        }

        private void RefreshCollectorReadout()
        {
            if (healthBarRoot == null || hullReadout == null || cargoReadout == null) return;
            bool hasHold = cargoInventory != null && cargoInventory.ActiveSlotCount > 0 &&
                cargoInventory.ActiveGridCellCount > 0 && cargoInventory.ActiveMaximumWeight > 0;
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            bool use = collectorHud != null && hasHold && record != null && definition != null &&
                record.instanceId == "asya-collector-" + DLWOnlineCharacterRosterService.ActiveCharacterId;
            collectorHud?.SetVisible(use);
            hullReadout.gameObject.SetActive(!use);
            cargoReadout.gameObject.SetActive(!use && hasHold);
            if (healthBarFrame != null)
            {
                // Keep the existing transparent hit surface for dragging the readout.
                healthBarFrame.color = use ? Color.clear : new Color(.025f,.045f,.065f,1f);
                Outline outline = healthBarFrame.GetComponent<Outline>();
                if (outline != null) outline.enabled = !use;
            }
            if (!use) return;
            healthBarRoot.sizeDelta = new Vector2(665f, 72f);
            float maximum = Mathf.Max(1f, definition.MaximumHealth);
            float maximumShield = DLWShipModuleCatalog.GetMaximumShield(record);
            collectorHud.Refresh(Mathf.Clamp(record.health, 0f, maximum), maximum,
                maximumShield > 0f ? Mathf.Clamp01(record.shield / maximumShield) : 0f,
                maximumShield > 0f, cargoInventory.CargoFillRatio);
        }

        private bool HasCombatShip
        {
            get
            {
                DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
                return definition != null && definition.Id == DLWPlayerShipCatalog.CombatCorvetteSentinelId;
            }
        }

        private void SelectPeaceMode()
        {
            combatMode = false;
            shotInFlight = false;
            CancelAttack();
            SetStatus("МИРНЫЙ РЕЖИМ · ОГОНЬ ЗАПРЕЩЁН", new Color(0.48f, 1f, 0.68f, 1f));
            RefreshButtons();
            CombatModeChanged?.Invoke(false);
        }

        private void SelectCombatMode()
        {
            if (!HasCombatShip)
            {
                combatMode = false;
                SetStatus("БОЕВОЙ РЕЖИМ ДОСТУПЕН ТОЛЬКО БК-2 «ДОЗОР»", new Color(1f, 0.66f, 0.3f, 1f));
                RefreshButtons();
                return;
            }
            combatMode = true;
            if (!UsesTwinStick && IsAttackable(selectedTarget))
                BeginAttack(selectedTarget);
            else
                RefreshTargetStatus();
            RefreshButtons();
            CombatModeChanged?.Invoke(true);
        }

        private void OnActiveShipChanged()
        {
            RefreshHealthBar();
            RefreshCargoBar();
            if (combatMode && !HasCombatShip)
                SelectPeaceMode();
            else
                RefreshButtons();
        }

        private void RefreshHealthBar()
        {
            if (healthBarRoot == null)
                return;
            DLWPlayerShipSlotRecord record = DLWPlayerShipHangarService.ActiveShip;
            DLWPlayerShipDefinition definition = DLWPlayerShipHangarService.ActiveShipDefinition;
            bool visible = record != null && definition != null;
            healthBarRoot.gameObject.SetActive(visible);
            if (!visible)
                return;
            float maximum = Mathf.Max(1f, definition.MaximumHealth);
            float current = Mathf.Clamp(record.health, 0f, maximum);
            float maximumShield = DLWShipModuleCatalog.GetMaximumShield(record);
            float currentShield = Mathf.Clamp(record.shield, 0f, maximumShield);
            float health01 = current / maximum;
            if (healthFill != null)
            {
                healthFill.anchorMin = Vector2.zero;
                healthFill.anchorMax = new Vector2(health01, 1f);
                healthFill.offsetMin = Vector2.zero;
                healthFill.offsetMax = Vector2.zero;
            }
            if (healthFillImage != null)
                healthFillImage.color = health01 <= 0.25f
                    ? new Color(0.95f, 0.34f, 0.3f, 0.94f)
                    : health01 <= 0.55f
                        ? new Color(0.96f, 0.7f, 0.28f, 0.94f)
                        : new Color(0.3f, 0.86f, 0.55f, 0.92f);
            if (healthText != null)
                healthText.text = GameLocalization.Format("dlw.ship.hull_readout",Mathf.CeilToInt(current),Mathf.CeilToInt(maximum));
            if (shieldFill != null)
            {
                shieldFill.parent.gameObject.SetActive(maximumShield > 0f);
                shieldFill.anchorMin = Vector2.zero;
                shieldFill.anchorMax = new Vector2(maximumShield > 0f ? currentShield / maximumShield : 0f, 1f);
                shieldFill.offsetMin = Vector2.zero;
                shieldFill.offsetMax = Vector2.zero;
            }
            RefreshCollectorReadout();
        }

        private void RefreshButtons()
        {
            if (peaceButtonImage != null)
                peaceButtonImage.color = combatMode ? DisabledColor : PeaceColor;
            if (combatButtonImage != null)
                combatButtonImage.color = combatMode ? CombatColor : DisabledColor;
            if (combatButton != null)
                combatButton.interactable = HasCombatShip;
        }

        private void OnTargetSelected(DLWWorldInteractionTarget target)
        {
            if (attackCommitted && selectedTarget != target)
                CancelAttack();
            if (selectedTarget != null && selectedTarget != target)
                selectedTarget.SetCombatMarked(false);
            selectedTarget = target;
            selectedCombatTarget = ResolveCombatTarget(target);
            selectedPlayerId = target != null && target.Kind == DLWInteractionTargetKind.Player
                ? target.TargetId ?? string.Empty : string.Empty;
            if (combatMode && !UsesTwinStick && IsAttackable(target))
            {
                BeginAttack(target);
                return;
            }
            RefreshTargetStatus();
        }

        private void BeginAttack(DLWWorldInteractionTarget target)
        {
            CancelAttack();
            selectedTarget = target;
            selectedCombatTarget = ResolveCombatTarget(target);
            selectedPlayerId = target.Kind == DLWInteractionTargetKind.Player
                ? target.TargetId ?? string.Empty : string.Empty;
            attackCommitted = selectedCombatTarget != null || !string.IsNullOrWhiteSpace(selectedPlayerId);
            if (!attackCommitted)
                return;
            selectedTarget.SetSelected(true);
            selectedTarget.SetCombatMarked(true);
            nextShotAt = Time.unscaledTime;
            RefreshTargetStatus();
        }

        private void CancelAttack()
        {
            attackCommitted = false;
            selectedTarget?.SetCombatMarked(false);
            vessel?.SetCombatTargeting(false);
            selectedCombatTarget = null;
            selectedPlayerId = string.Empty;
        }

        private static IDLWCombatTarget ResolveCombatTarget(DLWWorldInteractionTarget target)
        {
            if (target == null || target.Kind != DLWInteractionTargetKind.Npc || target.PositionRoot == null)
                return null;
            MonoBehaviour[] behaviours = target.PositionRoot.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
                if (behaviours[i] is IDLWCombatTarget combatTarget)
                    return combatTarget;
            return null;
        }

        private void Update()
        {
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                if (attackCommitted) CancelAttack();
                return;
            }
            if (UsesTwinStick)
            {
                if (!UpdateTwinStickAim())
                    return;
            }
            else if (twinStickWasAiming)
            {
                twinStickWasAiming = false;
                vessel?.SetCombatTargeting(false);
                if (combatMode && IsAttackable(selectedTarget))
                    BeginAttack(selectedTarget);
            }
            if (!combatMode || !HasCombatShip || !attackCommitted)
                return;
            if (!TryGetAim(out Vector2 start, out Vector2 targetPosition, out Vector2 direction,
                out string reason))
            {
                SetStatus(reason, new Color(1f, 0.66f, 0.3f, 1f));
                return;
            }
            if (shotInFlight || Time.unscaledTime < nextShotAt)
                return;
            int combatEntityId = selectedCombatTarget != null ? selectedCombatTarget.CombatEntityId : 0;
            if (!DLWOnlineWorldRuntime.TryFireCombatProjectile(combatEntityId, selectedPlayerId,
                start, targetPosition, direction, OnFireCompleted))
            {
                SetStatus("БОЕВОЙ КАНАЛ НЕДОСТУПЕН · НУЖНА СВЯЗЬ С МИРОМ", new Color(1f, 0.5f, 0.32f, 1f));
                nextShotAt = Time.unscaledTime + 0.35f;
                return;
            }
            shotInFlight = true;
            nextShotAt = Time.unscaledTime + ShotCooldown;
        }

        private bool UsesTwinStick => AppSettings.I != null &&
            AppSettings.I.ShipControlStyle == ShipControlStyle.TwinStick;

        private bool UpdateTwinStickAim()
        {
            Vector2 aim = DLWVirtualShipControls.Aim;
            bool aiming = aim.sqrMagnitude >= 0.04f;
            if (!combatMode || !HasCombatShip || !aiming)
            {
                if (twinStickWasAiming)
                {
                    twinStickWasAiming = false;
                    CancelAttack();
                    if (combatMode)
                        SetStatus("БОЕВОЙ РЕЖИМ · ПРАВЫЙ ДЖОЙСТИК — ПРИЦЕЛ И ОГОНЬ",
                            new Color(1f, .64f, .3f, 1f));
                }
                return false;
            }

            twinStickWasAiming = true;
            Vector2 direction = aim.normalized;
            float heading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            vessel?.SetCombatTargeting(true, heading, .5f);
            DLWWorldInteractionTarget target = FindDirectionalTarget(direction);
            if (target == null)
            {
                if (attackCommitted) CancelAttack();
                vessel?.SetCombatTargeting(true, heading, .5f);
                SetStatus("НЕТ ЦЕЛИ В СЕКТОРЕ ОГНЯ", new Color(1f, .72f, .32f, 1f));
                return false;
            }
            if (!attackCommitted || selectedTarget != target)
            {
                if (selectedTarget != null && selectedTarget != target)
                    selectedTarget.SetSelected(false);
                BeginAttack(target);
            }
            return attackCommitted;
        }

        private DLWWorldInteractionTarget FindDirectionalTarget(Vector2 aimDirection)
        {
            if (worldRoot == null || vesselRoot == null)
                return null;
            Vector3 playerLocal3 = worldRoot.InverseTransformPoint(vesselRoot.TransformPoint(Vector3.zero));
            Vector2 playerPosition = new Vector2(playerLocal3.x, playerLocal3.y);
            DLWWorldInteractionTarget best = null;
            float bestScore = float.NegativeInfinity;
            DLWWorldInteractionTarget[] targets = FindObjectsByType<DLWWorldInteractionTarget>(FindObjectsInactive.Exclude);
            for (int i = 0; i < targets.Length; i++)
            {
                DLWWorldInteractionTarget candidate = targets[i];
                if (!IsAttackable(candidate) || candidate.PositionRoot == null ||
                    candidate.gameObject.scene != gameObject.scene)
                    continue;
                Vector3 targetLocal3 = worldRoot.InverseTransformPoint(
                    candidate.PositionRoot.TransformPoint(Vector3.zero));
                Vector2 delta = new Vector2(targetLocal3.x, targetLocal3.y) - playerPosition;
                float distance = delta.magnitude;
                if (distance < .01f || distance > MaximumRange)
                    continue;
                float alignment = Vector2.Dot(aimDirection, delta / distance);
                if (alignment < .78f)
                    continue;
                float score = alignment * 4f - distance / MaximumRange;
                if (score <= bestScore)
                    continue;
                bestScore = score;
                best = candidate;
            }
            return best;
        }

        private bool TryGetAim(out Vector2 start, out Vector2 targetPosition, out Vector2 direction,
            out string reason)
        {
            start = targetPosition = direction = Vector2.zero;
            reason = "ВЫБЕРИТЕ ЦЕЛЬ";
            if (vesselRoot == null || selectedTarget == null || selectedTarget.PositionRoot == null ||
                (selectedCombatTarget == null && string.IsNullOrWhiteSpace(selectedPlayerId)))
                return false;
            if (selectedCombatTarget != null && selectedCombatTarget.IsDestroyed)
            {
                reason = "ЦЕЛЬ УНИЧТОЖЕНА";
                return false;
            }
            if (!string.IsNullOrWhiteSpace(selectedPlayerId) && !selectedTarget.PlayerCombatEligible)
            {
                reason = "ЦЕЛЬ ПОКИНУЛА КОРАБЛЬ · АТАКА ОСТАНОВЛЕНА";
                return false;
            }
            Vector3 playerWorld = vesselRoot.TransformPoint(Vector3.zero);
            Vector3 targetWorld = selectedTarget.PositionRoot.TransformPoint(Vector3.zero);
            Vector3 playerLocal3 = worldRoot.InverseTransformPoint(playerWorld);
            Vector3 targetLocal3 = worldRoot.InverseTransformPoint(targetWorld);
            Vector2 playerPosition = new Vector2(playerLocal3.x, playerLocal3.y);
            targetPosition = new Vector2(targetLocal3.x, targetLocal3.y);
            Vector2 delta = targetPosition - playerPosition;
            float distance = delta.magnitude;
            if (distance > MaximumRange)
            {
                reason = "ЦЕЛЬ ВНЕ ДАЛЬНОСТИ · " + Mathf.RoundToInt(distance) + "/" + Mathf.RoundToInt(MaximumRange);
                return false;
            }
            direction = distance > 0.01f ? delta / distance : Vector2.up;
            float aimHeading = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            vessel?.SetCombatTargeting(true, aimHeading, 0.5f);
            start = playerPosition + direction * (vesselRoot.rect.height * 0.5f + 18f);
            reason = string.Empty;
            return true;
        }

        private void OnFireCompleted(bool accepted, DLWOnlineCombatFireResult result)
        {
            shotInFlight = false;
            if (!accepted || result == null || !result.success)
            {
                string detail = result != null && !string.IsNullOrWhiteSpace(result.error)
                    ? " · " + result.error.ToUpperInvariant() : string.Empty;
                SetStatus("ВЫСТРЕЛ ОТКЛОНЁН СЕРВЕРОМ" + detail,
                    new Color(1f, 0.5f, 0.32f, 1f));
                nextShotAt = Time.unscaledTime + 0.65f;
                return;
            }
            if (result.combatEvent != null)
            {
                result.combatEvent.isSelf = true;
                Action impact = result.combatEvent.targetCombatEntityId > 0
                    ? () => ApplyServerHealth(result.combatEvent.targetCombatEntityId, result.targetHealth)
                    : null;
                SpawnEvent(result.combatEvent, impact);
            }
            if (combatMode)
                SetStatus("АВТООГОНЬ · ЧИСТЫЙ УРОН " + Mathf.RoundToInt(result.appliedDamage),
                    new Color(1f, 0.46f, 0.34f, 1f));
        }

        private void RefreshTargetStatus()
        {
            if (!combatMode)
                return;
            if (!attackCommitted)
                SetStatus("БОЕВОЙ РЕЖИМ · ВЫБЕРИТЕ ЦЕЛЬ ДЛЯ АВТООГНЯ",
                    new Color(1f, 0.64f, 0.3f, 1f));
            else if (selectedCombatTarget != null && selectedCombatTarget.IsDestroyed)
                SetStatus("ЦЕЛЬ УНИЧТОЖЕНА", new Color(0.72f, 0.76f, 0.8f, 1f));
            else
                SetStatus("ЦЕЛЬ: " + selectedTarget.DisplayName + " · АВТООГОНЬ",
                    new Color(1f, 0.4f, 0.34f, 1f));
        }

        private void SetStatus(string value, Color color)
        {
            if (statusText == null) return;
            statusText.text = value ?? string.Empty;
            statusText.color = color;
        }

        internal static void ApplyOnlineEvent(DLWOnlineCombatEvent combatEvent)
        {
            if (I == null || combatEvent == null || combatEvent.isSelf)
                return;
            I.SpawnEvent(combatEvent, null);
        }

        private void SpawnEvent(DLWOnlineCombatEvent combatEvent, Action impact)
        {
            if (combatEvent == null || string.IsNullOrWhiteSpace(combatEvent.eventId) ||
                !seenEvents.Add(combatEvent.eventId))
                return;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ProjectileResourcePath);
            if (sprite == null || worldRoot == null)
                return;
            Image image = DLWMarketUi.CreateImage(worldRoot, "CombatProjectile_" + combatEvent.eventId, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(26f, 68f);
            rect.SetAsLastSibling();
            double elapsed = 0d;
            if (DateTimeOffset.TryParse(combatEvent.startedAt, out DateTimeOffset started))
                elapsed = Math.Max(0d, (DateTimeOffset.UtcNow - started).TotalSeconds);
            rect.gameObject.AddComponent<DLWCombatProjectileView>().Configure(
                new Vector2(combatEvent.startX, combatEvent.startY),
                new Vector2(combatEvent.directionX, combatEvent.directionY),
                Mathf.Max(1f, combatEvent.speed), Mathf.Max(1f, combatEvent.travelDistance),
                (float)elapsed, impact);
        }

        internal static void ApplyServerHealth(int combatEntityId, float authoritativeHealth)
        {
            List<MonoBehaviour> behaviours = DLWCombatTargetRegistry.RentMatches(combatEntityId);
            try
            {
                for (int i = 0; i < behaviours.Count; i++)
                {
                    if (behaviours[i] == null || !(behaviours[i] is IDLWCombatTarget target) ||
                        target.CombatEntityId != combatEntityId) continue;
                    float desired = Mathf.Clamp(authoritativeHealth, 0f, target.MaximumHealth);
                    float delta = desired - target.CurrentHealth;
                    if (delta < -0.01f) target.ApplyDamage(-delta);
                    else if (delta > 0.01f) target.Repair(delta);
                }
            }
            finally
            {
                DLWCombatTargetRegistry.ReturnMatches(behaviours);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCombatProjectileView : MonoBehaviour
    {
        private RectTransform rect;
        private Vector2 start;
        private Vector2 direction;
        private float speed;
        private float maximumDistance;
        private float traveled;
        private Action impact;

        internal void Configure(Vector2 origin, Vector2 heading, float projectileSpeed,
            float travelDistance, float elapsedSeconds, Action impactAction)
        {
            rect = transform as RectTransform;
            start = origin;
            direction = heading.sqrMagnitude > 0.0001f ? heading.normalized : Vector2.up;
            speed = projectileSpeed;
            maximumDistance = travelDistance;
            traveled = Mathf.Clamp(speed * Mathf.Max(0f, elapsedSeconds), 0f, maximumDistance);
            impact = impactAction;
            if (rect != null)
            {
                rect.anchoredPosition = start + direction * traveled;
                rect.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            }
        }

        private void Update()
        {
            if (rect == null) { Destroy(gameObject); return; }
            traveled += speed * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            rect.anchoredPosition = start + direction * Mathf.Min(traveled, maximumDistance);
            if (traveled < maximumDistance) return;
            Action callback = impact;
            impact = null;
            callback?.Invoke();
            Destroy(gameObject);
        }
    }
}
