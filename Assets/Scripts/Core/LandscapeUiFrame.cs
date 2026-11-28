using UnityEngine;

namespace MahjongGame
{
    /// <summary>
    /// Defines the shared landscape composition used by every game screen.
    /// The interactive layer is capped at 16:9 inside the physical safe area;
    /// full-screen backgrounds may continue rendering outside this frame.
    /// </summary>
    public static class LandscapeUiFrame
    {
        public const float TargetAspect = 16f / 9f;

        /// <summary>Mirror the larger horizontal cutout inset without entering the unsafe area.</summary>
        public static Rect SymmetricSafeArea(Rect deviceSafeArea)
        {
            float width = Mathf.Max(1f, Screen.width);
            if (deviceSafeArea.width <= 0f || deviceSafeArea.height <= 0f)
                return new Rect(0f, 0f, width, Mathf.Max(1f, Screen.height));
            float inset = Mathf.Max(0f, Mathf.Max(deviceSafeArea.xMin, width - deviceSafeArea.xMax));
            // Preserve the original rectangle for pathological/non-landscape safe areas.
            if (inset * 2f >= width) return deviceSafeArea;
            return new Rect(inset, deviceSafeArea.y, width - inset * 2f, deviceSafeArea.height);
        }

        public static Rect Constrain(Rect deviceSafeArea)
        {
            deviceSafeArea = SymmetricSafeArea(deviceSafeArea);
            if (deviceSafeArea.width <= 0f || deviceSafeArea.height <= 0f)
                deviceSafeArea = new Rect(0f, 0f, Mathf.Max(1f, Screen.width), Mathf.Max(1f, Screen.height));

            float aspect = deviceSafeArea.width / Mathf.Max(1f, deviceSafeArea.height);
            if (aspect > TargetAspect)
            {
                float width = deviceSafeArea.height * TargetAspect;
                deviceSafeArea.x += (deviceSafeArea.width - width) * 0.5f;
                deviceSafeArea.width = width;
            }
            else if (aspect < TargetAspect)
            {
                float height = deviceSafeArea.width / TargetAspect;
                deviceSafeArea.y += (deviceSafeArea.height - height) * 0.5f;
                deviceSafeArea.height = height;
            }

            return deviceSafeArea;
        }

        public static void Apply(RectTransform root, Rect deviceSafeArea)
        {
            if (root == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Rect frame = Constrain(deviceSafeArea);
            root.anchorMin = new Vector2(frame.xMin / Screen.width, frame.yMin / Screen.height);
            root.anchorMax = new Vector2(frame.xMax / Screen.width, frame.yMax / Screen.height);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
        }
    }
}
