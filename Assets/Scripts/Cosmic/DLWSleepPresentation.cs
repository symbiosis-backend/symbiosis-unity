using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepPresentation : MonoBehaviour
    {
        private AudioSource sound;
        private DLWSleepEyelids eyelids;
        private Image focusShade;
        private float started, closure;
        private bool returning;
        internal static DLWSleepPresentation Build(RectTransform parent)
        {
            var art = new GameObject("SleepRoom", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(parent, false);
            DLWMarketUi.SetAnchors(art.rectTransform, Vector2.zero, Vector2.one);
            art.sprite = DLWHomeContentSprites.Load("DynastyLegacy/dlw_lastlight_rest_interior_v117");
            art.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1520f / 745f;
            var focus = new GameObject("SleepSelection", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            focus.transform.SetParent(art.transform, false);
            DLWMarketUi.SetAnchors(focus.rectTransform, Vector2.zero, Vector2.one);
            focus.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_sleep_room_focus_v2");
            focus.raycastTarget = false;
            var effect = art.gameObject.AddComponent<DLWSleepPresentation>();
            effect.started = Time.unscaledTime;
            effect.focusShade = focus;
            var eye = new GameObject("SleepEyelids",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSleepEyelids));
            eye.transform.SetParent(art.transform,false);
            DLWMarketUi.SetAnchors((RectTransform)eye.transform,Vector2.zero,Vector2.one);
            effect.eyelids = eye.GetComponent<DLWSleepEyelids>();
            effect.eyelids.raycastTarget = false;
            effect.SetClosure(0f);
            effect.sound = art.gameObject.AddComponent<AudioSource>();
            effect.sound.playOnAwake = false;
            effect.sound.spatialBlend = 0f;
            effect.sound.loop = false;
            effect.sound.volume = .32f;
            effect.sound.clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/dlw_sleep_snoring_300s");
            effect.sound.mute = AppSettings.I != null && !AppSettings.I.SoundEnabled;
            if (effect.sound.clip != null) effect.StartCoroutine(effect.LoadAndPlay());
            else Debug.LogWarning("[HomeSleep] Missing sleep audio resource.");
            return effect;
        }
        private void SetClosure(float value)
        {
            closure=Mathf.Clamp01(value);
            if(eyelids!=null)eyelids.SetClosure(closure);
        }
        private IEnumerator LoadAndPlay()
        {
            var clip=sound.clip;
            if(clip.loadState==AudioDataLoadState.Unloaded)clip.LoadAudioData();
            while(clip.loadState==AudioDataLoadState.Loading)yield return null;
            if(sound==null || !isActiveAndEnabled)yield break;
            if(clip.loadState==AudioDataLoadState.Loaded)sound.Play();
            else Debug.LogWarning("[HomeSleep] Sleep audio could not be loaded.");
        }
        private void Update()
        {
            if(sound!=null)sound.mute=AppSettings.I!=null && !AppSettings.I.SoundEnabled;
            if(returning || eyelids==null)return;
            float elapsed=Time.unscaledTime-started;
            if(elapsed<.25f)SetClosure(Mathf.SmoothStep(0f,1f,elapsed/.25f));
            else if(elapsed<.38f)SetClosure(1f);
            else if(elapsed<.72f)SetClosure(1f-Mathf.SmoothStep(0f,1f,(elapsed-.38f)/.34f));
            else if(elapsed<1.05f)SetClosure(0f);
            else SetClosure(Mathf.SmoothStep(0f,1f,Mathf.Clamp01((elapsed-1.05f)/.55f)));
        }
        internal IEnumerator ReturnToRoom()
        {
            returning=true;
            StopSound();
            float from=closure;
            float focus=focusShade!=null?focusShade.color.a:0f;
            float elapsed=0f;
            while(elapsed<1.3f && eyelids!=null)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/1.3f));
                SetClosure(Mathf.Lerp(from,0f,t));
                if(focusShade!=null)focusShade.color=new Color(1f,1f,1f,focus*(1f-t));
                yield return null;
            }
        }
        internal void StopSound(){if(sound!=null)sound.Stop();}
        private void OnDisable(){StopSound();}
    }
}
