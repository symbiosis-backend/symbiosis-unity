using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeElectricPanelFeedback : MonoBehaviour
    {
        private Graphic contour;private Coroutine flash;private GameObject hint;
        private float pulseStarted;
        private static readonly Color Normal=new Color(1f,.80f,.25f,0f);
        internal void Configure(Graphic graphic){contour=graphic;contour.color=Normal;pulseStarted=Time.unscaledTime;}
        private void OnEnable()=>pulseStarted=Time.unscaledTime;
        private void Update()
        {
            if(contour==null || flash!=null)return;
            float elapsed=Time.unscaledTime-pulseStarted;
            float phase=Mathf.Repeat(elapsed,6f);
            // Four seconds off, then one soft pulse; never a permanent outline.
            float alpha=phase>=4f && phase<5.4f?Mathf.Sin((phase-4f)/1.4f*Mathf.PI)*.85f:0f;
            contour.color=new Color(1f,.80f,.25f,alpha);
        }
        internal void Deny()
        {
            if(DLWQuestNavigationLesson.ActiveOverlay!=null)return;
            Button target=null;
            foreach(var button in GetComponentsInChildren<Button>(true))
                if(button.name=="ElectricPanelHit"){target=button;break;}
            if(target!=null)
            {
                DLWQuestNavigationLesson.Show((RectTransform)transform,target,"HomeElectricPanelInfo",
                    DLWMissingChildQuest.HomeGiftText("electric_hint"),persist:false,
                    dismissCaption:DLWMissingChildQuest.HomeGiftText("electric_answer"));
                hint=DLWQuestNavigationLesson.ActiveOverlay;
            }
            if(flash!=null)StopCoroutine(flash);
            flash=StartCoroutine(Blink());
        }
        private IEnumerator Blink()
        {
            for(int i=0;i<6;i++)
            {
                if(contour==null)yield break;
                contour.color=new Color(1f,.15f,.10f,i%2==0?1f:.18f);
                yield return new WaitForSecondsRealtime(.14f);
            }
            if(contour!=null)contour.color=Normal;pulseStarted=Time.unscaledTime;flash=null;
        }
        private void OnDisable()
        {StopAllCoroutines();flash=null;if(contour!=null)contour.color=Normal;
            if(hint!=null && DLWQuestNavigationLesson.ActiveOverlay==hint)DLWQuestNavigationLesson.CancelActive();hint=null;}
    }
}
