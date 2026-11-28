using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame
{
    public sealed class AccountDeletionUI : MonoBehaviour
    {
        private const string DeletionInfoUrl = "https://dlsymbiosis.com/account-deletion";
        private const int OverlaySortingOrder = 32767;

        private string entrySceneName = "Entry";
        private RectTransform safeAreaRoot;
        private TMP_InputField passwordInput;
        private TMP_InputField confirmationInput;
        private TextMeshProUGUI warningText;
        private TextMeshProUGUI statusText;
        private TextMeshProUGUI deleteButtonLabel;
        private Button deleteButton;
        private bool finalConfirmation;
        private bool deleting;

        public static void Show(string targetEntrySceneName)
        {
            AccountDeletionUI existing = FindAnyObjectByType<AccountDeletionUI>();
            if (existing != null)
            {
                existing.entrySceneName = string.IsNullOrWhiteSpace(targetEntrySceneName) ? "Entry" : targetEntrySceneName;
                Canvas existingCanvas = existing.GetComponent<Canvas>();
                if (existingCanvas != null)
                {
                    existingCanvas.overrideSorting = true;
                    existingCanvas.sortingOrder = OverlaySortingOrder;
                }
                existing.gameObject.SetActive(true);
                existing.transform.SetAsLastSibling();
                return;
            }

            GameObject host = new GameObject(
                "AccountDeletionOverlay",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(AccountDeletionUI));

            Canvas canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = OverlaySortingOrder;

            CanvasScaler scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            AccountDeletionUI ui = host.GetComponent<AccountDeletionUI>();
            ui.entrySceneName = string.IsNullOrWhiteSpace(targetEntrySceneName) ? "Entry" : targetEntrySceneName;
        }

        private void Awake()
        {
            Build();
        }

        private void Start()
        {
            ApplySafeArea();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (safeAreaRoot != null)
                ApplySafeArea();
        }

        private void Build()
        {
            RectTransform hostRect = GetComponent<RectTransform>();
            Stretch(hostRect);

            // Account deletion is a destination, not a modal laid over the lobby.
            // Keeping the backdrop fully opaque also prevents the busy main-screen UI
            // from competing with a destructive confirmation flow.
            GameObject backdrop = CreatePanel(transform, "Backdrop", Color.black);
            Stretch(backdrop.GetComponent<RectTransform>());

            GameObject safe = new GameObject("SafeArea", typeof(RectTransform));
            safe.transform.SetParent(transform, false);
            safeAreaRoot = safe.GetComponent<RectTransform>();
            Stretch(safeAreaRoot);

            // A real framed window sits on the full-screen black backdrop. The old
            // version stretched the profile art to the screen edges and then covered
            // its centre, which made the frame almost disappear.
            GameObject window = CreatePanel(safe.transform, "AccountDeletionWindow", Color.white);
            RectTransform windowRect = window.GetComponent<RectTransform>();
            Center(windowRect, Vector2.zero, new Vector2(1740f, 920f));
            Image windowImage = window.GetComponent<Image>();
            MainLobbyButtonStyle.ApplyProfileWindow(windowImage);
            windowImage.raycastTarget = false;

            GameObject darkSurface = CreatePanel(window.transform, "WindowShade", new Color(0f, 0f, 0f, 0.58f));
            RectTransform surfaceRect = darkSurface.GetComponent<RectTransform>();
            Stretch(surfaceRect);
            surfaceRect.offsetMin = new Vector2(94f, 82f);
            surfaceRect.offsetMax = new Vector2(-94f, -92f);

            GameObject content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(window.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            Center(contentRect, Vector2.zero, new Vector2(1500f, 760f));

            TextMeshProUGUI title = CreateText(content.transform, "Title", Title(), 52f, FontStyles.Bold, new Vector2(0f, 288f), new Vector2(1180f, 70f), Color.white);
            MainLobbyButtonStyle.ApplySilverTextEffect(title);
            CreateText(content.transform, "Subtitle", Subtitle(), 24f, FontStyles.Normal, new Vector2(0f, 234f), new Vector2(1180f, 40f), new Color(0.68f, 0.78f, 0.9f, 1f));

            GameObject warningPanel = CreatePanel(content.transform, "WarningPanel", new Color(0.08f, 0.018f, 0.025f, 0.96f));
            Center(warningPanel.GetComponent<RectTransform>(), new Vector2(0f, 164f), new Vector2(1160f, 122f));
            Outline warningOutline = warningPanel.AddComponent<Outline>();
            warningOutline.effectColor = new Color(0.72f, 0.14f, 0.18f, 0.8f);
            warningOutline.effectDistance = new Vector2(2f, -2f);
            warningText = CreateText(warningPanel.transform, "Warning", InitialWarning(), 25f, FontStyles.Normal, Vector2.zero, new Vector2(1070f, 96f), new Color(1f, 0.88f, 0.82f, 1f));

            CreateText(content.transform, "PasswordLabel", PasswordLabel(), 23f, FontStyles.Bold, new Vector2(-305f, 76f), new Vector2(470f, 38f), new Color(0.88f, 0.93f, 1f, 1f));
            passwordInput = CreateInput(content.transform, "PasswordInput", PasswordPlaceholder(), new Vector2(-305f, 18f), new Vector2(470f, 70f), true);

            CreateText(content.transform, "ConfirmationLabel", ConfirmationLabel(), 23f, FontStyles.Bold, new Vector2(305f, 76f), new Vector2(470f, 38f), new Color(0.88f, 0.93f, 1f, 1f));
            confirmationInput = CreateInput(content.transform, "ConfirmationInput", "DELETE", new Vector2(305f, 18f), new Vector2(470f, 70f), false);
            confirmationInput.characterLimit = 12;

            statusText = CreateText(content.transform, "Status", string.Empty, 23f, FontStyles.Bold, new Vector2(0f, -62f), new Vector2(1060f, 48f), new Color(1f, 0.5f, 0.42f, 1f));

            Button infoButton = CreateButton(content.transform, "DeletionInfoButton", InfoLabel(), new Vector2(-390f, -158f), new Vector2(330f, 90f), Color.white);
            infoButton.onClick.AddListener(() => Application.OpenURL(DeletionInfoUrl));

            Button cancelButton = CreateButton(content.transform, "CancelButton", CancelLabel(), new Vector2(0f, -158f), new Vector2(330f, 90f), Color.white);
            cancelButton.onClick.AddListener(Close);

            deleteButton = CreateButton(content.transform, "DeleteAccountButton", ContinueLabel(), new Vector2(390f, -158f), new Vector2(330f, 90f), new Color(1f, 0.42f, 0.42f, 1f));
            deleteButtonLabel = deleteButton.GetComponentInChildren<TextMeshProUGUI>(true);
            deleteButton.onClick.AddListener(OnDeleteClicked);

            CreateText(
                content.transform,
                "RetentionNote",
                RetentionNote(),
                21f,
                FontStyles.Normal,
                new Vector2(0f, -258f),
                new Vector2(1200f, 72f),
                new Color(0.58f, 0.68f, 0.82f, 1f));

            Button closeButton = CreateButton(window.transform, "CloseButton", string.Empty, new Vector2(690f, 300f), new Vector2(72f, 72f), Color.white);
            MainLobbyButtonStyle.ApplyCloseIconButton(closeButton);
            closeButton.onClick.AddListener(Close);
        }

        private void OnDeleteClicked()
        {
            if (deleting)
                return;

            string confirmation = confirmationInput != null ? confirmationInput.text.Trim() : string.Empty;
            string password = passwordInput != null ? passwordInput.text : string.Empty;
            if (!string.Equals(confirmation, "DELETE", StringComparison.Ordinal))
            {
                SetStatus(TypeDeleteError());
                return;
            }

            if (!string.IsNullOrWhiteSpace(ProfileService.I != null ? ProfileService.I.CurrentAccountEmail : string.Empty) &&
                string.IsNullOrEmpty(password))
            {
                SetStatus(PasswordRequiredError());
                return;
            }

            if (!finalConfirmation)
            {
                finalConfirmation = true;
                warningText.text = FinalWarning();
                if (deleteButtonLabel != null)
                    deleteButtonLabel.text = DeletePermanentlyLabel();
                SetStatus(string.Empty);
                return;
            }

            StartCoroutine(DeleteRoutine(password));
        }

        private IEnumerator DeleteRoutine(string password)
        {
            if (ProfileService.I == null)
            {
                SetStatus(ServiceMissingError());
                yield break;
            }

            deleting = true;
            deleteButton.interactable = false;
            SetStatus(DeletingLabel(), new Color(1f, 0.78f, 0.25f, 1f));

            bool success = false;
            string error = string.Empty;
            yield return ProfileService.I.DeleteAccountOnServer(password, (ok, message) =>
            {
                success = ok;
                error = message;
            });

            if (!success)
            {
                deleting = false;
                deleteButton.interactable = true;
                finalConfirmation = false;
                warningText.text = InitialWarning();
                if (deleteButtonLabel != null)
                    deleteButtonLabel.text = ContinueLabel();
                SetStatus(string.IsNullOrWhiteSpace(error) ? DeleteFailedError() : error);
                yield break;
            }

            SetStatus(DeletedLabel(), new Color(0.35f, 0.95f, 0.58f, 1f));
            yield return new WaitForSecondsRealtime(0.8f);
            SceneManager.LoadScene(string.IsNullOrWhiteSpace(entrySceneName) ? "Entry" : entrySceneName);
        }

        private void Close()
        {
            if (!deleting)
                Destroy(gameObject);
        }

        private void SetStatus(string value)
        {
            SetStatus(value, new Color(1f, 0.5f, 0.42f, 1f));
        }

        private void SetStatus(string value, Color color)
        {
            if (statusText == null)
                return;
            statusText.text = value ?? string.Empty;
            statusText.color = color;
        }

        private void ApplySafeArea()
        {
            if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Rect safeArea = Screen.safeArea;
            safeAreaRoot.anchorMin = new Vector2(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height);
            safeAreaRoot.anchorMax = new Vector2(safeArea.xMax / Screen.width, safeArea.yMax / Screen.height);
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, FontStyles style, Vector2 position, Vector2 dimensions, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            Center(rect, position, dimensions);

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        private static TMP_InputField CreateInput(Transform parent, string name, string placeholderValue, Vector2 position, Vector2 dimensions, bool password)
        {
            GameObject root = CreatePanel(parent, name, new Color(0.012f, 0.02f, 0.04f, 1f));
            RectTransform rootRect = root.GetComponent<RectTransform>();
            Center(rootRect, position, dimensions);

            Outline outline = root.AddComponent<Outline>();
            outline.effectColor = new Color(0.22f, 0.52f, 0.85f, 0.68f);
            outline.effectDistance = new Vector2(2f, -2f);

            GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            textArea.transform.SetParent(root.transform, false);
            RectTransform areaRect = textArea.GetComponent<RectTransform>();
            Stretch(areaRect);
            areaRect.offsetMin = new Vector2(22f, 10f);
            areaRect.offsetMax = new Vector2(-22f, -10f);

            TextMeshProUGUI placeholder = CreateText(textArea.transform, "Placeholder", placeholderValue, 24f, FontStyles.Italic, Vector2.zero, Vector2.zero, new Color(0.55f, 0.62f, 0.75f, 1f));
            Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;

            TextMeshProUGUI inputText = CreateText(textArea.transform, "Text", string.Empty, 26f, FontStyles.Normal, Vector2.zero, Vector2.zero, Color.white);
            Stretch(inputText.rectTransform);
            inputText.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_InputField field = root.AddComponent<TMP_InputField>();
            field.textViewport = areaRect;
            field.textComponent = inputText;
            field.placeholder = placeholder;
            field.targetGraphic = root.GetComponent<Image>();
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.contentType = password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            field.characterLimit = 64;
            field.navigation = new Navigation { mode = Navigation.Mode.None };
            return field;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 dimensions, Color color)
        {
            GameObject go = CreatePanel(parent, name, Color.white);
            RectTransform rect = go.GetComponent<RectTransform>();
            Center(rect, position, dimensions);

            Button button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            TextMeshProUGUI text = CreateText(go.transform, "Label", label, 25f, FontStyles.Bold, Vector2.zero, Vector2.zero, Color.white);
            Stretch(text.rectTransform);
            MainLobbyButtonStyle.Apply(button);
            button.image.color = color;

            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.24f);
            colors.selectedColor = colors.highlightedColor;
            colors.disabledColor = new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.62f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            return button;
        }

        private static void Center(RectTransform rect, Vector2 position, Vector2 dimensions)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static GameLanguage Language => AppSettings.I != null ? AppSettings.I.Language : GameLanguage.English;
        private static string Localized(string ru, string en, string tr, string de)
        {
            switch (Language)
            {
                case GameLanguage.Russian: return ru;
                case GameLanguage.Turkish: return tr;
                case GameLanguage.German: return de;
                default: return en;
            }
        }

        private static string Title() => Localized("Удаление аккаунта", "Delete Account", "Hesabı Sil", "Konto löschen");
        private static string Subtitle() => Localized(
            "Безвозвратное удаление всей учётной записи",
            "Permanently delete the entire account",
            "Tüm hesabı kalıcı olarak sil",
            "Das gesamte Konto dauerhaft löschen");
        private static string InitialWarning() => Localized(
            "Будут безвозвратно удалены весь аккаунт, все 3 профиля, прогресс, друзья и сообщения. Это действие нельзя отменить.",
            "Your entire account, all 3 profiles, progress, friends, and messages will be permanently deleted. This cannot be undone.",
            "Tüm hesabınız, 3 profiliniz, ilerlemeniz, arkadaşlarınız ve mesajlarınız kalıcı olarak silinir. Bu işlem geri alınamaz.",
            "Dein gesamtes Konto, alle 3 Profile, Fortschritt, Freunde und Nachrichten werden dauerhaft gelöscht.");
        private static string FinalWarning() => Localized(
            "Последнее подтверждение: нажмите «Удалить навсегда».",
            "Final confirmation: select Delete Permanently.",
            "Son onay: Kalıcı Olarak Sil'i seçin.",
            "Letzte Bestätigung: Wähle Dauerhaft löschen.");
        private static string PasswordLabel() => Localized("Пароль аккаунта", "Account password", "Hesap şifresi", "Kontopasswort");
        private static string PasswordPlaceholder() => Localized("Введите пароль", "Enter password", "Şifreyi girin", "Passwort eingeben");
        private static string ConfirmationLabel() => Localized("Введите DELETE", "Type DELETE", "DELETE yazın", "DELETE eingeben");
        private static string InfoLabel() => Localized("Что удаляется", "Deletion details", "Silme ayrıntıları", "Details zur Löschung");
        private static string CancelLabel() => Localized("Отмена", "Cancel", "İptal", "Abbrechen");
        private static string ContinueLabel() => Localized("Продолжить", "Continue", "Devam", "Weiter");
        private static string DeletePermanentlyLabel() => Localized("Удалить навсегда", "Delete Permanently", "Kalıcı Olarak Sil", "Dauerhaft löschen");
        private static string RetentionNote() => Localized(
            "Для безопасности и требований магазина могут храниться только обезличенные записи покупок и защиты от мошенничества.",
            "Only de-identified purchase and fraud-prevention records may be retained for legal and platform obligations.",
            "Yalnızca kimliksizleştirilmiş satın alma ve dolandırıcılık önleme kayıtları yasal yükümlülükler için saklanabilir.",
            "Nur anonymisierte Kauf- und Betrugspräventionsdaten dürfen für rechtliche Pflichten aufbewahrt werden.");
        private static string TypeDeleteError() => Localized("Введите слово DELETE.", "Type DELETE exactly.", "DELETE kelimesini yazın.", "Gib DELETE exakt ein.");
        private static string PasswordRequiredError() => Localized("Введите пароль аккаунта.", "Enter your account password.", "Hesap şifrenizi girin.", "Gib dein Kontopasswort ein.");
        private static string ServiceMissingError() => Localized("Сервис профиля недоступен.", "Profile service is unavailable.", "Profil hizmeti kullanılamıyor.", "Profildienst ist nicht verfügbar.");
        private static string DeletingLabel() => Localized("Удаление аккаунта…", "Deleting account…", "Hesap siliniyor…", "Konto wird gelöscht…");
        private static string DeletedLabel() => Localized("Аккаунт удалён.", "Account deleted.", "Hesap silindi.", "Konto gelöscht.");
        private static string DeleteFailedError() => Localized("Не удалось удалить аккаунт.", "Account deletion failed.", "Hesap silinemedi.", "Kontolöschung fehlgeschlagen.");
    }

    internal static class ImageOutlineExtension
    {
        public static void outline(this Image image)
        {
            if (image == null || image.GetComponent<Outline>() != null)
                return;
            Outline outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.3f, 0.65f, 1f, 0.55f);
            outline.effectDistance = new Vector2(2f, -2f);
        }
    }
}
