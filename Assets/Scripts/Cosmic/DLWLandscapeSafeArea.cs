using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Keeps landscape gameplay UI inside a centered 16:9 composition while
    /// backgrounds and the navigable world continue to fill ultrawide screens.
    /// Device cutouts and system bars are still respected through Screen.safeArea.
    /// </summary>
    internal static class DLWLandscapeSafeArea
    {
        internal static void Apply(RectTransform root, Rect deviceSafeArea)
        {
            LandscapeUiFrame.Apply(root, deviceSafeArea);
        }

        internal static Rect Constrain(Rect deviceSafeArea)
        {
            return LandscapeUiFrame.Constrain(deviceSafeArea);
        }
    }
}
