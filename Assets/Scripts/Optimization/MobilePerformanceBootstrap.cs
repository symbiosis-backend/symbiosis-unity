using System;
using UnityEngine;

namespace MahjongGame
{
    /// <summary>
    /// Applies a conservative mobile render budget before gameplay scenes are created.
    /// Gameplay and server authority are intentionally unaffected.
    /// </summary>
    internal static class MobilePerformanceBootstrap
    {
        private const int LowMemoryMegabytes = 4096;
        private const int LowGraphicsMemoryMegabytes = 1024;
        private const int LowTierLongEdge = 1920;
        private const int BalancedTierLongEdge = 2220;
        private const int LowTierPixelBudget = 1920 * 1080;
        private const int BalancedTierPixelBudget = 2220 * 1080;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            if (!Application.isMobilePlatform)
                return;

            bool lowTier = IsLowTierDevice();
            ApplyQualityLevel(lowTier ? "Very Low" : "Low");
            QualitySettings.vSyncCount = 0;
            QualitySettings.maxQueuedFrames = 2;
            Application.targetFrameRate = lowTier ? 30 : 60;
            LimitRenderResolution(lowTier ? LowTierLongEdge : BalancedTierLongEdge,
                lowTier ? LowTierPixelBudget : BalancedTierPixelBudget);

            Debug.Log("[MobilePerformance] tier=" + (lowTier ? "low" : "balanced") +
                " quality=" + QualitySettings.names[QualitySettings.GetQualityLevel()] +
                " targetFps=" + Application.targetFrameRate +
                " render=" + Screen.width + "x" + Screen.height +
                " ramMb=" + SystemInfo.systemMemorySize +
                " gpuMb=" + SystemInfo.graphicsMemorySize);
        }

        private static bool IsLowTierDevice()
        {
            int memory = SystemInfo.systemMemorySize;
            int graphicsMemory = SystemInfo.graphicsMemorySize;
            return (memory > 0 && memory <= LowMemoryMegabytes) ||
                (graphicsMemory > 0 && graphicsMemory <= LowGraphicsMemoryMegabytes);
        }

        private static void ApplyQualityLevel(string preferredName)
        {
            string[] names = QualitySettings.names;
            int preferredIndex = Array.FindIndex(names,
                value => string.Equals(value, preferredName, StringComparison.OrdinalIgnoreCase));
            if (preferredIndex < 0)
                preferredIndex = 0;
            QualitySettings.SetQualityLevel(preferredIndex, true);
        }

        private static void LimitRenderResolution(int maximumLongEdge, int maximumPixels)
        {
            Resolution current = Screen.currentResolution;
            int width = Math.Max(1, current.width > 0 ? current.width : Screen.width);
            int height = Math.Max(1, current.height > 0 ? current.height : Screen.height);
            int longEdge = Math.Max(width, height);
            long pixelCount = (long)width * height;
            float edgeScale = longEdge > maximumLongEdge ? maximumLongEdge / (float)longEdge : 1f;
            float pixelScale = pixelCount > maximumPixels
                ? Mathf.Sqrt(maximumPixels / (float)pixelCount)
                : 1f;
            float scale = Mathf.Min(1f, edgeScale, pixelScale);
            if (scale >= 0.98f)
                return;

            int targetWidth = Math.Max(2, Mathf.RoundToInt(width * scale) & ~1);
            int targetHeight = Math.Max(2, Mathf.RoundToInt(height * scale) & ~1);
            Screen.SetResolution(targetWidth, targetHeight, true);
        }
    }
}
