using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame.Cosmic
{
    // Release-device diagnostics: one bounded summary per ten seconds, no frame allocations.
    // Never logs account, server responses or input. Pauses and scene loads restart the sample.
    internal sealed class DLWMobileFrameDiagnostics : MonoBehaviour
    {
        private double previous, started, warmUntil;
        private int frames, stalls100, stalls250, collections;
        private double worst;
        private bool paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Application.isMobilePlatform) return;
            var owner = new GameObject("DLWMobileFrameDiagnostics");
            DontDestroyOnLoad(owner);
            owner.AddComponent<DLWMobileFrameDiagnostics>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            ResetSample(15d);
        }

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => ResetSample(15d);
        private void OnApplicationPause(bool value) { paused = value; ResetSample(3d); }

        private void ResetSample(double warmup)
        {
            previous = started = Time.realtimeSinceStartupAsDouble;
            warmUntil = previous + warmup;
            frames = stalls100 = stalls250 = 0;
            worst = 0d;
            collections = GC.CollectionCount(0);
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double seconds = now - previous;
            previous = now;
            if (paused) return;
            if (now < warmUntil) { started = now; return; }
            frames++;
            worst = Math.Max(worst, seconds);
            if (seconds >= .1d) stalls100++;
            if (seconds >= .25d) stalls250++;
            double duration = now - started;
            if (duration < 10d) return;
            Debug.LogFormat("[DLW.MobilePerf] scene={0} fps={1:F1} worstMs={2:F1} stalls100={3} stalls250={4} gc0={5} managedMB={6:F1}",
                SceneManager.GetActiveScene().name, frames / duration, worst * 1000d,
                stalls100, stalls250, GC.CollectionCount(0) - collections,
                GC.GetTotalMemory(false) / (1024d * 1024d));
            ResetSample(0d);
        }
    }
}
