using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace MahjongGame.Cosmic
{
    /// <summary>Pure campaign tuning, intentionally independent from Unity UI and input.</summary>
    internal static class DLWWormArcadeLevels
    {
        internal const int CampaignLevelCount = 1;
        internal const int MaximumSegments = 256;
        internal readonly struct Config
        {
            internal readonly int SegmentCount;
            internal readonly float WormSpeed;
            internal Config(int segmentCount, float wormSpeed) { SegmentCount = segmentCount; WormSpeed = wormSpeed; }
        }
        internal readonly struct PathPoint
        {
            internal readonly float X, Y;
            internal PathPoint(float x, float y) { X = x; Y = y; }
        }
        internal const float PathLeft = .04f, PathRight = .96f, TopY = .94f, RowDrop = .125f;
        internal const float TurnRadius = RowDrop * .5f;
        internal const float SegmentSpacing = DLWArcadePackRules.BodySpacing, SegmentVisualWidth = .0494f;
        internal static float SpawnTravel => -(PathLeft + TurnRadius) - .04f;
        internal static float TurnLength => (float)Math.PI * TurnRadius;
        internal static PathPoint Serpentine(float travel)
        {
            float left = PathLeft + TurnRadius, right = PathRight - TurnRadius;
            float width = right - left, stride = width + TurnLength;
            // Extend the first lane behind the left edge; negative travel must not pile up at its start.
            if (travel < 0f) return new PathPoint(left + travel, TopY);
            float finalLane = 6f * stride;
            if (travel >= finalLane)
            {
                float inward = .5f - left, finalY = TopY - 6f * RowDrop;
                float exit = travel - finalLane;
                return exit <= inward ? new PathPoint(left + exit, finalY)
                    : new PathPoint(.5f, finalY - (exit - inward));
            }
            int row = (int)Math.Floor(travel / stride);
            float within = travel - row * stride;
            bool movingRight = (row & 1) == 0;
            if (within <= width)
                return new PathPoint(movingRight ? left + within : right - within, TopY - row * RowDrop);
            float angle = (within - width) / TurnRadius;
            float x = (movingRight ? right : left) + (movingRight ? 1f : -1f) * TurnRadius * (float)Math.Sin(angle);
            float y = TopY - row * RowDrop - TurnRadius * (1f - (float)Math.Cos(angle));
            return new PathPoint(x, y);
        }

        internal static Config Get(int requestedLevel)
        {
            return new Config(1 + DLWArcadePackRules.PackCount * DLWArcadePackRules.SegmentsPerPack, DLWArcadePackRules.AdvanceSpeed);
        }
        internal static float ShotDamage(int bonusPercent) => 10f * (1f + Math.Max(0, bonusPercent) / 100f);
        internal static int BeamCount(int bonus) => Math.Min(7, 1 + Math.Max(0, bonus));
        internal static float CriticalChance(int bonusPercent) => Math.Min(.6f, Math.Max(0, bonusPercent) / 100f);
        internal static int Rarity(float roll) => roll < .55f ? 0 : roll < .83f ? 1 : roll < .96f ? 2 : 3;
        internal static int UpgradeBonus(int kind, int rarity)
        {
            rarity = Math.Max(0, Math.Min(3, rarity));
            if (kind == 0) return rarity == 0 ? 10 : rarity == 1 ? 20 : rarity == 2 ? 35 : 50;
            if (kind == 1) return rarity + 1;
            return (rarity + 1) * 5;
        }
        internal static bool IsValid(Config config) => config.SegmentCount >= 9 && config.SegmentCount <= MaximumSegments && config.WormSpeed > 0f;
        internal static bool HasValidCampaignInvariant()
        {
            for (int level = 1; level <= CampaignLevelCount; level++) if (!IsValid(Get(level))) return false;
            return CampaignLevelCount == 1 && Get(1).SegmentCount == 1 + DLWArcadePackRules.PackCount * DLWArcadePackRules.SegmentsPerPack;
        }
    }

    /// <summary>Arcade combat overlay with server-backed armory; combat settlement is not yet verified for SOL rewards.</summary>
    [DisallowMultipleComponent]
    internal sealed partial class DLWWormArcadeGame : MonoBehaviour
    {
        private const int MaxSegments = 256;
        private const int MaxBullets = 160;
        private readonly DLWArcadePackState packState = new DLWArcadePackState();
        private int focusedPackId;
        private float nextPackHudAt;
        private readonly float[] recoilOffset = new float[MaxSegments];
        private readonly float[] hitUntil = new float[MaxSegments];
        private readonly Outline[] nodeOutlines = new Outline[MaxSegments];
        private bool resumeWaveAfterUpgrade, nodeDropQueued;
        private int dropsWithoutRare, dropsWithoutEpic;
        private readonly Image[] segments = new Image[MaxSegments];
        private readonly TMP_Text[] packHealthLabels = new TMP_Text[DLWArcadePackRules.PackCount];
        private readonly int[] packHpShown = new int[DLWArcadePackRules.PackCount];
        private readonly Image[] bullets = new Image[MaxBullets];
        private readonly Vector2[] bulletPositions = new Vector2[MaxBullets];
        private readonly bool[] bulletActive = new bool[MaxBullets];

        private RectTransform root;
        private RectTransform safeRoot;
        private RectTransform playfield;
        private RectTransform cannon;
        private TMP_Text levelLabel;
        private TMP_Text scoreLabel;
        private TMP_Text remainingLabel;
        private TMP_Text messageLabel;
        private GameObject menu;
        private GameObject result;
        private GameObject upgrades;
        private readonly Button[] upgradeButtons = new Button[3];
        private readonly DLWArcadeWeaponIcon[] upgradeIcons = new DLWArcadeWeaponIcon[3];
        private TMP_Text upgradeTitle, upgradeInstruction;
        private readonly TMP_Text[] upgradeSupports = new TMP_Text[3];
        private Image encounterProgress;
        private TMP_Text buildLabel;
        private int damageRank, beamRank, criticalRank;
        private readonly int[] offeredRarity = new int[3];
        private Outline dangerBorder;
        private TMP_Text resultLabel, resultDetail, resultScore, resultPacks, resultWeapons;
        private Button resultAction;
        private TMP_Text resultActionLabel;
        private Image resultIcon;
        private DLWCorrosionOutcomeSeal resultSeal;
        private Action onClose;
        private int level;
        private int score;
        private int segmentCount;
        private float wormX;
        private float wormY;
        private float wormTravel;
        private bool playing;
        private bool pointerHeld;
        private bool draggingPlayfield;
        private bool campaignComplete;
        private bool hasFocus = true, applicationPaused;
        private static Sprite circleSprite;
        private static DLWWormArcadeGame activeGame;
        private readonly TMP_Text[] upgradeNames = new TMP_Text[3], upgradeRarities = new TMP_Text[3], upgradeRanks = new TMP_Text[3];

        internal static GameObject Open(Transform parent, Action onClose)
        {
            if (parent == null) return null;
            var existing = activeGame;
            if (existing != null)
            {
                existing.onClose = onClose;
                existing.gameObject.SetActive(true);
                existing.transform.SetAsLastSibling();
                return existing.gameObject;
            }
            var overlay = new GameObject("DLWWormArcadeGame", typeof(RectTransform), typeof(Image), typeof(DLWWormArcadeGame));
            // A game owns the physical screen, not the tavern window's content rectangle/masks.
            var canvas = overlay.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30000;
            var scaler = overlay.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;
            overlay.AddComponent<GraphicRaycaster>();
            var image = overlay.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = true;
            var rect = overlay.GetComponent<RectTransform>();
            Stretch(rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            DLWGameplayModalGuard.Attach(overlay);
            DLWGameplayModalGuard.HoldFlight(overlay);
            var game = overlay.GetComponent<DLWWormArcadeGame>();
            activeGame = game;
            game.onClose = onClose;
            game.Build();
            DLWArcadeRecreationMeter.Attach(overlay, () => game.playing && game.hasFocus && !game.applicationPaused);
            Canvas.ForceUpdateCanvases();
            game.ShowMenu();
            return overlay;
        }

        private void Build()
        {
            root = (RectTransform)transform;
            safeRoot = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safeRoot.SetParent(root, false); ApplySafeArea();
            var header = Panel(safeRoot, "Header", new Color(.045f, .075f, .065f, 1f), new Vector2(.015f, .915f), new Vector2(.985f, .985f));
            Panel(header.transform,"Divider",new Color(.38f,.46f,.36f,.6f),new Vector2(0,0),new Vector2(1,.012f));
            var emblem = Panel(header.transform, "Emblem", Color.white, new Vector2(.015f, .17f), new Vector2(.06f, .83f));
            emblem.gameObject.SetActive(DLWCorrosionArcadeArt.Apply(emblem, "emblem"));
            Label(header.transform,"Title",AT("КОРРОЗИЯ","CORROSION","KOROZYON","KORROSION"),30,TextAlignmentOptions.Left,new Vector2(.065f,.36f),new Vector2(.34f,.96f),new Color(.92f,.87f,.72f));
            Label(header.transform,"Subtitle",AT("ПОСЛЕДНИЙ РУБЕЖ","LAST LINE","SON HAT","LETZTE LINIE"),18,TextAlignmentOptions.Left,new Vector2(.065f,.06f),new Vector2(.34f,.38f),new Color(.65f,.77f,.70f));
            var progressTrack=Panel(header.transform,"EncounterProgressTrack",new Color(.12f,.18f,.15f),new Vector2(.35f,.04f),new Vector2(.825f,.08f));
            encounterProgress=Panel(progressTrack.transform,"Progress",new Color(.70f,.65f,.44f),Vector2.zero,Vector2.one);
            levelLabel = Label(header.transform, "Level", "", 24, TextAlignmentOptions.Center, new Vector2(.35f, .08f), new Vector2(.5f, .92f), Color.white);
            scoreLabel = Label(header.transform, "Score", "", 24, TextAlignmentOptions.Center, new Vector2(.5f, .08f), new Vector2(.66f, .92f), new Color(1f, .82f, .32f));
            remainingLabel = Label(header.transform, "Remaining", "", 24, TextAlignmentOptions.Center, new Vector2(.665f, .08f), new Vector2(.83f, .92f), new Color(.83f, .87f, .65f));
            Button(header.transform, "Exit", T("dlw.worm.exit"), Close, new Vector2(.84f, .1f), new Vector2(.995f, .9f), new Color(.42f, .12f, .15f));

            playfield = Panel(safeRoot, "Playfield", Color.black, new Vector2(.015f, .055f), new Vector2(.985f, .90f)).rectTransform;
            Panel(playfield,"BottomExit",new Color(.54f,.18f,.08f,.8f),new Vector2(.45f,0f),new Vector2(.55f,.025f));
            var border = playfield.gameObject.AddComponent<Outline>();
            dangerBorder = border;
            border.effectColor = new Color(.47f, .52f, .34f, .45f);
            border.effectDistance = new Vector2(2f, 2f);
            messageLabel = Label(safeRoot, "Hint", T("dlw.worm.hint"), 18, TextAlignmentOptions.Center, new Vector2(.025f, .005f), new Vector2(.975f, .05f), new Color(.62f, .68f, .58f));
            cannon = Panel(playfield, "Cannon", new Color(.2f, .85f, 1f, 1f), new Vector2(.46f, .075f), new Vector2(.54f, .115f)).rectTransform;
            DLWCorrosionArcadeArt.Apply(cannon.GetComponent<Image>(), "player");
            var cannonGlow = cannon.gameObject.AddComponent<Outline>();
            cannonGlow.effectColor = new Color(.40f, .64f, .51f, .35f); cannonGlow.effectDistance = new Vector2(3f, 3f);
            var wormLayer=new GameObject("WormClippedLayer",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            wormLayer.SetParent(playfield,false);Stretch(wormLayer,Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero);
            for (var i = 0; i < MaxSegments; i++)
            {
                segments[i] = Panel(wormLayer, "WormSegment_" + i, i == 0 ? new Color(1f, .28f, .34f) : new Color(.62f, .95f, .3f), Vector2.zero, Vector2.zero);
                segments[i].sprite = CircleSprite(); segments[i].preserveAspect = true;
                segments[i].gameObject.SetActive(false);
                nodeOutlines[i] = segments[i].gameObject.AddComponent<Outline>();
                nodeOutlines[i].effectColor = new Color(1f,.72f,.21f,.9f);
                nodeOutlines[i].effectDistance = new Vector2(2f,2f);
                nodeOutlines[i].enabled = false;
            }
            if (DLWCorrosionArcadeArt.Load("head") == null) AddHeadEyes();
            // Tail is behind the neck; keep the head foremost without lifting it above result UI.
            for (var i = MaxSegments - 1; i >= 0; i--) segments[i].transform.SetAsLastSibling();
            for(int pack=0;pack<packHealthLabels.Length;pack++)
            {
                var hp=Label(wormLayer,"PackHP_"+pack,"",19,TextAlignmentOptions.Center,Vector2.zero,Vector2.zero,Color.white);
                hp.fontSizeMin=16;hp.fontSizeMax=19;hp.fontStyle=FontStyles.Bold;
                hp.outlineColor=new Color32(0,0,0,255);hp.outlineWidth=.28f;
                hp.gameObject.SetActive(false);packHealthLabels[pack]=hp;
            }
            for (var i = 0; i < MaxBullets; i++)
            {
                bullets[i] = Panel(playfield, "Bullet_" + i, new Color(1f, .9f, .4f), Vector2.zero, Vector2.zero);
                DLWCorrosionArcadeArt.Apply(bullets[i], "projectile");
                bullets[i].gameObject.SetActive(false);
            }
            BuildCombatVisuals();
            teslaArcs=DLWArcadeTeslaArcs.Attach(playfield);
            hitFx=DLWCorrosionArcadeHitFx.Attach(playfield);
            shipGraphic=DLWCorrosionArcadeWeapons.AttachShip(cannon);
            cannon.GetComponent<Image>().enabled=false;
            BuildMenu();
            BuildArmoryEntry();
            BuildResult();
            BuildUpgrades();
        }

        private void BuildMenu()
        {
            menu=Panel(safeRoot,"StartMenu",new Color(.025f,.045f,.038f,1f),Vector2.zero,Vector2.one).gameObject;
            menu.GetComponent<Image>().raycastTarget=true;
            DLWCorrosionScreenBackdrop.Attach((RectTransform)menu.transform);
            Label(menu.transform,"Eyebrow",AT("ПОСЛЕДНИЙ СВЕТ / АРКАДА","LAST LIGHT / ARCADE","SON IŞIK / ARKAD","LETZTES LICHT / ARCADE"),22,TextAlignmentOptions.Left,new Vector2(.59f,.81f),new Vector2(.95f,.87f),new Color(.72f,.78f,.69f));
            var title=Label(menu.transform,"Title",T("dlw.worm.title").Replace(": ","\n").ToUpperInvariant(),66,TextAlignmentOptions.Left,new Vector2(.59f,.54f),new Vector2(.95f,.80f),new Color(.95f,.91f,.80f));
            title.fontSizeMin=48;title.fontSizeMax=66;
            Label(menu.transform,"Hint",T("dlw.worm.hint"),26,TextAlignmentOptions.Left,new Vector2(.59f,.36f),new Vector2(.94f,.51f),new Color(.72f,.80f,.75f));
            var preview=new GameObject("ShipPreview",typeof(RectTransform)).GetComponent<RectTransform>();
            preview.SetParent(menu.transform,false);Stretch(preview,new Vector2(.065f,.095f),new Vector2(.55f,.89f),Vector2.zero,Vector2.zero);
            DLWCorrosionArcadeWeapons.AttachShip(preview);
            Label(menu.transform,"BuildPromise",AT("БАЗОВАЯ ПУШКА  +  4 МОДУЛЯ","BASE CANNON  +  4 MODULES","TEMEL TOP  +  4 MODÜL","BASISKANONE  +  4 MODULE"),22,TextAlignmentOptions.Center,new Vector2(.065f,.035f),new Vector2(.55f,.09f),new Color(.72f,.78f,.69f));
            Button(menu.transform,"Start",T("dlw.worm.begin"),StartCampaign,new Vector2(.59f,.225f),new Vector2(.94f,.325f),new Color(.08f,.42f,.28f));
            Button(menu.transform,"Leave",T("dlw.worm.exit"),Close,new Vector2(.80f,.91f),new Vector2(.965f,.975f),new Color(.25f,.14f,.12f));
        }

        private void BuildResult()
        {
            result = Panel(safeRoot, "Result", new Color(.025f, .045f, .038f, 1f), Vector2.zero, Vector2.one).gameObject;
            result.GetComponent<Image>().raycastTarget=true;
            DLWCorrosionScreenBackdrop.Attach((RectTransform)result.transform);
            resultIcon = Panel(result.transform, "OutcomeIcon", Color.white, new Vector2(.43f, .60f), new Vector2(.57f, .83f));
            resultSeal=DLWCorrosionOutcomeSeal.Attach(resultIcon);
            resultLabel = Label(result.transform, "ResultText", "", 42, TextAlignmentOptions.Center, new Vector2(.12f, .44f), new Vector2(.88f, .59f), new Color(.93f, .88f, .76f));
            resultDetail=Label(result.transform,"ResultDetail","",24,TextAlignmentOptions.Center,new Vector2(.16f,.37f),new Vector2(.84f,.43f),new Color(.67f,.79f,.71f));
            resultScore=Label(result.transform,"ScoreSummary","",24,TextAlignmentOptions.Center,new Vector2(.20f,.28f),new Vector2(.40f,.35f),new Color(.91f,.82f,.61f));
            resultPacks=Label(result.transform,"PackSummary","",24,TextAlignmentOptions.Center,new Vector2(.40f,.28f),new Vector2(.60f,.35f),new Color(.91f,.82f,.61f));
            resultWeapons=Label(result.transform,"WeaponSummary","",24,TextAlignmentOptions.Center,new Vector2(.60f,.28f),new Vector2(.80f,.35f),new Color(.91f,.82f,.61f));
            resultAction = Button(result.transform, "Action", "", ResultAction, new Vector2(.28f, .17f), new Vector2(.49f, .26f), new Color(.1f, .38f, .28f));
            Button(result.transform, "Armory", AT("Арсенал", "Armory", "Cephanelik", "Arsenal"), OpenArmory,
                new Vector2(.51f, .17f), new Vector2(.72f, .26f), new Color(.12f, .31f, .38f));
            resultActionLabel = resultAction.GetComponentInChildren<TMP_Text>();
            Button(result.transform,"Leave",T("dlw.worm.exit"),Close,new Vector2(.80f,.91f),new Vector2(.965f,.975f),new Color(.25f,.14f,.12f));
            result.SetActive(false);
        }

        private void BuildUpgrades()
        {
            upgrades=Panel(safeRoot,"UpgradeCards",new Color(.025f,.045f,.038f,1f),Vector2.zero,Vector2.one).gameObject;
            upgrades.GetComponent<Image>().raycastTarget=true;
            DLWCorrosionScreenBackdrop.Attach((RectTransform)upgrades.transform);
            upgradeTitle=Label(upgrades.transform,"Title",T("dlw.worm.upgrade.title"),38,TextAlignmentOptions.Left,new Vector2(.055f,.87f),new Vector2(.945f,.965f),new Color(.93f,.88f,.76f));
            upgradeInstruction=Label(upgrades.transform,"Instruction",AT("Выбери одну карточку. Усиление действует до конца боя.","Choose one card. The upgrade lasts for this run.","Bir kart seç. Geliştirme bu savaş boyunca geçerli.","Wähle eine Karte. Verbesserung gilt für diesen Kampf."),23,TextAlignmentOptions.Left,new Vector2(.055f,.80f),new Vector2(.945f,.87f),new Color(.65f,.77f,.70f));
            buildLabel=Label(upgrades.transform,"Build","",21,TextAlignmentOptions.Center,new Vector2(.055f,.025f),new Vector2(.945f,.09f),new Color(.76f,.83f,.68f));
            for(int i=0;i<3;i++)
            {
                int choice=i;float left=.055f+i*.305f;
                var button=Button(upgrades.transform,"Upgrade_"+i,"",()=>ChooseUpgrade(choice),new Vector2(left,.12f),new Vector2(left+.28f,.77f),new Color(.12f,.19f,.15f));
                upgradeButtons[i]=button;
                // Portrait cards have separate fields, rather than one dense multiline label.
                var text=button.GetComponentInChildren<TMP_Text>();
                Stretch(text.rectTransform,new Vector2(.09f,.235f),new Vector2(.91f,.365f),Vector2.zero,Vector2.zero);
                text.fontSizeMin=60;text.fontSizeMax=76;text.margin=new Vector4(6,4,6,4);
                upgradeRarities[i]=Label(button.transform,"Rarity","",20,TextAlignmentOptions.Center,new Vector2(.07f,.90f),new Vector2(.93f,.97f),Color.white);
                var iconRect=new GameObject("WeaponIcon",typeof(RectTransform)).GetComponent<RectTransform>();
                iconRect.SetParent(button.transform,false);Stretch(iconRect,new Vector2(.18f,.43f),new Vector2(.82f,.81f),Vector2.zero,Vector2.zero);
                upgradeIcons[i]=DLWArcadeWeaponIcon.Attach(iconRect,DLWArcadeWeaponKind.Cannon,1);
                upgradeNames[i]=Label(button.transform,"WeaponName","",26,TextAlignmentOptions.Center,new Vector2(.07f,.81f),new Vector2(.93f,.90f),new Color(.94f,.90f,.79f));
                upgradeRanks[i]=Label(button.transform,"RunRank","",20,TextAlignmentOptions.Center,new Vector2(.07f,.37f),new Vector2(.93f,.43f),new Color(.65f,.77f,.70f));
                upgradeSupports[i]=Label(button.transform,"Support","",22,TextAlignmentOptions.Center,new Vector2(.09f,.135f),new Vector2(.91f,.23f),new Color(.72f,.80f,.75f));
                var actionBand=Panel(button.transform,"ActionBand",new Color(.16f,.34f,.25f),new Vector2(.07f,.045f),new Vector2(.93f,.135f));
                DLWArcadeButtonSkin.DecorateAction(actionBand.rectTransform,button);
                Label(button.transform,"Action",AT("ВЫБРАТЬ","CHOOSE","SEÇ","WÄHLEN"),23,TextAlignmentOptions.Center,new Vector2(.07f,.045f),new Vector2(.93f,.135f),new Color(.045f,.07f,.055f));
                var outline=button.gameObject.AddComponent<Outline>();outline.effectDistance=new Vector2(2,2);
            }
            upgrades.SetActive(false);
        }

        private void StartCampaign()
        {
            if (IsArmoryLoading())
            {
                messageLabel.text = AT("Загрузка арсенала…", "Loading armory…", "Cephanelik yükleniyor…", "Arsenal wird geladen…");
                return;
            }
            ResetWeapons();
            ApplyArmoryLoadout();
            damageRank = beamRank = criticalRank = 0;
            dropsWithoutRare = dropsWithoutEpic = 0;
            score = 0; level = 1; campaignComplete = false;
            BeginLevel();
        }

        private void BeginLevel()
        {
            level = Mathf.Clamp(level, 1, DLWWormArcadeLevels.CampaignLevelCount);
            segmentCount = DLWWormArcadeLevels.Get(level).SegmentCount;
            packState.Reset();focusedPackId=0;nextPackHudAt=0f;
            for (int i = 0; i < MaxSegments; i++)
            {
                recoilOffset[i] = hitUntil[i] = 0f;
                segmentIds[i] = i == 0 ? -1 : i-1;
            }
            nodeDropQueued=resumeWaveAfterUpgrade=false;
            ResetCombatWave();
            Array.Clear(weaponCooldown,0,weaponCooldown.Length);
            wormTravel = DLWWormArcadeLevels.SpawnTravel;
            var entry = DLWWormArcadeLevels.Serpentine(wormTravel);
            wormX = entry.X; wormY = entry.Y;
            playing = true;
            pointerHeld = false;
            SetCannonX(.5f);
            menu.SetActive(false); result.SetActive(false);
            upgrades.SetActive(false);
            for (var i = 0; i < MaxBullets; i++) SetBullet(i, false);
            hitFx?.Clear();
            LayoutWorm();
            UpdateHud();
        }

        private void Update()
        {
            if (!hasFocus || applicationPaused) return;
            if (!playing) return;
            var dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            for(int weapon=0;weapon<DLWCorrosionArcadeWeapons.Count;weapon++)weaponCooldown[weapon]=Mathf.Max(0f,weaponCooldown[weapon]-dt);
            combatTime+=dt;
            UpdateInput();
            UpdateWorm(dt);
            if (!playing) return;
            UpdateStatuses(dt);
            if (!playing) return;
            UpdateTeslaChains();
            if (!playing) return;
            UpdateBullets(dt);
            if (!playing) return;
            Fire(dt, pointerHeld || (Keyboard.current != null && Keyboard.current.spaceKey.isPressed));

        }

        private void UpdateInput()
        {
            var touch = Touchscreen.current;
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            // An installed touchscreen can be idle while the mouse is in use.
            bool touchPressed = touch != null && touch.primaryTouch.press.isPressed;
            bool pressed = touchPressed || (mouse != null && mouse.leftButton.isPressed);
            bool began = touchPressed ? touch.primaryTouch.press.wasPressedThisFrame
                : mouse != null && mouse.leftButton.wasPressedThisFrame;
            Vector2 point = touchPressed ? touch.primaryTouch.position.ReadValue()
                : mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            if (began) draggingPlayfield = PointerIsInPlayfield(point);
            if (!pressed) draggingPlayfield = false;
            pointerHeld = pressed && draggingPlayfield;
            var horizontal = keyboard == null ? 0f
                : (keyboard.rightArrowKey.isPressed ? 1f : 0f) - (keyboard.leftArrowKey.isPressed ? 1f : 0f);
            if (Mathf.Abs(horizontal) > .01f) SetCannonX(CannonX + horizontal * Time.unscaledDeltaTime * .85f);
            if (!pointerHeld) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(playfield, point, null, out var local))
            {
                var width = Mathf.Max(1f, playfield.rect.width);
                SetCannonX(Mathf.Clamp01((local.x / width) + .5f));
            }
        }

        private bool PointerIsInPlayfield(Vector2 point)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(playfield, point, null, out var local)) return false;
            return playfield.rect.Contains(local);
        }

        private void UpdateWorm(float dt)
        {
            var speed = DLWWormArcadeLevels.Get(level).WormSpeed * (combatTime<slowUntil ? .72f : 1f);
            wormTravel += speed * dt;
            for (int i = 0; i < segmentCount; i++) recoilOffset[i] = Mathf.MoveTowards(recoilOffset[i], 0f, dt * .17f);
            var head = DLWWormArcadeLevels.Serpentine(wormTravel + recoilOffset[0]);
            wormX = head.X; wormY = head.Y;
            float danger = Mathf.InverseLerp(.48f, .16f, wormY);
            dangerBorder.effectColor = Color.Lerp(new Color(.47f,.52f,.34f,.45f), new Color(1f,.24f,.09f,.65f + .25f * Mathf.Sin(Time.unscaledTime * 7f)), danger);
            if (wormY <= .025f)
            {
                DLWCorrosionArcadeAudio.Danger(gameObject);
                LoseLevel();
                UpdateHud();
                if (!playing) return;
            }
            LayoutWorm();
        }

        private bool TryHit(Vector2 bullet)
        {
            float radiusY=SegmentWidth()*.35f*playfield.rect.width/Mathf.Max(1f,playfield.rect.height);
            for(int i=1;i<segmentCount;i++)
            {
                if(!BodyVisible(i))continue;
                var position=SegmentPosition(i);
                if(Mathf.Abs(position.x-bullet.x)>SegmentWidth()*.5f || Mathf.Abs(position.y-bullet.y)>radiusY+.0225f)continue;
                bool critical=UnityEngine.Random.value<DLWWormArcadeLevels.CriticalChance(criticalBonus[0]);
                DamageSegment(i,WeaponDamage(0)*(critical?2f:1f),critical,0);
                return true;
            }
            return false;
        }

        private void WinLevel()
        {
            playing = false;
            LayoutWorm();
            UpdateHud();
            for (var i = 0; i < MaxBullets; i++) SetBullet(i, false);
            campaignComplete = true;
            UpdateResultSummary(true);
            resultLabel.text = campaignComplete ? T("dlw.worm.complete") : T("dlw.worm.won");
            resultSeal.SetVictory(true); resultIcon.gameObject.SetActive(true);
            resultActionLabel.text = T("dlw.worm.retry");
            resultAction.image.color = Color.white;
            result.SetActive(true); result.transform.SetAsLastSibling();
        }

        private void LoseLevel()
        {
            playing = false;
            for (var i = 0; i < MaxBullets; i++) SetBullet(i, false);
            UpdateResultSummary(false);
            resultLabel.text = AT("Рубеж прорван","The line was breached","Hat aşıldı","Die Linie wurde durchbrochen");
            resultSeal.SetVictory(false); resultIcon.gameObject.SetActive(true);
            resultActionLabel.text = T("dlw.worm.retry");
            resultAction.image.color = Color.white;
            result.SetActive(true); result.transform.SetAsLastSibling();
        }

        private void UpdateResultSummary(bool victory)
        {
            resultDetail.text=victory?AT("Змей уничтожен. Твой комплект выдержал бой.","The serpent is destroyed. Your loadout held the line.","Yılan yok edildi. Donanımın hattı korudu.","Die Schlange ist besiegt. Deine Ausrüstung hielt stand."):
                AT("Змей достиг выхода. Смени комплект или попробуй снова.","The serpent reached the exit. Adjust your loadout or retry.","Yılan çıkışa ulaştı. Donanımını değiştir veya tekrar dene.","Die Schlange erreichte den Ausgang. Ausrüstung anpassen oder erneut versuchen.");
            resultScore.text=score+"\n"+AT("СЧЁТ","SCORE","PUAN","PUNKTE");
            resultPacks.text=packState.DestroyedCount+" / "+DLWArcadePackRules.PackCount+"\n"+AT("ПАКИ","PACKS","PAKETLER","GRUPPEN");
            resultWeapons.text=(InstalledCount()-1)+" / 4\n"+AT("МОДУЛИ","MODULES","MODÜLLER","MODULE");
        }

        private void ResultAction() => StartCampaign();

        private void ShowMenu()
        {
            playing = false; pointerHeld = false; draggingPlayfield = false;
            ResetWeapons();packState.Reset();focusedPackId=0;
            level = 1; score = 0; segmentCount = 0; wormTravel = DLWWormArcadeLevels.SpawnTravel;
            SetCannonX(.5f);
            LayoutWorm();
            if (menu != null) {menu.SetActive(true);menu.transform.SetAsLastSibling();}
            if (result != null) result.SetActive(false);
            if (upgrades != null) upgrades.SetActive(false);
            UpdateHud();
        }

        private void Close()
        {
            playing = false; pointerHeld = false; draggingPlayfield = false;
            var callback = onClose;
            onClose = null;
            Destroy(gameObject);
            callback?.Invoke();
        }

        private void OnDisable() { pointerHeld = false; draggingPlayfield = false; playing = false; }
        private void OnDestroy() { if(activeGame==this)activeGame=null; DLWCorrosionArcadeAudio.CleanupOwnerState(gameObject); }
        private void OnApplicationFocus(bool focused)
        { hasFocus = focused; pointerHeld = draggingPlayfield = false; }
        private void OnApplicationPause(bool paused)
        { applicationPaused = paused; pointerHeld = draggingPlayfield = false; }
        private void OnRectTransformDimensionsChange() { if (safeRoot != null) ApplySafeArea(); }

        private float CannonX => cannon == null ? .5f : (cannon.anchorMin.x + cannon.anchorMax.x) * .5f;
        private void SetCannonX(float x)
        {
            float height=.06f*Mathf.Max(1f,playfield.rect.width)/Mathf.Max(1f,playfield.rect.height);
            Place(cannon,new Vector2(Mathf.Clamp(x,.055f,.945f),.12f),new Vector2(.06f,height));
        }
        private float SegmentWidth() => DLWWormArcadeLevels.SegmentSpacing;
        private Vector2 SegmentPosition(int index)
        {
            var point = DLWWormArcadeLevels.Serpentine(wormTravel + recoilOffset[Mathf.Clamp(index, 0, MaxSegments - 1)] - index * SegmentWidth());
            return new Vector2(point.X, point.Y);
        }
        private void LayoutWorm()
        {
            var spacing = SegmentWidth();
            float visualWidth=DLWWormArcadeLevels.SegmentVisualWidth;
            float circleHeight = visualWidth * Mathf.Max(1f, playfield.rect.width) / Mathf.Max(1f, playfield.rect.height);
            for (var i = 0; i < MaxSegments; i++)
            {
                var active = i < segmentCount && (i==0 || BodyRenderable(i));
                var reward=i>0 && i<segmentCount ? DLWArcadePackRules.Reward(PackId(i)) : DLWArcadePackReward.None;
                nodeOutlines[i].enabled = active && reward!=DLWArcadePackReward.None;
                nodeOutlines[i].effectColor=reward==DLWArcadePackReward.Weapon ? new Color(1f,.72f,.21f,.85f) : new Color(.35f,.9f,.8f,.65f);
                if (segments[i].gameObject.activeSelf != active) segments[i].gameObject.SetActive(active);
                if (!active) continue;
                Vector2 position = SegmentPosition(i);
                Place(segments[i].rectTransform, position, new Vector2(visualWidth, circleHeight));
                ApplyCreatureSprite(i);
                var behind = DLWWormArcadeLevels.Serpentine(wormTravel + recoilOffset[i] - (i + .12f) * spacing);
                Vector2 tangent = position - new Vector2(behind.X, behind.Y);
                if (tangent.sqrMagnitude > .00001f)
                    segments[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(tangent.y * playfield.rect.height, tangent.x * playfield.rect.width) * Mathf.Rad2Deg);
            }
            LayoutPackHealth();
        }
        private void LayoutPackHealth()
        {
            for(int pack=0;pack<packHealthLabels.Length;pack++)
            {
                int member=-1;float best=float.MaxValue;
                if(playing || upgrades.activeSelf)
                    for(int i=1;i<segmentCount;i++)
                    {
                        if(PackId(i)!=pack || !BodyVisible(i))continue;
                        float distance=Mathf.Abs(segmentIds[i]%DLWArcadePackRules.SegmentsPerPack-2);
                        if(distance<best){member=i;best=distance;}
                    }
                var label=packHealthLabels[pack];
                bool visible=member>0&&packState.IsAlive(pack);
                label.gameObject.SetActive(visible);if(!visible)continue;
                int hp=Mathf.CeilToInt(packState.Health(pack));
                if(packHpShown[pack]!=hp){packHpShown[pack]=hp;label.text=hp.ToString();}
                Place(label.rectTransform,SegmentPosition(member),new Vector2(.065f,.031f));
            }
        }
        private void ApplyCreatureSprite(int index)
        {
            string art = index == 0 ? "head" : index == segmentCount - 1 ? "tail" : index % 3 == 0 ? "segment_c" : index % 3 == 1 ? "segment_a" : "segment_b";
            Sprite sprite = DLWCorrosionArcadeArt.Load(art);
            if (sprite == null) return;
            var image = segments[index];
            if (image.sprite != sprite) image.sprite = sprite;
            int pack=index>0 ? PackId(index) : FirstAlivePack();
            float health=packState.Health(pack)/Mathf.Max(1f,packState.Maximum(pack));
            Color typeColor=PackTint(DLWArcadePackRules.EnemyType(pack));
            image.color=index==0 ? new Color(.92f,.95f,.82f)
                : Time.unscaledTime<hitUntil[index] ? new Color(1f,.72f,.34f) : Color.Lerp(typeColor*.7f,typeColor,health);
            if(index>0)image.color=new Color(image.color.r,image.color.g,image.color.b,1f);
            image.preserveAspect = true;
        }
        private void SetBullet(int index, bool active) { bulletActive[index] = active; bullets[index].gameObject.SetActive(active); }
        private void UpdateHud()
        {
            if (levelLabel == null) return;
            levelLabel.text = L("dlw.worm.pack.progress",packState.DestroyedCount,DLWArcadePackRules.PackCount);
            scoreLabel.text = L("dlw.worm.score", score);
            remainingLabel.text=AT("Модули ","Modules ","Modüller ","Module ")+(InstalledCount()-1)+"/4";
            if(encounterProgress!=null)Stretch(encounterProgress.rectTransform,Vector2.zero,new Vector2(packState.DestroyedCount/(float)DLWArcadePackRules.PackCount,1),Vector2.zero,Vector2.zero);
            if(!packState.IsAlive(focusedPackId))focusedPackId=FirstAlivePack();
            messageLabel.text=(packState.RemainingCount==0 ? T("dlw.worm.complete") : L("dlw.worm.pack.status",focusedPackId+1,T("dlw.worm.enemy."+DLWArcadePackRules.EnemyType(focusedPackId)),Mathf.CeilToInt(packState.Health(focusedPackId)),Mathf.CeilToInt(packState.Maximum(focusedPackId))));
        }
        private static string T(string key) => GameLocalization.Text(key);
        private static string L(string key, params object[] values) => string.Format(T(key), values);

        private void AddHeadEyes()
        {
            for (var i = 0; i < 2; i++)
            {
                var eye = Panel(segments[0].transform, "Eye_" + i, Color.white, i == 0 ? new Vector2(.25f, .55f) : new Vector2(.58f, .55f), i == 0 ? new Vector2(.43f, .78f) : new Vector2(.76f, .78f));
                eye.sprite = CircleSprite(); eye.preserveAspect = true;
            }
        }
        private static Sprite CircleSprite()
        {
            if (circleSprite != null) return circleSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++) for (var x = 0; x < size; x++)
            {
                float dx = (x + .5f) / size * 2f - 1f, dy = (y + .5f) / size * 2f - 1f;
                pixels[y * size + x] = dx * dx + dy * dy <= 1f ? Color.white : Color.clear;
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            return circleSprite;
        }

        private static Image Panel(Transform parent, string name, Color color, Vector2 min, Vector2 max)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.color = color; image.raycastTarget = false;
            Stretch(image.rectTransform, min, max, Vector2.zero, Vector2.zero);
            return image;
        }
        private static TMP_Text Label(Transform parent, string name, string value, float size, TextAlignmentOptions align, Vector2 min, Vector2 max, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false); text.text = value; text.fontSize = size; text.alignment = align; text.color = color;
            text.textWrappingMode = TextWrappingModes.Normal; text.raycastTarget = false; text.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(text.rectTransform, min, max, Vector2.zero, Vector2.zero);
            MainLobbyButtonStyle.ApplyFont(text);
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Min(18f, size);
            text.fontSizeMax = size;
            return text;
        }
        private static Button Button(Transform parent, string name, string value, UnityEngine.Events.UnityAction action, Vector2 min, Vector2 max, Color color)
        {
            var image = Panel(parent, name, color, min, max); image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            Label(image.transform, "Label", value, 20, TextAlignmentOptions.Center, Vector2.zero, Vector2.one, Color.white);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 28;
            DLWStationClickSound.Bind(button);
            DLWArcadeButtonSkin.Apply(button);
            return button;
        }
        private void ApplySafeArea()
        {
            if (safeRoot == null || Screen.width <= 0 || Screen.height <= 0) return;
            Rect area = Screen.safeArea;
            safeRoot.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safeRoot.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safeRoot.offsetMin = safeRoot.offsetMax = Vector2.zero;
            if(armoryContent!=null)Stretch(armoryContent,safeRoot.anchorMin,safeRoot.anchorMax,Vector2.zero,Vector2.zero);
        }
        private static void Place(RectTransform rect, Vector2 point, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = point; rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(size.x * Mathf.Max(1f, rect.parent.GetComponent<RectTransform>().rect.width), size.y * Mathf.Max(1f, rect.parent.GetComponent<RectTransform>().rect.height));
        }
        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
        }
    }
}
