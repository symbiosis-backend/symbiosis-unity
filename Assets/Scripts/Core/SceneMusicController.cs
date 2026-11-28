using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public sealed class SceneMusicController : MonoBehaviour
    {
        private const string MainSceneName = "DynastyLegacy";
        private const string MahjongLobbySceneName = "LobbyMahjong";
        private const string BattleLobbySceneName = "LobbyMahjongBattle";
        private const string BattleGameSceneName = "GameMahjongBattle";
        private const string MainMusicPath = "Orbiosis/Audio/SpaceDivineCreation";
        private const string StoryModeMusicPath = "Mahjong/Music/StoryModeMusic";
        private const string BattleLobbyMusicPath = "Mahjong/Music/BattleLobbyMusic";
        private const string TavernAmbiencePath = "DynastyLegacy/Tavern";
        private const float StationAmbienceVolume = .18f;
        private const float TavernMealAmbienceVolume = .055f;

        private static SceneMusicController instance;

        private AudioSource source;
        private string currentResourcePath;
        private Object ambienceOwner;
        private Object tavernMealOwner;
        private string ambienceResourcePath;
        private AudioClip ambienceClip;
        private bool usesMusicSetting = true;
        private bool radioPlaying;
        private Coroutine musicTransition;
        internal bool UsesMusicSetting => usesMusicSetting;

        internal static void SetRadioPlaying(bool playing)
        {
            if (instance == null) return;
            instance.radioPlaying = playing;
            instance.ApplyMute();
        }

        public static void SetTavernMusic(Object owner, bool enabled) =>
            SetStationAmbience(owner, TavernAmbiencePath, enabled);

        internal static void SetTavernMealDucking(Object owner, bool enabled)
        {
            if (instance == null || owner == null) return;
            if (enabled) instance.tavernMealOwner = owner;
            else if (instance.tavernMealOwner == owner) instance.tavernMealOwner = null;
        }

        private float AmbienceVolume =>
            tavernMealOwner != null && ambienceOwner == tavernMealOwner && ambienceResourcePath == TavernAmbiencePath
                ? TavernMealAmbienceVolume : StationAmbienceVolume;

        private void LateUpdate()
        {
            if (musicTransition == null && ambienceOwner != null && ambienceResourcePath == TavernAmbiencePath)
                source.volume = Mathf.MoveTowards(source.volume, AmbienceVolume, .55f * Time.unscaledDeltaTime);
        }

        public static void SetHiveAmbience(Object owner, bool enabled) =>
            SetStationAmbience(owner, "DynastyLegacy/aroundsoundsoti", enabled);

        public static void SetStationAmbience(Object owner, string resourcePath, bool enabled)
        {
            if (instance == null || owner == null) return;
            if (!enabled && (instance.ambienceOwner != owner || instance.ambienceResourcePath != resourcePath)) return;
            if (enabled)
            {
                if (string.IsNullOrWhiteSpace(resourcePath)) return;
                if (instance.ambienceOwner == owner && instance.ambienceResourcePath == resourcePath) return;
                AudioClip clip = global::DownloadedResources.Load<AudioClip>(resourcePath);
                if (clip == null) return;
                instance.ambienceResourcePath = resourcePath;
                instance.ambienceClip = clip;
            }
            instance.ambienceOwner = enabled ? owner : null;
            if (instance.musicTransition != null) instance.StopCoroutine(instance.musicTransition);
            instance.musicTransition = instance.StartCoroutine(instance.TransitionMusic());
        }

        private IEnumerator TransitionMusic()
        {
            float initialVolume = source.volume;
            for (float elapsed = 0f; elapsed < .35f; elapsed += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(initialVolume, 0f, elapsed / .35f);
                yield return null;
            }
            if (ambienceOwner != null)
            {
                source.Stop();
                currentResourcePath = ambienceResourcePath;
                usesMusicSetting = false;
                source.clip = ambienceClip;
                source.Play();
            }
            else ApplyForScene(SceneManager.GetActiveScene().name);
            float targetVolume = ambienceOwner != null ? AmbienceVolume :
                IsDynastyScene(SceneManager.GetActiveScene().name) ? .35f : 1f;
            ApplyMute();
            source.volume = 0f;
            for (float elapsed = 0f; elapsed < .8f; elapsed += Time.unscaledDeltaTime)
            {
                source.volume = Mathf.Lerp(0f, targetVolume, elapsed / .8f);
                yield return null;
            }
            source.volume = targetVolume;
            musicTransition = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null)
                return;

            GameObject go = new GameObject("SceneMusic");
            instance = go.AddComponent<SceneMusicController>();
            DontDestroyOnLoad(go);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 1f;

            AppSettings.OnMusicChanged += OnMusicChanged;
            AppSettings.OnSoundChanged += OnMusicChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            ApplyForScene(SceneManager.GetActiveScene().name);
            ApplyMute();
        }

        private void OnDestroy()
        {
            if (instance == this)
                instance = null;

            AppSettings.OnMusicChanged -= OnMusicChanged;
            AppSettings.OnSoundChanged -= OnMusicChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (musicTransition != null) StopCoroutine(musicTransition);
            musicTransition = null;
            ambienceOwner = null;
            tavernMealOwner = null;
            ambienceResourcePath = null;
            ambienceClip = null;
            ApplyForScene(scene.name);
            ApplyMute();
        }

        private void OnMusicChanged(bool enabled)
        {
            ApplyMute();
        }

        private void ApplyForScene(string sceneName)
        {
            if (sceneName == "ContentBootstrap") return;
            usesMusicSetting = true;
            if (IsDynastyScene(sceneName))
                EnsureDynastyAudioListener();

            string resourcePath = ResolveResourcePath(sceneName);
            source.volume = IsDynastyScene(sceneName) ? 0.35f : 1f;
            if (string.IsNullOrEmpty(resourcePath))
            {
                StopMusic();
                return;
            }

            if (currentResourcePath == resourcePath && source.clip != null)
            {
                if (!source.isPlaying)
                    source.Play();

                return;
            }

            AudioClip clip = global::DownloadedResources.Load<AudioClip>(resourcePath);
            if (clip == null)
            {
                Debug.LogWarning($"[SceneMusicController] Music clip not found: Resources/{resourcePath}");
                StopMusic();
                return;
            }

            currentResourcePath = resourcePath;
            source.clip = clip;
            source.Play();
        }

        private void StopMusic()
        {
            currentResourcePath = null;

            if (source == null)
                return;

            source.Stop();
            source.clip = null;
        }

        private void ApplyMute()
        {
            if (source == null)
                return;

            source.mute = radioPlaying || AppSettings.I != null && !(UsesMusicSetting
                ? AppSettings.I.MusicEnabled : AppSettings.I.SoundEnabled);
        }

        private static string ResolveResourcePath(string sceneName)
        {
            if (IsDynastyScene(sceneName))
                return MainMusicPath;

            return sceneName switch
            {
                MahjongLobbySceneName => StoryModeMusicPath,
                BattleLobbySceneName => BattleLobbyMusicPath,
                BattleGameSceneName => BattleLobbyMusicPath,
                _ => null
            };
        }

        private static bool IsDynastyScene(string sceneName) =>
            sceneName == MainSceneName || sceneName == "DynastyLegacyWorld" ||
            sceneName.StartsWith("DLW_", System.StringComparison.Ordinal);

        private static void EnsureDynastyAudioListener()
        {
            AudioListener[] listeners = FindObjectsByType<AudioListener>();
            for (int i = 0; i < listeners.Length; i++)
                if (listeners[i].isActiveAndEnabled)
                    return;

            // Sector scenes are generated as overlay UI without a camera. Keep the
            // fallback scene-owned so it cannot duplicate another game's listener.
            new GameObject("DLWAudioListener", typeof(AudioListener));
        }
    }
}
