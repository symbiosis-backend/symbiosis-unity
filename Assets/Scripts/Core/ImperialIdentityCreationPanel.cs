using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame
{
    [DisallowMultipleComponent]
    public sealed class ImperialIdentityCreationPanel : MonoBehaviour
    {
        private CanvasGroup canvasGroup;
        private Image backgroundImage;
        private Image avatarImage;
        private Image frameImage;
        private TextMeshProUGUI portraitMetaText;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI subtitleText;
        private TextMeshProUGUI portraitLabelText;
        private TextMeshProUGUI genderLabelText;
        private TextMeshProUGUI biographyLabelText;
        private TextMeshProUGUI footerText;
        private TextMeshProUGUI maleButtonText;
        private TextMeshProUGUI femaleButtonText;
        private TextMeshProUGUI randomizeButtonText;
        private TextMeshProUGUI confirmButtonText;
        private TextMeshProUGUI nameText;
        private TextMeshProUGUI detailsText;
        private TextMeshProUGUI biographyText;
        private TextMeshProUGUI statusText;
        private Button maleButton;
        private Button femaleButton;
        private SolidRuntimeGraphic maleGraphic;
        private SolidRuntimeGraphic femaleGraphic;

        private int inquiry;
        private int survival;
        private int empathy;
        private int resolve;
        private int visibleAvatarIndex;
        private bool confirmed;
        private bool useTurkish;
        private ImperialGeneratedIdentity identity;

        public bool Confirmed => confirmed;
        public ImperialGeneratedIdentity Identity => identity;

        public static ImperialIdentityCreationPanel Create(Transform parent)
        {
            GameObject root = new GameObject(
                "ImperialIdentityCreation",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(SolidRuntimeGraphic),
                typeof(CanvasGroup),
                typeof(ImperialIdentityCreationPanel));
            root.transform.SetParent(parent, false);
            Stretch(root.GetComponent<RectTransform>());

            SolidRuntimeGraphic background = root.GetComponent<SolidRuntimeGraphic>();
            background.color = new Color(0.008f, 0.018f, 0.03f, 0.985f);
            background.raycastTarget = true;

            ImperialIdentityCreationPanel panel = root.GetComponent<ImperialIdentityCreationPanel>();
            panel.canvasGroup = root.GetComponent<CanvasGroup>();
            panel.Build();
            root.SetActive(false);
            return panel;
        }

        public IEnumerator Show(int inquiryScore, int survivalScore, int empathyScore, int resolveScore)
        {
            inquiry = inquiryScore;
            survival = survivalScore;
            empathy = empathyScore;
            resolve = resolveScore;
            confirmed = false;

            gameObject.SetActive(true);
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;

            PlayerGender initialGender = Random.value < 0.5f ? PlayerGender.Male : PlayerGender.Female;
            Generate(initialGender);

            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Clamp01(elapsed / 0.35f);
                yield return null;
            }

            canvasGroup.alpha = 1f;
            while (!confirmed)
                yield return null;
        }

        public void SetLanguage(bool turkish)
        {
            useTurkish = turkish;
            if (titleText == null)
                return;

            titleText.text = T("ИМПЕРСКАЯ ИДЕНТИФИКАЦИЯ", "İMPARATORLUK KİMLİK DOĞRULAMASI");
            subtitleText.text = T(
                "ИМПЕРСКИЙ КОНТУР: объект без реестровой записи обязан предоставить идентификационные данные",
                "İMPARATORLUK AĞI: kayıt dışı nesne kimlik bilgilerini sunmak zorundadır");
            portraitLabelText.text = T("БИОМЕТРИЧЕСКИЙ ОБРАЗ", "BİYOMETRİK GÖRÜNTÜ");
            genderLabelText.text = T("ПОЛ", "CİNSİYET");
            biographyLabelText.text = T("ВОССТАНОВЛЕННАЯ ПРЕДЫСТОРИЯ", "KURTARILAN GEÇMİŞ KAYDI");
            footerText.text = T("Запись будет закреплена за первым персонажем рода", "Kayıt, soyun ilk karakterine bağlanacaktır");
            maleButtonText.text = T("МУЖЧИНА", "ERKEK");
            femaleButtonText.text = T("ЖЕНЩИНА", "KADIN");
            randomizeButtonText.text = T("↻  СЛУЧАЙНЫЕ ДАННЫЕ", "↻  RASTGELE VERİ");
            confirmButtonText.text = T("ПЕРЕДАТЬ ДАННЫЕ СОЛАРИСУ", "VERİLERİ SOLARİS’E GÖNDER");
            Refresh();
        }

        public IEnumerator Hide()
        {
            if (!gameObject.activeSelf)
                yield break;

            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            float startAlpha = canvasGroup.alpha;
            float elapsed = 0f;
            const float duration = 0.3f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            canvasGroup.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void Build()
        {
            TextMeshProUGUI title = CreateText(transform, "Title", "ИМПЕРСКАЯ ИДЕНТИФИКАЦИЯ", 42f, TextAlignmentOptions.Center, new Color(1f, 0.76f, 0.28f, 1f));
            titleText = title;
            SetRect(title.rectTransform, new Vector2(0.06f, 0.89f), new Vector2(0.94f, 0.965f));
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 2f;

            TextMeshProUGUI subtitle = CreateText(
                transform,
                "Subtitle",
                "ИМПЕРСКИЙ КОНТУР: объект без реестровой записи обязан предоставить идентификационные данные",
                20f,
                TextAlignmentOptions.Center,
                new Color(0.55f, 0.82f, 0.95f, 1f));
            subtitleText = subtitle;
            SetRect(subtitle.rectTransform, new Vector2(0.08f, 0.835f), new Vector2(0.92f, 0.89f));

            SolidRuntimeGraphic portraitPane = CreateSolid(transform, "PortraitPane", new Color(0.035f, 0.085f, 0.115f, 1f), new Vector2(0.055f, 0.14f), new Vector2(0.395f, 0.82f));
            AddOutline(portraitPane.gameObject, new Color(0.08f, 0.72f, 0.88f, 1f));

            TextMeshProUGUI portraitLabel = CreateText(portraitPane.transform, "PortraitLabel", "БИОМЕТРИЧЕСКИЙ ОБРАЗ", 22f, TextAlignmentOptions.Center, new Color(0.7f, 0.9f, 1f, 1f));
            portraitLabelText = portraitLabel;
            SetRect(portraitLabel.rectTransform, new Vector2(0.08f, 0.88f), new Vector2(0.92f, 0.97f));
            portraitLabel.fontStyle = FontStyles.Bold;

            SolidRuntimeGraphic portraitBackground = CreateSolid(portraitPane.transform, "PortraitBackground", new Color(0.012f, 0.025f, 0.055f, 1f), new Vector2(0.07f, 0.16f), new Vector2(0.93f, 0.87f));
            AddOutline(portraitBackground.gameObject, new Color(0.28f, 0.4f, 0.52f, 1f));

            GameObject apertureObject = new GameObject("PortraitAperture", typeof(RectTransform), typeof(RectMask2D));
            apertureObject.transform.SetParent(portraitBackground.transform, false);
            RectTransform apertureRect = apertureObject.GetComponent<RectTransform>();
            SetRect(apertureRect, new Vector2(0.155f, 0.15f), new Vector2(0.845f, 0.85f));

            backgroundImage = CreateImage(apertureObject.transform, "Background", null, Color.white, Vector2.zero, Vector2.one);
            backgroundImage.preserveAspect = false;
            avatarImage = CreateImage(apertureObject.transform, "Portrait", null, Color.white, new Vector2(0f, -0.35f), new Vector2(1f, 1f));
            avatarImage.preserveAspect = true;
            frameImage = CreateImage(portraitBackground.transform, "StandardFrame", null, Color.white, Vector2.zero, Vector2.one);
            frameImage.preserveAspect = true;
            frameImage.raycastTarget = false;

            Button previousAvatar = CreateButton(portraitPane.transform, "PreviousAvatar", "‹", new Vector2(0.13f, 0.07f), new Vector2(0.31f, 0.18f), new Color(0.04f, 0.25f, 0.32f, 1f));
            Button nextAvatar = CreateButton(portraitPane.transform, "NextAvatar", "›", new Vector2(0.69f, 0.07f), new Vector2(0.87f, 0.18f), new Color(0.04f, 0.25f, 0.32f, 1f));
            previousAvatar.onClick.AddListener(() => ShiftAvatar(-1));
            nextAvatar.onClick.AddListener(() => ShiftAvatar(1));

            portraitMetaText = CreateText(portraitPane.transform, "PortraitMeta", string.Empty, 16f, TextAlignmentOptions.Center, new Color(0.63f, 0.7f, 0.76f, 1f));
            SetRect(portraitMetaText.rectTransform, new Vector2(0.29f, 0.075f), new Vector2(0.71f, 0.175f));

            SolidRuntimeGraphic dataPane = CreateSolid(transform, "IdentityPane", new Color(0.055f, 0.055f, 0.07f, 1f), new Vector2(0.42f, 0.14f), new Vector2(0.945f, 0.82f));
            AddOutline(dataPane.gameObject, new Color(0.76f, 0.53f, 0.12f, 1f));

            TextMeshProUGUI genderLabel = CreateText(dataPane.transform, "GenderLabel", "ПОЛ", 19f, TextAlignmentOptions.Left, new Color(0.92f, 0.72f, 0.3f, 1f));
            genderLabelText = genderLabel;
            SetRect(genderLabel.rectTransform, new Vector2(0.06f, 0.83f), new Vector2(0.22f, 0.93f));
            genderLabel.fontStyle = FontStyles.Bold;

            maleButton = CreateButton(dataPane.transform, "Male", "МУЖЧИНА", new Vector2(0.22f, 0.83f), new Vector2(0.47f, 0.94f), new Color(0.04f, 0.25f, 0.32f, 1f));
            femaleButton = CreateButton(dataPane.transform, "Female", "ЖЕНЩИНА", new Vector2(0.49f, 0.83f), new Vector2(0.74f, 0.94f), new Color(0.04f, 0.25f, 0.32f, 1f));
            maleButtonText = maleButton.GetComponentInChildren<TextMeshProUGUI>();
            femaleButtonText = femaleButton.GetComponentInChildren<TextMeshProUGUI>();
            maleGraphic = maleButton.GetComponent<SolidRuntimeGraphic>();
            femaleGraphic = femaleButton.GetComponent<SolidRuntimeGraphic>();
            maleButton.onClick.AddListener(() => Generate(PlayerGender.Male));
            femaleButton.onClick.AddListener(() => Generate(PlayerGender.Female));

            Button randomizeButton = CreateButton(dataPane.transform, "Randomize", "↻  СЛУЧАЙНЫЕ ДАННЫЕ", new Vector2(0.76f, 0.83f), new Vector2(0.95f, 0.94f), new Color(0.35f, 0.19f, 0.04f, 1f));
            randomizeButtonText = randomizeButton.GetComponentInChildren<TextMeshProUGUI>();
            randomizeButton.onClick.AddListener(() => Generate(identity != null ? identity.Gender : PlayerGender.Male));

            statusText = CreateText(dataPane.transform, "RecordStatus", "ДАННЫЕ НЕ ПОДТВЕРЖДЕНЫ", 18f, TextAlignmentOptions.Left, new Color(1f, 0.4f, 0.28f, 1f));
            SetRect(statusText.rectTransform, new Vector2(0.06f, 0.73f), new Vector2(0.94f, 0.81f));
            statusText.fontStyle = FontStyles.Bold;

            nameText = CreateText(dataPane.transform, "GeneratedName", string.Empty, 38f, TextAlignmentOptions.Left, Color.white);
            SetRect(nameText.rectTransform, new Vector2(0.06f, 0.60f), new Vector2(0.94f, 0.73f));
            nameText.fontStyle = FontStyles.Bold;

            detailsText = CreateText(dataPane.transform, "GeneratedDetails", string.Empty, 22f, TextAlignmentOptions.Left, new Color(0.58f, 0.85f, 1f, 1f));
            SetRect(detailsText.rectTransform, new Vector2(0.06f, 0.49f), new Vector2(0.94f, 0.61f));

            TextMeshProUGUI biographyLabel = CreateText(dataPane.transform, "BiographyLabel", "ВОССТАНОВЛЕННАЯ ПРЕДЫСТОРИЯ", 18f, TextAlignmentOptions.Left, new Color(0.92f, 0.72f, 0.3f, 1f));
            biographyLabelText = biographyLabel;
            SetRect(biographyLabel.rectTransform, new Vector2(0.06f, 0.40f), new Vector2(0.94f, 0.48f));
            biographyLabel.fontStyle = FontStyles.Bold;

            biographyText = CreateText(dataPane.transform, "Biography", string.Empty, 21f, TextAlignmentOptions.TopLeft, new Color(0.87f, 0.9f, 0.93f, 1f));
            SetRect(biographyText.rectTransform, new Vector2(0.06f, 0.17f), new Vector2(0.94f, 0.41f));
            biographyText.textWrappingMode = TextWrappingModes.Normal;
            biographyText.overflowMode = TextOverflowModes.Ellipsis;

            Button confirmButton = CreateButton(dataPane.transform, "ConfirmIdentity", "ПЕРЕДАТЬ ДАННЫЕ СОЛАРИСУ", new Vector2(0.06f, 0.035f), new Vector2(0.94f, 0.145f), new Color(0.04f, 0.42f, 0.28f, 1f));
            confirmButtonText = confirmButton.GetComponentInChildren<TextMeshProUGUI>();
            confirmButton.onClick.AddListener(Confirm);

            TextMeshProUGUI footer = CreateText(transform, "Footer", "Запись будет закреплена за первым персонажем рода", 18f, TextAlignmentOptions.Center, new Color(0.55f, 0.63f, 0.7f, 1f));
            footerText = footer;
            SetRect(footer.rectTransform, new Vector2(0.12f, 0.055f), new Vector2(0.88f, 0.12f));
        }

        private void Generate(PlayerGender gender)
        {
            identity = ImperialIdentityGenerator.Generate(gender, inquiry, survival, empathy, resolve);
            visibleAvatarIndex = FindPortraitIndex(identity.Gender, identity.PortraitId);
            Refresh();
        }

        private void ShiftAvatar(int direction)
        {
            if (identity == null)
                return;

            string[] portraitIds = GetPortraitIds(identity.Gender);
            if (portraitIds.Length == 0)
                return;

            visibleAvatarIndex = (visibleAvatarIndex + direction + portraitIds.Length) % portraitIds.Length;
            identity.PortraitId = portraitIds[visibleAvatarIndex];
            RefreshAvatar();
        }

        private void Refresh()
        {
            if (identity == null)
                return;

            nameText.text = identity.FullName;
            detailsText.text = useTurkish
                ? "YAŞ: " + identity.Age + "   •   ROL: " + TranslateRole(identity.Role).ToUpperInvariant()
                : "ВОЗРАСТ: " + identity.Age + "   •   РОЛЬ: " + identity.Role.ToUpperInvariant();
            biographyText.text = useTurkish ? GetTurkishBiography(identity) : identity.Biography;
            statusText.text = T("ДАННЫЕ НЕ ПОДТВЕРЖДЕНЫ", "VERİLER DOĞRULANMADI");
            RefreshAvatar();

            Color selected = new Color(0.05f, 0.52f, 0.4f, 1f);
            Color normal = new Color(0.04f, 0.25f, 0.32f, 1f);
            maleGraphic.color = identity.Gender == PlayerGender.Male ? selected : normal;
            femaleGraphic.color = identity.Gender == PlayerGender.Female ? selected : normal;
        }

        private void RefreshAvatar()
        {
            if (identity == null || avatarImage == null)
                return;

            backgroundImage.sprite = ProfileAvatarBuilderCatalog.GetBackgroundSprite(identity.BackgroundId);
            avatarImage.sprite = ProfileAvatarBuilderCatalog.GetPortraitSprite(identity.PortraitId);
            frameImage.sprite = ProfileAvatarBuilderCatalog.GetFrameSprite(identity.FrameId);
            avatarImage.color = avatarImage.sprite != null ? Color.white : new Color(0.2f, 0.28f, 0.34f, 1f);
            backgroundImage.color = backgroundImage.sprite != null ? Color.white : new Color(0.02f, 0.05f, 0.08f, 1f);
            frameImage.color = frameImage.sprite != null ? Color.white : Color.clear;
            portraitMetaText.text = useTurkish
                ? "ARKA PLAN: " + identity.BackgroundId.ToUpperInvariant() + "  •  ÇERÇEVE: " + identity.FrameId.ToUpperInvariant()
                : "ФОН: " + ProfileAvatarBuilderCatalog.GetBackgroundLabel(identity.BackgroundId)
                    + "  •  РАМКА: " + ProfileAvatarBuilderCatalog.GetFrameLabel(identity.FrameId);
        }

        private void Confirm()
        {
            if (identity == null || confirmed)
                return;

            statusText.text = T("ДАННЫЕ ПРИНЯТЫ • ФОРМИРУЕТСЯ РЕЕСТРОВАЯ ЗАПИСЬ", "VERİLER KABUL EDİLDİ • KAYIT OLUŞTURULUYOR");
            statusText.color = new Color(0.28f, 1f, 0.62f, 1f);
            confirmed = true;
        }

        private string GetTurkishBiography(ImperialGeneratedIdentity value)
        {
            return "Kurtarılan parçalı kayıtlar, bu kişinin " + TranslateRole(value.Role).ToLowerInvariant()
                + " olarak görev yaptığını gösteriyor. Kriyo kapsülüne nasıl girdiği ve yolculuğun ne kadar sürdüğü bilinmiyor. "
                + "Bellek arşivinde önemli boşluklar var; geçmişin bazı bölümleri başka bir kimliğe ait olabilir.";
        }

        private static string TranslateRole(string role)
        {
            switch (role)
            {
                case "Лаборант": case "Лаборантка": return "Laboratuvar görevlisi";
                case "Геномный архивист": case "Геномная архивистка": return "Genom arşivcisi";
                case "Инженер систем": return "Sistem mühendisi";
                case "Ксенобиолог": return "Ksenobiyolog";
                case "Картограф разломов": return "Yarık haritacısı";
                case "Техник реактора": return "Reaktör teknisyeni";
                case "Аналитик сигналов": return "Sinyal analisti";
                case "Исследователь Коррозии": case "Исследовательница Коррозии": return "Korozyon araştırmacısı";
                case "Пилот грузового челнока": return "Kargo mekiği pilotu";
                case "Разведчик окраин": case "Разведчица окраин": return "Sınır izcisi";
                case "Шахтёр астероидов": return "Asteroit madencisi";
                case "Механик дальнего рейса": return "Uzun menzil teknisyeni";
                case "Сборщик реликтов": case "Сборщица реликтов": return "Kalıntı toplayıcısı";
                case "Навигатор": return "Seyrüsefer uzmanı";
                case "Оператор криосклада": return "Kriyo depo operatörü";
                case "Колониальный агроном": case "Колониальная агрономка": return "Koloni tarım uzmanı";
                case "Полевой медик": case "Полевая медик": return "Saha sağlık görevlisi";
                case "Куратор переселенцев": return "Yerleşimci koordinatörü";
                case "Кураторка переселенцев": return "Yerleşimci koordinatörü";
                case "Дипломатический связной": case "Дипломатическая связная": return "Diplomatik irtibat görevlisi";
                case "Наставник кадетов": case "Наставница кадетов": return "Aday eğitmeni";
                case "Психолог экипажа": return "Mürettebat psikoloğu";
                case "Смотритель жилого сектора": case "Смотрительница жилого сектора": return "Yerleşim sektörü sorumlusu";
                case "Посредник караванов": case "Посредница караванов": return "Kervan aracısı";
                case "Хранитель памяти": case "Хранительница памяти": return "Hafıza muhafızı";
                case "Офицер охраны": return "Güvenlik subayı";
                case "Капитан патруля": return "Devriye kaptanı";
                case "Тактический координатор": case "Тактическая координаторка": return "Taktik koordinatörü";
                case "Спасатель": case "Спасательница": return "Kurtarma görevlisi";
                case "Инструктор ополчения": return "Milis eğitmeni";
                case "Оператор боевого дрона": return "Savaş dronu operatörü";
                case "Телохранитель": case "Телохранительница": return "Koruma görevlisi";
                case "Командир экспедиции": return "Sefer komutanı";
                default: return "Kayıtsız uzman";
            }
        }

        private string T(string russian, string turkish)
        {
            return useTurkish ? turkish : russian;
        }

        private static int FindPortraitIndex(PlayerGender gender, string portraitId)
        {
            string[] ids = GetPortraitIds(gender);
            for (int i = 0; i < ids.Length; i++)
            {
                if (string.Equals(ids[i], portraitId, System.StringComparison.Ordinal))
                    return i;
            }

            return 0;
        }

        private static string[] GetPortraitIds(PlayerGender gender)
        {
            string prefix = gender == PlayerGender.Female ? "female_" : "male_";
            string[] all = ProfileAvatarBuilderCatalog.PortraitIds;
            int count = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].StartsWith(prefix, System.StringComparison.Ordinal))
                    count++;
            }

            string[] result = new string[count];
            int write = 0;
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].StartsWith(prefix, System.StringComparison.Ordinal))
                    result[write++] = all[i];
            }

            return result;
        }

        private static SolidRuntimeGraphic CreateSolid(Transform parent, string name, Color color, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic));
            go.transform.SetParent(parent, false);
            SolidRuntimeGraphic graphic = go.GetComponent<SolidRuntimeGraphic>();
            graphic.color = color;
            SetRect(graphic.rectTransform, min, max);
            return graphic;
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color, Vector2 min, Vector2 max)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            SetRect(image.rectTransform, min, max);
            return image;
        }

        private static Button CreateButton(Transform parent, string name, string label, Vector2 min, Vector2 max, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(SolidRuntimeGraphic), typeof(Button));
            go.transform.SetParent(parent, false);
            SolidRuntimeGraphic graphic = go.GetComponent<SolidRuntimeGraphic>();
            graphic.color = color;
            graphic.raycastTarget = true;
            SetRect(graphic.rectTransform, min, max);
            AddOutline(go, new Color(0.2f, 0.72f, 0.84f, 0.9f));

            Button button = go.GetComponent<Button>();
            button.targetGraphic = graphic;
            TextMeshProUGUI text = CreateText(go.transform, "Label", label, 19f, TextAlignmentOptions.Center, Color.white);
            SetRect(text.rectTransform, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.95f));
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.enableAutoSizing = true;
            text.fontSizeMin = 13f;
            text.fontSizeMax = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private static void AddOutline(GameObject target, Color color)
        {
            Outline outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
        }

        private static void Stretch(RectTransform rect)
        {
            SetRect(rect, Vector2.zero, Vector2.one);
        }

        private static void SetRect(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
