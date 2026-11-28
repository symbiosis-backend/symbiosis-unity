using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Experimental bridge between the Canvas-based orbital map and a live 3D station asset.
    /// The existing station RectTransform remains authoritative for navigation, collision and actions.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWStation3DPreview : MonoBehaviour
    {
        private const int PreviewLayer = 30;
        private const int TextureSize = 512;
        private const float PreviewSpacing = 10000f;
        private static readonly HashSet<int> UsedPreviewSlots = new HashSet<int>();

        private RenderTexture targetTexture;
        private GameObject isolatedRoot;
        private GameObject modelInstance;
        private Camera previewCamera;
        private Image fallbackImage;
        private int previewSlot = -1;
        private readonly List<Material> ownedMaterials = new List<Material>();

        internal static bool Install(RectTransform stationRoot, string resourcePath)
        {
            if (stationRoot == null || string.IsNullOrWhiteSpace(resourcePath)) return false;
            GameObject prefab = global::DownloadedResources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                Debug.LogWarning("[DynastyLegacy] 3D station preview is unavailable, using sprite fallback: " + resourcePath);
                return false;
            }

            DLWStation3DPreview preview = stationRoot.GetComponent<DLWStation3DPreview>();
            if (preview == null) preview = stationRoot.gameObject.AddComponent<DLWStation3DPreview>();
            return preview.Build(stationRoot, prefab);
        }

        private bool Build(RectTransform stationRoot, GameObject prefab)
        {
            if (modelInstance != null) return true;

            Transform body = stationRoot.Find("StationBody");
            fallbackImage = body != null ? body.GetComponent<Image>() : null;

            GameObject imageObject = new GameObject("Station3DPreview", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(RawImage));
            RectTransform imageRect = imageObject.GetComponent<RectTransform>();
            imageRect.SetParent(stationRoot, false);
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
            imageRect.SetAsFirstSibling();

            RawImage image = imageObject.GetComponent<RawImage>();
            image.raycastTarget = false;
            image.color = Color.white;

            targetTexture = new RenderTexture(TextureSize, TextureSize, 24, RenderTextureFormat.ARGB32)
            {
                name = prefab.name + "_3D",
                antiAliasing = 2,
                filterMode = FilterMode.Bilinear,
                useMipMap = false
            };
            targetTexture.Create();
            image.texture = targetTexture;

            previewSlot = ReservePreviewSlot();
            isolatedRoot = new GameObject("DLWStation3DPreview_IsolatedRoot_" + previewSlot);
            isolatedRoot.transform.position = PreviewOrigin(previewSlot);
            SetLayerRecursively(isolatedRoot, PreviewLayer);

            modelInstance = Instantiate(prefab, isolatedRoot.transform, false);
            modelInstance.name = prefab.name + "_Runtime";
            SetLayerRecursively(modelInstance, PreviewLayer);
            RemoveImportedRenderHelpers(modelInstance);

            Renderer[] renderers = modelInstance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogWarning("[DynastyLegacy] 3D station contains no renderers; using sprite fallback.");
                Destroy(imageObject);
                Destroy(isolatedRoot);
                targetTexture.Release();
                Destroy(targetTexture);
                targetTexture = null;
                ReleasePreviewSlot();
                return false;
            }

            if (prefab.name.Contains("CrewTavern_v5")) ConfigurePreviewMaterials(renderers, false);
            else if (prefab.name.Contains("ResidentialHive_v3")) ConfigurePreviewMaterials(renderers, true);

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            Vector3 localCenter = isolatedRoot.transform.InverseTransformPoint(bounds.center);
            modelInstance.transform.localPosition -= localCenter;

            CreateLighting();
            CreateCamera(bounds.extents.magnitude);
            if (fallbackImage != null) fallbackImage.enabled = false;
            return true;
        }

        private void CreateCamera(float radius)
        {
            GameObject cameraObject = new GameObject("DLWStation3DPreviewCamera", typeof(Camera));
            cameraObject.transform.SetParent(isolatedRoot.transform, false);
            cameraObject.layer = PreviewLayer;
            previewCamera = cameraObject.GetComponent<Camera>();
            previewCamera.targetTexture = targetTexture;
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            previewCamera.cullingMask = 1 << PreviewLayer;
            previewCamera.orthographic = true;
            previewCamera.orthographicSize = Mathf.Max(8f, radius * 0.82f);
            previewCamera.nearClipPlane = 0.05f;
            previewCamera.farClipPlane = Mathf.Max(100f, radius * 8f);
            previewCamera.allowHDR = true;
            previewCamera.allowMSAA = true;
            previewCamera.depth = -100f;

            float distance = Mathf.Max(24f, radius * 3f);
            Vector3 direction = new Vector3(0.88f, 1.25f, -0.92f).normalized;
            cameraObject.transform.localPosition = direction * distance;
            cameraObject.transform.LookAt(isolatedRoot.transform.position + new Vector3(0f, 0f, 0.15f));
        }

        private void ConfigurePreviewMaterials(Renderer[] renderers, bool hive)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                Material[] originals = renderers[i].sharedMaterials;
                Material[] tuned = new Material[originals.Length];
                for (int j = 0; j < originals.Length; j++)
                {
                    Material source = originals[j];
                    if (source == null) continue;
                    Material material = new Material(source) { name = source.name + " (Station Preview)" };
                    ownedMaterials.Add(material);
                    if (hive) TuneHiveMaterial(material, source.name);
                    else TuneTavernMaterial(material, source.name);
                    tuned[j] = material;
                }
                renderers[i].sharedMaterials = tuned;
            }
        }

        private static void TuneTavernMaterial(Material material, string name)
        {
            bool glass = name.Contains("Glass") || name.Contains("Panorama");
            bool luminous = name.Contains("Emission") || name.Contains("InteriorWarm") ||
                            name.Contains("NavigationBlue") || name.Contains("WarningRed");
            bool brass = name.Contains("Brass") || name.Contains("Copper");
            bool rubber = name.Contains("Rubber") || name.Contains("Seal");

            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", glass || luminous || rubber ? 0.05f : brass ? 0.82f : 0.76f);
            if (material.HasProperty("_Glossiness"))
                material.SetFloat("_Glossiness", glass ? 0.88f : rubber ? 0.28f : 0.64f);

            if (glass && material.HasProperty("_Mode"))
            {
                material.SetFloat("_Mode", 2f);
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = (int)RenderQueue.Transparent;
                Color tint = material.color;
                tint.a = 0.58f;
                material.color = tint;
            }

            if (luminous && material.HasProperty("_EmissionColor"))
            {
                Color color = material.HasProperty("_Color") ? material.color : Color.white;
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.6f);
            }
        }

        private static void TuneHiveMaterial(Material material, string name)
        {
            bool glass = name.Contains("Glass");
            bool luminous = name.Contains("HabitatWarm") || name.Contains("DockBlue");
            bool soft = name.Contains("Rubber") || name.Contains("Leaf") ||
                        name.Contains("GardenFloor") || name.Contains("Dust");
            float metallic = glass || luminous || soft ? 0.03f
                : name.Contains("SolarCell") ? 0.42f
                : name.Contains("ResidentSand") ? 0.62f
                : name.Contains("ResidentSlate") ? 0.68f
                : name.Contains("CeramicWhite") ? 0.64f : 0.84f;
            float smoothness = glass ? 0.88f : soft ? 0.18f
                : name.Contains("SolarCell") ? 0.78f : 0.60f;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);

            if (glass && material.HasProperty("_Mode"))
            {
                material.SetFloat("_Mode", 2f);
                material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.DisableKeyword("_ALPHATEST_ON");
                material.EnableKeyword("_ALPHABLEND_ON");
                material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                material.renderQueue = (int)RenderQueue.Transparent;
                Color tint = material.color;
                tint.a = 0.42f;
                material.color = tint;
            }
            if (luminous && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", material.color * 1.5f);
            }
        }

        private void CreateLighting()
        {
            CreateDirectionalLight("ColdKey", new Color(0.58f, 0.78f, 1f), 2.1f, new Vector3(42f, -35f, 18f));
            CreateDirectionalLight("WarmFill", new Color(1f, 0.38f, 0.12f), 1.2f, new Vector3(58f, 145f, -20f));
        }

        private void CreateDirectionalLight(string objectName, Color color, float intensity, Vector3 euler)
        {
            GameObject lightObject = new GameObject(objectName, typeof(Light));
            lightObject.transform.SetParent(isolatedRoot.transform, false);
            lightObject.transform.localRotation = Quaternion.Euler(euler);
            lightObject.layer = PreviewLayer;
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.cullingMask = 1 << PreviewLayer;
            light.shadows = LightShadows.Soft;
        }

        private static void RemoveImportedRenderHelpers(GameObject model)
        {
            Camera[] cameras = model.GetComponentsInChildren<Camera>(true);
            for (int i = 0; i < cameras.Length; i++) Destroy(cameras[i].gameObject);
            Light[] lights = model.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++) Destroy(lights[i].gameObject);
        }

        private static void SetLayerRecursively(GameObject value, int layer)
        {
            value.layer = layer;
            Transform root = value.transform;
            for (int i = 0; i < root.childCount; i++) SetLayerRecursively(root.GetChild(i).gameObject, layer);
        }

        private static int ReservePreviewSlot()
        {
            int slot = 0;
            while (UsedPreviewSlots.Contains(slot)) slot++;
            UsedPreviewSlots.Add(slot);
            return slot;
        }

        private static Vector3 PreviewOrigin(int slot)
        {
            int column = slot % 16;
            int row = slot / 16;
            return new Vector3(column * PreviewSpacing, -10000f, row * PreviewSpacing);
        }

        private void ReleasePreviewSlot()
        {
            if (previewSlot < 0) return;
            UsedPreviewSlots.Remove(previewSlot);
            previewSlot = -1;
        }

        private void Update()
        {
            if (modelInstance != null)
                modelInstance.transform.Rotate(Vector3.up, 2.5f * Time.unscaledDeltaTime, Space.World);
        }

        private void OnDestroy()
        {
            if (fallbackImage != null) fallbackImage.enabled = true;
            if (previewCamera != null) previewCamera.targetTexture = null;
            if (isolatedRoot != null) Destroy(isolatedRoot);
            ReleasePreviewSlot();
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
            ownedMaterials.Clear();
            if (targetTexture == null) return;
            targetTexture.Release();
            Destroy(targetTexture);
        }
    }
}
