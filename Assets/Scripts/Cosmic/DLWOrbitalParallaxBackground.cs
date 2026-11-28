using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Shared distant, screen-filling star field for every orbital sector.
    [DisallowMultipleComponent]
    internal sealed class DLWOrbitalParallaxBackground : MonoBehaviour
    {
        private const string TexturePath = DLWOrbitalSceneLayout.SeamlessSpaceBackgroundResourcePath;
        [SerializeField, Range(0f, 0.2f)] private float movementFactor = 0.05f;
        [SerializeField] private Vector2 ambientVelocity = new Vector2(5f, 1f);
        private Vector2 ambientOffset;
        private static readonly Vector2 TileSize = new Vector2(3840f, 2160f);
        private RectTransform world;
        private RectTransform viewport;
        private RectTransform backgroundRect;
        private RawImage background;
        private DLWPlayerCapsuleController player;
        private Material twinkleMaterial;
        private DLWForwardStarfield forwardStars;
        private readonly Vector4[] cometHeads = new Vector4[3];
        private readonly Vector4[] cometTails = new Vector4[3];
        private readonly Vector4[] cometColors = new Vector4[3];
        private readonly Vector2[] cometStarts = new Vector2[3];
        private readonly Vector2[] cometEnds = new Vector2[3];
        private readonly Vector2[] cometBends = new Vector2[3];
        private readonly float[] cometAges = new float[3];
        private readonly float[] cometDurations = new float[3];
        private readonly float[] cometWaits = new float[3];
        private const int TrailPointsPerComet = 13;
        private readonly Vector4[] cometTrailPoints = new Vector4[3 * TrailPointsPerComet];
        private readonly float[] cometTrailSamples = new float[3];
        private static readonly int CometTrailId = Shader.PropertyToID("_CometTrailPoints");
        private static readonly int CometClockId = Shader.PropertyToID("_CometClock");
        private static readonly int CometHeadsId = Shader.PropertyToID("_CometHeads");
        private static readonly int CometTailsId = Shader.PropertyToID("_CometTails");
        private static readonly int CometColorsId = Shader.PropertyToID("_CometColors");
        private static readonly int CometAspectId = Shader.PropertyToID("_CometAspect");

        internal static void Install(RectTransform worldRoot)
        {
            if (worldRoot == null ||
                worldRoot.GetComponent<DLWOrbitalParallaxBackground>() != null)
                return;

            Transform layer = worldRoot.Find("OrbitalWorldBackground");
            RawImage image = layer != null ? layer.GetComponent<RawImage>() : null;
            RectTransform parent = worldRoot.parent as RectTransform;
            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            // Sector 34 uses live, sparse geometry instead of the old texture/comet shader.
            if (worldRoot.gameObject.scene.name == "DLW_ShadowsQuarter" &&
                image != null && parent != null && capsule != null)
            {
                image.texture = Texture2D.whiteTexture;
                image.color = Color.black;
                image.material = null;
                image.raycastTarget = false;
                var forwardRuntime = worldRoot.gameObject.AddComponent<DLWOrbitalParallaxBackground>();
                forwardRuntime.world = worldRoot;
                forwardRuntime.viewport = parent;
                forwardRuntime.backgroundRect = image.rectTransform;
                forwardRuntime.background = image;
                forwardRuntime.player = capsule;
                var starsObject = new GameObject("SlowForwardStars", typeof(RectTransform),
                    typeof(Canvas), typeof(CanvasRenderer), typeof(DLWForwardStarfield));
                var starsRect = (RectTransform)starsObject.transform;
                // Stars belong to the sector, not the screen-cancelled black backdrop.
                starsRect.SetParent(worldRoot, false);
                starsRect.anchorMin = starsRect.anchorMax = new Vector2(0.5f, 0.5f);
                starsRect.pivot = new Vector2(0.5f, 0.5f);
                starsRect.anchoredPosition = Vector2.zero;
                starsRect.sizeDelta = DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldRoot) * 2f;
                starsRect.SetSiblingIndex(image.transform.GetSiblingIndex() + 1);
                // A nested canvas confines per-frame mesh rebuilds to the star layer.
                starsObject.GetComponent<Canvas>().overrideSorting = false;
                forwardRuntime.forwardStars = starsObject.GetComponent<DLWForwardStarfield>();
                forwardRuntime.forwardStars.ConfigureSector(parent);
                forwardRuntime.Refresh();
                return;
            }
            Texture2D sectorTexture = worldRoot.gameObject.scene.name == "DLW_ShadowsQuarter"
                ? global::DownloadedResources.Load<Texture2D>("DynastyLegacy/dlw_slums_space_rust_v4") : null;
            Texture2D texture = sectorTexture != null ? sectorTexture : global::DownloadedResources.Load<Texture2D>(TexturePath);
            if (image == null || parent == null || capsule == null || texture == null)
            {
                Debug.LogWarning("[DynastyLegacy] Orbital parallax unavailable; retaining fallback background.");
                return;
            }

            texture.wrapMode = TextureWrapMode.Repeat;
            image.texture = texture;
            image.raycastTarget = false;
            DLWOrbitalParallaxBackground runtime = worldRoot.gameObject.AddComponent<DLWOrbitalParallaxBackground>();
            runtime.world = worldRoot;
            runtime.viewport = parent;
            runtime.backgroundRect = image.rectTransform;
            runtime.background = image;
            runtime.player = capsule;
            if (sectorTexture != null)
            {
                Shader shader = global::DownloadedResources.Load<Shader>("DynastyLegacy/UI/SlumsStarTwinkle");
                if (shader != null && shader.isSupported)
                {
                    runtime.twinkleMaterial = new Material(shader)
                    {
                        name = "Slums Star Twinkle (Runtime)",
                        hideFlags = HideFlags.HideAndDontSave
                    };
                    image.material = runtime.twinkleMaterial;
                    for (int i = 0; i < 3; i++)
                        runtime.cometWaits[i] = 1f + i * 2.5f;
                }
            }
            runtime.Refresh();
        }

        private void OnDestroy()
        {
            if (forwardStars != null)
                Destroy(forwardStars.gameObject);
            if (twinkleMaterial == null)
                return;
            if (background != null && background.material == twinkleMaterial)
                background.material = null;
            Destroy(twinkleMaterial);
        }

        private void LateUpdate()
        {
            if (forwardStars != null)
            {
                Refresh();
                return;
            }
            // Wrap by one texture period to retain precision during long sessions.
            ambientOffset.x = Mathf.Repeat(ambientOffset.x + ambientVelocity.x * Time.deltaTime, TileSize.x);
            ambientOffset.y = Mathf.Repeat(ambientOffset.y + ambientVelocity.y * Time.deltaTime, TileSize.y);
            Refresh();
            UpdateComets();
        }

        private void UpdateComets()
        {
            if (twinkleMaterial == null || viewport == null)
                return;
            float aspect = Mathf.Max(0.1f, viewport.rect.width / Mathf.Max(1f, viewport.rect.height));
            for (int i = 0; i < 3; i++)
            {
                if (cometWaits[i] > 0f)
                {
                    cometWaits[i] -= Time.deltaTime;
                    cometHeads[i] = Vector4.zero;
                    if (cometWaits[i] > 0f)
                        continue;
                    int side = Random.Range(0, 4);
                    float entry = Random.Range(0.1f, 0.9f);
                    float exit = Random.Range(0.1f, 0.9f);
                    cometStarts[i] = side < 2 ? new Vector2(side == 0 ? -0.4f : 1.4f, entry)
                        : new Vector2(entry, side == 2 ? -0.4f : 1.4f);
                    cometEnds[i] = side < 2 ? new Vector2(side == 0 ? 1.4f : -0.4f, exit)
                        : new Vector2(exit, side == 2 ? 1.4f : -0.4f);
                    cometAges[i] = 0f;
                    cometTrailSamples[i] = 0f;
                    for (int p = 0; p < TrailPointsPerComet; p++)
                        cometTrailPoints[i * TrailPointsPerComet + p] = Vector4.zero;
                    cometDurations[i] = Random.Range(32f, 48f);
                    Vector2 chord = cometEnds[i] - cometStarts[i];
                    chord.x *= aspect;
                    Vector2 normal = new Vector2(-chord.y, chord.x).normalized;
                    float bend = Random.Range(0.22f, 0.45f) * (Random.value < 0.5f ? -1f : 1f);
                    cometBends[i] = new Vector2(normal.x / aspect, normal.y) * bend;
                    // Restrained ice, teal, lavender and warm dust rather than neon HSV.
                    Color tint;
                    switch (Random.Range(0, 4))
                    {
                        case 0: tint = new Color(0.68f, 0.82f, 1f); break;
                        case 1: tint = new Color(0.62f, 0.91f, 0.84f); break;
                        case 2: tint = new Color(0.82f, 0.76f, 1f); break;
                        default: tint = new Color(1f, 0.82f, 0.63f); break;
                    }
                    cometColors[i] = new Vector4(tint.r, tint.g, tint.b, 1f);
                    cometTails[i] = new Vector4(0f, 0f, Random.Range(0.12f, 0.24f), Random.Range(0.0012f, 0.0022f));
                }
                cometAges[i] += Time.deltaTime;
                float progress = cometAges[i] / cometDurations[i];
                if (progress >= 1f)
                {
                    cometHeads[i] = Vector4.zero;
                    cometWaits[i] = Random.Range(4f, 12f);
                    continue;
                }
                // A smooth arc with fixed endpoints and a distinct bend per flight.
                Vector2 head = Vector2.Lerp(cometStarts[i], cometEnds[i], progress)
                    + cometBends[i] * (4f * progress * (1f - progress));
                Vector2 direction = cometEnds[i] - cometStarts[i]
                    + cometBends[i] * (4f * (1f - 2f * progress));
                direction.x *= aspect;
                direction.Normalize();
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(progress * 12f))
                    * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - progress) * 12f));
                cometHeads[i] = new Vector4(head.x, head.y, fade, cometAges[i]);
                cometTails[i] = new Vector4(direction.x, direction.y, cometTails[i].z, cometTails[i].w);
                int trailOffset = i * TrailPointsPerComet;
                cometTrailSamples[i] -= Time.deltaTime;
                if (cometTrailSamples[i] <= 0f)
                {
                    for (int p = TrailPointsPerComet - 1; p > 0; p--)
                        cometTrailPoints[trailOffset + p] = cometTrailPoints[trailOffset + p - 1];
                    cometTrailSamples[i] = 0.1f;
                }
                // Point zero follows the nucleus; older points remain where deposited.
                cometTrailPoints[trailOffset] = new Vector4(head.x, head.y, Time.time, 1f);
            }
            twinkleMaterial.SetFloat(CometAspectId, aspect);
            twinkleMaterial.SetVectorArray(CometHeadsId, cometHeads);
            twinkleMaterial.SetVectorArray(CometTailsId, cometTails);
            twinkleMaterial.SetVectorArray(CometColorsId, cometColors);
            twinkleMaterial.SetVectorArray(CometTrailId, cometTrailPoints);
            twinkleMaterial.SetFloat(CometClockId, Time.time);
        }

        private void Refresh()
        {
            if (world == null || viewport == null || background == null || player == null)
                return;

            // Cancel the world's camera translation and zoom. The existing child
            // order keeps this below ice, stations and ships, including map overlays.
            Vector3 scale = world.localScale;
            if (Mathf.Abs(scale.x) < 0.0001f || Mathf.Abs(scale.y) < 0.0001f)
                return;
            Vector3 center = world.InverseTransformPoint(viewport.TransformPoint(viewport.rect.center));
            Vector3 inverseScale = new Vector3(1f / scale.x, 1f / scale.y, 1f);
            Vector2 size = viewport.rect.size + Vector2.one * 4f;
            if (backgroundRect.localPosition != center)
                backgroundRect.localPosition = center;
            if (backgroundRect.localScale != inverseScale)
                backgroundRect.localScale = inverseScale;
            if (backgroundRect.sizeDelta != size)
                backgroundRect.sizeDelta = size;

            if (forwardStars != null)
                return;

            // Increasing sampled U/V moves the visible stars left/down.
            // Flight parallax remains absolute; ambient motion is independent of flight.
            // Subtracting the offset moves visible stars in ambientVelocity's direction.
            Vector2 position = player.CurrentPosition * movementFactor - ambientOffset;
            Vector2 extent = new Vector2(size.x / TileSize.x, size.y / TileSize.y);
            Rect uv = new Rect(
                Mathf.Repeat(position.x / TileSize.x - extent.x * 0.5f, 1f),
                Mathf.Repeat(position.y / TileSize.y - extent.y * 0.5f, 1f),
                extent.x, extent.y);
            if (background.uvRect != uv)
                background.uvRect = uv;
        }
    }
}
