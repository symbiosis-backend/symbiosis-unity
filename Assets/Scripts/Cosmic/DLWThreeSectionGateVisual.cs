using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Shared, authored vector gate. Transit permissions and destinations stay in the transit systems.
    internal sealed class DLWThreeSectionGateVisual : MonoBehaviour
    {
        private readonly RectTransform[] sections = new RectTransform[3];
        private readonly Graphic[] graphics = new Graphic[3];
        private readonly Color[] baseTints = { Color.white, Color.white, Color.white };
        private DLWThreeSectionGateEnergy energy;
        private DLWGateInfrastructureDamageable damage;
        private Image damageProxy;
        private float unitScale, openness;
        private bool nearby, activated, damageResolved;

        internal static DLWThreeSectionGateVisual Build(RectTransform ring, bool horizontal,
            bool slums34, float length, out Graphic aura, out Image body)
        {
            // Invisible compatibility handles retain the existing infrastructure damage/tint API.
            var proxy = new GameObject("GateDamageState", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            proxy.transform.SetParent(ring, false);
            body = proxy.GetComponent<Image>();
            body.color = Color.white;
            body.raycastTarget = false;
            body.enabled = false;
            var auraObject = new GameObject("GateActivationState", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            auraObject.transform.SetParent(ring, false);
            var auraImage = auraObject.GetComponent<Image>();
            auraImage.raycastTarget = false;
            auraImage.enabled = false;
            aura = auraImage;

            var view = ring.gameObject.AddComponent<DLWThreeSectionGateVisual>();
            view.damageProxy = body;
            view.unitScale = length / 1776f;
            var art = new GameObject("ThreeSectionVectorGate", typeof(RectTransform)).GetComponent<RectTransform>();
            art.SetParent(ring, false);
            art.anchorMin = art.anchorMax = art.pivot = new Vector2(.5f, .5f);
            art.sizeDelta = new Vector2(length, 512f * view.unitScale);
            art.localRotation = horizontal ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f);

            var field = new GameObject("PulsingElectricalLinks", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWThreeSectionGateEnergy)).GetComponent<DLWThreeSectionGateEnergy>();
            field.transform.SetParent(art, false);
            field.rectTransform.anchorMin = Vector2.zero;
            field.rectTransform.anchorMax = Vector2.one;
            field.rectTransform.offsetMin = field.rectTransform.offsetMax = Vector2.zero;
            field.raycastTarget = false;
            field.Configure(view.unitScale);
            view.energy = field;

            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            string theme = slums34 ? "slums34" : "standard";
            for (int i = 0; i < 3; i++)
            {
                string path = "DynastyLegacy/TransitGateV10/gate_" + theme + "_section_" + (i + 1);
                Sprite sprite = global::DownloadedResources.Load<Sprite>(path);
                var rect = new GameObject("GateSection" + (i + 1), typeof(RectTransform), typeof(CanvasRenderer)).GetComponent<RectTransform>();
                rect.SetParent(art, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
                float width = i == 1 ? 720f : 480f;
                rect.sizeDelta = new Vector2(width, 512f) * view.unitScale;
                Graphic graphic;
                if (sprite != null && material != null)
                {
                    var vector = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
                    vector.sprite = sprite;
                    vector.material = material;
                    vector.preserveAspect = false;
                    graphic = vector;
                }
                else
                {
                    var fallback = rect.gameObject.AddComponent<Image>();
                    fallback.sprite = global::DownloadedResources.Load<Sprite>(path + "_fallback");
                    fallback.preserveAspect = false;
                    graphic = fallback;
                    Debug.LogWarning("[DynastyLegacy] Using same-model gate PNG fallback: " + path);
                    if (fallback.sprite == null)
                    {
                        // Explicit visible emergency hull, rather than invisible solid collision.
                        rect.sizeDelta = new Vector2(width, 174f) * view.unitScale;
                        view.baseTints[i] = new Color(.28f, .25f, .23f, 1f);
                        graphic.color = view.baseTints[i];
                        Debug.LogError("[DynastyLegacy] Gate vector and PNG both missing: " + path);
                    }
                }
                graphic.raycastTarget = false;
                view.sections[i] = rect;
                view.graphics[i] = graphic;
                // Collision follows each moving solid; no invisible full-width legacy ring remains.
                var collision = new GameObject("SectionHullCollision", typeof(RectTransform)).GetComponent<RectTransform>();
                collision.SetParent(rect, false);
                collision.anchorMin = collision.anchorMax = collision.pivot = new Vector2(.5f, .5f);
                collision.anchoredPosition = new Vector2(0f, 4f) * view.unitScale;
                collision.sizeDelta = new Vector2(width, 174f) * view.unitScale;
                collision.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, collision.sizeDelta * .5f);
            }
            view.PositionSections();
            return view;
        }

        internal void SetNearby(bool value) { nearby = value; }
        internal void SetActivated(bool value) { activated = value; }

        private void LateUpdate()
        {
            if (!damageResolved)
            {
                damage = GetComponent<DLWGateInfrastructureDamageable>();
                damageResolved = true;
            }
            bool destroyed = damage != null && damage.IsDestroyed;
            float target = (nearby || activated) && !destroyed ? 1f : 0f;
            openness = Mathf.MoveTowards(openness, target, Time.unscaledDeltaTime / 1.5f);
            PositionSections();
            energy.SetOpening(destroyed ? 0f : Mathf.SmoothStep(0f, 1f, openness));
            float health = damage != null && damage.MaximumHealth > 0f
                ? Mathf.Clamp01(damage.CurrentHealth / damage.MaximumHealth) : 1f;
            float shield = damage != null && damage.MaximumShield > 0f
                ? Mathf.Clamp01(damage.CurrentShield / damage.MaximumShield) : health;
            energy.SetIntensity(Mathf.Lerp(.18f, 1f, Mathf.Max(health, shield)) * (activated ? 1.2f : 1f));
            Color tint = damageProxy != null ? damageProxy.color : Color.white;
            for (int i = 0; i < graphics.Length; i++) graphics[i].color = tint * baseTints[i];
        }

        private void PositionSections()
        {
            float travel = Mathf.SmoothStep(0f, 1f, openness) * 350f;
            sections[0].anchoredPosition = new Vector2(264f - travel - 888f, 0f) * unitScale;
            sections[1].anchoredPosition = new Vector2(876f - 888f, 0f) * unitScale;
            sections[2].anchoredPosition = new Vector2(1488f + travel - 888f, 0f) * unitScale;
        }
    }

    // Procedural mesh electricity: no GIF or raster animation in the game.
    internal sealed class DLWThreeSectionGateEnergy : MaskableGraphic
    {
        private float unitScale, opening, nextRefresh, intensity = 1f;
        private readonly Vector2[] points = new Vector2[33];
        internal void Configure(float scale) { unitScale = scale; color = Color.white; }
        internal void SetOpening(float value)
        {
            if (Mathf.Abs(opening - value) > .0001f) { opening = value; SetVerticesDirty(); }
        }
        internal void SetIntensity(float value)
        {
            if (Mathf.Abs(intensity - value) > .0001f) { intensity = value; SetVerticesDirty(); }
        }
        private void Update()
        {
            if (opening <= .001f || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 1f / 24f;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (opening <= .001f) return;
            float t = Time.unscaledTime;
            float travel = 350f * opening;
            for (int gap = 0; gap < 2; gap++)
            {
                float from = gap == 0 ? 504f - travel : 1236f;
                float to = gap == 0 ? 516f : 1248f + travel;
                float pulse = Mathf.Pow(opening, .7f) * intensity * (.72f + .28f * Mathf.Pow((Mathf.Sin(t * 10f + gap * 2f) + 1f) * .5f, 3f));
                for (int arc = 0; arc < 2; arc++)
                {
                    float sign = arc == 0 ? -1f : 1f;
                    for (int k = 0; k <= 32; k++)
                    {
                        float u = k / 32f;
                        float envelope = Mathf.Sin(Mathf.PI * u);
                        float tick = t / .21f;
                        float blend = Mathf.SmoothStep(0f, 1f, tick - Mathf.Floor(tick));
                        float jitter = Mathf.Lerp(Noise(k, Mathf.Floor(tick), gap, arc),
                            Noise(k, Mathf.Floor(tick) + 1f, gap, arc), blend) * 10f * envelope * opening;
                        float y = 4f + sign * (26f + 13f * opening * envelope) + jitter;
                        points[k] = new Vector2(Mathf.Lerp(from, to, u) - 888f, y) * unitScale;
                    }
                    for (int k = 1; k <= 32; k++)
                    {
                        Stroke(vh, points[k - 1], points[k], 13f * unitScale, new Color(.1f, .4f, .9f, .065f * pulse));
                        Stroke(vh, points[k - 1], points[k], 6f * unitScale, new Color(.15f, .6f, 1f, .2f * pulse));
                        Stroke(vh, points[k - 1], points[k], 2.5f * unitScale, new Color(.3f, .8f, 1f, .85f * pulse));
                        Stroke(vh, points[k - 1], points[k], 1f * unitScale, new Color(.85f, .98f, 1f, pulse));
                    }
                    int fork = arc == 0 ? 10 : 21;
                    Vector2 a = points[fork];
                    Vector2 b = a + new Vector2(9f, -sign * 5f) * unitScale;
                    Vector2 c = a + new Vector2(23f, -sign * 15f) * unitScale;
                    Color branch = new Color(.5f, .85f, 1f, .45f * pulse);
                    Stroke(vh, a, b, unitScale, branch);
                    Stroke(vh, b, c, unitScale, branch);
                    int packet = Mathf.Min(28, (int)(Mathf.Repeat(t * .48f + arc * .46f + gap * .17f, 1f) * 29f));
                    for (int k = packet; k < packet + 3; k++)
                        Stroke(vh, points[k], points[k + 1], 2f * unitScale, new Color(.95f, 1f, 1f, pulse));
                }
            }
        }
        private static float Noise(int k, float tick, int gap, int arc)
        {
            float v = Mathf.Sin(k * 12.9898f + tick * 7.31f + gap * 21.1f + arc * 37.7f) * 43758.5453f;
            return (v - Mathf.Floor(v)) * 2f - 1f;
        }
        private static void Stroke(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < .000001f) return;
            Vector2 n = new Vector2(-delta.y, delta.x).normalized * width * .5f;
            int start = vh.currentVertCount;
            vh.AddVert(a - n, color, Vector2.zero); vh.AddVert(a + n, color, Vector2.zero);
            vh.AddVert(b + n, color, Vector2.zero); vh.AddVert(b - n, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
