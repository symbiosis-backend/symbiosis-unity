using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWInteractionWindowRuntime : MonoBehaviour
    {
        private static readonly Color Dark = new Color(0.006f, 0.027f, 0.036f, 0.985f);
        private static readonly Color Panel = new Color(0.018f, 0.062f, 0.075f, 0.99f);
        private static readonly Color Cyan = new Color(0.22f, 0.9f, 1f, 1f);
        private static readonly Color Green = new Color(0.36f, 1f, 0.65f, 1f);
        private static readonly Color Gold = new Color(1f, 0.69f, 0.2f, 1f);
        private static readonly Color Red = new Color(1f, 0.38f, 0.27f, 1f);

        private RectTransform safeArea;
        private RectTransform layer;
        private DLWPlayerCapsuleController player;
        private RectTransform playerRect;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private DLWSalvageInventoryState inventory;
        private DLWWorldInteractionTarget selectedTarget;

        private GameObject contextRoot;
        private RectTransform contextPanelRect;
        private Image contextPanelImage;
        private Button contextClose;
        private RectTransform contextCloseSlot;
        private TMP_Text contextTitle;
        private TMP_Text contextSubtitle;
        private Button contextInfo;
        private bool SlumsContext => boundScene == "DLW_ShadowsQuarter";
        private GameObject sector34ShipPlaqueRoot;
        private TMP_Text sector34ShipPlaqueTitle;
        private TMP_Text sector34ShipPlaqueStatus;
        private TMP_Text sector34ShipPlaqueBody;
        private Button sector34ShipPlaqueInfo;
        private Button sector34ShipPlaqueClose;
        private GameObject sector34GenericEmblem;
        private bool sector34ShipPlaqueAvailable;
        private bool sector34ShipPlaqueActive;
        // The station flow temporarily hides a world plaque without clearing its target.
        // On departure the plaque can return only when that exact target is still selected.
        private bool contextSuspendedForStation;
        private Button contextQuest;
        private GameObject infoRoot;
        private TMP_Text infoTitle;
        private TMP_Text infoSubtitle;
        private DLWImperialNpcProfileView imperialProfileView;
        private Button infoBack;
        private Button infoClose;
        private RectTransform infoCloseSlot;
        private float nextProfileValidation;
        private TMP_Text contextDescription;
        private TMP_Text contextHealth;
        private RectTransform contextHealthRoot;
        private RectTransform contextHealthFill;
        private TMP_Text contextStatus;
        private Button contextPrimary;
        private TMP_Text contextPrimaryLabel;
        private Button contextAttack;
        private Button contextSocial;
        private Button contextMeet;
        private TMP_Text contextMeetPlus;
        private RectTransform contactInvitation;
        private string shownInvitation;

        private GameObject barterRoot;
        private DLWBarterWindowView barterView;
        private string barterActionError;
        private string renderedBarterSession;
        private GameObject tradeContent;
        private TMP_Text barterTitle;
        private TMP_Text barterStatus;
        private TMP_Text ownConfirmed;
        private TMP_Text otherConfirmed;
        private readonly Button[] ownSlotButtons = new Button[DLWSalvageInventoryState.SlotCount];
        private readonly TMP_Text[] ownSlotLabels = new TMP_Text[DLWSalvageInventoryState.SlotCount];
        private readonly TMP_Text[] otherSlotLabels = new TMP_Text[DLWSalvageInventoryState.SlotCount];
        private TMP_InputField solarInput;
        private TMP_Text otherSolars;
        private Button acceptButton;
        private Button declineButton;
        private Button confirmButton;
        private Button cancelButton;
        private TMP_Text cancelLabel;
        private bool controlsCaptured;
        private bool previousZoomEnabled;
        private bool previousTransitEnabled;
        private string boundScene = string.Empty;
        private string dismissedSessionId = string.Empty;
        private string contextActionMessage = string.Empty;
        private bool socialRequestPending;
        private readonly System.Collections.Generic.Dictionary<string, string> socialReceipts = new System.Collections.Generic.Dictionary<string, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<DLWInteractionWindowRuntime>() != null)
                return;
            GameObject host = new GameObject("DLW_InteractionWindowRuntime");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            host.AddComponent<DLWInteractionWindowRuntime>();
        }

        private void Awake()
        {
            DLWPlayerAcquaintancesRuntime.Ensure();
            SceneManager.sceneLoaded += OnSceneLoaded;
            DLWWorldInteractionSelection.Selected += OpenContext;
            DLWBarterOnlineRuntime.Changed += RefreshBarter;
            BeginBinding(SceneManager.GetActiveScene());
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            DLWWorldInteractionSelection.Selected -= OpenContext;
            DLWBarterOnlineRuntime.Changed -= RefreshBarter;
            RestoreControls();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BeginBinding(scene);

        private void BeginBinding(Scene scene)
        {
            StopAllCoroutines();
            socialRequestPending = false;
            RestoreControls();
            boundScene = scene.name;
            safeArea = null;
            layer = null;
            player = null;
            playerRect = null;
            contextRoot = null;
            contextPanelRect = null;
            contextPanelImage = null;
            contextClose = null;
            contextCloseSlot = null;
            sector34ShipPlaqueRoot = null;
            sector34ShipPlaqueTitle = null;
            sector34ShipPlaqueStatus = null;
            sector34ShipPlaqueBody = null;
            sector34ShipPlaqueInfo = null;
            sector34ShipPlaqueClose = null;
            sector34GenericEmblem = null;
            sector34ShipPlaqueAvailable = false;
            sector34ShipPlaqueActive = false;
            infoRoot = null;
            barterRoot = null;
            barterActionError = string.Empty;
            renderedBarterSession = null;
            selectedTarget = null;
            contactInvitation = null;
            shownInvitation = null;
            contextActionMessage = string.Empty;
            StartCoroutine(BindWhenReady(scene.name));
        }

        private IEnumerator BindWhenReady(string sceneName)
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
                for (int i = 0; i < rects.Length; i++)
                {
                    if (rects[i] == null || rects[i].gameObject.scene.name != sceneName) continue;
                    if (rects[i].name == "SafeArea") safeArea = rects[i];
                }
                DLWPlayerCapsuleController[] players = FindObjectsByType<DLWPlayerCapsuleController>(
                    FindObjectsInactive.Exclude);
                for (int i = 0; i < players.Length; i++)
                    if (players[i] != null && players[i].gameObject.scene.name == sceneName) { player = players[i]; break; }
                if (safeArea != null && player != null) break;
                yield return null;
            }
            if (safeArea == null || player == null || boundScene != sceneName) yield break;
            playerRect = player.transform as RectTransform;
            RectTransform world = playerRect != null ? playerRect.parent as RectTransform : null;
            zoom = world != null ? world.GetComponent<DLWOrbitalZoomController>() : null;
            transit = world != null ? world.GetComponent<DLWOrbitalTransitSystem>() : null;
            inventory = DLWSalvageInventoryState.Load();
            BuildInterface();
            RefreshBarter();
        }

        private void Update()
        {
            if (layer != null && contactInvitation == null && !DLWGameplayModalGuard.HasVisibleModal &&
                !DLWOnlineWorldRuntime.IsObservingContract)
            {
                var incoming = DLWPlayerAcquaintancesRuntime.Incoming;
                if (incoming != null && incoming.Length > 0 && incoming[0].requestId != shownInvitation)
                {
                    shownInvitation = incoming[0].requestId;
                    contactInvitation = DLWPlayerAcquaintancesRuntime.OpenCompactInvitation(layer, incoming[0]);
                }
            }
            bool contextOpen = contextRoot != null && contextRoot.activeSelf;
            bool infoOpen = infoRoot != null && infoRoot.activeSelf;
            if (DLWStationEntryRuntime.HasActiveStationPresentation)
            {
                SuspendContextForStation(contextOpen, infoOpen);
                return;
            }
            RestoreContextAfterStation();
            contextOpen = contextRoot != null && contextRoot.activeSelf;
            infoOpen = infoRoot != null && infoRoot.activeSelf;
            SetContextCloseVisible(contextOpen);
            if (contextOpen) LayoutContextClose();
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                if (contextOpen || infoOpen || selectedTarget != null ||
                    DLWWorldInteractionSelection.Current != null)
                    CloseContext();
                return;
            }
            if (!contextOpen && !infoOpen) return;
            if (selectedTarget == null || selectedTarget.PositionRoot == null)
            {
                CloseContext();
                return;
            }
            if (contextOpen) RefreshContextAvailability();
            if (infoOpen) RefreshInfo();
        }

        private void SuspendContextForStation(bool contextOpen, bool infoOpen)
        {
            if (!contextOpen && !infoOpen) return;
            contextSuspendedForStation |= selectedTarget != null;
            contextRoot?.SetActive(false);
            infoRoot?.SetActive(false);
            SetContextCloseVisible(false);
        }

        private void RestoreContextAfterStation()
        {
            if (!contextSuspendedForStation) return;
            contextSuspendedForStation = false;
            if (selectedTarget == null || selectedTarget.PositionRoot == null ||
                DLWWorldInteractionSelection.Current != selectedTarget ||
                DLWOnlineWorldRuntime.IsObservingContract)
                return;
            contextRoot?.SetActive(true);
            contextRoot?.transform.SetAsLastSibling();
            LayoutContextClose();
            SetContextCloseVisible(true);
            RefreshContextAvailability();
        }

        private void BuildInterface()
        {
            layer = new GameObject("WorldInteractionScreenLayer", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster)).GetComponent<RectTransform>();
            layer.SetParent(safeArea, false);
            DLWMarketUi.Stretch(layer, Vector2.zero, Vector2.zero);
            Canvas canvas = layer.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 345;
            BuildContext(layer);
            BuildInfo(layer);
            BuildBarter(layer);
        }

        private void BuildContext(RectTransform parent)
        {
            Image panel = DLWMarketUi.CreatePanel(parent, "InteractionContext", Dark, Cyan);
            contextRoot = panel.gameObject;
            contextPanelRect = panel.rectTransform;
            contextPanelImage = panel;
            if (SlumsContext)
            {
                panel.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
                DLWRadaMobileDialogue.StylePanel(panel);
                var emblem = new GameObject("SectorEmblem",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                emblem.transform.SetParent(panel.transform,false);
                DLWMarketUi.SetAnchors(emblem.rectTransform,new Vector2(.025f,.22f),new Vector2(.20f,.87f));
                emblem.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_reputation_emblem_v7");
                emblem.preserveAspect=true; emblem.raycastTarget=false;
                sector34GenericEmblem = emblem.gameObject;
            }
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(.25f,.65f), new Vector2(.75f,.88f));
            contextTitle = DLWObjectWindowUi.Label(panel.rectTransform, "Title", string.Empty, 34f,
                new Vector2(.07f,.72f), new Vector2(.93f,.94f));
            contextTitle.fontStyle = FontStyles.Bold;
            contextTitle.alignment = TextAlignmentOptions.Center;
            contextTitle.color = SlumsContext ? new Color(1f,.78f,.43f) : Cyan;
            contextTitle.enableAutoSizing = true;
            contextTitle.fontSizeMin = 19f;
            contextTitle.fontSizeMax = 34f;
            contextTitle.textWrappingMode = TextWrappingModes.NoWrap;
            contextTitle.overflowMode = TextOverflowModes.Ellipsis;
            contextSubtitle = DLWObjectWindowUi.Label(panel.rectTransform, "Subtitle", string.Empty, 17f,
                new Vector2(.07f,.55f), new Vector2(.93f,.70f));
            contextSubtitle.alignment = TextAlignmentOptions.Center;
            contextSubtitle.color = new Color(0.72f, 0.86f, 0.9f, 1f);
            contextSubtitle.enableAutoSizing = true;
            contextSubtitle.fontSizeMin = 12f;
            contextSubtitle.fontSizeMax = 17f;
            contextSubtitle.textWrappingMode = TextWrappingModes.NoWrap;
            contextSubtitle.overflowMode = TextOverflowModes.Ellipsis;
            contextPrimary = DLWMarketUi.CreateButton(panel.rectTransform, "Primary", "ВЗАИМОДЕЙСТВОВАТЬ",
                new Color(0.035f, 0.25f, 0.2f, 1f), Green, ExecuteContextPrimary, 14f);
            contextPrimaryLabel = contextPrimary.GetComponentInChildren<TMP_Text>();
            ConfigureContextIcon(contextPrimary, "package", Green);
            contextInfo = DLWMarketUi.CreateButton(panel.rectTransform, "Info", "ИНФО",
                new Color(0.025f, 0.15f, 0.2f, 1f), Cyan, OpenInfo, 14f);
            ConfigureContextIcon(contextInfo, "info", Cyan);
            if(SlumsContext) contextInfo.transform.parent.SetParent(parent,false);
            if (!SlumsContext) PlaceContextAction(contextInfo, .06f, .12f);
            contextQuest = DLWMarketUi.CreateButton(panel.rectTransform, "Quest", "",
                new Color(.17f,.13f,.04f,1f), Gold, ExecuteContextQuest, 14f);
            ConfigureContextIcon(contextQuest, "quest-active", Gold);
            PlaceContextAction(contextQuest, .44f, .12f);
            contextQuest.gameObject.SetActive(false);
            contextSocial = DLWMarketUi.CreateButton(panel.rectTransform, "Social", "ПООБЩАТЬСЯ",
                new Color(0.035f, 0.25f, 0.2f, 1f), Green, ExecuteContextSocial, 14f);
            ConfigureContextIcon(contextSocial, "message", Green);
            contextSocial.gameObject.SetActive(false);
            contextMeet = DLWMarketUi.CreateButton(panel.rectTransform, "Meet", GameLocalization.Text("dlw.contact.meet"),
                new Color(.12f,.19f,.08f,1f), Gold, RequestAcquaintance, 14f);
            ConfigureContextIcon(contextMeet, "message", Gold);
            contextMeetPlus = DLWObjectWindowUi.Label(contextMeet.image.rectTransform, "FriendPlus", "+", 28f,
                new Vector2(.62f,.53f),new Vector2(.94f,.94f));
            contextMeetPlus.color=Gold;
            contextMeetPlus.fontStyle=FontStyles.Bold;
            contextMeetPlus.alignment=TextAlignmentOptions.Center;
            contextMeetPlus.raycastTarget=false;
            contextMeet.gameObject.SetActive(false);
            contextAttack = DLWMarketUi.CreateButton(panel.rectTransform, "Attack", "АТАКОВАТЬ",
                new Color(0.46f, 0.035f, 0.025f, 1f), Red, ExecuteContextAttack, 14f);
            ConfigureContextIcon(contextAttack, "crosshair", Red);
            contextAttack.gameObject.SetActive(false);
            contextStatus = DLWObjectWindowUi.Label(panel.rectTransform, "Status", string.Empty, 15f,
                new Vector2(.06f,.035f), new Vector2(.94f,.17f));
            contextStatus.fontStyle = FontStyles.Bold;
            contextStatus.alignment = TextAlignmentOptions.Center;
            contextStatus.color = Gold;
            contextClose = DLWMarketUi.CreateButton(parent, "InteractionContextClose", "×",
                new Color(0.28f, 0.06f, 0.045f, 1f), Red, CloseContext, 17f);
            ConfigureContextIcon(contextClose, "close", Red);
            contextCloseSlot = contextClose.transform.parent as RectTransform;
            if (SlumsContext)
            {
                foreach (Button sideButton in new[] { contextInfo, contextClose })
                {
                    sideButton.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
                    DLWObjectWindowUi.ApplyStationHeaderStyle(sideButton);
                }
                // Keep the familiar cyan information glyph on the copper context card.
                Image infoGlyph = contextInfo.transform.Find("ActionIcon").GetComponent<Image>();
                infoGlyph.sprite = DLWPhoneHudStyle.GetIcon("info", simple: true);
                infoGlyph.color = Cyan;
                contextSubtitle.fontSizeMin = 23f;
                contextSubtitle.fontSizeMax = 29f;
                contextSubtitle.textWrappingMode = TextWrappingModes.Normal;
            }
            LayoutContextClose();
            SetContextCloseVisible(false);
            LayoutContextActions();
            BuildSector34OwnedShipPlaque(panel.rectTransform);
            contextRoot.SetActive(false);
        }

        private void BuildSector34OwnedShipPlaque(RectTransform parent)
        {
            const string resourceRoot = "DynastyLegacy/UI/SlumsShipPlaqueV05/";
            Sprite frameSprite = global::DownloadedResources.Load<Sprite>(resourceRoot + "frame");
            Sprite infoSprite = global::DownloadedResources.Load<Sprite>(resourceRoot + "info");
            Sprite closeSprite = global::DownloadedResources.Load<Sprite>(resourceRoot + "close");
            sector34ShipPlaqueAvailable = frameSprite != null && infoSprite != null && closeSprite != null;

            Image frame = new GameObject("Sector34OwnedShipPlaque", typeof(RectTransform), typeof(Image),
                typeof(AspectRatioFitter)).GetComponent<Image>();
            frame.transform.SetParent(parent, false);
            sector34ShipPlaqueRoot = frame.gameObject;
            DLWMarketUi.Stretch(frame.rectTransform, Vector2.zero, Vector2.zero);
            frame.sprite = frameSprite;
            frame.type = Image.Type.Simple;
            frame.preserveAspect = true;
            frame.color = Color.white;
            frame.raycastTarget = true;
            AspectRatioFitter aspect = frame.GetComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1024f / 280f;

            Image emblem = new GameObject("SectorEmblem", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            emblem.transform.SetParent(frame.transform, false);
            emblem.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_reputation_emblem_v7");
            emblem.type = Image.Type.Simple;
            emblem.preserveAspect = true;
            emblem.color = Color.white;
            emblem.raycastTarget = false;
            DLWMarketUi.SetAnchors(emblem.rectTransform,
                new Vector2(18f / 1024f, 24f / 280f), new Vector2(230f / 1024f, 256f / 280f));

            sector34ShipPlaqueTitle = DLWObjectWindowUi.Label(frame.rectTransform, "ShipName", string.Empty, 48f,
                new Vector2(248f / 1024f, 206f / 280f), new Vector2(936f / 1024f, 264f / 280f));
            sector34ShipPlaqueTitle.fontStyle = FontStyles.Bold;
            sector34ShipPlaqueTitle.alignment = TextAlignmentOptions.MidlineLeft;
            sector34ShipPlaqueTitle.color = new Color(230f / 255f, 191f / 255f, 125f / 255f, 1f);
            sector34ShipPlaqueTitle.enableAutoSizing = true;
            sector34ShipPlaqueTitle.fontSizeMin = 30f;
            sector34ShipPlaqueTitle.fontSizeMax = 48f;
            sector34ShipPlaqueTitle.textWrappingMode = TextWrappingModes.NoWrap;
            sector34ShipPlaqueTitle.overflowMode = TextOverflowModes.Ellipsis;
            sector34ShipPlaqueTitle.raycastTarget = false;

            sector34ShipPlaqueStatus = DLWObjectWindowUi.Label(frame.rectTransform, "ShipStatus", string.Empty, 36f,
                new Vector2(248f / 1024f, 130f / 280f), new Vector2(936f / 1024f, 184f / 280f));
            sector34ShipPlaqueStatus.alignment = TextAlignmentOptions.MidlineLeft;
            sector34ShipPlaqueStatus.color = new Color(200f / 255f, 203f / 255f, 189f / 255f, 1f);
            sector34ShipPlaqueStatus.enableAutoSizing = true;
            sector34ShipPlaqueStatus.fontSizeMin = 34f;
            sector34ShipPlaqueStatus.fontSizeMax = 36f;
            sector34ShipPlaqueStatus.textWrappingMode = TextWrappingModes.NoWrap;
            sector34ShipPlaqueStatus.overflowMode = TextOverflowModes.Ellipsis;
            sector34ShipPlaqueStatus.raycastTarget = false;

            sector34ShipPlaqueBody = DLWObjectWindowUi.Label(frame.rectTransform, "ShipStats", string.Empty, 40f,
                new Vector2(248f / 1024f, 24f / 280f), new Vector2(936f / 1024f, 130f / 280f));
            sector34ShipPlaqueBody.alignment = TextAlignmentOptions.MidlineLeft;
            sector34ShipPlaqueBody.color = new Color(210f / 255f, 222f / 255f, 214f / 255f, 1f);
            sector34ShipPlaqueBody.enableAutoSizing = true;
            sector34ShipPlaqueBody.fontSizeMin = 36f;
            sector34ShipPlaqueBody.fontSizeMax = 40f;
            sector34ShipPlaqueBody.textWrappingMode = TextWrappingModes.Normal;
            sector34ShipPlaqueBody.overflowMode = TextOverflowModes.Ellipsis;
            sector34ShipPlaqueBody.raycastTarget = false;

            sector34ShipPlaqueInfo = CreateSector34PlaqueButton(frame.rectTransform, "Information", infoSprite,
                new Vector2(0f, .5f), -1f, OpenInfo);
            sector34ShipPlaqueClose = CreateSector34PlaqueButton(frame.rectTransform, "Close", closeSprite,
                new Vector2(1f, .5f), 1f, CloseContext);
            LayoutSector34ShipPlaqueSideButtons();
            frame.transform.SetAsFirstSibling();
            sector34ShipPlaqueRoot.SetActive(false);
        }

        private static Button CreateSector34PlaqueButton(RectTransform parent, string objectName, Sprite sprite,
            Vector2 anchor, float side, UnityEngine.Events.UnityAction action)
        {
            Image image = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.color = Color.white;
            image.raycastTarget = true;
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = anchor;
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.rectTransform.sizeDelta = new Vector2(120f, 120f);
            image.rectTransform.anchoredPosition = new Vector2(side * 52f, 0f);
            Button button = image.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, .92f, .72f, 1f);
            colors.pressedColor = new Color(.82f, .69f, .48f, 1f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(.45f, .45f, .45f, .7f);
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        private void LayoutSector34ShipPlaqueSideButtons()
        {
            if (sector34ShipPlaqueInfo == null || sector34ShipPlaqueClose == null) return;
            float safeWidth = layer != null && layer.rect.width > 1f
                ? layer.rect.width : Mathf.Max(1f, Screen.safeArea.width);
            float safeHeight = layer != null && layer.rect.height > 1f
                ? layer.rect.height : Mathf.Max(1f, Screen.safeArea.height);
            float size = Mathf.Clamp(Mathf.Min(safeWidth, safeHeight) * .11f, 112f, 120f);
            float offset = size * .5f - 8f;
            RectTransform infoRect = sector34ShipPlaqueInfo.image.rectTransform;
            RectTransform closeRect = sector34ShipPlaqueClose.image.rectTransform;
            infoRect.sizeDelta = closeRect.sizeDelta = new Vector2(size, size);
            infoRect.anchoredPosition = new Vector2(-offset, 0f);
            closeRect.anchoredPosition = new Vector2(offset, 0f);
        }

        private static bool UsesSector34OwnedShipPlaque(DLWWorldInteractionTarget target)
        {
            if (target == null || target.Kind != DLWInteractionTargetKind.Npc) return false;
            return target.TargetId == "last-light-freighter-bobo" ||
                target.TargetId == "thieves-water-hauler-ren-tar" ||
                target.TargetId == "shadow-smuggler-3401";
        }

        private void SetSector34OwnedShipPlaque(bool active)
        {
            bool resolved = active && sector34ShipPlaqueAvailable && sector34ShipPlaqueRoot != null;
            sector34ShipPlaqueActive = resolved;
            if (sector34ShipPlaqueRoot != null) sector34ShipPlaqueRoot.SetActive(resolved);
            if (contextPanelImage != null) contextPanelImage.enabled = !resolved;
            // Hiding the parent Image does not hide its legacy child Graphic.
            // Never let that old glass layer cover the authored ship plaque.
            if (SlumsContext && contextPanelRect != null)
                contextPanelRect.Find("GlassSurface")?.gameObject.SetActive(false);
            if (contextTitle != null) contextTitle.gameObject.SetActive(!resolved);
            if (contextSubtitle != null) contextSubtitle.gameObject.SetActive(!resolved);
            if (sector34GenericEmblem != null) sector34GenericEmblem.SetActive(!resolved);
            if (contextPanelRect != null)
                DLWMarketUi.SetAnchors(contextPanelRect,
                    resolved ? new Vector2(.225f, .62f) : new Vector2(.25f, .65f),
                    resolved ? new Vector2(.775f, .91f) : new Vector2(.75f, .88f));

            if (contextStatus != null)
                DLWMarketUi.SetAnchors(contextStatus.rectTransform,
                    resolved ? new Vector2(.08f, -.65f) : new Vector2(.06f, .035f),
                    resolved ? new Vector2(.92f, -.45f) : new Vector2(.94f, .17f));
            if (!resolved && contextQuest != null) PlaceContextAction(contextQuest, .44f, .12f);
            LayoutContextActions();
            LayoutSector34ShipPlaqueActions();
            SetContextCloseVisible(contextRoot != null && contextRoot.activeSelf);
            RefreshSector34ShipPlaqueText();
        }

        private void RefreshSector34ShipPlaqueText()
        {
            if (!sector34ShipPlaqueActive) return;
            if (sector34ShipPlaqueTitle != null && contextTitle != null)
                sector34ShipPlaqueTitle.text = contextTitle.text;
            if (contextSubtitle == null) return;
            string body = contextSubtitle.text ?? string.Empty;
            int split = body.IndexOf('\n');
            if (sector34ShipPlaqueStatus != null)
                sector34ShipPlaqueStatus.text = split >= 0 ? body.Substring(0, split) : body;
            if (sector34ShipPlaqueBody != null)
                sector34ShipPlaqueBody.text = split >= 0 ? body.Substring(split + 1) : string.Empty;
        }

        private void LayoutSector34ShipPlaqueActions()
        {
            if (!sector34ShipPlaqueActive) return;
            Button[] actions = { contextQuest, contextPrimary, contextSocial, contextMeet, contextAttack };
            int count = 0;
            for (int i = 0; i < actions.Length; i++)
                if (actions[i] != null && actions[i].gameObject.activeSelf) count++;
            if (count == 0) return;

            const float width = .12f;
            const float gap = .025f;
            float total = count * width + (count - 1) * gap;
            float left = .5f - total * .5f;
            for (int i = 0; i < actions.Length; i++)
            {
                Button action = actions[i];
                if (action == null || !action.gameObject.activeSelf) continue;
                DLWMarketUi.SetAnchors((RectTransform)action.transform.parent,
                    new Vector2(left, -.42f), new Vector2(left + width, -.04f));
                left += width + gap;
            }
        }

        private static void ConfigureContextIcon(Button button, string key, Color color)
        {
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                label.gameObject.SetActive(false);
            RectTransform slot = new GameObject(button.name + "Slot", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(button.transform.parent, false);
            button.transform.SetParent(slot, false);
            var square = button.gameObject.AddComponent<AspectRatioFitter>();
            square.aspectRatio = 1f;
            square.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            DLWPhoneHudStyle.ApplyGlass(button.image);
            Image icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, key, color, 42f, 0f, "ActionIcon");
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.22f, .22f), new Vector2(.78f, .78f));
            icon.raycastTarget = false;
        }

        private void LayoutContextActions()
        {
            bool playerContext = selectedTarget != null && selectedTarget.Kind == DLWInteractionTargetKind.Player;
            if (playerContext)
            {
                Button[] playerActions = { contextInfo, contextPrimary, contextMeet, contextAttack };
                int visibleCount = 0;
                for (int i = 0; i < playerActions.Length; i++)
                    if (playerActions[i] != null && playerActions[i].gameObject.activeSelf && !(SlumsContext && playerActions[i] == contextInfo)) visibleCount++;
                if (visibleCount > 0)
                {
                    float playerActionWidth = visibleCount <= 3 ? .16f : .13f;
                    float gap = visibleCount <= 3 ? .04f : .025f;
                    float total = visibleCount * playerActionWidth + (visibleCount - 1) * gap;
                    float left = .5f - total * .5f;
                    for (int i = 0; i < playerActions.Length; i++)
                    {
                        Button action = playerActions[i];
                        if (action == null || !action.gameObject.activeSelf || (SlumsContext && action == contextInfo)) continue;
                        PlaceContextAction(action, left, playerActionWidth);
                        left += playerActionWidth + gap;
                    }
                    return;
                }
            }

            if (contextInfo != null && !SlumsContext)
                PlaceContextAction(contextInfo, .06f, .12f);
            const float width = .12f;
            int count = (contextPrimary.gameObject.activeSelf ? 1 : 0) +
                (contextSocial.gameObject.activeSelf ? 1 : 0) + (contextAttack.gameObject.activeSelf ? 1 : 0) +
                (contextMeet != null && contextMeet.gameObject.activeSelf ? 1 : 0);
            int index = 0;
            if (contextPrimary.gameObject.activeSelf) PlaceOtherAction(contextPrimary);
            if (contextSocial.gameObject.activeSelf) PlaceOtherAction(contextSocial);
            if (contextMeet != null && contextMeet.gameObject.activeSelf) PlaceOtherAction(contextMeet);
            if (contextAttack.gameObject.activeSelf) PlaceOtherAction(contextAttack);

            void PlaceOtherAction(Button button)
            {
                float left = contextQuest.gameObject.activeSelf
                    ? .32f + (index == 0 ? 0f : (index + 1) * width)
                    : .5f - count * width * .5f + index * width;
                PlaceContextAction(button, left, width);
                index++;
            }
        }

        private static void PlaceContextAction(Button button, float left, float width)
        {
            DLWMarketUi.SetAnchors((RectTransform)button.transform.parent,
                new Vector2(left + .01f,.20f), new Vector2(left + width - .01f,.52f));
        }

        private void LayoutContextClose()
        {
            if (layer == null || contextPanelRect == null || contextCloseSlot == null)
                return;
            if (sector34ShipPlaqueActive) LayoutSector34ShipPlaqueSideButtons();
            float safeWidth = layer.rect.width > 1f ? layer.rect.width : Mathf.Max(1f, Screen.safeArea.width);
            float safeHeight = layer.rect.height > 1f ? layer.rect.height : Mathf.Max(1f, Screen.safeArea.height);
            float size = Mathf.Clamp(Mathf.Min(safeWidth, safeHeight) * .095f, 76f, 96f);
            float gap = Mathf.Clamp(safeWidth * .008f, 8f, 16f);
            float panelRight = safeWidth * contextPanelRect.anchorMax.x + contextPanelRect.offsetMax.x;
            float centerX = Mathf.Min(safeWidth - size * .5f - 4f, panelRight + gap + size * .5f);
            float centerY = safeHeight * (contextPanelRect.anchorMin.y + contextPanelRect.anchorMax.y) * .5f;
            contextCloseSlot.anchorMin = Vector2.zero;
            contextCloseSlot.anchorMax = Vector2.zero;
            contextCloseSlot.pivot = new Vector2(.5f, .5f);
            contextCloseSlot.anchoredPosition = new Vector2(centerX, centerY);
            contextCloseSlot.sizeDelta = new Vector2(size, size);
            if(SlumsContext && contextInfo != null)
            {
                var infoSlot=(RectTransform)contextInfo.transform.parent;
                infoSlot.SetParent(layer,false);
                infoSlot.anchorMin=infoSlot.anchorMax=Vector2.zero;
                infoSlot.pivot=new Vector2(.5f,.5f);
                float panelLeft=safeWidth*contextPanelRect.anchorMin.x+contextPanelRect.offsetMin.x;
                infoSlot.anchoredPosition=new Vector2(Mathf.Max(size*.5f+4f,panelLeft-gap-size*.5f),centerY);
                infoSlot.sizeDelta=new Vector2(size,size);
                infoSlot.gameObject.SetActive(contextRoot != null && contextRoot.activeSelf &&
                    !sector34ShipPlaqueActive);
                DLWMarketUi.SetAnchors(contextTitle.rectTransform,new Vector2(.23f,.64f),new Vector2(.95f,.91f));
                DLWMarketUi.SetAnchors(contextSubtitle.rectTransform,new Vector2(.23f,.18f),new Vector2(.95f,.65f));
            }
        }

        private void SetContextCloseVisible(bool visible)
        {
            if (contextCloseSlot != null)
                contextCloseSlot.gameObject.SetActive(visible && !sector34ShipPlaqueActive);
            if (contextInfo != null)
                contextInfo.transform.parent.gameObject.SetActive(visible && !sector34ShipPlaqueActive);
            if (sector34ShipPlaqueInfo != null)
                sector34ShipPlaqueInfo.gameObject.SetActive(visible && sector34ShipPlaqueActive);
            if (sector34ShipPlaqueClose != null)
                sector34ShipPlaqueClose.gameObject.SetActive(visible && sector34ShipPlaqueActive);
        }

        private void BuildInfo(RectTransform parent)
        {
            Image panel = DLWMarketUi.CreatePanel(parent, "InteractionInfo", Dark, Cyan);
            if(SlumsContext)
            {
                panel.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
                DLWPhoneHudStyle.GlassPanel(panel,28f);
            }
            panel.raycastTarget = true;
            infoRoot = panel.gameObject;
            DLWMarketUi.SetAnchors(panel.rectTransform, new Vector2(0.30f, 0.43f), new Vector2(0.70f, 0.91f));
            infoTitle = DLWMarketUi.CreateText(panel.rectTransform, "Title", string.Empty, 24f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(infoTitle.rectTransform, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.95f));
            infoTitle.color = Cyan;
            infoSubtitle = DLWMarketUi.CreateText(panel.rectTransform, "Subtitle", string.Empty, 15f,
                FontStyles.Normal, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(infoSubtitle.rectTransform, new Vector2(0.07f, 0.73f), new Vector2(0.93f, 0.82f));
            infoSubtitle.color = new Color(0.72f, 0.86f, 0.9f, 1f);
            contextDescription = DLWMarketUi.CreateText(panel.rectTransform, "Description", string.Empty, 14f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            DLWMarketUi.SetAnchors(contextDescription.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.70f));
            contextDescription.color = new Color(0.82f, 0.88f, 0.9f, 1f);
            contextHealth = DLWMarketUi.CreateText(panel.rectTransform, "Health", string.Empty, 14f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(contextHealth.rectTransform, new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.39f));
            contextHealth.color = Gold;
            Image healthBackground = DLWMarketUi.CreateImage(panel.rectTransform, "HealthBar",
                new Color(0.16f, 0.025f, 0.02f, 0.95f));
            contextHealthRoot = healthBackground.rectTransform;
            DLWMarketUi.SetAnchors(contextHealthRoot, new Vector2(0.08f, 0.27f), new Vector2(0.92f, 0.32f));
            Image healthFill = DLWMarketUi.CreateImage(contextHealthRoot, "Fill",
                new Color(0.25f, 0.95f, 0.42f, 1f));
            contextHealthFill = healthFill.rectTransform;
            DLWMarketUi.Stretch(contextHealthFill, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            Button back = DLWMarketUi.CreateButton(panel.rectTransform, "Back", "НАЗАД",
                new Color(0.025f, 0.15f, 0.2f, 1f), Cyan, CloseInfo, 16f);
            infoBack = back;
            ConfigureInfoBackButton();
            infoClose = DLWMarketUi.CreateButton(panel.rectTransform, "Close", "×",
                new Color(0.28f, 0.06f, 0.045f, 1f), Red, CloseContext, 20f);
            ConfigureContextIcon(infoClose, "close", Red);
            infoCloseSlot = infoClose.transform.parent as RectTransform;
            imperialProfileView = new DLWImperialNpcProfileView(panel.rectTransform);
            back.transform.SetAsLastSibling();
            infoCloseSlot.SetAsLastSibling();
            infoRoot.SetActive(false);
        }

        private void ConfigureInfoBackButton()
        {
            if (infoBack == null || infoBack.image == null)
                return;
            DLWPhoneHudStyle.ApplyGlass(infoBack.image);
            TMP_Text label = infoBack.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.gameObject.SetActive(true);
                label.text = GameLocalization.Text("common.back").ToUpperInvariant();
                label.alignment = TextAlignmentOptions.Center;
                DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(.28f,.10f), new Vector2(.92f,.90f));
            }
            Image icon = DLWPhoneHudStyle.Icon(infoBack.image.rectTransform, "back", Cyan, 30f, 0f, "BackIcon");
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.08f,.25f), new Vector2(.25f,.75f));
            icon.raycastTarget = false;
        }

        private void BuildBarter(RectTransform parent)
        {
            barterView = DLWBarterWindowView.Create(parent, SendOffer, () => Respond(true),
                () => Respond(false), ConfirmTrade, CancelTrade);
            barterRoot = barterView.gameObject;
            barterStatus = barterView.Status;
        }

        private void BuildOfferCard(RectTransform parent, bool own)
        {
            float left = own ? 0f : 0.51f;
            float right = own ? 0.49f : 1f;
            Image card = DLWMarketUi.CreatePanel(parent, own ? "OwnOffer" : "OtherOffer", Panel, own ? Green : Cyan);
            DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(left, 0f), new Vector2(right, 1f));
            TMP_Text title = DLWMarketUi.CreateText(card.rectTransform, "Title",
                own ? "ВАШЕ ПРЕДЛОЖЕНИЕ" : "ПРЕДЛОЖЕНИЕ ПАРТНЁРА", 20f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(title.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.97f));
            title.color = own ? Green : Cyan;
            for (int i = 0; i < DLWSalvageInventoryState.SlotCount; i++)
            {
                int captured = i;
                float top = 0.84f - i * 0.145f;
                if (own)
                {
                    ownSlotButtons[i] = DLWMarketUi.CreateButton(card.rectTransform, "CargoSlot_" + i, string.Empty,
                        new Color(0.025f, 0.09f, 0.09f, 1f), Green, () => ToggleCargoSlot(captured), 15f);
                    DLWMarketUi.SetAnchors(ownSlotButtons[i].image.rectTransform,
                        new Vector2(0.08f, top - 0.105f), new Vector2(0.92f, top));
                    ownSlotLabels[i] = ownSlotButtons[i].GetComponentInChildren<TMP_Text>();
                }
                else
                {
                    Image slot = DLWMarketUi.CreatePanel(card.rectTransform, "OfferSlot_" + i,
                        new Color(0.02f, 0.07f, 0.085f, 1f), Cyan);
                    DLWMarketUi.SetAnchors(slot.rectTransform, new Vector2(0.08f, top - 0.105f), new Vector2(0.92f, top));
                    otherSlotLabels[i] = DLWMarketUi.CreateText(slot.rectTransform, "Label", "ПУСТО", 15f,
                        FontStyles.Bold, TextAlignmentOptions.Center);
                    DLWMarketUi.Stretch(otherSlotLabels[i].rectTransform, new Vector2(6f, 4f), new Vector2(-6f, -4f));
                    otherSlotLabels[i].color = Cyan;
                }
            }
            TMP_Text solarLabel = DLWMarketUi.CreateText(card.rectTransform, "SolarLabel", "SOL В СДЕЛКЕ", 15f,
                FontStyles.Bold, TextAlignmentOptions.Left);
            DLWMarketUi.SetAnchors(solarLabel.rectTransform, new Vector2(0.08f, 0.12f), new Vector2(0.44f, 0.22f));
            solarLabel.color = Gold;
            if (own)
            {
                solarInput = CreateIntegerInput(card.rectTransform);
                DLWMarketUi.SetAnchors(solarInput.GetComponent<RectTransform>(), new Vector2(0.46f, 0.12f), new Vector2(0.92f, 0.22f));
                solarInput.onEndEdit.AddListener(UpdateSolarOffer);
                ownConfirmed = DLWMarketUi.CreateText(card.rectTransform, "Confirmed", string.Empty, 15f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.SetAnchors(ownConfirmed.rectTransform, new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.1f));
            }
            else
            {
                otherSolars = DLWMarketUi.CreateText(card.rectTransform, "Solars", "0 SOL", 22f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.SetAnchors(otherSolars.rectTransform, new Vector2(0.46f, 0.12f), new Vector2(0.92f, 0.22f));
                otherSolars.color = Gold;
                otherConfirmed = DLWMarketUi.CreateText(card.rectTransform, "Confirmed", string.Empty, 15f,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                DLWMarketUi.SetAnchors(otherConfirmed.rectTransform, new Vector2(0.08f, 0.025f), new Vector2(0.92f, 0.1f));
            }
        }

        private void OpenContext(DLWWorldInteractionTarget target)
        {
            // Clear notifications must terminate here, including while observing a contract.
            if (target == null)
            {
                contextRoot?.SetActive(false);
                infoRoot?.SetActive(false);
                SetContextCloseVisible(false);
                selectedTarget = null;
                contextSuspendedForStation = false;
                contextActionMessage = string.Empty;
                return;
            }
            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                CloseContext();
                return;
            }
            if (contextRoot == null || barterRoot == null || barterRoot.activeSelf) return;
            selectedTarget = target;
            contextActionMessage = string.Empty;
            const string imperialPatrol = "ИМПЕРСКИЙ ПАТРУЛЬ";
            string title = target.DisplayName;
            contextTitle.text = title.StartsWith(imperialPatrol, StringComparison.OrdinalIgnoreCase)
                ? GameLocalization.Text("dlw.ship.context.imperial_patrol") + title.Substring(imperialPatrol.Length)
                : title;
            contextSubtitle.text = target.Subtitle == "ИМПЕРСКИЙ ФЛОТ СОЛАРИСА"
                ? GameLocalization.Text("dlw.ship.context.imperial_fleet") : target.Subtitle;
            contextStatus.text = string.Empty;
            SetSector34OwnedShipPlaque(UsesSector34OwnedShipPlaque(target));
            infoRoot?.SetActive(false);
            if (DLWStationEntryRuntime.HasActiveStationPresentation)
            {
                contextSuspendedForStation = true;
                contextRoot.SetActive(false);
                SetContextCloseVisible(false);
                return;
            }
            contextRoot.SetActive(true);
            contextRoot.transform.SetAsLastSibling();
            LayoutContextClose();
            SetContextCloseVisible(true);
            RefreshContextAvailability();
        }

        private void RefreshContextAvailability()
        {
            if (selectedTarget == null || contextPrimary == null || contextAttack == null) return;
            float distance = playerRect != null && selectedTarget.PositionRoot != null
                ? Vector2.Distance(playerRect.anchoredPosition, selectedTarget.PositionRoot.anchoredPosition) : float.MaxValue;
            if(selectedTarget.TargetId == "last-light-freighter-bobo")
            {
                var freighter = DLWBoboTavernLogisticsRuntime.LastKnown;
                contextSubtitle.text = selectedTarget.Subtitle + "\n" + DLWBoboTavernLogisticsRuntime.ShipText(freighter);
            }
            if (selectedTarget.TargetId == "thieves-water-hauler-ren-tar")
            {
                var freighter = DLWThievesWaterRuntime.Current;
                contextSubtitle.text = DLWThievesWaterRuntime.StatusText(freighter) + "\n" +
                    DLWThievesWaterRuntime.ShipText(freighter);
            }
            bool attackVisible = DLWPlayerCombatRuntime.IsCombatMode;
            bool attackable = attackVisible && DLWPlayerCombatRuntime.IsAttackable(selectedTarget);
            contextAttack.gameObject.SetActive(attackVisible);
            contextAttack.interactable = attackable && distance <= DLWPlayerCombatRuntime.MaximumRange;
            RefreshContextSocialAvailability();
            contextPrimary.gameObject.SetActive(selectedTarget.Kind == DLWInteractionTargetKind.Player ||
                selectedTarget.PrimaryAction != null);
            contextInfo.gameObject.SetActive(selectedTarget.OpenCustomInfo != null ||
                selectedTarget.Kind == DLWInteractionTargetKind.Npc || !string.IsNullOrWhiteSpace(selectedTarget.Description));
            contextQuest.gameObject.SetActive(selectedTarget.OpenQuest != null);
            contextQuest.interactable = distance <= 700f;
            bool remotePlayer = selectedTarget.Kind == DLWInteractionTargetKind.Player && !string.IsNullOrEmpty(selectedTarget.RemoteCharacterId);
            string contactPublicId = string.IsNullOrEmpty(selectedTarget.RemoteOwnerPublicId) ? selectedTarget.TargetId : selectedTarget.RemoteOwnerPublicId;
            var contact = remotePlayer ? DLWPlayerAcquaintancesRuntime.Find(contactPublicId, selectedTarget.RemoteCharacterId) : null;
            contextMeet.gameObject.SetActive(remotePlayer);
            contextMeetPlus.gameObject.SetActive(contact != null && !contact.isFriend);
            if (remotePlayer)
            {
                contextTitle.text = DLWPlayerAcquaintancesRuntime.StatusName(contact != null ? DLWPlayerAcquaintancesRuntime.DisplayName(contact) : selectedTarget.DisplayName, selectedTarget.RemoteControlState);
                contextSubtitle.text = string.IsNullOrEmpty(contact?.dynastyName) ? string.Empty : GameLocalization.Format("dlw.contact.dynasty",contact.dynastyName);
                contextSubtitle.gameObject.SetActive(!string.IsNullOrEmpty(contextSubtitle.text));
                contextInfo.gameObject.SetActive(contact != null);
                var profileIcon = contextInfo.transform.Find("ActionIcon")?.GetComponent<Image>();
                if (profileIcon != null) profileIcon.sprite = DLWPhoneHudStyle.GetIcon("profile");
                var meetIcon = contextMeet.transform.Find("ActionIcon")?.GetComponent<Image>();
                if (meetIcon != null) meetIcon.sprite = DLWPhoneHudStyle.GetIcon(contact?.isFriend == true ? "check" : "users");
                contextMeet.interactable = contact?.isFriend != true && selectedTarget.CanReceiveContactRequests && distance <= 1800f && !DLWPlayerAcquaintancesRuntime.Busy &&
                    !DLWPlayerAcquaintancesRuntime.IsOutgoing(contactPublicId, selectedTarget.RemoteCharacterId, contact != null ? "friend" : "meet");
            }
            else
            {
                contextSubtitle.gameObject.SetActive(!sector34ShipPlaqueActive);
                var infoGlyph=contextInfo.transform.Find("ActionIcon")?.GetComponent<Image>();
                if (infoGlyph != null)
                {
                    // Match the station action glyph on every refresh, not only during BuildContext.
                    infoGlyph.sprite = DLWPhoneHudStyle.GetIcon("info", simple: true);
                    infoGlyph.color = Cyan;
                }
            }
            if (sector34ShipPlaqueActive)
            {
                contextTitle.gameObject.SetActive(false);
                contextSubtitle.gameObject.SetActive(false);
            }
            LayoutContextActions();
            if (selectedTarget.Kind == DLWInteractionTargetKind.Player)
            {
                contextPrimaryLabel.text = GameLocalization.Text("dlw.player.offer_trade");
                DLWBarterSessionSnapshot session = DLWBarterOnlineRuntime.CurrentSession;
                bool activeSession = session != null && (session.status == "requested" || session.status == "open");
                contextPrimary.interactable = distance <= 1800f &&
                    (!remotePlayer || selectedTarget.CanReceiveContactRequests) && !activeSession && !DLWBarterOnlineRuntime.ActionInFlight;
                contextStatus.text = !string.IsNullOrWhiteSpace(contextActionMessage) ? contextActionMessage :
                    attackVisible && !selectedTarget.PlayerCombatEligible ? "ИГРОК СЕЙЧАС НАХОДИТСЯ В КАПСУЛЕ" :
                    attackVisible && distance > DLWPlayerCombatRuntime.MaximumRange ? "ЦЕЛЬ ВНЕ ДАЛЬНОСТИ АТАКИ" :
                    attackVisible && attackable ? "ЦЕЛЬ ВЫБРАНА · АВТООГОНЬ АКТИВЕН" :
                    distance > 1800f ? GameLocalization.Text("dlw.player.trade_approach") :
                    activeSession ? GameLocalization.Text("dlw.player.trade_busy") :
                    contact != null ? GameLocalization.Text(contact.isFriend ? "dlw.contact.friend" : "dlw.contact.known") : string.Empty;
            }
            else
            {
                contextPrimaryLabel.text = "ВЗАИМОДЕЙСТВОВАТЬ";
                contextPrimary.interactable = selectedTarget.PrimaryAction != null && distance <= 900f;
                contextStatus.text = !string.IsNullOrWhiteSpace(contextActionMessage) ? contextActionMessage :
                    attackVisible && !attackable ? "ЭТУ ЦЕЛЬ НЕЛЬЗЯ АТАКОВАТЬ" :
                    attackVisible && distance > DLWPlayerCombatRuntime.MaximumRange ? "ЦЕЛЬ ВНЕ ДАЛЬНОСТИ АТАКИ" :
                    attackVisible && attackable ? "ЦЕЛЬ ВЫБРАНА · АВТООГОНЬ АКТИВЕН" :
                    distance > 900f && selectedTarget.PrimaryAction != null ? "ПОДЛЕТИТЕ БЛИЖЕ К NPC" : string.Empty;
            }
            LayoutSector34ShipPlaqueActions();
            RefreshSector34ShipPlaqueText();
        }

        private void RequestAcquaintance()
        {
            if (selectedTarget == null || !contextMeet.interactable) return;
            string targetId=selectedTarget.TargetId;
            string publicId = string.IsNullOrEmpty(selectedTarget.RemoteOwnerPublicId) ? targetId : selectedTarget.RemoteOwnerPublicId, characterId = selectedTarget.RemoteCharacterId;
            var known = DLWPlayerAcquaintancesRuntime.Find(publicId, characterId);
            DLWPlayerAcquaintancesRuntime.Request(publicId, characterId, response =>
            {
                if (selectedTarget == null || selectedTarget.TargetId != targetId || selectedTarget.RemoteCharacterId != characterId) return;
                contextActionMessage = GameLocalization.Text(response.success ? "dlw.contact.sent" : "dlw.contact.failed");
                RefreshContextAvailability();
            }, known != null ? "friend" : "meet");
        }

        private void ExecuteContextQuest()
        {
            var quest = selectedTarget?.OpenQuest;
            if (quest == null || !contextQuest.interactable) return;
            CloseContext();
            quest();
        }

        private string ResolveSocialTarget()
        {
            string id = selectedTarget != null ? selectedTarget.SocialCharacterId : null;
            if (string.IsNullOrWhiteSpace(id) || id == DLWOnlineCharacterRosterService.ActiveCharacterId) return null;
            foreach (var character in DLWOnlineCharacterRosterService.Characters)
                if (character != null && character.characterId == id && character.controllable) return id;
            return null;
        }

        private string ResolvePersistentNpcTarget()
        {
            string id = selectedTarget != null ? selectedTarget.PersistentNpcId : null;
            return string.IsNullOrWhiteSpace(id) ? null : id;
        }

        private void RefreshContextSocialAvailability()
        {
            if (contextSocial == null) return;
            bool available = ResolveSocialTarget() != null || ResolvePersistentNpcTarget() != null;
            contextSocial.gameObject.SetActive(available);
            contextSocial.interactable = available && !socialRequestPending;
            if (!string.IsNullOrWhiteSpace(contextActionMessage)) contextStatus.text = contextActionMessage;
        }

        private void ExecuteContextSocial()
        {
            string persistentNpcId = ResolvePersistentNpcTarget();
            if (persistentNpcId != null)
            {
                ExecutePersistentNpcSocial(persistentNpcId);
                return;
            }
            string targetId = ResolveSocialTarget();
            string sourceId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (socialRequestPending || targetId == null || string.IsNullOrWhiteSpace(sourceId)) return;
            string key = sourceId + ":" + targetId;
            if (!socialReceipts.TryGetValue(key, out string receipt))
                socialReceipts[key] = receipt = Guid.NewGuid().ToString("N");
            socialRequestPending = true;
            contextActionMessage = "Организуем встречу…";
            RefreshContextSocialAvailability();
            StartCoroutine(DLWCharacterSocialService.Send(sourceId, targetId, receipt, response =>
            {
                socialRequestPending = false;
                if (response.success)
                {
                    socialReceipts.Remove(key);
                    CloseContext();
                    DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
                }
                else
                {
                    if (response.error != "social-unavailable" && response.error != "character-social-unavailable") socialReceipts.Remove(key);
                    if (ResolveSocialTarget() == targetId)
                    {
                        contextActionMessage = DLWCharacterSwitcherRuntime.SocialMessage(response.error)
                            .Replace("Нажмите «Обновить».", "Повторите попытку.");
                        RefreshContextSocialAvailability();
                    }
                }
            }));
        }

        private void ExecutePersistentNpcSocial(string npcId)
        {
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            if (socialRequestPending || string.IsNullOrWhiteSpace(characterId)) return;
            string key = "world-npc:" + characterId + ":" + npcId;
            if (!socialReceipts.TryGetValue(key, out string receipt))
                socialReceipts[key] = receipt = Guid.NewGuid().ToString("N");
            socialRequestPending = true;
            contextActionMessage = "УСТАНАВЛИВАЕМ ЛИЧНУЮ СВЯЗЬ…";
            RefreshContextSocialAvailability();
            StartCoroutine(DLWWorldNpcSocialService.Talk(npcId, characterId, receipt, response =>
            {
                socialRequestPending = false;
                if (response.success)
                {
                    socialReceipts.Remove(key);
                    string tier = response.relationship?.tier?.title ?? "НЕЗНАКОМЕЦ";
                    int score = response.relationship?.score ?? 0;
                    int friendship = response.relationship?.friendship?.progress ?? 0;
                    contextActionMessage = (response.npc?.displayName ?? "NPC").ToUpperInvariant() + ": " +
                        (response.line ?? string.Empty) + "\nОТНОШЕНИЕ: " + tier + " · " + score +
                        " · ДРУЖБА " + friendship + "%" +
                        (response.reputationDelta > 0 ? " · +" + response.reputationDelta : string.Empty);
                }
                else
                {
                    if (response.error != "npc-social-unavailable") socialReceipts.Remove(key);
                    contextActionMessage = DLWWorldNpcSocialService.ErrorMessage(response.error);
                }
                RefreshContextSocialAvailability();
            }));
        }

        private void OpenInfo()
        {
            if (selectedTarget != null && !string.IsNullOrEmpty(selectedTarget.RemoteCharacterId))
            {
                string ownerId=string.IsNullOrEmpty(selectedTarget.RemoteOwnerPublicId) ? selectedTarget.TargetId : selectedTarget.RemoteOwnerPublicId;
                if (DLWPlayerAcquaintancesRuntime.Find(ownerId, selectedTarget.RemoteCharacterId) != null)
                    DLWContactsPanel.OpenProfile(layer, ownerId, selectedTarget.RemoteCharacterId);
                return;
            }
            if (selectedTarget == null || infoRoot == null) return;
            if (selectedTarget.OpenCustomInfo != null)
            {
                if (selectedTarget.OpenCustomInfo())
                {
                    contextRoot.SetActive(false);
                    SetContextCloseVisible(false);
                }
                return;
            }
            bool imperial = DLWImperialNpcProfile.TryGet(selectedTarget, out DLWImperialNpcProfile profile);
            ConfigureInfoLayout(imperial);
            if (imperial) imperialProfileView.Show(profile, selectedTarget);
            else imperialProfileView.Hide();
            nextProfileValidation = Time.unscaledTime + .5f;
            infoTitle.text = selectedTarget.DisplayName;
            infoSubtitle.text = selectedTarget.Kind == DLWInteractionTargetKind.Player
                ? "ИГРОК  ·  " + selectedTarget.Subtitle : "NPC  ·  " + selectedTarget.Subtitle;
            if (sector34ShipPlaqueActive)
                contextDescription.text = string.IsNullOrWhiteSpace(selectedTarget.ModelName)
                    ? selectedTarget.Description
                    : GameLocalization.Format("dlw.ship.context.model_line", selectedTarget.ModelName,
                        selectedTarget.Description ?? string.Empty);
            else
                contextDescription.text = string.IsNullOrWhiteSpace(selectedTarget.Description)
                    ? "Подробная информация об объекте пока отсутствует."
                    : (string.IsNullOrWhiteSpace(selectedTarget.ModelName)
                        ? string.Empty
                        : "МОДЕЛЬ: " + selectedTarget.ModelName + "\n\n") + selectedTarget.Description;
            contextRoot.SetActive(false);
            SetContextCloseVisible(false);
            infoRoot.SetActive(true);
            infoRoot.transform.SetAsLastSibling();
            RefreshInfo();
        }

        private void ConfigureInfoLayout(bool imperial)
        {
            DLWMarketUi.SetAnchors((RectTransform)infoRoot.transform,
                imperial ? new Vector2(.07f, .10f) : new Vector2(.30f, .43f),
                imperial ? new Vector2(.93f, .92f) : new Vector2(.70f, .91f));
            infoSubtitle.gameObject.SetActive(!imperial);
            contextDescription.gameObject.SetActive(!imperial);
            DLWMarketUi.SetAnchors(infoTitle.rectTransform,
                imperial ? new Vector2(.04f, .88f) : new Vector2(.06f, .82f),
                imperial ? new Vector2(.86f, .97f) : new Vector2(.84f, .95f));
            infoTitle.enableAutoSizing = true; infoTitle.fontSizeMin = 16f; infoTitle.fontSizeMax = 24f;
            DLWMarketUi.SetAnchors(contextHealth.rectTransform,
                imperial ? new Vector2(.41f, .21f) : new Vector2(.08f, .32f),
                imperial ? new Vector2(.94f, .27f) : new Vector2(.92f, .39f));
            DLWMarketUi.SetAnchors(contextHealthRoot,
                imperial ? new Vector2(.41f, .17f) : new Vector2(.08f, .27f),
                imperial ? new Vector2(.94f, .20f) : new Vector2(.92f, .32f));
            ConfigureInfoBackButton();
            DLWMarketUi.SetAnchors(infoBack.image.rectTransform,
                imperial ? new Vector2(.39f, .035f) : new Vector2(.36f, .06f),
                imperial ? new Vector2(.61f, .13f) : new Vector2(.64f, .18f));
            if (infoCloseSlot != null)
            {
                DLWMarketUi.SetAnchors(infoCloseSlot,
                    imperial ? new Vector2(.90f, .89f) : new Vector2(.875f, .835f),
                    imperial ? new Vector2(.965f, .97f) : new Vector2(.96f, .95f));
                infoCloseSlot.SetAsLastSibling();
            }
        }

        private void RefreshInfo()
        {
            if (selectedTarget == null || contextHealthRoot == null || contextHealth == null) return;
            if (imperialProfileView != null && imperialProfileView.Visible && Time.unscaledTime >= nextProfileValidation)
            {
                nextProfileValidation = Time.unscaledTime + .5f;
                if (!DLWImperialNpcProfile.TryGet(selectedTarget, out _))
                {
                    imperialProfileView.Hide();
                    CloseInfo();
                    return;
                }
            }
            IDLWCombatTarget combatTarget = ResolveCombatTarget(selectedTarget.PositionRoot);
            DLWOnlineFuelTransportSnapshot transport = null;
            int transportId = DLWImperialNpcProfile.TransportShipId(selectedTarget);
            if (transportId > 0) DLWOnlineFuelTransportRuntime.TryGet(transportId, out transport);
            bool showHealth = (combatTarget != null || transport != null) &&
                (imperialProfileView == null || !imperialProfileView.Visible || imperialProfileView.ShowingShip);
            contextHealthRoot.gameObject.SetActive(showHealth);
            contextHealth.gameObject.SetActive(showHealth);
            if (!showHealth) return;
            float current = Mathf.Max(0f, combatTarget != null ? combatTarget.CurrentHealth : transport.Health);
            float maximum = Mathf.Max(1f, combatTarget != null ? combatTarget.MaximumHealth : transport.MaximumHealth);
            float ratio = Mathf.Clamp01(current / maximum);
            contextHealth.text = "КОРПУС: " + Mathf.CeilToInt(current) + " / " + Mathf.CeilToInt(maximum) + " HP";
            contextHealthFill.anchorMin = Vector2.zero;
            contextHealthFill.anchorMax = new Vector2(ratio, 1f);
            contextHealthFill.offsetMin = new Vector2(2f, 2f);
            contextHealthFill.offsetMax = new Vector2(-2f, -2f);
            Image fillImage = contextHealthFill.GetComponent<Image>();
            if (fillImage != null) fillImage.color = Color.Lerp(Red, Green, ratio);
        }

        private void CloseInfo()
        {
            infoRoot?.SetActive(false);
            if (selectedTarget == null || contextRoot == null) return;
            contextRoot.SetActive(true);
            contextRoot.transform.SetAsLastSibling();
            LayoutContextClose();
            SetContextCloseVisible(true);
            RefreshContextAvailability();
        }

        private static IDLWCombatTarget ResolveCombatTarget(RectTransform root)
        {
            if (root == null) return null;
            MonoBehaviour[] behaviours = root.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
                if (behaviours[i] is IDLWCombatTarget target) return target;
            return null;
        }

        private void ExecuteContextAttack()
        {
            DLWWorldInteractionTarget target = selectedTarget;
            if (target == null || !DLWPlayerCombatRuntime.IsAttackable(target))
                return;
            CloseContext();
            DLWPlayerCombatRuntime.TryBeginAttack(target);
        }

        private void ExecuteContextPrimary()
        {
            if (selectedTarget == null) return;
            if (selectedTarget.Kind == DLWInteractionTargetKind.Npc)
            {
                Action action = selectedTarget.PrimaryAction;
                CloseContext();
                action?.Invoke();
                return;
            }
            contextPrimary.interactable = false;
            contextActionMessage = "ОТПРАВКА ТОРГОВОГО ЗАПРОСА...";
            contextStatus.text = contextActionMessage;
            if (!DLWBarterOnlineRuntime.RequestTrade(selectedTarget.TargetId, FinishContextRequest))
                FinishContextRequest(false, "request-not-started");
        }

        private void FinishContextRequest(bool accepted, string error)
        {
            if (accepted) CloseContext();
            else
            {
                contextActionMessage = ResolveError(error);
                contextStatus.text = contextActionMessage;
                RefreshContextAvailability();
            }
        }

        private void CloseContext()
        {
            DLWWorldInteractionTarget previousTarget = selectedTarget;
            selectedTarget = null;
            contextSuspendedForStation = false;
            contextActionMessage = string.Empty;
            contextRoot?.SetActive(false);
            SetContextCloseVisible(false);
            infoRoot?.SetActive(false);
            DLWWorldInteractionSelection.Clear(previousTarget);
        }

        private void RefreshBarter()
        {
            if (barterRoot == null) return;
            DLWBarterSessionSnapshot session = DLWBarterOnlineRuntime.CurrentSession;
            if (session == null)
            {
                barterRoot.SetActive(false);
                RestoreControls();
                return;
            }
            bool terminal = session.status != "requested" && session.status != "open";
            if (terminal && session.sessionId == dismissedSessionId)
            {
                barterRoot.SetActive(false);
                RestoreControls();
                return;
            }
            CloseContext();
            CaptureControls();
            barterRoot.SetActive(true);
            barterRoot.transform.SetAsLastSibling();
            if (renderedBarterSession != session.sessionId) { renderedBarterSession=session.sessionId;barterActionError=string.Empty; }
            if (barterView != null)
            {
                string error = !string.IsNullOrEmpty(barterActionError) ? barterActionError :
                    string.IsNullOrWhiteSpace(DLWBarterOnlineRuntime.LastError) ? "" : ResolveError(DLWBarterOnlineRuntime.LastError);
                barterView.Render(session, error);
                return;
            }
            string partner = DLWPlayerAcquaintancesRuntime.Find(session.otherPublicPlayerId, session.otherCharacterId)?.name
                ?? GameLocalization.Text("dlw.player.stranger");
            barterTitle.text = GameLocalization.Format("dlw.player.trade_title", partner);
            bool requested = session.status == "requested";
            bool open = session.status == "open";
            tradeContent.SetActive(open);
            acceptButton.gameObject.SetActive(requested && !session.isRequester);
            declineButton.gameObject.SetActive(requested && !session.isRequester);
            confirmButton.gameObject.SetActive(open);
            cancelButton.gameObject.SetActive(true);
            cancelLabel.text = terminal ? "ЗАКРЫТЬ" : "ОТМЕНИТЬ СДЕЛКУ";
            if (requested)
                barterStatus.text = session.isRequester ? "ТОРГОВЫЙ ЗАПРОС ОТПРАВЛЕН  ·  ОЖИДАНИЕ ОТВЕТА"
                    : "ИГРОК ПРЕДЛАГАЕТ ОТКРЫТЬ ОКНО БАРТЕРА";
            else if (session.status == "completed")
                barterStatus.text = "СДЕЛКА ЗАВЕРШЕНА  ·  ОБМЕН ПОДТВЕРЖДЁН СЕРВЕРОМ";
            else if (!open)
                barterStatus.text = session.status == "declined" ? "ТОРГОВЫЙ ЗАПРОС ОТКЛОНЁН"
                    : session.status == "expired" ? "ВРЕМЯ СДЕЛКИ ИСТЕКЛО" : "СДЕЛКА ОТМЕНЕНА";
            else
                barterStatus.text = string.IsNullOrWhiteSpace(DLWBarterOnlineRuntime.LastError)
                    ? "ИЗМЕНЕНИЕ ПРЕДЛОЖЕНИЯ СБРАСЫВАЕТ ОБА ПОДТВЕРЖДЕНИЯ" : ResolveError(DLWBarterOnlineRuntime.LastError);
            if (open) RefreshOffers(session);
        }

        private void RefreshOffers(DLWBarterSessionSnapshot session)
        {
            DLWBarterOfferSnapshot self = session.selfOffer ?? new DLWBarterOfferSnapshot();
            DLWBarterOfferSnapshot other = session.otherOffer ?? new DLWBarterOfferSnapshot();
            for (int i = 0; i < DLWSalvageInventoryState.SlotCount; i++)
            {
                string cargoId = inventory.GetSlotResourceId(i);
                int cargoAmount = inventory.GetSlotAmount(i);
                int offered = self.amounts != null && i < self.amounts.Length ? self.amounts[i] : 0;
                ownSlotLabels[i].text = cargoAmount <= 0 ? "СЛОТ " + (i + 1) + "  ·  ПУСТО"
                    : (offered > 0 ? "В СДЕЛКЕ  ·  " : "ДОБАВИТЬ  ·  ") +
                      DLWSalvageInventoryState.GetResourceDisplayName(cargoId) + "  ×" + cargoAmount;
                ownSlotLabels[i].color = offered > 0 ? Gold : Green;
                ownSlotButtons[i].interactable = cargoAmount > 0 && !session.selfConfirmed && !DLWBarterOnlineRuntime.ActionInFlight;
                string otherId = other.resourceIds != null && i < other.resourceIds.Length ? other.resourceIds[i] : string.Empty;
                int otherAmount = other.amounts != null && i < other.amounts.Length ? other.amounts[i] : 0;
                otherSlotLabels[i].text = otherAmount > 0
                    ? DLWSalvageInventoryState.GetResourceDisplayName(otherId) + "  ×" + otherAmount : "ПУСТО";
            }
            solarInput.SetTextWithoutNotify(Math.Max(0L, self.solars).ToString());
            solarInput.interactable = !session.selfConfirmed && !DLWBarterOnlineRuntime.ActionInFlight;
            otherSolars.text = Math.Max(0L, other.solars) + " SOL";
            ownConfirmed.text = session.selfConfirmed ? "ВЫ ПОДТВЕРДИЛИ" : "ОЖИДАЕТ ВАШЕГО ПОДТВЕРЖДЕНИЯ";
            ownConfirmed.color = session.selfConfirmed ? Green : Gold;
            otherConfirmed.text = session.otherConfirmed ? "ПАРТНЁР ПОДТВЕРДИЛ" : "ПАРТНЁР ПРОВЕРЯЕТ УСЛОВИЯ";
            otherConfirmed.color = session.otherConfirmed ? Green : Cyan;
            confirmButton.interactable = !session.selfConfirmed && !DLWBarterOnlineRuntime.ActionInFlight;
        }

        private void ToggleCargoSlot(int index)
        {
            DLWBarterSessionSnapshot session = DLWBarterOnlineRuntime.CurrentSession;
            if (session == null || session.status != "open" || session.selfConfirmed) return;
            DLWBarterOfferSnapshot offer = (session.selfOffer ?? new DLWBarterOfferSnapshot()).Clone();
            if (offer.resourceIds == null || offer.resourceIds.Length != DLWSalvageInventoryState.SlotCount)
                offer.resourceIds = new string[DLWSalvageInventoryState.SlotCount];
            if (offer.amounts == null || offer.amounts.Length != DLWSalvageInventoryState.SlotCount)
                offer.amounts = new int[DLWSalvageInventoryState.SlotCount];
            if (offer.amounts[index] > 0)
            {
                offer.resourceIds[index] = string.Empty;
                offer.amounts[index] = 0;
            }
            else
            {
                offer.resourceIds[index] = inventory.GetSlotResourceId(index);
                offer.amounts[index] = inventory.GetSlotAmount(index);
            }
            SendOffer(offer);
        }

        private void UpdateSolarOffer(string value)
        {
            DLWBarterSessionSnapshot session = DLWBarterOnlineRuntime.CurrentSession;
            if (session == null || session.status != "open" || session.selfConfirmed) return;
            long.TryParse(value, out long parsed);
            DLWBarterOfferSnapshot offer = (session.selfOffer ?? new DLWBarterOfferSnapshot()).Clone();
            offer.solars = Math.Max(0L, Math.Min(DLWImperialCurrencyService.Solars, parsed));
            SendOffer(offer);
        }

        private void SendOffer(DLWBarterOfferSnapshot offer)
        {
            barterActionError = "";
            barterStatus.text = GameLocalization.Text("dlw.barter.updating");
            if (!DLWBarterOnlineRuntime.UpdateOffer(offer, FinishAction))
                FinishAction(false, "request-not-started");
        }

        private void Respond(bool accept)
        {
            if (DLWBarterOnlineRuntime.ActionInFlight) return;
            if (!DLWBarterOnlineRuntime.Respond(accept, FinishAction)) FinishAction(false, "request-not-started");
        }

        private void ConfirmTrade()
        {
            if (DLWBarterOnlineRuntime.ActionInFlight) return;
            barterStatus.text = GameLocalization.Text("dlw.barter.confirming");
            if (!DLWBarterOnlineRuntime.Confirm(FinishAction)) FinishAction(false, "request-not-started");
        }

        private void CancelTrade()
        {
            if (DLWBarterOnlineRuntime.ActionInFlight) return;
            DLWBarterSessionSnapshot session = DLWBarterOnlineRuntime.CurrentSession;
            if (session != null && session.status != "requested" && session.status != "open")
            {
                dismissedSessionId = session.sessionId;
                barterRoot.SetActive(false);
                RestoreControls();
                return;
            }
            if (!DLWBarterOnlineRuntime.Cancel(FinishAction)) FinishAction(false, "request-not-started");
        }

        private void FinishAction(bool accepted, string error)
        {
            barterActionError = accepted ? "" : ResolveError(error);
            if (!accepted && barterStatus != null) barterStatus.text = barterActionError;
            RefreshBarter();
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

        private static TMP_InputField CreateIntegerInput(Transform parent)
        {
            Image background = DLWMarketUi.CreatePanel(parent, "SolarInput", new Color(0.015f, 0.04f, 0.05f, 1f), Gold);
            background.raycastTarget = true;
            TMP_InputField input = background.gameObject.AddComponent<TMP_InputField>();
            TMP_Text text = DLWMarketUi.CreateText(background.rectTransform, "Text", "0", 20f,
                FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            text.color = Gold;
            input.textViewport = background.rectTransform;
            input.textComponent = text;
            input.contentType = TMP_InputField.ContentType.IntegerNumber;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.characterLimit = 10;
            return input;
        }

        private static string ResolveError(string error)
        {
            switch (string.IsNullOrWhiteSpace(error) ? string.Empty : error.Trim())
            {
                case "Both players must be online in sector 7":
                case "Both players must be online in the same sector":
                case "Both players must be in the same sector": return GameLocalization.Text("dlw.player.trade_same_sector");
                case "Players are too far apart": return GameLocalization.Text("dlw.player.trade_approach");
                case "Player is too far from the test trader": return "ПОДЛЕТИТЕ БЛИЖЕ К ТЕСТОВОМУ ТОРГОВЦУ";
                case "Player must be online in sector 7": return "ТОРГОВЛЯ С ТЕСТОВЫМ ИГРОКОМ ДОСТУПНА В СЕКТОРЕ 7";
                case "One of the players is already trading":
                case "Player is already trading": return GameLocalization.Text("dlw.player.trade_busy");
                case "Offer any cargo resource to the test trader": return "ПОЛОЖИТЕ В СДЕЛКУ ЛЮБОЙ РЕСУРС ИЗ ГРУЗА";
                case "Receiver cargo has no space": return GameLocalization.Text("dlw.barter.cargo_full");
                case "Offered cargo is no longer available":
                case "barter-personal-item-unavailable":
                case "barter-personal-item-instance-conflict": return GameLocalization.Text("dlw.barter.item_unavailable");
                case "barter-personal-item-equipped": return GameLocalization.Text("dlw.barter.unequip");
                case "barter-personal-item-restricted": return GameLocalization.Text("dlw.barter.restricted");
                case "barter-personal-inventory-full": return GameLocalization.Text("dlw.barter.inventory_full");
                case "barter-active-character-changed": return GameLocalization.Text("dlw.barter.character_changed");
                case "Offered SOL is no longer available": return GameLocalization.Text("dlw.home.activity.no_sol");
                case "request-not-started": return GameLocalization.Text("dlw.home.activity.loading");
                case "connection-error": return GameLocalization.Text("dlw.barter.connection");
                default: return GameLocalization.Text("dlw.contact.failed");
            }
        }
    }
}
