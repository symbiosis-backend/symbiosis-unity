using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeObjectContourPulse : MonoBehaviour
    {
        private Graphic outline,selection;private Button target;private float started;private Color tint=Color.white;
        internal static void Attach(Graphic source,Button button,float startedAt)
        {
            var go=new GameObject(source.name+"IdlePulse",typeof(RectTransform),typeof(CanvasRenderer));
            Graphic pulse;
            if(source is DLWHomeHygieneContour hygiene)
            {var copy=go.AddComponent<DLWHomeHygieneContour>();copy.Configure(hygiene.Kind);pulse=copy;}
            else if(source is DLWHomeEntryScreenContour)
            {pulse=go.AddComponent<DLWHomeEntryScreenContour>();}
            else
            {var copy=go.AddComponent<Image>();copy.sprite=((Image)source).sprite;pulse=copy;}
            pulse.transform.SetParent(source.transform.parent,false);
            pulse.rectTransform.anchorMin=source.rectTransform.anchorMin;pulse.rectTransform.anchorMax=source.rectTransform.anchorMax;
            pulse.rectTransform.pivot=source.rectTransform.pivot;pulse.rectTransform.offsetMin=source.rectTransform.offsetMin;
            pulse.rectTransform.offsetMax=source.rectTransform.offsetMax;
            pulse.raycastTarget=false;pulse.color=Color.clear;
            var controller=pulse.gameObject.AddComponent<DLWHomeObjectContourPulse>();
            controller.outline=pulse;controller.selection=source;controller.target=button;controller.tint=source.color;
            controller.started=startedAt;
        }
        private void OnEnable()=>started=Time.unscaledTime;
        private void Update()
        {
            if(outline==null)return;
            float elapsed=Time.unscaledTime-started;
            float t=elapsed<5f?-1f:Mathf.Repeat(elapsed-5f,12f);
            bool available=target!=null && target.isActiveAndEnabled && target.interactable && selection!=null && !selection.gameObject.activeSelf;
            float alpha=available && t>=0f && t<1.4f?Mathf.Sin(t/1.4f*Mathf.PI)*.7f:0f;
            outline.color=new Color(tint.r,tint.g,tint.b,alpha*tint.a);
        }
    }
}
