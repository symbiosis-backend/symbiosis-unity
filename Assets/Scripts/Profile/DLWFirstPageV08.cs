using System.Collections;
using System.Collections.Generic;
using MahjongGame.Cosmic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame
{
    // Presentation adapter only: ProfileSetupUI retains every language/auth callback.
    internal sealed class DLWFirstPageV08 : MonoBehaviour
    {
        private const string Folder = "DynastyLegacy/FirstPageV08/";
        private const string ModernGlyphFolder = "DynastyLegacy/FirstPageWideGlyphV01/";
        private static readonly string[] Names = { "Russian", "English", "Turkish", "German" };
        private static readonly string[] Codes = { "RU", "EN", "TR", "DE" };
        private static readonly string[] Captions = { "Русский", "English", "Türkçe", "Deutsch" };
        private static readonly string[] Phrases = {
            "Твоя история начинается среди звёзд.", "Your story begins among the stars.",
            "Hikâyen yıldızların arasında başlıyor.", "Deine Geschichte beginnt zwischen den Sternen." };
        private static readonly string[] GlyphNames = { "a", "b", "c", "d", "e", "g", "i", "l", "m", "n", "o", "s", "t", "y", "colon" };
        private readonly Button[] buttons = new Button[4];
        private readonly RectTransform[] visuals = new RectTransform[4];
        private readonly DLWVectorStationGraphic[] cards = new DLWVectorStationGraphic[4];
        private readonly TMP_Text[] codes = new TMP_Text[4], captions = new TMP_Text[4];
        private readonly bool[] pressed = new bool[4];
        private readonly List<LogoGlyph> logo = new List<LogoGlyph>();
        private RectTransform page, frame, cover, background;
        private RectTransform cosmosFar, cosmosNear, rotor, stationTilt, stationScale, plaque;
        private TMP_Text phrase;
        private DLWFirstPageIndicators indicators;
        private Material vectorMaterial;
        private bool ready, logoComplete, keyboardFocus, manualTitle, wasShining;
        private bool modernGlyphsAvailable;
        private int focus = -1, previousPhrase = -1;
        private float started, cycle;
        private bool motionEnabled = true;
        private bool expanding;
        private bool demoStopped;
        private int lastFocus;
        private GameObject legacyTablet;
        private bool legacyTabletWasActive;
        private static TMP_FontAsset firstPageFont;
        private RectTransform wideLogoRoot, wideLogoClip;
        private Image wideLogoCompact, wideLogoFull, wideLogoL, wideLogoS;
        private CanvasGroup wideLogoGroup;
        private Material wideLogoGlint;
        private bool wideLogoAvailable, wideLogoHoldCompact;
        private float wideLogoStarted, wideLogoLocal;
        private static readonly int TitleSweepId = Shader.PropertyToID("_Sweep");
        private static readonly int TitleStrengthId = Shader.PropertyToID("_Strength");

        private sealed class LogoGlyph
        {
            internal RectTransform Rect;
            internal Graphic Art;
            internal Sprite Sprite;
            internal bool Raster;
            internal float X, Y, Scale;
        }

        internal static bool TryInstall(RectTransform page)
        {
            if (!Application.isPlaying || page == null) return false;
            if (page.GetComponent<DLWFirstPageV08>() != null) return true;
            var sprites = new Dictionary<string, Sprite>();
            foreach (string key in new[] { "backdrop", "v22-space", "v22-far", "v22-near", "v22-rotor", "v22-fixed", "v22-overlay", "v25-fullscreen-shading", "v22-plaque", "card-ru", "card-en", "card-tr", "card-de" })
                if (!Load(key, sprites))
                {
                    Debug.LogWarning("[DLWEntry] FirstPageV08 not installed: missing or invalid sprite " + Folder + key);
                    return false;
                }
            foreach (string key in GlyphNames) if (!Load("glyph_" + key, sprites))
            {
                Debug.LogWarning("[DLWEntry] FirstPageV08 not installed: missing or invalid sprite " + Folder + "glyph_" + key);
                return false;
            }
            var material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (material == null)
            {
                Debug.LogWarning("[DLWEntry] FirstPageV08 not installed: missing material DynastyLegacy/Materials/dlw_station_vector_ui");
                return false;
            }
            var found = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                Transform target = page.Find(Names[i]);
                found[i] = target != null ? target.GetComponent<Button>() : null;
                if (found[i] == null)
                {
                    Debug.LogWarning("[DLWEntry] FirstPageV08 not installed: missing language button " + Names[i]);
                    return false;
                }
            }
            var view = page.gameObject.AddComponent<DLWFirstPageV08>();
            view.Initialize(page, found, sprites, material);
            Debug.Log("[DLWEntry] FirstPageV08 installed.");
            return true;
        }

        private static bool Load(string key, Dictionary<string, Sprite> into)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(Folder + key);
            if (sprite == null || sprite.vertices.Length == 0 || sprite.vertices.Length >= 65000) return false;
            into[key] = sprite; return true;
        }

        private void Initialize(RectTransform owner, Button[] original, Dictionary<string, Sprite> sprites, Material material)
        {
            page = owner; vectorMaterial = material;
            // Own this page's draw order; the legacy tablet is a sibling of the
            // profile window and must not remain over the new full-screen page.
            Canvas parentCanvas = page.GetComponentInParent<Canvas>();
            Canvas pageCanvas = page.GetComponent<Canvas>();
            if (pageCanvas == null) pageCanvas = page.gameObject.AddComponent<Canvas>();
            pageCanvas.overrideSorting = true;
            pageCanvas.sortingOrder = parentCanvas != null ? parentCanvas.sortingOrder + 20 : 32020;
            if (page.GetComponent<GraphicRaycaster>() == null) page.gameObject.AddComponent<GraphicRaycaster>();
            Transform tablet = page.parent != null && page.parent.parent != null ? page.parent.parent.Find("TabletBackdrop") : null;
            if (tablet != null) { legacyTablet = tablet.gameObject; legacyTabletWasActive = legacyTablet.activeSelf; legacyTablet.SetActive(false); }
            // Retain original Button objects as DIRECT page children: the existing
            // BackToLanguage route finds them by name and animates their transforms.
            foreach (Transform child in page)
                if (child.GetComponent<Button>() == null) child.gameObject.SetActive(false);
            Image oldSurface = page.GetComponent<Image>();
            if (oldSurface != null) { oldSurface.color = Color.clear; oldSurface.raycastTarget = false; }
            cover = MakeRect(page, "FirstPageOpaqueCover");
            var coverImage = cover.gameObject.AddComponent<Image>();
            coverImage.color = new Color(.024f, .047f, .067f, 1); coverImage.raycastTarget = true;
            cover.SetAsFirstSibling();
            background = DLWEntryCosmosV26.Attach(page, vectorMaterial).Root;
            frame = MakeRect(page, "FirstPageVectorV08");
            Sprite unframed = global::DownloadedResources.Load<Sprite>(Folder + "v27-language-unframed");
            Graphic(frame, "OverlayV22", unframed != null ? unframed : sprites["v22-overlay"]);
            plaque = Graphic(frame, "PhrasePlaqueV22", sprites["v22-plaque"]).rectTransform;
            for (int i = 0; i < 4; i++)
            {
                buttons[i] = original[i];
                foreach (Transform child in buttons[i].transform) child.gameObject.SetActive(false);
                foreach (Outline outline in buttons[i].GetComponents<Outline>()) outline.enabled = false;
                var legacy = buttons[i].GetComponent<DLWLegacyImageStyle>(); if (legacy != null) legacy.enabled = false;
                var aspect = buttons[i].GetComponent<AspectRatioFitter>(); if (aspect != null) aspect.enabled = false;
                buttons[i].transition = Selectable.Transition.None;
                if (buttons[i].image != null)
                {
                    buttons[i].image.color = Color.clear; buttons[i].image.overrideSprite = null;
                    buttons[i].image.sprite = null; buttons[i].image.raycastTarget = true;
                }
                visuals[i] = MakeRect(buttons[i].transform, "FirstPageCardVisual"); Stretch(visuals[i]);
                cards[i] = Graphic(visuals[i], "VectorCard", sprites["card-" + Codes[i].ToLowerInvariant()]);
                // Full-viewport vector inside the small original button: inverse
                // placement preserves source coords without stretching the card art.
                RectTransform art = cards[i].rectTransform;
                float x = 64 + 292 * i;
                art.anchorMin = new Vector2(-x / 276f, -96f / 174f);
                art.anchorMax = new Vector2((1280 - x) / 276f, 624f / 174f);
                art.offsetMin = art.offsetMax = Vector2.zero;
                codes[i] = Label(visuals[i], "LanguageCode", Codes[i]);
                CardRegion(codes[i].rectTransform, 18, 22, 48, 42);
                codes[i].alignment = TextAlignmentOptions.Center;
                captions[i] = Label(visuals[i], "LanguageCaption", Captions[i]);
                CardRegion(captions[i].rectTransform, 21, 83, 226, 50);
                captions[i].alignment = TextAlignmentOptions.MidlineLeft;
                var input = buttons[i].gameObject.AddComponent<DLWFirstPageInput>(); input.Owner = this; input.Index = i;
                buttons[i].transform.SetAsLastSibling();
            }
            modernGlyphsAvailable = true;
            foreach(string key in GlyphNames)
                if(global::DownloadedResources.Load<Sprite>(ModernGlyphFolder+"glyph_"+key)==null){modernGlyphsAvailable=false;break;}
            if(modernGlyphsAvailable)
            {
                float titleX=AddWord("DYNASTY",64,72,1,6,sprites);
                AddGlyph(":",titleX+2f,72,1,sprites);
                // Preserve the two-line composition while using the authored V05 advances.
                AddWord("LEGACY",titleX+GlyphWidth(':')+30f,72,1,6,sprites);
            }
            else
            {
                AddWord("DYNASTY",64,72,1,6,sprites);
                AddGlyph(":",401,72,1,sprites);
                AddWord("LEGACY",426,72,1,6,sprites);
            }
            AddWord("SYMBIOSIS", 68, 151, .46f, 12, sprites);
            // Language selection keeps its original two-line presentation.
            // The horizontal WideLogo cycle belongs to the following auth/menu
            // screens; the existing glyph bridge handles this page's reverse.
            wideLogoAvailable = false;
            phrase = Label(frame, "LanguagePhrase", "");
            Region(phrase.rectTransform, 184, 310, 912, 49);
            phrase.alignment = TextAlignmentOptions.Center;
            indicators = MakeRect(page, "LanguageIndicatorsV23").gameObject.AddComponent<DLWFirstPageIndicators>();
            Stretch(indicators.rectTransform); indicators.raycastTarget = false;
            ready = true; started = Time.unscaledTime; cycle = 0;
            LayoutFrame(); UpdatePresentation(0);
        }

        private float GlyphWidth(char c)
        {
            if(!modernGlyphsAvailable)return c=='I'?28:c=='M'||c=='T'||c=='Y'?44:40;
            return c switch
            {
                'D'=>58.56f, 'Y'=>60.44f, 'N'=>55.72f, 'A'=>62.33f, 'S'=>54.78f,
                'T'=>55.72f, ':'=>16.06f, 'L'=>50.06f, 'E'=>51f, 'G'=>56.67f,
                'C'=>53.83f, 'M'=>64.22f, 'B'=>56.67f, 'I'=>31.17f, 'O'=>56.67f,
                _=>50f
            };
        }
        private float AddWord(string text, float x, float y, float scale, float gap, Dictionary<string, Sprite> sprites)
        {
            foreach (char ch in text) { AddGlyph(ch.ToString(), x, y, scale, sprites); x += GlyphWidth(ch) * scale + gap; }
            return x;
        }
        private void AddGlyph(string ch, float x, float y, float scale, Dictionary<string, Sprite> sprites)
        {
            string key = ch == ":" ? "colon" : ch.ToLowerInvariant();
            Sprite sprite=modernGlyphsAvailable?global::DownloadedResources.Load<Sprite>(ModernGlyphFolder+"glyph_"+key):sprites["glyph_"+key];
            Graphic graphic=modernGlyphsAvailable
                ?Raster(frame,"Wordmark_"+logo.Count+"_"+key,sprite)
                :Graphic(frame,"Wordmark_"+logo.Count+"_"+key,sprite);
            logo.Add(new LogoGlyph { Rect = graphic.rectTransform, Art = graphic, Sprite=sprite,
                Raster=modernGlyphsAvailable, X = x, Y = y, Scale = scale });
        }

        private Graphic CopyLogoGlyph(Transform parent,string name,LogoGlyph glyph)
        { return glyph.Raster?Raster(parent,name,glyph.Sprite):Graphic(parent,name,glyph.Sprite); }

        private void BuildWideLogo()
        {
            Sprite compact = global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/dls-compact");
            Sprite full = global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-full");
            Sprite letterL = global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-l");
            Sprite letterS = global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-s");
            if (compact == null || full == null || letterL == null || letterS == null) return;
            CreateWideLogoVisual(frame, "LanguageDLSWideLogo", compact, full, letterL, letterS,
                out wideLogoRoot, out wideLogoCompact, out wideLogoClip, out wideLogoFull,
                out wideLogoL, out wideLogoS, true);
            wideLogoGroup = wideLogoRoot.gameObject.AddComponent<CanvasGroup>();
            wideLogoGroup.interactable = false;
            wideLogoGroup.blocksRaycasts = false;
            Shader shader = global::DownloadedResources.Load<Shader>("DynastyLegacy/UI/MainMenuTitleGlint");
            if (shader != null && shader.isSupported)
            {
                wideLogoGlint = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                wideLogoFull.material = wideLogoGlint;
                wideLogoGlint.SetFloat(TitleStrengthId, 0f);
            }
            wideLogoAvailable = true;
            wideLogoStarted = Time.unscaledTime;
            for (int i = 0; i < logo.Count; i++) logo[i].Art.color = Color.clear;
            ApplyWideLogoPose(-.01f, wideLogoCompact, wideLogoClip, wideLogoFull, wideLogoL, wideLogoS);
        }

        internal static void CreateWideLogoVisual(Transform parent, string name, Sprite compactSprite,
            Sprite fullSprite, Sprite letterL, Sprite letterS, out RectTransform root,
            out Image compact, out RectTransform clip, out Image full, out Image movingL, out Image movingS,
            bool fitInParent)
        {
            root = MakeRect(parent, name);
            Stretch(root);
            if (fitInParent)
            {
                AspectRatioFitter fitter = root.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 1280f / 720f;
            }
            compact = Raster(root, "Compact", compactSprite);
            clip = MakeRect(root, "Reveal");
            clip.gameObject.AddComponent<RectMask2D>();
            full = Raster(clip, "FullTitle", fullSprite);
            // Match the main-menu title: its authored rectangle is already
            // proportional. Aspect fitting here can inset the rendered text
            // independently of the mask and the travelling initials.
            full.preserveAspect = false;
            full.rectTransform.anchorMin = full.rectTransform.anchorMax = full.rectTransform.pivot = new Vector2(0f, 1f);
            full.rectTransform.anchoredPosition = Vector2.zero;
            full.rectTransform.sizeDelta = Vector2.zero;
            movingL = Raster(root, "MovingL", letterL);
            movingS = Raster(root, "MovingS", letterS);
        }

        private static Image Raster(Transform parent, string name, Sprite sprite)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image))
                .GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        internal static void ApplyWideLogoPose(float local, Image compact, RectTransform clip,
            Image full, Image movingL, Image movingS)
        {
            const float map = 1280f / 1500f;
            const float logoHeight = 81.744402f * map;
            bool expanded = local > 0f;
            compact.gameObject.SetActive(!expanded);
            clip.gameObject.SetActive(expanded);
            movingL.gameObject.SetActive(expanded);
            movingS.gameObject.SetActive(expanded);
            Region(compact.rectTransform, 64f, 48f, 167.746325f * map, logoHeight);
            if (!expanded) return;
            RectTransform root = clip.parent as RectTransform;
            if (root != null)
                full.rectTransform.sizeDelta = new Vector2(
                    root.rect.width * (1244.047619f * map / 1280f),
                    root.rect.height * (logoHeight / 720f));
            float dynasty = Ease(local / 1.2f);
            float legacy = Ease((local - 1.2f) / 1.2f);
            float symbiosis = Ease((local - 2.54f) / 1.2f);
            float l = Mathf.Lerp(57.050781f, 417.237052f, dynasty);
            float s = Mathf.Lerp(Mathf.Lerp(103.883511f, 464.069783f, dynasty), 797.007920f, legacy);
            s = Mathf.Lerp(s, 1180.184805f, symbiosis);
            float width = Mathf.Lerp(58.753789f, 417.237052f, dynasty);
            // S is the reveal edge, including the first frame of LEGACY and
            // the reverse journey. A second eased edge leaves a visible gap.
            if (local >= 1.2f) width = s;
            width += 52.793260f * Ease((symbiosis - .96f) / .04f);
            Region(clip, 64f, 48f, width * map, logoHeight);
            Region(movingL.rectTransform, 64f + l * map, 48f, 48.535739f * map, logoHeight);
            Region(movingS.rectTransform, 64f + s * map, 48f, 52.793260f * map, logoHeight);
            bool lAligned = Mathf.Abs(l - 417.237052f) <= .1f;
            bool sAligned = Mathf.Abs(s - 1180.184805f) <= .1f;
            bool lReplacementComplete = width >= 417.237052f + 48.535739f - .01f;
            bool sReplacementComplete = width >= 1180.184805f + 52.793260f - .01f;
            movingL.color = Color.white;
            movingS.color = Color.white;
            movingL.enabled = !(lAligned && lReplacementComplete);
            movingS.enabled = !(sAligned && sReplacementComplete);
        }

        private void OnEnable()
        {
            if (!ready) return;
            focus = -1; keyboardFocus = false; logoComplete = false; manualTitle = false;
            started = Time.unscaledTime; cycle = 0; previousPhrase = -1;
            wideLogoStarted = Time.unscaledTime;
            wideLogoHoldCompact = false;
            if (wideLogoGroup != null) wideLogoGroup.alpha = 1f;
            for (int i = 0; i < 4; i++) pressed[i] = false;
            if (legacyTablet != null) legacyTablet.SetActive(false);
        }
        private void OnDisable()
        {
            if (legacyTablet != null) legacyTablet.SetActive(legacyTabletWasActive);
            expanding = false;
        }
        private void OnDestroy()
        {
            if (wideLogoGlint != null) Destroy(wideLogoGlint);
        }
        private void LateUpdate()
        {
            if (!ready) return;
            if (expanding) return;
            LayoutFrame();
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            if (group != null && !group.interactable) { indicators.SetState(-1, -1); return; }
            if (focus < 0 && Time.unscaledTime - started >= 3 && motionEnabled) cycle += Time.unscaledDeltaTime;
            UpdatePresentation(Time.unscaledTime - started);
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
            SetScreenRect(cover, new Rect(0, 0, Screen.width, Screen.height), camera);
            // Fill the actual landscape safe area, including 19.5:9 / 20:9.
            // The former 16:9 constraint produced visible side columns on phones.
            SetScreenRect(background, new Rect(0, 0, Screen.width, Screen.height), camera);
            SetScreenRect(frame, LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea), camera);
            SetScreenRect(indicators.rectTransform, LandscapeUiFrame.SymmetricSafeArea(Screen.safeArea), camera);
            indicators.transform.SetAsLastSibling();
            float scale = Mathf.Min(frame.rect.width / 1280f, frame.rect.height / 720f);
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            bool transitioning = group != null && !group.interactable;
            for (int i = 0; i < 4; i++)
            {
                if (!transitioning)
                {
                    RectTransform rect = (RectTransform)buttons[i].transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                    Vector3 center = new Vector3((64 + i * 292 + 138) / 1280f * frame.rect.width - frame.rect.width * .5f,
                        frame.rect.height * .5f - 537f / 720f * frame.rect.height);
                    rect.localPosition = page.InverseTransformPoint(frame.TransformPoint(center));
                    rect.sizeDelta = new Vector2(276f / 1280f * frame.rect.width, 174f / 720f * frame.rect.height);
                }
                Style(codes[i], 19 * scale); Style(captions[i], 31 * scale);
                cards[i].color = pressed[i] ? new Color(.8f, .8f, .8f) : Color.white;
                visuals[i].anchoredPosition = pressed[i] ? Vector2.down * 1.5f * scale : Vector2.zero;
                if (buttons[i].image != null) buttons[i].image.color = Color.clear;
            }
            Style(phrase, 28 * scale);
            if (legacyTablet != null && legacyTablet.activeSelf) legacyTablet.SetActive(false);
        }
        private void SetScreenRect(RectTransform target, Rect screen, Camera camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen.min, camera, out Vector2 min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(page, screen.max, camera, out Vector2 max);
            target.anchorMin = target.anchorMax = target.pivot = new Vector2(.5f, .5f);
            target.localPosition = (min + max) * .5f; target.sizeDelta = max - min;
        }

        private void UpdatePresentation(float elapsed)
        {
            UpdateLogo(manualTitle || !motionEnabled ? 4 : elapsed);
            bool manual = focus >= 0 || demoStopped;
            int index = manual ? (focus >= 0 ? focus : lastFocus) : Mathf.FloorToInt(cycle / 3f) % 4;
            bool show = manual || elapsed >= 3 || !motionEnabled;
            if (!show) { phrase.text = ""; indicators.SetState(-1, -1); return; }
            if (index != previousPhrase) { phrase.text = Phrases[index]; previousPhrase = index; wasShining = false; }
            float unit = Mathf.Min(frame.rect.width/1280f,frame.rect.height/720f);
            float plaqueWidth = Mathf.Max(520, phrase.GetPreferredValues(Phrases[index]).x / Mathf.Max(.001f,unit) + 80);
            plaqueWidth = Mathf.Min(1200,plaqueWidth);
            // Full-viewport plaque art scales around its authored centre; reserve the complete phrase width while typing.
            plaque.localScale = new Vector3(plaqueWidth/581f,1,1);
            Region(phrase.rectTransform,640-plaqueWidth*.5f+28,310,plaqueWidth-56,49);
            float slot = cycle % 3;
            float progress = manual || !motionEnabled ? 1 : Mathf.Clamp01((slot - .16f) / 1.4f);
            phrase.maxVisibleCharacters = progress >= 1 ? int.MaxValue : Mathf.FloorToInt(Phrases[index].Length * progress);
            float alpha = manual || !motionEnabled ? 1 : Ease(slot / .12f) * (1 - Ease((slot - 2.9f) / .1f));
            phrase.color = new Color(.886f, .851f, .788f, alpha);
            indicators.SetState(alpha > .01f ? index : -1, index, alpha);
            bool shine = !manual && motionEnabled && slot >= 1.67f && slot <= 2.62f;
            if (shine || wasShining) ApplyShine(shine ? (slot - 1.67f) / .95f : -1);
            wasShining = shine;
        }
        private void ApplyShine(float phase)
        {
            phrase.ForceMeshUpdate(); TMP_TextInfo info = phrase.textInfo;
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < info.characterCount; i++) if (info.characterInfo[i].isVisible)
            { min = Mathf.Min(min, info.characterInfo[i].bottomLeft.x); max = Mathf.Max(max, info.characterInfo[i].topRight.x); }
            if (min == float.MaxValue) return;
            float width = 29 * frame.rect.width / 1280f;
            float sweep = Mathf.Lerp(min - width * 2, max + width * 2, Mathf.Clamp01(phase));
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i]; if (!ch.isVisible) continue;
                var mesh = info.meshInfo[ch.materialReferenceIndex];
                for (int v = 0; v < 4; v++)
                {
                    float distance = (mesh.vertices[ch.vertexIndex + v].x - sweep) / Mathf.Max(.01f, width);
                    float amount = phase < 0 ? 0 : .65f * Mathf.Exp(-distance * distance);
                    mesh.colors32[ch.vertexIndex + v] = Color.Lerp(phrase.color, new Color(1, .94f, .80f, phrase.color.a), amount);
                }
            }
            phrase.UpdateVertexData(TMP_VertexDataUpdateFlags.Colors32);
        }
        private void UpdateLogo(float elapsed)
        {
            if (wideLogoAvailable)
            {
                UpdateWideLogo(elapsed);
                for (int i = 0; i < logo.Count; i++) logo[i].Art.color = Color.clear;
                return;
            }
            if (logoComplete) return;
            for (int i = 0; i < logo.Count; i++)
            {
                LogoGlyph g = logo[i]; float x = g.X, y = g.Y, scale = g.Scale, alpha;
                if (i == 0 || i == 8 || i == 14)
                {
                    int initial = i == 0 ? 0 : i == 8 ? 1 : 2;
                    float startX = 64 + initial * 60;
                    float horizontal = i == 0 ? 1 : Ease((elapsed - 1.3f) / .7f);
                    float vertical = i == 14 ? Ease((elapsed - .95f) / .35f) : horizontal;
                    x = Mathf.Lerp(startX, x, horizontal); y = Mathf.Lerp(72, y, vertical); scale = Mathf.Lerp(1, scale, vertical);
                    alpha = Ease((elapsed - .1f - initial * .08f) / .25f);
                }
                else alpha = Ease((elapsed - (i < 14 ? 2 + i * .018f : 2.1f + (i - 14) * .035f)) / .28f);
                // Typography keeps uniform proportions on wider phones; only
                // the background/layout grid adapts to the available width.
                float unit = Mathf.Min(frame.rect.width / 1280f, frame.rect.height / 720f);
                float gx = 64f / 1280f * frame.rect.width + (x - 64 - 10 * scale) * unit;
                float gy = (y - 10 * scale) / 720f * frame.rect.height;
                Region(g.Rect, gx / frame.rect.width * 1280f, gy / frame.rect.height * 720f,
                    68 * scale * unit / frame.rect.width * 1280f, 86 * scale * unit / frame.rect.height * 720f);
                g.Art.color = new Color(1, 1, 1, alpha);
            }
            logoComplete = elapsed >= 2.8f;
        }

        private void UpdateWideLogo(float elapsed)
        {
            float cycleTime = Mathf.Repeat(Mathf.Max(0f, Time.unscaledTime - wideLogoStarted), 24f);
            float local = cycleTime <= 9.9f ? cycleTime - 2.5f : 3.74f - (cycleTime - 9.9f) / 1.5f;
            if (manualTitle || !motionEnabled) local = 3.74f;
            if (wideLogoHoldCompact) local = -.01f;
            wideLogoLocal = local;
            ApplyWideLogoPose(local, wideLogoCompact, wideLogoClip, wideLogoFull, wideLogoL, wideLogoS);
            if (wideLogoGlint != null)
            {
                float sweep = (cycleTime - 6.7f) / 2.8f;
                bool shining = !wideLogoHoldCompact && sweep >= 0f && sweep <= 1f;
                wideLogoGlint.SetFloat(TitleSweepId, Mathf.Lerp(-.18f, 1.18f, Mathf.Clamp01(sweep)));
                wideLogoGlint.SetFloat(TitleStrengthId, shining ? .30f : 0f);
            }
        }
        internal void TakeFocus(int index, bool keyboard)
        { focus = index; lastFocus = index; demoStopped = true; keyboardFocus = keyboard; manualTitle = true; logoComplete = false; }
        internal void LeavePointer(int index) { if (focus == index && !keyboardFocus) focus = -1; }
        internal void ReleaseKeyboard(int index) { if (focus == index && keyboardFocus) { focus = -1; keyboardFocus = false; } }
        internal void SetPressed(int index, bool value) { pressed[index] = value; if (value) TakeFocus(index, false); }
        // Hook for a later settings control, not an additional forced screen.
        internal void SetMotionEnabled(bool enabled) { motionEnabled = enabled; logoComplete = false; }
        private static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        private DLWVectorStationGraphic Graphic(Transform parent, string name, Sprite sprite)
        {
            var rect = MakeRect(parent, name); Stretch(rect);
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite; graphic.material = vectorMaterial; graphic.raycastTarget = false; return graphic;
        }
        private static TMP_Text Label(Transform parent, string name, string value)
        {
            var label = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            label.text = value; label.color = new Color(.91f, .88f, .82f); label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap; label.overflowMode = TextOverflowModes.Ellipsis;
            label.margin = Vector4.zero; LocalizedTextStyle.Apply(label); return label;
        }
        private static void Style(TMP_Text label, float size)
        {
            if (firstPageFont == null)
            {
                Font source = global::DownloadedResources.Load<Font>(Folder + "FirstPageSans");
                if (source != null)
                {
                    firstPageFont = TMP_FontAsset.CreateFontAsset(source);
                    firstPageFont.name = "FirstPage Liberation Sans Runtime";
                    firstPageFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                    LocalizedTextStyle.EnsureRuntimeFallbacks(firstPageFont);
                }
            }
            if (firstPageFont != null) { label.font = firstPageFont; label.fontSharedMaterial = firstPageFont.material; }
            label.enableAutoSizing = false; label.fontStyle = FontStyles.Normal; label.fontSize = Mathf.Max(7, size);
            label.overflowMode = TextOverflowModes.Overflow;
        }

        internal bool TryExpandChoice(RectTransform chosen, System.Action next, bool reverse, MonoBehaviour transitionHost)
        {
            if (!ready || reverse || chosen == null || transitionHost == null || next == null) return false;
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            if (!group.interactable || expanding) return true;
            transitionHost.StartCoroutine(ExpandChoice(chosen, next, group));
            return true;
        }
        private IEnumerator ExpandChoice(RectTransform chosen, System.Action next, CanvasGroup group)
        {
            expanding = true;
            bool wasInteractable = group.interactable;
            group.interactable = false;
            indicators.SetState(-1, -1);
            // Only the foreground changes. Both pages' cosmos use the same
            // session clock, so stars and station keep their position at handoff.
            var foreground = new List<CanvasGroup>();
            var alphas = new List<float>();
            foreach (RectTransform item in new[] { frame, (RectTransform)buttons[0].transform,
                         (RectTransform)buttons[1].transform, (RectTransform)buttons[2].transform,
                         (RectTransform)buttons[3].transform, indicators.rectTransform })
            {
                CanvasGroup layer = item.GetComponent<CanvasGroup>();
                if (layer == null) layer = item.gameObject.AddComponent<CanvasGroup>();
                foreground.Add(layer); alphas.Add(layer.alpha);
            }
            RectTransform logoBridge = MakeRect(page.parent, "ContinuousDLSHandoff");
            Stretch(logoBridge);
            Canvas bridgeCanvas = logoBridge.gameObject.AddComponent<Canvas>();
            bridgeCanvas.overrideSorting = true;
            Canvas sourceCanvas = page.GetComponent<Canvas>();
            bridgeCanvas.sortingOrder = sourceCanvas != null ? sourceCanvas.sortingOrder + 1 : 32021;
            var bridgeGlyphs = new List<Graphic>();
            var starts = new List<Rect>();
            var destinations = new List<Rect>();
            var originalColors = new List<Color>();
            RectTransform wideBridgeRoot = null, wideBridgeClip = null;
            Image wideBridgeCompact = null, wideBridgeFull = null, wideBridgeL = null, wideBridgeS = null;
            Rect wideRootStart = default, wideRootEnd = default;
            float widePhaseStart = wideLogoLocal;
            if (wideLogoAvailable)
            {
                CreateWideLogoBridge(logoBridge, "WideLogoHandoff", out wideBridgeRoot,
                    out wideBridgeCompact, out wideBridgeClip, out wideBridgeFull, out wideBridgeL, out wideBridgeS);
                wideRootStart = LocalBounds(wideLogoRoot, logoBridge);
                Rect compactDestination = DesignBoundsInBridge(logoBridge, 65f, 62f, 172f, 86f);
                wideRootEnd = RootBoundsForCompact(wideRootStart, compactDestination);
                PlaceBridge(wideBridgeRoot, wideRootStart);
                ApplyWideLogoPose(widePhaseStart, wideBridgeCompact, wideBridgeClip,
                    wideBridgeFull, wideBridgeL, wideBridgeS);
                if (wideLogoGroup != null) wideLogoGroup.alpha = 0f;
            }
            float targetUnit = Mathf.Min(frame.rect.width / 1500f, frame.rect.height / 720f);
            for (int i = 0; i < logo.Count; i++)
            {
                LogoGlyph glyph = logo[i];
                Graphic copy = CopyLogoGlyph(logoBridge, "LogoGlyph" + i, glyph);
                bridgeGlyphs.Add(copy);
                starts.Add(LocalBounds(glyph.Rect, logoBridge));
                int word = i < 8 ? 0 : i < 14 ? 1 : 2;
                float x = word == 0 ? 65f : word == 1 ? 117f : 169f;
                Vector3 lower = logoBridge.InverseTransformPoint(frame.TransformPoint(
                    new Vector3((x - 750f) * targetUnit, (360f - 148f) * targetUnit)));
                Vector3 upper = logoBridge.InverseTransformPoint(frame.TransformPoint(
                    new Vector3((x + 68f - 750f) * targetUnit, (360f - 62f) * targetUnit)));
                destinations.Add(Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y));
                originalColors.Add(glyph.Art.color);
                copy.color = glyph.Art.color;
                PlaceBridge(copy.rectTransform, starts[i]);
                glyph.Art.color = Color.clear;
            }
            int selectedIndex = System.Array.FindIndex(buttons, button => button.transform == chosen);
            if (selectedIndex < 0) selectedIndex = 0;
            var cardCopies = new List<RectTransform>();
            var cardGroups = new List<CanvasGroup>();
            var cardStarts = new List<Rect>();
            for (int i = 0; i < buttons.Length; i++)
            {
                RectTransform copy = MakeRect(logoBridge, "ConvergingLanguage" + i);
                Rect bounds = LocalBounds((RectTransform)buttons[i].transform, logoBridge);
                cardStarts.Add(bounds); PlaceBridge(copy, bounds);
                CanvasGroup copyGroup = copy.gameObject.AddComponent<CanvasGroup>();
                copyGroup.interactable = false; copyGroup.blocksRaycasts = false;
                cardGroups.Add(copyGroup); cardCopies.Add(copy);
                DLWVectorStationGraphic art = Graphic(copy, "Card", cards[i].sprite);
                float x = 64f + i * 292f;
                art.rectTransform.anchorMin = new Vector2(-x / 276f, -96f / 174f);
                art.rectTransform.anchorMax = new Vector2((1280f - x) / 276f, 624f / 174f);
                art.rectTransform.offsetMin = art.rectTransform.offsetMax = Vector2.zero;
                TMP_Text code = Label(copy, "Code", Codes[i]);
                CardRegion(code.rectTransform, 18f, 22f, 48f, 42f);
                Style(code, codes[i].fontSize); code.alignment = TextAlignmentOptions.Center;
                code.color = codes[i].color;
                TMP_Text caption = Label(copy, "Caption", Captions[i]);
                CardRegion(caption.rectTransform, 21f, 83f, 226f, 50f);
                Style(caption, captions[i].fontSize); caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.color = captions[i].color;
                foreground[i + 1].alpha = 0f;
            }
            Rect selectedBounds = cardStarts[selectedIndex];
            Rect chassis = DesignBoundsInBridge(logoBridge, 154f, 287f, 1192f, 238f);
            Rect centeredCard = new Rect(chassis.center - selectedBounds.size * .5f, selectedBounds.size);
            RectTransform chosenCopy = cardCopies[selectedIndex];
            chosenCopy.SetAsLastSibling();
            // The receiving chassis has constant-width edges, never enlarged
            // flag artwork or text. It occupies only the auth-button assembly.
            RectTransform chassisFace = MakeRect(logoBridge, "LanguageToAuthChassis");
            PlaceBridge(chassisFace, centeredCard);
            chassisFace.gameObject.AddComponent<CanvasRenderer>();
            var chassisArt = chassisFace.gameObject.AddComponent<DLWFirstPageExpandingPanel>();
            chassisArt.raycastTarget = false; chassisArt.SetPhase(1f);
            CanvasGroup chassisGroup = chassisFace.gameObject.AddComponent<CanvasGroup>();
            chassisGroup.interactable = false; chassisGroup.blocksRaycasts = false; chassisGroup.alpha = 0f;
            chassisFace.SetAsFirstSibling();
            DLWAuthChoiceV22 nextPresentation = null;
            CanvasGroup destination = null;
            float destinationAlpha = 1f;
            bool destinationInteraction = true;
            try
            {
                // Preserve the live glyphs across both pages while the full
                // title contracts into the exact compact-logo destination.
                for (float elapsed = 0f; elapsed < .70f; elapsed += Time.unscaledDeltaTime)
                {
                    float progress = Mathf.Clamp01(elapsed / .70f);
                    DLWEntryCosmosV26.SetCompactProgress(Ease(progress));
                    DLWEntryCosmosV26.SetConstructionProgress(Ease(progress));
                    float merge = Ease(progress / .55f);
                    float move = Ease((progress - .42f) / .58f);
                    Rect selectedPose = InterpolateRect(selectedBounds, centeredCard, move);
                    for (int i = 0; i < cardCopies.Count; i++)
                    {
                        PlaceBridge(cardCopies[i], i == selectedIndex ? selectedPose :
                            InterpolateRect(cardStarts[i], selectedPose, merge));
                        cardGroups[i].alpha = i == selectedIndex ? 1f : 1f - Ease((merge - .45f) / .55f);
                    }
                    float t = Ease(progress);
                    for (int i = 0; i < bridgeGlyphs.Count; i++)
                    {
                        Rect a = starts[i], b = destinations[i];
                        PlaceBridge(bridgeGlyphs[i].rectTransform,
                            new Rect(Vector2.Lerp(a.position, b.position, t), Vector2.Lerp(a.size, b.size, t)));
                        bool initial = i == 0 || i == 8 || i == 14;
                        bridgeGlyphs[i].color = wideLogoAvailable ? Color.clear : new Color(1f, 1f, 1f,
                            initial ? Mathf.Lerp(originalColors[i].a, 1f, t) : originalColors[i].a * (1f - Ease(t / .7f)));
                    }
                    if (wideBridgeRoot != null)
                    {
                        PlaceBridge(wideBridgeRoot, InterpolateRect(wideRootStart, wideRootEnd, t));
                        ApplyWideLogoPose(Mathf.Lerp(widePhaseStart, -.01f, t), wideBridgeCompact,
                            wideBridgeClip, wideBridgeFull, wideBridgeL, wideBridgeS);
                    }
                    yield return null;
                }
                for (int i = 0; i < bridgeGlyphs.Count; i++)
                {
                    PlaceBridge(bridgeGlyphs[i].rectTransform, destinations[i]);
                    bridgeGlyphs[i].color = !wideLogoAvailable && (i == 0 || i == 8 || i == 14)
                        ? Color.white : Color.clear;
                }
                if (wideBridgeRoot != null)
                {
                    PlaceBridge(wideBridgeRoot, wideRootEnd);
                    ApplyWideLogoPose(-.01f, wideBridgeCompact, wideBridgeClip,
                        wideBridgeFull, wideBridgeL, wideBridgeS);
                }
                DLWEntryCosmosV26.SetCompactProgress(1f);
                DLWEntryCosmosV26.SetConstructionProgress(1f);
                PlaceBridge(chosenCopy, centeredCard);
                for (int i = 0; i < cardCopies.Count; i++)
                    if (i != selectedIndex) cardGroups[i].alpha = 0f;
                for (float elapsed = 0f; elapsed < .38f; elapsed += Time.unscaledDeltaTime)
                {
                    if (page == null || !page.gameObject.activeInHierarchy) yield break;
                    float t = Ease(elapsed / .38f);
                    PlaceBridge(chassisFace, InterpolateRect(centeredCard, chassis, t));
                    chassisGroup.alpha = Ease(t / .35f);
                    cardGroups[selectedIndex].alpha = 1f - Ease(t / .45f);
                    // Phrase and remaining dividers leave as the chassis opens.
                    foreground[0].alpha = alphas[0] * (1f - t);
                    foreground[5].alpha = 0f;
                    yield return null;
                }
                PlaceBridge(chassisFace, chassis);
                chassisGroup.alpha = 1f;
                cardGroups[selectedIndex].alpha = 0f;
                next();
                Transform target = page.parent != null ? page.parent.Find("AuthChoice") : null;
                if (target != null)
                {
                    nextPresentation = target.GetComponent<DLWAuthChoiceV22>();
                    if (nextPresentation != null) nextPresentation.SetLanguageLogoHandoff(true);
                    destination = target.GetComponent<CanvasGroup>();
                    if (destination == null) destination = target.gameObject.AddComponent<CanvasGroup>();
                    destinationAlpha = destination.alpha;
                    destinationInteraction = destination.interactable;
                    destination.interactable = false;
                    // The full-screen cosmos is kept opaque; fade only content.
                    var layers = new List<CanvasGroup>();
                    var values = new List<float>();
                    foreach (Transform child in target)
                    {
                        if (child.name != "AuthChoiceVectorV22" && child.GetComponent<Button>() == null) continue;
                        CanvasGroup layer = child.GetComponent<CanvasGroup>();
                        if (layer == null) layer = child.gameObject.AddComponent<CanvasGroup>();
                        layers.Add(layer); values.Add(layer.alpha); layer.alpha = 0f;
                    }
                    try
                    {
                        for (float elapsed = 0f; elapsed < .32f; elapsed += Time.unscaledDeltaTime)
                        {
                            float fade = Ease(elapsed / .32f);
                            chassisGroup.alpha = 1f - fade;
                            for (int i = 0; i < layers.Count; i++) if (layers[i] != null) layers[i].alpha = values[i] * fade;
                            yield return null;
                        }
                    }
                    finally
                    {
                        for (int i = 0; i < layers.Count; i++) if (layers[i] != null) layers[i].alpha = values[i];
                    }
                }
            }
            finally
            {
                for (int i = 0; i < foreground.Count; i++) if (foreground[i] != null) foreground[i].alpha = alphas[i];
                if (group != null) group.interactable = wasInteractable;
                if (destination != null)
                {
                    destination.alpha = destinationAlpha;
                    destination.interactable = destinationInteraction;
                }
                if (nextPresentation != null) nextPresentation.SetLanguageLogoHandoff(false);
                for (int i = 0; i < logo.Count; i++)
                    logo[i].Art.color = wideLogoAvailable ? Color.clear : originalColors[i];
                if (wideLogoGroup != null) wideLogoGroup.alpha = 1f;
                if (logoBridge != null) Destroy(logoBridge.gameObject);
                expanding = false;
            }
        }

        private Rect DesignBoundsInBridge(Transform bridge, float x, float y, float width, float height)
        {
            Vector3 lower = bridge.InverseTransformPoint(frame.TransformPoint(new Vector3(
                (x / 1500f - .5f) * frame.rect.width, (.5f - (y + height) / 720f) * frame.rect.height)));
            Vector3 upper = bridge.InverseTransformPoint(frame.TransformPoint(new Vector3(
                ((x + width) / 1500f - .5f) * frame.rect.width, (.5f - y / 720f) * frame.rect.height)));
            return Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
        }

        private static void CreateWideLogoBridge(Transform parent, string name, out RectTransform root,
            out Image compact, out RectTransform clip, out Image full, out Image movingL, out Image movingS)
        {
            CreateWideLogoVisual(parent, name,
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/dls-compact"),
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-full"),
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-l"),
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/WideLogoV05/title-s"),
                out root, out compact, out clip, out full, out movingL, out movingS, false);
        }

        private static Rect RootBoundsForCompact(Rect root, Rect destination)
        {
            const float compactX = 64f / 1280f;
            const float compactY = 48f / 720f;
            const float compactW = (167.746325f * 1280f / 1500f) / 1280f;
            const float compactH = (81.744402f * 1280f / 1500f) / 720f;
            float scale = Mathf.Min(destination.width / Mathf.Max(.01f, root.width * compactW),
                destination.height / Mathf.Max(.01f, root.height * compactH));
            Vector2 size = root.size * scale;
            Vector2 compactOffset = new Vector2(
                (compactX + compactW * .5f - .5f) * size.x,
                (.5f - compactY - compactH * .5f) * size.y);
            return new Rect(destination.center - compactOffset - size * .5f, size);
        }

        private static Rect InterpolateRect(Rect a, Rect b, float t)
        {
            return new Rect(Vector2.Lerp(a.position, b.position, t), Vector2.Lerp(a.size, b.size, t));
        }

        internal bool TryReturnFromDLS(MonoBehaviour host)
        {
            if (!ready || host == null) return false;
            if (expanding) return true;
            host.StartCoroutine(ReturnFromDLS());
            return true;
        }

        private IEnumerator ReturnFromDLS()
        {
            expanding = true;
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            if (group == null) group = page.gameObject.AddComponent<CanvasGroup>();
            bool wasInteractable = group.interactable;
            group.interactable = false;
            // OnEnable's ordinary first-visit intro must never run on Back.
            started = Time.unscaledTime - 4f;
            wideLogoHoldCompact = wideLogoAvailable;
            LayoutFrame();
            logoComplete = false;
            UpdateLogo(4f);
            logoComplete = true;
            RectTransform bridge = MakeRect(page.parent, "ContinuousDLSReturn");
            Stretch(bridge);
            Canvas bridgeCanvas = bridge.gameObject.AddComponent<Canvas>();
            bridgeCanvas.overrideSorting = true;
            Canvas sourceCanvas = page.GetComponent<Canvas>();
            bridgeCanvas.sortingOrder = sourceCanvas != null ? sourceCanvas.sortingOrder + 1 : 32021;
            var copies = new List<Graphic>();
            var compact = new List<Rect>();
            var full = new List<Rect>();
            RectTransform wideReturnRoot = null, wideReturnClip = null;
            Image wideReturnCompact = null, wideReturnFull = null, wideReturnL = null, wideReturnS = null;
            Rect wideReturnStart = default, wideReturnEnd = default;
            if (wideLogoAvailable)
            {
                CreateWideLogoBridge(bridge, "WideLogoReturn", out wideReturnRoot,
                    out wideReturnCompact, out wideReturnClip, out wideReturnFull, out wideReturnL, out wideReturnS);
                wideReturnEnd = LocalBounds(wideLogoRoot, bridge);
                Rect compactDestination = DesignBoundsInBridge(bridge, 65f, 62f, 172f, 86f);
                wideReturnStart = RootBoundsForCompact(wideReturnEnd, compactDestination);
                PlaceBridge(wideReturnRoot, wideReturnStart);
                ApplyWideLogoPose(-.01f, wideReturnCompact, wideReturnClip,
                    wideReturnFull, wideReturnL, wideReturnS);
                if (wideLogoGroup != null) wideLogoGroup.alpha = 0f;
            }
            float unit = Mathf.Min(frame.rect.width / 1500f, frame.rect.height / 720f);
            for (int i = 0; i < logo.Count; i++)
            {
                LogoGlyph glyph = logo[i];
                full.Add(LocalBounds(glyph.Rect, bridge));
                int word = i < 8 ? 0 : i < 14 ? 1 : 2;
                float x = word == 0 ? 65f : word == 1 ? 117f : 169f;
                Vector3 lower = bridge.InverseTransformPoint(frame.TransformPoint(
                    new Vector3((x - 750f) * unit, (360f - 148f) * unit)));
                Vector3 upper = bridge.InverseTransformPoint(frame.TransformPoint(
                    new Vector3((x + 68f - 750f) * unit, (360f - 62f) * unit)));
                compact.Add(Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y));
                Graphic copy = CopyLogoGlyph(bridge, "ReturnGlyph" + i, glyph);
                copies.Add(copy);
                PlaceBridge(copy.rectTransform, compact[i]);
                copy.color = !wideLogoAvailable && (i == 0 || i == 8 || i == 14)
                    ? Color.white : Color.clear;
                glyph.Art.color = Color.clear;
            }
            int selected = System.Array.IndexOf(Names,
                (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish).ToString());
            if (selected < 0) selected = 0;
            var returnCards = new List<RectTransform>();
            var returnGroups = new List<CanvasGroup>();
            var cardTargets = new List<Rect>();
            var originalCardGroups = new List<CanvasGroup>();
            var originalCardAlpha = new List<float>();
            Rect chassisBounds = DesignBoundsInBridge(bridge, 154f, 287f, 1192f, 238f);
            for (int i = 0; i < buttons.Length; i++)
            {
                Rect target = LocalBounds((RectTransform)buttons[i].transform, bridge);
                cardTargets.Add(target);
                CanvasGroup original = buttons[i].GetComponent<CanvasGroup>();
                if (original == null) original = buttons[i].gameObject.AddComponent<CanvasGroup>();
                originalCardGroups.Add(original); originalCardAlpha.Add(original.alpha); original.alpha = 0f;
                RectTransform copy = MakeLanguageCardCopy(bridge, i);
                returnCards.Add(copy);
                CanvasGroup layer = copy.gameObject.AddComponent<CanvasGroup>();
                layer.interactable = false; layer.blocksRaycasts = false; layer.alpha = 0f;
                returnGroups.Add(layer);
            }
            Rect selectedTarget = cardTargets[selected];
            Rect centered = new Rect(chassisBounds.center - selectedTarget.size * .5f, selectedTarget.size);
            RectTransform closingFace = MakeRect(bridge, "AuthChassisToLanguage");
            PlaceBridge(closingFace, chassisBounds); closingFace.SetAsFirstSibling();
            closingFace.gameObject.AddComponent<CanvasRenderer>();
            var face = closingFace.gameObject.AddComponent<DLWFirstPageExpandingPanel>();
            face.SetPhase(1f); face.raycastTarget = false;
            CanvasGroup faceGroup = closingFace.gameObject.AddComponent<CanvasGroup>();
            faceGroup.interactable = false; faceGroup.blocksRaycasts = false;
            CanvasGroup frameGroup = frame.GetComponent<CanvasGroup>();
            if (frameGroup == null) frameGroup = frame.gameObject.AddComponent<CanvasGroup>();
            float oldFrameAlpha = frameGroup.alpha; frameGroup.alpha = 0f;
            returnCards[selected].SetAsLastSibling();
            try
            {
                for (float elapsed = 0f; elapsed < 1.08f; elapsed += Time.unscaledDeltaTime)
                {
                    if (!page.gameObject.activeInHierarchy) yield break;
                    float progress = Mathf.Clamp01(elapsed / 1.08f);
                    float t = Ease(progress / .78f);
                    DLWEntryCosmosV26.SetCompactProgress(1f - Ease(progress));
                    DLWEntryCosmosV26.SetConstructionProgress(1f - Ease(progress));
                    float shrink = Ease(progress / .35f);
                    PlaceBridge(closingFace, InterpolateRect(chassisBounds, centered, shrink));
                    faceGroup.alpha = 1f - Ease((progress - .22f) / .18f);
                    Rect selectedPose = InterpolateRect(centered, selectedTarget,
                        Ease((progress - .35f) / .34f));
                    for (int i = 0; i < returnCards.Count; i++)
                    {
                        PlaceBridge(returnCards[i], i == selected ? selectedPose :
                            InterpolateRect(selectedPose, cardTargets[i], Ease((progress - .66f) / .34f)));
                        returnGroups[i].alpha = i == selected ? Ease((progress - .22f) / .18f) :
                            Ease((progress - .66f) / .22f);
                    }
                    frameGroup.alpha = oldFrameAlpha * Ease((progress - .55f) / .4f);
                    // Other entry content may continue; original title stays
                    // hidden until the same initials reach the expanded pose.
                    logoComplete = true;
                    UpdatePresentation(Time.unscaledTime - started);
                    for (int i = 0; i < copies.Count; i++)
                    {
                        Rect a = compact[i], b = full[i];
                        PlaceBridge(copies[i].rectTransform, new Rect(
                            Vector2.Lerp(a.position, b.position, t), Vector2.Lerp(a.size, b.size, t)));
                        bool initial = i == 0 || i == 8 || i == 14;
                        copies[i].color = new Color(1f, 1f, 1f,
                            wideLogoAvailable ? 0f : initial ? 1f : Ease((t - .12f) / .78f));
                    }
                    if (wideReturnRoot != null)
                    {
                        PlaceBridge(wideReturnRoot, InterpolateRect(wideReturnStart, wideReturnEnd, t));
                        ApplyWideLogoPose(Mathf.Lerp(-.01f, 3.74f, t), wideReturnCompact,
                            wideReturnClip, wideReturnFull, wideReturnL, wideReturnS);
                    }
                    yield return null;
                }
            }
            finally
            {
                for (int i = 0; i < logo.Count; i++)
                {
                    PlaceBridge(copies[i].rectTransform, full[i]);
                    logo[i].Art.color = wideLogoAvailable ? Color.clear : Color.white;
                }
                for (int i = 0; i < originalCardGroups.Count; i++)
                    if (originalCardGroups[i] != null) originalCardGroups[i].alpha = originalCardAlpha[i];
                frameGroup.alpha = oldFrameAlpha;
                DLWEntryCosmosV26.SetCompactProgress(0f);
                DLWEntryCosmosV26.SetConstructionProgress(0f);
                if (bridge != null) Destroy(bridge.gameObject);
                if (wideLogoAvailable)
                {
                    wideLogoHoldCompact = false;
                    wideLogoStarted = Time.unscaledTime - 6.24f;
                    ApplyWideLogoPose(3.74f, wideLogoCompact, wideLogoClip,
                        wideLogoFull, wideLogoL, wideLogoS);
                    if (wideLogoGroup != null) wideLogoGroup.alpha = 1f;
                }
                logoComplete = true;
                expanding = false;
                if (group != null) group.interactable = wasInteractable;
            }
        }

        private RectTransform MakeLanguageCardCopy(Transform parent, int index)
        {
            RectTransform copy = MakeRect(parent, "ReturningLanguage" + index);
            DLWVectorStationGraphic art = Graphic(copy, "Card", cards[index].sprite);
            float x = 64f + index * 292f;
            art.rectTransform.anchorMin = new Vector2(-x / 276f, -96f / 174f);
            art.rectTransform.anchorMax = new Vector2((1280f - x) / 276f, 624f / 174f);
            art.rectTransform.offsetMin = art.rectTransform.offsetMax = Vector2.zero;
            TMP_Text code = Label(copy, "Code", Codes[index]);
            CardRegion(code.rectTransform, 18f, 22f, 48f, 42f);
            Style(code, codes[index].fontSize); code.alignment = TextAlignmentOptions.Center;
            code.color = codes[index].color;
            TMP_Text caption = Label(copy, "Caption", Captions[index]);
            CardRegion(caption.rectTransform, 21f, 83f, 226f, 50f);
            Style(caption, captions[index].fontSize); caption.alignment = TextAlignmentOptions.MidlineLeft;
            caption.color = captions[index].color;
            return copy;
        }

        private static Rect LocalBounds(RectTransform source, Transform target)
        {
            Vector3[] corners = new Vector3[4]; source.GetWorldCorners(corners);
            Vector3 min = target.InverseTransformPoint(corners[0]), max = min;
            for (int i = 1; i < 4; i++)
            {
                Vector3 p = target.InverseTransformPoint(corners[i]);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void PlaceBridge(RectTransform rect, Rect bounds)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.localPosition = bounds.center;
            rect.sizeDelta = bounds.size;
        }

        private static RectTransform MakeRect(Transform parent, string name)
        { var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); r.SetParent(parent, false); return r; }
        private static void Stretch(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
        private static void Region(RectTransform r, float x, float y, float w, float h)
        { r.anchorMin = new Vector2(x / 1280f, 1 - (y + h) / 720f); r.anchorMax = new Vector2((x + w) / 1280f, 1 - y / 720f); r.offsetMin = r.offsetMax = Vector2.zero; }
        private static void CardRegion(RectTransform r, float x, float y, float w, float h)
        { r.anchorMin = new Vector2(x / 276f, 1 - (y + h) / 174f); r.anchorMax = new Vector2((x + w) / 276f, 1 - y / 174f); r.offsetMin = r.offsetMax = Vector2.zero; }
    }

    internal sealed class DLWFirstPageInput : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        internal DLWFirstPageV08 Owner; internal int Index;
        public void OnPointerEnter(PointerEventData e) => Owner.TakeFocus(Index, false);
        public void OnPointerExit(PointerEventData e) { Owner.SetPressed(Index, false); Owner.LeavePointer(Index); }
        public void OnPointerDown(PointerEventData e) => Owner.SetPressed(Index, true);
        public void OnPointerUp(PointerEventData e) => Owner.SetPressed(Index, false);
        public void OnSelect(BaseEventData e) => Owner.TakeFocus(Index, true);
        public void OnDeselect(BaseEventData e) => Owner.ReleaseKeyboard(Index);
    }

    internal sealed class DLWFirstPageIndicators : MaskableGraphic
    {
        private int active = -1, focus = -1; private float alpha = 1;
        internal void SetState(int current, int focused, float opacity = 1)
        { if (active == current && focus == focused && Mathf.Approximately(alpha, opacity)) return; active = current; focus = focused; alpha = opacity; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (active < 0) return;
            float x = 64 + active * 292, cx = x + 138;
            Color gold = new Color(.51f, .77f, .76f, alpha);
            Line(vh, new Vector2(x + 12, 453), new Vector2(x + 264, 453), 1.8f, gold);
            float direction = cx < 640 ? 1 : -1;
            var points = new List<Vector2> { new Vector2(cx,449),new Vector2(cx,429) };
            for (int i = 1; i <= 8; i++)
            { float t = i / 8f; points.Add((1-t)*(1-t)*new Vector2(cx,429)+2*(1-t)*t*new Vector2(cx,417)+t*t*new Vector2(cx+direction*12,417)); }
            points.Add(new Vector2(640-direction*12,417));
            for (int i = 1; i <= 8; i++)
            { float t = i / 8f; points.Add((1-t)*(1-t)*new Vector2(640-direction*12,417)+2*(1-t)*t*new Vector2(640,417)+t*t*new Vector2(640,405)); }
            points.Add(new Vector2(640,377));
            for (int i = 1; i < points.Count; i++) Line(vh, points[i-1],points[i],1.5f,gold);
            Line(vh,new Vector2(640,374.4f),new Vector2(640,379.6f),5.2f,gold);
            if (focus >= 0)
            {
                x = 64 + focus * 292;
                Vector2[] edge = { new Vector2(x+12,450),new Vector2(x+264,450),new Vector2(x+276,462),new Vector2(x+276,612),new Vector2(x+264,624),new Vector2(x+12,624),new Vector2(x,612),new Vector2(x,462) };
                for (int i=0;i<edge.Length;i++)
                {
                    Line(vh,edge[i],edge[(i+1)%edge.Length],7f,new Color(.35f,.75f,.74f,.10f*alpha));
                    Line(vh,edge[i],edge[(i+1)%edge.Length],2f,new Color(.63f,.88f,.86f,.9f*alpha));
                }
            }
        }
        private void Line(VertexHelper vh, Vector2 from, Vector2 to, float width, Color tint)
        {
            Rect r = rectTransform.rect;
            Vector2 a = new Vector2(r.xMin+from.x/1280*r.width,r.yMax-from.y/720*r.height);
            Vector2 b = new Vector2(r.xMin+to.x/1280*r.width,r.yMax-to.y/720*r.height);
            Vector2 normal = new Vector2(-(b-a).y,(b-a).x).normalized * width * r.width/1280*.5f;
            int index=vh.currentVertCount;
            foreach(Vector2 p in new[]{a-normal,a+normal,b+normal,b-normal}) { UIVertex v=UIVertex.simpleVert;v.position=p;v.color=tint;vh.AddVert(v); }
            vh.AddTriangle(index,index+1,index+2);vh.AddTriangle(index,index+2,index+3);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DLWFirstPageExpandingPanel : MaskableGraphic
    {
        private float phase;
        internal void SetPhase(float value) { phase=value; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); Rect r=rectTransform.rect;
            float corner=Mathf.Min(12f,r.width*.04f,r.height*.1f);
            float opacity=Mathf.Clamp01(phase*7);
            Vector2[] outer=Points(r,corner);
            Fan(vh,outer,new Color(.39f,.43f,.42f,opacity),new Color(.12f,.18f,.20f,opacity));
            Rect face=new Rect(r.xMin+4,r.yMin+4,Mathf.Max(0,r.width-8),Mathf.Max(0,r.height-8));
            Fan(vh,Points(face,Mathf.Max(2,corner-2)),new Color(.085f,.135f,.155f,opacity),new Color(.025f,.06f,.08f,opacity));
            for(int i=0;i<outer.Length;i++)
                Edge(vh,outer[i],outer[(i+1)%outer.Length],i<3 ? new Color(.68f,.64f,.51f,opacity) : new Color(.07f,.12f,.15f,opacity));
        }
        private static Vector2[] Points(Rect r,float c) => new[]{
            new Vector2(r.xMin+c,r.yMax),new Vector2(r.xMax-c,r.yMax),new Vector2(r.xMax,r.yMax-c),new Vector2(r.xMax,r.yMin+c),
            new Vector2(r.xMax-c,r.yMin),new Vector2(r.xMin+c,r.yMin),new Vector2(r.xMin,r.yMin+c),new Vector2(r.xMin,r.yMax-c)};
        private static void Fan(VertexHelper vh,Vector2[] points,Color top,Color bottom)
        {
            Vector2 center=Vector2.zero;float min=float.MaxValue,max=float.MinValue;
            foreach(Vector2 p in points){center+=p;min=Mathf.Min(min,p.y);max=Mathf.Max(max,p.y);}center/=points.Length;
            int start=vh.currentVertCount;UIVertex v=UIVertex.simpleVert;v.position=center;v.color=Color.Lerp(bottom,top,.5f);vh.AddVert(v);
            foreach(Vector2 p in points){v.position=p;v.color=Color.Lerp(bottom,top,Mathf.InverseLerp(min,max,p.y));vh.AddVert(v);}
            for(int i=0;i<points.Length;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%points.Length);
        }
        private static void Edge(VertexHelper vh,Vector2 a,Vector2 b,Color color)
        {
            Vector2 normal=new Vector2(-(b-a).y,(b-a).x).normalized*.6f;int start=vh.currentVertCount;
            foreach(Vector2 p in new[]{a-normal,a+normal,b+normal,b-normal}){UIVertex v=UIVertex.simpleVert;v.position=p;v.color=color;vh.AddVert(v);}
            vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
        }
    }
}
