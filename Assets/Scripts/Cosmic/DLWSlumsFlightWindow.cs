using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Static sector 34 presentation for the existing timed passage. Route authority,
    /// timing, confirmation and scene loading remain in DLWOrbitalTransitSystem.
    /// </summary>
    internal sealed class DLWSlumsFlightWindow
    {
        private const string ShellRoot = "DynastyLegacy/SlumsTransitV01/";
        private const int HintPageSize = 2;

        internal readonly GameObject Root;
        internal readonly TMP_Text Countdown;
        internal readonly Button ArrivalButton;

        private readonly TMP_Text stageLabel;
        private readonly TMP_Text pageLabel;
        private readonly Button previousButton;
        private readonly Button nextButton;
        private readonly RectTransform progressFill;
        private readonly GameObject[] hintCards;
        private int hintPage;

        private DLWSlumsFlightWindow(GameObject root, TMP_Text countdown, Button arrivalButton,
            TMP_Text stageLabel, TMP_Text pageLabel, Button previousButton, Button nextButton,
            RectTransform progressFill, GameObject[] hintCards)
        {
            Root = root;
            Countdown = countdown;
            ArrivalButton = arrivalButton;
            this.stageLabel = stageLabel;
            this.pageLabel = pageLabel;
            this.previousButton = previousButton;
            this.nextButton = nextButton;
            this.progressFill = progressFill;
            this.hintCards = hintCards;
        }

        internal static DLWSlumsFlightWindow Build(Canvas canvas, string sourceTitle,
            string destinationTitle, Action confirmArrival)
        {
            if (canvas == null) return null;

            Image backdrop = Image(canvas.transform, "SlumsFlightScreen", Color.black);
            Stretch(backdrop.rectTransform, Vector2.zero, Vector2.zero);
            GameObject root = backdrop.gameObject;
            Canvas overlay = root.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = short.MaxValue;
            root.AddComponent<GraphicRaycaster>();
            DLWGameplayModalGuard.Attach(root);

            Image shell = Image(backdrop.transform, "SlumsFlightShell", Color.white);
            SetAnchors(shell.rectTransform, new Vector2(.025f, .035f), new Vector2(.975f, .965f));
            Surface(shell, "panel-shell", new Color(.125f, .153f, .161f, .995f));

            TMP_Text title = Label(shell.transform, "Title", GameLocalization.Text("dlw.flight.title"),
                27f, new Vector2(.035f, .915f), new Vector2(.40f, .96f), TextAlignmentOptions.Left);
            title.fontStyle = FontStyles.Bold;
            TMP_Text route = Label(shell.transform, "Route", sourceTitle + "  →  " + destinationTitle,
                24f, new Vector2(.035f, .835f), new Vector2(.72f, .905f), TextAlignmentOptions.Left);
            route.color = DLWAccountMenuStyle.Copper;
            route.enableAutoSizing = true;
            route.fontSizeMin = 16f;

            TMP_Text countdown = Label(shell.transform, "Countdown", "", 36f,
                new Vector2(.74f, .82f), new Vector2(.965f, .96f), TextAlignmentOptions.Right);
            countdown.fontStyle = FontStyles.Bold;
            countdown.enableAutoSizing = true;
            countdown.fontSizeMin = 15f;
            countdown.textWrappingMode = TextWrappingModes.Normal;

            Image upperRule = Image(shell.transform, "UpperRule", new Color(.46f, .39f, .31f, 1f));
            SetAnchors(upperRule.rectTransform, new Vector2(.03f, .805f), new Vector2(.97f, .809f));
            upperRule.raycastTarget = false;

            TMP_Text hintsHeading = Label(shell.transform, "HintsHeading",
                GameLocalization.Text("dlw.flight.quest_icons"), 27f,
                new Vector2(.12f, .735f), new Vector2(.88f, .795f), TextAlignmentOptions.Center);
            hintsHeading.color = DLWAccountMenuStyle.Copper;

            string[] iconKeys = { "quest-available", "quest-active", "work-available", "enter", "info", "quest" };
            string[] titleKeys = { "dlw.flight.new", "dlw.flight.active", "dlw.flight.work", "dlw.flight.enter", "dlw.flight.info", "dlw.flight.journal" };
            string[] textKeys = { "dlw.flight.new_text", "dlw.flight.active_text", "dlw.flight.work_text", "dlw.flight.enter_text", "dlw.flight.info_text", "dlw.flight.journal_text" };
            GameObject[] hintCards = new GameObject[iconKeys.Length];
            for (int i = 0; i < hintCards.Length; i++)
                hintCards[i] = AddHint(shell.transform, iconKeys[i], titleKeys[i], textKeys[i], i % HintPageSize);

            Button previous = Button(shell.transform, "PreviousHints", "‹",
                new Vector2(.385f, .235f), new Vector2(.435f, .305f), null);
            Button next = Button(shell.transform, "NextHints", "›",
                new Vector2(.565f, .235f), new Vector2(.615f, .305f), null);
            TMP_Text pageLabel = Label(shell.transform, "HintPage", "1 / 3", 21f,
                new Vector2(.44f, .235f), new Vector2(.56f, .305f), TextAlignmentOptions.Center);

            Image lowerRule = Image(shell.transform, "LowerRule", new Color(.46f, .39f, .31f, 1f));
            SetAnchors(lowerRule.rectTransform, new Vector2(.03f, .205f), new Vector2(.97f, .209f));
            lowerRule.raycastTarget = false;

            TMP_Text stageLabel = Label(shell.transform, "FlightStageLabel",
                GameLocalization.Text("dlw.flight.stage.active"), 21f,
                new Vector2(.035f, .07f), new Vector2(.23f, .18f), TextAlignmentOptions.Left);
            stageLabel.color = DLWAccountMenuStyle.Copper;
            stageLabel.fontStyle = FontStyles.Bold;

            Image progressTrack = Image(shell.transform, "FlightProgressTrack", Color.white);
            SetAnchors(progressTrack.rectTransform, new Vector2(.25f, .085f), new Vector2(.76f, .165f));
            Surface(progressTrack, "row-shell", new Color(.10f, .12f, .12f, 1f));
            Image progress = Image(progressTrack.transform, "Fill", new Color(.63f, .49f, .34f, 1f));
            progress.raycastTarget = false;
            progress.rectTransform.anchorMin = new Vector2(.025f, .27f);
            progress.rectTransform.anchorMax = new Vector2(.025f, .73f);
            progress.rectTransform.offsetMin = Vector2.zero;
            progress.rectTransform.offsetMax = Vector2.zero;

            Button arrival = Button(shell.transform, "ConfirmArrival", GameLocalization.Text("dlw.flight.arrive"),
                new Vector2(.79f, .065f), new Vector2(.965f, .18f), confirmArrival);
            arrival.gameObject.SetActive(false);

            DLWSlumsFlightWindow view = new DLWSlumsFlightWindow(root, countdown, arrival,
                stageLabel, pageLabel, previous, next, progress.rectTransform, hintCards);
            previous.onClick.AddListener(() => view.SetHintPage(view.hintPage - 1));
            next.onClick.AddListener(() => view.SetHintPage(view.hintPage + 1));
            view.SetHintPage(0);
            view.SetProgress(0f);
            return view;
        }

        internal void SetProgress(float normalized)
        {
            float progress = Mathf.Clamp01(normalized);
            progressFill.anchorMax = new Vector2(Mathf.Lerp(.025f, .975f, progress), .73f);
        }

        internal void SetArrivalMode()
        {
            stageLabel.text = GameLocalization.Text("dlw.flight.stage.arrival");
            DLWAccountMenuStyle.Text(stageLabel, 21f, DLWAccountMenuStyle.Copper);
            SetProgress(1f);
        }

        private void SetHintPage(int page)
        {
            int pageCount = Mathf.CeilToInt(hintCards.Length / (float)HintPageSize);
            hintPage = Mathf.Clamp(page, 0, Mathf.Max(0, pageCount - 1));
            int first = hintPage * HintPageSize;
            for (int i = 0; i < hintCards.Length; i++)
                hintCards[i].SetActive(i >= first && i < first + HintPageSize);
            pageLabel.text = (hintPage + 1) + " / " + pageCount;
            previousButton.interactable = hintPage > 0;
            nextButton.interactable = hintPage + 1 < pageCount;
        }

        private static GameObject AddHint(Transform parent, string iconKey, string titleKey,
            string textKey, int slot)
        {
            float left = slot == 0 ? .035f : .515f;
            float right = slot == 0 ? .485f : .965f;
            Image card = Image(parent, "Hint_" + iconKey, Color.white);
            SetAnchors(card.rectTransform, new Vector2(left, .33f), new Vector2(right, .70f));
            Surface(card, "card-shell", new Color(.278f, .267f, .251f, 1f));

            Image iconMount = Image(card.transform, "IconMount", Color.white);
            SetAnchors(iconMount.rectTransform, new Vector2(.045f, .52f), new Vector2(.205f, .89f));
            Surface(iconMount, "row-shell", new Color(.125f, .153f, .161f, 1f));
            Image icon = DLWPhoneHudStyle.Icon(iconMount.rectTransform, iconKey,
                DLWAccountMenuStyle.Copper, 96f, 0f);
            SetAnchors(icon.rectTransform, new Vector2(.18f, .15f), new Vector2(.82f, .85f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            TMP_Text title = Label(card.transform, "Heading", GameLocalization.Text(titleKey),
                28f, new Vector2(.25f, .62f), new Vector2(.94f, .88f), TextAlignmentOptions.Left);
            title.fontStyle = FontStyles.Bold;
            title.color = DLWAccountMenuStyle.Copper;
            title.enableAutoSizing = true;
            title.fontSizeMin = 19f;
            TMP_Text copy = Label(card.transform, "Meaning", GameLocalization.Text(textKey),
                22f, new Vector2(.25f, .15f), new Vector2(.94f, .60f), TextAlignmentOptions.TopLeft);
            copy.textWrappingMode = TextWrappingModes.Normal;
            copy.enableAutoSizing = true;
            copy.fontSizeMin = 16f;
            return card.gameObject;
        }

        private static Button Button(Transform parent, string name, string caption,
            Vector2 min, Vector2 max, Action action)
        {
            Button button = DLWObjectWindowUi.Button(parent, name, caption, () => action?.Invoke(), min, max);
            Surface(button.GetComponent<Image>(), "row-shell", new Color(.125f, .153f, .161f, 1f));
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            DLWAccountMenuStyle.Text(text, 21f, DLWAccountMenuStyle.Ivory);
            if (text != null)
            {
                text.enableAutoSizing = true;
                text.fontSizeMin = 15f;
                text.textWrappingMode = TextWrappingModes.Normal;
            }
            return button;
        }

        private static TMP_Text Label(Transform parent, string name, string value, float size,
            Vector2 min, Vector2 max, TextAlignmentOptions alignment)
        {
            TMP_Text text = DLWObjectWindowUi.Label(parent, name, value, size, min, max);
            DLWAccountMenuStyle.Text(text, size, DLWAccountMenuStyle.Ivory);
            text.alignment = alignment;
            text.raycastTarget = false;
            return text;
        }

        private static Image Image(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void Surface(Image image, string asset, Color fallback)
        {
            if (image == null) return;
            Transform glass = image.transform.Find("GlassSurface");
            if (glass != null) glass.gameObject.SetActive(false);
            Shadow[] effects = image.GetComponents<Shadow>();
            for (int i = 0; i < effects.Length; i++) effects[i].enabled = false;
            image.overrideSprite = null;
            image.pixelsPerUnitMultiplier = 1f;
            Sprite sprite = global::DownloadedResources.Load<Sprite>(ShellRoot + asset);
            image.sprite = sprite;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f
                ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.color = sprite != null ? Color.white : fallback;
            image.preserveAspect = false;
            image.raycastTarget = true;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }
}
