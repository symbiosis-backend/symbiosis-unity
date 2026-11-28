using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Sector 34 only. One bounded UI mesh, no per-star GameObjects or fragment loops.
    [DisallowMultipleComponent]
    internal sealed class DLWForwardStarfield : MaskableGraphic
    {
        internal const int StarCount = 4200;
        internal const int MaximumVisibleStars = 800;
        internal const float CycleSeconds = 108f;
        internal const float TrailStart = 0.94f;
        private const float LoadingFlightCycleSeconds = 78f / 1.55f;
        private struct Star
        {
            internal Vector2 position;
            internal float phase, size;
            internal Color tint;
        }

        private Star[] stars;
        private Texture2D pointTexture;
        private float clock;
        private RectTransform view;
        private bool loadingFlight;
        internal void ConfigureSector(RectTransform viewport)
        {
            loadingFlight = false;
            view = viewport;
            SetVerticesDirty();
        }

        // Loader-only presentation: preserve Sector 34's quiet edge-only traces while
        // making a restrained forward-flight cue readable behind a static download UI.
        internal void ConfigureLoadingFlight(RectTransform viewport)
        {
            loadingFlight = true;
            view = viewport;
            SetVerticesDirty();
        }

        private float ProjectionScale => view != null
            ? Mathf.Max(1f, rectTransform.rect.height / Mathf.Max(1f, view.rect.height)) : 1f;
        public override Texture mainTexture => pointTexture != null ? pointTexture : Texture2D.whiteTexture;

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = false;
            color = Color.white;
            var random = new System.Random(340427);
            stars = new Star[StarCount];
            for (int i = 0; i < stars.Length; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float radius = Mathf.Sqrt(Mathf.Lerp(0.25f, 28f, (float)random.NextDouble()));
                stars[i] = new Star
                {
                    position = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.75f),
                    phase = (float)random.NextDouble(),
                    size = Mathf.Lerp(0.65f, 1.15f, (float)random.NextDouble()),
                    tint = i % 5 == 0 ? new Color(1f, 0.95f, 0.88f) : new Color(0.93f, 0.95f, 1f)
                };
            }
            // Small shared soft point; fractional vertex positions give smooth slow motion.
            pointTexture = new Texture2D(32, 32, TextureFormat.RGBA32, true)
            {
                name = "Sector34 Soft Star (Runtime)",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float dx = (x + 0.5f - 16f) / 16f;
                float dy = (y + 0.5f - 16f) / 16f;
                float alpha = Mathf.Exp(-5f * (dx * dx + dy * dy)) *
                    (1f - Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(0.65f, 1f, Mathf.Sqrt(dx * dx + dy * dy))));
                pixels[y * 32 + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            pointTexture.SetPixels32(pixels);
            pointTexture.Apply(true, true);
        }

        private void Update()
        {
            if (canvasRenderer.cull || Time.deltaTime <= 0f)
                return;
            // A sector-sized field must not multiply the approved local drift speed.
            float cycleSeconds = loadingFlight ? LoadingFlightCycleSeconds : CycleSeconds;
            clock = Mathf.Repeat(clock + Time.deltaTime / ProjectionScale, cycleSeconds);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (stars == null)
                return;
            Rect rect = rectTransform.rect;
            if (rect.width < 1f || rect.height < 1f)
                return;
            Rect visible = rect;
            if (view != null)
            {
                Vector3 lower = rectTransform.InverseTransformPoint(view.TransformPoint(view.rect.min));
                Vector3 upper = rectTransform.InverseTransformPoint(view.TransformPoint(view.rect.max));
                visible = Rect.MinMaxRect(lower.x, lower.y, upper.x, upper.y);
            }
            float halfWidth = visible.width * 0.5f, halfHeight = visible.height * 0.5f;
            if (halfWidth < 0.01f || halfHeight < 0.01f)
                return;
            float units = (view != null ? view.rect.height : 1080f) / 720f;
            // A subpixel Gaussian core aliases while crossing pixel centres, even
            // without a twinkle animation. Keep a soft footprint in physical pixels.
            float canvasScale = canvas != null ? Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor) : 1f;
            if (canvas != null)
                canvasScale *= Mathf.Max(0.01f, Mathf.Abs(rectTransform.lossyScale.y /
                    canvas.rootCanvas.transform.lossyScale.y));
            float minimumRadius = 2.25f / canvasScale;
            float focal = rect.height * (430f / 720f);
            float animationCycle = loadingFlight ? LoadingFlightCycleSeconds : CycleSeconds;
            int visibleStars = 0;
            for (int i = 0; i < stars.Length; i++)
            {
                Star star = stars[i];
                float age = Mathf.Repeat(star.phase + clock / animationCycle, 1f);
                float depth = 13f * (1f - age) + 0.14f;
                Vector2 offset = star.position * (focal / depth);
                Vector2 head = rect.center + offset;
                Vector2 screenOffset = head - visible.center;
                // Rectangular boundary, so top/bottom behave exactly like left/right.
                float edge = Mathf.Max(Mathf.Abs(screenOffset.x) / halfWidth, Mathf.Abs(screenOffset.y) / halfHeight);
                if (edge > 1.015f)
                    continue;
                // Only birth/exit fades: no brightness ramp, pulses or colour cycling.
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.18f)) *
                              (loadingFlight ? 0.57f : 0.38f);
                float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.995f, 1.015f, edge));
                Color tint = star.tint;
                tint.a = alpha * fadeOut;
                float radius = Mathf.Max(minimumRadius,
                    Mathf.Clamp((0.32f + 1.65f / depth) * star.size, 0.5f, 2.2f) * units);
                // No trail whatsoever through the central 94% of the screen.
                float trailStart = loadingFlight ? 0.62f : TrailStart;
                float trail = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(trailStart, 1f, edge));
                if (trail > 0f && offset.sqrMagnitude > 0.01f)
                {
                    Vector2 direction = offset.normalized;
                    float maximumLength = loadingFlight ? 52f : 10f;
                    float length = Mathf.Min(maximumLength * units, offset.magnitude * (loadingFlight ? 0.07f : 0.012f)) * trail;
                    Vector2 normal = new Vector2(-direction.y, direction.x) * radius * (loadingFlight ? 0.65f : 0.35f);
                    // Clip against the viewport edge while motion remains sector-relative.
                    float allowedLength = length;
                    if (Mathf.Abs(screenOffset.x) / halfWidth >= Mathf.Abs(screenOffset.y) / halfHeight)
                    {
                        float outward = Mathf.Sign(screenOffset.x) * direction.x;
                        float clearance = Mathf.Abs(screenOffset.x) - trailStart * halfWidth - Mathf.Abs(normal.x);
                        allowedLength = outward > 0f ? Mathf.Max(0f, clearance / outward) : 0f;
                    }
                    else
                    {
                        float outward = Mathf.Sign(screenOffset.y) * direction.y;
                        float clearance = Mathf.Abs(screenOffset.y) - trailStart * halfHeight - Mathf.Abs(normal.y);
                        allowedLength = outward > 0f ? Mathf.Max(0f, clearance / outward) : 0f;
                    }
                    length = Mathf.Min(length, allowedLength);
                    Vector2 tail = head - direction * length;
                    Color tailTint = tint;
                    tailTint.a = 0f;
                    Color headTint = tint;
                    headTint.a *= (loadingFlight ? 0.68f : 0.45f) * trail;
                    if (length > 0.01f * units)
                        Quad(mesh, tail - normal, tail + normal, head + normal, head - normal,
                            tailTint, tailTint, headTint, headTint, true);
                }
                Quad(mesh, head + new Vector2(-radius, -radius), head + new Vector2(-radius, radius),
                    head + new Vector2(radius, radius), head + new Vector2(radius, -radius),
                    tint, tint, tint, tint, false);
                if (++visibleStars >= MaximumVisibleStars)
                    break;
            }
        }

        private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
            Color ca, Color cb, Color cc, Color cd, bool solid)
        {
            int start = mesh.currentVertCount;
            Vector2 center = new Vector2(0.5f, 0.5f);
            mesh.AddVert(a, ca, solid ? center : Vector2.zero);
            mesh.AddVert(b, cb, solid ? center : Vector2.up);
            mesh.AddVert(c, cc, solid ? center : Vector2.one);
            mesh.AddVert(d, cd, solid ? center : Vector2.right);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        protected override void OnDestroy()
        {
            if (pointTexture != null)
                Destroy(pointTexture);
            base.OnDestroy();
        }
    }
}
