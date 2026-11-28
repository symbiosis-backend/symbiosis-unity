using System.Collections.Generic;
using MahjongGame.Cosmic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame
{
    // Presentation adapter only; ProfileSetupUI remains the owner of every auth callback.
    internal sealed class DLWAuthChoiceV22 : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/AuthChoiceV22/";
        private const string V26Folder = "DynastyLegacy/AuthChoiceV26/";
        private const string FirstPageFolder = "DynastyLegacy/FirstPageV08/";
        private const string WideLogoFolder = "DynastyLegacy/WideLogoV05/";
        private const float DesignWidth = 1500f;
        private const float DesignHeight = 720f;
        private static readonly string[] RequiredArt =
        {
            "backdrop", "login", "register", "back", "shutter-top", "shutter-bottom",
            "wordmark-full", "wordmark-compact"
        };
        private static readonly string[] PhraseLead = { "Твой путь. Твои решения.", "Your path. Your choices.", "Yolun. Kararların.", "Dein Weg. Deine Entscheidungen." };
        private static readonly string[] PhraseEnding = { "Твоё наследие.", "Your legacy.", "Mirasın.", "Dein Vermächtnis." };
        private static readonly string[] LoginDescriptions = { "В существующий аккаунт", "Use an existing account", "Mevcut hesabına giriş yap", "Bestehendes Konto öffnen" };
        private static readonly string[] RegistrationDescriptions = { "Создать аккаунт", "Create an account", "Hesap oluştur", "Konto erstellen" };

        private readonly Button[] buttons = new Button[3];
        private readonly TMP_Text[] labels = new TMP_Text[3];
        private readonly DLWVectorStationGraphic[] buttonArt = new DLWVectorStationGraphic[3];
        private readonly RectTransform[,] shutters = new RectTransform[2, 2];
        private readonly DLWVectorStationGraphic[] shutterArt = new DLWVectorStationGraphic[4];
        private readonly RectTransform[] dlsGlyphs = new RectTransform[3];
        private readonly DLWVectorStationGraphic[] dlsGlyphArt = new DLWVectorStationGraphic[3];
        private RectTransform page, cover, frame, wordmarkStage, fullWordmarkMask;
        private RectTransform wordmarkSheenMask;
        private readonly RectTransform[] sheenBands = new RectTransform[3];
        private readonly Image[] sheenImages = new Image[3];
        private DLWVectorStationGraphic fullWordmark, compactWordmark;
        private RectTransform rasterLogoRoot, rasterLogoClip;
        private Image rasterLogoCompact, rasterLogoFull, rasterLogoL, rasterLogoS;
        private CanvasGroup rasterLogoGroup;
        private Material rasterLogoGlint;
        private bool rasterLogoAvailable;
        private float wordmarkStarted;
        private static readonly int TitleSweepId = Shader.PropertyToID("_Sweep");
        private static readonly int TitleStrengthId = Shader.PropertyToID("_Strength");
        private TMP_Text phrase, phraseLead;
        private readonly TMP_Text[] subtitles = new TMP_Text[2];
        private readonly Image[] chargeCells = new Image[5];
        private GameObject legacyTablet;
        private bool legacyTabletWasActive;
        private Material vectorMaterial;
        private bool ready;
        private bool formTransition, holdCompactLogo;
        private RectTransform phraseRoot;
        internal bool IsFormTransitioning => formTransition;
        private bool closingToLanguages, replayEntrance;
        private float closingElapsed;
        private float started;
        private bool continuousLanguageLogo;
        private CanvasGroup wordmarkHandoffGroup;
        private static TMP_FontAsset authFont;

        internal static bool TryInstall(RectTransform page)
        {
            if (!Application.isPlaying || page == null) return false;
            if (page.GetComponent<DLWAuthChoiceV22>() != null) return true;
            var sprites = new Dictionary<string, Sprite>();
            foreach (string key in RequiredArt)
            {
                bool hasV26Replacement = key == "login" || key == "register" || key == "back" ||
                    key == "shutter-top" || key == "shutter-bottom";
                if (hasV26Replacement && Load(V26Folder + key, key, sprites)) continue;
                if (!Load(Folder + key, key, sprites)) return false;
            }
            Load(V26Folder + "carrier", "carrier", sprites);
            Load(V26Folder + "phrase", "phrase", sprites);
            foreach (string key in new[] { "d", "l", "s" })
                if (!Load(FirstPageFolder + "glyph_" + key, "glyph_" + key, sprites)) return false;
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (material == null) return false;
            var found = new[]
            {
                FindDirectButton(page, "ChooseLogin"), FindDirectButton(page, "ChooseRegistration"),
                FindDirectButton(page, "BackToLanguage")
            };
            foreach (Button button in found) if (button == null) return false;
            var adapter = page.gameObject.AddComponent<DLWAuthChoiceV22>();
            adapter.Initialize(page, found, sprites, material);
            return true;
        }

        private static Button FindDirectButton(RectTransform owner, string name)
        {
            Transform child = owner.Find(name);
            return child != null && child.parent == owner ? child.GetComponent<Button>() : null;
        }

        private static bool Load(string path, string key, Dictionary<string, Sprite> into)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(path);
            if (sprite == null || sprite.vertices.Length == 0 || sprite.vertices.Length >= 65000) return false;
            into[key] = sprite;
            return true;
        }

        private void Initialize(RectTransform owner, Button[] original, Dictionary<string, Sprite> sprites, Material material)
        {
            page = owner;
            Transform tablet = page.parent != null && page.parent.parent != null ? page.parent.parent.Find("TabletBackdrop") : null;
            if (tablet != null) { legacyTablet = tablet.gameObject; legacyTabletWasActive = legacyTablet.activeSelf; legacyTablet.SetActive(false); }
            vectorMaterial = material;
            Canvas parentCanvas = page.GetComponentInParent<Canvas>();
            Canvas pageCanvas = page.GetComponent<Canvas>();
            if (pageCanvas == null) pageCanvas = page.gameObject.AddComponent<Canvas>();
            pageCanvas.overrideSorting = true;
            pageCanvas.sortingOrder = parentCanvas != null ? parentCanvas.sortingOrder + 20 : 32020;
            if (page.GetComponent<GraphicRaycaster>() == null) page.gameObject.AddComponent<GraphicRaycaster>();

            foreach (Transform child in page)
                if (child.GetComponent<Button>() == null) child.gameObject.SetActive(false);
            Image oldSurface = page.GetComponent<Image>();
            if (oldSurface != null) { oldSurface.color = Color.clear; oldSurface.raycastTarget = false; }

            cover = MakeRect(page, "AuthChoiceOpaqueCover");
            Image coverImage = cover.gameObject.AddComponent<Image>();
            coverImage.color = new Color(.015f, .028f, .041f, 1f);
            coverImage.raycastTarget = true;
            cover.SetAsFirstSibling();
            frame = MakeRect(page, "AuthChoiceVectorV22");
            DLWEntryCosmosV26.Attach(page, vectorMaterial).Root.SetSiblingIndex(1);
            Sprite sharedOverlay = global::DownloadedResources.Load<Sprite>(FirstPageFolder + "v28-auth-chassis");
            Sprite carrier = sprites.TryGetValue("carrier", out Sprite v26Carrier)
                ? v26Carrier : sharedOverlay != null ? sharedOverlay : sprites["backdrop"];
            Graphic(frame, "Backdrop", carrier, false);
            wordmarkStage = MakeRect(frame, "WordmarkStage1500x720");
            compactWordmark = Graphic(wordmarkStage, "WordmarkCompact", sprites["wordmark-compact"], false);
            fullWordmarkMask = MakeRect(wordmarkStage, "WordmarkFullReveal");
            Stretch(fullWordmarkMask);
            fullWordmarkMask.gameObject.AddComponent<RectMask2D>();
            fullWordmark = Graphic(fullWordmarkMask, "WordmarkFull", sprites["wordmark-full"], false);

            for (int i = 0; i < 3; i++)
            {
                buttons[i] = original[i];
                labels[i] = buttons[i].GetComponentInChildren<TMP_Text>(true);
                foreach (Transform child in buttons[i].transform)
                    child.gameObject.SetActive(labels[i] != null &&
                        (child == labels[i].transform || labels[i].transform.IsChildOf(child)));
                foreach (Outline outline in buttons[i].GetComponents<Outline>()) outline.enabled = false;
                DLWLegacyImageStyle legacy = buttons[i].GetComponent<DLWLegacyImageStyle>();
                if (legacy != null) legacy.enabled = false;
                AspectRatioFitter aspect = buttons[i].GetComponent<AspectRatioFitter>();
                if (aspect != null) aspect.enabled = false;
                buttons[i].transition = Selectable.Transition.None;
                if (buttons[i].image != null)
                {
                    buttons[i].image.color = Color.clear;
                    buttons[i].image.sprite = null;
                    buttons[i].image.overrideSprite = null;
                    buttons[i].image.raycastTarget = true;
                }
                RectTransform visual = MakeRect(buttons[i].transform, "AuthChoiceVectorVisual");
                Stretch(visual);
                visual.SetAsFirstSibling();
                string artKey = i == 0 ? "login" : i == 1 ? "register" : "back";
                buttonArt[i] = Graphic(visual, "VectorButton", sprites[artKey], true);
                if (labels[i] != null)
                {
                    labels[i].transform.SetParent(visual, false);
                    foreach (Shadow shadow in labels[i].GetComponents<Shadow>()) shadow.enabled = false;
                    labels[i].transform.SetAsLastSibling();
                }
                if (i < 2) subtitles[i] = Label(visual, "ActionDescription", string.Empty);
                if (i < 2) visual.gameObject.AddComponent<RectMask2D>();
                buttons[i].transform.SetAsLastSibling();
            }

            for (int buttonIndex = 0; buttonIndex < 2; buttonIndex++)
            {
                RectTransform visual = buttons[buttonIndex].transform.Find("AuthChoiceVectorVisual") as RectTransform;
                shutters[buttonIndex, 0] = Shutter(visual, "ShutterTop", sprites["shutter-top"], true,
                    ref shutterArt[buttonIndex * 2]);
                shutters[buttonIndex, 1] = Shutter(visual, "ShutterBottom", sprites["shutter-bottom"], false,
                    ref shutterArt[buttonIndex * 2 + 1]);
            }
            string[] glyphKeys = { "glyph_d", "glyph_l", "glyph_s" };
            for (int i = 0; i < glyphKeys.Length; i++)
            {
                dlsGlyphArt[i] = Graphic(wordmarkStage, "TransitionGlyph_" + glyphKeys[i], sprites[glyphKeys[i]], true);
                dlsGlyphs[i] = dlsGlyphArt[i].rectTransform;
            }
            DLWVectorStationGraphic stencil = Graphic(wordmarkStage, "WordmarkSheenStencil", sprites["wordmark-full"], false);
            wordmarkSheenMask = stencil.rectTransform;
            Mask sheenMask = stencil.gameObject.AddComponent<Mask>(); sheenMask.showMaskGraphic = false;
            for (int i = 0; i < 3; i++)
            {
                sheenBands[i] = MakeRect(wordmarkSheenMask, "MetalSheen" + i);
                sheenImages[i] = sheenBands[i].gameObject.AddComponent<Image>();
                sheenImages[i].raycastTarget = false;
            }
            BuildRasterWordmark();
            phraseRoot = MakeRect(frame, "AuthPhraseGroup");
            Region(phraseRoot, 400f, 174f, 700f, 97f);
            Sprite phrasePlate = sprites.TryGetValue("phrase", out Sprite v26Phrase)
                ? v26Phrase : global::DownloadedResources.Load<Sprite>(FirstPageFolder + "v28-auth-phrase");
            if (phrasePlate != null)
            {
                RectTransform plate = Graphic(phraseRoot, "PhrasePlate", phrasePlate, false).rectTransform;
                // Keep the existing full-SVG viewport inside the actual plaque bounds.
                plate.anchorMin = new Vector2(-400f / 700f, -435f / 97f);
                plate.anchorMax = new Vector2(1100f / 700f, 285f / 97f);
                plate.offsetMin = plate.offsetMax = Vector2.zero;
            }
            phraseLead = Label(phraseRoot, "AuthPhraseLead", string.Empty);
            PhraseRegion(phraseLead.rectTransform, 15f, 16f, 670f, 35f);
            phraseLead.alignment = TextAlignmentOptions.Center;
            phrase = Label(phraseRoot, "AuthPhrase", string.Empty);
            PhraseRegion(phrase.rectTransform, 15f, 51f, 670f, 42f);
            phrase.alignment = TextAlignmentOptions.Center;
            for (int i = 0; i < 5; i++)
            {
                RectTransform cell = MakeRect(frame, "ChargeCell" + i);
                // V26 carrier bakes the empty cells. Light them bottom-to-top.
                Region(cell, 741f, 332f + 29f * (4 - i), 18f, 12f);
                chargeCells[i] = cell.gameObject.AddComponent<Image>();
                chargeCells[i].raycastTarget = false;
            }
            ready = true;
            started = Time.unscaledTime;
            wordmarkStarted = Time.unscaledTime;
            LayoutFrame();
            UpdatePresentation(0f);
        }

        private RectTransform Shutter(Transform parent, string name, Sprite sprite, bool top,
            ref DLWVectorStationGraphic art)
        {
            RectTransform rect = MakeRect(parent, name);
            rect.anchorMin = new Vector2(0f, top ? .5f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : .5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            art = Graphic(rect, "Vector", sprite, false);
            return rect;
        }

        private void BuildRasterWordmark()
        {
            Sprite compact=global::DownloadedResources.Load<Sprite>(WideLogoFolder+"dls-compact");
            Sprite full=global::DownloadedResources.Load<Sprite>(WideLogoFolder+"title-full");
            Sprite letterL=global::DownloadedResources.Load<Sprite>(WideLogoFolder+"title-l");
            Sprite letterS=global::DownloadedResources.Load<Sprite>(WideLogoFolder+"title-s");
            if(compact==null||full==null||letterL==null||letterS==null)return;
            rasterLogoRoot=MakeRect(wordmarkStage,"WideLogoV05"); Stretch(rasterLogoRoot);
            rasterLogoGroup=rasterLogoRoot.gameObject.AddComponent<CanvasGroup>();
            rasterLogoGroup.interactable=false; rasterLogoGroup.blocksRaycasts=false;
            rasterLogoCompact=Raster(rasterLogoRoot,"Compact",compact,true);
            rasterLogoClip=MakeRect(rasterLogoRoot,"Reveal");
            rasterLogoClip.gameObject.AddComponent<RectMask2D>();
            rasterLogoFull=Raster(rasterLogoClip,"FullTitle",full,false);
            rasterLogoFull.rectTransform.anchorMin=rasterLogoFull.rectTransform.anchorMax=
                rasterLogoFull.rectTransform.pivot=new Vector2(0f,1f);
            rasterLogoFull.rectTransform.anchoredPosition=Vector2.zero;
            rasterLogoL=Raster(rasterLogoRoot,"MovingL",letterL,true);
            rasterLogoS=Raster(rasterLogoRoot,"MovingS",letterS,true);
            Shader shader=global::DownloadedResources.Load<Shader>("DynastyLegacy/UI/MainMenuTitleGlint");
            if(shader!=null&&shader.isSupported)
            {
                rasterLogoGlint=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
                rasterLogoFull.material=rasterLogoGlint;
                rasterLogoGlint.SetFloat(TitleStrengthId,0f);
            }
            rasterLogoAvailable=true;
            HideLegacyWordmark();
            ApplyRasterLogoPose(-.01f);
        }

        private static Image Raster(Transform parent,string name,Sprite sprite,bool preserveAspect)
        {
            Image image=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false); image.sprite=sprite; image.color=Color.white;
            image.preserveAspect=preserveAspect; image.raycastTarget=false; return image;
        }

        private void HideLegacyWordmark()
        {
            compactWordmark.color=Color.clear; fullWordmark.color=Color.clear;
            foreach(DLWVectorStationGraphic glyph in dlsGlyphArt)if(glyph!=null)glyph.color=Color.clear;
            if(wordmarkSheenMask!=null)wordmarkSheenMask.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (!ready) return;
            started = replayEntrance ? Time.unscaledTime : Time.unscaledTime - 3.85f;
            if(!formTransition)
            {
                holdCompactLogo=false;
                wordmarkStarted=Time.unscaledTime;
            }
            replayEntrance = false;
            closingToLanguages = false;
            if (legacyTablet != null) legacyTablet.SetActive(false);
            for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++)
                    if (shutters[i, j] != null) shutters[i, j].gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            closingToLanguages = false;
            if (legacyTablet != null) legacyTablet.SetActive(legacyTabletWasActive);
        }

        private void OnDestroy()
        {
            if(rasterLogoGlint!=null)Destroy(rasterLogoGlint);
        }

        internal bool TryCloseToLanguages(MonoBehaviour host, System.Action next)
        {
            if (!ready || host == null || next == null) return false;
            if (closingToLanguages) return true;
            closingToLanguages = true;
            replayEntrance = true;
            host.StartCoroutine(CloseToLanguages(next));
            return true;
        }

        private System.Collections.IEnumerator CloseToLanguages(System.Action next)
        {
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            bool wasInteractable = group.interactable;
            group.interactable = false;
            float initial = Mathf.Clamp(Time.unscaledTime - started, 0f, 1.45f);
            try
            {
                const float duration = .45f;
                for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
                {
                    if (page == null || !page.gameObject.activeInHierarchy) yield break;
                    closingElapsed = Mathf.Lerp(initial, 0f, Ease(elapsed / duration));
                    UpdateShutters(closingElapsed);
                    yield return null;
                }
                closingElapsed = 0f;
                UpdateShutters(0f);
                // Show a fully closed pose before switching back to languages.
                yield return null;
                next();
            }
            finally
            {
                closingToLanguages = false;
                if (group != null) group.interactable = wasInteractable;
            }
        }

        private void LateUpdate()
        {
            if (!ready) return;
            LayoutFrame();
            if (formTransition) { UpdateWordmark(0f); return; }
            if (closingToLanguages) UpdateShutters(closingElapsed);
            else UpdatePresentation(Time.unscaledTime - started);
        }

        private void LayoutFrame()
        {
            // Legacy return animations can reactivate this page-local bitmap.
            // Keep only the continuous full-viewport cosmos and vector frame.
            Transform oldTablet = page.Find("TabletBackdrop");
            if (oldTablet != null && oldTablet.gameObject.activeSelf)
                oldTablet.gameObject.SetActive(false);
            if (legacyTablet != null && legacyTablet.activeSelf)
                legacyTablet.SetActive(false);
            Canvas canvas = page.GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            SetScreenRect(cover, new Rect(0f, 0f, Screen.width, Screen.height), camera);
            SetScreenRect(frame, LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea), camera);
            float wordmarkScale = Mathf.Min(frame.rect.width / DesignWidth, frame.rect.height / DesignHeight);
            wordmarkStage.anchorMin = wordmarkStage.anchorMax = wordmarkStage.pivot = new Vector2(.5f, .5f);
            wordmarkStage.anchoredPosition = new Vector2(
                1110f * wordmarkScale * DLWEntryCosmosV26.FormSceneProgress, 0f);
            wordmarkStage.sizeDelta = new Vector2(DesignWidth * wordmarkScale, DesignHeight * wordmarkScale);
            DLWEntryCosmosV26.ApplyBrandingDeparture(wordmarkStage, wordmarkScale);
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            bool transitioning = group != null && !group.interactable;
            if (!transitioning)
            {
                LayoutButton(buttons[0], 185f, 300f, 525f, 204f);
                LayoutButton(buttons[1], 790f, 300f, 525f, 204f);
                LayoutButton(buttons[2], 75f, 570f, 240f, 88f);
            }
            float scale = Mathf.Min(frame.rect.width / DesignWidth, frame.rect.height / DesignHeight);
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null) continue;
                Style(labels[i], (i == 2 ? 27f : 35f) * scale);
                labels[i].alignment = i == 2 ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
                labels[i].margin = Vector4.zero;
                labels[i].characterSpacing = 0f;
                labels[i].raycastTarget = false;
                RectTransform labelRect = labels[i].rectTransform;
                labelRect.anchorMin = i == 2
                    ? new Vector2(85f / 240f, 1f - 76f / 88f)
                    : new Vector2(139f / 525f, 1f - 84f / 204f);
                labelRect.anchorMax = i == 2
                    ? new Vector2(210f / 240f, 1f - 32f / 88f)
                    : new Vector2(469f / 525f, 1f - 26f / 204f);
                labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
                if (i < 2)
                {
                    TMP_Text sub = subtitles[i];
                    Style(sub, 23f * scale); sub.alignment = TextAlignmentOptions.MidlineLeft;
                    sub.rectTransform.anchorMin = new Vector2(139f / 525f, 1f - 121f / 204f);
                    sub.rectTransform.anchorMax = new Vector2(469f / 525f, 1f - 81f / 204f);
                    sub.rectTransform.offsetMin = sub.rectTransform.offsetMax = Vector2.zero;
                }
            }
            Style(phraseLead, 30f * scale);
            Style(phrase, 44f * scale);
            phraseLead.color = new Color(.75f,.80f,.79f);
            phrase.color = new Color(.89f,.77f,.56f);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i].image != null)
                {
                    buttons[i].image.color = Color.clear;
                    buttons[i].image.raycastTarget = true;
                }
                buttons[i].transform.SetAsLastSibling();
            }
        }

        private void LayoutButton(Button button, float x, float y, float width, float height)
        {
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            Vector3 center = new Vector3(
                (x + width * .5f) / DesignWidth * frame.rect.width - frame.rect.width * .5f,
                frame.rect.height * .5f - (y + height * .5f) / DesignHeight * frame.rect.height);
            rect.localPosition = page.InverseTransformPoint(frame.TransformPoint(center));
            rect.sizeDelta = new Vector2(width / DesignWidth * frame.rect.width, height / DesignHeight * frame.rect.height);
        }

        private void UpdatePresentation(float elapsed)
        {
            UpdateShutters(elapsed);
            UpdateWordmark(elapsed);
            UpdatePhrase(elapsed);
        }

        private void UpdateShutters(float elapsed)
        {
            float charge = Mathf.Clamp01((elapsed - .35f) / 1.1f);
            float open = Ease(charge);
            for (int i = 0; i < 5; i++)
                chargeCells[i].color = Color.Lerp(new Color(.14f,.20f,.18f), new Color(.83f,.70f,.45f), Ease(charge * 5f - i));
            for (int i = 0; i < 2; i++)
            {
                float travel = ((RectTransform)buttons[i].transform).rect.height * .5f;
                shutters[i, 0].anchoredPosition = Vector2.up * travel * open;
                shutters[i, 1].anchoredPosition = Vector2.down * travel * open;
                shutterArt[i * 2].color = shutterArt[i * 2 + 1].color = Color.white;
                buttonArt[i].color = Color.white;
                labels[i].alpha = 1f;
                shutters[i, 0].gameObject.SetActive(elapsed < 1.5f);
                shutters[i, 1].gameObject.SetActive(elapsed < 1.5f);
            }
            buttonArt[2].color = Color.white;
            if (labels[2] != null) labels[2].alpha = Ease((elapsed - 1.45f) / .3f);
        }

        private static void PhraseRegion(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(x / 700f, 1f - (y + height) / 97f);
            rect.anchorMax = new Vector2((x + width) / 700f, 1f - y / 97f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private Vector2 PhraseDockPosition(float scale)
        {
            Vector3[] corners = new Vector3[4];
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 2; i++)
            {
                ((RectTransform)buttons[i].transform).GetWorldCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector2 point = frame.InverseTransformPoint(corner);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            Vector2 half = phraseRoot.rect.size * scale * .5f;
            float gap = 12f * frame.rect.height / DesignHeight;
            // Include the carrier's lower edge, not only the two button faces.
            float carrierBottom = (DesignHeight * .5f - 525f) / DesignHeight * frame.rect.height;
            min.y = Mathf.Min(min.y, carrierBottom);
            // This is only the first, symmetric landing below the assembly.
            Vector2 center = new Vector2((min.x + max.x) * .5f, min.y - gap - half.y);
            center.x = Mathf.Clamp(center.x, frame.rect.xMin + half.x, frame.rect.xMax - half.x);
            center.y = Mathf.Max(center.y, frame.rect.yMin + gap + half.y);
            return center;
        }

        private Vector2 PhrasePackPosition(RectTransform chosen)
        {
            return frame.InverseTransformPoint(chosen.TransformPoint(chosen.rect.center));
        }

        internal bool TryOpenForm(MonoBehaviour host, RectTransform chosen, System.Action next)
        {
            if (!ready || host == null || chosen == null || next == null) return false;
            if (formTransition) return true;
            bool login = chosen == buttons[0].transform;
            if (!login && chosen != buttons[1].transform) return false;
            formTransition = true;
            host.StartCoroutine(OpenForm(login, next));
            return true;
        }

        private System.Collections.IEnumerator OpenForm(bool login, System.Action next)
        {
            float sceneStartedAt = Time.unscaledTime;
            holdCompactLogo = true;
            phraseLead.maxVisibleCharacters = int.MaxValue;
            phrase.maxVisibleCharacters = int.MaxValue;
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            bool oldInteraction = group.interactable;
            bool oldBlocksRaycasts = group.blocksRaycasts;
            group.interactable = false;
            group.blocksRaycasts = false;
            CanvasGroup phraseGroup = phraseRoot.GetComponent<CanvasGroup>();
            if (phraseGroup == null) phraseGroup = phraseRoot.gameObject.AddComponent<CanvasGroup>();
            float phraseAlpha = phraseGroup.alpha;
            SloganPlaqueOverlay overlay = CreateSloganPlaqueOverlay();
            DLWAuthFormsV04 form = null;
            // Keep the underlying assembly hidden once the covering plaque folds.
            // Do not hide the page/frame: they also contain the shared cosmos and DLS.
            var coveredParts = new System.Collections.Generic.List<GameObject>();
            var coveredStates = new System.Collections.Generic.List<bool>();
            Transform carrier = frame.Find("Backdrop");
            if (carrier != null) coveredParts.Add(carrier.gameObject);
            foreach (Button button in buttons)
                if (button != null) coveredParts.Add(button.gameObject);
            foreach (Image cell in chargeCells)
                if (cell != null) coveredParts.Add(cell.gameObject);
            foreach (GameObject part in coveredParts) coveredStates.Add(part.activeSelf);
            try
            {
                Rect home = RectInOverlay(phraseRoot, overlay.Root);
                Rect coverRect = DesignRectInOverlay(134f, 280f, 1232f, 246f, overlay.Root);
                Rect tileRect = DesignRectInOverlay(650f, 368f, 200f, 70f, overlay.Root);
                Rect formRect = FormRectInOverlay(login, overlay.Root);
                overlay.HomeSize = home.size;
                phraseGroup.alpha = 0f;
                SetPlaquePose(overlay, home, 1f, 1f);

                // The heritage plaque itself grows over the complete button carrier.
                for (float elapsed = 0f; elapsed < .85f; elapsed += Time.unscaledDeltaTime)
                {
                    DLWEntryCosmosV26.SetFormSceneProgress(Ease((Time.unscaledTime - sceneStartedAt) / 1.65f));
                    float t = Ease(elapsed / .85f);
                    SetPlaquePose(overlay, LerpRect(home, coverRect, t), Mathf.Lerp(1f, 1.5f, t), 1f);
                    yield return null;
                }
                SetPlaquePose(overlay, coverRect, 1.5f, 1f);
                for (float elapsed = 0f; elapsed < .25f; elapsed += Time.unscaledDeltaTime)
                {
                    DLWEntryCosmosV26.SetFormSceneProgress(Ease((Time.unscaledTime - sceneStartedAt) / 1.65f));
                    yield return null;
                }

                // The opaque plaque now covers the assembly. Remove it before the
                // plaque gets smaller, otherwise the old details reappear underneath.
                foreach (GameObject part in coveredParts) part.SetActive(false);

                // Fold to the central tile; the text disappears before the tight pose.
                for (float elapsed = 0f; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
                {
                    DLWEntryCosmosV26.SetFormSceneProgress(Ease((Time.unscaledTime - sceneStartedAt) / 1.65f));
                    float t = Ease(elapsed / .65f);
                    float textAlpha = 1f - Ease((t - .12f) / .58f);
                    SetPlaquePose(overlay, LerpRect(coverRect, tileRect, t), Mathf.Lerp(1.5f, .6f, t), textAlpha);
                    yield return null;
                }
                SetPlaquePose(overlay, tileRect, .6f, 0f);

                // The callback keeps all real controls/callbacks owned by ProfileSetupUI.
                // This overlay is a sibling of AuthChoice, so hiding that page cannot kill it.
                next();
                form = page.parent != null ? page.parent.GetComponent<DLWAuthFormsV04>() : null;
                if (form != null) form.SetTransitionAlpha(0f);
                for (float elapsed = 0f; elapsed < .85f; elapsed += Time.unscaledDeltaTime)
                {
                    DLWEntryCosmosV26.SetFormSceneProgress(Ease((Time.unscaledTime - sceneStartedAt) / 1.65f));
                    float t = Ease(elapsed / .85f);
                    float reveal = Ease((t - .48f) / .52f);
                    SetPlaquePose(overlay, LerpRect(tileRect, formRect, t), .6f, 0f);
                    overlay.Layer.alpha = 1f - reveal;
                    if (form != null) form.SetTransitionAlpha(reveal);
                    yield return null;
                }
                // Once unfolded, compose the form left and let the station return in close-up.
                overlay.Layer.alpha = 0f;
                if (form != null) form.SetTransitionAlpha(1f);
                for (float elapsed = 0f; elapsed < 1.65f; elapsed += Time.unscaledDeltaTime)
                {
                    float scene = Ease(elapsed / 1.65f);
                    if (form != null) form.SetSceneProgress(scene);

                    yield return null;
                }
                if (form != null) form.SetSceneProgress(1f);
                DLWEntryCosmosV26.SetFormSceneProgress(1f);
            }
            finally
            {
                if (form != null) form.SetTransitionAlpha(1f);
                for (int i = 0; i < coveredParts.Count; i++)
                    if (coveredParts[i] != null) coveredParts[i].SetActive(coveredStates[i]);
                phraseGroup.alpha = phraseAlpha;
                group.interactable = oldInteraction;
                group.blocksRaycasts = oldBlocksRaycasts;
                if (overlay != null && overlay.Root != null) Destroy(overlay.Root.gameObject);
                formTransition = false;
            }
        }

        internal bool TryReturnFromForm(MonoBehaviour host, bool login, System.Action next)
        {
            if (!ready || host == null || next == null || buttons[login ? 0 : 1] == null) return false;
            if (formTransition) return true;
            formTransition = true;
            host.StartCoroutine(ReturnFromForm(login, next));
            return true;
        }

        private System.Collections.IEnumerator ReturnFromForm(bool login, System.Action next)
        {
            holdCompactLogo = true;
            phraseLead.maxVisibleCharacters = int.MaxValue;
            phrase.maxVisibleCharacters = int.MaxValue;
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            bool oldInteraction = group.interactable;
            bool oldBlocksRaycasts = group.blocksRaycasts;
            group.interactable = false;
            group.blocksRaycasts = false;
            CanvasGroup phraseGroup = phraseRoot.GetComponent<CanvasGroup>();
            if (phraseGroup == null) phraseGroup = phraseRoot.gameObject.AddComponent<CanvasGroup>();
            float phraseAlpha = phraseGroup.alpha;
            phraseGroup.alpha = 0f;
            DLWAuthFormsV04 form = page.parent != null ? page.parent.GetComponent<DLWAuthFormsV04>() : null;
            SloganPlaqueOverlay overlay = CreateSloganPlaqueOverlay();
            try
            {
                Rect home = RectInOverlay(phraseRoot, overlay.Root);
                Rect coverRect = DesignRectInOverlay(134f, 280f, 1232f, 246f, overlay.Root);
                Rect tileRect = DesignRectInOverlay(650f, 368f, 200f, 70f, overlay.Root);
                Rect formRect = FormRectInOverlay(login, overlay.Root);
                overlay.HomeSize = home.size;
                SetPlaquePose(overlay, formRect, .6f, 0f);
                overlay.Layer.alpha = 0f;

                // Reverse the scene composition before folding the restored central form.
                for (float elapsed = 0f; elapsed < 1.65f; elapsed += Time.unscaledDeltaTime)
                {
                    float scene = 1f - Ease(elapsed / 1.65f);
                    if (form != null) form.SetSceneProgress(scene);
                    DLWEntryCosmosV26.SetFormSceneProgress(scene);
                    yield return null;
                }
                if (form != null) form.SetSceneProgress(0f);
                DLWEntryCosmosV26.SetFormSceneProgress(0f);

                // Fold the actual form to the same central tile while only its foreground fades.
                for (float elapsed = 0f; elapsed < .85f; elapsed += Time.unscaledDeltaTime)
                {
                    float t = Ease(elapsed / .85f);
                    SetPlaquePose(overlay, LerpRect(formRect, tileRect, t), .6f, 0f);
                    overlay.Layer.alpha = Ease(t / .30f);
                    if (form != null) form.SetTransitionAlpha(1f - Ease(t / .62f));
                    yield return null;
                }
                overlay.Layer.alpha = 1f;
                if (form != null) form.SetTransitionAlpha(0f);

                for (float elapsed = 0f; elapsed < .65f; elapsed += Time.unscaledDeltaTime)
                {
                    float t = Ease(elapsed / .65f);
                    float textAlpha = Ease((t - .22f) / .58f);
                    SetPlaquePose(overlay, LerpRect(tileRect, coverRect, t), Mathf.Lerp(.6f, 1.5f, t), textAlpha);
                    yield return null;
                }
                SetPlaquePose(overlay, coverRect, 1.5f, 1f);
                for (float elapsed = 0f; elapsed < .25f; elapsed += Time.unscaledDeltaTime)
                    yield return null;

                // Swap real form for the choice page only while the opaque plaque covers it.
                next();
                phraseGroup.alpha = 0f;
                for (float elapsed = 0f; elapsed < .85f; elapsed += Time.unscaledDeltaTime)
                {
                    float t = Ease(elapsed / .85f);
                    SetPlaquePose(overlay, LerpRect(coverRect, home, t), Mathf.Lerp(1.5f, 1f, t), 1f);
                    float handoff = Ease((t - .82f) / .18f);
                    overlay.Layer.alpha = 1f - handoff;
                    phraseGroup.alpha = phraseAlpha * handoff;
                    yield return null;
                }
            }
            finally
            {
                if (form != null) form.SetTransitionAlpha(1f);
                phraseGroup.alpha = phraseAlpha;
                group.interactable = oldInteraction;
                group.blocksRaycasts = oldBlocksRaycasts;
                if (overlay != null && overlay.Root != null) Destroy(overlay.Root.gameObject);
                formTransition = false;
                if(page!=null&&page.gameObject.activeInHierarchy&&DLWEntryCosmosV26.FormSceneProgress<=.001f)
                {
                    holdCompactLogo=false;
                    wordmarkStarted=Time.unscaledTime;
                }
            }
        }

        private sealed class SloganPlaqueOverlay
        {
            internal RectTransform Root;
            internal RectTransform Face;
            internal RectTransform TextStage;
            internal CanvasGroup Layer;
            internal TMP_Text Lead;
            internal TMP_Text Ending;
            internal float LeadFontSize;
            internal float EndingFontSize;
            internal Vector2 HomeSize;
        }

        private SloganPlaqueOverlay CreateSloganPlaqueOverlay()
        {
            Transform parent = page.parent;
            var rootObject = new GameObject("SloganPlaqueTransitionV26", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
            RectTransform root = rootObject.GetComponent<RectTransform>();
            root.SetParent(parent, false);
            Stretch(root);
            root.SetAsLastSibling();

            Canvas pageCanvas = page.GetComponent<Canvas>();
            Canvas canvas = rootObject.GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = pageCanvas != null ? pageCanvas.sortingOrder + 2 : 32022;
            CanvasGroup layer = rootObject.GetComponent<CanvasGroup>();
            layer.interactable = false;
            layer.blocksRaycasts = true;
            layer.alpha = 1f;

            var blockerObject = new GameObject("FullScreenInputBlocker", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(Image));
            RectTransform blocker = blockerObject.GetComponent<RectTransform>();
            blocker.SetParent(root, false);
            Stretch(blocker);
            Image blockerImage = blockerObject.GetComponent<Image>();
            blockerImage.color = Color.clear;
            blockerImage.raycastTarget = true;

            var faceObject = new GameObject("SloganPlaqueFace", typeof(RectTransform), typeof(CanvasRenderer));
            RectTransform face = faceObject.GetComponent<RectTransform>();
            face.SetParent(root, false);
            face.anchorMin = face.anchorMax = face.pivot = new Vector2(.5f, .5f);
            // Animate the same authored plaque as the resting slogan, rather
            // than substituting the generic language-transition panel.
            Sprite plaqueSprite = global::DownloadedResources.Load<Sprite>(V26Folder + "phrase");
            if (plaqueSprite == null)
                plaqueSprite = global::DownloadedResources.Load<Sprite>(FirstPageFolder + "v28-auth-phrase");
            if (plaqueSprite != null)
            {
                RectTransform plate = Graphic(face, "AuthoredSloganPlaque", plaqueSprite, false).rectTransform;
                plate.anchorMin = new Vector2(-400f / 700f, -435f / 97f);
                plate.anchorMax = new Vector2(1100f / 700f, 285f / 97f);
                plate.offsetMin = plate.offsetMax = Vector2.zero;
            }
            else
            {
                var panel = faceObject.AddComponent<DLWFirstPageExpandingPanel>();
                panel.raycastTarget = false;
                panel.SetPhase(1f);
            }

            RectTransform textStage = MakeRect(face, "UniformTextStage");
            textStage.anchorMin = textStage.anchorMax = textStage.pivot = new Vector2(.5f, .5f);
            textStage.anchoredPosition = Vector2.zero;
            TMP_Text leadCopy = CopyPlaqueText(textStage, "SloganLead", phraseLead);
            TMP_Text endingCopy = CopyPlaqueText(textStage, "SloganEnding", phrase);
            PhraseRegion(leadCopy.rectTransform, 15f, 16f, 670f, 35f);
            PhraseRegion(endingCopy.rectTransform, 15f, 51f, 670f, 42f);

            return new SloganPlaqueOverlay
            {
                Root = root,
                Face = face,
                TextStage = textStage,
                Layer = layer,
                Lead = leadCopy,
                Ending = endingCopy,
                LeadFontSize = phraseLead.fontSize,
                EndingFontSize = phrase.fontSize
            };
        }

        private static TMP_Text CopyPlaqueText(Transform parent, string objectName, TMP_Text source)
        {
            var textObject = new GameObject(objectName, typeof(RectTransform), typeof(CanvasRenderer));
            textObject.transform.SetParent(parent, false);
            var copy = textObject.AddComponent<TextMeshProUGUI>();
            copy.text = source.text;
            copy.font = source.font;
            copy.fontSharedMaterial = source.fontSharedMaterial;
            copy.fontStyle = source.fontStyle;
            copy.fontSize = source.fontSize;
            copy.alignment = source.alignment;
            copy.characterSpacing = source.characterSpacing;
            copy.textWrappingMode = TextWrappingModes.NoWrap;
            copy.overflowMode = TextOverflowModes.Overflow;
            copy.enableAutoSizing = false;
            copy.enableVertexGradient = false;
            copy.maxVisibleCharacters = int.MaxValue;
            copy.color = source.color;
            copy.raycastTarget = false;
            return copy;
        }

        private static void SetPlaquePose(SloganPlaqueOverlay overlay, Rect rect, float textScale, float textAlpha)
        {
            overlay.Face.localPosition = rect.center;
            overlay.Face.sizeDelta = rect.size;
            float uniformScale = Mathf.Max(.08f, textScale);
            overlay.TextStage.anchoredPosition = Vector2.zero;
            overlay.TextStage.sizeDelta = overlay.HomeSize * uniformScale;
            overlay.Lead.fontSize = overlay.LeadFontSize * uniformScale;
            overlay.Ending.fontSize = overlay.EndingFontSize * uniformScale;
            SetTextAlpha(overlay.Lead, textAlpha);
            SetTextAlpha(overlay.Ending, textAlpha);
        }

        private static void SetTextAlpha(TMP_Text text, float alpha)
        {
            Color color = text.color;
            color.a = Mathf.Clamp01(alpha);
            text.color = color;
        }

        private Rect FormRectInOverlay(bool login, RectTransform overlay)
        {
            float bottom = login ? 697.6f : 676.4f;
            return DesignRectInOverlay(326.5f, 125.2f, 847f, bottom - 125.2f, overlay);
        }

        private Rect DesignRectInOverlay(float x, float y, float width, float height, RectTransform overlay)
        {
            Vector3 lowerWorld = frame.TransformPoint(new Vector3(
                (x / DesignWidth - .5f) * frame.rect.width,
                (.5f - (y + height) / DesignHeight) * frame.rect.height));
            Vector3 upperWorld = frame.TransformPoint(new Vector3(
                ((x + width) / DesignWidth - .5f) * frame.rect.width,
                (.5f - y / DesignHeight) * frame.rect.height));
            Vector3 lower = overlay.InverseTransformPoint(lowerWorld);
            Vector3 upper = overlay.InverseTransformPoint(upperWorld);
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        private static Rect RectInOverlay(RectTransform source, RectTransform overlay)
        {
            var corners = new Vector3[4];
            source.GetWorldCorners(corners);
            Vector3 lower = overlay.InverseTransformPoint(corners[0]);
            Vector3 upper = overlay.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        private static Rect LerpRect(Rect from, Rect to, float t)
        {
            return new Rect(Vector2.Lerp(from.position, to.position, t),
                Vector2.Lerp(from.size, to.size, t));
        }

        internal void SetLanguageLogoHandoff(bool hidden)
        {
            continuousLanguageLogo = true;
            if (wordmarkHandoffGroup == null)
                wordmarkHandoffGroup = wordmarkStage.gameObject.AddComponent<CanvasGroup>();
            wordmarkHandoffGroup.alpha = hidden ? 0f : 1f;
            wordmarkHandoffGroup.interactable = false;
            wordmarkHandoffGroup.blocksRaycasts = false;
            if(hidden)
                holdCompactLogo=true;
            else if(!formTransition)
            {
                holdCompactLogo=false;
                wordmarkStarted=Time.unscaledTime;
            }
        }

        private void UpdateWordmark(float elapsed)
        {
            if(rasterLogoAvailable)
            {
                HideLegacyWordmark();
                UpdateRasterWordmark();
                return;
            }
            elapsed=Mathf.Max(0f,Time.unscaledTime-wordmarkStarted);
            if (holdCompactLogo)
            {
                compactWordmark.color = new Color(1f, 1f, 1f, DLWEntryCosmosV26.BrandingVisibility);
                fullWordmark.color = Color.clear;
                foreach (var glyph in dlsGlyphArt) glyph.color = Color.clear;
                wordmarkSheenMask.gameObject.SetActive(false);
                return;
            }
            float intro = continuousLanguageLogo ? 1f : Ease((elapsed - .18f) / .75f);
            float cycle = Mathf.Repeat(elapsed, 22f);
            bool sequence = cycle >= 3.2f && cycle < 9.8f;
            float local = cycle;
            if (cycle >= 8.4f) local = 6.8f - (cycle - 8.4f) / 1.4f * 3.6f;
            float dynasty = sequence ? Ease((local - 3.2f) / 1.2f) : 0f;
            float legacy = sequence ? Ease((local - 4.4f) / 1.2f) : 0f;
            float symbiosis = sequence ? Ease((local - 5.6f) / 1.2f) : 0f;
            float handoff = sequence ? Ease((local - 3.2f) / .18f) : 0f;
            float collapse = 0f;
            bool shining = cycle >= 6.85f && cycle < 8.3f;
            wordmarkSheenMask.gameObject.SetActive(shining);
            if (shining)
            {
                float center = Mathf.Lerp(70f, 1175f, (cycle - 6.85f) / 1.45f);
                for (int i = 0; i < 3; i++)
                {
                    float width = 100f - i * 30f;
                    Region(sheenBands[i], center - width * .5f, 60f, width, 95f);
                    sheenImages[i].color = new Color(1f, .94f, .78f, .035f + i * .035f);
                }
            }
            float revealX = Mathf.Lerp(75f, 425f, dynasty);
            revealX = Mathf.Lerp(revealX, 720f, legacy);
            revealX = Mathf.Lerp(revealX, 1160f, symbiosis);
            compactWordmark.color = new Color(1f, 1f, 1f, intro * (1f - handoff));
            fullWordmark.color = new Color(1f, 1f, 1f, intro * handoff);
            fullWordmarkMask.anchorMin = new Vector2(60f / DesignWidth, 0f);
            fullWordmarkMask.anchorMax = new Vector2(revealX / DesignWidth, 1f);
            fullWordmarkMask.offsetMin = fullWordmarkMask.offsetMax = Vector2.zero;
            // The mask clips a fixed full-size source; it never refits the wordmark.
            RectTransform fullArt = fullWordmark.rectTransform;
            fullArt.anchorMin = fullArt.anchorMax = fullArt.pivot = new Vector2(.5f, .5f);
            fullArt.sizeDelta = wordmarkStage.rect.size;
            float maskCenter = (fullWordmarkMask.anchorMin.x + fullWordmarkMask.anchorMax.x) * .5f;
            fullArt.anchoredPosition = new Vector2((.5f - maskCenter) * wordmarkStage.rect.width, 0f);

            float expandedL = Mathf.Lerp(127f, 437f, dynasty);
            float expandedS = Mathf.Lerp(Mathf.Lerp(179f, 489f, dynasty), 765f, legacy);
            float[] glyphX =
            {
                75f,
                Mathf.Lerp(expandedL, 127f, collapse),
                Mathf.Lerp(expandedS, 179f, collapse)
            };
            for (int i = 0; i < dlsGlyphs.Length; i++)
            {
                Region(dlsGlyphs[i], glyphX[i] - 10f, 62f, 68f, 86f);
                // Hand the moving initial to the revealed wordmark. Keeping
                // both opaque doubles its dark edge and shadow during travel.
                float glyphHandoff = Ease((revealX - glyphX[i] + 10f) / 68f);
                dlsGlyphArt[i].color = new Color(1f, 1f, 1f,
                    intro * handoff * (1f - glyphHandoff));
            }
        }

        private void UpdateRasterWordmark()
        {
            if(rasterLogoGroup!=null)rasterLogoGroup.alpha=DLWEntryCosmosV26.BrandingVisibility;
            float elapsed=Mathf.Max(0f,Time.unscaledTime-wordmarkStarted);
            float cycle=Mathf.Repeat(elapsed,24f);
            const float reverseAt=9.9f;
            float local=cycle<=reverseAt?cycle-2.5f:3.74f-(cycle-reverseAt)/1.5f;
            if(holdCompactLogo)local=-.01f;
            ApplyRasterLogoPose(local);
            if(rasterLogoGlint!=null)
            {
                float sweep=(cycle-6.7f)/2.8f;
                bool shining=!holdCompactLogo&&sweep>=0f&&sweep<=1f;
                rasterLogoGlint.SetFloat(TitleSweepId,Mathf.Lerp(-.18f,1.18f,Mathf.Clamp01(sweep)));
                rasterLogoGlint.SetFloat(TitleStrengthId,shining?.30f:0f);
            }
        }

        private void ApplyRasterLogoPose(float local)
        {
            const float originX=65f;
            const float destinationWidth=172f;
            const float compactSourceWidth=167.746325f;
            const float sourceHeight=81.744402f;
            float map=destinationWidth/compactSourceWidth;
            float logoHeight=sourceHeight*map;
            float originY=62f+(86f-logoHeight)*.5f;
            bool expanded=local>0f;
            rasterLogoCompact.gameObject.SetActive(!expanded);
            rasterLogoClip.gameObject.SetActive(expanded);
            rasterLogoL.gameObject.SetActive(expanded);
            rasterLogoS.gameObject.SetActive(expanded);
            Region(rasterLogoCompact.rectTransform,originX,originY,destinationWidth,logoHeight);
            if(!expanded)return;
            float dynasty=Ease(local/1.2f);
            float legacy=Ease((local-1.2f)/1.2f);
            float symbiosis=Ease((local-2.54f)/1.2f);
            float l=Mathf.Lerp(57.050781f,417.237052f,dynasty);
            float s=Mathf.Lerp(Mathf.Lerp(103.883511f,464.069783f,dynasty),797.007920f,legacy);
            s=Mathf.Lerp(s,1180.184805f,symbiosis);
            float width=Mathf.Lerp(58.753789f,417.237052f,dynasty);
            // The travelling S is the direct reveal edge in both directions.
            if(local>=1.2f)width=s;
            width+=52.793260f*Ease((symbiosis-.96f)/.04f);
            Region(rasterLogoClip,originX,originY,width*map,logoHeight);
            // Region scales the mask and initials with the design stage.
            // The clipped source must use that same scale, not fixed pixels.
            rasterLogoFull.rectTransform.sizeDelta=new Vector2(
                1244.047619f*map*rasterLogoRoot.rect.width/DesignWidth,
                logoHeight*rasterLogoRoot.rect.height/DesignHeight);
            rasterLogoFull.rectTransform.anchoredPosition=Vector2.zero;
            Region(rasterLogoL.rectTransform,originX+l*map,originY,48.535739f*map,logoHeight);
            Region(rasterLogoS.rectTransform,originX+s*map,originY,52.793260f*map,logoHeight);
            bool lAligned=Mathf.Abs(l-417.237052f)<=.1f;
            bool sAligned=Mathf.Abs(s-1180.184805f)<=.1f;
            bool lReplacementComplete=width>=417.237052f+48.535739f-.01f;
            bool sReplacementComplete=width>=1180.184805f+52.793260f-.01f;
            rasterLogoL.color=Color.white; rasterLogoS.color=Color.white;
            rasterLogoL.enabled=!(lAligned&&lReplacementComplete);
            rasterLogoS.enabled=!(sAligned&&sReplacementComplete);
        }

        private void UpdatePhrase(float elapsed)
        {
            int language = AppSettings.I != null ? (int)AppSettings.I.Language : 2;
            language = Mathf.Clamp(language, 0, 3);
            subtitles[0].text = LoginDescriptions[language]; subtitles[1].text = RegistrationDescriptions[language];
            phraseLead.text = PhraseLead[language]; phrase.text = PhraseEnding[language];
            phraseLead.maxVisibleCharacters = Mathf.FloorToInt(PhraseLead[language].Length * Mathf.Clamp01((elapsed - .1f) / .6f));
            phrase.maxVisibleCharacters = Mathf.FloorToInt(PhraseEnding[language].Length * Mathf.Clamp01((elapsed - .8f) / .65f));
            float phase = elapsed >= 1.5f && elapsed <= 2.7f ? (elapsed - 1.5f) / 1.2f : -1f;
            ApplyPhraseSheen(phraseLead, phase, new Color(.75f,.80f,.79f));
            ApplyPhraseSheen(phrase, phase, new Color(.89f,.77f,.56f));
        }

        private void ApplyPhraseSheen(TMP_Text target, float phase, Color baseColor)
        {
            target.ForceMeshUpdate();
            TMP_TextInfo info = target.textInfo;
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible) continue;
                min = Mathf.Min(min, character.bottomLeft.x); max = Mathf.Max(max, character.topRight.x);
            }
            if (min == float.MaxValue) return;
            float width = Mathf.Max(12f, 42f * frame.rect.width / DesignWidth);
            float sweep = Mathf.Lerp(min - width * 2f, max + width * 2f, Mathf.Clamp01(phase));
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo character = info.characterInfo[i];
                if (!character.isVisible) continue;
                TMP_MeshInfo mesh = info.meshInfo[character.materialReferenceIndex];
                for (int vertex = 0; vertex < 4; vertex++)
                {
                    float distance = (mesh.vertices[character.vertexIndex + vertex].x - sweep) / width;
                    float amount = phase < 0f ? 0f : .3f * Mathf.Exp(-distance * distance);
                    mesh.colors32[character.vertexIndex + vertex] = Color.Lerp(baseColor, new Color(1f,.95f,.82f), amount);
                }
            }
            target.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }

        private void SetScreenRect(RectTransform target, Rect screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen.min, camera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen.max, camera, out Vector2 max);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
            target.localPosition = (min + max) * .5f;
            target.sizeDelta = max - min;
        }

        private DLWVectorStationGraphic Graphic(Transform parent, string name, Sprite sprite, bool preserveAspect)
        {
            RectTransform rect = MakeRect(parent, name);
            Stretch(rect);
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite;
            graphic.material = vectorMaterial;
            graphic.preserveAspect = preserveAspect;
            graphic.raycastTarget = false;
            return graphic;
        }

        private static TMP_Text Label(Transform parent, string name, string value)
        {
            var label = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value;
            label.color = new Color(.82f, .88f, .90f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.margin = Vector4.zero;
            LocalizedTextStyle.Apply(label);
            return label;
        }

        private static void Style(TMP_Text label, float size)
        {
            if (authFont == null)
            {
                Font source = global::DownloadedResources.Load<Font>(FirstPageFolder + "FirstPageSans");
                if (source != null)
                {
                    authFont = TMP_FontAsset.CreateFontAsset(source);
                    authFont.name = "Auth Choice Liberation Sans Runtime";
                    authFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    LocalizedTextStyle.EnsureRuntimeFallbacks(authFont);
                }
            }
            if (authFont != null)
            {
                label.font = authFont;
                label.fontSharedMaterial = authFont.material;
            }
            label.enableAutoSizing = false;
            label.enableVertexGradient = false;
            label.fontStyle = FontStyles.Normal;
            label.fontSize = Mathf.Max(8f, size);
            label.overflowMode = TextOverflowModes.Overflow;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = new Color(.88f, .91f, .91f, label.alpha);
        }

        private static float Ease(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static RectTransform MakeRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Region(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(x / DesignWidth, 1f - (y + height) / DesignHeight);
            rect.anchorMax = new Vector2((x + width) / DesignWidth, 1f - y / DesignHeight);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}

