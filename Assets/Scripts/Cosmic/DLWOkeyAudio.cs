using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>Opt-in 2D Okey UI one-shots. Callers decide when a successful action occurred.</summary>
    public static class DLWOkeyAudio
    {
        private const string Root = "DynastyLegacy/UI/OzOkey/Audio/";
        public static void Play(GameObject owner, string key, float volume = .5f)
        {
            if (!Application.isPlaying || owner == null || string.IsNullOrEmpty(key) || (AppSettings.I != null && !AppSettings.I.SoundEnabled)) return;
            GameObject root = owner.transform.root != null ? owner.transform.root.gameObject : owner;
            DLWOkeyAudioEmitter emitter = root.GetComponent<DLWOkeyAudioEmitter>();
            if (emitter == null) emitter = root.AddComponent<DLWOkeyAudioEmitter>();
            emitter.Play(key, Mathf.Clamp01(volume));
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWOkeyAudioEmitter : MonoBehaviour
    {
        private const float Spacing = .035f;
        private const int MaxVoices = 4;
        private static readonly Dictionary<string, AudioClip> ClipCache = new Dictionary<string, AudioClip>();
        private AudioSource source;
        private float lastPlay = -100f;
        private readonly float[] voices = new float[MaxVoices];

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.spatialBlend = 0f; source.ignoreListenerPause = true;
            for (int i = 0; i < voices.Length; i++) voices[i] = -100f;
        }
        internal void Play(string key, float volume)
        {
            float now = Time.unscaledTime;
            if (now - lastPlay < Spacing || (AppSettings.I != null && !AppSettings.I.SoundEnabled)) return;
            for (int i = 0; i < voices.Length; i++)
            {
                if (now < voices[i]) continue;
                AudioClip clip = Load(key);
                if (clip == null) return;
                voices[i] = now + clip.length; lastPlay = now; source.PlayOneShot(clip, volume); return;
            }
        }
        private static AudioClip Load(string key)
        {
            AudioClip clip;
            if (!ClipCache.TryGetValue(key, out clip))
            {
                clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/UI/OzOkey/Audio/" + key);
                ClipCache[key] = clip;
            }
            return clip;
        }
    }
}
