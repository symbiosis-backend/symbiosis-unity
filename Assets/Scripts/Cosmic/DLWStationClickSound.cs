using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWStationClickSound : MonoBehaviour
    {
        private static AudioClip clip;
        private static AudioSource source;
        private static float lastClick = -1f;

        internal static void Bind(Button button)
        {
            if (!Application.isPlaying || button == null) return;
            if (button.GetComponent<DLWStationClickSound>() == null)
                button.gameObject.AddComponent<DLWStationClickSound>();
            // Rebinding after a caller clears listeners must preserve exactly one click sound.
            button.onClick.RemoveListener(Play);
            button.onClick.AddListener(Play);
        }

        private static void Play()
        {
            if (AppSettings.I != null && !AppSettings.I.SoundEnabled) return;
            if (Time.unscaledTime - lastClick < .04f) return;
            clip ??= global::DownloadedResources.Load<AudioClip>("DynastyLegacy/dlw_tablet_click");
            if (clip == null) return;
            if (source == null)
            {
                var host = new GameObject("DLWStationClickAudio");
                PersistentObjectUtility.DontDestroyOnLoad(host);
                source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.ignoreListenerPause = true;
            }
            lastClick = Time.unscaledTime;
            source.PlayOneShot(clip, .65f);
        }
    }

}
