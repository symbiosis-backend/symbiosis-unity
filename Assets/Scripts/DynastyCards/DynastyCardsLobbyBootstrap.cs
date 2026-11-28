using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.DynastyCards
{
    [DisallowMultipleComponent]
    public sealed class DynastyCardsLobbyBootstrap : MonoBehaviour
    {
        private int playerCount = 5;
        private TMP_Text countText;
        private TMP_Text seatsText;
        private TMP_Text statusText;
        private Button startButton;
        private Sprite roundedPanelSprite;
        private RectTransform rulesOverlay;

        private void Awake()
        {
            DynastyCardsAccess.ApplyLandscape();
            if (!DynastyCardsAccess.IsVerified)
            {
                BuildDeniedScreen();
                return;
            }

            playerCount = Mathf.Clamp(DynastyCardsSession.PlayerCount, 4, 7);
            BuildLobby();
            RefreshRoster();
        }

        private void BuildDeniedScreen()
        {
            Canvas canvas = DynastyCardsUi.CreateCanvas("DynastyCouncilAccessCanvas", new Vector2(2400f, 1080f));
            DynastyCardsUi.Panel(canvas.transform, "Background", DynastyCardsTheme.Background, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(canvas.transform, "Denied", "ДОСТУП ЗАКРЫТ\n\nРежим доступен только в подтверждённой серверной сессии Ozkullar.", 44f,
                DynastyCardsTheme.Text, TextAlignmentOptions.Center, new Vector2(0.2f, 0.38f), new Vector2(0.8f, 0.65f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Button(canvas.transform, "Back", "ВЕРНУТЬСЯ В MAIN", DynastyCardsTheme.PanelSoft,
                () => SceneManager.LoadScene("DynastyLegacy"), new Vector2(0.38f, 0.2f), new Vector2(0.62f, 0.3f), Vector2.zero, Vector2.zero);
        }

        private void BuildLobby()
        {
            roundedPanelSprite = CreateRoundedRectSprite();
            Canvas canvas = DynastyCardsUi.CreateCanvas("DynastyCouncilLobbyCanvas", new Vector2(2400f, 1080f));
            RectTransform background = DynastyCardsUi.Panel(canvas.transform, "BackgroundRoot", DynastyCardsTheme.Background, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sprite tableBackground = LoadSprite("DynastyCards/CouncilTableBackground");
            if (tableBackground != null)
            {
                Image image = background.GetComponent<Image>();
                image.sprite = tableBackground;
                image.color = new Color(0.62f, 0.72f, 0.76f, 1f);
            }
            DynastyCardsUi.Panel(background, "TopGlow", new Color(0f, 0.02f, 0.035f, 0.58f), new Vector2(0f, 0.72f), Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform safe = DynastyCardsUi.Panel(canvas.transform, "SafeAreaRoot", Color.clear, new Vector2(0.025f, 0.035f), new Vector2(0.975f, 0.965f), Vector2.zero, Vector2.zero);
            Button backButton = DynastyCardsUi.Button(safe, "BackButton", "<  КОСМОС", Color.white, () => SceneManager.LoadScene("DynastyLegacy"),
                new Vector2(0f, 0.88f), new Vector2(0.11f, 1f), Vector2.zero, new Vector2(-12f, 0f), 27f);
            SkinButton(backButton, new Color(0.8f, 0.9f, 0.93f, 1f));
            DynastyCardsUi.Text(safe, "Title", "ПЕСКИ ПРЕДАТЕЛЬСТВА", 54f, DynastyCardsTheme.Text, TextAlignmentOptions.Left,
                new Vector2(0.13f, 0.89f), new Vector2(0.58f, 1f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(safe, "Subtitle", "Закрытый прототип Совета Династии", 25f, DynastyCardsTheme.Muted, TextAlignmentOptions.Left,
                new Vector2(0.13f, 0.845f), new Vector2(0.58f, 0.9f), Vector2.zero, Vector2.zero);
            Button rulesButton = DynastyCardsUi.Button(safe, "RulesButton", "ПРАВИЛА", Color.white, ToggleRules,
                new Vector2(0.6f, 0.88f), new Vector2(0.705f, 1f), Vector2.zero, Vector2.zero, 23f);
            SkinButton(rulesButton, new Color(0.76f, 0.9f, 0.94f, 1f));

            string account = "Ozkullar";
            string dynasty = "Подтверждённая dev-сессия";
            if (ProfileService.I != null && ProfileService.I.Current != null)
            {
                if (!string.IsNullOrWhiteSpace(ProfileService.I.Current.DisplayName)) account = ProfileService.I.Current.DisplayName;
                if (!string.IsNullOrWhiteSpace(ProfileService.I.Current.DynastyName)) dynasty = ProfileService.I.Current.DynastyName;
            }
            DynastyCardsSession.HumanName = account;
            RectTransform badge = DynastyCardsUi.Panel(safe, "DeveloperBadge", new Color(DynastyCardsTheme.Cyan.r, DynastyCardsTheme.Cyan.g, DynastyCardsTheme.Cyan.b, 0.15f),
                new Vector2(0.72f, 0.88f), Vector2.one, Vector2.zero, Vector2.zero);
            ApplyGlass(badge, new Color(0.012f, 0.06f, 0.075f, 0.94f), new Color(0.1f, 0.7f, 0.84f, 0.8f), 1.5f);
            DynastyCardsUi.Text(badge, "Account", account + "  ·  " + dynasty + "\nВЕРИФИЦИРОВАННЫЙ ДОСТУП", 23f, DynastyCardsTheme.Cyan,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));

            RectTransform left = DynastyCardsUi.Panel(safe, "ModeBrief", new Color(0.03f, 0.07f, 0.12f, 0.96f), new Vector2(0f, 0.1f), new Vector2(0.31f, 0.81f), Vector2.zero, new Vector2(-14f, 0f));
            ApplyGlass(left, new Color(0.012f, 0.03f, 0.045f, 0.96f), new Color(0.68f, 0.5f, 0.23f, 0.78f), 2f);
            DynastyCardsUi.Text(left, "BriefTitle", "ЗАКРЫТЫЙ СОВЕТ", 37f, DynastyCardsTheme.Gold, TextAlignmentOptions.TopLeft,
                new Vector2(0.07f, 0.78f), new Vector2(0.93f, 0.94f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(left, "Brief", "После падения Империи Печать удерживает последнюю нить порядка. Верные защищают Хранителя, Адепты приближают Последний Отсчёт, а Сын Зеркала ждёт, пока все стороны уничтожат друг друга.\n\nРоли скрыты. Хранитель открыт. Доверять нельзя никому.",
                27f, DynastyCardsTheme.Text, TextAlignmentOptions.TopLeft, new Vector2(0.07f, 0.3f), new Vector2(0.93f, 0.76f), Vector2.zero, Vector2.zero);
            BuildRoleGallery(left);

            RectTransform center = DynastyCardsUi.Panel(safe, "TablePanel", DynastyCardsTheme.Panel, new Vector2(0.32f, 0.1f), new Vector2(0.71f, 0.81f), new Vector2(0f, 0f), new Vector2(-14f, 0f));
            ApplyGlass(center, new Color(0.012f, 0.035f, 0.052f, 0.96f), new Color(0.12f, 0.58f, 0.7f, 0.72f), 2f);
            DynastyCardsUi.Text(center, "TableTitle", "СТОЛ ПЕПЕЛЬНОЙ ПЕЧАТИ", 36f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.95f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(center, "TableState", "ЛОКАЛЬНЫЙ · ГОТОВ К ЗАПУСКУ", 22f, DynastyCardsTheme.Cyan, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.74f), new Vector2(0.95f, 0.82f), Vector2.zero, Vector2.zero);
            seatsText = DynastyCardsUi.Text(center, "Seats", string.Empty, 27f, DynastyCardsTheme.Text, TextAlignmentOptions.TopLeft,
                new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.72f), Vector2.zero, Vector2.zero);

            RectTransform right = DynastyCardsUi.Panel(safe, "SettingsPanel", DynastyCardsTheme.Panel, new Vector2(0.72f, 0.1f), Vector2.one, Vector2.zero, Vector2.zero);
            ApplyGlass(right, new Color(0.012f, 0.03f, 0.045f, 0.96f), new Color(0.68f, 0.5f, 0.23f, 0.78f), 2f);
            DynastyCardsUi.Text(right, "SettingsTitle", "ПАРАМЕТРЫ СТОЛА", 34f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.95f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(right, "CountLabel", "УЧАСТНИКОВ", 23f, DynastyCardsTheme.Muted, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.76f), Vector2.zero, Vector2.zero);
            Button minusButton = DynastyCardsUi.Button(right, "Minus", "-", Color.white, () => ChangeCount(-1),
                new Vector2(0.1f, 0.53f), new Vector2(0.32f, 0.66f), Vector2.zero, Vector2.zero, 40f);
            countText = DynastyCardsUi.Text(right, "Count", playerCount.ToString(), 54f, DynastyCardsTheme.Gold, TextAlignmentOptions.Center,
                new Vector2(0.34f, 0.51f), new Vector2(0.66f, 0.67f), Vector2.zero, Vector2.zero);
            Button plusButton = DynastyCardsUi.Button(right, "Plus", "+", Color.white, () => ChangeCount(1),
                new Vector2(0.68f, 0.53f), new Vector2(0.9f, 0.66f), Vector2.zero, Vector2.zero, 40f);
            SkinButton(minusButton, new Color(0.76f, 0.9f, 0.94f, 1f));
            SkinButton(plusButton, new Color(0.76f, 0.9f, 0.94f, 1f));
            DynastyCardsUi.Text(right, "Bots", "МЕСТА ЗАПОЛНЯЮТСЯ БОТАМИ\nСложность: стандартная", 23f, DynastyCardsTheme.Muted, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.48f), Vector2.zero, Vector2.zero);
            startButton = DynastyCardsUi.Button(right, "StartMatch", "НАЧАТЬ СОВЕТ", Color.white, StartMatch,
                new Vector2(0.08f, 0.1f), new Vector2(0.92f, 0.27f), Vector2.zero, Vector2.zero, 32f);
            SkinButton(startButton, new Color(1f, 0.82f, 0.4f, 1f));
            TMP_Text startLabel = startButton.GetComponentInChildren<TMP_Text>();
            if (startLabel != null) startLabel.color = DynastyCardsTheme.Background;

            statusText = DynastyCardsUi.Text(safe, "Footer", "Все правила и 80 карт загружены. Матч не влияет на экономику аккаунта.", 22f,
                DynastyCardsTheme.Muted, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(1f, 0.075f), Vector2.zero, Vector2.zero);
            BuildRulesOverlay(canvas.transform);
        }

        private void BuildRulesOverlay(Transform canvas)
        {
            rulesOverlay = DynastyCardsUi.Panel(canvas, "RulesModal", new Color(0f, 0f, 0f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform panel = DynastyCardsUi.Panel(rulesOverlay, "Panel", DynastyCardsTheme.Panel,
                new Vector2(0.15f, 0.1f), new Vector2(0.85f, 0.9f), Vector2.zero, Vector2.zero);
            ApplyGlass(panel, new Color(0.012f, 0.03f, 0.045f, 0.99f), new Color(0.72f, 0.52f, 0.22f, 0.92f), 2.5f);
            DynastyCardsUi.Text(panel, "Title", "ПРАВИЛА СОВЕТА", 43f, DynastyCardsTheme.Gold, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.96f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(panel, "Body",
                "ЦЕЛЬ\nХранитель и Верные побеждают, когда изгнаны все Адепты и Сын Зеркала. Адепты побеждают после падения Хранителя. Сын Зеркала должен остаться единственным.\n\n" +
                "ХОД\nВ начале хода игрок берёт 2 карты. Затем разыгрывает карты и завершает ход. Рука сокращается до текущего влияния. Обычно разрешено одно «Обвинение!» за ход.\n\n" +
                "АТАКА И ЗАЩИТА\nКарту можно нажать или перетащить на подсвеченную цель. «Алиби!» автоматически отменяет одно обвинение. Оружие меняет дальность, расстояние считается по живым участникам.\n\n" +
                "ПОСТОЯННЫЕ КАРТЫ\nОрдер, Свидетель, Вуаль, Зрение и Отсчёт остаются на столе. Удерживайте любую карту в руке, чтобы прочитать полное описание.",
                26f, DynastyCardsTheme.Text, TextAlignmentOptions.TopLeft,
                new Vector2(0.07f, 0.18f), new Vector2(0.93f, 0.83f), Vector2.zero, Vector2.zero);
            Button closeButton = DynastyCardsUi.Button(panel, "Close", "ЗАКРЫТЬ", Color.white, ToggleRules,
                new Vector2(0.36f, 0.045f), new Vector2(0.64f, 0.15f), Vector2.zero, Vector2.zero, 27f);
            SkinButton(closeButton, new Color(0.7f, 0.95f, 1f, 1f));
            rulesOverlay.gameObject.SetActive(false);
        }

        private void ToggleRules()
        {
            if (rulesOverlay == null) return;
            rulesOverlay.gameObject.SetActive(!rulesOverlay.gameObject.activeSelf);
            if (rulesOverlay.gameObject.activeSelf) rulesOverlay.SetAsLastSibling();
        }

        private void ChangeCount(int delta)
        {
            playerCount = Mathf.Clamp(playerCount + delta, 4, 7);
            RefreshRoster();
        }

        private void RefreshRoster()
        {
            if (countText != null) countText.text = playerCount.ToString();
            if (seatsText == null) return;
            string roster = "01  -  " + DynastyCardsSession.HumanName + "\n      Хозяин стола\n\n";
            string[] names = { "Аш-7", "Смотритель Ив", "Киноварь", "Номад Ро", "Тень Лян", "Мнема" };
            for (int i = 1; i < playerCount; i++)
                roster += (i + 1).ToString("00") + "  -  " + names[i - 1] + "\n      Бот · стандартный\n" + (i < playerCount - 1 ? "\n" : string.Empty);
            seatsText.text = roster;
            if (statusText != null) statusText.text = "Стол на " + playerCount + " участников: Ozkullar и " + (playerCount - 1) + " ботов.";
        }

        private void StartMatch()
        {
            if (startButton != null) startButton.interactable = false;
            DynastyCardsSession.Configure(playerCount, "Стол Пепельной Печати");
            if (!Application.CanStreamedLevelBeLoaded(DynastyCardsAccess.GameScene))
            {
                statusText.text = "Сцена игры не добавлена в Build Settings.";
                startButton.interactable = true;
                return;
            }
            DynastyCardsAccess.Load(DynastyCardsAccess.GameScene);
        }

        private void BuildRoleGallery(RectTransform parent)
        {
            string[] keys = { "Keeper", "Loyalist", "Cultist", "MirrorSon" };
            string[] labels = { "ХРАНИТЕЛЬ", "ВЕРНЫЙ", "АДЕПТ", "ЗЕРКАЛО" };
            for (int i = 0; i < keys.Length; i++)
            {
                float x0 = 0.055f + i * 0.225f;
                RectTransform tile = DynastyCardsUi.Panel(parent, "Role_" + keys[i], new Color(0.02f, 0.055f, 0.075f, 0.98f),
                    new Vector2(x0, 0.055f), new Vector2(x0 + 0.19f, 0.255f), Vector2.zero, Vector2.zero);
                ApplyGlass(tile, new Color(0.012f, 0.045f, 0.062f, 0.98f),
                    i < 2 ? new Color(0.7f, 0.54f, 0.25f, 0.78f) : new Color(0.46f, 0.28f, 0.7f, 0.8f), 1.2f);
                RectTransform art = DynastyCardsUi.Panel(tile, "Art", Color.white, new Vector2(0.08f, 0.23f), new Vector2(0.92f, 0.95f), Vector2.zero, Vector2.zero);
                Image image = art.GetComponent<Image>();
                image.sprite = LoadSprite("DynastyCards/Roles/" + keys[i]);
                image.preserveAspect = false;
                image.raycastTarget = false;
                DynastyCardsUi.Text(tile, "Label", labels[i], 15f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                    new Vector2(0.02f, 0.01f), new Vector2(0.98f, 0.23f), Vector2.zero, Vector2.zero);
            }
        }

        private static Sprite LoadSprite(string path)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(path);
            if (sprite != null) return sprite;
            Texture2D texture = global::DownloadedResources.Load<Texture2D>(path);
            return texture == null ? null : Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static void AddOutline(GameObject target, Color color, float distance)
        {
            Outline outline = target.GetComponent<Outline>();
            if (outline == null) outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
        }

        private void ApplyGlass(RectTransform target, Color fill, Color border, float borderSize)
        {
            if (target == null || roundedPanelSprite == null) return;
            Image image = target.GetComponent<Image>();
            if (image == null) return;
            image.sprite = roundedPanelSprite;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = fill;
            AddOutline(target.gameObject, border, borderSize);
        }

        private void SkinButton(Button button, Color tint)
        {
            if (button == null || roundedPanelSprite == null) return;
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.sprite = roundedPanelSprite;
                image.type = Image.Type.Sliced;
                image.preserveAspect = false;
                image.color = Color.Lerp(new Color(0.025f, 0.07f, 0.1f, 1f), tint, 0.24f);
                AddOutline(button.gameObject, Color.Lerp(new Color(0.2f, 0.42f, 0.5f, 0.8f), tint, 0.42f), 1.5f);
            }
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.font = LocalizedTextStyle.TmpFont;
                label.color = DynastyCardsTheme.Text;
            }
        }

        private static Sprite CreateRoundedRectSprite()
        {
            const int size = 96;
            const float radius = 18f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "DynastyCardsLobbyRoundedPanel";
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Max(Mathf.Abs(x - (size - 1) * 0.5f) - ((size - 1) * 0.5f - radius), 0f);
                    float qy = Mathf.Max(Mathf.Abs(y - (size - 1) * 0.5f) - ((size - 1) * 0.5f - radius), 0f);
                    float alpha = Mathf.Clamp01(radius + 0.8f - Mathf.Sqrt(qx * qx + qy * qy));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0u,
                SpriteMeshType.FullRect, new Vector4(24f, 24f, 24f, 24f));
        }
    }
}
