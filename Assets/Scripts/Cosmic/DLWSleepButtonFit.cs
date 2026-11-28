using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepButtonFit : MonoBehaviour
    {
        private Button button;
        private TMP_Text label;
        private RectTransform icon;
        private bool iconLeft;
        private float lastWidth=-1f;
        private string lastText;
        internal static void Attach(Button button,RectTransform icon,bool iconLeft)
        {
            var fit=button.gameObject.AddComponent<DLWSleepButtonFit>();
            fit.button=button;fit.label=button.GetComponentInChildren<TMP_Text>();fit.icon=icon;fit.iconLeft=iconLeft;
            fit.label.enableAutoSizing=false;fit.label.fontSize=36f;fit.label.margin=Vector4.zero;
            fit.label.color=new Color(.94f,.76f,.39f);fit.label.fontStyle=FontStyles.Bold;
            fit.label.textWrappingMode=TextWrappingModes.Normal;
            fit.Resize();
        }
        private void LateUpdate(){Resize();}
        private void Resize()
        {
            if(button==null || button.transform.parent is not RectTransform parent)return;
            float maxWidth=Mathf.Max(150f,parent.rect.width*.34f);
            if(Mathf.Abs(lastWidth-maxWidth)<.5f && lastText==label.text)return;
            lastWidth=maxWidth;lastText=label.text;
            Vector2 preferred=label.GetPreferredValues(label.text,Mathf.Max(90f,maxWidth-130f),float.PositiveInfinity);
            float width=Mathf.Clamp(preferred.x+130f,Mathf.Min(240f,maxWidth),maxWidth);
            float height=Mathf.Clamp(preferred.y+28f,80f,130f);
            var bounds=button.image.rectTransform;bounds.sizeDelta=new Vector2(width,height);
            DLWPhoneHudStyle.Round(button.image,height*.5f,new Color(.64f,.46f,.27f,.9f));
            label.rectTransform.anchorMin=Vector2.zero;label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.offsetMin=new Vector2(iconLeft?96f:22f,8f);
            label.rectTransform.offsetMax=new Vector2(iconLeft?-22f:-96f,-8f);
            if(icon!=null)
            {
                icon.anchorMin=icon.anchorMax=new Vector2(iconLeft?0f:1f,.5f);
                icon.pivot=new Vector2(.5f,.5f);icon.sizeDelta=new Vector2(56f,56f);
                icon.anchoredPosition=new Vector2(iconLeft?49f:-49f,0f);
            }
        }
    }
}
