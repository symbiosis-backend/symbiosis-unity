using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.DynastyCards
{
    [DisallowMultipleComponent]
    public sealed class DynastyCardsGameBootstrap : MonoBehaviour
    {
        private DynastyMatchEngine engine;
        private RectTransform opponentsRoot;
        private RectTransform handViewport;
        private RectTransform handContent;
        private TMP_Text turnText;
        private TMP_Text pileText;
        private TMP_Text humanText;
        private TMP_Text hintText;
        private TMP_Text logText;
        private TMP_Text discardText;
        private TMP_Text inspectTitleText;
        private TMP_Text inspectBodyText;
        private TMP_Text chatStatusText;
        private TMP_Text microphoneLabel;
        private Image inspectArtwork;
        private Image discardArtwork;
        private Button endTurnButton;
        private RectTransform resultOverlay;
        private RectTransform cardInspectOverlay;
        private RectTransform animationLayer;
        private RectTransform localPlayerDock;
        private RectTransform discardPileRect;
        private RectTransform chatPanel;
        private RectTransform chatMessagesContent;
        private RectTransform chatBubbleLayer;
        private TMP_InputField chatInput;
        private ScrollRect chatScroll;
        private AudioSource voiceAudioSource;
        private AudioClip recordingClip;
        private string microphoneDevice;
        private bool microphoneRecording;
        private bool microphoneStarting;
        private float microphoneStartedAt;
        private Sprite cardBackSprite;
        private Sprite circleSprite;
        private Sprite roundedPanelSprite;
        private RectTransform humanPortrait;
        private RectTransform humanRoleBadge;
        private string humanPortraitKey;
        private string humanRoleKey;
        private string actionHeadline = string.Empty;
        private string latestActionDetail = "Совет собирается...";
        private string pendingEngineDetail = "Совет собирается...";
        private readonly Queue<CardAnimationRequest> cardAnimationQueue = new Queue<CardAnimationRequest>();
        private readonly List<AudioClip> voiceMessageClips = new List<AudioClip>();
        private readonly Dictionary<int, RectTransform> activeChatBubbles = new Dictionary<int, RectTransform>();
        private readonly Dictionary<int, Coroutine> activeChatBubbleRoutines = new Dictionary<int, Coroutine>();
        private bool animationRunning;
        private static readonly Dictionary<string, Sprite> ResourceSpriteCache = new Dictionary<string, Sprite>();
        private int selectedHandIndex = -1;
        private int begunTurn = -1;

        private void Awake()
        {
            DynastyCardsAccess.ApplyLandscape();
            if (!DynastyCardsAccess.IsVerified)
            {
                BuildDeniedScreen();
                return;
            }

            BuildGameUi();
            engine = new DynastyMatchEngine(DynastyCardsSession.PlayerCount, DynastyCardsSession.Seed, DynastyCardsSession.HumanName);
            engine.Changed += RefreshAll;
            engine.EventLogged += AddLog;
            engine.CardPlayed += OnCardPlayed;
            RefreshAll();
            StartCoroutine(RunMatch());
        }

        private void OnDestroy()
        {
            if (engine != null)
            {
                engine.Changed -= RefreshAll;
                engine.EventLogged -= AddLog;
                engine.CardPlayed -= OnCardPlayed;
            }
            if (microphoneRecording)
            {
                Microphone.End(microphoneDevice);
                microphoneRecording = false;
            }
            for (int i = 0; i < voiceMessageClips.Count; i++)
                if (voiceMessageClips[i] != null) Destroy(voiceMessageClips[i]);
            voiceMessageClips.Clear();
        }

        private void BuildDeniedScreen()
        {
            Canvas canvas = DynastyCardsUi.CreateCanvas("DynastyCouncilAccessCanvas", new Vector2(2400f, 1080f));
            DynastyCardsUi.Panel(canvas.transform, "Background", DynastyCardsTheme.Background, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(canvas.transform, "Denied", "ДОСТУП К СОВЕТУ ЗАКРЫТ\nТребуется подтверждённая сессия Ozkullar.", 46f, DynastyCardsTheme.Text,
                TextAlignmentOptions.Center, new Vector2(0.2f, 0.4f), new Vector2(0.8f, 0.65f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Button(canvas.transform, "Back", "ВЕРНУТЬСЯ В КОСМОС", DynastyCardsTheme.PanelSoft, () => SceneManager.LoadScene("DynastyLegacy"),
                new Vector2(0.38f, 0.2f), new Vector2(0.62f, 0.31f), Vector2.zero, Vector2.zero);
        }

        private void BuildGameUi()
        {
            Canvas canvas = DynastyCardsUi.CreateCanvas("DynastyCouncilGameCanvas", new Vector2(2400f, 1080f));
            RectTransform background = DynastyCardsUi.Panel(canvas.transform, "BackgroundRoot", DynastyCardsTheme.Background, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sprite tableSprite = LoadResourceSprite("DynastyCards/CouncilTableBackground");
            if (tableSprite != null)
            {
                Image tableImage = background.GetComponent<Image>();
                tableImage.sprite = tableSprite;
                tableImage.color = Color.white;
                tableImage.preserveAspect = false;
            }
            DynastyCardsUi.Panel(background, "TopShade", new Color(0f, 0.01f, 0.02f, 0.62f), new Vector2(0f, 0.86f), Vector2.one, Vector2.zero, Vector2.zero);
            DynastyCardsUi.Panel(background, "BottomShade", new Color(0f, 0.008f, 0.015f, 0.82f), Vector2.zero, new Vector2(1f, 0.34f), Vector2.zero, Vector2.zero);
            RectTransform safe = DynastyCardsUi.Panel(canvas.transform, "SafeAreaRoot", Color.clear, new Vector2(0.012f, 0.018f), new Vector2(0.988f, 0.982f), Vector2.zero, Vector2.zero);

            cardBackSprite = LoadResourceSprite("DynastyCards/CouncilCardBack");
            circleSprite = CreateCircleSprite();
            roundedPanelSprite = CreateRoundedRectSprite();

            RectTransform top = DynastyCardsUi.Panel(safe, "TopHUD", new Color(0.012f, 0.035f, 0.055f, 0.94f), new Vector2(0.015f, 0.89f), new Vector2(0.985f, 0.995f), Vector2.zero, Vector2.zero);
            ApplyGlass(top, new Color(0.012f, 0.035f, 0.052f, 0.96f), new Color(0.72f, 0.52f, 0.22f, 0.8f), 1.5f);
            Button pauseButton = DynastyCardsUi.Button(top, "Pause", "‹  ЛОББИ", Color.white, () => DynastyCardsAccess.Load(DynastyCardsAccess.LobbyScene),
                new Vector2(0.012f, 0.12f), new Vector2(0.13f, 0.88f), Vector2.zero, Vector2.zero, 23f);
            SkinButton(pauseButton, new Color(0.82f, 0.9f, 0.92f, 1f));
            turnText = DynastyCardsUi.Text(top, "Turn", "", 28f, DynastyCardsTheme.Gold, TextAlignmentOptions.Center,
                new Vector2(0.2f, 0.47f), new Vector2(0.7f, 0.98f), Vector2.zero, Vector2.zero);
            logText = DynastyCardsUi.Text(top, "Action", "Совет собирается...", 17f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                new Vector2(0.17f, 0.02f), new Vector2(0.73f, 0.49f), Vector2.zero, Vector2.zero);
            logText.enableAutoSizing = true;
            logText.fontSizeMin = 13f;
            logText.fontSizeMax = 18f;
            pileText = DynastyCardsUi.Text(top, "Piles", "", 20f, DynastyCardsTheme.Muted, TextAlignmentOptions.Right,
                new Vector2(0.72f, 0.18f), new Vector2(0.855f, 0.86f), Vector2.zero, Vector2.zero);
            Button chatButton = DynastyCardsUi.Button(top, "BattleChat", "ЧАТ", Color.white, ToggleBattleChat,
                new Vector2(0.875f, 0.12f), new Vector2(0.988f, 0.88f), Vector2.zero, Vector2.zero, 22f);
            SkinButton(chatButton, new Color(0.72f, 0.9f, 0.94f, 1f));

            opponentsRoot = DynastyCardsUi.Panel(safe, "OpponentSeatRoot", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            RectTransform piles = DynastyCardsUi.Panel(safe, "CentralPiles", Color.clear, new Vector2(0.37f, 0.365f), new Vector2(0.63f, 0.68f), Vector2.zero, Vector2.zero);
            CreatePile(piles, "DrawPile", "АРХИВ", cardBackSprite, new Vector2(0.08f, 0.08f), new Vector2(0.43f, 0.92f));
            RectTransform discard = CreatePile(piles, "DiscardPile", "СБРОС", null, new Vector2(0.57f, 0.08f), new Vector2(0.92f, 0.92f));
            discardPileRect = discard;
            RectTransform discardArtRect = DynastyCardsUi.Panel(discard, "Artwork", Color.clear, new Vector2(0.06f, 0.18f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
            discardArtwork = discardArtRect.GetComponent<Image>();
            discardArtwork.preserveAspect = false;
            discardArtwork.raycastTarget = false;
            discardText = DynastyCardsUi.Text(discard, "CardName", "ПУСТО", 20f, DynastyCardsTheme.Muted, TextAlignmentOptions.Center,
                new Vector2(0.04f, 0.02f), new Vector2(0.96f, 0.21f), Vector2.zero, Vector2.zero);

            RectTransform human = DynastyCardsUi.Panel(safe, "LocalPlayerDock", new Color(0.018f, 0.045f, 0.07f, 0.97f), new Vector2(0.012f, 0.015f), new Vector2(0.225f, 0.335f), Vector2.zero, Vector2.zero);
            localPlayerDock = human;
            ApplyGlass(human, new Color(0.012f, 0.032f, 0.05f, 0.96f), new Color(0.75f, 0.56f, 0.25f, 0.85f), 2f);
            humanPortrait = DynastyCardsUi.Panel(human, "Portrait", new Color(0.12f, 0.28f, 0.32f, 1f), new Vector2(0.035f, 0.38f), new Vector2(0.34f, 0.82f), Vector2.zero, Vector2.zero);
            humanPortrait.GetComponent<Image>().sprite = circleSprite;
            humanRoleBadge = DynastyCardsUi.Panel(human, "RoleBadge", new Color(0.04f, 0.09f, 0.12f, 1f), new Vector2(0.22f, 0.055f), new Vector2(0.37f, 0.27f), Vector2.zero, Vector2.zero);
            humanRoleBadge.GetComponent<Image>().sprite = circleSprite;
            humanText = DynastyCardsUi.Text(human, "Identity", "", 21f, DynastyCardsTheme.Text, TextAlignmentOptions.TopLeft,
                new Vector2(0.35f, 0.09f), new Vector2(0.92f, 0.91f), new Vector2(0f, 0f), Vector2.zero);
            RectTransform humanTextRect = humanText.rectTransform;
            humanTextRect.offsetMin = new Vector2(0f, 0f);

            DynastyCardsUi.Text(safe, "HandTitle", "ВАША РУКА", 20f, DynastyCardsTheme.Gold, TextAlignmentOptions.Left,
                new Vector2(0.245f, 0.32f), new Vector2(0.84f, 0.36f), Vector2.zero, Vector2.zero);
            handViewport = DynastyCardsUi.Panel(safe, "HandViewport", new Color(0.005f, 0.015f, 0.025f, 0.72f), new Vector2(0.235f, 0.015f), new Vector2(0.845f, 0.315f), Vector2.zero, Vector2.zero);
            ApplyGlass(handViewport, new Color(0.004f, 0.014f, 0.022f, 0.9f), new Color(0.55f, 0.43f, 0.24f, 0.65f), 1.5f);
            Mask mask = handViewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            ScrollRect scroll = handViewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            handContent = DynastyCardsUi.Panel(handViewport, "HandContent", Color.clear, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            handContent.pivot = new Vector2(0f, 0.5f);
            scroll.viewport = handViewport;
            scroll.content = handContent;

            RectTransform actions = DynastyCardsUi.Panel(safe, "ActionPanel", new Color(0.018f, 0.045f, 0.07f, 0.97f), new Vector2(0.855f, 0.015f), new Vector2(0.988f, 0.335f), Vector2.zero, Vector2.zero);
            ApplyGlass(actions, new Color(0.012f, 0.035f, 0.052f, 0.97f), new Color(0.1f, 0.67f, 0.84f, 0.75f), 2f);
            hintText = DynastyCardsUi.Text(actions, "Hint", "", 20f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.5f), new Vector2(0.94f, 0.94f), Vector2.zero, Vector2.zero);
            Button cancelButton = DynastyCardsUi.Button(actions, "Cancel", "СБРОСИТЬ ВЫБОР", Color.white, CancelSelection,
                new Vector2(0.08f, 0.29f), new Vector2(0.92f, 0.47f), Vector2.zero, Vector2.zero, 18f);
            SkinButton(cancelButton, new Color(0.72f, 0.88f, 0.92f, 1f));
            endTurnButton = DynastyCardsUi.Button(actions, "EndTurn", "ЗАВЕРШИТЬ ХОД", Color.white, EndHumanTurn,
                new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.25f), Vector2.zero, Vector2.zero, 20f);
            SkinButton(endTurnButton, new Color(1f, 0.82f, 0.38f, 1f));
            TMP_Text endLabel = endTurnButton.GetComponentInChildren<TMP_Text>();
            if (endLabel != null) endLabel.color = DynastyCardsTheme.Background;

            chatBubbleLayer = DynastyCardsUi.Panel(canvas.transform, "ChatBubbleLayer", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            chatBubbleLayer.GetComponent<Image>().raycastTarget = false;
            animationLayer = DynastyCardsUi.Panel(canvas.transform, "CardAnimationLayer", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            animationLayer.GetComponent<Image>().raycastTarget = false;
            BuildBattleChat(canvas.transform);
            BuildCardInspectOverlay(canvas.transform);
            BuildResultOverlay(canvas.transform);
        }

        private RectTransform CreatePile(Transform parent, string name, string caption, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax)
        {
            RectTransform pile = DynastyCardsUi.Panel(parent, name, new Color(0.025f, 0.065f, 0.08f, 0.92f), anchorMin, anchorMax, Vector2.zero, Vector2.zero);
            Image image = pile.GetComponent<Image>();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.color = Color.white;
                image.preserveAspect = true;
                AddOutline(pile.gameObject, new Color(DynastyCardsTheme.Gold.r, DynastyCardsTheme.Gold.g, DynastyCardsTheme.Gold.b, 0.75f), 2f);
            }
            else
                ApplyGlass(pile, new Color(0.012f, 0.035f, 0.052f, 0.96f), new Color(0.68f, 0.5f, 0.23f, 0.78f), 2f);
            DynastyCardsUi.Text(pile, "Caption", caption, 18f, DynastyCardsTheme.Gold, TextAlignmentOptions.Center,
                new Vector2(0f, -0.13f), new Vector2(1f, 0.02f), Vector2.zero, Vector2.zero);
            return pile;
        }

        private static void AddOutline(GameObject target, Color color, float distance)
        {
            Outline outline = target.GetComponent<Outline>();
            if (outline == null) outline = target.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
            outline.useGraphicAlpha = true;
        }

        private static Sprite LoadResourceSprite(string path)
        {
            if (ResourceSpriteCache.TryGetValue(path, out Sprite cached) && cached != null)
                return cached;
            Sprite importedSprite = global::DownloadedResources.Load<Sprite>(path);
            if (importedSprite != null)
            {
                ResourceSpriteCache[path] = importedSprite;
                return importedSprite;
            }
            Texture2D texture = global::DownloadedResources.Load<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogWarning("[DynastyCards] Texture not found: Resources/" + path);
                return null;
            }
            Sprite created = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
            ResourceSpriteCache[path] = created;
            return created;
        }

        private void SkinButton(Button button, Color tint)
        {
            if (button == null || roundedPanelSprite == null) return;
            Image image = button.GetComponent<Image>();
            if (image == null) return;
            image.sprite = roundedPanelSprite;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = Color.Lerp(new Color(0.025f, 0.07f, 0.1f, 1f), tint, 0.24f);
            AddOutline(button.gameObject, Color.Lerp(new Color(0.22f, 0.42f, 0.5f, 0.8f), tint, 0.42f), 1.5f);
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.font = LocalizedTextStyle.TmpFont;
                text.color = DynastyCardsTheme.Text;
            }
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

        private static Sprite CreateCircleSprite()
        {
            const int size = 96;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "DynastyCardsRuntimeCircle";
            float center = (size - 1) * 0.5f;
            float radius = center - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float alpha = Mathf.Clamp01(radius + 1f - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CreateRoundedRectSprite()
        {
            const int size = 96;
            const float radius = 18f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "DynastyCardsRoundedPanel";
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
                SpriteMeshType.FullRect, new Vector4(22f, 22f, 22f, 22f));
        }

        private bool TryAddAvatar(RectTransform portrait, int index)
        {
            string path = index % 2 == 0
                ? "ProfileAvatars/AvatarsMale/Avatar" + (5 + Mathf.Abs(index) % 5)
                : "ProfileAvatars/AvatarsFemale/AvatarFemale" + (1 + Mathf.Abs(index) % 9);
            return TryAddPortraitSprite(portrait, LoadResourceSprite(path), "AvatarArt");
        }

        private bool TryAddCharacterAvatar(RectTransform portrait, DynastyCharacter character, int fallbackIndex)
        {
            Sprite avatar = character == null || string.IsNullOrWhiteSpace(character.AbilityKey)
                ? null
                : LoadResourceSprite("DynastyCards/Characters/" + character.AbilityKey);
            return avatar != null ? TryAddPortraitSprite(portrait, avatar, "CharacterArt") : TryAddAvatar(portrait, fallbackIndex);
        }

        private bool TryAddRoleArt(RectTransform portrait, DynastyRole role)
        {
            return TryAddPortraitSprite(portrait, LoadResourceSprite("DynastyCards/Roles/" + role), "RoleArt");
        }

        private bool TryAddPortraitSprite(RectTransform portrait, Sprite avatar, string objectName)
        {
            if (portrait == null || avatar == null) return false;

            Mask mask = portrait.GetComponent<Mask>();
            if (mask == null) mask = portrait.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            AddOutline(portrait.gameObject, DynastyCardsTheme.Gold, 2f);
            RectTransform art = DynastyCardsUi.Panel(portrait, objectName, Color.white, Vector2.zero, Vector2.one, new Vector2(3f, 3f), new Vector2(-3f, -3f));
            Image image = art.GetComponent<Image>();
            image.sprite = avatar;
            image.preserveAspect = false;
            image.raycastTarget = false;
            return true;
        }

        private void RefreshHumanArt(DynastyPlayer human)
        {
            if (human == null) return;
            string portraitKey = human.Character == null ? string.Empty : human.Character.AbilityKey;
            if (humanPortrait != null && humanPortraitKey != portraitKey)
            {
                ClearChildren(humanPortrait);
                if (!TryAddCharacterAvatar(humanPortrait, human.Character, 0))
                    DynastyCardsUi.Text(humanPortrait, "Glyph", Initials(human.Character == null ? human.Name : human.Character.Name), 30f,
                        DynastyCardsTheme.Gold, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                humanPortraitKey = portraitKey;
            }

            string roleKey = human.Role.ToString();
            if (humanRoleBadge != null && humanRoleKey != roleKey)
            {
                ClearChildren(humanRoleBadge);
                TryAddRoleArt(humanRoleBadge, human.Role);
                humanRoleKey = roleKey;
            }
        }

        private void BuildBattleChat(Transform canvas)
        {
            voiceAudioSource = gameObject.AddComponent<AudioSource>();
            voiceAudioSource.playOnAwake = false;
            voiceAudioSource.loop = false;

            chatPanel = DynastyCardsUi.Panel(canvas, "BattleChatPanel", new Color(0.008f, 0.025f, 0.04f, 0.99f),
                new Vector2(0.67f, 0.17f), new Vector2(0.985f, 0.875f), Vector2.zero, Vector2.zero);
            ApplyGlass(chatPanel, new Color(0.008f, 0.026f, 0.042f, 0.99f), new Color(0.16f, 0.7f, 0.84f, 0.9f), 2.2f);
            DynastyCardsUi.Text(chatPanel, "Title", "БОЕВОЙ ЧАТ", 29f, DynastyCardsTheme.Gold, TextAlignmentOptions.Left,
                new Vector2(0.045f, 0.9f), new Vector2(0.7f, 0.985f), Vector2.zero, Vector2.zero);
            Button close = DynastyCardsUi.Button(chatPanel, "Close", "ЗАКРЫТЬ", Color.white, ToggleBattleChat,
                new Vector2(0.74f, 0.91f), new Vector2(0.955f, 0.975f), Vector2.zero, Vector2.zero, 17f);
            SkinButton(close, new Color(0.7f, 0.88f, 0.92f, 1f));

            RectTransform viewport = DynastyCardsUi.Panel(chatPanel, "MessagesViewport", new Color(0.004f, 0.014f, 0.024f, 0.94f),
                new Vector2(0.045f, 0.25f), new Vector2(0.955f, 0.89f), Vector2.zero, Vector2.zero);
            ApplyGlass(viewport, new Color(0.004f, 0.014f, 0.024f, 0.94f), new Color(0.25f, 0.5f, 0.58f, 0.55f), 1f);
            RectMask2D viewportMask = viewport.gameObject.AddComponent<RectMask2D>();
            viewportMask.padding = new Vector4(3f, 3f, 3f, 3f);
            chatMessagesContent = DynastyCardsUi.Panel(viewport, "Messages", Color.clear,
                new Vector2(0f, 1f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            chatMessagesContent.pivot = new Vector2(0.5f, 1f);
            chatMessagesContent.anchoredPosition = Vector2.zero;
            chatMessagesContent.sizeDelta = Vector2.zero;
            chatMessagesContent.GetComponent<Image>().raycastTarget = false;
            VerticalLayoutGroup layout = chatMessagesContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 10, 10);
            layout.spacing = 9f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            ContentSizeFitter fitter = chatMessagesContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            chatScroll = viewport.gameObject.AddComponent<ScrollRect>();
            chatScroll.viewport = viewport;
            chatScroll.content = chatMessagesContent;
            chatScroll.horizontal = false;
            chatScroll.vertical = true;
            chatScroll.movementType = ScrollRect.MovementType.Clamped;

            chatInput = CreateBattleChatInput(chatPanel, "MessageInput", "Введите сообщение...",
                new Vector2(0.045f, 0.135f), new Vector2(0.705f, 0.225f));
            Button send = DynastyCardsUi.Button(chatPanel, "Send", "ОТПРАВИТЬ", Color.white, SendBattleText,
                new Vector2(0.725f, 0.135f), new Vector2(0.955f, 0.225f), Vector2.zero, Vector2.zero, 17f);
            SkinButton(send, new Color(0.72f, 0.9f, 0.94f, 1f));

            Button microphone = DynastyCardsUi.Button(chatPanel, "Microphone", "ГОЛОСОВОЕ", Color.white, ToggleVoiceRecording,
                new Vector2(0.045f, 0.035f), new Vector2(0.43f, 0.115f), Vector2.zero, Vector2.zero, 17f);
            SkinButton(microphone, new Color(0.82f, 0.64f, 0.3f, 1f));
            microphoneLabel = microphone.GetComponentInChildren<TMP_Text>();
            chatStatusText = DynastyCardsUi.Text(chatPanel, "Status", "Нажмите, чтобы начать запись", 15f, DynastyCardsTheme.Muted, TextAlignmentOptions.Left,
                new Vector2(0.46f, 0.03f), new Vector2(0.955f, 0.12f), Vector2.zero, Vector2.zero);

            AddBattleChatRow(-1, "СИСТЕМА", "Боевой канал открыт. Текст показывается в облачке у отправителя.", null, 0f);
            chatPanel.gameObject.SetActive(false);
        }

        private TMP_InputField CreateBattleChatInput(Transform parent, string objectName, string placeholderValue, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(TMP_InputField));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.transform as RectTransform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            Image background = root.GetComponent<Image>();
            background.sprite = roundedPanelSprite;
            background.type = Image.Type.Sliced;
            background.color = new Color(0.025f, 0.07f, 0.095f, 0.98f);
            AddOutline(root, new Color(0.2f, 0.52f, 0.62f, 0.65f), 1f);

            GameObject areaObject = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
            areaObject.transform.SetParent(root.transform, false);
            RectTransform area = areaObject.transform as RectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(18f, 6f);
            area.offsetMax = new Vector2(-18f, -6f);
            TMP_Text value = DynastyCardsUi.Text(area, "Text", string.Empty, 18f, DynastyCardsTheme.Text, TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            TMP_Text placeholder = DynastyCardsUi.Text(area, "Placeholder", placeholderValue, 18f, new Color(0.58f, 0.72f, 0.78f, 0.72f), TextAlignmentOptions.MidlineLeft,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            TMP_InputField input = root.GetComponent<TMP_InputField>();
            input.targetGraphic = background;
            input.textViewport = area;
            input.textComponent = value;
            input.placeholder = placeholder;
            input.characterLimit = 180;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = TMP_InputField.ContentType.Standard;
            input.onSubmit.AddListener(_ => SendBattleText());
            return input;
        }

        private void ToggleBattleChat()
        {
            if (chatPanel == null) return;
            bool show = !chatPanel.gameObject.activeSelf;
            if (!show && microphoneStarting)
            {
                SetChatStatus("Дождитесь ответа системы на запрос микрофона.", DynastyCardsTheme.Muted);
                return;
            }
            if (!show && microphoneRecording)
                StopVoiceRecordingAndSend();
            chatPanel.gameObject.SetActive(show);
            if (show)
            {
                chatPanel.SetAsLastSibling();
                StartCoroutine(ScrollBattleChatToBottom());
            }
        }

        private void SendBattleText()
        {
            if (chatInput == null || engine == null) return;
            string value = chatInput.text == null ? string.Empty : chatInput.text.Trim();
            if (string.IsNullOrWhiteSpace(value)) return;
            if (value.Length > 180) value = value.Substring(0, 180);
            chatInput.text = string.Empty;
            ReceiveBattleText(0, value);
            chatInput.ActivateInputField();
        }

        public void ReceiveBattleText(int senderSeat, string message)
        {
            if (engine == null || string.IsNullOrWhiteSpace(message)) return;
            if (senderSeat < 0 || senderSeat >= engine.Players.Count) return;
            string safe = message.Trim();
            if (safe.Length > 180) safe = safe.Substring(0, 180);
            string sender = engine.Players[senderSeat].Name;
            AddBattleChatRow(senderSeat, sender, safe, null, 0f);
            ShowBattleChatBubble(senderSeat, safe);
        }

        private void AddBattleChatRow(int senderSeat, string sender, string message, AudioClip voiceClip, float duration)
        {
            if (chatMessagesContent == null) return;
            RectTransform row = DynastyCardsUi.Panel(chatMessagesContent, "ChatMessage", new Color(0.016f, 0.052f, 0.075f, 0.96f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ApplyGlass(row, new Color(0.014f, 0.046f, 0.068f, 0.96f),
                senderSeat == 0 ? new Color(0.7f, 0.52f, 0.23f, 0.72f) : new Color(0.12f, 0.55f, 0.67f, 0.62f), 1f);
            LayoutElement element = row.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = voiceClip == null ? 82f : 94f;
            string senderText = EscapeChatText(sender).ToUpperInvariant();
            DynastyCardsUi.Text(row, "Sender", senderText, 15f, senderSeat == 0 ? DynastyCardsTheme.Gold : DynastyCardsTheme.Cyan,
                TextAlignmentOptions.Left, new Vector2(0.035f, 0.64f), new Vector2(0.965f, 0.95f), Vector2.zero, Vector2.zero);
            if (voiceClip == null)
            {
                TMP_Text body = DynastyCardsUi.Text(row, "Body", EscapeChatText(message), 18f, DynastyCardsTheme.Text,
                    TextAlignmentOptions.TopLeft, new Vector2(0.035f, 0.08f), new Vector2(0.965f, 0.66f), Vector2.zero, Vector2.zero);
                body.enableAutoSizing = true;
                body.fontSizeMin = 14f;
                body.fontSizeMax = 18f;
            }
            else
            {
                AudioClip captured = voiceClip;
                Button play = DynastyCardsUi.Button(row, "PlayVoice", "СЛУШАТЬ  " + duration.ToString("0.0") + " С", Color.white,
                    () => PlayVoiceMessage(captured), new Vector2(0.035f, 0.1f), new Vector2(0.62f, 0.6f), Vector2.zero, Vector2.zero, 17f);
                SkinButton(play, new Color(0.72f, 0.9f, 0.94f, 1f));
                DynastyCardsUi.Text(row, "VoiceType", "ГОЛОСОВОЕ СООБЩЕНИЕ", 14f, DynastyCardsTheme.Muted,
                    TextAlignmentOptions.Right, new Vector2(0.64f, 0.12f), new Vector2(0.965f, 0.58f), Vector2.zero, Vector2.zero);
            }
            int excessRows = chatMessagesContent.childCount - 40;
            for (int i = 0; i < excessRows; i++)
            {
                GameObject oldest = chatMessagesContent.GetChild(i).gameObject;
                oldest.SetActive(false);
                Destroy(oldest);
            }
            StartCoroutine(ScrollBattleChatToBottom());
        }

        private IEnumerator ScrollBattleChatToBottom()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            if (chatScroll != null) chatScroll.verticalNormalizedPosition = 0f;
        }

        private static string EscapeChatText(string value)
        {
            return string.IsNullOrEmpty(value) ? string.Empty : value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private void ToggleVoiceRecording()
        {
            if (microphoneStarting) return;
            if (microphoneRecording)
                StopVoiceRecordingAndSend();
            else
            {
                microphoneStarting = true;
                StartCoroutine(BeginVoiceRecording());
            }
        }

        private IEnumerator BeginVoiceRecording()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
                float permissionDeadline = Time.realtimeSinceStartup + 12f;
                while (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone) &&
                       Time.realtimeSinceStartup < permissionDeadline)
                    yield return null;
            }
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                microphoneStarting = false;
                SetChatStatus("Нет разрешения на использование микрофона.", DynastyCardsTheme.Danger);
                yield break;
            }
#else
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
                yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
            if (!Application.HasUserAuthorization(UserAuthorization.Microphone))
            {
                microphoneStarting = false;
                SetChatStatus("Нет разрешения на использование микрофона.", DynastyCardsTheme.Danger);
                yield break;
            }
#endif
            if (Microphone.devices == null || Microphone.devices.Length == 0)
            {
                microphoneStarting = false;
                SetChatStatus("Микрофон не найден.", DynastyCardsTheme.Danger);
                yield break;
            }

            microphoneDevice = Microphone.devices[0];
            recordingClip = Microphone.Start(microphoneDevice, false, 30, 44100);
            if (recordingClip == null)
            {
                microphoneStarting = false;
                SetChatStatus("Не удалось начать запись.", DynastyCardsTheme.Danger);
                yield break;
            }
            microphoneStarting = false;
            microphoneRecording = true;
            microphoneStartedAt = Time.realtimeSinceStartup;
            if (microphoneLabel != null) microphoneLabel.text = "ОТПРАВИТЬ ЗАПИСЬ";
            SetChatStatus("Идёт запись... максимум 30 секунд.", new Color(1f, 0.72f, 0.45f, 1f));
            StartCoroutine(AutoFinishVoiceRecording());
        }

        private IEnumerator AutoFinishVoiceRecording()
        {
            while (microphoneRecording && Time.realtimeSinceStartup - microphoneStartedAt < 29.5f)
                yield return null;
            if (microphoneRecording)
                StopVoiceRecordingAndSend();
        }

        private void StopVoiceRecordingAndSend()
        {
            if (!microphoneRecording) return;
            int sampleFrames = Mathf.Max(0, Microphone.GetPosition(microphoneDevice));
            Microphone.End(microphoneDevice);
            microphoneRecording = false;
            if (microphoneLabel != null) microphoneLabel.text = "ГОЛОСОВОЕ";

            AudioClip source = recordingClip;
            recordingClip = null;
            if (source == null || sampleFrames < source.frequency * 0.35f)
            {
                if (source != null) Destroy(source);
                SetChatStatus("Запись слишком короткая.", DynastyCardsTheme.Muted);
                return;
            }

            int channels = Mathf.Max(1, source.channels);
            float[] samples = new float[sampleFrames * channels];
            if (!source.GetData(samples, 0))
            {
                Destroy(source);
                SetChatStatus("Не удалось обработать запись.", DynastyCardsTheme.Danger);
                return;
            }
            AudioClip messageClip = AudioClip.Create("DynastyVoiceMessage", sampleFrames, channels, source.frequency, false);
            messageClip.SetData(samples, 0);
            float duration = (float)sampleFrames / source.frequency;
            Destroy(source);
            voiceMessageClips.Add(messageClip);
            string sender = engine != null && engine.Players.Count > 0 ? engine.Players[0].Name : DynastyCardsSession.HumanName;
            AddBattleChatRow(0, sender, string.Empty, messageClip, duration);
            SetChatStatus("Голосовое сообщение отправлено.", DynastyCardsTheme.Cyan);
        }

        private void PlayVoiceMessage(AudioClip clip)
        {
            if (clip == null || voiceAudioSource == null) return;
            voiceAudioSource.Stop();
            voiceAudioSource.clip = clip;
            voiceAudioSource.Play();
            SetChatStatus("Воспроизводится голосовое сообщение...", DynastyCardsTheme.Cyan);
        }

        private void SetChatStatus(string value, Color color)
        {
            if (chatStatusText == null) return;
            chatStatusText.text = value;
            chatStatusText.color = color;
        }

        private void ShowBattleChatBubble(int senderSeat, string message)
        {
            if (chatBubbleLayer == null) return;
            RectTransform sender = GetSeatRect(senderSeat);
            if (sender == null) return;
            if (activeChatBubbleRoutines.TryGetValue(senderSeat, out Coroutine previousRoutine) && previousRoutine != null)
                StopCoroutine(previousRoutine);
            if (activeChatBubbles.TryGetValue(senderSeat, out RectTransform previousBubble) && previousBubble != null)
            {
                previousBubble.gameObject.SetActive(false);
                Destroy(previousBubble.gameObject);
            }

            string visibleMessage = message.Length > 110 ? message.Substring(0, 107) + "..." : message;
            RectTransform bubble = DynastyCardsUi.Panel(chatBubbleLayer, "ChatBubble_" + senderSeat, new Color(0.01f, 0.04f, 0.06f, 0.97f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-165f, -43f), new Vector2(165f, 43f));
            ApplyGlass(bubble, new Color(0.008f, 0.04f, 0.06f, 0.97f),
                senderSeat == 0 ? new Color(0.82f, 0.61f, 0.26f, 0.95f) : new Color(0.2f, 0.78f, 0.9f, 0.9f), 2f);
            bubble.GetComponent<Image>().raycastTarget = false;
            TMP_Text text = DynastyCardsUi.Text(bubble, "Text", EscapeChatText(visibleMessage), 18f, DynastyCardsTheme.Text,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));
            text.enableAutoSizing = true;
            text.fontSizeMin = 13f;
            text.fontSizeMax = 18f;
            text.raycastTarget = false;

            Vector3 world = sender.TransformPoint(sender.rect.center);
            Vector2 center = chatBubbleLayer.InverseTransformPoint(world);
            center.y += senderSeat == 0 ? sender.rect.height * 0.5f + 62f : -(sender.rect.height * 0.5f + 58f);
            bubble.anchoredPosition = center;
            bubble.SetAsLastSibling();
            activeChatBubbles[senderSeat] = bubble;
            Coroutine routine = StartCoroutine(HideBattleChatBubble(senderSeat, bubble));
            activeChatBubbleRoutines[senderSeat] = routine;
        }

        private IEnumerator HideBattleChatBubble(int senderSeat, RectTransform bubble)
        {
            yield return new WaitForSecondsRealtime(4f);
            if (bubble == null) yield break;
            CanvasGroup group = bubble.gameObject.AddComponent<CanvasGroup>();
            float elapsed = 0f;
            while (elapsed < 0.55f && bubble != null)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(elapsed / 0.55f);
                yield return null;
            }
            if (bubble != null) Destroy(bubble.gameObject);
            if (activeChatBubbles.TryGetValue(senderSeat, out RectTransform current) && current == bubble)
                activeChatBubbles.Remove(senderSeat);
            activeChatBubbleRoutines.Remove(senderSeat);
        }

        private void BuildCardInspectOverlay(Transform canvas)
        {
            cardInspectOverlay = DynastyCardsUi.Panel(canvas, "CardInspectOverlay", Color.clear, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            cardInspectOverlay.GetComponent<Image>().raycastTarget = false;
            RectTransform panel = DynastyCardsUi.Panel(cardInspectOverlay, "Panel", new Color(0.01f, 0.025f, 0.04f, 0.99f),
                new Vector2(0.36f, 0.2f), new Vector2(0.64f, 0.79f), Vector2.zero, Vector2.zero);
            ApplyGlass(panel, new Color(0.008f, 0.026f, 0.042f, 0.99f), new Color(0.78f, 0.58f, 0.25f, 0.95f), 2.5f);
            panel.GetComponent<Image>().raycastTarget = false;

            RectTransform art = DynastyCardsUi.Panel(panel, "Artwork", Color.white, new Vector2(0.055f, 0.39f), new Vector2(0.945f, 0.94f), Vector2.zero, Vector2.zero);
            inspectArtwork = art.GetComponent<Image>();
            inspectArtwork.preserveAspect = false;
            inspectArtwork.raycastTarget = false;
            inspectTitleText = DynastyCardsUi.Text(panel, "Title", string.Empty, 31f, DynastyCardsTheme.Gold, TextAlignmentOptions.Center,
                new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.39f), Vector2.zero, Vector2.zero);
            inspectBodyText = DynastyCardsUi.Text(panel, "Body", string.Empty, 21f, DynastyCardsTheme.Text, TextAlignmentOptions.TopLeft,
                new Vector2(0.085f, 0.085f), new Vector2(0.915f, 0.27f), Vector2.zero, Vector2.zero);
            TMP_Text holdHint = DynastyCardsUi.Text(panel, "HoldHint", "ОТПУСТИТЕ КАРТУ, ЧТОБЫ ЗАКРЫТЬ", 15f, DynastyCardsTheme.Muted, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.015f), new Vector2(0.92f, 0.075f), Vector2.zero, Vector2.zero);
            inspectTitleText.raycastTarget = false;
            inspectBodyText.raycastTarget = false;
            holdHint.raycastTarget = false;
            cardInspectOverlay.gameObject.SetActive(false);
        }

        internal void ShowCardInspection(int handIndex)
        {
            if (engine == null || cardInspectOverlay == null || handIndex < 0 || handIndex >= engine.Players[0].Hand.Count)
                return;
            DynastyCard card = engine.Players[0].Hand[handIndex];
            inspectTitleText.text = card.Name.ToUpperInvariant();
            string family = card.Family == DynastyCardFamily.Action ? "ДЕЙСТВИЕ" : card.Family == DynastyCardFamily.Permanent ? "ПОСТОЯННАЯ КАРТА" : "ОРУЖИЕ";
            string range = card.Range > 0 ? "\nДальность: " + card.Range : string.Empty;
            inspectBodyText.text = "<color=#66D5E9>" + family + "</color>\n" + card.ShortText + range;
            inspectArtwork.sprite = LoadResourceSprite("DynastyCards/Cards/" + card.Kind);
            inspectArtwork.color = inspectArtwork.sprite == null ? Color.clear : Color.white;
            cardInspectOverlay.gameObject.SetActive(true);
            cardInspectOverlay.SetAsLastSibling();
        }

        internal void HideCardInspection()
        {
            if (cardInspectOverlay != null)
                cardInspectOverlay.gameObject.SetActive(false);
        }

        private static void ClearChildren(RectTransform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        private void BuildResultOverlay(Transform canvas)
        {
            resultOverlay = DynastyCardsUi.Panel(canvas, "MatchResultModal", new Color(0f, 0f, 0f, 0.9f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform panel = DynastyCardsUi.Panel(resultOverlay, "Panel", DynastyCardsTheme.Panel, new Vector2(0.25f, 0.25f), new Vector2(0.75f, 0.75f), Vector2.zero, Vector2.zero);
            ApplyGlass(panel, new Color(0.012f, 0.03f, 0.045f, 0.99f), new Color(0.72f, 0.52f, 0.22f, 0.9f), 2f);
            DynastyCardsUi.Text(panel, "Title", "СОВЕТ ЗАВЕРШЁН", 46f, DynastyCardsTheme.Gold, TextAlignmentOptions.Center,
                new Vector2(0.05f, 0.7f), new Vector2(0.95f, 0.93f), Vector2.zero, Vector2.zero);
            DynastyCardsUi.Text(panel, "Result", "", 31f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.7f), Vector2.zero, Vector2.zero);
            Button againButton = DynastyCardsUi.Button(panel, "Again", "ЕЩЁ ОДИН СОВЕТ", Color.white, RestartMatch,
                new Vector2(0.08f, 0.1f), new Vector2(0.47f, 0.3f), Vector2.zero, Vector2.zero, 25f);
            Button lobbyButton = DynastyCardsUi.Button(panel, "Lobby", "В ЛОББИ", Color.white, () => DynastyCardsAccess.Load(DynastyCardsAccess.LobbyScene),
                new Vector2(0.53f, 0.1f), new Vector2(0.92f, 0.3f), Vector2.zero, Vector2.zero, 25f);
            SkinButton(againButton, new Color(1f, 0.82f, 0.38f, 1f));
            SkinButton(lobbyButton, new Color(0.75f, 0.9f, 0.94f, 1f));
            resultOverlay.gameObject.SetActive(false);
        }

        private IEnumerator RunMatch()
        {
            yield return null;
            while (engine != null && !engine.IsGameOver)
            {
                if (begunTurn != engine.TurnNumber)
                {
                    begunTurn = engine.TurnNumber;
                    engine.BeginTurn();
                    yield return new WaitForSecondsRealtime(0.9f);
                    continue;
                }

                DynastyPlayer active = engine.ActivePlayer;
                if (active == null || active.IsHuman)
                {
                    yield return new WaitForSecondsRealtime(0.15f);
                    continue;
                }

                int plays = 0;
                while (!engine.IsGameOver && engine.ActiveSeat == active.Seat && plays < 5)
                {
                    int target;
                    int cardIndex = engine.ChooseBotCard(active.Seat, out target);
                    if (cardIndex < 0) break;
                    yield return new WaitForSecondsRealtime(1.35f);
                    if (!engine.PlayCard(active.Seat, cardIndex, target, out _)) break;
                    plays++;
                    while (animationRunning)
                        yield return null;
                    yield return new WaitForSecondsRealtime(0.45f);
                }
                yield return new WaitForSecondsRealtime(0.9f);
                if (!engine.IsGameOver && engine.ActiveSeat == active.Seat)
                    engine.EndTurn(active.Seat);
            }
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (engine == null) return;
            DynastyPlayer active = engine.ActivePlayer;
            turnText.text = active == null ? "СОВЕТ ЗАМЕР" : "ХОД " + engine.TurnNumber + "   ·   " + active.Name.ToUpperInvariant();
            pileText.text = "АРХИВ  " + engine.DrawPile.Count + "   ·   СБРОС  " + engine.DiscardPile.Count;
            if (discardText != null)
                discardText.text = engine.DiscardPile.Count > 0 ? engine.DiscardPile[engine.DiscardPile.Count - 1].Name.ToUpperInvariant() : "ПУСТО";
            if (discardArtwork != null)
            {
                DynastyCard topDiscard = engine.DiscardPile.Count > 0 ? engine.DiscardPile[engine.DiscardPile.Count - 1] : null;
                discardArtwork.sprite = topDiscard == null ? null : LoadResourceSprite("DynastyCards/Cards/" + topDiscard.Kind);
                discardArtwork.color = discardArtwork.sprite == null ? Color.clear : Color.white;
            }

            DynastyPlayer human = engine.Players[0];
            RefreshHumanArt(human);
            humanText.text = "<color=#E9B85B>" + human.Name.ToUpperInvariant() + "</color>\n" +
                             "<size=18>" + human.Character.Name + "</size>\n\n" +
                             "<color=#E9B85B>" + InfluencePips(human) + "</color>\n" +
                             "<size=17>" + DynastyMatchEngine.RoleName(human.Role) + "</size>\n\n" +
                             "<size=15><color=#94B7C8>" + human.Character.Ability + "</color></size>";
            Transform glyphTransform = humanText.transform.parent.Find("Portrait/Glyph");
            if (glyphTransform != null)
            {
                TMP_Text glyph = glyphTransform.GetComponent<TMP_Text>();
                if (glyph != null) glyph.text = Initials(human.Character.Name);
            }

            bool humanTurn = !engine.IsGameOver && engine.ActiveSeat == 0 && human.IsAlive && begunTurn == engine.TurnNumber && !animationRunning;
            endTurnButton.interactable = humanTurn;
            if (!human.IsAlive) hintText.text = "ВЫ ИЗГНАНЫ\n<size=16><color=#94B7C8>Совет продолжается без вас</color></size>";
            else if (humanTurn && selectedHandIndex >= 0 && selectedHandIndex < human.Hand.Count)
                hintText.text = "ВЫБЕРИТЕ ЦЕЛЬ\n<size=16><color=#94B7C8>" + human.Hand[selectedHandIndex].Name + "\n" + human.Hand[selectedHandIndex].ShortText + "</color></size>";
            else if (humanTurn) hintText.text = "ВАШ ХОД\n<size=16><color=#94B7C8>Выберите карту из руки</color></size>";
            else hintText.text = "СОВЕТ СЛУШАЕТ\n<size=16><color=#94B7C8>" + (active == null ? "..." : active.Name + " принимает решение") + "</color></size>";

            RebuildOpponents();
            RebuildHand();

            if (engine.IsGameOver && resultOverlay != null)
            {
                if (microphoneRecording) StopVoiceRecordingAndSend();
                if (chatPanel != null) chatPanel.gameObject.SetActive(false);
                TMP_Text result = resultOverlay.Find("Panel/Result").GetComponent<TMP_Text>();
                result.text = engine.ResultText;
                resultOverlay.gameObject.SetActive(true);
                resultOverlay.SetAsLastSibling();
            }
        }

        private void RebuildOpponents()
        {
            for (int i = opponentsRoot.childCount - 1; i >= 0; i--)
            {
                GameObject oldSeat = opponentsRoot.GetChild(i).gameObject;
                oldSeat.SetActive(false);
                Destroy(oldSeat);
            }

            int count = engine.Players.Count - 1;
            bool choosingTarget = selectedHandIndex >= 0 && selectedHandIndex < engine.Players[0].Hand.Count;
            DynastyCard selectedCard = choosingTarget ? engine.Players[0].Hand[selectedHandIndex] : null;
            for (int i = 1; i < engine.Players.Count; i++)
            {
                DynastyPlayer player = engine.Players[i];
                int capturedSeat = i;
                Vector2 position = SeatPosition(count, i - 1);
                bool legalTarget = choosingTarget && engine.CanTarget(0, i, selectedCard.Kind);
                bool active = engine.ActiveSeat == i;
                Color color = !player.IsAlive ? new Color(0.12f, 0.025f, 0.035f, 0.9f) :
                    legalTarget ? new Color(0.025f, 0.22f, 0.25f, 0.97f) :
                    active ? new Color(0.19f, 0.135f, 0.035f, 0.97f) : new Color(0.018f, 0.045f, 0.07f, 0.94f);
                Button seat = DynastyCardsUi.Button(opponentsRoot, "Seat_" + i, string.Empty, color, () => OnTargetSelected(capturedSeat),
                    position, position, new Vector2(-145f, -72f), new Vector2(145f, 72f), 20f);
                ApplyGlass(seat.transform as RectTransform,
                    !player.IsAlive ? new Color(0.09f, 0.025f, 0.03f, 0.94f) : legalTarget ? new Color(0.018f, 0.12f, 0.15f, 0.97f) : active ? new Color(0.12f, 0.09f, 0.025f, 0.97f) : new Color(0.012f, 0.038f, 0.055f, 0.94f),
                    legalTarget ? DynastyCardsTheme.Cyan : active ? DynastyCardsTheme.Gold : new Color(0.2f, 0.42f, 0.5f, 0.62f), legalTarget || active ? 2.5f : 1.2f);
                TMP_Text label = seat.GetComponentInChildren<TMP_Text>();
                string role = engine.IsRoleVisibleTo(0, i) ? DynastyMatchEngine.RoleName(player.Role) : "СКРЫТАЯ РОЛЬ";
                string board = player.Board.Count > 0 ? "  ·  ПОСТ. " + player.Board.Count : string.Empty;
                label.text = "<size=23><b>" + player.Name.ToUpperInvariant() + "</b></size>\n<size=18>" + player.Character.Name + "</size>\n" +
                             "<color=#E9B85B>" + InfluencePips(player) + "</color>   <size=17>КАРТЫ " + player.Hand.Count + board + "</size>\n<size=15><color=#94B7C8>" + role + "</color></size>";
                label.color = player.IsAlive ? DynastyCardsTheme.Text : DynastyCardsTheme.Danger;
                RectTransform labelRect = label.rectTransform;
                labelRect.anchorMin = new Vector2(0.3f, 0f);
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(4f, 6f);
                labelRect.offsetMax = new Vector2(-10f, -6f);
                label.alignment = TextAlignmentOptions.MidlineLeft;

                RectTransform portrait = DynastyCardsUi.Panel(seat.transform, "Portrait", player.IsAlive ? new Color(0.1f, 0.24f, 0.27f, 1f) : new Color(0.18f, 0.05f, 0.06f, 1f),
                    new Vector2(0.035f, 0.23f), new Vector2(0.275f, 0.77f), Vector2.zero, Vector2.zero);
                portrait.GetComponent<Image>().sprite = circleSprite;
                if (!TryAddCharacterAvatar(portrait, player.Character, i))
                    DynastyCardsUi.Text(portrait, "Initials", Initials(player.Character.Name), 25f, player.IsAlive ? DynastyCardsTheme.Gold : DynastyCardsTheme.Danger,
                        TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                if (engine.IsRoleVisibleTo(0, i))
                {
                    RectTransform roleBadge = DynastyCardsUi.Panel(seat.transform, "RoleBadge", new Color(0.03f, 0.08f, 0.11f, 1f),
                        new Vector2(0.86f, 0.61f), new Vector2(0.965f, 0.88f), Vector2.zero, Vector2.zero);
                    roleBadge.GetComponent<Image>().sprite = circleSprite;
                    TryAddRoleArt(roleBadge, player.Role);
                }
                seat.interactable = player.IsAlive;
            }
        }

        private void RebuildHand()
        {
            for (int i = handContent.childCount - 1; i >= 0; i--)
            {
                GameObject oldCard = handContent.GetChild(i).gameObject;
                oldCard.SetActive(false);
                Destroy(oldCard);
            }

            DynastyPlayer human = engine.Players[0];
            float cardWidth = 205f;
            float gap = 16f;
            float total = Mathf.Max(handViewport.rect.width, 32f + human.Hand.Count * (cardWidth + gap));
            handContent.sizeDelta = new Vector2(total, 0f);

            for (int i = 0; i < human.Hand.Count; i++)
            {
                DynastyCard card = human.Hand[i];
                int captured = i;
                float left = 20f + i * (cardWidth + gap);
                bool selected = selectedHandIndex == i;
                Color color = selected ? new Color(0.22f, 0.16f, 0.055f, 1f) : CardColor(card);
                Button button = DynastyCardsUi.Button(handContent, "Card_" + card.Id, string.Empty, color, () => TapCard(captured),
                    new Vector2(0f, selected ? 0.1f : 0.055f), new Vector2(0f, selected ? 0.98f : 0.91f), new Vector2(left, 0f), new Vector2(left + cardWidth, 0f), 20f);
                ApplyGlass(button.transform as RectTransform,
                    selected ? new Color(0.14f, 0.095f, 0.025f, 1f) : CardColor(card),
                    selected ? DynastyCardsTheme.Gold : Color.Lerp(DynastyCardsTheme.Gold, CardTint(card), 0.42f), selected ? 3f : 1.4f);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>();
                Sprite artwork = LoadResourceSprite("DynastyCards/Cards/" + card.Kind);
                if (artwork != null)
                {
                    RectTransform art = DynastyCardsUi.Panel(button.transform, "Artwork", Color.white, new Vector2(0.045f, 0.5f), new Vector2(0.955f, 0.955f), Vector2.zero, Vector2.zero);
                    Image artImage = art.GetComponent<Image>();
                    artImage.sprite = artwork;
                    artImage.preserveAspect = false;
                    artImage.raycastTarget = false;
                    Mask artMask = art.gameObject.AddComponent<Mask>();
                    artMask.showMaskGraphic = true;
                }
                label.rectTransform.anchorMin = new Vector2(0.055f, 0.035f);
                label.rectTransform.anchorMax = new Vector2(0.945f, artwork == null ? 0.94f : 0.49f);
                label.rectTransform.offsetMin = Vector2.zero;
                label.rectTransform.offsetMax = Vector2.zero;
                label.text = "<size=18><b>" + card.Name.ToUpperInvariant() + "</b></size>\n<size=14><color=#D7E9EF>" + card.ShortText + "</color></size>";
                label.color = DynastyCardsTheme.Text;
                label.alignment = TextAlignmentOptions.Top;
                label.enableAutoSizing = true;
                label.fontSizeMin = 12f;
                label.fontSizeMax = 18f;
                button.interactable = engine.ActiveSeat == 0 && human.IsAlive && begunTurn == engine.TurnNumber;
                button.onClick.RemoveAllListeners();
                DynastyCardDragHandler drag = button.gameObject.AddComponent<DynastyCardDragHandler>();
                drag.Configure(this, captured);
            }
        }

        internal bool BeginCardDrag(int handIndex)
        {
            if (engine == null || animationRunning || engine.ActiveSeat != 0 || handIndex < 0 || handIndex >= engine.Players[0].Hand.Count)
                return false;
            selectedHandIndex = handIndex;
            DynastyCard card = engine.Players[0].Hand[handIndex];
            hintText.text = engine.RequiresTarget(card.Kind)
                ? "ПЕРЕТАЩИТЕ КАРТУ НА ЦЕЛЬ\n<size=16><color=#94B7C8>Доступные участники подсвечены</color></size>"
                : "ОТПУСТИТЕ КАРТУ\n<size=16><color=#94B7C8>Она будет разыграна без цели</color></size>";
            RebuildOpponents();
            return true;
        }

        internal void EndCardDrag(int handIndex, Vector2 screenPosition, Camera eventCamera)
        {
            if (engine == null || handIndex < 0 || handIndex >= engine.Players[0].Hand.Count)
            {
                CancelSelection();
                return;
            }

            DynastyCard card = engine.Players[0].Hand[handIndex];
            if (!engine.RequiresTarget(card.Kind))
            {
                PlayHumanCard(handIndex, -1);
                return;
            }

            int targetSeat = FindDropTarget(screenPosition, eventCamera, card);
            if (targetSeat >= 0)
            {
                PlayHumanCard(handIndex, targetSeat);
                return;
            }

            selectedHandIndex = -1;
            RefreshAll();
            hintText.text = "ЦЕЛЬ НЕ ВЫБРАНА\n<size=16><color=#94B7C8>Перетащите карту на подсвеченного участника</color></size>";
            StartCoroutine(RestoreHint());
        }

        private int FindDropTarget(Vector2 screenPosition, Camera eventCamera, DynastyCard card)
        {
            if (opponentsRoot == null) return -1;
            for (int i = 0; i < opponentsRoot.childCount; i++)
            {
                RectTransform seat = opponentsRoot.GetChild(i) as RectTransform;
                if (seat == null || !seat.name.StartsWith("Seat_")) continue;
                if (!int.TryParse(seat.name.Substring(5), out int seatIndex)) continue;
                if (!engine.CanTarget(0, seatIndex, card.Kind)) continue;
                if (RectTransformUtility.RectangleContainsScreenPoint(seat, screenPosition, eventCamera))
                    return seatIndex;
            }
            return -1;
        }

        internal void TapCard(int handIndex)
        {
            if (engine == null || animationRunning || engine.ActiveSeat != 0 || handIndex < 0 || handIndex >= engine.Players[0].Hand.Count)
                return;
            DynastyCard card = engine.Players[0].Hand[handIndex];
            if (engine.RequiresTarget(card.Kind))
            {
                selectedHandIndex = handIndex;
                RefreshAll();
                return;
            }
            PlayHumanCard(handIndex, -1);
        }

        private void OnTargetSelected(int seat)
        {
            if (selectedHandIndex < 0) return;
            PlayHumanCard(selectedHandIndex, seat);
        }

        private void PlayHumanCard(int handIndex, int targetSeat)
        {
            int previousSelection = selectedHandIndex;
            selectedHandIndex = -1;
            if (engine.PlayCard(0, handIndex, targetSeat, out string error))
            {
                return;
            }
            selectedHandIndex = previousSelection;
            RefreshAll();
            hintText.text = error;
            StartCoroutine(RestoreHint());
        }

        private IEnumerator RestoreHint()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            if (engine != null) RefreshAll();
        }

        private void EndHumanTurn()
        {
            if (animationRunning || engine == null) return;
            selectedHandIndex = -1;
            engine.EndTurn(0);
        }

        private void CancelSelection()
        {
            selectedHandIndex = -1;
            RefreshAll();
        }

        private void RestartMatch()
        {
            DynastyCardsSession.Seed = System.Environment.TickCount;
            SceneManager.LoadScene(DynastyCardsAccess.GameScene);
        }

        private void AddLog(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return;
            pendingEngineDetail = line.Trim();
            if (animationRunning) return;
            if (line.StartsWith("Ход ")) actionHeadline = string.Empty;
            latestActionDetail = pendingEngineDetail;
            RefreshActionHeader();
        }

        private void OnCardPlayed(int sourceSeat, DynastyCard card, int targetSeat)
        {
            if (engine == null || card == null || sourceSeat < 0 || sourceSeat >= engine.Players.Count) return;
            cardAnimationQueue.Enqueue(new CardAnimationRequest(sourceSeat, card, targetSeat));
            if (!animationRunning)
                StartCoroutine(ProcessCardAnimations());
        }

        private IEnumerator ProcessCardAnimations()
        {
            animationRunning = true;
            while (cardAnimationQueue.Count > 0)
            {
                CardAnimationRequest request = cardAnimationQueue.Dequeue();
                ShowCardAction(request.SourceSeat, request.Card, request.TargetSeat);
                yield return AnimateCardPlay(request.SourceSeat, request.Card, request.TargetSeat);
                yield return new WaitForSecondsRealtime(0.18f);
            }
            animationRunning = false;
            latestActionDetail = pendingEngineDetail;
            RefreshActionHeader();
            if (engine != null) RefreshAll();
        }

        private void ShowCardAction(int sourceSeat, DynastyCard card, int targetSeat)
        {
            string sourceName = engine.Players[sourceSeat].Name.ToUpperInvariant();
            string targetName;
            if (targetSeat >= 0 && targetSeat < engine.Players.Count)
                targetName = engine.Players[targetSeat].Name.ToUpperInvariant();
            else if (card.Family == DynastyCardFamily.Permanent || card.Family == DynastyCardFamily.Weapon)
                targetName = "СВОЯ ЗОНА";
            else
                targetName = "СТОЛ СОВЕТА";

            actionHeadline = "<color=#E9B85B>" + sourceName + "</color>  >  <b>" + card.Name.ToUpperInvariant() + "</b>  >  <color=#66D5E9>" + targetName + "</color>";
            latestActionDetail = targetSeat >= 0 ? "Карта направлена в выбранную цель." : "Эффект карты применяется.";
            RefreshActionHeader();
        }

        private void RefreshActionHeader()
        {
            if (logText == null) return;
            if (string.IsNullOrWhiteSpace(actionHeadline))
                logText.text = "<color=#94B7C8>" + latestActionDetail + "</color>";
            else
                logText.text = actionHeadline + "\n<size=13><color=#94B7C8>" + latestActionDetail + "</color></size>";
        }

        private IEnumerator AnimateCardPlay(int sourceSeat, DynastyCard card, int targetSeat)
        {
            if (animationLayer == null) yield break;
            RectTransform sourceRect = GetSeatRect(sourceSeat);
            RectTransform targetRect;
            if (targetSeat >= 0)
                targetRect = GetSeatRect(targetSeat);
            else if (card.Family == DynastyCardFamily.Permanent || card.Family == DynastyCardFamily.Weapon)
                targetRect = GetSeatRect(sourceSeat);
            else
                targetRect = discardPileRect;
            if (sourceRect == null || targetRect == null) yield break;

            Vector2 start = WorldCenterInLayer(sourceRect);
            Vector2 end = WorldCenterInLayer(targetRect);
            Vector2 targetSize = targetRect.rect.size;
            RectTransform flying = CreateFlyingCard(card);
            if (flying == null) yield break;
            flying.anchoredPosition = start;

            const float duration = 0.78f;
            float elapsed = 0f;
            while (elapsed < duration && flying != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smooth = t * t * (3f - 2f * t);
                Vector2 position = Vector2.Lerp(start, end, smooth);
                position.y += Mathf.Sin(t * Mathf.PI) * 105f;
                flying.anchoredPosition = position;
                float scale = 0.82f + Mathf.Sin(t * Mathf.PI) * 0.28f;
                flying.localScale = Vector3.one * scale;
                flying.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-5f, 4f, smooth));
                yield return null;
            }

            if (flying != null)
            {
                flying.gameObject.SetActive(false);
                Destroy(flying.gameObject);
            }
            yield return PulseTarget(end, targetSize);
        }

        private RectTransform CreateFlyingCard(DynastyCard card)
        {
            RectTransform flying = DynastyCardsUi.Panel(animationLayer, "PlayedCard_" + card.Id, CardColor(card),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-95f, -130f), new Vector2(95f, 130f));
            ApplyGlass(flying, CardColor(card), CardTint(card), 2.5f);
            RectTransform art = DynastyCardsUi.Panel(flying, "Artwork", Color.white, new Vector2(0.055f, 0.34f), new Vector2(0.945f, 0.95f), Vector2.zero, Vector2.zero);
            Image artImage = art.GetComponent<Image>();
            artImage.sprite = LoadResourceSprite("DynastyCards/Cards/" + card.Kind);
            artImage.preserveAspect = false;
            artImage.raycastTarget = false;
            TMP_Text title = DynastyCardsUi.Text(flying, "Title", card.Name.ToUpperInvariant(), 17f, DynastyCardsTheme.Text, TextAlignmentOptions.Center,
                new Vector2(0.055f, 0.04f), new Vector2(0.945f, 0.33f), Vector2.zero, Vector2.zero);
            title.enableAutoSizing = true;
            title.fontSizeMin = 12f;
            title.fontSizeMax = 17f;
            flying.SetAsLastSibling();
            return flying;
        }

        private IEnumerator PulseTarget(Vector2 center, Vector2 targetSize)
        {
            if (animationLayer == null) yield break;
            Vector2 size = targetSize;
            size.x = Mathf.Clamp(size.x * 1.08f, 150f, 330f);
            size.y = Mathf.Clamp(size.y * 1.08f, 110f, 190f);
            RectTransform pulse = DynastyCardsUi.Panel(animationLayer, "TargetPulse", new Color(0.08f, 0.65f, 0.82f, 0.16f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), -size * 0.5f, size * 0.5f);
            ApplyGlass(pulse, new Color(0.04f, 0.45f, 0.62f, 0.12f), new Color(0.25f, 0.9f, 1f, 0.95f), 3f);
            pulse.anchoredPosition = center;
            pulse.GetComponent<Image>().raycastTarget = false;
            float elapsed = 0f;
            while (elapsed < 0.32f && pulse != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.32f);
                pulse.localScale = Vector3.one * Mathf.Lerp(0.86f, 1.16f, t);
                Image image = pulse.GetComponent<Image>();
                if (image != null) image.color = new Color(0.04f, 0.45f, 0.62f, Mathf.Lerp(0.18f, 0f, t));
                yield return null;
            }
            if (pulse != null) Destroy(pulse.gameObject);
        }

        private RectTransform GetSeatRect(int seat)
        {
            if (seat == 0) return localPlayerDock;
            if (opponentsRoot == null) return null;
            Transform seatTransform = opponentsRoot.Find("Seat_" + seat);
            return seatTransform as RectTransform;
        }

        private Vector2 WorldCenterInLayer(RectTransform source)
        {
            Vector3 world = source.TransformPoint(source.rect.center);
            return animationLayer.InverseTransformPoint(world);
        }

        private static Vector2 SeatPosition(int count, int index)
        {
            Vector2[][] layouts =
            {
                new[] { new Vector2(0.19f, 0.64f), new Vector2(0.5f, 0.79f), new Vector2(0.81f, 0.64f) },
                new[] { new Vector2(0.1f, 0.55f), new Vector2(0.34f, 0.77f), new Vector2(0.66f, 0.77f), new Vector2(0.9f, 0.55f) },
                new[] { new Vector2(0.075f, 0.5f), new Vector2(0.27f, 0.71f), new Vector2(0.5f, 0.81f), new Vector2(0.73f, 0.71f), new Vector2(0.925f, 0.5f) },
                new[] { new Vector2(0.065f, 0.46f), new Vector2(0.2f, 0.67f), new Vector2(0.39f, 0.8f), new Vector2(0.61f, 0.8f), new Vector2(0.8f, 0.67f), new Vector2(0.935f, 0.46f) }
            };
            int layoutIndex = Mathf.Clamp(count - 3, 0, layouts.Length - 1);
            Vector2[] layout = layouts[layoutIndex];
            return layout[Mathf.Clamp(index, 0, layout.Length - 1)];
        }

        private static string Initials(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "?";
            string[] words = value.Trim().Split(' ');
            string result = words[0].Substring(0, 1).ToUpperInvariant();
            if (words.Length > 1 && words[1].Length > 0)
                result += words[1].Substring(0, 1).ToUpperInvariant();
            return result;
        }

        private static string InfluencePips(DynastyPlayer player)
        {
            string value = string.Empty;
            for (int i = 0; i < player.MaxInfluence; i++)
                value += i < player.Influence ? "I " : "- ";
            return value;
        }

        private static Color CardColor(DynastyCard card)
        {
            if (card.Family == DynastyCardFamily.Weapon) return new Color(0.08f, 0.18f, 0.28f, 1f);
            if (card.Family == DynastyCardFamily.Permanent) return new Color(0.16f, 0.1f, 0.25f, 1f);
            if (card.Kind == DynastyCardKind.Accusation || card.Kind == DynastyCardKind.Interrogation || card.Kind == DynastyCardKind.PublicDenunciation)
                return new Color(0.28f, 0.08f, 0.07f, 1f);
            if (card.Kind == DynastyCardKind.Reconciliation || card.Kind == DynastyCardKind.CommonTable)
                return new Color(0.08f, 0.22f, 0.16f, 1f);
            return DynastyCardsTheme.PanelSoft;
        }

        private static Color CardTint(DynastyCard card)
        {
            if (card.Family == DynastyCardFamily.Weapon) return new Color(0.72f, 0.9f, 1f, 1f);
            if (card.Family == DynastyCardFamily.Permanent) return new Color(0.88f, 0.75f, 1f, 1f);
            if (card.Kind == DynastyCardKind.Accusation || card.Kind == DynastyCardKind.Interrogation || card.Kind == DynastyCardKind.PublicDenunciation)
                return new Color(1f, 0.72f, 0.68f, 1f);
            if (card.Kind == DynastyCardKind.Reconciliation || card.Kind == DynastyCardKind.CommonTable)
                return new Color(0.72f, 1f, 0.82f, 1f);
            return Color.white;
        }

        private struct CardAnimationRequest
        {
            public readonly int SourceSeat;
            public readonly DynastyCard Card;
            public readonly int TargetSeat;

            public CardAnimationRequest(int sourceSeat, DynastyCard card, int targetSeat)
            {
                SourceSeat = sourceSeat;
                Card = card;
                TargetSeat = targetSeat;
            }
        }
    }

    [DisallowMultipleComponent]
    public sealed class DynastyCardDragHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        private DynastyCardsGameBootstrap owner;
        private int handIndex;
        private RectTransform rect;
        private Canvas rootCanvas;
        private CanvasGroup originalCanvasGroup;
        private RectTransform dragVisual;
        private bool dragging;
        private bool pointerHeld;
        private bool longPressTriggered;
        private Coroutine holdRoutine;

        public void Configure(DynastyCardsGameBootstrap game, int index)
        {
            owner = game;
            handIndex = index;
            rect = transform as RectTransform;
            Canvas canvas = GetComponentInParent<Canvas>();
            rootCanvas = canvas == null ? null : canvas.rootCanvas;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            CancelHoldRoutine();
            if (owner != null) owner.HideCardInspection();
            if (owner == null || rect == null || rootCanvas == null || !owner.BeginCardDrag(handIndex)) return;
            dragging = true;
            originalCanvasGroup = GetComponent<CanvasGroup>();
            if (originalCanvasGroup == null) originalCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            originalCanvasGroup.alpha = 0.32f;

            Vector2 cardSize = rect.rect.size;
            GameObject visualObject = Instantiate(gameObject, rootCanvas.transform, false);
            visualObject.name = name + "_DragVisual";
            DynastyCardDragHandler clonedHandler = visualObject.GetComponent<DynastyCardDragHandler>();
            if (clonedHandler != null) clonedHandler.enabled = false;
            Button clonedButton = visualObject.GetComponent<Button>();
            if (clonedButton != null) clonedButton.interactable = false;
            CanvasGroup visualGroup = visualObject.GetComponent<CanvasGroup>();
            if (visualGroup == null) visualGroup = visualObject.AddComponent<CanvasGroup>();
            visualGroup.alpha = 0.96f;
            visualGroup.blocksRaycasts = false;

            dragVisual = visualObject.transform as RectTransform;
            dragVisual.SetAsLastSibling();
            dragVisual.anchorMin = new Vector2(0.5f, 0.5f);
            dragVisual.anchorMax = new Vector2(0.5f, 0.5f);
            dragVisual.pivot = new Vector2(0.5f, 0.5f);
            dragVisual.sizeDelta = cardSize;
            dragVisual.localScale = Vector3.one * 1.08f;
            Follow(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragging) Follow(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!dragging) return;
            dragging = false;
            if (originalCanvasGroup != null) originalCanvasGroup.alpha = 1f;
            if (dragVisual != null)
            {
                dragVisual.gameObject.SetActive(false);
                Destroy(dragVisual.gameObject);
                dragVisual = null;
            }
            owner.EndCardDrag(handIndex, eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pointerHeld = true;
            longPressTriggered = false;
            CancelHoldRoutine();
            holdRoutine = StartCoroutine(WaitForLongPress());
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pointerHeld = false;
            CancelHoldRoutine();
            if (owner != null) owner.HideCardInspection();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!longPressTriggered && !dragging && owner != null)
                owner.TapCard(handIndex);
            longPressTriggered = false;
        }

        private IEnumerator WaitForLongPress()
        {
            yield return new WaitForSecondsRealtime(0.42f);
            holdRoutine = null;
            if (!pointerHeld || dragging || owner == null) yield break;
            longPressTriggered = true;
            owner.ShowCardInspection(handIndex);
        }

        private void CancelHoldRoutine()
        {
            if (holdRoutine == null) return;
            StopCoroutine(holdRoutine);
            holdRoutine = null;
        }

        private void Follow(PointerEventData eventData)
        {
            RectTransform canvasRect = rootCanvas.transform as RectTransform;
            if (canvasRect == null || dragVisual == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out Vector2 point))
                dragVisual.anchoredPosition = point;
        }

        private void OnDisable()
        {
            CancelHoldRoutine();
            if (owner != null) owner.HideCardInspection();
            if (dragVisual != null)
                Destroy(dragVisual.gameObject);
            dragVisual = null;
            dragging = false;
            pointerHeld = false;
        }
    }
}
