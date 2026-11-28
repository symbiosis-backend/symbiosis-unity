using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // One-shot sector34 arrival. Authored vector layers + separate approved medallions.
    // No GIF playback, changes to travel, or changes to other sector arrivals.
    internal sealed class DLWSector34ArrivalPlaque : MonoBehaviour
    {
        private const string ResourcesRoot = "DynastyLegacy/Sector34ArrivalV2/";
        private readonly RectTransform[] parts = new RectTransform[5];
        private readonly CanvasGroup[] partAlpha = new CanvasGroup[5];
        private readonly CanvasGroup[] lampAlpha = new CanvasGroup[5];
        private readonly Vector2[] origins = new Vector2[5];
        private RectTransform art, titleMask, scanMask;
        private CanvasGroup rootAlpha, captionAlpha, titleAlpha, scanAlpha;
        private Graphic title, caption, titleScan;
        private DLWArrivalAssemblyFx guides, charge;
        private Material vectorMaterial;
        private float startTime, titleLeft, titleRight;

        internal static DLWSector34ArrivalPlaque TryBuild(RectTransform parent, CanvasGroup alpha)
        {
            if (parent.gameObject.scene.name != "DLW_ShadowsQuarter") return null;
            var existing = parent.GetComponent<DLWSector34ArrivalPlaque>();
            if (existing != null) return existing;
            // Preserve the old presentation if neither new vector nor same-art PNG imported.
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if ((material == null || global::DownloadedResources.Load<Sprite>(ResourcesRoot + "frame_off") == null) &&
                global::DownloadedResources.Load<Sprite>(ResourcesRoot + "frame_off_fallback") == null)
            {
                Debug.LogError("[DynastyLegacy] Sector34 arrival resources are not imported.");
                return null;
            }
            var component = parent.gameObject.AddComponent<DLWSector34ArrivalPlaque>();
            component.vectorMaterial = material;
            component.rootAlpha = alpha;
            component.Build();
            // Keep the old1.5s post-load delay, then play the approved assembly once.
            component.startTime = Time.unscaledTime + 1.5f;
            alpha.alpha = 0f;
            return component;
        }

        private RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = size;
            r.anchoredPosition = position;
            return r;
        }
        private static CanvasGroup Alpha(RectTransform r)
        {
            var group = r.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = false;
            return group;
        }
        private Graphic Layer(RectTransform parent, string name, string resource, Vector2 offset)
        {
            var r = Rect(parent, name, new Vector2(1600f, 360f), offset);
            Sprite vector = global::DownloadedResources.Load<Sprite>(ResourcesRoot + resource);
            if (vector != null && vectorMaterial != null)
            {
                var g = r.gameObject.AddComponent<DLWVectorStationGraphic>();
                g.sprite = vector; g.material = vectorMaterial; g.preserveAspect = false;
                g.raycastTarget = false; g.color = Color.white;
                return g;
            }
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + resource + "_fallback");
            image.raycastTarget = false;
            image.preserveAspect = false;
            image.color = image.sprite != null ? Color.white : Color.clear;
            if (image.sprite == null) Debug.LogError("[DynastyLegacy] Missing arrival layer: " + resource);
            return image;
        }
        private void Medallion(RectTransform parent, string resource, Vector2 centre, Vector2 cropCentre, Vector2 size)
        {
            var r = Rect(parent, resource, size, new Vector2(centre.x - cropCentre.x, cropCentre.y - centre.y));
            var image = r.gameObject.AddComponent<Image>();
            image.sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + resource);
            image.raycastTarget = false; image.preserveAspect = true;
        }
        private void Build()
        {
            art = Rect(transform, "Sector34VectorAssembly", new Vector2(1600f, 360f), Vector2.zero);
            guides = Rect(art, "CaptiveGuides", new Vector2(1600f, 360f), Vector2.zero)
                .gameObject.AddComponent<DLWArrivalAssemblyFx>();
            guides.raycastTarget = false;
            // Same partition as the approved preview. Clip the imported SVG in UI,
            // retaining its full viewport, instead of stretching painted bounds.
            Rect[] boxes = { new Rect(0, 0, 350, 360), new Rect(1250, 0, 350, 360),
                new Rect(350, 0, 900, 83), new Rect(350, 257, 900, 103), new Rect(350, 83, 900, 174) };
            for (int i = 0; i < boxes.Length; i++)
            {
                Vector2 centre = boxes[i].center;
                origins[i] = new Vector2(centre.x - 800f, 180f - centre.y);
                var r = Rect(art, "AssemblyPart" + i, boxes[i].size, origins[i]);
                r.gameObject.AddComponent<RectMask2D>();
                parts[i] = r; partAlpha[i] = Alpha(r);
                Vector2 offset = new Vector2(800f - centre.x, centre.y - 180f);
                Layer(r, "Frame", "frame_off", offset);
                if (i == 0)
                {
                    Medallion(r, "imperial_medallion", new Vector2(180, 174), centre, new Vector2(276, 276));
                    Layer(r, "RetainingFingers", "retainers", offset);
                }
                if (i == 1) Medallion(r, "sector_medallion", new Vector2(1420, 174), centre, new Vector2(270, 270));
                var lamp = Layer(r, "InsetLamps", "lamps", offset);
                lampAlpha[i] = Alpha(lamp.rectTransform);
            }
            charge = Rect(art, "CopperIgnition", new Vector2(1600, 360), Vector2.zero)
                .gameObject.AddComponent<DLWArrivalAssemblyFx>();
            charge.IsCharge = true; charge.raycastTarget = false;
            caption = Layer(art, "ArrivalCaption", "caption_ru", Vector2.zero);
            captionAlpha = Alpha(caption.rectTransform);
            titleMask = Rect(art, "TitleLightReveal", new Vector2(1600, 360), Vector2.zero);
            titleMask.anchorMin = titleMask.anchorMax = new Vector2(0f, .5f);
            titleMask.pivot = new Vector2(0f, .5f);
            titleMask.anchoredPosition = Vector2.zero;
            titleMask.gameObject.AddComponent<RectMask2D>();
            titleAlpha = Alpha(titleMask);
            title = Layer(titleMask, "SectorName", "title_ru", Vector2.zero);
            title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0f, .5f);
            title.rectTransform.pivot = new Vector2(0f, .5f);
            title.rectTransform.anchoredPosition = Vector2.zero;
            scanMask = Rect(art, "TitleIgnitionHighlight", new Vector2(6.6667f, 360), Vector2.zero);
            scanMask.anchorMin = scanMask.anchorMax = new Vector2(0f, .5f);
            scanMask.pivot = new Vector2(0f, .5f);
            scanMask.gameObject.AddComponent<RectMask2D>();
            scanAlpha = Alpha(scanMask);
            titleScan = Layer(scanMask, "BrightLetterFront", "title_scan_ru", Vector2.zero);
            titleScan.rectTransform.anchorMin = titleScan.rectTransform.anchorMax = new Vector2(0f, .5f);
            titleScan.rectTransform.pivot = new Vector2(0f, .5f);
            ApplyLanguage(AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish);
        }
        private void OnEnable() { AppSettings.OnLanguageChanged += ApplyLanguage; }
        private void OnDisable() { AppSettings.OnLanguageChanged -= ApplyLanguage; }
        private void SetSprite(Graphic graphic, string path)
        {
            if (graphic is DLWVectorStationGraphic vector) vector.sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + path);
            else if (graphic is Image image) image.sprite = global::DownloadedResources.Load<Sprite>(ResourcesRoot + path + "_fallback");
        }
        private void ApplyLanguage(GameLanguage language)
        {
            if (title == null || caption == null) return;
            string lang = language == GameLanguage.English ? "en" : language == GameLanguage.Turkish ? "tr" :
                language == GameLanguage.German ? "de" : "ru";
            SetSprite(title, "title_" + lang); SetSprite(caption, "caption_" + lang);
            if (titleScan != null) SetSprite(titleScan, "title_scan_" + lang);
            // Bounds include shadow/diacritics; these are masks, not new font metrics.
            if (lang == "tr") { titleLeft = 620f; titleRight = 971f; }
            else if (lang == "ru") { titleLeft = 504f; titleRight = 1096f; }
            else { titleLeft = 580f; titleRight = 1013f; }
        }
        private static float Smooth(float v) { return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v)); }
        private static float Ease(float v) { return 1f - Mathf.Pow(1f - Mathf.Clamp01(v), 3f); }
        private void LateUpdate()
        {
            if (art == null) return;
            float scale = ((RectTransform)transform).rect.width / 1600f;
            art.localScale = Vector3.one * scale;
            float t = Time.unscaledTime - startTime;
            rootAlpha.alpha = t >= 0f ? 1f : 0f;
            float retract = Smooth((t - 4.35f) / .5f);
            float seat = Ease((t - .1f) / .6f) * (1f - retract);
            float rail = Ease((t - .2f) / .52f) * (1f - retract);
            float panel = Ease((t - .28f) / .48f) * (1f - retract);
            float opacity = Smooth((t - .04f) / .25f) * (1f - Smooth((t - 4.6f) / .3f));
            float light = Smooth((t - .65f) / .45f) * (1f - Smooth((t - 4.2f) / .2f));
            for (int i = 0; i < 5; i++)
            {
                Vector2 offset = i == 0 ? Vector2.left * (101.3333f * (1f - seat)) :
                    i == 1 ? Vector2.right * (101.3333f * (1f - seat)) :
                    i == 2 ? Vector2.up * (53.3333f * (1f - rail)) :
                    i == 3 ? Vector2.down * (53.3333f * (1f - rail)) : Vector2.zero;
                parts[i].anchoredPosition = origins[i] + offset;
                parts[i].localScale = new Vector3(1f, i == 4 ? .12f + .88f * panel : 1f, 1f);
                partAlpha[i].alpha = opacity; lampAlpha[i].alpha = light;
            }
            float off = 1f - Smooth((t - 4.2f) / .18f);
            captionAlpha.alpha = Smooth((t - .77f) / .23f) * off;
            float reveal = Smooth((t - .92f) / .43f);
            titleAlpha.alpha = reveal > 0f ? off : 0f;
            titleMask.sizeDelta = new Vector2(Mathf.Lerp(titleLeft, titleRight, reveal), 360f);
            float scanX = Mathf.Lerp(titleLeft, titleRight, reveal) - 6.6667f;
            scanMask.anchoredPosition = new Vector2(scanX, 0f);
            titleScan.rectTransform.anchoredPosition = new Vector2(-scanX, 0f);
            scanAlpha.alpha = t > .94f && t < 1.35f ? .59f * off : 0f;
            guides.SetState(t, seat, rail, opacity);
            charge.SetState(t, seat, rail, opacity);
            float settle = t < .7f || t > 1f ? 0f : Mathf.Round(2f * Mathf.Sin((t - .7f) * 28f) * Mathf.Exp(-(t - .7f) * 12f)) / .75f;
            art.anchoredPosition = new Vector2(0f, -settle);
            if (t >= 4.95f) gameObject.SetActive(false);
        }
    }

    internal sealed class DLWArrivalAssemblyFx : MaskableGraphic
    {
        internal bool IsCharge;
        private float time, seat, rail, opacity;
        internal void SetState(float t, float s, float r, float a)
        {
            time = t; seat = s; rail = r; opacity = a; SetVerticesDirty();
        }
        private static Vector2 P(float x, float y) { return new Vector2(x - 800f, 180f - y); }
        private static void Segment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 v = b - a;
            if (v.sqrMagnitude < .0001f) return;
            Vector2 n = new Vector2(-v.y, v.x).normalized * width * .5f;
            int i = vh.currentVertCount;
            vh.AddVert(a - n, color, Vector2.zero); vh.AddVert(a + n, color, Vector2.zero);
            vh.AddVert(b + n, color, Vector2.zero); vh.AddVert(b - n, color, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
        private void Rod(VertexHelper vh, float ax, float ay, float bx, float by)
        {
            Segment(vh, P(ax, ay), P(bx, by), 9f, new Color(.09f, .12f, .13f, .9f * opacity));
            Segment(vh, P(ax, ay), P(bx, by), 4f, new Color(.47f, .44f, .36f, .86f * opacity));
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (time < 0f) return;
            if (IsCharge)
            {
                if (time <= .67f || time >= 1.14f) return;
                float u = Mathf.Clamp01((time - .67f) / .47f);
                float x = Mathf.Lerp(444f, 1118f, u);
                float power = Mathf.Pow(Mathf.Sin(Mathf.PI * u), .55f);
                Segment(vh, P(Mathf.Max(444f, x - 86f), 308f), P(x, 308f), 13f, new Color(.96f, .64f, .17f, .12f * power));
                Segment(vh, P(Mathf.Max(444f, x - 50f), 308f), P(x, 308f), 6f, new Color(.96f, .64f, .17f, .45f * power));
                Segment(vh, P(Mathf.Max(444f, x - 40f), 308f), P(x, 308f), 2.6f, new Color(1f, .89f, .62f, power));
                return;
            }
            if (seat < .999f)
                foreach (float y in new[] { 117.333f, 224f })
                {
                    Rod(vh, 350f - 101.333f * (1f - seat), y, 353f, y);
                    Rod(vh, 1248f, y, 1250f + 101.333f * (1f - seat), y);
                }
            if (rail < .999f)
                foreach (float x in new[] { 480f, 1120f })
                {
                    Rod(vh, x, 84f - 53.333f * (1f - rail), x, 87f);
                    Rod(vh, x, 254.666f, x, 257.333f + 53.333f * (1f - rail));
                }
        }
    }
}
