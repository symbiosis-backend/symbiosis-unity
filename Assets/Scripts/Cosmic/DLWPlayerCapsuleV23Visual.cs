using System;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Runtime presentation for the universal standard player life-support capsule v45.
    /// It is created in code by DLWPlayerCapsuleController; no Inspector setup is required.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWPlayerCapsuleV23Visual : MonoBehaviour
    {
        private const string LayerResourcePath = "DynastyLegacy/PlayerCapsuleV45";
        private const string VectorMaterialPath = "DynastyLegacy/Materials/dlw_station_vector_ui";
        private const int ExpectedLayerCount = 35;
        private const float ReadyThreshold = .985f;
        private const float PreReadyMaximumFraction = .8f;
        private static readonly Vector2 ArtworkSize = new Vector2(57.6f, 96f);

        private RectTransform vectorRoot;
        private Image fallbackBody;
        private CanvasGroup canvasGroup;
        private RectTransform engineBody, leftFlame, rightFlame, centerFlame;
        private RectTransform leftFrontLip, rightFrontLip, centerFrontLip;
        private RectTransform leftFin, rightFin, leftRadiator, rightRadiator, leftProbe, rightProbe;
        private RectTransform leftAftWing, rightAftWing;
        private DLWVectorStationGraphic[] jets;
        private DLWVectorStationGraphic[] graphics;
        private float open, radiator, probe, extension, slide, thrust, rest = 1f;
        private float speedFraction = .12f;
        private float positiveYawJet, negativeYawJet;
        private bool readyLatched;
        private bool selected;

        internal bool IsOperational { get; private set; }
        internal bool IsSelected => selected && IsOperational;
        internal float MaximumSpeedFraction => IsSelected ? Mathf.Clamp(speedFraction, .12f, 1f) : 1f;

        internal static DLWPlayerCapsuleV23Visual TryCreate(RectTransform vesselRoot, Image fallback)
        {
            if (vesselRoot == null || fallback == null) return null;
            Sprite[] layers = global::DownloadedResources.LoadAll<Sprite>(LayerResourcePath);
            Material material = global::DownloadedResources.Load<Material>(VectorMaterialPath);
            if (layers == null || layers.Length != ExpectedLayerCount || material == null)
                return null;
            Array.Sort(layers, (left, right) => string.CompareOrdinal(left.name, right.name));
            for (int i = 0; i < layers.Length; i++)
            {
                string prefix = "player_capsule_v45_layer_" + i.ToString("D3") + "_";
                if (layers[i] == null || !layers[i].name.StartsWith(prefix, StringComparison.Ordinal))
                    return null;
            }

            var runtime = vesselRoot.gameObject.AddComponent<DLWPlayerCapsuleV23Visual>();
            runtime.fallbackBody = fallback;
            runtime.Build(vesselRoot, layers, material);
            runtime.IsOperational = runtime.graphics != null && runtime.graphics.Length == ExpectedLayerCount;
            runtime.SetSelected(false);
            return runtime.IsOperational ? runtime : null;
        }

        private void Build(RectTransform vesselRoot, Sprite[] layers, Material material)
        {
            vectorRoot = new GameObject("PlayerLifeSupportCapsuleVectorV45", typeof(RectTransform),
                typeof(CanvasGroup)).GetComponent<RectTransform>();
            vectorRoot.SetParent(vesselRoot, false);
            vectorRoot.anchorMin = vectorRoot.anchorMax = vectorRoot.pivot = new Vector2(.5f, .5f);
            vectorRoot.anchoredPosition = Vector2.zero;
            vectorRoot.sizeDelta = ArtworkSize;
            canvasGroup = vectorRoot.GetComponent<CanvasGroup>();
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            graphics = new DLWVectorStationGraphic[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                RectTransform layer = CreateLayer(vectorRoot, layers[i], material, i);
                if (i == 0) engineBody = layer;
                else if (i == 1) leftFlame = layer;
                else if (i == 2) rightFlame = layer;
                else if (i == 3) centerFlame = layer;
                else if (i == 4) leftFrontLip = layer;
                else if (i == 5) rightFrontLip = layer;
                else if (i == 6) centerFrontLip = layer;
                else if (i == 9) leftFin = layer;
                else if (i == 10) rightFin = layer;
                else if (i == 15) leftRadiator = layer;
                else if (i == 16) rightRadiator = layer;
                else if (i == 17) leftProbe = layer;
                else if (i == 18) rightProbe = layer;
                else if (i == 19) leftAftWing = layer;
                else if (i == 20) rightAftWing = layer;
            }
            jets = new[] { graphics[11], graphics[12], graphics[13], graphics[14] };
            ConfigurePivot(leftFin, NormalizePoint(183f, 388f));
            ConfigurePivot(rightFin, NormalizePoint(417f, 388f));
            ConfigurePivot(leftFlame, NormalizePoint(235f, 791f));
            ConfigurePivot(rightFlame, NormalizePoint(365f, 791f));
            ConfigurePivot(centerFlame, NormalizePoint(300f, 808.6f));
            StowImmediate();
        }

        private RectTransform CreateLayer(RectTransform parent, Sprite sprite, Material material, int index)
        {
            RectTransform layer = new GameObject("Vector_" + sprite.name, typeof(RectTransform))
                .GetComponent<RectTransform>();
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

        private static Vector2 NormalizePoint(float svgX, float svgY)
        {
            return new Vector2((svgX - 60f) / 480f, 1f - (svgY - 50f) / 800f);
        }

        private static void ConfigurePivot(RectTransform layer, Vector2 pivot)
        {
            if (layer == null) return;
            layer.anchorMin = layer.anchorMax = layer.pivot = pivot;
            layer.anchoredPosition = Vector2.zero;
            layer.sizeDelta = ArtworkSize;
        }

        internal void SetSelected(bool value)
        {
            selected = value && IsOperational;
            if (vectorRoot != null) vectorRoot.gameObject.SetActive(selected);
            if (fallbackBody != null) fallbackBody.enabled = !selected;
            if (!selected) StowImmediate();
        }

        internal void SetStealth(bool active)
        {
            if (canvasGroup != null) canvasGroup.alpha = active ? .2f : 1f;
        }

        internal void StowImmediate()
        {
            open = radiator = probe = extension = slide = thrust = 0f;
            rest = 1f;
            readyLatched = false;
            speedFraction = .12f;
            positiveYawJet = negativeYawJet = 0f;
            ApplyTransforms();
            ApplyJets();
        }

        internal void TickMotion(bool moving, float deltaTime)
        {
            if (!IsSelected) return;
            float dt = Mathf.Clamp(deltaTime, 0f, .05f);
            rest = moving ? 0f : rest + dt;
            open = Damp(open, moving || rest < .45f ? 1f : 0f, 5.8f, dt);
            radiator = Damp(radiator, moving && open > .35f ? 1f : 0f, 5f, dt);
            probe = Damp(probe, moving && radiator > .4f ? 1f : 0f, 6f, dt);
            slide = Damp(slide, moving && open > .2f ? 1f : 0f, 4.8f, dt);
            thrust = Damp(thrust, moving ? .18f + .82f * open : 0f, 7f, dt);
            extension = Damp(extension, moving && thrust > .2f ? 1f : 0f, 5f, dt);

            if (!moving) readyLatched = false;
            else if (!readyLatched && MinimumDeployment() >= ReadyThreshold)
                readyLatched = true;
            if (readyLatched)
            {
                open = radiator = probe = extension = slide = 1f;
            }

            float deployment = MinimumDeployment();
            float targetFraction = moving
                ? readyLatched ? 1f : Mathf.Min(PreReadyMaximumFraction, .12f + .68f * deployment)
                : .12f;
            speedFraction = Damp(speedFraction, targetFraction, 3f, dt);
            if (!readyLatched) speedFraction = Mathf.Min(speedFraction, PreReadyMaximumFraction);
            else if (speedFraction > .995f) speedFraction = 1f;
            ApplyTransforms();
        }

        internal void TickYaw(float signedAngleDelta, float deltaTime)
        {
            if (!IsSelected) return;
            float dt = Mathf.Clamp(deltaTime, 0f, .05f);
            float positiveTarget = signedAngleDelta > .05f ? .6f : 0f;
            float negativeTarget = signedAngleDelta < -.05f ? .6f : 0f;
            positiveYawJet = Damp(positiveYawJet, positiveTarget, 14f, dt);
            negativeYawJet = Damp(negativeYawJet, negativeTarget, 14f, dt);
            ApplyJets();
        }

        private void ApplyTransforms()
        {
            if (leftFin != null) leftFin.localRotation = Quaternion.Euler(0f, 0f, -90f * (1f - open));
            if (rightFin != null) rightFin.localRotation = Quaternion.Euler(0f, 0f, 90f * (1f - open));
            if (leftRadiator != null) leftRadiator.anchoredPosition = new Vector2(4.56f * (1f - radiator), 0f);
            if (rightRadiator != null) rightRadiator.anchoredPosition = new Vector2(-4.56f * (1f - radiator), 0f);
            if (leftProbe != null) leftProbe.anchoredPosition = new Vector2(-3.6f * probe, 5.04f * probe);
            if (rightProbe != null) rightProbe.anchoredPosition = new Vector2(3.6f * probe, 5.04f * probe);
            if (leftAftWing != null) leftAftWing.anchoredPosition = new Vector2(14.4f * (1f - slide), 0f);
            if (rightAftWing != null) rightAftWing.anchoredPosition = new Vector2(-14.4f * (1f - slide), 0f);
            float engineSvgY = -55f + 65f * extension;
            Vector2 engineOffset = new Vector2(0f, -engineSvgY * .12f);
            if (engineBody != null) engineBody.anchoredPosition = engineOffset;
            ApplyFlame(leftFlame, engineOffset);
            ApplyFlame(rightFlame, engineOffset);
            ApplyFlame(centerFlame, engineOffset);
            ApplyEngineLayer(leftFrontLip, engineOffset);
            ApplyEngineLayer(rightFrontLip, engineOffset);
            ApplyEngineLayer(centerFrontLip, engineOffset);
        }

        private void ApplyFlame(RectTransform flame, Vector2 offset)
        {
            if (flame == null) return;
            flame.anchoredPosition = offset;
            flame.localScale = new Vector3(1f, .12f + .88f * thrust, 1f);
            DLWVectorStationGraphic graphic = flame.GetComponent<DLWVectorStationGraphic>();
            if (graphic != null)
            {
                Color color = graphic.color;
                color.a = thrust;
                graphic.color = color;
            }
        }

        private static void ApplyEngineLayer(RectTransform layer, Vector2 offset)
        {
            if (layer == null) return;
            layer.anchoredPosition = offset;
            layer.localScale = Vector3.one;
        }

        private float MinimumDeployment()
        {
            return Mathf.Min(Mathf.Min(open, radiator), Mathf.Min(Mathf.Min(probe, extension), slide));
        }

        private void ApplyJets()
        {
            if (jets == null || jets.Length != 4) return;
            SetAlpha(jets[0], positiveYawJet); // left fore
            SetAlpha(jets[1], negativeYawJet); // left aft
            SetAlpha(jets[2], negativeYawJet); // right fore
            SetAlpha(jets[3], positiveYawJet); // right aft
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            if (graphic == null) return;
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }

        private static float Damp(float value, float target, float rate, float deltaTime)
        {
            return value + (target - value) * (1f - Mathf.Exp(-rate * deltaTime));
        }
    }
}
