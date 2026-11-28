using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Code-created presentation for Asya's authored collector v10. The active
    /// ship ID and server collection result remain owned by the existing runtimes.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWAsyaCollectorV10Visual : MonoBehaviour
    {
        private const string LayerResourcePath = "DynastyLegacy/AsyaCollectorV10";
        private const string VectorMaterialPath = "DynastyLegacy/Materials/dlw_station_vector_ui";
        private const int ExpectedLayerCount = 23;
        private const float SvgWidth = 800f;
        private const float SvgHeight = 1200f;
        private static readonly Vector2 ArtworkSize = new Vector2(158f * SvgWidth / SvgHeight, 158f);

        private enum CollectionPhase { Idle, Approach, Close, Carry, Load, AwaitResult, Return }

        private RectTransform vectorRoot;
        private Image fallbackBody;
        private CanvasGroup canvasGroup;
        private DLWVectorStationGraphic[] graphics;
        private RectTransform flames, propulsion;
        private RectTransform leftLower, leftFore, leftHand, leftFingerA, leftFingerB;
        private RectTransform rightLower, rightFore, rightHand, rightFingerA, rightFingerB;
        private DLWAsyaCollectorCableGraphic leftCable, rightCable;
        private RectTransform cargoClip;
        private Image cargoProxy;
        private CollectionPhase collectionPhase;
        private float collectionTime;
        private float engineExtension;
        private bool engineThrustActive;
        private float travelFold;
        private float lastTractorPreparation = float.NegativeInfinity;
        private float tractorPreparation;
        private float approachStartX, approachStartY, approachStartClose, approachStartTurn;
        private float currentWristTurn, returnStartTurn;
        private Vector2 cargoStartSvg;
        private Vector2 cargoStartSize;
        private float currentWristX = 268f, currentWristY = 140f, currentClose;
        private float returnStartX, returnStartY, returnStartClose;
        private bool selected;

        internal bool IsOperational { get; private set; }
        internal bool IsSelected => selected && IsOperational;
        internal bool IsCollectionBusy => collectionPhase != CollectionPhase.Idle;
        internal bool IsReadyForServerRequest => collectionPhase == CollectionPhase.AwaitResult;
        internal bool CanBeginCollection => IsSelected && collectionPhase == CollectionPhase.Idle;

        internal static DLWAsyaCollectorV10Visual TryCreate(RectTransform vesselRoot, Image fallback)
        {
            if (vesselRoot == null || fallback == null) return null;
            Sprite[] layers = global::DownloadedResources.LoadAll<Sprite>(LayerResourcePath);
            Material material = global::DownloadedResources.Load<Material>(VectorMaterialPath);
            if (layers == null || layers.Length != ExpectedLayerCount || material == null) return null;
            Array.Sort(layers, (left, right) => string.CompareOrdinal(left.name, right.name));
            for (int index = 0; index < layers.Length; index++)
            {
                string prefix = "asya_collector_v10_layer_" + index.ToString("D3") + "_";
                if (layers[index] == null || !layers[index].name.StartsWith(prefix, StringComparison.Ordinal))
                    return null;
            }

            var runtime = vesselRoot.gameObject.AddComponent<DLWAsyaCollectorV10Visual>();
            runtime.fallbackBody = fallback;
            runtime.Build(vesselRoot, layers, material);
            runtime.IsOperational = runtime.graphics != null && runtime.graphics.Length == ExpectedLayerCount;
            runtime.SetSelected(false);
            return runtime.IsOperational ? runtime : null;
        }

        private void Build(RectTransform vesselRoot, Sprite[] layers, Material material)
        {
            vectorRoot = new GameObject("AsyaCollectorVectorV10", typeof(RectTransform), typeof(CanvasGroup))
                .GetComponent<RectTransform>();
            vectorRoot.SetParent(vesselRoot, false);
            vectorRoot.anchorMin = vectorRoot.anchorMax = vectorRoot.pivot = new Vector2(.5f, .5f);
            vectorRoot.anchoredPosition = Vector2.zero;
            vectorRoot.sizeDelta = ArtworkSize;
            canvasGroup = vectorRoot.GetComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            graphics = new DLWVectorStationGraphic[layers.Length];
            for (int index = 0; index < layers.Length; index++)
            {
                RectTransform layer = CreateLayer(vectorRoot, layers[index], material, index);
                switch (index)
                {
                    case 0: flames = layer; break;
                    case 1: propulsion = layer; CreateCables(); break;
                    case 2: leftLower = layer; break;
                    case 3: leftFore = layer; break;
                    case 4: leftHand = layer; break;
                    case 5: leftFingerA = layer; break;
                    case 6: leftFingerB = layer; break;
                    case 7: rightLower = layer; break;
                    case 8: rightFore = layer; break;
                    case 9: rightHand = layer; break;
                    case 10: rightFingerA = layer; break;
                    case 11: rightFingerB = layer; break;
                    case 18: CreateCargoProxy(); break;
                }
            }

            ConfigurePivot(leftLower, SvgPoint(273f, 365f));
            ConfigurePivot(leftFore, SvgPoint(205f, 245f));
            ConfigurePivot(leftHand, SvgPoint(268f, 140f));
            ConfigurePivot(leftFingerA, SvgPoint(293f, 129f));
            ConfigurePivot(leftFingerB, SvgPoint(293f, 170f));
            ConfigurePivot(rightLower, SvgPoint(540f, 365f));
            ConfigurePivot(rightFore, SvgPoint(608f, 245f));
            ConfigurePivot(rightHand, SvgPoint(545f, 140f));
            ConfigurePivot(rightFingerA, SvgPoint(520f, 129f));
            ConfigurePivot(rightFingerB, SvgPoint(520f, 170f));
            ApplyArmPose(268f, 140f, 0f);
            ApplyEngine(false, 0f, 0f);
        }

        private RectTransform CreateLayer(RectTransform parent, Sprite sprite, Material material, int index)
        {
            RectTransform layer = new GameObject("Vector_" + sprite.name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(.5f, .5f);
            layer.anchoredPosition = Vector2.zero;
            layer.sizeDelta = ArtworkSize;
            var graphic = layer.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite;
            graphic.material = material;
            graphic.color = Color.white;
            graphic.preserveAspect = false;
            graphic.raycastTarget = false;
            graphics[index] = graphic;
            return layer;
        }

        private void CreateCables()
        {
            leftCable = CreateCable("AsyaCableLeft", false);
            rightCable = CreateCable("AsyaCableRight", true);
        }

        private DLWAsyaCollectorCableGraphic CreateCable(string name, bool mirrored)
        {
            var cable = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWAsyaCollectorCableGraphic)).GetComponent<DLWAsyaCollectorCableGraphic>();
            RectTransform rect = cable.rectTransform;
            rect.SetParent(vectorRoot, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = ArtworkSize;
            cable.raycastTarget = false;
            cable.Configure(mirrored, ArtworkSize);
            return cable;
        }

        private void CreateCargoProxy()
        {
            cargoClip = new GameObject("AsyaCargoEntryClip", typeof(RectTransform), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            cargoClip.SetParent(vectorRoot, false);
            cargoClip.anchorMin = new Vector2(0f, 1f);
            cargoClip.anchorMax = new Vector2(1f, 1f);
            cargoClip.pivot = new Vector2(.5f, 1f);
            cargoClip.anchoredPosition = Vector2.zero;
            cargoClip.sizeDelta = new Vector2(0f, ArtworkSize.y * 365f / SvgHeight);
            cargoProxy = new GameObject("AsyaCollectedScrapProxy", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            cargoProxy.rectTransform.SetParent(cargoClip, false);
            cargoProxy.rectTransform.anchorMin = cargoProxy.rectTransform.anchorMax = new Vector2(.5f, 1f);
            cargoProxy.rectTransform.pivot = new Vector2(.5f, .5f);
            cargoProxy.preserveAspect = true;
            cargoProxy.raycastTarget = false;
            cargoProxy.color = new Color(1.12f, 1.08f, .98f, 1f);
            cargoProxy.enabled = false;
        }

        internal void SetSelected(bool value)
        {
            selected = value && IsOperational;
            if (vectorRoot != null) vectorRoot.gameObject.SetActive(selected);
            if (!selected) ResetCollection();
        }

        internal void SetStealth(bool active)
        {
            if (canvasGroup != null) canvasGroup.alpha = active ? .2f : 1f;
        }

        internal void TickMotion(bool moving, float speedFraction, float deltaTime)
        {
            if (!IsSelected) return;
            float dt = Mathf.Clamp(deltaTime, 0f, .05f);
            engineThrustActive = moving;
            engineExtension = Damp(engineExtension, moving ? 1f : 0f, 6f, dt);
            ApplyEngine(moving, Mathf.Clamp01(speedFraction), engineExtension);
            bool preparing = Time.unscaledTime - lastTractorPreparation < .15f;
            travelFold = Damp(travelFold, moving && !preparing && collectionPhase == CollectionPhase.Idle ? 1f : 0f, 12f, dt);
            if (collectionPhase == CollectionPhase.Idle)
            {
                float ready = preparing ? tractorPreparation : 0f;
                float idle = !moving && !preparing ? 1f - travelFold : 0f;
                float idlePhase = Time.unscaledTime * .85f;
                ApplyArmPose(Mathf.Lerp(Mathf.Lerp(268f, 210f, travelFold), 300f, ready),
                    Mathf.Lerp(Mathf.Lerp(140f, 330f, travelFold), 140f, ready) + Mathf.Cos(idlePhase) * 2f * idle,
                    Mathf.Lerp(.9f * travelFold, 0f, ready) + (.035f + .015f * Mathf.Sin(idlePhase)) * idle,
                    90f * travelFold * (1f - ready) + Mathf.Sin(idlePhase * .7f) * 1.2f * idle);
            }
            TickCollection(dt);
        }

        internal void PrepareForTractor(float remainingDistance)
        {
            if (!CanBeginCollection) return;
            lastTractorPreparation = Time.unscaledTime;
            tractorPreparation = Smooth01(1f - Mathf.Clamp01((remainingDistance - 12f) / 200f));
        }

        internal bool TryBeginCollection(Sprite scrapSprite, Vector3 targetWorldPosition, Vector2 targetWorldSize)
        {
            if (!CanBeginCollection || scrapSprite == null || vectorRoot == null || cargoProxy == null) return false;
            Vector2 local = vectorRoot.InverseTransformPoint(targetWorldPosition);
            cargoStartSvg = new Vector2(
                Mathf.Clamp((local.x / ArtworkSize.x + .5f) * SvgWidth, 40f, 760f),
                Mathf.Clamp((.5f - local.y / ArtworkSize.y) * SvgHeight, -180f, 300f));
            cargoStartSize = new Vector2(
                Mathf.Clamp(targetWorldSize.x, ArtworkSize.x * .08f, ArtworkSize.x * .55f),
                Mathf.Clamp(targetWorldSize.y, ArtworkSize.y * .035f, ArtworkSize.y * .35f));
            cargoProxy.sprite = scrapSprite;
            cargoProxy.enabled = true;
            approachStartX = currentWristX;
            approachStartY = currentWristY;
            approachStartClose = currentClose;
            approachStartTurn = currentWristTurn;
            collectionPhase = CollectionPhase.Approach;
            collectionTime = 0f;
            SetCargo(cargoStartSvg, cargoStartSize);
            return true;
        }

        internal bool TryGetCollectionApproachWorldPosition(out Vector3 worldPosition)
        {
            worldPosition = default;
            if (!IsSelected || vectorRoot == null) return false;
            Vector2 local = new Vector2((406.5f / SvgWidth - .5f) * ArtworkSize.x,
                (.5f - 80f / SvgHeight) * ArtworkSize.y);
            worldPosition = vectorRoot.TransformPoint(local);
            return true;
        }

        internal bool TryGetTractorEmitterWorldPosition(out Vector3 worldPosition)
        {
            worldPosition = default;
            if (!IsSelected || vectorRoot == null) return false;
            worldPosition = vectorRoot.TransformPoint(new Vector2(0f, (.5f - 300f / SvgHeight) * ArtworkSize.y));
            return true;
        }

        internal bool TryGetEngineExhaustWorldPositions(out Vector3 left, out Vector3 right)
        {
            left = right = default;
            if (!IsSelected || !engineThrustActive || vectorRoot == null) return false;
            float svgY = 1126f - 100f * (1f - engineExtension);
            float y = (.5f - svgY / SvgHeight) * ArtworkSize.y;
            left = vectorRoot.TransformPoint(new Vector2((287f / SvgWidth - .5f) * ArtworkSize.x, y));
            right = vectorRoot.TransformPoint(new Vector2((527f / SvgWidth - .5f) * ArtworkSize.x, y));
            return true;
        }

        internal void ResolveCollection(bool success)
        {
            if (collectionPhase != CollectionPhase.AwaitResult) return;
            if (cargoProxy != null) cargoProxy.enabled = false;
            BeginReturn();
        }

        internal void CancelCollection()
        {
            if (collectionPhase == CollectionPhase.Idle || collectionPhase == CollectionPhase.Return) return;
            if (cargoProxy != null) cargoProxy.enabled = false;
            BeginReturn();
        }

        private void TickCollection(float deltaTime)
        {
            if (collectionPhase == CollectionPhase.Idle || collectionPhase == CollectionPhase.AwaitResult) return;
            collectionTime += deltaTime;
            Vector2 authoredSize = new Vector2(ArtworkSize.x * 64f / SvgWidth, ArtworkSize.y * 42f / SvgHeight);
            switch (collectionPhase)
            {
                case CollectionPhase.Approach:
                {
                    float t = Smooth01(collectionTime / .06f);
                    ApplyArmPose(Mathf.Lerp(approachStartX, 300f, t), Mathf.Lerp(approachStartY, 140f, t),
                        Mathf.Lerp(approachStartClose, 0f, t), Mathf.Lerp(approachStartTurn, 0f, t));
                    SetCargo(Vector2.Lerp(cargoStartSvg, new Vector2(406.5f, 145f), t),
                        Vector2.Lerp(cargoStartSize, authoredSize, t));
                    if (t >= 1f) Advance(CollectionPhase.Close);
                    break;
                }
                case CollectionPhase.Close:
                {
                    float t = Smooth01(collectionTime / .13f);
                    ApplyArmPose(300f, 140f, t);
                    SetCargo(new Vector2(406.5f, 145f), authoredSize);
                    if (t >= 1f) Advance(CollectionPhase.Carry);
                    break;
                }
                case CollectionPhase.Carry:
                {
                    float t = Smooth01(collectionTime / .34f);
                    float y = Mathf.Lerp(140f, 270f, t);
                    ApplyArmPose(300f, y, 1f);
                    SetCargo(new Vector2(406.5f, Mathf.Lerp(145f, 275f, t)), authoredSize);
                    if (t >= 1f) Advance(CollectionPhase.Load);
                    break;
                }
                case CollectionPhase.Load:
                {
                    float t = Smooth01(collectionTime / .22f);
                    float grip = 1f - Smooth01((t - .25f) / .65f);
                    ApplyArmPose(300f, 270f, grip);
                    SetCargo(new Vector2(406.5f, Mathf.Lerp(275f, 405f, t)), authoredSize);
                    if (t >= 1f) Advance(CollectionPhase.AwaitResult);
                    break;
                }
                case CollectionPhase.Return:
                {
                    float t = Smooth01(collectionTime / .30f);
                    ApplyArmPose(Mathf.Lerp(returnStartX, 268f, t), Mathf.Lerp(returnStartY, 140f, t),
                        Mathf.Lerp(returnStartClose, 0f, t), Mathf.Lerp(returnStartTurn, 0f, t));
                    if (t >= 1f) ResetCollection();
                    break;
                }
            }
        }

        private void Advance(CollectionPhase phase)
        {
            collectionPhase = phase;
            collectionTime = 0f;
        }

        private void BeginReturn()
        {
            returnStartX = currentWristX;
            returnStartY = currentWristY;
            returnStartClose = currentClose;
            returnStartTurn = currentWristTurn;
            collectionPhase = CollectionPhase.Return;
            collectionTime = 0f;
        }

        private void ResetCollection()
        {
            collectionPhase = CollectionPhase.Idle;
            collectionTime = 0f;
            if (cargoProxy != null) cargoProxy.enabled = false;
            ApplyArmPose(268f, 140f, 0f);
        }

        private void ApplyEngine(bool moving, float speedFraction, float extension)
        {
            float localY = ArtworkSize.y * 100f / SvgHeight * (1f - extension);
            if (propulsion != null) propulsion.anchoredPosition = new Vector2(0f, localY);
            if (flames != null) flames.anchoredPosition = new Vector2(0f, localY);
            if (graphics != null && graphics.Length > 0 && graphics[0] != null)
            {
                Color color = graphics[0].color;
                color.a = moving ? Mathf.Lerp(.08f, .24f, speedFraction) : 0f;
                graphics[0].color = color;
            }
        }

        private void ApplyArmPose(float wristX, float wristY, float close, float wristTurn = 0f)
        {
            currentWristX = wristX;
            currentWristY = wristY;
            currentClose = close;
            currentWristTurn = wristTurn;
            const float shoulderX = 273f, shoulderY = 365f;
            float lowerLength = Mathf.Sqrt(68f * 68f + 120f * 120f);
            float foreLength = Mathf.Sqrt(63f * 63f + 105f * 105f);
            float dx = wristX - shoulderX;
            float dy = wristY - shoulderY;
            float distance = Mathf.Max(.001f, Mathf.Sqrt(dx * dx + dy * dy));
            float direction = Mathf.Atan2(dy, dx);
            float cosine = Mathf.Clamp((lowerLength * lowerLength + distance * distance - foreLength * foreLength) /
                (2f * lowerLength * distance), -1f, 1f);
            float outward = Mathf.Acos(cosine);
            float elbowX = shoulderX + lowerLength * Mathf.Cos(direction - outward);
            float elbowY = shoulderY + lowerLength * Mathf.Sin(direction - outward);
            float lowerAngle = (Mathf.Atan2(elbowY - shoulderY, elbowX - shoulderX) - Mathf.Atan2(-120f, -68f)) * Mathf.Rad2Deg;
            float foreAngle = (Mathf.Atan2(wristY - elbowY, wristX - elbowX) - Mathf.Atan2(-105f, 63f)) * Mathf.Rad2Deg;

            SetRotation(leftLower, -lowerAngle);
            SetRotation(rightLower, lowerAngle);
            SetPose(leftFore, new Vector2((elbowX - 205f) * ArtworkSize.x / SvgWidth,
                -(elbowY - 245f) * ArtworkSize.y / SvgHeight), -foreAngle);
            SetPose(rightFore, new Vector2(-(elbowX - 205f) * ArtworkSize.x / SvgWidth,
                -(elbowY - 245f) * ArtworkSize.y / SvgHeight), foreAngle);
            Vector2 leftWristOffset = new Vector2((wristX - 268f) * ArtworkSize.x / SvgWidth,
                -(wristY - 140f) * ArtworkSize.y / SvgHeight);
            Vector2 rightWristOffset = new Vector2(-leftWristOffset.x, leftWristOffset.y);
            SetPose(leftHand, leftWristOffset, wristTurn);
            SetPose(rightHand, rightWristOffset, -wristTurn);
            Vector2 fingerA = new Vector2(25f * ArtworkSize.x / SvgWidth, 11f * ArtworkSize.y / SvgHeight);
            Vector2 fingerB = new Vector2(25f * ArtworkSize.x / SvgWidth, -30f * ArtworkSize.y / SvgHeight);
            SetPose(leftFingerA, leftWristOffset + TurnOffset(fingerA, wristTurn), wristTurn - 15f * close);
            SetPose(leftFingerB, leftWristOffset + TurnOffset(fingerB, wristTurn), wristTurn + 15f * close);
            fingerA.x = -fingerA.x;
            fingerB.x = -fingerB.x;
            SetPose(rightFingerA, rightWristOffset + TurnOffset(fingerA, -wristTurn), -wristTurn + 15f * close);
            SetPose(rightFingerB, rightWristOffset + TurnOffset(fingerB, -wristTurn), -wristTurn - 15f * close);
            leftCable?.SetPose(elbowX, elbowY, wristX, wristY);
            rightCable?.SetPose(elbowX, elbowY, wristX, wristY);
        }

        private static Vector2 TurnOffset(Vector2 offset, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(angle), sn = Mathf.Sin(angle);
            return new Vector2(c * offset.x - sn * offset.y, sn * offset.x + c * offset.y) - offset;
        }

        private void SetCargo(Vector2 svgPosition, Vector2 size)
        {
            if (cargoProxy == null) return;
            cargoProxy.rectTransform.anchoredPosition = new Vector2(
                (svgPosition.x / SvgWidth - .5f) * ArtworkSize.x,
                -svgPosition.y / SvgHeight * ArtworkSize.y);
            cargoProxy.rectTransform.sizeDelta = size;
        }

        private static void SetRotation(RectTransform rect, float angle)
        {
            if (rect != null) rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static void SetPose(RectTransform rect, Vector2 position, float angle)
        {
            if (rect == null) return;
            rect.anchoredPosition = position;
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static Vector2 SvgPoint(float x, float y) => new Vector2(x / SvgWidth, 1f - y / SvgHeight);

        private static void ConfigurePivot(RectTransform layer, Vector2 pivot)
        {
            if (layer == null) return;
            layer.anchorMin = layer.anchorMax = layer.pivot = pivot;
            layer.anchoredPosition = Vector2.zero;
            layer.sizeDelta = ArtworkSize;
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private static float Damp(float value, float target, float rate, float deltaTime) =>
            value + (target - value) * (1f - Mathf.Exp(-rate * deltaTime));
    }

    internal sealed class DLWAsyaCollectorCableGraphic : MaskableGraphic
    {
        private bool mirrored;
        private Vector2 artworkSize;
        private float elbowX = 205f, elbowY = 245f, wristX = 268f, wristY = 140f;

        internal void Configure(bool mirror, Vector2 size)
        {
            mirrored = mirror;
            artworkSize = size;
            color = Color.white;
            SetVerticesDirty();
        }

        internal void SetPose(float nextElbowX, float nextElbowY, float nextWristX, float nextWristY)
        {
            elbowX = nextElbowX;
            elbowY = nextElbowY;
            wristX = nextWristX;
            wristY = nextWristY;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            Vector2 p0 = new Vector2(259f, 365f);
            Vector2 p1 = new Vector2(elbowX - 40f, elbowY + 45f);
            Vector2 p2 = new Vector2(elbowX - 16f, elbowY);
            Vector2 p3 = new Vector2(elbowX - 5f, elbowY - 45f);
            Vector2 p4 = new Vector2(wristX - 15f, wristY + 17f);
            Vector2[] points = new Vector2[17];
            for (int index = 0; index <= 8; index++) points[index] = Quadratic(p0, p1, p2, index / 8f);
            for (int index = 1; index <= 8; index++) points[index + 8] = Quadratic(p2, p3, p4, index / 8f);
            DrawStroke(helper, points, .88f, new Color32(35, 31, 29, 255));
            DrawStroke(helper, points, .52f, new Color32(107, 68, 48, 255));
            DrawStroke(helper, points, .13f, new Color32(184, 143, 100, 210));
        }

        private void DrawStroke(VertexHelper helper, Vector2[] points, float width, Color32 stroke)
        {
            for (int index = 0; index < points.Length - 1; index++)
            {
                Vector2 from = ToLocal(points[index]);
                Vector2 to = ToLocal(points[index + 1]);
                Vector2 direction = to - from;
                if (direction.sqrMagnitude < .000001f) continue;
                Vector2 normal = new Vector2(-direction.y, direction.x).normalized * width * .5f;
                int first = helper.currentVertCount;
                helper.AddVert(from - normal, stroke, Vector2.zero);
                helper.AddVert(from + normal, stroke, Vector2.zero);
                helper.AddVert(to + normal, stroke, Vector2.zero);
                helper.AddVert(to - normal, stroke, Vector2.zero);
                helper.AddTriangle(first, first + 1, first + 2);
                helper.AddTriangle(first, first + 2, first + 3);
            }
        }

        private Vector2 ToLocal(Vector2 svg)
        {
            float x = mirrored ? 813f - svg.x : svg.x;
            return new Vector2((x / SvgWidth - .5f) * artworkSize.x,
                (.5f - svg.y / SvgHeight) * artworkSize.y);
        }

        private static Vector2 Quadratic(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float inverse = 1f - t;
            return inverse * inverse * a + 2f * inverse * t * b + t * t * c;
        }

        private const float SvgWidth = 800f;
        private const float SvgHeight = 1200f;
    }
}
