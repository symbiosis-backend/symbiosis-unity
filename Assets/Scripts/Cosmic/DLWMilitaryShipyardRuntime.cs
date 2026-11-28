using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Local hull showroom. Manufacturing and ownership remain separate systems.</summary>
    [DisallowMultipleComponent]
    internal sealed class DLWMilitaryShipyardRuntime : MonoBehaviour
    {
        private const float EntryDistance = 1800f;
        private static readonly Color Gold = new Color(.86f, .7f, .38f);
        private static readonly Color Muted = new Color(.63f, .69f, .73f);
        private static DLWMilitaryHullCatalog.Hull[] Hulls => DLWMilitaryHullCatalog.All;

        private RectTransform station, world, safeArea, content;
        private DLWPlayerCapsuleController capsule;
        private DLWStationEntryRuntime entry;
        private Button mapButton;
        private GameObject prompt, window, infoWindow;
        private TMP_Text infoTitle, infoBody;
        private Image infoPreview;
        private ScrollRect infoScroll;
        private TMP_Text description;
        private DLWIndustrialBlueprintPreview industrialPreview;
        private readonly Outline[] selection = new Outline[5];
        private bool open;
        private float nextResolve;
        private Rect lastSafeArea;
        private int lastWidth, lastHeight;

        internal static void Create(RectTransform station, RectTransform world, RectTransform safeArea)
        {
            if (station == null || world == null || safeArea == null) return;
            if (station.GetComponent<DLWMilitaryShipyardRuntime>() != null) return;
            var runtime = station.gameObject.AddComponent<DLWMilitaryShipyardRuntime>();
            runtime.station = station;
            runtime.world = world;
            runtime.safeArea = safeArea;
            runtime.BuildPrompt();
        }

        private void ResolveReferences()
        {
            if (world == null) return;
            if (capsule == null) capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (mapButton == null && safeArea != null)
                foreach (Button button in safeArea.GetComponentsInChildren<Button>(true))
                    if (button.name == "OpenImperialMap") { mapButton = button; break; }
        }

        private bool CanEnter()
        {
            if (open || (entry != null && entry.Busy) || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || !DLWOnlineWorldRuntime.CanUseServerWorld || station == null) return false;
            var player = capsule.transform as RectTransform;
            return player != null && (player.anchoredPosition - station.anchoredPosition).sqrMagnitude
                <= EntryDistance * EntryDistance;
        }

        private void Update()
        {
            if (Time.unscaledTime >= nextResolve)
            {
                nextResolve = Time.unscaledTime + 1f;
                ResolveReferences();
            }
            bool visible = CanEnter();
            if (prompt != null && prompt.activeSelf != visible) prompt.SetActive(visible);
            if (!open) return;
            UpdateSafeArea();
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null &&
                UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Back();
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.Escape)) Back();
#endif
        }

        private void BuildPrompt()
        {
            Button enter = Button(safeArea, "EnterMilitaryShipyard", "ВОЙТИ НА ВЕРФЬ", Open);
            Place(enter.image.rectTransform, .35f, .04f, .65f, .14f);
            prompt = enter.gameObject;
            DLWObjectActionRuntime.Bind(prompt, enter, safeArea, station, "Военная верфь Империи",
                "Войти на верфь и осмотреть пять классов военных кораблей.");
            prompt.SetActive(false);
        }

        private void Open()
        {
            ResolveReferences();
            if (!CanEnter()) return;
            entry = DLWStationEntryRuntime.Get(station);
            entry.Begin(capsule, station, world, mapButton, OpenDockedWindow, Dismiss);
        }

        private void OpenDockedWindow()
        {
            if (window == null) BuildWindow();
            open = true;
            window.SetActive(true);
            window.transform.SetAsLastSibling();
            prompt.SetActive(false);
            UpdateSafeArea();
        }

        private void Dismiss()
        {
            open = false;
            HideInfo();
            industrialPreview?.Hide();
            if (window != null) window.SetActive(false);
        }

        private void Close()
        {
            if (!open) return;
            Dismiss();
            if (entry != null && !entry.Exit()) entry.Cancel();
        }

        private void OnDisable()
        {
            Dismiss();
            if (entry != null) entry.Cancel();
        }
        private void OnDestroy()
        {
            if (entry != null) entry.Cancel();
            if (window != null) Destroy(window);
            if (prompt != null) Destroy(prompt);
        }

        private void BuildWindow()
        {
            // Root canvas fills the physical screen; its child respects device cutouts and 16:9 framing.
            window = new GameObject("MilitaryShipyardWindow", typeof(RectTransform), typeof(Canvas),
                typeof(GraphicRaycaster));
            DLWGameplayModalGuard.Attach(window);
            window.transform.SetParent(safeArea.GetComponentInParent<Canvas>().rootCanvas.transform, false);
            Canvas canvas = window.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 30000;
            Place((RectTransform)window.transform, 0f, 0f, 1f, 1f);
            Image backdrop = Panel(window.transform, "Backdrop", new Color(.008f, .012f, .018f, 1f));
            Place(backdrop.rectTransform, 0f, 0f, 1f, 1f);
            content = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(backdrop.transform, false);
            Place(content, 0f, 0f, 1f, 1f);

            Label(content, "Title", "ВОЕННАЯ ВЕРФЬ ИМПЕРИИ", 32f, Gold, .03f, .89f, .77f, .97f);
            Label(content, "Subtitle", "КАТАЛОГ КОРПУСОВ  /  СЕКТОР 4", 17f, Muted, .03f, .84f, .77f, .89f);
            Button close = Button(content, "ExitShipyard", "ВЫЙТИ  ×", Close);
            Place(close.image.rectTransform, .81f, .875f, .97f, .965f);
            Button production = Button(content, "OpenCruiserProductionPreview", "ДРЕВО КРЕЙСЕРА", ShowIndustrialPreview);
            Place(production.image.rectTransform, .62f, .04f, .80f, .17f);
            for (int i = 0; i < Hulls.Length; i++) BuildCard(i);
            description = Label(content, "SelectedHullDescription", "", 22f, Color.white,
                .035f, .04f, .965f, .17f);
            Select(0);
            window.SetActive(false);
        }

        private void BuildCard(int index)
        {
            int selected = index;
            Button card = Button(content, "Hull_" + Hulls[index].id, "", () => Select(selected));
            float left = .03f + index * .19f;
            Place(card.image.rectTransform, left, .22f, left + .18f, .815f);
            card.image.color = Color.black;
            Outline border = card.gameObject.AddComponent<Outline>();
            border.effectColor = Gold;
            border.effectDistance = new Vector2(2f, -2f);
            selection[index] = border;
            Image ship = Panel(card.transform, "ShipPreview", Color.white);
            Place(ship.rectTransform, .045f, .16f, .955f, .98f);
            ship.raycastTarget = false;
            ship.preserveAspect = true;
            string path = "DynastyLegacy/MilitaryShips/" + Hulls[index].id;
            ship.sprite = global::DownloadedResources.Load<Sprite>(path);
            if (ship.sprite == null)
            {
                ship.color = Color.clear;
                Label(card.transform, "MissingPreview", "НЕТ ИЗОБРАЖЕНИЯ", 16f, Muted, .06f, .4f, .94f, .6f);
                Debug.LogError("[DynastyLegacy] Missing military hull preview: " + path);
            }
            Label(card.transform, "ClassName", Hulls[index].name, 23f, Gold, .06f, .085f, .94f, .155f);
            Label(card.transform, "Role", Hulls[index].role, 15f, Muted, .06f, .015f, .94f, .085f);
            Button info = Button(card.transform, "Info_" + Hulls[index].id, "", () => ShowInfo(selected));
            RectTransform infoRect = info.image.rectTransform;
            infoRect.anchorMin = infoRect.anchorMax = new Vector2(1f, 1f);
            infoRect.pivot = new Vector2(1f, 1f);
            infoRect.anchoredPosition = new Vector2(-8f, -8f);
            infoRect.sizeDelta = new Vector2(56f, 56f);
            Image icon = DLWPhoneHudStyle.Icon(infoRect, "info", Gold, 36f, 10f, "InfoIcon");
            icon.raycastTarget = false;
        }

        private void Back()
        {
            if (infoWindow != null && infoWindow.activeSelf) HideInfo();
            else Close();
        }

        private void HideInfo()
        {
            if (infoWindow != null) infoWindow.SetActive(false);
        }

        private void ShowIndustrialPreview()
        {
            if (!open || content == null) return;
            if (industrialPreview == null)
                industrialPreview = new DLWIndustrialBlueprintPreview(content, HideIndustrialPreview);
            industrialPreview.Show();
        }

        private void HideIndustrialPreview()
        {
            industrialPreview?.Hide();
        }

        private void ShowInfo(int index)
        {
            if (!open) return;
            Select(index);
            if (infoWindow == null) BuildInfo();
            var hull = Hulls[index];
            infoTitle.text = hull.name + "  /  ХАРАКТЕРИСТИКИ";
            infoPreview.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/MilitaryShips/" + hull.id);
            infoBody.text = DLWMilitaryHullCatalog.Information(hull);
            infoWindow.SetActive(true);
            infoWindow.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(infoScroll.content);
            infoScroll.StopMovement();
            infoScroll.verticalNormalizedPosition = 1f;
        }

        private void BuildInfo()
        {
            Image panel = Panel(content, "HullInformation", new Color(.008f, .012f, .018f, 1f));
            Place(panel.rectTransform, 0f, 0f, 1f, 1f);
            infoWindow = panel.gameObject;
            infoTitle = Label(panel.transform, "Title", "", 28f, Gold, .035f, .87f, .77f, .97f);
            infoTitle.alignment = TextAlignmentOptions.Left;
            Button back = Button(panel.transform, "BackToHullCatalog", "НАЗАД  ×", HideInfo);
            Place(back.image.rectTransform, .81f, .875f, .965f, .965f);
            infoPreview = Panel(panel.transform, "HullPreview", Color.white);
            Place(infoPreview.rectTransform, .025f, .10f, .30f, .83f);
            infoPreview.preserveAspect = true;
            infoPreview.raycastTarget = false;

            Image scrollHost = Panel(panel.transform, "Specifications", new Color(.025f, .035f, .045f));
            Place(scrollHost.rectTransform, .33f, .07f, .965f, .84f);
            infoScroll = scrollHost.gameObject.AddComponent<ScrollRect>();
            infoScroll.horizontal = false;
            infoScroll.movementType = ScrollRect.MovementType.Clamped;
            infoScroll.scrollSensitivity = 35f;
            Image viewport = Panel(scrollHost.transform, "Viewport", Color.clear);
            Place(viewport.rectTransform, .035f, .025f, .94f, .975f);
            viewport.gameObject.AddComponent<RectMask2D>();
            infoScroll.viewport = viewport.rectTransform;
            infoBody = Label(viewport.transform, "Details", "", 23f, new Color(.88f, .9f, .92f), 0f, 0f, 1f, 1f);
            infoBody.enableAutoSizing = false;
            infoBody.alignment = TextAlignmentOptions.TopLeft;
            infoBody.margin = new Vector4(0f, 8f, 4f, 20f);
            infoBody.rectTransform.anchorMin = new Vector2(0f, 1f);
            infoBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            infoBody.rectTransform.pivot = new Vector2(.5f, 1f);
            infoBody.rectTransform.sizeDelta = Vector2.zero;
            var fitter = infoBody.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            infoScroll.content = infoBody.rectTransform;

            Image track = Panel(scrollHost.transform, "Scrollbar", new Color(.06f, .08f, .1f));
            Place(track.rectTransform, .965f, .025f, .987f, .975f);
            Image handle = Panel(track.transform, "Handle", Gold);
            Place(handle.rectTransform, 0f, 0f, 1f, 1f);
            Scrollbar scrollbar = track.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            infoScroll.verticalScrollbar = scrollbar;
            infoWindow.SetActive(false);
        }

        private void Select(int index)
        {
            for (int i = 0; i < selection.Length; i++)
                if (selection[i] != null) selection[i].enabled = i == index;
            description.text = Hulls[index].description;
        }

        private void UpdateSafeArea()
        {
            if (content == null) return;
            if (lastSafeArea == Screen.safeArea && lastWidth == Screen.width && lastHeight == Screen.height) return;
            lastSafeArea = Screen.safeArea;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            DLWLandscapeSafeArea.Apply(content, lastSafeArea);
        }

        private static Image Panel(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static Button Button(Transform parent, string name, string text, UnityEngine.Events.UnityAction action)
        {
            Image image = Panel(parent, name, new Color(.05f, .065f, .08f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(action);
            if (!string.IsNullOrEmpty(text)) Label(image.transform, "Label", text, 22f, Gold, .04f, .08f, .96f, .92f);
            return button;
        }

        private static TMP_Text Label(Transform parent, string name, string value, float size, Color color,
            float x0, float y0, float x1, float y1)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = size * .8f;
            text.fontSizeMax = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            Place(text.rectTransform, x0, y0, x1, y1);
            return text;
        }

        private static void Place(RectTransform rect, float x0, float y0, float x1, float y1)
        {
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}


