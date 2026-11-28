using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepUiReveal : MonoBehaviour
    {
        private CanvasGroup group;
        private float started,readyAt;
        private bool ready;
        internal static DLWSleepUiReveal Attach(GameObject root,bool waitForReady=false)
        {
            var effect=root.AddComponent<DLWSleepUiReveal>();
            if(!root.TryGetComponent<CanvasGroup>(out var group))group=root.AddComponent<CanvasGroup>();
            effect.group=group;effect.started=Time.unscaledTime;effect.ready=!waitForReady;effect.readyAt=Time.unscaledTime;
            group.alpha=0f;group.interactable=group.blocksRaycasts=false;
            return effect;
        }
        internal static IEnumerator HideInterface(RectTransform root,Transform scene)
        {
            foreach(var reveal in root.GetComponentsInChildren<DLWSleepUiReveal>(true))reveal.enabled=false;
            foreach(var facts in root.GetComponentsInChildren<DLWSleepLoreFacts>(true))facts.enabled=false;
            var groups=new List<CanvasGroup>();var alphas=new List<float>();
            foreach(Transform child in root)
            {
                if(child==scene || !child.gameObject.activeSelf)continue;
                if(!child.TryGetComponent<CanvasGroup>(out var group))group=child.gameObject.AddComponent<CanvasGroup>();
                groups.Add(group);alphas.Add(group.alpha);
                group.interactable=group.blocksRaycasts=false;
            }
            float elapsed=0f;
            while(elapsed<.35f)
            {
                elapsed+=Time.unscaledDeltaTime;
                float t=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/.35f));
                for(int i=0;i<groups.Count;i++)if(groups[i]!=null)groups[i].alpha=alphas[i]*(1f-t);
                yield return null;
            }
        }
        internal void Ready(){if(ready)return;ready=true;readyAt=Time.unscaledTime;}
        private void Update()
        {
            if(!ready)return;
            float t=Mathf.Clamp01((Time.unscaledTime-Mathf.Max(started+1.8f,readyAt))/.65f);
            group.alpha=Mathf.SmoothStep(0f,1f,t);
            group.interactable=group.blocksRaycasts=t>=1f;
            if(t>=1f)enabled=false;
        }
    }
}
