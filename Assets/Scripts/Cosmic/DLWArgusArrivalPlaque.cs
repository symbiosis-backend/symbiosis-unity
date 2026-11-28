using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // One-shot arrival plaque shared by the four logical ARGUS sectors.
    // The selected entry node, not the shared scene name, chooses the authored variant.
    internal sealed class DLWArgusArrivalPlaque : MonoBehaviour
    {
        private const string ResourcesRoot = "DynastyLegacy/ArgusArrivalV11/";
        private const float SourceWidth = 1600f;
        private const float SourceHeight = 360f;
        private const float TitleRevealLeft = 380f;
        private const float TitleRevealRight = 1280f;

        private static readonly string[] VectorResources =
        {
            "frame", "retainers",
            "title_prime", "title_cryo", "title_vita", "title_ferrum",
            "number_prime", "number_cryo", "number_vita", "number_ferrum",
            "caption_ru", "caption_en", "caption_tr", "caption_de",
            "territory_ru", "territory_en", "territory_tr", "territory_de"
        };

        private RectTransform art;
        private RectTransform titleMask;
        private CanvasGroup rootAlpha;
        private CanvasGroup frameAlpha;
        private CanvasGroup numberAlpha;
        private CanvasGroup captionAlpha;
        private Graphic caption;
        private Graphic territory;
        private Image titleScan;
        private Material vectorMaterial;
        private string variant;
        private float startTime;

        internal static DLWArgusArrivalPlaque TryBuild(RectTransform parent, CanvasGroup alpha)
        {
            if (parent == null || alpha == null)
                return null;

            string sceneName = parent.gameObject.scene.name;
            if (sceneName != DynastyDistrictCatalog.GateScene &&
                sceneName != DynastyDistrictCatalog.GateGuardScene)
                return null;

            DLWArgusArrivalPlaque existing = parent.GetComponent<DLWArgusArrivalPlaque>();
            if (existing != null)
                return existing;

            Material material = global::DownloadedResources.Load<Material>(
                "DynastyLegacy/Materials/dlw_station_vector_ui");
            if (material == null || !HasCompleteVectorSet() ||
                global::DownloadedResources.Load<Sprite>(ResourcesRoot + "imperial_medallion") == null)
            {
                Debug.LogError("[DynastyLegacy] ARGUS arrival v11 resources are incomplete; retaining the legacy arrival notice.");
                return null;
            }

            var plaque = parent.gameObject.AddComponent<DLWArgusArrivalPlaque>();
            plaque.rootAlpha = alpha;
            plaque.vectorMaterial = material;
            plaque.variant = ResolveVariant(sceneName);
            plaque.Build();
            plaque.startTime = Time.unscaledTime;
            alpha.alpha = 0f;
            return plaque;
        }

        private static bool HasCompleteVectorSet()
        {
            for (int i = 0; i < VectorResources.Length; i++)
            {
                Sprite sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + VectorResources[i]);
                if (sprite == null || sprite.vertices.Length == 0 || sprite.vertices.Length >= 65000)
                    return false;
            }
            return true;
        }

        private static string ResolveVariant(string sceneName)
        {
            if (sceneName == DynastyDistrictCatalog.GateScene)
            {
                string entry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey,
                    DynastyOrbitCatalog.MainGateEntryId);
                return entry == DynastyOrbitCatalog.NorthGateEntryId ? "cryo" : "prime";
            }

            string guardEntry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey,
                DynastyOrbitCatalog.LeftGuardEntryId);
            // Match DLWGateGuardController: left node selects VITA, all other stored values select FERRUM.
            return guardEntry == DynastyOrbitCatalog.LeftGuardEntryId ? "vita" : "ferrum";
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static CanvasGroup Alpha(RectTransform rect)
        {
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        private Graphic VectorLayer(RectTransform parent, string name, string resource)
        {
            RectTransform rect = Rect(parent, name, new Vector2(SourceWidth, SourceHeight), Vector2.zero);
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + resource);
            graphic.material = vectorMaterial;
            graphic.preserveAspect = false;
            graphic.raycastTarget = false;
            graphic.color = Color.white;
            return graphic;
        }

        private void Build()
        {
            art = Rect(transform, "ArgusArrivalV11", new Vector2(SourceWidth, SourceHeight), Vector2.zero);

            RectTransform frameRoot = Rect(art, "FrameFade", new Vector2(SourceWidth, SourceHeight), Vector2.zero);
            frameAlpha = Alpha(frameRoot);
            VectorLayer(frameRoot, "StructuralFrame", "frame");

            RectTransform medalRect = Rect(frameRoot, "ImperialMedallion", new Vector2(276f, 276f),
                new Vector2(-620f, 6f));
            Image medallion = medalRect.gameObject.AddComponent<Image>();
            medallion.sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + "imperial_medallion");
            medallion.preserveAspect = true;
            medallion.raycastTarget = false;
            VectorLayer(frameRoot, "MedallionRetainers", "retainers");

            caption = VectorLayer(art, "ArrivalCaption", "caption_ru");
            territory = VectorLayer(art, "TerritoryCaption", "territory_ru");
            captionAlpha = Alpha(caption.rectTransform);
            territory.rectTransform.SetParent(caption.rectTransform, false);

            titleMask = Rect(art, "ArgusTitleReveal", new Vector2(0f, SourceHeight),
                new Vector2(TitleRevealLeft, 0f));
            titleMask.anchorMin = titleMask.anchorMax = new Vector2(0f, .5f);
            titleMask.pivot = new Vector2(0f, .5f);
            titleMask.anchoredPosition = new Vector2(TitleRevealLeft, 0f);
            titleMask.gameObject.AddComponent<RectMask2D>();

            Graphic title = VectorLayer(titleMask, "ArgusTitle", "title_" + variant);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0f, .5f);
            title.rectTransform.pivot = new Vector2(0f, .5f);
            title.rectTransform.anchoredPosition = new Vector2(-TitleRevealLeft, 0f);

            RectTransform scanRect = Rect(art, "ArgusTitleScanLine", new Vector2(2f, 100f),
                new Vector2(TitleRevealLeft - SourceWidth * .5f, -18f));
            titleScan = scanRect.gameObject.AddComponent<Image>();
            titleScan.color = Color.clear;
            titleScan.raycastTarget = false;

            Graphic number = VectorLayer(art, "CanonicalSectorNumber", "number_" + variant);
            numberAlpha = Alpha(number.rectTransform);

            ApplyLanguage(AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish);
        }

        private void OnEnable()
        {
            AppSettings.OnLanguageChanged += ApplyLanguage;
        }

        private void OnDisable()
        {
            AppSettings.OnLanguageChanged -= ApplyLanguage;
        }

        private void ApplyLanguage(GameLanguage language)
        {
            if (caption == null || territory == null)
                return;

            string suffix = language == GameLanguage.English ? "en" :
                language == GameLanguage.Turkish ? "tr" :
                language == GameLanguage.German ? "de" : "ru";
            ((DLWVectorStationGraphic)caption).sprite =
                global::DownloadedResources.Load<Sprite>(ResourcesRoot + "caption_" + suffix);
            ((DLWVectorStationGraphic)territory).sprite =
                global::DownloadedResources.Load<Sprite>(ResourcesRoot + "territory_" + suffix);
        }

        private static float Smooth(float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
        }

        private void LateUpdate()
        {
            if (art == null || rootAlpha == null)
                return;

            float width = ((RectTransform)transform).rect.width;
            art.localScale = Vector3.one * (width / SourceWidth);

            float time = Time.unscaledTime - startTime;
            float fadeOut = 1f - Smooth((time - 4.15f) / .45f);
            rootAlpha.alpha = time >= 0f ? fadeOut : 0f;
            frameAlpha.alpha = Smooth(time / .45f);
            numberAlpha.alpha = Smooth((time - .2f) / .3f);
            captionAlpha.alpha = Smooth((time - .38f) / .35f);

            float reveal = Smooth((time - .58f) / .82f);
            titleMask.sizeDelta = new Vector2(
                (TitleRevealRight - TitleRevealLeft) * reveal, SourceHeight);
            float scanX = Mathf.Lerp(TitleRevealLeft, TitleRevealRight, reveal);
            titleScan.rectTransform.anchoredPosition = new Vector2(scanX - SourceWidth * .5f, -18f);
            float scanEnvelope = time >= .58f && time <= 1.4f
                ? Mathf.Sin(Mathf.PI * Mathf.Clamp01((time - .58f) / .82f)) : 0f;
            titleScan.color = new Color(.36f, .88f, 1f, .82f * scanEnvelope);

            if (time >= 5f)
                gameObject.SetActive(false);
        }
    }
}
