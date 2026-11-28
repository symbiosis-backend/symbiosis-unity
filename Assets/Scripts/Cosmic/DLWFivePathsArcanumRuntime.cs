using System;
using System.Collections;
using System.Text;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWFivePathsArcanumRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1900f;
        private const string StatePath = "/dynasty/world/arcanum";
        private const string PurchasePath = "/dynasty/world/arcanum/purchase";
        private static readonly Color Ink = new Color(.008f, .018f, .035f, 1f);
        private static readonly Color Panel = new Color(.018f, .045f, .075f, .98f);
        private static readonly Color Gold = new Color(.95f, .7f, .22f, 1f);
        private static readonly Color Cyan = new Color(.2f, .8f, 1f, 1f);
        private static readonly Color Ivory = new Color(.92f, .96f, 1f, 1f);
        private static readonly Color Muted = new Color(.38f, .55f, .64f, 1f);
        private static readonly Color Green = new Color(.3f, .86f, .55f, 1f);

        [Serializable] private sealed class OfferDto
        {
            public string offerId;
            public string title;
            public string description;
            public int priceSolars;
            public int anchorCapacity;
            public bool repeatable;
            public bool owned;
            public int ownedCount;
            public bool requirementMet;
        }
        [Serializable] private sealed class PathDto
        {
            public string pathId;
            public string title;
            public string description;
            public OfferDto[] offers;
        }
        [Serializable] private sealed class ArcanumResponse
        {
            public bool success;
            public string error;
            public long revision;
            public PathDto[] paths;
        }
        [Serializable] private sealed class PurchaseRequest
        {
            public string token;
            public string connectionId;
            public string transactionId;
            public string offerId;
            public long expectedRevision;
        }

        private RectTransform station;
        private RectTransform world;
        private RectTransform safeArea;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button mapButton;
        private GameObject proximityButton;
        private GameObject window;
        private RectTransform content;
        private TMP_Text notice;
        private Button[] tabs = Array.Empty<Button>();
        private ArcanumResponse current;
        private int selectedPath = 2;
        private bool requestInFlight;

        internal static void Create(RectTransform stationRoot, RectTransform worldRoot, RectTransform safeAreaRoot)
        {
            if (stationRoot == null || worldRoot == null || safeAreaRoot == null) return;
            DLWFivePathsArcanumRuntime runtime = stationRoot.gameObject.AddComponent<DLWFivePathsArcanumRuntime>();
            runtime.station = stationRoot; runtime.world = worldRoot; runtime.safeArea = safeAreaRoot;
            runtime.ResolveReferences(); runtime.BuildPrompt(); runtime.BuildWindow();
        }

        private void Update()
        {
            ResolveReferences();
            if (capsule == null || proximityButton == null || window == null) return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null && (player.anchoredPosition - station.anchoredPosition).sqrMagnitude <=
                InteractionDistance * InteractionDistance;
            bool show = nearby && !window.activeSelf && !DLWOnlineWorldRuntime.IsObservingContract;
            if (proximityButton.activeSelf != show) proximityButton.SetActive(show);
        }

        private void ResolveReferences()
        {
            if (capsule == null) capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (zoom == null) zoom = world.GetComponent<DLWOrbitalZoomController>();
            if (transit == null) transit = world.GetComponent<DLWOrbitalTransitSystem>();
            if (mapButton != null) return;
            foreach (Button button in safeArea.GetComponentsInChildren<Button>(true))
                if (button.name == "OpenImperialMap") { mapButton = button; break; }
        }

        private void BuildPrompt()
        {
            Button button = CreateButton(safeArea, "EnterFivePathsArcanum", "ВОЙТИ В АРКАНУМ", Gold);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f); rect.pivot = new Vector2(.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f); rect.sizeDelta = new Vector2(560f, 72f);
            button.GetComponentInChildren<TMP_Text>().fontSize = 25f;
            button.onClick.AddListener(Open); proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, station,
                "Арканум Пяти Путей", "Центр законной имперской магии. Каталоги пяти Путей, магических камней и пространственных якорей.");
            proximityButton.SetActive(false);
        }

        private void BuildWindow()
        {
            Image shade = CreatePanel(safeArea, "FivePathsArcanumWindow", Ink, Gold, 2f);
            Stretch(shade.rectTransform, new Vector2(18f, 18f), new Vector2(-18f, -18f));
            window = shade.gameObject;
            DLWGameplayModalGuard.Attach(window);
            TMP_Text title = CreateText(shade.rectTransform, "Title", "АРКАНУМ ПЯТИ ПУТЕЙ",
                32f, FontStyles.Bold, TextAlignmentOptions.Left, Gold);
            Anchor(title.rectTransform, new Vector2(.035f, .88f), new Vector2(.72f, .97f));
            TMP_Text subtitle = CreateText(shade.rectTransform, "Subtitle",
                "СЕКТОР 8 · АКАДЕМИИ · ТЕХНОМАГИЧЕСКИЙ КАТАЛОГ",
                14f, FontStyles.Bold, TextAlignmentOptions.Left, Cyan);
            Anchor(subtitle.rectTransform, new Vector2(.035f, .82f), new Vector2(.72f, .89f));
            Button close = CreateButton(shade.rectTransform, "Close", "ЗАКРЫТЬ ×", new Color(1f, .3f, .25f, 1f));
            Anchor(close.image.rectTransform, new Vector2(.82f, .9f), new Vector2(.965f, .96f));
            close.onClick.AddListener(Close);
            tabs = new Button[5];
            string[] names = { "ИМПЕРСКИЙ", "СТИХИИ", "ПРОСТРАНСТВО", "ЖИЗНЬ", "ПРЕОБРАЖЕНИЕ" };
            for (int i = 0; i < 5; i++)
            {
                int captured = i;
                tabs[i] = CreateButton(shade.rectTransform, "PathTab" + i, names[i], i == 2 ? Cyan : Muted);
                float x0 = .035f + i * .186f;
                Anchor(tabs[i].image.rectTransform, new Vector2(x0, .735f), new Vector2(x0 + .175f, .805f));
                tabs[i].onClick.AddListener(() => SelectPath(captured));
            }
            Image body = CreatePanel(shade.rectTransform, "Catalog", Panel, Cyan, 1f);
            Anchor(body.rectTransform, new Vector2(.035f, .14f), new Vector2(.965f, .72f));
            content = body.rectTransform;
            notice = CreateText(shade.rectTransform, "Notice", "", 14f, FontStyles.Bold,
                TextAlignmentOptions.Left, Gold);
            Anchor(notice.rectTransform, new Vector2(.035f, .035f), new Vector2(.965f, .125f));
            window.SetActive(false);
        }

        private void Open()
        {
            if (requestInFlight || capsule == null || DLWOnlineWorldRuntime.IsObservingContract) return;
            RectTransform player = capsule.transform as RectTransform;
            if (player == null || (player.anchoredPosition - station.anchoredPosition).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            capsule.HoldPosition(); capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true); window.transform.SetAsLastSibling(); proximityButton.SetActive(false);
            StartCoroutine(LoadState());
        }

        private void Close()
        {
            if (requestInFlight) return;
            window.SetActive(false); RestoreControls();
        }

        private void RestoreControls()
        {
            if (capsule != null) { capsule.HoldPosition(); capsule.enabled = true; }
            if (zoom != null) zoom.enabled = true;
            if (transit != null) transit.enabled = true;
            if (mapButton != null) mapButton.interactable = true;
        }

        private void OnDestroy() => RestoreControls();

        private IEnumerator LoadState()
        {
            requestInFlight = true; SetNotice("СИНХРОНИЗАЦИЯ КАТАЛОГА...", Gold);
            string query = "?token=" + UnityWebRequest.EscapeURL(ProfileService.GetCurrentSessionToken()) +
                "&connectionId=" + UnityWebRequest.EscapeURL(DLWOnlineWorldRuntime.CurrentConnectionId);
            using UnityWebRequest request = UnityWebRequest.Get(BackendEndpoints.BuildUrl(
                BackendEndpoints.PrimaryBaseUrl, StatePath + query));
            BackendEndpoints.ApplyClientVersionHeaders(request); request.timeout = 8;
            yield return request.SendWebRequest();
            current = Parse(request); requestInFlight = false;
            if (current == null || !current.success) { SetNotice("АРКАНУМ ВРЕМЕННО НЕДОСТУПЕН", Color.red); yield break; }
            SelectPath(selectedPath); SetNotice("КАТАЛОГ СИНХРОНИЗИРОВАН", Green);
        }

        private void SelectPath(int index)
        {
            selectedPath = Mathf.Clamp(index, 0, 4);
            for (int i = 0; i < tabs.Length; i++) tabs[i].interactable = i != selectedPath;
            Clear(content);
            if (current == null || current.paths == null || selectedPath >= current.paths.Length)
            {
                CreateCentered(content, "СИНХРОНИЗАЦИЯ..."); return;
            }
            PathDto path = current.paths[selectedPath];
            TMP_Text heading = CreateText(content, "Heading", path.title.ToUpperInvariant(), 25f,
                FontStyles.Bold, TextAlignmentOptions.Left, selectedPath == 2 ? Cyan : Gold);
            Anchor(heading.rectTransform, new Vector2(.035f, .81f), new Vector2(.965f, .96f));
            TMP_Text description = CreateText(content, "Description", path.description, 15f,
                FontStyles.Normal, TextAlignmentOptions.Left, Ivory);
            Anchor(description.rectTransform, new Vector2(.035f, .69f), new Vector2(.965f, .82f));
            OfferDto[] offers = path.offers ?? Array.Empty<OfferDto>();
            if (offers.Length == 0) { CreateCentered(content, "КАТАЛОГ ЭТОГО ПУТИ ГОТОВИТСЯ"); return; }
            for (int i = 0; i < offers.Length; i++) RenderOffer(offers[i], i);
        }

        private void RenderOffer(OfferDto offer, int index)
        {
            float x0 = .035f + index * .475f;
            Image card = CreatePanel(content, "Offer" + index, new Color(.025f, .06f, .09f, 1f), Gold, 1f);
            Anchor(card.rectTransform, new Vector2(x0, .08f), new Vector2(x0 + .44f, .66f));
            string resource = offer.offerId == "echo-sphere-standard"
                ? "DynastyLegacy/dlw_item_echo_sphere_standard_v1" : "DynastyLegacy/dlw_item_echo_anchor_empty_v1";
            Image icon = CreateImage(card.rectTransform, "Icon", Color.white);
            icon.sprite = global::DownloadedResources.Load<Sprite>(resource); icon.preserveAspect = true;
            Anchor(icon.rectTransform, new Vector2(.035f, .32f), new Vector2(.36f, .93f));
            TMP_Text text = CreateText(card.rectTransform, "Text", offer.title.ToUpperInvariant() + "\n\n" +
                offer.description + "\n\nВ СУМКЕ: " + offer.ownedCount,
                14f, FontStyles.Bold, TextAlignmentOptions.TopLeft, Ivory);
            Anchor(text.rectTransform, new Vector2(.39f, .28f), new Vector2(.96f, .93f));
            string label = offer.owned && !offer.repeatable ? "ПОЛУЧЕНО" :
                !offer.requirementMet ? "ТРЕБУЕТСЯ СФЕРА" : offer.priceSolars == 0 ? "ПОЛУЧИТЬ" :
                "КУПИТЬ · " + offer.priceSolars + " SOL";
            Button buy = CreateButton(card.rectTransform, "Buy", label, offer.requirementMet ? Cyan : Muted);
            Anchor(buy.image.rectTransform, new Vector2(.39f, .07f), new Vector2(.96f, .25f));
            buy.interactable = !requestInFlight && !(offer.owned && !offer.repeatable) && offer.requirementMet;
            buy.onClick.AddListener(() => StartCoroutine(Purchase(offer.offerId)));
        }

        private IEnumerator Purchase(string offerId)
        {
            requestInFlight = true; SetNotice("ПЕРЕДАЧА ПРЕДМЕТА...", Gold);
            PurchaseRequest payload = new PurchaseRequest { token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                transactionId = Guid.NewGuid().ToString("N"), offerId = offerId,
                expectedRevision = current.revision };
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(BackendEndpoints.BuildUrl(
                BackendEndpoints.PrimaryBaseUrl, PurchasePath), "POST") {
                uploadHandler = new UploadHandlerRaw(bytes), downloadHandler = new DownloadHandlerBuffer() };
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request); request.timeout = 8;
            yield return request.SendWebRequest();
            ArcanumResponse response = Parse(request); requestInFlight = false;
            if (response == null || !response.success) { SetNotice("ПРЕДМЕТ НЕ ПОЛУЧЕН", Color.red); yield break; }
            current = response; SelectPath(selectedPath); SetNotice("ПРЕДМЕТ ДОБАВЛЕН В СУМКУ ПЕРСОНАЖА", Green);
        }

        private static ArcanumResponse Parse(UnityWebRequest request)
        {
            if (request == null || BackendEndpoints.RequestFailed(request) || request.downloadHandler == null) return null;
            try { return JsonUtility.FromJson<ArcanumResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { return null; }
        }

        private void SetNotice(string value, Color color) { notice.text = value; notice.color = color; }
        private static void CreateCentered(Transform parent, string value)
        {
            TMP_Text text = CreateText(parent, "Message", value, 18f, FontStyles.Bold,
                TextAlignmentOptions.Center, Muted); Anchor(text.rectTransform, new Vector2(.12f, .18f), new Vector2(.88f, .65f));
        }
        private static void Clear(Transform parent) { for (int i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject); }
        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.color = color; image.raycastTarget = false; return image;
        }
        private static Image CreatePanel(Transform parent, string name, Color fill, Color border, float width)
        {
            Image image = CreateImage(parent, name, fill); Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = border; outline.effectDistance = new Vector2(width, -width); return image;
        }
        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false); text.text = value; text.fontSize = size; text.fontStyle = style;
            text.alignment = alignment; text.color = color; text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false; MainLobbyButtonStyle.ApplyFont(text); return text;
        }
        private static Button CreateButton(Transform parent, string name, string label, Color accent)
        {
            Image image = CreatePanel(parent, name, new Color(.025f, .075f, .1f, 1f), accent, 1f);
            image.raycastTarget = true; Button button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 13f, FontStyles.Bold, TextAlignmentOptions.Center, accent);
            Stretch(text.rectTransform, new Vector2(6f, 4f), new Vector2(-6f, -4f)); return button;
        }
        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
        private static void Stretch(RectTransform rect, Vector2? min = null, Vector2? max = null)
        { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = min ?? Vector2.zero; rect.offsetMax = max ?? Vector2.zero; }
    }
}
