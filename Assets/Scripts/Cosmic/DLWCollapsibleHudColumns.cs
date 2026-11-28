using System.Collections;
using System.Collections.Generic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Shared landscape HUD, measured in logical phone points (390 high).</summary>
    [DisallowMultipleComponent]
    internal sealed partial class DLWCollapsibleHudColumns : MonoBehaviour
    {
        internal enum Side { Left, Right }
        private enum Group { World, Player, Ship, Tools }
        private sealed class PendingItem { internal RectTransform Rect; internal Side Side; internal bool Collapse; }
        private sealed class Item { internal RectTransform Rect, Cell; internal Group Group; internal bool WasActive; }
        private sealed class Column
        {
            internal RectTransform Root, Drawer, Content, Pager;
            internal Button Dock, FirstTab, SecondTab, Close;
            internal TMP_Text PageText, Title;
            internal bool Expanded, Second;
            internal int Page;
        }
        private static readonly List<PendingItem> Pending = new List<PendingItem>();
        private static DLWCollapsibleHudColumns current;
        private static readonly Color Gold = new Color(0.86f, 0.73f, 0.45f);
        private static readonly Color Cyan = new Color(0.47f, 0.86f, 0.9f);
        private static readonly Color Surface = new Color(0.035f, 0.075f, 0.105f, 1f);
        private readonly Column left = new Column(), right = new Column();
        private readonly List<Item> items = new List<Item>();
        private readonly List<RectTransform> panels = new List<RectTransform>();
        private readonly Dictionary<RectTransform, string> panelLocalizationKeys = new Dictionary<RectTransform, string>();
        private readonly Dictionary<TMP_Text, string> localizedLabels = new Dictionary<TMP_Text, string>();
        private RectTransform frame, phone, parking, panelParking, dismiss, detail, detailBody, activePanel, canvasRect;
        private TMP_Text detailTitle, locationTitle, territoryCaption;
        private Button detailClose;
        private Button detailDismiss;
        private RectTransform reputationPanel;
        private RectTransform sectorReputationDetail;
        private RectTransform expansionPanel;
        private const string ExpansionKey = "dlw.hud.expansion";
        private TMP_Text sectorReputationDetailText;
        private TMP_Text[] slumsUnlockStatuses = new TMP_Text[4];
        private readonly int[] slumsUnlockThresholds = {20,30,50,100};
        private Button viewSectorReputation;
        private GridLayoutGroup sectorReputationGrid;
        private readonly Button[] reputationSections = new Button[4];
        private readonly RectTransform[] reputationPages = new RectTransform[4];
        private readonly TMP_Text[] reputationRows = new TMP_Text[4];
        private static readonly string[] ReputationSectionKeys =
            { "dlw.hud.reputation.people", "dlw.hud.reputation.sectors", "dlw.hud.reputation.guilds", "dlw.library.factions" };
        private int reputationRequest;
        private string activePanelLocalizationKey;
        private bool imperialArrival;
        private bool verticalArrival;
        private CanvasGroup arrivalNotice;
        private DLWSector34ArrivalPlaque sector34Arrival;
        private DLWArgusArrivalPlaque argusArrival;
        private float arrivalStartedAt;
        private Vector2 lastCanvasSize, lastRootSize;
        private Rect lastSafeArea;
        private float nextLayoutAt;
        private Button layoutLock;
        private bool? renderedLayoutLocked;
        private DLWProfessionsPanel professionsPanel;

        private void RefreshLayoutLock()
        {
            if (layoutLock == null) return;
            bool locked = DLWCharacterQuickSlotsRuntime.LayoutLocked;
            if (renderedLayoutLocked == locked) return;
            renderedLayoutLocked = locked;
            layoutLock.transition = Selectable.Transition.None;
            DLWPhoneHudStyle.ApplyGlass(layoutLock.image);
            var outline = layoutLock.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            var icon = DLWPhoneHudStyle.Icon(layoutLock.image.rectTransform,
                locked ? "locked" : "unlocked", locked ? Gold : Cyan, 24f, 10f);
            layoutLock.gameObject.name = locked ? "LayoutLocked" : "LayoutUnlocked";
            if (systemsArtRoot != null) LayoutSlumsSystemsHeader();
        }

        internal static void ToggleCameraAt(RectTransform slot, bool rightSide)
        {
            // Compatibility entry point for saved layouts and older callers. Zoom is now
            // performed directly on the world with pinch or mouse-wheel input.
        }

        internal static void Create(RectTransform safeArea)
        {
            if (safeArea == null || safeArea.GetComponent<DLWCollapsibleHudColumns>() != null) return;
            safeArea.gameObject.AddComponent<DLWCollapsibleHudColumns>().Build(safeArea);
        }
        internal static void Register(RectTransform item, Side side, float height = 58f, bool collapseAfterClick = true)
        {
            if (item == null) return;
            if (current != null && current.gameObject.scene == item.gameObject.scene) current.Attach(item, side, collapseAfterClick);
            else Pending.Add(new PendingItem { Rect = item, Side = side, Collapse = collapseAfterClick });
        }
        internal static void RegisterPersistentShortcut(RectTransform item, Side side, int slot, bool collapseAfterClick = true)
            => Register(item, side, 58f, collapseAfterClick);

        internal static Button RegisterVoiceShortcut()
        {
            if (current == null || !AllowsWorldControls(current.gameObject.scene)) return null;
            Button button = MakeButton(current.parking, "ProximityVoiceShortcut",
                "Микрофон · перетащите в слот", Cyan, null);
            current.Attach(button.image.rectTransform, Side.Right, false);
            return button;
        }

        internal static void RegisterPanel(RectTransform uiRoot, RectTransform panel, string caption)
            => RegisterLocalizedPanel(uiRoot, panel, caption, null);

        internal static void RegisterLocalizedPanel(RectTransform uiRoot, RectTransform panel, string fallbackCaption, string localizationKey)
        {
            Create(uiRoot);
            DLWCollapsibleHudColumns hud = uiRoot.GetComponent<DLWCollapsibleHudColumns>();
            if (hud == null || panel == null || hud.panels.Contains(panel)) return;
            hud.panels.Add(panel);
            if (!string.IsNullOrWhiteSpace(localizationKey)) hud.panelLocalizationKeys[panel] = localizationKey;
            panel.SetParent(hud.panelParking, false);
            string Caption() => string.IsNullOrWhiteSpace(localizationKey) ? fallbackCaption : GameLocalization.Text(localizationKey);
            Button launcher = MakeButton(hud.parking, panel.name + "Launcher", Caption(), Cyan,
                () => hud.OpenPanel(panel, fallbackCaption, localizationKey));
            if (!string.IsNullOrWhiteSpace(localizationKey))
                hud.localizedLabels[launcher.GetComponentInChildren<TMP_Text>(true)] = localizationKey;
            hud.Attach(launcher.image.rectTransform, Side.Right, false);
        }
        internal static RectTransform FindPanel(RectTransform uiRoot, string name)
        {
            DLWCollapsibleHudColumns hud = uiRoot != null ? uiRoot.GetComponent<DLWCollapsibleHudColumns>() : null;
            if (hud != null) foreach (RectTransform panel in hud.panels) if (panel != null && panel.name == name) return panel;
            return uiRoot != null ? uiRoot.Find(name) as RectTransform : null;
        }
        internal static Button RegisterDeveloperAction(RectTransform uiRoot, UnityAction action)
        {
            Create(uiRoot);
            DLWCollapsibleHudColumns hud = uiRoot != null ? uiRoot.GetComponent<DLWCollapsibleHudColumns>() : null;
            if (hud == null) return null;
            Button button = MakeButton(hud.parking, "DeveloperEditorLauncher", "Редактор объектов", Cyan, action);
            hud.Attach(button.image.rectTransform, Side.Right, true);
            return button;
        }
        internal static void PlaceZoom(RectTransform uiRoot, RectTransform controls)
        {
            // Retained only while older world builders still call it. The launcher and
            // +/- controls are retired in favor of direct pinch and mouse-wheel zoom.
            if (controls != null) controls.gameObject.SetActive(false);
        }
        internal static void SetLocationTitle(RectTransform uiRoot, string title)
        {
            Create(uiRoot);
            uiRoot.GetComponent<DLWCollapsibleHudColumns>().locationTitle.text = ArrivalTitle(title);
        }

        private void Build(RectTransform safeArea)
        {
            current = this;
            canvasRect = safeArea.GetComponentInParent<Canvas>().transform as RectTransform;
            frame = MakeRect(safeArea, "MobileHudSafeArea");
            phone = MakeRect(frame, "Phone390Layout");
            phone.anchorMin = phone.anchorMax = phone.pivot = Vector2.zero;
            // Anchor changes do not reset the position inherited when parenting.
            // The phone layout must start exactly at the physical safe-area origin.
            phone.anchoredPosition = Vector2.zero;
            parking = MakeRect(phone, "RegisteredControls");
            parking.gameObject.SetActive(false);
            // Fleet mode requests run coroutines on the panel: hiding must not disable them.
            panelParking = MakeRect(phone, "HiddenSystemPanels");
            CanvasGroup hiddenPanels = panelParking.gameObject.AddComponent<CanvasGroup>();
            hiddenPanels.alpha = 0f; hiddenPanels.interactable = false; hiddenPanels.blocksRaycasts = false;
            Button dismissButton = MakeButton(phone, "DismissMenus", string.Empty, Color.clear, CollapseAll);
            dismiss = dismissButton.image.rectTransform; Stretch(dismiss);
            dismissButton.image.color = Color.clear;
            dismissButton.GetComponent<Outline>().enabled = false;
            dismiss.gameObject.SetActive(false);
            BuildColumn(left, Side.Left); BuildColumn(right, Side.Right);
            DLWCharacterQuickSlotsRuntime.Create(phone);
            DLWCharacterQuickSlotsRuntime.RegisterDock(left.Dock, "menu", GameLocalization.Text("dlw.hud.menu"), "menu");
            DLWCharacterQuickSlotsRuntime.RegisterDock(right.Dock, "systems", GameLocalization.Text("dlw.hud.systems"), "settings-hub");
            left.Dock.gameObject.SetActive(false);
            right.Dock.gameObject.SetActive(false);
            detail = Panel(phone, "SystemDetail", Surface, Cyan).rectTransform;
            detail.anchorMin = detail.anchorMax = detail.pivot = Vector2.one;
            detail.anchoredPosition = new Vector2(-64f, -76f); detail.sizeDelta = new Vector2(360f, 292f);
            detailTitle = Text(detail, "Title", string.Empty, 18f, Color.white);
            Place(detailTitle.rectTransform, new Vector2(12f, -8f), new Vector2(285f, 36f));
            Button back = MakeButton(detail, "BackToSystems", "×", Cyan, () =>
            {
                if (activePanel == sectorReputationDetail)
                {
                    OpenReputationSection(1);
                    return;
                }
                if (activePanel != reputationPanel && activePanel != null &&
                    System.Array.IndexOf(reputationPages, activePanel) >= 0)
                {
                    OpenPanel(reputationPanel, "", "dlw.hud.reputation");
                    return;
                }
                bool returnToWorld = activePanel == reputationPanel || activePanel == expansionPanel;
                CloseDetail();
                Column column = returnToWorld ? left : right;
                if (returnToWorld) column.Second = false;
                column.Expanded = true;
                Render(column);
            });
            Place(back.image.rectTransform, new Vector2(308f, -2f), new Vector2(48f, 44f));
            detailBody = MakeRect(detail, "Body");
            detailBody.anchorMin = Vector2.zero; detailBody.anchorMax = Vector2.one;
            detailBody.offsetMin = new Vector2(12f, 12f); detailBody.offsetMax = new Vector2(-12f, -48f);
            Region(detailTitle.rectTransform, new Vector2(.025f,.84f), new Vector2(.82f,.97f));
            CornerButton(back);
            detailClose = back;
            Region(detailBody, new Vector2(.025f,.035f), new Vector2(.975f,.81f));
            DLWPhoneHudStyle.ApplyGlass(detail.GetComponent<Image>());
            detail.gameObject.SetActive(false);
            Sprite slumsPlaque = gameObject.scene.name == "DLW_ShadowsQuarter"
                ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Heraldry/slums_arrival_plaque") : null;
            verticalArrival = slumsPlaque != null;
            Image noticeBackground = MakeRect(phone, "SectorArrivalNotice").gameObject.AddComponent<Image>();
            if (slumsPlaque != null)
                noticeBackground.sprite = slumsPlaque;
            else
                DLWPhoneHudStyle.ApplyGlass(noticeBackground);
            noticeBackground.raycastTarget = false;
            RectTransform noticeRect = noticeBackground.rectTransform;
            Canvas arrivalCanvas = noticeBackground.gameObject.AddComponent<Canvas>();
            arrivalCanvas.overrideSorting = true;
            arrivalCanvas.sortingOrder = 32750;
            noticeRect.anchorMin = new Vector2(.14f, .35f);
            noticeRect.anchorMax = new Vector2(.86f, .65f);
            noticeRect.offsetMin = noticeRect.offsetMax = Vector2.zero;
            if (slumsPlaque != null)
            {
                noticeRect.anchorMin = new Vector2(.14f, .5f);
                noticeRect.anchorMax = new Vector2(.86f, .5f);
                var aspect = noticeBackground.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                aspect.aspectRatio = slumsPlaque.rect.width / slumsPlaque.rect.height;
            }
            imperialArrival = HasImperialArrivalCrest(gameObject.scene.name);
            if (imperialArrival)
            {
                Image crest = MakeRect(noticeRect, "ImperialControlCrest").gameObject.AddComponent<Image>();
                crest.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Heraldry/imperial_crest_approved");
                crest.preserveAspect = true;
                crest.raycastTarget = false;
                crest.rectTransform.anchorMin = new Vector2(0f, 0f);
                crest.rectTransform.anchorMax = new Vector2(0f, 1f);
                crest.rectTransform.offsetMin = new Vector2(16f, 10f);
                crest.rectTransform.offsetMax = new Vector2(88f, -10f);
                if (slumsPlaque != null)
                {
                    crest.rectTransform.anchorMin = new Vector2(.033f, .16f);
                    crest.rectTransform.anchorMax = new Vector2(.185f, .81f);
                    crest.rectTransform.offsetMin = crest.rectTransform.offsetMax = Vector2.zero;
                }
                if (crest.sprite == null) { crest.gameObject.SetActive(false); imperialArrival = false; }
            }
            locationTitle = Text(noticeRect, "LocationTitle", ArrivalTitle(DLWOrbitalRouteCatalog.GetLocationInfo(gameObject.scene.name).Title), 36f, Gold);
            Stretch(locationTitle.rectTransform);
            locationTitle.rectTransform.offsetMin = new Vector2(imperialArrival ? 104f : 24f, 22f);
            locationTitle.rectTransform.offsetMax = new Vector2(-24f, -32f);
            TMP_FontAsset brandFont = MainLobbyButtonStyle.Font;
            if (brandFont != null) locationTitle.font = brandFont;
            locationTitle.fontStyle = FontStyles.Bold;
            locationTitle.characterSpacing = 1.6f;
            locationTitle.color = Color.white;
            locationTitle.enableVertexGradient = true;
            locationTitle.colorGradient = new VertexGradient(
                new Color(1f, .92f, .67f), new Color(1f, .92f, .67f),
                new Color(.78f, .55f, .23f), new Color(.78f, .55f, .23f));
            Shadow titleShadow = locationTitle.gameObject.AddComponent<Shadow>();
            titleShadow.effectColor = new Color(0f, 0f, 0f, .85f);
            titleShadow.effectDistance = new Vector2(0f, -1f);
            locationTitle.alignment = TextAlignmentOptions.Center;
            locationTitle.enableAutoSizing = true;
            locationTitle.fontSizeMin = 18f;
            locationTitle.fontSizeMax = 36f;
            territoryCaption = Text(noticeRect, "TerritoryCaption", GameLocalization.Text(imperialArrival
                ? "dlw.hud.empire_territory" : "dlw.hud.sector_arrival"), 13f, new Color(.66f, .77f, .8f));
            territoryCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            territoryCaption.rectTransform.anchorMax = Vector2.one;
            territoryCaption.rectTransform.offsetMin = new Vector2(imperialArrival ? 104f : 24f, -29f);
            territoryCaption.rectTransform.offsetMax = new Vector2(-24f, -12f);
            if (slumsPlaque != null)
            {
                locationTitle.rectTransform.anchorMin = new Vector2(.22f, .24f);
                locationTitle.rectTransform.anchorMax = new Vector2(.95f, .76f);
                locationTitle.rectTransform.offsetMin = locationTitle.rectTransform.offsetMax = Vector2.zero;
                territoryCaption.gameObject.SetActive(false);
            }
            territoryCaption.alignment = TextAlignmentOptions.Center;
            territoryCaption.characterSpacing = 2.4f;
            if (brandFont != null) territoryCaption.font = brandFont;
            Image rule = MakeRect(noticeRect, "TitleAccentRule").gameObject.AddComponent<Image>();
            rule.color = new Color(.82f, .64f, .32f, .55f);
            rule.raycastTarget = false;
            rule.rectTransform.anchorMin = new Vector2(.32f, 0f);
            rule.rectTransform.anchorMax = new Vector2(.78f, 0f);
            rule.rectTransform.offsetMin = new Vector2(0f, 16f);
            rule.rectTransform.offsetMax = new Vector2(0f, 17f);
            arrivalNotice = noticeBackground.gameObject.AddComponent<CanvasGroup>();
            arrivalNotice.blocksRaycasts = false;
            arrivalNotice.interactable = false;
            arrivalNotice.alpha = 0f;
            arrivalStartedAt = Time.unscaledTime;
            if (gameObject.scene.name == "DLW_ShadowsQuarter")
            {
                sector34Arrival = DLWSector34ArrivalPlaque.TryBuild(noticeRect, arrivalNotice);
                if (sector34Arrival != null)
                {
                    // The one-shot vector assembly owns this notice; keep legacy labels
                    // as inactive references for existing SetLocationTitle/localization calls.
                    noticeBackground.enabled = false;
                    locationTitle.gameObject.SetActive(false);
                    territoryCaption.gameObject.SetActive(false);
                    rule.gameObject.SetActive(false);
                    Transform oldCrest = noticeRect.Find("ImperialControlCrest");
                    if (oldCrest != null) oldCrest.gameObject.SetActive(false);
                    var aspect = noticeRect.GetComponent<AspectRatioFitter>();
                    if (aspect == null) aspect = noticeRect.gameObject.AddComponent<AspectRatioFitter>();
                    aspect.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                    aspect.aspectRatio = 1600f / 360f;
                    noticeRect.anchorMin = new Vector2(.14f, .5f);
                    noticeRect.anchorMax = new Vector2(.86f, .5f);
                    noticeRect.offsetMin = noticeRect.offsetMax = Vector2.zero;
                }
            }
            if (sector34Arrival == null &&
                (gameObject.scene.name == DynastyDistrictCatalog.GateScene ||
                 gameObject.scene.name == DynastyDistrictCatalog.GateGuardScene))
            {
                argusArrival = DLWArgusArrivalPlaque.TryBuild(noticeRect, arrivalNotice);
                if (argusArrival != null)
                {
                    // The authored ARGUS plaque owns this notice. Hidden legacy labels remain
                    // valid for SetLocationTitle and the shared localization refresh.
                    noticeBackground.enabled = false;
                    locationTitle.gameObject.SetActive(false);
                    territoryCaption.gameObject.SetActive(false);
                    rule.gameObject.SetActive(false);
                    Transform oldCrest = noticeRect.Find("ImperialControlCrest");
                    if (oldCrest != null) oldCrest.gameObject.SetActive(false);
                    var aspect = noticeRect.GetComponent<AspectRatioFitter>();
                    if (aspect == null) aspect = noticeRect.gameObject.AddComponent<AspectRatioFitter>();
                    aspect.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
                    aspect.aspectRatio = 1600f / 360f;
                    noticeRect.anchorMin = new Vector2(.14f, .5f);
                    noticeRect.anchorMax = new Vector2(.86f, .5f);
                    noticeRect.offsetMin = noticeRect.offsetMax = Vector2.zero;
                }
            }

            Button profile = MakeButton(parking, "GameProfileShortcut", GameLocalization.Text("dlw.hud.profile"), Gold, OpenGameProfile);
            localizedLabels[profile.GetComponentInChildren<TMP_Text>(true)] = "dlw.hud.profile";
            Attach(profile.image.rectTransform, Side.Left, true);
            RectTransform chronology = MakeRect(panelParking, "ChronologyPanel");
            RegisterLocalizedPanel(safeArea, chronology, "Хронология", "dlw.hud.chronology");
            DLWRadioWindow.Create(safeArea);
            Button radio = MakeButton(parking, "RadioLauncher", "Radio", Cyan, DLWRadioWindow.Open);
            Attach(radio.image.rectTransform, Side.Right, true);
            DLWSettingsPanelRuntime.Create(safeArea);
            DLWControlSettingsRuntime.Create(safeArea);
            Button professions = MakeButton(parking, "ProfessionsLauncher", GameLocalization.Text("dlw.professions.title"), Gold, () =>
            {
                if (professionsPanel == null) professionsPanel = DLWProfessionsPanel.Create(phone);
                frame.SetAsLastSibling();
                professionsPanel.Show();
            });
            localizedLabels[professions.GetComponentInChildren<TMP_Text>(true)] = "dlw.professions.title";
            Attach(professions.image.rectTransform, Side.Left, true);
            Button contacts = MakeButton(parking, "ContactsLauncher", GameLocalization.Text("dlw.contact.contacts"), Cyan,
                () => DLWContactsPanel.Open(safeArea));
            localizedLabels[contacts.GetComponentInChildren<TMP_Text>(true)] = "dlw.contact.contacts";
            Attach(contacts.image.rectTransform, Side.Left, true);
            if (AllowsWorldControls(gameObject.scene))
            {
                const string menuKey = "dlw.hud.main_menu";
                Button mainMenu = MakeButton(parking, "MainMenuLauncher", GameLocalization.Text(menuKey), Cyan, null);
                mainMenu.onClick.AddListener(() =>
                {
                    mainMenu.interactable = false;
                    CollapseAll();
                    SceneManager.LoadScene("DynastyLegacy");
                });
                localizedLabels[mainMenu.GetComponentInChildren<TMP_Text>(true)] = menuKey;
                Attach(mainMenu.image.rectTransform, Side.Right, false);
            }
            for (int i = Pending.Count - 1; i >= 0; i--)
            {
                PendingItem pending = Pending[i];
                if (pending.Rect == null) { Pending.RemoveAt(i); continue; }
                if (pending.Rect.gameObject.scene != gameObject.scene) continue;
                Attach(pending.Rect, pending.Side, pending.Collapse); Pending.RemoveAt(i);
            }
            BuildReputationPanel();
            expansionPanel = MakeRect(panelParking, "ExpansionPanel");
            Button expansion = MakeButton(parking, "ExpansionLauncher", GameLocalization.Text(ExpansionKey), Gold,
                () => { CollapseAll(); DLWAchievementsWindow.Open(canvasRect); });
            localizedLabels[expansion.GetComponentInChildren<TMP_Text>(true)] = ExpansionKey;
            Attach(expansion.image.rectTransform, Side.Left, false);
            RefreshFrame(); Render(left); Render(right);
        }

        // Static territory presentation only; unknown/external territories must not inherit the Empire crest.
        private static string ArrivalTitle(string title)
        {
            int separator = title.LastIndexOf('·');
            if (separator < 0) return title;
            string suffix = title.Substring(separator + 1).Trim();
            return suffix.Length > 0 && char.IsDigit(suffix[suffix.Length - 1])
                ? title.Substring(0, separator).TrimEnd() : title;
        }

        private static bool HasImperialArrivalCrest(string scene)
        {
            if (scene == DynastyOrbitCatalog.Capital.SceneName || scene == "DLW_ShadowsQuarter") return true;
            foreach (DynastyOrbitNodeDefinition node in DynastyOrbitCatalog.Nodes)
            {
                if (node.SceneName != scene) continue;
                return node.Belt == DynastyOrbitBelt.Imperial || node.Belt == DynastyOrbitBelt.Civic ||
                    node.Belt == DynastyOrbitBelt.Defense || node.LocationId == "16" ||
                    node.LocationId == "20" || node.LocationId == "31" || node.LocationId == "33";
            }
            return false;
        }
        private void Start()
        {
            // Keep header objects/references alive for scene controllers; move only navigation.
            RectTransform safeArea = (RectTransform)transform;
            TMP_Text[] labels = safeArea.GetComponentsInChildren<TMP_Text>(true);
            foreach (TMP_Text label in labels)
            {
                if (label.transform.IsChildOf(frame)) continue;
                if (label.name == "Cluster")
                {
                    Transform header = label.transform.parent;
                    Image background = header.GetComponent<Image>();
                    if (background != null) { background.color = Color.clear; background.raycastTarget = false; }
                    Outline border = header.GetComponent<Outline>(); if (border != null) border.enabled = false;
                    foreach (Button button in header.GetComponentsInChildren<Button>(true))
                    {
                        if (button.name == "Back") Register(button.image.rectTransform, Side.Left);
                        // The orbital map is already available from the shared HUD.
                        // Do not leave the old sector-header launcher floating above it.
                        else if (button.name == "ReturnToOrbit") button.gameObject.SetActive(false);
                    }
                    foreach (TMP_Text old in header.GetComponentsInChildren<TMP_Text>(true))
                        if (old.transform.parent == header) old.enabled = false;
                }
                else if (label.transform.parent == safeArea && (label.name == "Title" || label.name == "Subtitle"))
                    label.enabled = false;
            }
        }
        private void BuildColumn(Column column, Side side)
        {
            Color accent = side == Side.Left ? Gold : Cyan;
            column.Root = MakeRect(phone, "Hud" + side + "Column");
            column.Root.anchorMin = column.Root.anchorMax = column.Root.pivot = side == Side.Left
                ? new Vector2(0f, 1f) : Vector2.one;
            column.Root.anchoredPosition = new Vector2(side == Side.Left ? 16f : -16f, -12f);
            column.Root.sizeDelta = new Vector2(170f, 56f);
            column.Dock = MakeButton(column.Root, "Toggle", side == Side.Left ? "Меню" : "Системы", accent, () => Toggle(column));
            Stretch(column.Dock.image.rectTransform); column.Dock.GetComponentInChildren<TMP_Text>().fontSize = 19f;
            DLWPhoneHudStyle.Button(column.Dock, side == Side.Left ? "menu" : "settings-hub", side == Side.Left ? "Меню" : "Системы", true);
            DLWPhoneHudStyle.ApplyGlass(column.Dock.image);
            column.Drawer = Panel(column.Root, "Drawer", Surface, accent).rectTransform;
            column.Drawer.anchorMin = column.Drawer.anchorMax = column.Drawer.pivot = side == Side.Left
                ? new Vector2(0f, 1f) : Vector2.one;
            column.Drawer.anchoredPosition = new Vector2(side == Side.Left ? 48f : -48f, -64f); column.Drawer.sizeDelta = new Vector2(360f, 292f);
            column.Title = Text(column.Drawer, "Title", GameLocalization.Text(side == Side.Left
                ? "dlw.hud.world_player" : "dlw.hud.ship_systems"), 18f, Color.white);
            column.Title.fontStyle = FontStyles.Bold;
            Place(column.Title.rectTransform, new Vector2(12f, -2f), new Vector2(284f, 42f));
            Button close = MakeButton(column.Drawer, "Close", "×", accent, CollapseAll);
            close.image.color = Color.clear;
            close.GetComponent<Outline>().enabled = false;
            close.GetComponentInChildren<TMP_Text>().color = new Color(0.7f, 0.77f, 0.8f);
            Place(close.image.rectTransform, new Vector2(308f, 0f), new Vector2(48f, 44f));
            if (side == Side.Right)
            {
                column.Title.rectTransform.sizeDelta = new Vector2(244f, 42f);
                column.Title.enableAutoSizing = true; column.Title.fontSizeMin = 14f; column.Title.fontSizeMax = 18f;
                layoutLock = MakeButton(column.Drawer, "LayoutLock", "", accent, () =>
                {
                    DLWCharacterQuickSlotsRuntime.ToggleLayoutLock();
                    RefreshLayoutLock();
                });
                Place(layoutLock.image.rectTransform, new Vector2(262f, 0f), new Vector2(44f,44f));
                RefreshLayoutLock();
            }
            column.FirstTab = MakeButton(column.Drawer, "FirstTab", GameLocalization.Text(side == Side.Left ? "dlw.hud.world" : "dlw.hud.ship"), accent, () => SelectTab(column, false));
            column.SecondTab = MakeButton(column.Drawer, "SecondTab", GameLocalization.Text(side == Side.Left ? "dlw.hud.player" : "dlw.hud.other"), accent, () => SelectTab(column, true));
            Place(column.FirstTab.image.rectTransform, new Vector2(12f, -44f), new Vector2(165f, 44f));
            Place(column.SecondTab.image.rectTransform, new Vector2(183f, -44f), new Vector2(165f, 44f));
            column.Content = MakeRect(column.Drawer, "Content"); Place(column.Content, new Vector2(12f, -96f), new Vector2(336f, 184f));
            column.Pager = MakeRect(column.Drawer, "MorePages"); Place(column.Pager, new Vector2(12f, -236f), new Vector2(336f, 44f));
            Button previous = MakeButton(column.Pager, "Previous", "‹", accent, () => { column.Page--; Render(column); });
            Place(previous.image.rectTransform, Vector2.zero, new Vector2(56f, 44f));
            Button next = MakeButton(column.Pager, "Next", "›", accent, () => { column.Page++; Render(column); });
            Place(next.image.rectTransform, new Vector2(280f, 0f), new Vector2(56f, 44f));
            column.PageText = Text(column.Pager, "Page", string.Empty, 15f, Color.white);
            Place(column.PageText.rectTransform, new Vector2(70f, 0f), new Vector2(196f, 44f)); column.PageText.alignment = TextAlignmentOptions.Center;
            // Keep existing hierarchy/registration paths, but fill the safe-area frame.
            DLWPhoneHudStyle.ApplyGlass(column.Drawer.GetComponent<Image>());
            Region(column.Title.rectTransform, new Vector2(.025f,.855f), new Vector2(.79f,.98f));
            if (side == Side.Left)
            {
                Region(column.Title.rectTransform, new Vector2(.12f,.855f), new Vector2(.88f,.98f));
                column.Title.alignment = TextAlignmentOptions.Center;
            }
            column.Title.enableAutoSizing = true; column.Title.fontSizeMin = 20f; column.Title.fontSizeMax = 28f;
            CornerButton(close);
            column.Close = close;
            if (side == Side.Right)
            {
                layoutLock.image.rectTransform.anchorMin = layoutLock.image.rectTransform.anchorMax = new Vector2(1f,1f);
                layoutLock.image.rectTransform.pivot = Vector2.one;
                layoutLock.image.rectTransform.anchoredPosition = new Vector2(-68f,-12f);
                layoutLock.image.rectTransform.sizeDelta = new Vector2(44f,44f);
            }
            Region(column.FirstTab.image.rectTransform,new Vector2(.025f,.735f),new Vector2(.49f,.845f));
            Region(column.SecondTab.image.rectTransform,new Vector2(.51f,.735f),new Vector2(.975f,.845f));
            StyleHudTab(column.FirstTab);
            StyleHudTab(column.SecondTab);
            Region(column.Content,new Vector2(.025f,.17f),new Vector2(.975f,.70f));
            Region(column.Pager,new Vector2(.025f,.025f),new Vector2(.975f,.145f));
            Region(previous.image.rectTransform,Vector2.zero,new Vector2(.12f,1f));
            Region(next.image.rectTransform,new Vector2(.88f,0f),Vector2.one);
            Region(column.PageText.rectTransform,new Vector2(.15f,0f),new Vector2(.85f,1f));
            previous.GetComponentInChildren<TMP_Text>(true).fontSize = 29f;
            next.GetComponentInChildren<TMP_Text>(true).fontSize = 29f;
            column.PageText.fontSize = 17f;
            column.PageText.fontStyle = FontStyles.Bold;
        }
        private static Group Classify(RectTransform item, Side side)
        {
            string name = item.name;
            if (name == "StatusTab" || name == "CargoStorageToggle" || name == "ShipModesPanelLauncher") return Group.Ship;
            if (side == Side.Right) return Group.Tools;
            if (name == "ProfessionsLauncher" || name == "ContactsLauncher") return Group.Player;
            if (name == "GameProfileShortcut" || name == "WalletTab" || name.Contains("Character") || name.Contains("Lineage") || name.Contains("Quest") || name.Contains("Dynasty")) return Group.Player;
            return Group.World;
        }
        private void Attach(RectTransform item, Side side, bool collapse)
        {
            foreach (Item registered in items) if (registered.Rect == item) return;
            RectTransform cell = MakeRect(parking, item.name + "Cell");
            item.SetParent(cell, false); item.localScale = Vector3.one; Stretch(item);
            Group group = Classify(item, side); items.Add(new Item { Rect = item, Cell = cell, Group = group });
            foreach (TMP_Text label in item.GetComponentsInChildren<TMP_Text>(true))
            {
                label.fontSize = 16f; label.enableAutoSizing = false; label.overflowMode = TextOverflowModes.Overflow;
                DLWPhoneHudStyle.ReadingText(label);
                label.text = label.text.Replace("◇", "").Replace("□", "").Trim();
                MainLobbyButtonStyle.ApplyFont(label);
            }
            foreach (Button button in item.GetComponentsInChildren<Button>(true))
            {
                if (collapse)
                {
                    Button.ButtonClickedEvent original = button.onClick;
                    button.onClick = new Button.ButtonClickedEvent();
                    button.onClick.AddListener(() => { CollapseAll(); original.Invoke(); });
                }
                if (button.targetGraphic != null) button.targetGraphic.color = new Color(0.065f, 0.135f, 0.175f, 1f);
                StyleMenuLauncher(button, item.name, group);
            }
            DLWCharacterQuickSlotsRuntime.RegisterTab(item);
            Render(group == Group.World || group == Group.Player ? left : right);
        }
        private void Render(Column column)
        {
            RefreshLayoutLock();
            if (TryRenderSlumsWorldMenu(column)) return;
            if (TryRenderSlumsSystemsMenu(column)) return;
            bool isLeft = column == left;
            Group group = isLeft ? (column.Second ? Group.Player : Group.World) : (column.Second ? Group.Tools : Group.Ship);
            int count = 0;
            foreach (Item item in items)
            {
                bool belongs = isLeft ? item.Group == Group.World || item.Group == Group.Player : item.Group == Group.Ship || item.Group == Group.Tools;
                if (!belongs) continue;
                item.WasActive = item.Rect != null && item.Rect.gameObject.activeSelf;
                if (item.WasActive && item.Group == group) count++;
            }
            const int capacity = 6; bool paged = count > capacity;
            int pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)capacity));
            column.Page = (column.Page % pages + pages) % pages;
            column.Pager.gameObject.SetActive(paged); column.PageText.text = (column.Page + 1) + " / " + pages;
            int index = 0;
            foreach (Item item in items)
            {
                if (item.Rect == null) continue;
                bool belongs = isLeft ? item.Group == Group.World || item.Group == Group.Player : item.Group == Group.Ship || item.Group == Group.Tools;
                if (!belongs) continue;
                bool shown = item.Group == group && item.Rect.gameObject.activeSelf;
                int slot = shown ? index++ - column.Page * capacity : -1;
                shown &= slot >= 0 && slot < capacity;
                Transform targetParent = shown ? column.Content : parking;
                if (item.Cell.parent != targetParent) item.Cell.SetParent(targetParent, false);
                if (shown)
                {
                    float x = slot % 2 * .51f, top = 1f - slot / 2 * .345f;
                    Region(item.Cell,new Vector2(x,top-.31f),new Vector2(x+.49f,top));
                }
            }
            DLWPhoneHudStyle.Tab(column.FirstTab, !column.Second);
            DLWPhoneHudStyle.Tab(column.SecondTab, column.Second);
            Transform chevron = column.Dock.transform.Find("PhoneHudChevron");
            if (chevron != null) chevron.localEulerAngles = new Vector3(0f, 0f, column.Expanded ? 180f : 0f);
            HideLegacyIcons();
            column.Drawer.gameObject.SetActive(column.Expanded);
            if(column.Expanded && !DLWCharacterQuickSlotsRuntime.IsDraggingShortcut)column.Root.SetAsLastSibling();
            dismiss.gameObject.SetActive(left.Expanded || right.Expanded || activePanel != null);
            DLWCharacterQuickSlotsRuntime.SetMenuOverlay(left.Expanded || right.Expanded || activePanel != null);
        }
        private void Toggle(Column column)
        {
            bool expanded = !column.Expanded; CollapseAll(); column.Expanded = expanded;
            if (expanded) frame.SetAsLastSibling();
            Render(column);
        }
        private void SelectTab(Column column, bool second)
        {
            column.Second = second;
            column.Page = 0;
            Render(column);
        }

        private void BuildReputationPanel()
        {
            reputationPanel = MakeRect(panelParking, "ReputationPanel");
            for (int i = 0; i < ReputationSectionKeys.Length; i++)
            {
                int section = i;
                var page = reputationPages[i] = MakeRect(panelParking, "ReputationPage_" + i);
                Button choice = MakeButton(reputationPanel, "ReputationSection_" + i,
                    GameLocalization.Text(ReputationSectionKeys[i]), Gold, () => OpenReputationSection(section));
                reputationSections[i] = choice;
                float x = i % 2 * .51f;
                float bottom = i < 2 ? .51f : .03f;
                Region(choice.image.rectTransform, new Vector2(x,bottom), new Vector2(x+.49f,bottom+.44f));
                StyleHudTab(choice, 27f);
            }
            reputationRows[0] = Text(reputationPages[0], "PeopleReputation", "", 24f, Color.white);
            BuildSectorReputationPage();
            reputationRows[2] = Text(reputationPages[2], "GuildReputation", "", 28f, Color.white);
            reputationRows[3] = Text(reputationPages[3], "FactionReputation", "", 28f, Color.white);
            foreach (int index in new[] { 0, 2, 3 })
            {
                reputationRows[index].alignment = TextAlignmentOptions.Center;
                Region(reputationRows[index].rectTransform, new Vector2(.06f,.39f), new Vector2(.94f,.66f));
            }
            Button launcher = MakeButton(parking, "ReputationLauncher", GameLocalization.Text("dlw.hud.reputation"),
                Gold, () => OpenPanel(reputationPanel, "", "dlw.hud.reputation"));
            Attach(launcher.image.rectTransform, Side.Left, false);
        }

        private void OpenReputationSection(int section)
        {
            OpenPanel(reputationPages[section], "", ReputationSectionKeys[section]);
            RefreshReputation(section);
        }

        private void BuildSectorReputationPage()
        {
            RectTransform viewport = MakeRect(reputationPages[1], "SectorViewport");
            Region(viewport, new Vector2(.01f,.035f), new Vector2(.99f,.96f));
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            var cards = MakeRect(viewport, "SectorCards");
            cards.anchorMin = Vector2.up;
            cards.anchorMax = Vector2.one;
            cards.pivot = new Vector2(.5f,1f);
            cards.sizeDelta = Vector2.zero;
            cards.anchoredPosition = Vector2.zero;
            sectorReputationGrid = cards.gameObject.AddComponent<GridLayoutGroup>();
            sectorReputationGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            sectorReputationGrid.constraintCount = 2;
            sectorReputationGrid.spacing = new Vector2(12f,12f);
            cards.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport;
            scroll.content = cards;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var card = Panel(cards, "SlumsReputationCard", Surface, Gold).rectTransform;
            DLWPhoneHudStyle.GlassPanel(card.GetComponent<Image>(), 14f);
            reputationRows[1] = DLWMissingChildQuest.AddSlumsReputationLabel(card, 19f,
                new Vector2(.04f,.43f), new Vector2(.96f,.96f), TextAnchor.MiddleCenter);
            viewSectorReputation = MakeButton(card, "ViewSectorReputation", GameLocalization.Text("dlw.slums.work.view"), Gold,
                () =>
                {
                    OpenPanel(sectorReputationDetail, "", "dlw.atlas.34");
                    RefreshSectorReputationDetail();
                });
            Region(viewSectorReputation.image.rectTransform, new Vector2(.26f,.08f), new Vector2(.74f,.42f));
            StyleHudTab(viewSectorReputation, 17f);

            sectorReputationDetail = MakeRect(panelParking, "SlumsReputationDetail");
            sectorReputationDetailText = DLWMissingChildQuest.AddSlumsReputationLabel(sectorReputationDetail, 30f,
                new Vector2(.06f,.81f), new Vector2(.94f,.96f), TextAnchor.MiddleCenter);
            string[] keys = {"asya","spies","miran","airlock"};
            string[] icons = {"ship","spy-work","wrench","rooms"};
            for(int i=0;i<keys.Length;i++)
            {
                int column=i%2, row=i/2;
                float left=.035f+column*.49f, top=.77f-row*.375f;
                var unlockCard=Panel(sectorReputationDetail,"Unlock_"+keys[i],Surface,Gold).rectTransform;
                unlockCard.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
                DLWPhoneHudStyle.GlassPanel(unlockCard.GetComponent<Image>(),20f);
                Region(unlockCard,new Vector2(left,top-.345f),new Vector2(left+.46f,top));
                var icon=DLWPhoneHudStyle.Icon(unlockCard,icons[i],Gold,48f,0f);
                Region(icon.rectTransform,new Vector2(.035f,.63f),new Vector2(.15f,.92f));
                var heading=DLWObjectWindowUi.Label(unlockCard,"Heading",GameLocalization.Text("dlw.slums.unlock."+keys[i]+".title"),28f,
                    new Vector2(.19f,.63f),new Vector2(.96f,.94f));
                heading.fontStyle=FontStyles.Bold;
                heading.color=Gold;
                var description=DLWObjectWindowUi.Label(unlockCard,"Conditions",GameLocalization.Text("dlw.slums.unlock."+keys[i]+".description"),23f,
                    new Vector2(.045f,.23f),new Vector2(.955f,.63f));
                description.textWrappingMode=TextWrappingModes.Normal;
                slumsUnlockStatuses[i]=DLWObjectWindowUi.Label(unlockCard,"ReputationStatus","—",22f,
                    new Vector2(.045f,.04f),new Vector2(.955f,.22f));
            }
        }

        private void ResizeSectorCards()
        {
            if (activePanel != reputationPages[1] || sectorReputationGrid == null) return;
            float width = ((RectTransform)sectorReputationGrid.transform.parent).rect.width;
            bool sector34Page = gameObject.scene.name == "DLW_ShadowsQuarter" &&
                DLWSector34ReputationStyle.IsFullscreen(detail);
            sectorReputationGrid.cellSize = new Vector2(Mathf.Max(1f,(width - sectorReputationGrid.spacing.x) * .5f),
                sector34Page ? Mathf.Max(190f, width * .18f) : 82f);
        }

        private void RefreshSectorReputationDetail()
        {
            int request = ++reputationRequest;
            slumsUnlockThresholds[3] = DLWMissingChildQuest.HangarReputationRequired;
            foreach(var status in slumsUnlockStatuses) if(status != null) status.text="—";
            sectorReputationDetailText.text = GameLocalization.Text("dlw.slums.reputation") + " · —";
            StartCoroutine(DLWMissingChildQuest.FetchSlumsReputation(value =>
            {
                if (activePanel == sectorReputationDetail && request == reputationRequest) sectorReputationDetailText.text = value;
            }, points =>
            {
                if(activePanel != sectorReputationDetail || request != reputationRequest) return;
                for(int i=0;i<slumsUnlockStatuses.Length;i++)
                {
                    bool reached=points>=slumsUnlockThresholds[i];
                    slumsUnlockStatuses[i].text=GameLocalization.Format(reached ? "dlw.slums.unlock.reached" : "dlw.slums.unlock.missing",
                        reached ? slumsUnlockThresholds[i] : slumsUnlockThresholds[i]-points);
                    slumsUnlockStatuses[i].color=reached ? new Color(.44f,.90f,.55f) : new Color(.9f,.71f,.43f);
                }
            }));
        }

        private void RefreshReputation(int section)
        {
            int request = ++reputationRequest;
            if (section == 0)
                reputationRows[0].text = GameLocalization.Text("dlw.hud.reputation.people_empty");
            else if (section == 1)
            {
                ResizeSectorCards();
                reputationRows[1].text = GameLocalization.Text("dlw.slums.reputation") + " · —";
                StartCoroutine(DLWMissingChildQuest.FetchSlumsReputation(value =>
                {
                    if (activePanel == reputationPages[1] && request == reputationRequest) reputationRows[1].text = value;
                }));
            }
            else StartCoroutine(FetchOrganizationReputation(request, section == 3));
        }

        [System.Serializable] private sealed class OrganizationReputationResponse
        {
            public bool success;
            public string characterId;
            public int points;
            public ImperialReputation reputation;
        }

        [System.Serializable] private sealed class ImperialReputation
        {
            public int playerPoints;
        }

        private IEnumerator FetchOrganizationReputation(int revision, bool faction)
        {
            string organization = GameLocalization.Text(faction ? "dlw.library.solaris" : "dlw.slums.ui.spy_title");
            TMP_Text row = reputationRows[faction ? 3 : 2];
            row.text = organization + " · —";
            string character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(token) || (!faction && string.IsNullOrEmpty(character))) yield break;
            string path = faction ? "/dynasty/world/imperial-reputation" :
                "/dynasty/world/characters/slums-work/guild-reputation?characterId=" + UnityWebRequest.EscapeURL(character);
            using var request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path));
            request.timeout = 8;
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, token);
            yield return request.SendWebRequest();
            if (activePanel != reputationPages[faction ? 3 : 2] || revision != reputationRequest || BackendEndpoints.RequestFailed(request) ||
                character != DLWOnlineCharacterRosterService.ActiveCharacterId || token != ProfileService.GetCurrentSessionToken()) yield break;
            OrganizationReputationResponse response;
            try { response = JsonUtility.FromJson<OrganizationReputationResponse>(request.downloadHandler.text); }
            catch (System.ArgumentException) { yield break; }
            if (response?.success != true || (faction ? response.reputation == null : response.characterId != character)) yield break;
            int points = faction ? response.reputation.playerPoints : response.points;
            string value = points > 0 ? $"<color=#71E68C>+{points}</color>" :
                points < 0 ? $"<color=#FF7676>{points}</color>" : "0";
            row.text = organization + " · " + value;
        }
        private void CollapseAll() { CloseDetail(); left.Expanded = right.Expanded = false; Render(left); Render(right); }
        private void OpenPanel(RectTransform panel, string caption, string localizationKey = null)
        {
            if (panel == null) return;
            if(gameObject.scene.name=="DLW_ShadowsQuarter"&&(panel.name=="SettingsPanel"||panel.name=="ControlsPanel"))
            {
                CollapseAll();
                if(DLWSector34SystemPage.TryOpen(panel,panelParking,canvasRect,localizationKey))return;
            }
            CollapseAll(); activePanel = panel; detail.gameObject.SetActive(true);
            bool isReputation = panel == reputationPanel || panel == sectorReputationDetail ||
                System.Array.IndexOf(reputationPages, panel) >= 0;
            Region(detailBody, new Vector2(.025f,.035f), new Vector2(.975f, isReputation ? .91f : .81f));
            Region(detailTitle.rectTransform, isReputation ? new Vector2(.12f,.89f) : new Vector2(.025f,.84f),
                isReputation ? new Vector2(.88f,.985f) : new Vector2(.82f,.97f));
            detailTitle.alignment = isReputation ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            panel.SetParent(detailBody, false); panel.localScale = Vector3.one; Stretch(panel);
            activePanelLocalizationKey = localizationKey;
            detailTitle.text = string.IsNullOrWhiteSpace(localizationKey) ? caption : GameLocalization.Text(localizationKey);
            detail.SetAsLastSibling();
            Outline panelEdge = panel.GetComponent<Outline>(); if (panelEdge != null) panelEdge.enabled = false;
            foreach (Button button in panel.GetComponentsInChildren<Button>(true))
            {
                DLWPhoneHudStyle.ApplyGlass(button.targetGraphic as Image, true);
                foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.fontStyle = FontStyles.Normal;
                    MainLobbyButtonStyle.ApplyFont(label);
                }
            }
            // Reputation is a complete Sector 34 page tree, not a Phone390 detail pane.
            // Every branch still uses the established activePanel/back stack below, but its
            // host moves to the root canvas while it is visible and restores on CloseDetail.
            bool sector34Page = gameObject.scene.name == "DLW_ShadowsQuarter";
            if (sector34Page)
            {
                if (panel == reputationPanel)
                    DLWSector34ReputationStyle.ApplyRoot(detail, detailBody, detailTitle, detailClose, reputationSections);
                else
                    DLWSector34ReputationStyle.ApplyPage(detail, detailBody, detailTitle, detailClose, panel);
                if(detailDismiss!=null) detailDismiss.gameObject.SetActive(false);
                detailClose.gameObject.SetActive(true);
                detail.SetAsLastSibling();
            }
            // The transparent HUD dismiss target belongs above scaled drawers. Keeping it
            // active over a root-canvas page would swallow all page input.
            dismiss.gameObject.SetActive(!sector34Page);
            if (!sector34Page) frame.SetAsLastSibling();
            DLWCharacterQuickSlotsRuntime.SetMenuOverlay(true);
        }
        private void CloseDetail()
        {
            DLWSector34ReputationStyle.Restore(detail);
            if (activePanel != null) activePanel.SetParent(panelParking, false);
            activePanel = null; activePanelLocalizationKey = null; if (detail != null) detail.gameObject.SetActive(false);
        }
        private void OpenGameProfile()
        {
            CollapseAll();
            DLWAccountProfileWindow.Show(canvasRect);
        }
        private void HideLegacyIcons()
        {
            foreach (Item item in items)
            {
                Transform oldIcon = item.Rect != null ? item.Rect.Find("SolarIcon") : null;
                if (oldIcon != null && oldIcon.gameObject.activeSelf) oldIcon.gameObject.SetActive(false);
            }
        }
        private void RefreshChangedColumns()
        {
            // Legacy controllers toggle activeSelf without a HUD event. Keep that compatibility
            // check, but do not rewrite geometry, tab styles and page text while nothing changed.
            bool leftChanged = false, rightChanged = false;
            foreach (Item item in items)
            {
                bool active = item.Rect != null && item.Rect.gameObject.activeSelf;
                if (active == item.WasActive) continue;
                if (item.Group == Group.World || item.Group == Group.Player) leftChanged = true;
                else rightChanged = true;
            }
            if (leftChanged) Render(left);
            if (rightChanged) Render(right);
            RefreshLayoutLock();
            // Some legacy factories add or reactivate this decoration after registration.
            if (!leftChanged && !rightChanged) HideLegacyIcons();
        }
        private bool guideTutorialChecked;
        private bool interfaceTutorialChecked;
        private DLWInterfaceTutorialVideo interfaceTutorial;
        private bool placingTutorialMap;
        private bool zoomPracticeReady, zoomPracticeActive, zoomedIn, zoomedOut;
        private string tutorialSeenKey;
        private RectTransform tutorialTaskBanner;
        private bool walletPracticeReady;

        internal static void NotifyGuideWalletOpened()
        {
            if (!IsGuideTutorialActive || !current.walletPracticeReady) return;
            DLWCharacterQuickSlotsRuntime.SaveTutorialStage("wallet");
        }
        internal static bool IsGuideTutorialActive => current != null && current.tutorialSeenKey != null;

        private bool awaitingMapSave, showingMapReward, sectorPracticeReady;

        internal static void NotifyGuideMapPlacedLocally()
        {
            if (current != null && current.placingTutorialMap)
                current.awaitingMapSave = true;
        }

        internal static void NotifyGuideMapSaved(int reward)
        {
            if (current == null || !current.placingTutorialMap || !current.awaitingMapSave) return;
            current.awaitingMapSave = false;
            current.placingTutorialMap = false;
            current.ShowMapReward(reward);
        }

        private void ShowMapReward(int reward, string stage = "map")
        {
            showingMapReward = true;
            CollapseAll();
            if (tutorialTaskBanner != null) tutorialTaskBanner.gameObject.SetActive(false);
            Image overlay = Panel(phone, "MapRewardOverlay", new Color(0f, 0f, 0f, .8f), Color.clear);
            DLWGameplayModalGuard.Attach(overlay.gameObject);
            Stretch(overlay.rectTransform);
            Canvas canvas = overlay.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32760;
            overlay.gameObject.AddComponent<GraphicRaycaster>();

            RectTransform dialog = DLWObjectWindowUi.Frame(overlay.rectTransform, "MapReward",
                GameLocalization.Text("dlw.hud.map_complete"), () => {});
            dialog.Find("CloseBounds")?.gameObject.SetActive(false);
            TMP_Text saved = DLWObjectWindowUi.Label(dialog, "MapSaved", GameLocalization.Text(stage == "wallet" ? "dlw.hud.guide_wallet_done" : stage == "camera" ? "dlw.hud.camera_done" : stage == "sector" ? "dlw.hud.sector_done" : "dlw.hud.map_saved"),
                30f, new Vector2(.08f, .64f), new Vector2(.92f, .79f));
            saved.alignment = TextAlignmentOptions.Center;
            RectTransform rewardRow = MakeRect(dialog, "RewardRow");
            Region(rewardRow, new Vector2(.19f, .35f), new Vector2(.81f, .58f));
            const int mapQuestReward = 10;
            Image coin = MakeRect(rewardRow, "SolarIcon").gameObject.AddComponent<Image>();
            coin.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_currency_solar_v2");
            coin.enabled = coin.sprite != null;
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            Region(coin.rectTransform, Vector2.zero, new Vector2(.20f, 1f));
            TMP_Text amount = DLWObjectWindowUi.Label(rewardRow, "RewardAmount",
                GameLocalization.Text(reward > 0 ? "dlw.hud.map_reward" : "dlw.hud.map_quest_reward") +
                    $"  {(reward > 0 ? reward : mapQuestReward)} SOL", 34f,
                new Vector2(.22f, 0f), Vector2.one);
            amount.alignment = TextAlignmentOptions.MidlineLeft;
            amount.color = Gold;
            if (AppSettings.I == null || AppSettings.I.SoundEnabled)
            {
                AudioClip victory = global::DownloadedResources.Load<AudioClip>(reward > 0 ? "DynastyLegacy/moneysound" : "DynastyLegacy/quest_completion");
                if (victory != null)
                {
                    AudioSource source = GetComponent<AudioSource>();
                    if (source == null) source = gameObject.AddComponent<AudioSource>();
                    source.PlayOneShot(victory, .88f);
                }
            }
            bool explainingZoom = false;
            DLWObjectWindowUi.Button(dialog, "ContinueToZoom", GameLocalization.Text("dlw.hud.guide_next"), () =>
            {
                if (stage == "map" && !explainingZoom)
                {
                    explainingZoom = true;
                    string playerId = ProfileService.I?.Current?.PublicPlayerId;
                    int guide = PlayerPrefs.GetInt("DynastyLegacy.Guide." + playerId, 1);
                    dialog.Find("Title").GetComponent<TMP_Text>().text = guide == 2 ? "White Yin" : "Black Yang";
                    rewardRow.gameObject.SetActive(false);
                    Region(saved.rectTransform, new Vector2(.10f, .31f), new Vector2(.90f, .78f));
                    saved.textWrappingMode = TextWrappingModes.Normal;
                    saved.text = GameLocalization.Text("dlw.hud.guide_camera");
                    return;
                }
                overlay.gameObject.SetActive(false);
                Destroy(overlay.gameObject);
                showingMapReward = false;
                if (stage == "wallet")
                {
                    PlayerPrefs.SetInt(tutorialSeenKey, 1);
                    PlayerPrefs.Save();
                    tutorialSeenKey = null;
                    walletPracticeReady = false;
                    if (tutorialTaskBanner != null) Destroy(tutorialTaskBanner.gameObject);
                    return;
                }
                if (stage == "sector")
                {
                    walletPracticeReady = true;
                    if (tutorialTaskBanner != null) tutorialTaskBanner.gameObject.SetActive(true);
                    SetGuideTask("dlw.hud.guide_wallet");
                    return;
                }
                if (stage == "camera")
                {
                    sectorPracticeReady = true;
                    if (tutorialTaskBanner != null) tutorialTaskBanner.gameObject.SetActive(true);
                    SetGuideTask("dlw.hud.guide_sector");
                    return;
                }
                zoomPracticeReady = true;
                zoomPracticeActive = true;
                if (tutorialTaskBanner != null) tutorialTaskBanner.gameObject.SetActive(true);
                SetGuideTask("dlw.hud.guide_zoom");
                CollapseAll();
            }, new Vector2(.32f, .08f), new Vector2(.68f, .23f));
        }

        internal static void NotifyGuideCameraPlaced()
        {
            if (!IsGuideTutorialActive || !current.zoomPracticeReady || current.showingMapReward) return;
            current.zoomPracticeActive = true;
            current.SetGuideTask("dlw.hud.guide_zoom");
            current.CollapseAll();
        }

        internal static void NotifyGuideZoom(bool zoomIn)
        {
            if (!IsGuideTutorialActive || !current.zoomPracticeActive) return;
            current.zoomedIn |= zoomIn;
            current.zoomedOut |= !zoomIn;
            if (!current.zoomedIn || !current.zoomedOut)
            {
                current.SetGuideTask(current.zoomedIn ? "dlw.hud.guide_zoom_out" : "dlw.hud.guide_zoom_in");
                return;
            }
            current.zoomPracticeReady = false;
            current.zoomPracticeActive = false;
            DLWCharacterQuickSlotsRuntime.SaveTutorialStage("camera");
        }

        internal static void NotifyGuideSectorOpened()
        {
            if (!IsGuideTutorialActive || !current.sectorPracticeReady) return;
            current.sectorPracticeReady = false;
            DLWCharacterQuickSlotsRuntime.SaveTutorialStage("sector");
        }

        internal static void NotifyGuideStageSaved(string stage, int reward)
        {
            if (IsGuideTutorialActive)
                current.ShowMapReward(reward, stage);
        }

        private void OpenGuideTask()
        {
            if (zoomPracticeActive)
            {
                CollapseAll();
                return;
            }

            if (walletPracticeReady || sectorPracticeReady)
            {
                string buttonName = walletPracticeReady ? "WalletTab" : "LocationInfoButton";
                foreach (Item item in items)
                {
                    if (item.Rect == null || item.Rect.name != buttonName) continue;
                    Button button = item.Rect.GetComponent<Button>();
                    if (button != null && button.interactable) button.onClick.Invoke();
                    return;
                }
                return;
            }

            Column column = left;
            string launcher = "ImperialMap";
            Group group = Group.World;
            int index = 0;
            foreach (Item item in items)
            {
                if (item.Group != group || item.Rect == null || !item.Rect.gameObject.activeSelf) continue;
                if (item.Rect.name.Contains(launcher))
                {
                    column.Expanded = true;
                    column.Second = false;
                    column.Page = index / 6;
                    Render(column);
                    return;
                }
                index++;
            }
        }

        private void SetGuideTask(string key)
        {
            if (tutorialTaskBanner == null) return;
            TMP_Text label = tutorialTaskBanner.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = GameLocalization.Text(key);
        }

        private void TryShowGuideTutorial()
        {
            if (guideTutorialChecked || interfaceTutorial != null || EntryMainTransitionFx.IsTransitionActive ||
                !AllowsWorldControls(gameObject.scene) || !DLWOnlineCharacterRosterService.HasSnapshot ||
                DLWOnlineCharacterRosterService.NeedsInitialCharacter || phone == null ||
                !phone.gameObject.activeInHierarchy || DLWGameplayModalGuard.HasVisibleModal)
                return;

            string playerId = ProfileService.I?.Current?.PublicPlayerId;
            if (string.IsNullOrWhiteSpace(playerId)) return;
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (string.IsNullOrWhiteSpace(characterId))
                return;
            if (!interfaceTutorialChecked && DLWOnlineCharacterRosterService.TryGetActive(out var active) &&
                active.kind == "player")
            {
                interfaceTutorialChecked = true;
                if (active.interfaceTutorialGuide == 1 || active.interfaceTutorialGuide == 2)
                {
                    FindAnyObjectByType<DLWPlayerCapsuleController>()?.HoldPosition();
                    interfaceTutorial = DLWInterfaceTutorialVideo.Open(phone, playerId, active);
                    return;
                }
                DLWInterfaceTutorialVideo.ClearPendingResult(playerId, characterId);
            }
            guideTutorialChecked = true;
            int guide = PlayerPrefs.GetInt("DynastyLegacy.Guide." + playerId, 0);
            if (gameObject.scene.name != "DLW_ShadowsQuarter" || DLWMissingChildQuest.SlumsProgress != 0) return;
            string seenKey = "DynastyLegacy.SlumsGuideWelcome.v2." + playerId + "." + characterId;
            if (PlayerPrefs.GetInt(seenKey, 0) != 0) { ResumeQuestNavigationLesson(); return; }
            if (guide != 1 && guide != 2) guide = 1;

            string guideName = guide == 1 ? "Black Yang" : "White Yin";
            BuildSlumsGuideWelcome(guide, guideName, seenKey);

        }

        private void Update()
        {
            TryShowGuideTutorial();
            if (canvasRect == null) return;
            if (sector34Arrival == null && argusArrival == null &&
                arrivalNotice != null && arrivalNotice.gameObject.activeSelf)
            {
                float elapsed = Time.unscaledTime - arrivalStartedAt - (verticalArrival ? 1.5f : 0f);
                float duration = verticalArrival ? 2.55f : 3.45f;
                float enter = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / (verticalArrival ? .55f : .5f)));
                float exit = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - (verticalArrival ? 2.1f : 2.9f)) / (verticalArrival ? .45f : .55f)));
                RectTransform banner = (RectTransform)arrivalNotice.transform;
                if (verticalArrival)
                {
                    float travel = (canvasRect.rect.height + banner.rect.height) * .5f + 8f;
                    banner.anchoredPosition = new Vector2(0f, travel * (1f - enter - exit));
                }
                else
                    banner.anchoredPosition = new Vector2(phone.rect.width * (enter - 1f + exit), 0f);
                arrivalNotice.alpha = elapsed >= 0f ? 1f : 0f;
                if (elapsed >= duration) arrivalNotice.gameObject.SetActive(false);
            }
            if (lastCanvasSize != canvasRect.rect.size || lastSafeArea != Screen.safeArea || lastRootSize != ((RectTransform)transform).rect.size) RefreshFrame();
            if ((left.Expanded || right.Expanded) && Time.unscaledTime >= nextLayoutAt)
            { nextLayoutAt = Time.unscaledTime + 0.25f; RefreshChangedColumns(); }
        }

        internal static bool AllowsWorldControls(UnityEngine.SceneManagement.Scene scene) =>
            scene.name != "DynastyLegacy" && scene.name != "DynastyLegacyWorld" &&
            !DLWCharacterSwitcherRuntime.IsStartupSelectionPending(scene);

        private void LateUpdate()
        {
            if (frame == null) return;
            bool dragging = DLWCharacterQuickSlotsRuntime.IsDraggingShortcut;
            SetDragOcclusion(left.Drawer, dragging);
            SetDragOcclusion(right.Drawer, dragging);
            SetDragOcclusion(detail, dragging);
            SetDragOcclusion(tutorialTaskBanner, dragging);
            if (tutorialTaskBanner != null && tutorialTaskBanner.TryGetComponent<CanvasGroup>(out var taskInput))
                taskInput.blocksRaycasts = !dragging;
            bool visible = AllowsWorldControls(gameObject.scene);
            if (!visible && arrivalNotice != null && arrivalNotice.gameObject.activeSelf)
                arrivalNotice.gameObject.SetActive(false);
            if (frame.gameObject.activeSelf != visible)
                frame.gameObject.SetActive(visible);
        }
        private static void SetDragOcclusion(RectTransform panel, bool dragging)
        {
            if (panel == null) return;
            CanvasGroup group = panel.GetComponent<CanvasGroup>();
            if (group == null)
            {
                if (!dragging) return;
                group = panel.gameObject.AddComponent<CanvasGroup>();
            }
            group.alpha = dragging ? 0f : 1f;
        }

        private void RefreshFrame()
        {
            lastCanvasSize = canvasRect.rect.size; lastSafeArea = Screen.safeArea;
            RectTransform safeRoot = (RectTransform)transform;
            lastRootSize = safeRoot.rect.size;
            if (Screen.width <= 0 || Screen.height <= 0) return;
            Rect safe = LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea);
            Canvas canvas = safeRoot.GetComponentInParent<Canvas>();
            Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safeRoot, safe.min, camera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safeRoot, safe.max, camera, out Vector2 max);
            frame.anchorMin = frame.anchorMax = frame.pivot = Vector2.zero;
            frame.anchoredPosition = min + Vector2.Scale(safeRoot.rect.size, safeRoot.pivot);
            frame.sizeDelta = max - min;
            float height = max.y - min.y, width = max.x - min.x;
            float scale = Mathf.Max(0.01f, Mathf.Min(height / 390f, width / 640f));
            phone.localScale = Vector3.one * scale; phone.sizeDelta = new Vector2(width / scale, height / scale);
            phone.anchoredPosition = Vector2.zero;
            FitFullscreen(left.Drawer); FitFullscreen(right.Drawer); FitFullscreen(detail);
            ResizeSectorCards();
            DLWObjectWindowUi.PositionHeaderAction(left.Close, 20f, scale);
            DLWObjectWindowUi.PositionHeaderAction(right.Close, 20f, scale);
            DLWObjectWindowUi.PositionHeaderAction(detailClose, 20f, scale);
            if (slumsMenuRoot != null) LayoutSlumsWorldMenuHeader();
            if (systemsArtRoot != null) LayoutSlumsSystemsHeader();
        }
        private void FitFullscreen(RectTransform panel)
        {
            if(panel==null)return;
            panel.anchorMin=panel.anchorMax=panel.pivot=new Vector2(.5f,.5f);
            panel.sizeDelta=phone.rect.size-new Vector2(16f,16f);
            panel.position=phone.TransformPoint(phone.rect.center);
        }
        private static void Region(RectTransform rect,Vector2 min,Vector2 max)
        {
            rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        private static void CornerButton(Button button)
        {
            DLWCharacterSwitcherRuntime.CharacterActionIcon(button, "close", Vector2.zero, Vector2.one, new Color(.94f,.73f,.35f));
        }
        private static void StyleHudTab(Button tab, float maxFontSize = 21f)
        {
            DLWPhoneHudStyle.StationButton(tab);
            TMP_Text caption = tab.GetComponentInChildren<TMP_Text>(true);
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 15f;
            caption.fontSizeMax = Mathf.Max(23f, maxFontSize);
            caption.fontStyle = FontStyles.Bold;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.overflowMode = TextOverflowModes.Ellipsis;
        }
        private static void StyleMenuLauncher(Button button, string name, Group group)
        {
            DLWPhoneHudStyle.Launcher(button, name);
            TMP_Text caption = button.GetComponentInChildren<TMP_Text>(true);
            if (caption == null) return;
            Image icon = button.transform.Find("PhoneHudIcon")?.GetComponent<Image>();
            if (icon != null) icon.rectTransform.sizeDelta = new Vector2(42f, 42f);
            caption.rectTransform.offsetMin = new Vector2(61f, 4f);
            caption.rectTransform.offsetMax = new Vector2(-12f, -4f);
            caption.alignment = TextAlignmentOptions.Center;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 16f;
            caption.fontSizeMax = 24f;
            caption.fontStyle = FontStyles.Bold;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.overflowMode = TextOverflowModes.Ellipsis;
        }
        private void OnEnable() { AppSettings.OnLanguageChanged += OnLanguageChanged; }
        private void OnDisable() { AppSettings.OnLanguageChanged -= OnLanguageChanged; }
        private void OnLanguageChanged(GameLanguage language)
        {
            if (left.Dock == null || right.Dock == null) return;
            SetButtonText(left.Dock, GameLocalization.Text("dlw.hud.menu"));
            SetButtonText(right.Dock, GameLocalization.Text("dlw.hud.systems"));
            left.Title.text = GameLocalization.Text("dlw.hud.world_player");
            right.Title.text = GameLocalization.Text("dlw.hud.ship_systems");
            SetButtonText(left.FirstTab, GameLocalization.Text("dlw.hud.world"));
            SetButtonText(left.SecondTab, GameLocalization.Text("dlw.hud.player"));
            SetButtonText(right.FirstTab, GameLocalization.Text("dlw.hud.ship"));
            SetButtonText(right.SecondTab, GameLocalization.Text("dlw.hud.other"));
            if (territoryCaption != null) territoryCaption.text = GameLocalization.Text(imperialArrival
                ? "dlw.hud.empire_territory" : "dlw.hud.sector_arrival");
            if (detailTitle != null && !string.IsNullOrWhiteSpace(activePanelLocalizationKey))
                detailTitle.text = GameLocalization.Text(activePanelLocalizationKey);
            for (int i = 0; i < reputationSections.Length; i++)
                SetButtonText(reputationSections[i], GameLocalization.Text(ReputationSectionKeys[i]));
            if (activePanel == reputationPanel)
                DLWSector34ReputationStyle.RefreshRoot(detail, reputationSections);
            SetButtonText(viewSectorReputation, GameLocalization.Text("dlw.slums.work.view"));
            if (sectorReputationDetail != null && activePanel == sectorReputationDetail) RefreshSectorReputationDetail();
            int reputationPage = activePanel != null ? System.Array.IndexOf(reputationPages, activePanel) : -1;
            if (reputationPage >= 0) RefreshReputation(reputationPage);
            foreach (Item item in items)
            {
                if (item.Rect == null) continue;
                foreach (Button button in item.Rect.GetComponentsInChildren<Button>(true))
                    StyleMenuLauncher(button, item.Rect.name, item.Group);
            }
            foreach (KeyValuePair<TMP_Text, string> entry in localizedLabels)
                if (entry.Key != null) entry.Key.text = GameLocalization.Text(entry.Value);
            if (slumsMenuRoot != null) Render(left);
            if (systemsArtRoot != null) Render(right);
        }
        private static void SetButtonText(Button button, string value)
        {
            TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (label != null) label.text = value;
        }
        private void OnDestroy() { if (slumsGuideOverlay != null) Destroy(slumsGuideOverlay); if (frame != null) Destroy(frame.gameObject); if (current == this) current = null; }
        private static RectTransform MakeRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); rect.SetParent(parent, false); return rect;
        }
        private static void Stretch(RectTransform rect)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        { rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f); rect.anchoredPosition = position; rect.sizeDelta = size; }
        private static Image Panel(Transform parent, string name, Color fill, Color edge)
        {
            RectTransform rect = MakeRect(parent, name); Image image = rect.gameObject.AddComponent<Image>(); image.color = fill;
            DLWPhoneHudStyle.Round(image, name == "Drawer" || name == "SystemDetail" ? 16f : 9f,
                new Color(0.17f, 0.26f, 0.3f, 0.8f));
            return image;
        }
        private static TMP_Text Text(Transform parent, string name, string caption, float size, Color color)
        {
            TMP_Text text = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            text.text = caption; text.fontSize = size; text.color = color; text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.MidlineLeft; text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text); return text;
        }
        private static Button MakeButton(Transform parent, string name, string caption, Color color, UnityAction action)
        {
            Image image = Panel(parent, name, new Color(0.065f, 0.135f, 0.175f, 1f), color);
            Button button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            TMP_Text label = Text(image.transform, "Label", caption, 16f, color); Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(8f, 3f); label.rectTransform.offsetMax = new Vector2(-8f, -3f);
            label.alignment = TextAlignmentOptions.Center;
            if (name != "DismissMenus" && name != "Close" && name != "BackToSystems") DLWPhoneHudStyle.ApplyGlass(image);
            if (action != null) button.onClick.AddListener(action);
            DLWStationClickSound.Bind(button);
            return button;
        }
    }

    /// <summary>Dynasty: Legacy settings surface hosted by the right HUD drawer.</summary>
    [DisallowMultipleComponent]
    internal sealed class DLWSettingsPanelRuntime : MonoBehaviour
    {
        private static readonly Color Cyan = new Color(0.47f, 0.86f, 0.9f);
        private static readonly Color Gold = new Color(0.86f, 0.73f, 0.45f);
        private static readonly Color Ink = new Color(0.86f, 0.91f, 0.94f);
        private readonly Dictionary<GameLanguage, Button> languageButtons = new Dictionary<GameLanguage, Button>();
        private Button soundButton, musicButton, vibrationButton;
        private TMP_Text soundLabel, musicLabel, vibrationLabel, soundState, musicState, vibrationState, languageTitle;

        internal static void Create(RectTransform safeArea)
        {
            if (safeArea == null) return;
            // A direct factory call may install the HUD, which creates this panel itself.
            DLWCollapsibleHudColumns.Create(safeArea);
            if (DLWCollapsibleHudColumns.FindPanel(safeArea, "SettingsPanel") != null) return;
            RectTransform panel = new GameObject("SettingsPanel", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(safeArea, false);
            DLWSettingsPanelRuntime runtime = panel.gameObject.AddComponent<DLWSettingsPanelRuntime>();
            runtime.Build(panel);
            DLWCollapsibleHudColumns.RegisterLocalizedPanel(safeArea, panel, "Настройки", "dlw.hud.settings");
        }

        private void Build(RectTransform root)
        {
            EnsureSettings();
            soundButton = MakeSettingRow(root, "SoundSetting", 0f, "sound", out soundLabel, out soundState, ToggleSound);
            musicButton = MakeSettingRow(root, "MusicSetting", -48f, "music", out musicLabel, out musicState, ToggleMusic);
            vibrationButton = MakeSettingRow(root, "VibrationSetting", -96f, "vibration", out vibrationLabel, out vibrationState, ToggleVibration);

            languageTitle = MakeText(root, "LanguageTitle", GameLocalization.Text("settings.language"), 13f, Ink);
            Place(languageTitle.rectTransform, new Vector2(4f, -145f), new Vector2(328f, 20f));
            languageTitle.fontStyle = FontStyles.Bold;

            AddLanguage(root, GameLanguage.Russian, "RU", 0f);
            AddLanguage(root, GameLanguage.English, "EN", 84f);
            AddLanguage(root, GameLanguage.Turkish, "TR", 168f);
            AddLanguage(root, GameLanguage.German, "DE", 252f);
            Refresh();
        }

        private Button MakeSettingRow(Transform parent, string objectName, float y, string icon,
            out TMP_Text label, out TMP_Text state, UnityAction action)
        {
            Image image = MakePanel(parent, objectName);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            DLWStationClickSound.Bind(button);
            Place(image.rectTransform, new Vector2(0f, y), new Vector2(336f, 46f));
            DLWPhoneHudStyle.Icon(image.rectTransform, icon, Gold, 28f, 14f);
            label = MakeText(image.transform, "Label", string.Empty, 17f, Ink);
            Place(label.rectTransform, new Vector2(52f, 0f), new Vector2(196f, 46f));
            state = MakeText(image.transform, "State", string.Empty, 13f, Cyan);
            Place(state.rectTransform, new Vector2(248f, 0f), new Vector2(74f, 46f));
            state.alignment = TextAlignmentOptions.MidlineRight;
            return button;
        }

        private void AddLanguage(Transform parent, GameLanguage language, string code, float x)
        {
            Image image = MakePanel(parent, "Language" + code);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => SelectLanguage(language));
            DLWStationClickSound.Bind(button);
            Place(image.rectTransform, new Vector2(x, -175f), new Vector2(78f, 54f));
            TMP_Text label = MakeText(image.transform, "Label", code, 17f, Ink);
            Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            label.fontStyle = FontStyles.Bold;
            languageButtons[language] = button;
        }

        private void ToggleSound()
        {
            EnsureSettings();
            if (AppSettings.I == null) return;
            AppSettings.I.SetSoundEnabled(!AppSettings.I.SoundEnabled);
            AppSettings.I.VibrateLight();
        }

        private void ToggleMusic()
        {
            EnsureSettings();
            if (AppSettings.I == null) return;
            AppSettings.I.SetMusicEnabled(!AppSettings.I.MusicEnabled);
            AppSettings.I.VibrateLight();
        }

        private void ToggleVibration()
        {
            EnsureSettings();
            if (AppSettings.I == null) return;
            AppSettings.I.SetVibrationEnabled(!AppSettings.I.VibrationEnabled);
            AppSettings.I.VibrateLight();
        }

        private void SelectLanguage(GameLanguage language)
        {
            EnsureSettings();
            AppSettings.I?.SetLanguage(language);
            AppSettings.I?.VibrateLight();
        }

        private static void EnsureSettings()
        {
            if (AppSettings.I != null) return;
            new GameObject("AppSettings").AddComponent<AppSettings>();
        }

        private void OnEnable()
        {
            AppSettings.OnSoundChanged += OnSettingChanged;
            AppSettings.OnMusicChanged += OnSettingChanged;
            AppSettings.OnVibrationChanged += OnSettingChanged;
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            AppSettings.OnSoundChanged -= OnSettingChanged;
            AppSettings.OnMusicChanged -= OnSettingChanged;
            AppSettings.OnVibrationChanged -= OnSettingChanged;
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnSettingChanged(bool value) => Refresh();
        private void OnLanguageChanged(GameLanguage language) => Refresh();

        private void Refresh()
        {
            if (soundLabel == null || AppSettings.I == null) return;
            soundLabel.text = GameLocalization.Text("settings.sound");
            musicLabel.text = GameLocalization.Text("settings.music");
            vibrationLabel.text = GameLocalization.Text("settings.vibration");
            languageTitle.text = GameLocalization.Text("settings.language");
            RefreshState(soundButton, soundState, AppSettings.I.SoundEnabled, "sound");
            RefreshState(musicButton, musicState, AppSettings.I.MusicEnabled, "music");
            RefreshState(vibrationButton, vibrationState, AppSettings.I.VibrationEnabled, "vibration");
            foreach (KeyValuePair<GameLanguage, Button> entry in languageButtons)
            {
                bool selected = entry.Key == AppSettings.I.Language;
                entry.Value.image.color = selected ? new Color(.18f, .15f, .085f, .98f) : new Color(.04f, .09f, .12f, .98f);
                TMP_Text label = entry.Value.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.color = selected ? Gold : Ink;
            }
        }

        private static void RefreshState(Button button, TMP_Text state, bool enabled, string iconKey)
        {
            Image icon = button.transform.Find("PhoneHudIcon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = DLWPhoneHudStyle.GetIcon(enabled ? iconKey : iconKey + "-off");
                icon.color = Color.white;
            }
            state.text = GameLocalization.Text(enabled ? "settings.enabled" : "settings.disabled");
            state.color = enabled ? Cyan : new Color(.55f, .61f, .64f);
            button.image.color = enabled ? new Color(.055f, .13f, .17f, .98f) : new Color(.035f, .075f, .1f, .92f);
        }

        private static Image MakePanel(Transform parent, string objectName)
        {
            RectTransform rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(.04f, .09f, .12f, .98f);
            DLWPhoneHudStyle.Round(image, 9f, new Color(.17f, .26f, .3f, .8f));
            DLWPhoneHudStyle.ApplyGlass(image, true);
            return image;
        }

        private static TMP_Text MakeText(Transform parent, string objectName, string value, float size, Color color)
        {
            RectTransform rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            TMP_Text text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Cached, resolution-independent HUD artwork; no font glyphs or downloaded assets.</summary>
    internal static class DLWPhoneHudStyle
    {
        private static Sprite rounded;
        private static Sprite glass, spyGuildButtonGlass;
        private static Sprite panelGlass, copperPanelGlass, spyGuildPanelGlass;

        internal static bool IsSectorScreenUi(Transform target)
        {
            for (Transform cursor = target; cursor != null; cursor = cursor.parent)
            {
                // World-space objects share the UI Canvas, but must keep their artwork and scale.
                if (cursor.name == "WorldObjects" || cursor.name == "OrbitalWorld" || cursor.name == "Belts" ||
                    cursor.GetComponent<DLWOrbitalZoomController>() != null) return false;
                if (cursor.name == "Phone390Layout" || cursor.name == "RegistryPhoneLayout" ||
                    cursor.name == "CompactObjectEditor" || cursor.name == "IceStationWindowLayout" ||
                    cursor.name == "TransportTrainingWindow" || cursor.name == "FamilyGuardianshipWindow") return false;
                if (cursor.name == "SafeArea" || cursor.name == "EditorSafeArea" ||
                    cursor.name == "DLW_OutpostPlacementUI") return true;
            }
            return false;
        }

        internal static void LegacyPanel(Image image)
        {
            if (image == null || !IsSectorScreenUi(image.transform) || image.transform.Find("GlassSurface") != null) return;
            string key = image.name.ToLowerInvariant();
            if (key.Contains("progress") || key.Contains("fill") || key.Contains("bar") ||
                key.Contains("shade") || key.Contains("header") || key.Contains("backdrop")) return;
            GlassPanel(image, 34f);
        }

        internal static void LegacyImage(Image image)
        {
            if (image == null || image.sprite != null) return;
            string key = image.name.ToLowerInvariant();
            if (key.Contains("window") || key.Contains("panel") || key.Contains("prompt") ||
                key.Contains("menu") || key.EndsWith("hud"))
                if (IsSectorScreenUi(image.transform) && image.GetComponent<DLWLegacyImageStyle>() == null)
                    image.gameObject.AddComponent<DLWLegacyImageStyle>();
        }

        internal static void LegacyButton(Button button)
        {
            if (button == null || !IsSectorScreenUi(button.transform)) return;
            StationButton(button);
        }

        internal static void LegacyText(TMP_Text text)
        {
            MainLobbyButtonStyle.ApplyFont(text);
            if (IsSectorScreenUi(text.transform) && text.GetComponent<DLWLegacyTextLayout>() == null)
                text.gameObject.AddComponent<DLWLegacyTextLayout>();
        }

        internal static bool IsSpyGuildWindow(Transform item) =>
            item.GetComponentInParent<DLWSpyGuildWindowStyle>(true) != null;

        internal static bool IsThievesGuildWindow(Transform item) =>
            item.GetComponentInParent<DLWThievesGuildWindowStyle>(true) != null;

        internal static readonly Color ThievesGuildAccent = new Color(.90f,.78f,.51f);

        internal static bool IsCopperStationWindow(Transform item) =>
            item.GetComponentInParent<DLWSlumsCopperWindowStyle>(true) != null;

        internal static void StationButton(Button button)
        {
            DLWStationClickSound.Bind(button);
            Transform surface = button.transform.Find("GlassSurface");
            if (surface != null) surface.gameObject.SetActive(false);
            ApplyGlass(button.image);
            button.image.pixelsPerUnitMultiplier /= 2.7f;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(.76f, .85f, .9f, 1f);
            colors.disabledColor = new Color(.6f, .65f, .7f, 1f);
            button.colors = colors;
        }

        internal static void ReadingText(TMP_Text text)
        {
            if (text.GetComponent<DLWStationReadingText>() == null)
                text.gameObject.AddComponent<DLWStationReadingText>();
        }

        internal static void GlassPanel(Image panel, float radius)
        {
            bool copper = IsCopperStationWindow(panel.transform);
            bool thievesGuild = IsThievesGuildWindow(panel.transform);
            panel.overrideSprite = null;
            panel.color = new Color(.025f, .045f, .065f, 1f);
            Round(panel, radius, new Color(.38f, .49f, .56f, .7f));
            Image surface = panel.transform.Find("GlassSurface")?.GetComponent<Image>();
            bool useGraphiteSkin = thievesGuild || IsSpyGuildWindow(panel.transform);
            Sprite skin = useGraphiteSkin ? spyGuildPanelGlass : copper ? copperPanelGlass : panelGlass;
            if (skin == null)
            {
                Sprite source = useGraphiteSkin ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Panels/dlw_spy_guild_window_v1") :
                    copper ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Panels/dlw_slums_station_window_v1") : null;
                source ??= global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Panels/dlw_registry_card_v1");
                if (source == null)
                {
                    if (surface != null) surface.enabled = false;
                    return;
                }
                Texture2D texture = source.texture;
                float sx = texture.width / 1448f, sy = texture.height / 1086f;
                skin = Sprite.Create(texture, new Rect(12f * sx, 108f * sy, 1424f * sx, 930f * sy),
                    new Vector2(.5f, .5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(100f * sx, 100f * sy, 100f * sx, 100f * sy));
                skin.hideFlags = HideFlags.HideAndDontSave;
                if (useGraphiteSkin) spyGuildPanelGlass = skin;
                else if (copper) copperPanelGlass = skin;
                else panelGlass = skin;
            }
            if (surface == null)
                surface = new GameObject("GlassSurface", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            surface.transform.SetParent(panel.transform, false);
            surface.rectTransform.anchorMin = Vector2.zero;
            surface.rectTransform.anchorMax = Vector2.one;
            surface.rectTransform.offsetMin = surface.rectTransform.offsetMax = Vector2.zero;
            surface.transform.SetAsFirstSibling();
            surface.overrideSprite = null;
            surface.sprite = skin;
            surface.color = thievesGuild ? new Color(1f,.91f,.69f) : Color.white;
            surface.enabled = true;
            surface.type = Image.Type.Sliced;
            surface.overrideSprite = null; surface.color = Color.white;
            if(surface.GetComponent<Outline>() is Outline surfaceOutline) surfaceOutline.enabled = false;
            surface.pixelsPerUnitMultiplier = 100f / radius * skin.texture.width / 1448f;
            surface.raycastTarget = false;
        }
        private const string GlassResource = "DynastyLegacy/UI/Buttons/dlw_button_smoked_glass_v1";
        private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        private static readonly Color Edge = new Color(0.15f, 0.25f, 0.29f, 1f);
        private static readonly Color Ink = new Color(0.84f, 0.89f, 0.91f, 1f);
        private static readonly Color Gold = new Color(0.85f, 0.71f, 0.42f, 1f);

        internal static void ApplyGlass(Image image, bool preserveTint = false)
        {
            if (image == null) return;
            bool thievesGuild = IsThievesGuildWindow(image.transform);
            bool spyGuild = IsSpyGuildWindow(image.transform);
            bool useGraphiteSkin = thievesGuild || spyGuild;
            Sprite skin = useGraphiteSkin ? spyGuildButtonGlass : glass;
            if (skin == null)
            {
                Sprite source = useGraphiteSkin ? global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Buttons/dlw_spy_guild_button_v1") : null;
                source ??= global::DownloadedResources.Load<Sprite>(GlassResource);
                if (source == null) return;
                Texture2D texture = source.texture;
                // Trim the generator's transparent safety margins in UVs; source PNG stays intact.
                // Source is 2134 x 737. Preserve the painted corners with a nine-slice border.
                float sx = texture.width / 2134f, sy = texture.height / 737f;
                skin = Sprite.Create(texture, new Rect(23f * sx, 143f * sy, 2084f * sx, 500f * sy),
                    new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                    new Vector4(160f * sx, 150f * sy, 160f * sx, 150f * sy));
                skin.name = "DLWGlassButtonNineSlice";
                skin.hideFlags = HideFlags.HideAndDontSave;
                if (useGraphiteSkin) spyGuildButtonGlass = skin;
                else glass = skin;
            }
            image.sprite = skin; image.overrideSprite = null;
            image.type = Image.Type.Sliced; image.preserveAspect = false;
            image.pixelsPerUnitMultiplier = 9f * skin.texture.height / 737f;
            if (!preserveTint)
                image.color = thievesGuild ? new Color(1f,.90f,.65f) : spyGuild ? new Color(.92f,.85f,.94f) :
                    IsCopperStationWindow(image.transform) ? new Color(1f,.80f,.59f,1f) : Color.white;
            Outline outline = image.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
        }

        internal static void Round(Image image, float radius, Color border)
        {
            if (image == null) return;
            if (rounded == null)
            {
                const int size = 64;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.name = "DLWPhoneRoundedSurface"; texture.hideFlags = HideFlags.HideAndDontSave;
                texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                {
                    Vector2 q = new Vector2(Mathf.Abs(x + 0.5f - 32f) - 16f, Mathf.Abs(y + 0.5f - 32f) - 16f);
                    float distance = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 16f;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - distance));
                }
                texture.SetPixels(pixels); texture.Apply(false, true);
                rounded = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect, new Vector4(17f, 17f, 17f, 17f));
                rounded.name = "DLWPhoneRoundedSurface"; rounded.hideFlags = HideFlags.HideAndDontSave;
            }
            image.sprite = rounded; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 16f / Mathf.Max(1f, radius);
            image.preserveAspect = false;
            Outline outline = image.GetComponent<Outline>();
            if (outline == null) outline = image.gameObject.AddComponent<Outline>();
            outline.enabled = true; outline.effectColor = border; outline.effectDistance = new Vector2(0.55f, -0.55f);
        }

        internal static void Launcher(UnityEngine.UI.Button button, string name)
        {
            string key = "scan", caption = null;
            if (name.Contains("Developer")) { key = "move"; caption = GameLocalization.Text("dlw.hud.editor"); }
            else if (name == "SettingsPanelLauncher") { key = "settings-hub"; caption = GameLocalization.Text("dlw.hud.settings"); }
            else if (name == "ControlsPanelLauncher") { key = "crosshair"; caption = GameLocalization.Text("dlw.hud.controls"); }
            else if (name == "RadioLauncher") key = "radio";
            else if (name == "ProximityVoiceShortcut") key = "microphone";
            else if (name == "ProfessionsLauncher") { key = "professions"; caption = GameLocalization.Text("dlw.professions.title"); }
            else if (name == "ContactsLauncher") { key = "contacts"; caption = GameLocalization.Text("dlw.contact.contacts"); }
            else if (name == "CharacterInventoryShortcut") { key = "backpack"; caption = GameLocalization.Text("dlw.hud.inventory"); }
            else if (name == "CharacterAbilitiesShortcut") { key = "abilities"; caption = GameLocalization.Text("dlw.hud.abilities"); }
            else if (name.Contains("Profile")) { key = "profile"; caption = GameLocalization.Text("dlw.hud.profile"); }
            else if (name.Contains("Character")) { key = "characters"; caption = GameLocalization.Text("dlw.hud.characters"); }
            else if (name.Contains("Lineage")) { key = "lineage"; caption = GameLocalization.Text("dlw.hud.lineage"); }
            else if (name.Contains("Dynasty")) { key = "crown"; caption = GameLocalization.Text("dlw.hud.dynasty"); }
            else if (name.Contains("Quest")) { key = "quest"; caption = GameLocalization.Text("dlw.hud.quests"); }
            else if (name == "ChronologyPanelLauncher") { key = "chronology"; caption = GameLocalization.Text("dlw.hud.chronology"); }
            else if (name == "ReputationLauncher") { key = "reputation"; caption = GameLocalization.Text("dlw.hud.reputation"); }
            else if (name.Contains("Wallet")) { key = "wallet"; caption = GameLocalization.Text("dlw.hud.wallet"); }
            else if (name.Contains("Map")) { key = "map"; caption = GameLocalization.Text("dlw.hud.map"); }
            else if (name.Contains("Object")) { key = "scan"; caption = GameLocalization.Text("dlw.hud.objects"); }
            else if (name == "ExpansionLauncher") { key = "achievements"; caption = GameLocalization.Text("dlw.hud.expansion"); }
            else if (name.Contains("LocationInfo")) { key = "sector-info"; caption = GameLocalization.Text("dlw.hud.sector_info"); }
            else if (name == "Back") key = "orbit";
            else if (name == "MainMenuLauncher") key = "menu";
            else if (name.Contains("ShipModes")) { key = "ship-modes"; caption = GameLocalization.Text("dlw.hud.ship_mode"); }
            else if (name.Contains("Status")) { key = "ship-status"; caption = GameLocalization.Text("dlw.hud.status"); }
            else if (name.Contains("Cargo")) { key = "ship-hold"; caption = GameLocalization.Text("dlw.hud.cargo"); }
            else if (name.Contains("Camera") || name.Contains("Zoom")) { key = "camera"; caption = GameLocalization.Text("dlw.hud.camera"); }
            else if (name == "Closed") { key = "message"; caption = GameLocalization.Text("dlw.hud.message"); }
            else if (name.Contains("Contract")) key = "quest";
            Button(button, key, caption, false);
        }

        internal static void Button(UnityEngine.UI.Button button, string key, string caption, bool dock)
        {
            Image image = button.targetGraphic as Image;
            ApplyGlass(image);
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1.16f, 1.16f, 1.16f);
            colors.pressedColor = new Color(0.78f, 0.88f, 0.9f); colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.55f, 0.57f, 0.6f); colors.fadeDuration = 0.1f; button.colors = colors;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.fontStyle = dock ? FontStyles.Bold : FontStyles.Normal;
                label.color = dock ? (key == "menu" ? Gold : new Color(0.58f, 0.87f, 0.9f)) : Ink;
                MainLobbyButtonStyle.ApplyFont(label);
                if (caption != null) label.text = caption;
                if (key == null) continue;
                label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
                label.rectTransform.offsetMin = new Vector2(dock ? 57f : 43f, 3f);
                label.rectTransform.offsetMax = new Vector2(dock ? -30f : -8f, -3f);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.fontSize = dock ? 18f : 16f;
                label.enableAutoSizing = false;
            }
            if (key == null) return;
            Icon(button.transform as RectTransform, key, dock && key != "menu" ? new Color(0.58f, 0.87f, 0.9f) : Gold, 24f, dock ? 25f : 11f);
            if (dock)
            {
                Image arrow = Icon(button.transform as RectTransform, "chevron", key == "menu" ? Gold : new Color(0.58f, 0.87f, 0.9f), 14f, 0f, "PhoneHudChevron");
                arrow.rectTransform.anchorMin = arrow.rectTransform.anchorMax = new Vector2(1f, 0.5f);
                arrow.rectTransform.pivot = new Vector2(1f, 0.5f); arrow.rectTransform.anchoredPosition = new Vector2(-17f, 0f);
            }
        }
        internal static void Tab(UnityEngine.UI.Button button, bool selected)
        {
            if (IsThievesGuildWindow(button.transform))
                button.image.color = selected ? new Color(1f,.92f,.68f) : new Color(.80f,.74f,.63f);
            else
                button.image.color = selected ? new Color(1f, 0.92f, 0.77f) : new Color(0.84f, 0.9f, 0.94f);
            button.GetComponentInChildren<TMP_Text>().color = selected ? new Color(0.94f, 0.83f, 0.6f) : Ink;
        }
        internal static Image Icon(RectTransform parent, string key, Color color, float size, float left, string name = "PhoneHudIcon")
        {
            Transform found = parent.Find(name);
            Image image = found != null ? found.GetComponent<Image>() : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = GetIcon(key); image.color = image.sprite != null &&
                (image.sprite.name.StartsWith("dlw_hud_", System.StringComparison.Ordinal) || (key == "camera" && image.sprite.name == "dlw_camera_cinema_v1") || ((key == "menu" || key == "settings-hub") && image.sprite.name.EndsWith("polished_v1")) || (key == "professions" && image.sprite.name == "dlw_professions_briefcase_v1") || (key == "ship-hold" && image.sprite.name == "dlw_ship_hold_four_cells_v1") || (key == "map" && image.sprite.name == "dlw_navigation_map_course_v1") || (key == "backpack" && image.sprite.name == "dlw_inventory_cargo_backpack_v1")) ? Color.white : color;
            image.raycastTarget = false; image.preserveAspect = true;
            RectTransform rect = image.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(left, 0f); rect.sizeDelta = new Vector2(size, size); return image;
        }
        private static TMP_SpriteAsset questStepSprites;

        internal static string QuestStepMark(bool completed, bool failed = false)
            => failed ? "<sprite index=1 color=#FF6262> " : completed
                ? "<sprite index=0 color=#66DB89> " : "<sprite index=2 color=#FFD45C> ";

        internal static void BindQuestStepIcons(TMP_Text text)
        {
            if (questStepSprites == null)
            {
                const int tile = 96;
                var atlas = new Texture2D(tile * 3, tile, TextureFormat.RGBA32, false);
                atlas.name = "DLWQuestStepAtlas";
                atlas.hideFlags = HideFlags.HideAndDontSave;
                atlas.wrapMode = TextureWrapMode.Clamp;
                atlas.filterMode = FilterMode.Bilinear;
                string[] keys = { "quest-step-completed", "quest-step-failed", "quest-step-progress" };
                questStepSprites = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
                questStepSprites.name = "DLWQuestSteps";
                // TMP exposes the schema version through serialization, with an internal setter.
                JsonUtility.FromJsonOverwrite("{\"m_Version\":\"1.1.0\"}", questStepSprites);
                questStepSprites.hideFlags = HideFlags.HideAndDontSave;
                questStepSprites.faceInfo = new UnityEngine.TextCore.FaceInfo
                    { pointSize = 24, scale = 1, ascentLine = 22, descentLine = -2, lineHeight = 26 };
                for (int i = 0; i < keys.Length; i++)
                {
                    atlas.SetPixels(i * tile, 0, tile, tile, GetIcon(keys[i]).texture.GetPixels());
                    var glyph = new TMP_SpriteGlyph((uint)i,
                        new UnityEngine.TextCore.GlyphMetrics(24, 24, 0, 21, 26),
                        new UnityEngine.TextCore.GlyphRect(i * tile, 0, tile, tile), 1, 0);
                    questStepSprites.spriteGlyphTable.Add(glyph);
                    questStepSprites.spriteCharacterTable.Add(new TMP_SpriteCharacter((uint)(0xE000 + i), glyph)
                        { name = keys[i], scale = 1 });
                }
                atlas.Apply(false, true);
                questStepSprites.spriteSheet = atlas;
                questStepSprites.material = new Material(Shader.Find("TextMeshPro/Sprite"))
                    { name = "DLWQuestStepMaterial", hideFlags = HideFlags.HideAndDontSave, mainTexture = atlas };
                questStepSprites.UpdateLookupTables();
            }
            text.spriteAsset = questStepSprites;
            text.richText = true;
        }

        internal static Sprite GetIcon(string key, bool simple = false)
        {
            string cacheKey = simple ? "line:" + key : key;
            if (icons.TryGetValue(cacheKey, out Sprite cached) && cached != null) return cached;
            if (!simple)
            {
            Sprite polished = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/HudPolished/dlw_hud_" + key.Replace('-', '_') + "_v1");
            if (polished != null) { icons[cacheKey] = polished; return polished; }
            if (key == "camera")
            {
                Sprite cameraArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_camera_cinema_v1");
                if (cameraArt != null) { icons[cacheKey] = cameraArt; return cameraArt; }
            }
            if (key == "menu" || key == "settings-hub")
            {
                Sprite headerArt = global::DownloadedResources.Load<Sprite>(key == "menu" ? "DynastyLegacy/UI/dlw_main_menu_polished_v1" : "DynastyLegacy/UI/dlw_settings_polished_v1");
                if (headerArt != null) { icons[cacheKey] = headerArt; return headerArt; }
                if (key == "settings-hub") key = "sliders";
            }
            if (key == "professions")
            {
                Sprite professionArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_professions_briefcase_v1");
                if (professionArt != null) { icons[cacheKey] = professionArt; return professionArt; }
                key = "work-available";
            }
            if (key == "ship-hold")
            {
                Sprite holdArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_ship_hold_four_cells_v1");
                if (holdArt != null) { icons[cacheKey] = holdArt; return holdArt; }
                key = "package";
            }
            if (key == "backpack")
            {
                Sprite inventoryArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_inventory_cargo_backpack_v1");
                if (inventoryArt != null) { icons[cacheKey] = inventoryArt; return inventoryArt; }
            }
            if (key == "map")
            {
                Sprite navigationArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_navigation_map_course_v1");
                if (navigationArt != null) { icons[cacheKey] = navigationArt; return navigationArt; }
            }
            }
            List<Vector4> segments = new List<Vector4>();
            void Path(params float[] points) { for (int i = 0; i + 3 < points.Length; i += 2) segments.Add(new Vector4(points[i], points[i+1], points[i+2], points[i+3])); }
            void Circle(float cx, float cy, float r)
            {
                for (int i = 0; i < 32; i++)
                { float a = i * Mathf.PI / 16f, b = (i + 1) * Mathf.PI / 16f; segments.Add(new Vector4(cx + Mathf.Cos(a)*r, cy + Mathf.Sin(a)*r, cx + Mathf.Cos(b)*r, cy + Mathf.Sin(b)*r)); }
            }
            switch (key)
            {
                case "aptitude-interest":
                    Path(12,4,14,10,20,12,14,14,12,20,10,14,4,12,10,10,12,4); break;
                case "aptitude-inclination":
                    Circle(12,12,10);
                    Path(12,4,14,10,20,12,14,14,12,20,10,14,4,12,10,10,12,4); break;
                case "aptitude-talent":
                    Circle(12,12,8);
                    Path(12,1,14,10,23,12,14,14,12,23,10,14,1,12,10,10,12,1);
                    Path(3,3,6,6); Path(18,18,21,21); Path(3,21,6,18); Path(18,6,21,3); break;
                case "mood-happy": Circle(12,12,10); Circle(8,9,.7f); Circle(16,9,.7f); Path(6,14,8,17,12,18,16,17,18,14); break;
                case "gender-male": Circle(9,15,6); Path(13,11,21,3,15,3); Path(21,3,21,9); break;
                case "gender-female": Circle(12,8,6); Path(12,14,12,23); Path(7,19,17,19); break;
                case "signal-circle": Circle(12,12,10); break;
                case "signal-meteorite":
                    Path(8,3,15,2,20,6,22,12,19,19,12,22,5,19,2,13,4,7,8,3);
                    Circle(9,9,2.2f); Circle(16,15,1.6f); Path(6,17,9,18,10,21); break;
                case "gender-unknown": Circle(12,12,10); Path(8,8,9,6,13,6,16,8,16,10,12,13,12,15); Circle(12,18,.6f); break;
                case "mood-neutral": Circle(12,12,10); Circle(8,9,.7f); Circle(16,9,.7f); Path(7,16,17,16); break;
                case "mood-angry": Circle(12,12,10); Path(6,7,10,9); Path(18,7,14,9); Circle(8,11,.7f); Circle(16,11,.7f); Path(7,18,9,15,15,15,17,18); break;
                case "menu": Path(3,4,21,4,21,20,3,20,3,4); Path(3,9,21,9); Path(9,9,9,20); break;
                case "quest-step-failed":
                case "close": Path(5,5,19,19); Path(19,5,5,19); break;
                case "clock": Circle(12,12,10); Path(12,5,12,12,17,15); break;
                case "quest-step-completed":
                case "check": Path(4,12,9,17,20,6); break;
                case "undo": Path(8,3,3,8,8,13); Path(3,8,14,8,19,10,21,14,20,18,16,21); break;
                case "minimize": Path(5,17,19,17); break;
                case "dice": Path(4,4,20,4,20,20,4,20,4,4); Circle(8,8,1); Circle(12,12,1); Circle(16,16,1); break;
                case "back": Path(15,4,7,12,15,20); break;
                case "pickaxe": Path(4,21,16,6); Path(4,7,9,3,15,3,20,7,22,12,16,8,10,6,4,7); break;
                case "leaf": Path(4,21,9,13,17,6); Path(6,17,3,12,5,6,12,3,21,2,20,11,16,18,10,20,6,17); break;
                case "factory": Path(3,21,3,10,9,6,9,11,15,7,15,13,21,13,21,21,3,21); Path(18,13,18,3,21,3,21,13); Path(6,16,8,16); Path(12,16,14,16); break;
                case "postal-envelope": Path(2,5,22,5,22,19,2,19,2,5); Path(2,6,12,13,22,6); break;
                case "game": Path(6,7,18,7,22,17,20,21,14,17,10,17,4,21,2,17,6,7); Path(6,12,10,12); Path(8,10,8,14); Circle(16,11,1); Circle(19,14,1); break;
                case "shop": Path(3,9,4,3,20,3,21,9); Path(3,9,3,11,6,12,9,10,12,12,15,10,18,12,21,11,21,9); Path(5,12,5,22,19,22,19,12); Path(10,22,10,16,15,16,15,22); break;
                case "house": Path(2,11,12,2,22,11); Path(5,9,5,22,19,22,19,9); Path(10,22,10,15,14,15,14,22); break;
                case "repair-station": Path(3,5,12,1,21,5,21,12,18,18,12,22,6,18,3,12,3,5); Path(14,5,11,8,12,11,15,12,18,9,18,12,16,15,13,15,8,20,5,17,10,12,10,9,11,7,14,5); break;
                case "visitors": Circle(8,7,3); Circle(17,8,2.5f); Path(2,21,3,15,6,12,10,12,13,15,14,21); Path(16,13,20,15,22,21); break;
                case "wrench": Path(20,3,15,8,16,11,19,12,23,8,22,14,18,17,14,16,6,23,2,19,10,11,9,7,12,3,17,2); break;
                case "medical": Path(8,3,16,3,16,8,21,8,21,16,16,16,16,21,8,21,8,16,3,16,3,8,8,8,8,3); break;
                case "moon": Path(15,2,9,3,4,7,2,13,5,19,11,22,17,21,22,16,16,17,11,14,9,9,11,4,15,2); break;
                case "temple": Path(2,8,12,2,22,8,2,8); Path(5,10,5,19); Path(12,10,12,19); Path(19,10,19,19); Path(2,22,22,22); break;
                case "skull": Path(5,16,2,12,3,6,7,2,17,2,21,6,22,12,19,16,17,16,17,22,7,22,7,16,5,16); Circle(7,10,2); Circle(17,10,2); Path(12,13,10,16,14,16,12,13); Path(10,19,10,22); Path(14,19,14,22); break;
                case "construction": Path(3,22,3,3,18,3,22,7,3,7); Path(3,3,10,7,17,3); Path(6,7,6,22); Path(18,7,18,15,21,15,21,20,16,20,16,15,18,15); break;
                case "snowflake": Path(12,2,12,22); Path(3,7,21,17); Path(3,17,21,7); Path(8,3,12,6,16,3); Path(8,21,12,18,16,21); break;
                case "chip": Path(6,6,18,6,18,18,6,18,6,6); Path(9,9,15,9,15,15,9,15,9,9); Path(9,2,9,6); Path(15,2,15,6); Path(9,18,9,22); Path(15,18,15,22); Path(2,9,6,9); Path(18,9,22,9); Path(2,15,6,15); Path(18,15,22,15); break;
                case "crosshair": Circle(12,12,7); Path(12,1,12,8); Path(12,16,12,23); Path(1,12,8,12); Path(16,12,23,12); break;
                case "drone": Circle(4,4,3); Circle(20,4,3); Circle(4,20,3); Circle(20,20,3); Path(6,6,10,10,14,10,18,6); Path(6,18,10,14,14,14,18,18); Path(10,10,10,14); Path(14,10,14,14); break;
                case "expand": Path(3,9,3,3,9,3); Path(15,3,21,3,21,9); Path(21,15,21,21,15,21); Path(9,21,3,21,3,15); break;
                case "selfcare-manual":
                    Path(8,13,8,4,9,2,11,2,12,4,12,11,12,7,14,6,16,7,16,12,16,9,18,8,20,10,20,16,18,21,10,21,4,14,4,12,6,11,8,13); break;
                case "selfcare-auto":
                    Path(3,10,4,6,8,3,14,3,19,7,21,10); Path(21,4,21,10,15,10);
                    Path(21,14,20,18,16,21,10,21,5,17,3,14); Path(3,20,3,14,9,14); break;
                case "refresh": Path(20,9,18,5,14,3,9,3,5,6,3,11,4,16,8,20,14,21,19,18); Path(20,3,20,9,14,9); break;
                case "abilities": Path(13,2,5,13,11,13,9,22,20,9,13,9,13,2); Path(3,3,3,7); Path(1,5,5,5); break;
                case "locked": Path(5,10,19,10,19,22,5,22,5,10); Path(8,10,8,5,10,2,14,2,16,5,16,10); Circle(12,15,1); Path(12,16,12,19); break;
                case "unlocked": Path(5,10,19,10,19,22,5,22,5,10); Path(8,10,8,5,10,2,14,2,17,5); Circle(12,15,1); Path(12,16,12,19); break;
                case "sliders": Path(3,6,21,6); Path(3,12,21,12); Path(3,18,21,18); Path(7,3,7,9); Path(16,9,16,15); Path(10,15,10,21); break;
                case "book": Path(12,6,8,4,3,4,3,18,8,18,12,20,16,18,21,18,21,4,16,4,12,6,12,20); break;
                case "profile": Circle(12,7,4); Path(4,21,5,16,8,13,16,13,19,16,20,21); break;
                case "equip-head": Path(5,19,4,10,6,5,10,2,15,2,19,6,20,13,18,20,15,20,15,15,9,15,9,20,5,19); Path(6,9,18,9); break;
                case "equip-earring": Circle(12,4,2); Circle(12,15,6); Path(12,6,12,9); break;
                case "equip-neck": Path(5,3,4,10,6,15,12,19,18,15,20,10,19,3); Path(12,16,15,20,12,23,9,20,12,16); break;
                case "equip-body": Path(8,3,5,5,2,10,6,12,7,9,7,21,17,21,17,9,18,12,22,10,19,5,16,3,14,6,10,6,8,3); break;
                case "equip-bracelet": Path(6,4,18,4,20,8,20,16,18,20,6,20,4,16,4,8,6,4); Path(8,7,16,7,17,10,17,14,16,17,8,17,7,14,7,10,8,7); break;
                case "equip-ring": Circle(12,15,6); Path(8,5,10,2,14,2,16,5,12,10,8,5); break;
                case "equip-belt": Path(2,8,9,8,9,6,16,6,16,8,22,8,22,17,16,17,16,19,9,19,9,17,2,17,2,8); Path(9,8,9,17); Path(16,8,16,17); Path(11,12,18,12); break;
                case "equip-artifact": Path(12,2,19,8,16,19,12,23,8,19,5,8,12,2,12,23); Path(5,8,19,8); break;
                case "ship": Path(12,2,16,10,21,16,21,20,15,18,12,20,9,18,3,20,3,16,8,10,12,2); Path(12,6,12,15); Path(9,21,8,23); Path(15,21,16,23); break;
                case "users": Circle(9,7,3.5f); Path(2,21,3,16,6,13,12,13,15,16,16,21); Path(16,4,19,5,20,8,18,11); Path(18,14,21,17,22,21); break;
                case "tavern-dining":
                    Path(3,13,21,13); Path(6,13,6,22); Path(18,13,18,22);
                    Path(1,9,1,18,4,18); Path(23,9,23,18,20,18);
                    Path(9,8,15,8,15,12,9,12,9,8); Path(15,9,17,9,17,11,15,11);
                    Path(10,3,10,5); Path(13,3,13,5); break;
                case "tavern-staff":
                    Circle(12,5,3); Path(5,22,6,13,9,10,15,10,18,13,19,22,5,22);
                    Path(9,10,12,15,15,10); Path(10,13,12,20,14,13); break;
                case "tavern-visitors":
                    Circle(12,5,3); Path(7,14,8.5f,9,15.5f,9,17,14);
                    Path(3,16,21,16); Path(6,16,6,23); Path(18,16,18,23);
                    Path(0,11,0,20,3,20); Path(24,11,24,20,21,20); break;
                case "food": Circle(13,12,7); Circle(13,12,4); Path(2,3,2,9,5,9,5,3); Path(3.5f,3,3.5f,21); Path(23,3,21,9,23,9,23,21); break;
                case "need-rest": Path(3,6,3,21); Path(3,16,21,16,21,21); Path(3,10,8,10,8,16); Path(8,12,18,12,21,15,21,16); break;
                case "need-comfort": Path(5,12,5,6,7,4,17,4,19,6,19,12); Path(5,12,2,12,2,19,22,19,22,12,19,12,19,16,5,16,5,12); Path(5,19,5,22); Path(19,19,19,22); break;
                case "need-hygiene": Path(12,2,5,11,4,15,5,19,8,22,16,22,19,19,20,15,19,11,12,2); Path(8,15,9,18,12,19); break;
                case "need-privacy": Path(3,9,12,2,21,9); Path(5,8,5,22,19,22,19,8); Path(10,22,10,13,15,13,15,22); Circle(13,17,.5f); break;
                case "lineage": Circle(6,5,2); Circle(6,19,2); Circle(18,6,2); Path(6,7,6,17); Path(6,13,12,13,18,9,18,8); break;
                case "crown": Path(3,6,7,11,12,3,17,11,21,6,19,18,5,18,3,6); Path(5,21,19,21); break;
                case "quest-available": Path(12,3,12,12.5f); Circle(12,20,1.35f); break;
                case "signal-question":
                case "quest-step-progress":
                case "quest-active": Path(6,7,7,4,10,2,14,2,18,5,18,8,16,11,12,13,12,15); Circle(12,20,1.2f); break;
                case "work-available": Path(8,6,8,3,16,3,16,6); Path(2,6,22,6,22,20,2,20,2,6); Path(2,11,9,13,15,13,22,11); Path(9,12,9,15,15,15,15,12); break;
                case "spy-work": Path(2,12,5,8,8,6,12,5,16,6,19,8,22,12,19,16,16,18,12,19,8,18,5,16,2,12); Circle(12,12,3.5f); break;
                case "reward-star": Path(12,2,15,9,22,9,17,14,19,22,12,17,5,22,7,14,2,9,9,9,12,2); break;
                case "quest": Path(6,3,19,3,19,20,8,20,8,6,3,6,3,3,6,3,6,16,3,16); Path(11,8,16,8); Path(11,12,16,12); Path(11,16,15,16); break;
                case "wallet": Path(20,6,4,6,3,4,5,2,18,2); Path(4,6,3,7,3,21,21,21,21,8,4,8); Path(21,12,15,12,15,17,21,17); Circle(17.5f,14.5f,.5f); break;
                case "map": Path(3,5,9,2,15,5,21,2,21,19,15,22,9,19,3,22,3,5); Path(9,2,9,19); Path(15,5,15,22); break;
                case "navigation": Path(3,11,21,3,13,21,10,14,3,11); Path(10,14,21,3); break;
                case "scan": Path(3,8,3,3,8,3); Path(16,3,21,3,21,8); Path(21,16,21,21,16,21); Path(8,21,3,21,3,16); Circle(12,12,4); break;
                case "orbit": Circle(12,12,6); Circle(19,5,2); Path(4,3,1,10,3,18,10,23,18,21,23,14,21,9); break;
                case "rooms": Path(3,22,3,2,21,2,21,22,3,22); Path(8,22,8,6,17,4,17,22); Circle(14,14,.7f); break;
                case "services": Path(4,17,5,14,5,10,7,6,10,4,14,4,17,6,19,10,19,14,20,17,4,17); Path(2,20,22,20); Path(10,23,14,23); Path(12,2,12,4); break;
                case "warehouse": Path(2,8,12,2,22,8); Path(4,7,4,22,20,22,20,7); Path(4,14,20,14); Path(7,14,7,9,11,9,11,14); Path(13,22,13,17,18,17,18,22); Path(6,22,6,17,10,17,10,22); break;
                case "kitchen": Path(5,10,19,10,19,18,17,21,7,21,5,18,5,10); Path(3,8,21,8); Path(10,6,14,6); Path(5,12,2,12,2,16,5,16); Path(19,12,22,12,22,16,19,16); Path(8,5,7,3,8,1); Path(16,5,15,3,16,1); break;
                case "enter": Path(13,3,21,3,21,21,13,21); Path(2,12,16,12); Path(11,7,16,12,11,17); break;
                case "info": Circle(12,12,9); Circle(12,7,.6f); Path(12,11,12,17); break;
                case "shield": Path(12,2,21,6,20,14,17,19,12,22,7,19,4,14,3,6,12,2); break;
                case "activity": Path(2,12,6,12,9,3,14,21,17,12,22,12); break;
                case "sound": Path(3,10,7,10,12,5,12,19,7,14,3,14,3,10); Path(15,9,17,12,15,15); Path(18,6,22,12,18,18); break;
                case "radio":
                    Path(3,10,21,10,21,21,3,21,3,10,18,3);
                    Path(6,14,12,14); Path(6,17,12,17); Path(16,16,18,16); break;
                case "microphone":
                case "microphone-off":
                    Path(9,5,10,3,14,3,15,5,15,12,14,14,10,14,9,12,9,5);
                    Path(6,10,6,13,8,17,12,19,16,17,18,13,18,10); Path(12,19,12,22); Path(8,22,16,22);
                    if (key == "microphone-off") Path(3,21,21,3);
                    break;
                case "music": Path(8,4,20,2,20,16); Path(8,4,8,18); Path(8,8,20,6); Circle(5,19,3); Circle(17,17,3); break;
                case "vibration": Path(9,5,15,5,15,19,9,19,9,5); Path(5,8,3,12,5,16); Path(19,8,21,12,19,16); break;
                case "backpack": Path(8,6,8,4,10,2,14,2,16,4,16,6); Path(5,22,4,20,4,10,6,7,18,7,20,10,20,20,19,22,5,22); Path(7,13,17,13,17,19,7,19,7,13); Path(7,16,17,16); break;
                case "shop-buy":
                case "shop-sell":
                    Circle(12,12,11);
                    Path(6.5f,12,12,9.5f,17.5f,12,17.5f,18,12,21,6.5f,18,6.5f,12,12,15,17.5f,12);
                    Path(12,15,12,21); break;
                case "shop-buy-arrow": Path(12,3,12,8); Path(9.5f,5.5f,12,8,14.5f,5.5f); break;
                case "shop-sell-arrow": Path(12,8,12,3); Path(9.5f,5.5f,12,3,14.5f,5.5f); break;
                case "trash":
                    Path(4,6,20,6); Path(9,6,9,3,15,3,15,6);
                    Path(6,6,7,22,17,22,18,6); Path(10,10,10.5f,18); Path(14,10,13.5f,18); break;
                case "package": Path(3,7,12,2,21,7,21,18,12,23,3,18,3,7,12,12,21,7); Path(12,12,12,23); Path(8,4,17,9); break;
                case "camera": Circle(10,10,6); Path(14.5f,14.5f,22,22); Path(10,6,10,14); Path(6,10,14,10); break;
                case "photo-add":
                    Path(3,3,17,3,17,17,3,17,3,3); Circle(7,7,1.5f);
                    Path(3,14,8,10,12,14,15,11,17,13); Path(19,16,19,23); Path(15.5f,19.5f,22.5f,19.5f); break;
                case "message": Path(3,3,21,3,21,17,9,17,3,22,3,3); Path(7,8,17,8); Path(7,12,15,12); break;
                case "edit": Path(4,20,8,19,20,7,17,4,5,16,4,20); Path(15,6,18,9); Path(3,22,10,21); break;
                case "move": Path(12,2,12,22); Path(2,12,22,12); Path(8,6,12,2,16,6); Path(8,18,12,22,16,18); Path(6,8,2,12,6,16); Path(18,8,22,12,18,16); break;
                case "chevron": Path(6,14,12,8,18,14); break;
                case "dot": Circle(12,12,4); break;
            }
            const int size = 96;
            float strokeRadius = key == "quest-available" ? 1.6f :
                key.StartsWith("quest-step-") ? 1.4f : key == "quest-active" ? 1.15f : .85f;
            // A segment outside this padded box cannot contribute visible alpha.
            float margin = strokeRadius + .01f;
            Vector4[] bounds = new Vector4[segments.Count];
            for (int i = 0; i < bounds.Length; i++)
            {
                Vector4 line = segments[i];
                bounds[i] = new Vector4(Mathf.Min(line.x, line.z) - margin, Mathf.Min(line.y, line.w) - margin,
                    Mathf.Max(line.x, line.z) + margin, Mathf.Max(line.y, line.w) + margin);
            }
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2((x + .5f)/4f, 24f - (y + .5f)/4f); float distance = 100f;
                for (int i = 0; i < bounds.Length; i++)
                {
                    Vector4 box = bounds[i];
                    if (p.x < box.x || p.y < box.y || p.x > box.z || p.y > box.w) continue;
                    Vector4 line = segments[i];
                    Vector2 a = new Vector2(line.x,line.y), b = new Vector2(line.z,line.w), d = b-a;
                    float t = Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude));
                    distance = Mathf.Min(distance, (p-a-d*t).magnitude);
                }
                float alpha = key == "dot" ? Mathf.Clamp01((4f - (p-new Vector2(12f,12f)).magnitude)*4f) : Mathf.Clamp01((strokeRadius-distance)*4f);
                pixels[y*size+x] = new Color(1f,1f,1f,alpha);
            }
            Texture2D texture = new Texture2D(size,size,TextureFormat.RGBA32,false);
            texture.name = "DLWHudIcon_"+key; texture.hideFlags = HideFlags.HideAndDontSave;
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(pixels); texture.Apply(false,!key.StartsWith("quest-step-"));
            Sprite sprite = Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
            sprite.name = texture.name; sprite.hideFlags = HideFlags.HideAndDontSave; icons[cacheKey] = sprite; return sprite;
        }
    }
    // A reusable reading viewport for long station descriptions. Original TMP references remain valid.
    internal sealed class DLWStationReadingText : MonoBehaviour
    {
        private TMP_Text label;
        private RectTransform viewport;
        private ScrollRect scroll;
        private string previousText;
        private TextAlignmentOptions originalAlignment;
        private float previousFontSize;
        private TMP_FontAsset previousFont;
        private Vector4 previousMargin;
        private Vector2 previousSize;
        private float resumeAt;
        private bool held;
        private bool atEnd;

        private void Start()
        {
            label = GetComponent<TMP_Text>();
            RectTransform rect = label.rectTransform;
            viewport = new GameObject(name + "ReadingViewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect), typeof(UnityEngine.EventSystems.EventTrigger))
                .GetComponent<RectTransform>();
            viewport.SetParent(rect.parent, false);
            viewport.SetSiblingIndex(rect.GetSiblingIndex());
            viewport.anchorMin = rect.anchorMin; viewport.anchorMax = rect.anchorMax;
            viewport.pivot = rect.pivot; viewport.sizeDelta = rect.sizeDelta;
            viewport.anchoredPosition = rect.anchoredPosition;
            viewport.GetComponent<Image>().color = Color.clear;
            viewport.GetComponent<Image>().raycastTarget = false;
            rect.SetParent(viewport, false);
            rect.anchorMin = new Vector2(0f, 1f); rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1f); rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            label.raycastTarget = false;
            label.overflowMode = TextOverflowModes.Overflow;
            originalAlignment = label.alignment;
            scroll = viewport.GetComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = rect; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;
            var trigger = viewport.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            AddTouch(trigger, UnityEngine.EventSystems.EventTriggerType.PointerDown, () => held = true);
            AddTouch(trigger, UnityEngine.EventSystems.EventTriggerType.PointerUp, Release);
            AddTouch(trigger, UnityEngine.EventSystems.EventTriggerType.BeginDrag, () => held = true);
            AddTouch(trigger, UnityEngine.EventSystems.EventTriggerType.EndDrag, Release);
            AddTouch(trigger, UnityEngine.EventSystems.EventTriggerType.Scroll, () => resumeAt = Time.unscaledTime + 5f);
            resumeAt = Time.unscaledTime + 3f;
        }

        private static void AddTouch(UnityEngine.EventSystems.EventTrigger trigger,
            UnityEngine.EventSystems.EventTriggerType type, UnityAction action)
        {
            var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action()); trigger.triggers.Add(entry);
        }
        private void Release() { held = false; atEnd = false; resumeAt = Time.unscaledTime + 5f; }
        private void OnEnable() { held = false; resumeAt = Time.unscaledTime + 3f; }
        private void LateUpdate()
        {
            if (viewport == null || viewport.rect.width <= 0f) return;
            if (previousText != label.text || previousSize != viewport.rect.size ||
                previousFontSize != label.fontSize || previousFont != label.font || previousMargin != label.margin)
            {
                previousText = label.text; previousSize = viewport.rect.size;
                previousFontSize = label.fontSize; previousFont = label.font; previousMargin = label.margin;
                float height = label.GetPreferredValues(label.text, previousSize.x, Mathf.Infinity).y + 8f;
                label.rectTransform.sizeDelta = new Vector2(0f, Mathf.Max(previousSize.y, height));
                bool overflowing = height > previousSize.y + 1f;
                label.alignment = overflowing ? TextAlignmentOptions.TopLeft : originalAlignment;
                // Button labels may scroll automatically, but must not steal their button clicks.
                viewport.GetComponent<Image>().raycastTarget = overflowing && viewport.GetComponentInParent<Button>() == null;
                scroll.enabled = overflowing;
                scroll.StopMovement(); scroll.verticalNormalizedPosition = 1f;
                atEnd = false; resumeAt = Time.unscaledTime + 3f;
            }
            float overflow = label.rectTransform.rect.height - viewport.rect.height;
            if (held || Time.unscaledTime < resumeAt || overflow <= 1f) return;
            scroll.StopMovement();
            if (atEnd)
            {
                scroll.verticalNormalizedPosition = 1f; atEnd = false;
                resumeAt = Time.unscaledTime + 3f; return;
            }
            scroll.verticalNormalizedPosition = Mathf.Max(0f,
                scroll.verticalNormalizedPosition - 20f * Time.unscaledDeltaTime / overflow);
            if (scroll.verticalNormalizedPosition <= .001f)
            { atEnd = true; resumeAt = Time.unscaledTime + 4f; }
        }
    }

    // Run after each legacy factory has assigned anchors, sprites and labels; never poll scene objects.
    internal sealed class DLWLegacyTextLayout : MonoBehaviour
    {
        private void Start()
        {
            TMP_Text text = GetComponent<TMP_Text>();
            if (text == null || !DLWPhoneHudStyle.IsSectorScreenUi(transform)) return;
            if (GetComponentInParent<DLWSalvageInventoryHud>() != null) return;
            if (text.GetComponent<DLWStationReadingText>() != null)
            {
                text.fontSize = Mathf.Max(text.fontSize, 36f);
                text.enableAutoSizing = false;
                return;
            }
            RectTransform rect = text.rectTransform;
            Button button = GetComponentInParent<Button>();
            bool buttonLabel = button != null && button.GetComponentInChildren<TMP_Text>() == text;
            string key = name.ToLowerInvariant();
            // Numeric map/recipe markers are constrained by their artwork, not prose regions.
            if (key.Contains("arrow") || key.Contains("tag") || key.Contains("yield") ||
                key.Contains("coord") || key.Contains("index")) return;
            text.fontSize = Mathf.Max(text.fontSize, 36f);
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            if (buttonLabel)
            {
                text.overflowMode = TextOverflowModes.Overflow;
                text.enableAutoSizing = false;
                DLWPhoneHudStyle.ReadingText(text);
                return;
            }
            text.enableAutoSizing = false;
            if (key.Contains("title") || key.Contains("heading") || key == "name")
            {
                text.overflowMode = TextOverflowModes.Overflow;
                text.enableAutoSizing = false;
                DLWPhoneHudStyle.ReadingText(text);
                return;
            }
            bool prose = key.Contains("description") || key.Contains("detail") || key.Contains("hint") ||
                key.Contains("content") || key.Contains("notice") || key.Contains("rules") || key.Contains("body") ||
                key.Contains("status") || key.Contains("summary") || key.Contains("requirements");
            if (prose && rect.rect.height >= 45f && rect.rect.width >= 100f)
                DLWPhoneHudStyle.ReadingText(text);
        }
    }

    internal sealed class DLWLegacyImageStyle : MonoBehaviour
    {
        private void Start()
        {
            Image image = GetComponent<Image>();
            if (image != null && image.sprite == null) DLWPhoneHudStyle.LegacyPanel(image);
        }
    }

}
