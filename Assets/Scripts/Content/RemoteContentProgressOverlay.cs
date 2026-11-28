using System;
using MahjongGame;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace MahjongGame.Content
{
    /// <summary>Runtime-created landscape overlay for an active Addressables dependency download.</summary>
    internal sealed class RemoteContentProgressOverlay : MonoBehaviour
    {
        private TMP_Text title;
        private TMP_Text detail;
        private Image fill;
        private Button retry;
        private RectTransform safeFrame;
        private Action retryAction;
        private RemoteContentDownloadProgress displayedProgress;
        private bool displayingError;
        private RemoteContentText displayedStatusTitle;
        private RemoteContentText displayedStatusDetail;
        private bool displayingStatus;

        public static RemoteContentProgressOverlay Create(Transform parent)
        {
            GameObject root = new GameObject("RemoteContentProgressOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(RemoteContentProgressOverlay));
            root.transform.SetParent(parent, false);
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32767;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            EnsureEventSystem();
            return root.GetComponent<RemoteContentProgressOverlay>().Build();
        }

        private RemoteContentProgressOverlay Build()
        {
            RectTransform root = transform as RectTransform;
            Stretch(root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image shade = ImageNode(transform, "Backdrop", new Color(0.015f, 0.03f, 0.07f, 0.93f));
            Stretch(shade.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image panel = ImageNode(transform, "Panel", new Color(0.06f, 0.12f, 0.22f, 0.98f));
            safeFrame = panel.rectTransform;
            title = TextNode(panel.transform, "Title", 42f, FontStyles.Bold, TextAlignmentOptions.Center);
            detail = TextNode(panel.transform, "Detail", 25f, FontStyles.Normal, TextAlignmentOptions.Center);
            Image track = ImageNode(panel.transform, "ProgressTrack", new Color(0.02f, 0.04f, 0.08f, 1f));
            fill = ImageNode(track.transform, "Fill", new Color(0.19f, 0.72f, 0.93f, 1f));
            SetFillAmount(0f);
            retry = ButtonNode(panel.transform, "Retry", RemoteContentLocalization.Text(RemoteContentText.Retry));
            retry.onClick.AddListener(() => retryAction?.Invoke());
            Stretch(title.rectTransform, new Vector2(.10f, .67f), new Vector2(.90f, .85f), Vector2.zero, Vector2.zero);
            Stretch(detail.rectTransform, new Vector2(.12f, .46f), new Vector2(.88f, .63f), Vector2.zero, Vector2.zero);
            Stretch(track.rectTransform, new Vector2(.13f, .34f), new Vector2(.87f, .40f), Vector2.zero, Vector2.zero);
            Stretch(fill.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Stretch(retry.transform as RectTransform, new Vector2(.38f, .14f), new Vector2(.62f, .27f), Vector2.zero, Vector2.zero);
            retry.gameObject.SetActive(false);
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            RefreshSafeFrame();
            return this;
        }

        private void Update() { RefreshSafeFrame(); }
        private void OnDestroy() { AppSettings.OnLanguageChanged -= OnLanguageChanged; }
        private void OnLanguageChanged(GameLanguage _)
        {
            if (displayingError)
                ShowError(retryAction);
            else if (displayedProgress != null)
                ShowProgress(displayedProgress);
            else if (displayingStatus)
                ShowStatus(displayedStatusTitle, displayedStatusDetail);
        }

        public void ShowProgress(RemoteContentDownloadProgress progress)
        {
            displayedProgress = progress;
            displayingError = false;
            displayingStatus = false;
            retry.gameObject.SetActive(false);
            string percentage = progress.HasKnownSize ? " · " + Math.Round(progress.Progress01 * 100d) + "%" : string.Empty;
            title.text = RemoteContentLocalization.Text(progress.HasKnownSize ? RemoteContentText.Downloading : RemoteContentText.Preparing) + percentage;
            SetFillAmount(progress.HasKnownSize ? (float)progress.Progress01 : 0f);
            string packages = FormatPackages(progress);
            string eta = progress.EstimatedRemaining.HasValue
                ? RemoteContentLocalization.Text(RemoteContentText.Remaining) + " " + FormatRemaining(progress.EstimatedRemaining.Value)
                : RemoteContentLocalization.EstimatingTime();
            detail.text = string.IsNullOrEmpty(packages) ? eta : packages + "\n" + eta;
        }

        public void ShowError(Action onRetry)
        {
            retryAction = onRetry;
            displayingError = true;
            displayingStatus = false;
            title.text = RemoteContentLocalization.Text(RemoteContentText.Error);
            detail.text = string.Empty;
            retry.gameObject.SetActive(true);
        }

        public void ShowStatus(RemoteContentText statusTitle, RemoteContentText statusDetail)
        {
            displayedProgress = null;
            displayingError = false;
            displayingStatus = true;
            displayedStatusTitle = statusTitle;
            displayedStatusDetail = statusDetail;
            title.text = RemoteContentLocalization.Text(statusTitle);
            detail.text = RemoteContentLocalization.Text(statusDetail);
            SetFillAmount(0f);
            retry.gameObject.SetActive(false);
        }

        private void RefreshSafeFrame()
        {
            if (safeFrame != null) LandscapeUiFrame.Apply(safeFrame, Screen.safeArea);
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;

            GameObject eventSystem = new GameObject("RemoteContentEventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            InputSystemUIInputModule input = eventSystem.AddComponent<InputSystemUIInputModule>();
            input.AssignDefaultActions();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif
            PersistentObjectUtility.DontDestroyOnLoad(eventSystem);
        }

        private static Image ImageNode(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>(); image.color = color; return image;
        }

        private static TMP_Text TextNode(Transform parent, string name, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TMP_Text text = go.GetComponent<TMP_Text>(); text.font = TMP_Settings.defaultFontAsset; text.fontSize = size; text.fontStyle = style; text.alignment = alignment; text.color = Color.white; return text;
        }

        private static Button ButtonNode(Transform parent, string name, string label)
        {
            Image image = ImageNode(parent, name, new Color(.16f, .48f, .70f, 1f));
            Button button = image.gameObject.AddComponent<Button>();
            TMP_Text text = TextNode(image.transform, "Label", 23f, FontStyles.Bold, TextAlignmentOptions.Center); text.text = label;
            Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); return button;
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax) { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax; }
        private static string FormatRemaining(TimeSpan remaining) { return remaining.TotalHours >= 1d ? string.Format("{0:0}:{1:00}:{2:00}", (int)remaining.TotalHours, remaining.Minutes, remaining.Seconds) : string.Format("{0}:{1:00}", (int)remaining.TotalMinutes, remaining.Seconds); }
        private static string FormatPackages(RemoteContentDownloadProgress progress)
        {
            if (progress == null || progress.TotalPackages <= 0) return string.Empty;
            string counts = progress.CompletedPackages + " / " + progress.TotalPackages;
            switch (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.English)
            {
                case GameLanguage.Russian: return "Пакеты: " + counts + " · осталось " + progress.RemainingPackages;
                case GameLanguage.Turkish: return "Paketler: " + counts + " · " + progress.RemainingPackages + " kaldı";
                case GameLanguage.German: return "Pakete: " + counts + " · " + progress.RemainingPackages + " übrig";
                default: return "Packages: " + counts + " · " + progress.RemainingPackages + " remaining";
            }
        }
        private void SetFillAmount(float amount)
        {
            RectTransform rect = fill.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(Mathf.Clamp01(amount), 1f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
