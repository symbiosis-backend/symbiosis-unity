#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dynasty.Legacy
{
    internal sealed class DLWFrameTimingDiagnostics : MonoBehaviour
    {
        private const double WindowSeconds = 10;
        private readonly List<double> frameTimes = new List<double>(2048);
        private long previousFrame;
        private long windowStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dlw-frame-timing") < 0)
                return;

            var diagnostics = new GameObject(nameof(DLWFrameTimingDiagnostics));
            DontDestroyOnLoad(diagnostics);
            diagnostics.AddComponent<DLWFrameTimingDiagnostics>();
        }

        private void OnEnable()
        {
            previousFrame = windowStart = Stopwatch.GetTimestamp();
            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        private void OnDisable()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
        }

        private static void OnSceneChanged(Scene before, Scene after)
        {
            UnityEngine.Debug.Log($"[DLW frame timing] utc={DateTime.UtcNow:O} scene={before.name}->{after.name}");
        }

        private void Update()
        {
            long now = Stopwatch.GetTimestamp();
            frameTimes.Add((now - previousFrame) * 1000.0 / Stopwatch.Frequency);
            previousFrame = now;
            if ((now - windowStart) / (double)Stopwatch.Frequency < WindowSeconds)
                return;

            frameTimes.Sort();
            int percentileIndex = (int)Math.Ceiling(frameTimes.Count * 0.95) - 1;
            UnityEngine.Debug.Log(FormattableString.Invariant(
                $"[DLW frame timing] utc={DateTime.UtcNow:O} scene={SceneManager.GetActiveScene().name} frames={frameTimes.Count} p95Ms={frameTimes[percentileIndex]:F2} maxMs={frameTimes[frameTimes.Count - 1]:F2}"));
            frameTimes.Clear();
            windowStart = now;
        }
    }
}
#endif

namespace Dynasty.Legacy
{
    internal static class DLWRequestTimingDiagnostics
    {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
        internal static readonly bool Enabled =
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dlw-frame-timing") >= 0;
        private static readonly System.Collections.Generic.List<float> SnapshotIntervals =
            new System.Collections.Generic.List<float>(200);
        private static ulong missingSnapshotTicks;

        internal static void RecordSnapshot(uint missingTicks, float intervalMs, long roundTripMs)
        {
            SnapshotIntervals.Add(intervalMs);
            missingSnapshotTicks += missingTicks;
            if (SnapshotIntervals.Count < 200)
                return;

            SnapshotIntervals.Sort();
            UnityEngine.Debug.Log(System.FormattableString.Invariant(
                $"[DLW snapshot timing] utc={System.DateTime.UtcNow:O} intervals=200 missingTicks={missingSnapshotTicks} p95Ms={SnapshotIntervals[189]:F2} maxMs={SnapshotIntervals[199]:F2} rttMs={roundTripMs}"));
            SnapshotIntervals.Clear();
            missingSnapshotTicks = 0;
        }
#endif

        internal static long Begin()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (Enabled)
                return System.Diagnostics.Stopwatch.GetTimestamp();
#endif
            return 0;
        }

        internal static void End(string route, long started, UnityEngine.Networking.UnityWebRequest request)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (started == 0)
                return;

            double elapsedMs = (System.Diagnostics.Stopwatch.GetTimestamp() - started) *
                1000.0 / System.Diagnostics.Stopwatch.Frequency;
            UnityEngine.Debug.Log(System.FormattableString.Invariant(
                $"[DLW request timing] utc={System.DateTime.UtcNow:O} route={route} status={request.responseCode} result={request.result} elapsedMs={elapsedMs:F2}"));
#endif
        }
    }
}
