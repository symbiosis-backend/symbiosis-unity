using UnityEngine;

namespace MahjongGame.Cosmic
{
    // Presentation only: no changes to movement, docking authority or saved data.
    internal sealed class DLWWorldAudioRuntime : MonoBehaviour
    {
        private const string EnginePath = "DynastyLegacy/Audio/ShipEngineLoop";
        private const string AirlockPath = "DynastyLegacy/Audio/StationAirlock";
        private static DLWWorldAudioRuntime instance;
        private DLWPlayerCapsuleController player;
        private AudioSource engine;
        private AudioSource airlock;
        private Vector2 lastPosition;
        private bool hasPosition;
        private bool paused;
        private float nextAirlockTime;

        private static DLWWorldAudioRuntime EnsureInstance()
        {
            if (instance != null) return instance;
            GameObject root = new GameObject("DLWWorldAudio");
            instance = root.AddComponent<DLWWorldAudioRuntime>();
            DontDestroyOnLoad(root);
            return instance;
        }

        internal static void BindPlayer(DLWPlayerCapsuleController controller)
        {
            DLWWorldAudioRuntime audio = EnsureInstance();
            audio.player = controller;
            audio.hasPosition = false;
            audio.engine.Stop();
            audio.engine.volume = 0f;
        }

        internal static void PlayAirlock()
        {
            DLWWorldAudioRuntime audio = EnsureInstance();
            if (audio.paused || (AppSettings.I != null && !AppSettings.I.SoundEnabled) ||
                audio.airlock.clip == null || Time.unscaledTime < audio.nextAirlockTime)
                return;
            audio.nextAirlockTime = Time.unscaledTime + 0.3f;
            audio.airlock.Play();
        }

        private void Awake()
        {
            engine = CreateSource("ShipEngine", EnginePath, true, 0f);
            airlock = CreateSource("StationAirlock", AirlockPath, false, 0.65f);
            AppSettings.OnSoundChanged += ApplySound;
            ApplySound(AppSettings.I == null || AppSettings.I.SoundEnabled);
        }

        private AudioSource CreateSource(string objectName, string path, bool loop, float volume)
        {
            GameObject child = new GameObject(objectName);
            child.transform.SetParent(transform, false);
            AudioSource source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = volume;
            source.clip = global::DownloadedResources.Load<AudioClip>(path);
            if (source.clip == null)
                Debug.LogWarning("[DLWAudio] Missing clip: Resources/" + path);
            return source;
        }

        private void LateUpdate()
        {
            if (paused || player == null || !player.isActiveAndEnabled ||
                (AppSettings.I != null && !AppSettings.I.SoundEnabled))
            {
                engine.Stop();
                engine.volume = 0f;
                hasPosition = false;
                return;
            }

            Vector2 position = player.CurrentPosition;
            float dt = Time.unscaledDeltaTime;
            float speed = hasPosition && dt > 0f
                ? Vector2.Distance(position, lastPosition) / dt : 0f;
            lastPosition = position;
            hasPosition = true;
            // Ignore spawn/network teleports; actual displacement also handles
            // collision stops and animated docking without touching flight logic.
            float maximumSpeed = Mathf.Max(1f, player.AudioMaximumSpeed);
            float speed01 = speed > maximumSpeed * 2f ? 0f : Mathf.Clamp01(speed / maximumSpeed);
            float targetVolume = speed01 > 0.015f ? Mathf.Lerp(0.04f, 0.22f, speed01) : 0f;
            engine.volume = Mathf.MoveTowards(engine.volume, targetVolume, dt * 0.65f);
            // Keep the selected recording's tone; speed changes volume only.
            if (engine.volume > 0.001f && engine.clip != null)
            {
                if (!engine.isPlaying) engine.Play();
            }
            else if (engine.isPlaying) engine.Stop();
        }

        private void ApplySound(bool enabled)
        {
            engine.mute = !enabled;
            airlock.mute = !enabled;
            if (!enabled) airlock.Stop();
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (!value) return;
            engine.Stop();
            airlock.Stop();
            engine.volume = 0f;
            hasPosition = false;
        }

        private void OnDestroy()
        {
            AppSettings.OnSoundChanged -= ApplySound;
            if (instance == this) instance = null;
        }
    }
}
