using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Keeps the v29 Five Paths raster aligned to the existing 3200-unit station physics.
    /// The disabled root Image remains the tint proxy for code that already addresses it.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWArcanumRasterPlacement : MonoBehaviour
    {
        private const float SvgViewportSize = 800f;
        private const float WorldUnitsPerSvgUnit = 1080f / 255f;
        internal const float VisualWorldSize = SvgViewportSize * WorldUnitsPerSvgUnit;

        private Image tintProxy;
        private Image rasterImage;
        private Color appliedColor;

        internal static void Apply(RectTransform root, Image proxy, Sprite sprite)
        {
            // Preserve the existing root Image API for thumbnails/consumers; only its draw is disabled.
            proxy.sprite = sprite;
            proxy.enabled = false;
            proxy.raycastTarget = false;

            DLWArcanumRasterPlacement placement = root.GetComponent<DLWArcanumRasterPlacement>();
            if (placement == null)
                placement = root.gameObject.AddComponent<DLWArcanumRasterPlacement>();

            placement.Configure(root, proxy, sprite);
        }

        private void Configure(RectTransform root, Image proxy, Sprite sprite)
        {
            tintProxy = proxy;
            Transform existing = root.Find("ArcanumV29Raster");
            RectTransform visualRoot;
            if (existing == null)
            {
                visualRoot = new GameObject("ArcanumV29Raster", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
                visualRoot.SetParent(root, false);
            }
            else
            {
                visualRoot = (RectTransform)existing;
            }

            visualRoot.anchorMin = visualRoot.anchorMax = visualRoot.pivot = new Vector2(0.5f, 0.5f);
            visualRoot.sizeDelta = Vector2.one * VisualWorldSize;
            visualRoot.anchoredPosition = Vector2.zero;
            rasterImage = visualRoot.GetComponent<Image>();
            rasterImage.sprite = sprite;
            rasterImage.preserveAspect = true;
            rasterImage.raycastTarget = false;
            ApplyTint();
        }

        private void OnEnable()
        {
            ApplyTint();
        }

        private void LateUpdate()
        {
            if (tintProxy != null && rasterImage != null && tintProxy.color != appliedColor)
                ApplyTint();
        }

        private void ApplyTint()
        {
            if (tintProxy == null || rasterImage == null)
                return;

            appliedColor = tintProxy.color;
            rasterImage.color = appliedColor;
        }
    }
}
