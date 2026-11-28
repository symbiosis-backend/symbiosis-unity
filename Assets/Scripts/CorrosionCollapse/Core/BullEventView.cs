using System.Collections;
using UnityEngine;

namespace Dynasty.Legacy.CorrosionCollapse.Core
{
    public sealed class BullEventView : MonoBehaviour
    {
        [SerializeField] private float warningSeconds = 0.45f;
        [SerializeField] private float chargeSeconds = 1.05f;
        [SerializeField] private float retreatPulseSeconds = 0.24f;

        private Transform bullRoot;
        private Transform warningLane;
        private Transform retreatPulse;

        public IEnumerator PlayCharge(Vector3 sourcePosition)
        {
            EnsureVisuals();
            const float startX = -2.5f;
            const float endX = 33.5f;

            warningLane.position = new Vector3(15.5f, 0.13f, sourcePosition.z);
            warningLane.gameObject.SetActive(true);
            float warningElapsed = 0f;
            while (warningElapsed < warningSeconds)
            {
                warningElapsed += Time.deltaTime;
                float pulse = 0.72f + Mathf.Sin(warningElapsed * 28f) * 0.2f;
                warningLane.localScale = new Vector3(36f, 0.025f, pulse);
                yield return null;
            }

            bullRoot.localScale = Vector3.one;
            bullRoot.rotation = Quaternion.identity;
            bullRoot.gameObject.SetActive(true);
            Vector3 start = new Vector3(startX, 0.68f, sourcePosition.z);
            Vector3 end = new Vector3(endX, 0.68f, sourcePosition.z);
            bullRoot.position = start;

            float elapsed = 0f;
            float duration = Mathf.Max(0.2f, chargeSeconds);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                Vector3 position = Vector3.LerpUnclamped(start, end, t * t * (3f - 2f * t));
                position.y += Mathf.Abs(Mathf.Sin(t * Mathf.PI * 12f)) * 0.09f;
                bullRoot.position = position;
                yield return null;
            }

            bullRoot.position = end;
            bullRoot.gameObject.SetActive(false);
            warningLane.gameObject.SetActive(false);
        }

        public IEnumerator PlayRetreatPulse(Vector3 worldPosition)
        {
            EnsureVisuals();
            retreatPulse.position = new Vector3(worldPosition.x, 0.16f, worldPosition.z);
            retreatPulse.gameObject.SetActive(true);
            float elapsed = 0f;
            float duration = Mathf.Max(0.08f, retreatPulseSeconds);
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = Mathf.Lerp(0.18f, 1.35f, t);
                retreatPulse.localScale = new Vector3(scale, 0.025f, scale);
                retreatPulse.Rotate(0f, Time.deltaTime * 240f, 0f, Space.Self);
                yield return null;
            }

            retreatPulse.gameObject.SetActive(false);
        }

        private void EnsureVisuals()
        {
            if (bullRoot != null)
            {
                return;
            }

            bullRoot = new GameObject("CorrosionBullPrimitive").transform;
            bullRoot.SetParent(transform, false);

            CreatePart("Body", PrimitiveType.Capsule, bullRoot, Vector3.zero, new Vector3(0.82f, 0.96f, 0.82f), new Color(0.07f, 0.045f, 0.06f, 1f));
            CreatePart("Head", PrimitiveType.Sphere, bullRoot, new Vector3(0.78f, 0.08f, 0f), new Vector3(0.68f, 0.58f, 0.62f), new Color(0.095f, 0.055f, 0.07f, 1f));
            CreatePart("Cape", PrimitiveType.Cube, bullRoot, new Vector3(-0.18f, 0.22f, 0f), new Vector3(0.98f, 0.08f, 1.28f), new Color(0.9f, 0.045f, 0.075f, 1f));

            Transform leftHorn = CreatePart("HornLeft", PrimitiveType.Cylinder, bullRoot, new Vector3(1.14f, 0.28f, -0.28f), new Vector3(0.085f, 0.34f, 0.085f), new Color(1f, 0.88f, 0.58f, 1f));
            leftHorn.localRotation = Quaternion.Euler(0f, 0f, -58f);
            Transform rightHorn = CreatePart("HornRight", PrimitiveType.Cylinder, bullRoot, new Vector3(1.14f, 0.28f, 0.28f), new Vector3(0.085f, 0.34f, 0.085f), new Color(1f, 0.88f, 0.58f, 1f));
            rightHorn.localRotation = Quaternion.Euler(0f, 0f, -58f);

            for (int i = 0; i < 4; i++)
            {
                CreatePart(
                    $"Dust_{i}",
                    PrimitiveType.Sphere,
                    bullRoot,
                    new Vector3(-0.75f - i * 0.28f, -0.42f + i * 0.03f, (i - 1.5f) * 0.22f),
                    Vector3.one * (0.24f - i * 0.025f),
                    new Color(0.92f, 0.72f, 0.42f, 1f));
            }

            warningLane = CreatePart(
                "BullChargeWarningLane",
                PrimitiveType.Cube,
                transform,
                Vector3.zero,
                new Vector3(36f, 0.025f, 0.8f),
                new Color(1f, 0.22f, 0.06f, 1f));

            retreatPulse = CreatePart(
                "BullRetreatPulse",
                PrimitiveType.Cylinder,
                transform,
                Vector3.zero,
                new Vector3(0.2f, 0.025f, 0.2f),
                new Color(1f, 0.76f, 0.12f, 1f));

            bullRoot.gameObject.SetActive(false);
            warningLane.gameObject.SetActive(false);
            retreatPulse.gameObject.SetActive(false);
        }

        private static Transform CreatePart(string name, PrimitiveType primitive, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            if (part.TryGetComponent(out Collider collider))
            {
                collider.enabled = false;
            }

            Renderer renderer = part.GetComponent<Renderer>();
            Material material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Standard"));
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            renderer.sharedMaterial = material;
            return part.transform;
        }
    }
}
