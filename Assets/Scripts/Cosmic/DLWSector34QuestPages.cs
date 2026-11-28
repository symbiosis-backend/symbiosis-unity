using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation paging only. No quest mutation until the last-page action is pressed.
    internal sealed class DLWSector34QuestPages : MonoBehaviour
    {
        private RectTransform frame;
        private TMP_Text body,counter,hint,advanceLabel;
        private Button advance,back;
        private Action commit,close;
        private string finalLabel;
        private int page=1,pages=1;
        private bool measured,readOnly;
        private Vector2 measuredSize;
        private readonly Vector3[] corners=new Vector3[4];
        internal void Configure(RectTransform owner,TMP_Text text,Button primary,Button previous,
            TMP_Text pageCounter,TMP_Text objective,string lastLabel,Action confirmed,Action cancelled,bool overview=false)
        {
            frame=owner;body=text;advance=primary;back=previous;counter=pageCounter;hint=objective;
            finalLabel=lastLabel;commit=confirmed;close=cancelled;readOnly=overview;
            body.overflowMode=TextOverflowModes.Page;body.pageToDisplay=1;body.enableAutoSizing=false;
            advanceLabel=advance.GetComponentInChildren<TMP_Text>();
            advance.onClick.RemoveAllListeners();advance.onClick.AddListener(Continue);
            back.onClick.RemoveAllListeners();back.onClick.AddListener(Previous);
            FitViewport();Refresh();
        }
        private void FitViewport()
        {
            if(frame==null || frame.parent is not RectTransform parent)return;
            var canvas=frame.GetComponentInParent<Canvas>();
            var viewport=canvas!=null?canvas.rootCanvas.transform as RectTransform:null;
            if(viewport==null || viewport==frame)return;
            viewport.GetWorldCorners(corners);
            frame.anchorMin=frame.anchorMax=Vector2.zero;
            frame.offsetMin=(Vector2)parent.InverseTransformPoint(corners[0])-parent.rect.min;
            frame.offsetMax=(Vector2)parent.InverseTransformPoint(corners[2])-parent.rect.min;
        }
        private void LateUpdate()
        {
            FitViewport();
            if(body==null)return;
            if(!measured || body.rectTransform.rect.size!=measuredSize)Refresh();
            LayoutButtons();
        }
        private void Refresh()
        {
            if(body==null || body.rectTransform.rect.width<=1 || body.rectTransform.rect.height<=1)return;
            measuredSize=body.rectTransform.rect.size;
            body.ForceMeshUpdate();pages=Mathf.Max(1,body.textInfo.pageCount);
            page=Mathf.Clamp(page,1,pages);body.pageToDisplay=page;measured=true;
            counter.text=pages>1?page+" / "+pages:"";
            advanceLabel.text=page<pages?GameLocalization.Text("dlw.hud.guide_next"):finalLabel;
            advance.gameObject.SetActive(!readOnly || page<pages);
            if(hint!=null)hint.gameObject.SetActive(page==pages);
            LayoutButtons();
        }
        private void LayoutButtons()
        {
            if(frame==null || advance==null || back==null)return;
            var backLabel=back.GetComponentInChildren<TMP_Text>();
            if(backLabel==null || advanceLabel==null)return;
            float available=frame.rect.width*.90f;
            if(available<=0)return;
            const float gap=32f,padding=64f;
            float maxWidth=(available-gap)*.5f;
            float leftWidth=Mathf.Min(maxWidth,Mathf.Max(180f,backLabel.GetPreferredValues(backLabel.text,float.PositiveInfinity,float.PositiveInfinity).x+padding));
            float rightWidth=Mathf.Min(maxWidth,Mathf.Max(180f,advanceLabel.GetPreferredValues(advanceLabel.text,float.PositiveInfinity,float.PositiveInfinity).x+padding));
            foreach(var label in new[]{backLabel,advanceLabel})
            {
                label.alignment=TextAlignmentOptions.Center;label.margin=new Vector4(28,8,28,8);
            }
            // Inner edges straddle the bottom centre; labels may change on the final page.
            var left=back.image.rectTransform;var right=advance.image.rectTransform;
            left.anchorMin=left.anchorMax=right.anchorMin=right.anchorMax=new Vector2(.5f,.105f);
            left.pivot=new Vector2(1,.5f);right.pivot=new Vector2(0,.5f);
            left.anchoredPosition=new Vector2(-gap*.5f,0);right.anchoredPosition=new Vector2(gap*.5f,0);
            float height=Mathf.Max(96f,Mathf.Max(backLabel.GetPreferredValues(backLabel.text,leftWidth-56f,float.PositiveInfinity).y,
                advanceLabel.GetPreferredValues(advanceLabel.text,rightWidth-56f,float.PositiveInfinity).y)+24f);
            left.sizeDelta=new Vector2(leftWidth,height);right.sizeDelta=new Vector2(rightWidth,height);
            if(!advance.gameObject.activeSelf)
            {
                left.pivot=new Vector2(.5f,.5f);left.anchoredPosition=Vector2.zero;
            }
        }
        private void Continue()
        {
            if(!measured || !advance.interactable)return;
            Refresh();
            if(page<pages){page++;body.pageToDisplay=page;Refresh();}
            else commit?.Invoke();
        }
        private void Previous()
        {
            if(!advance.interactable)return;
            if(page>1){page--;body.pageToDisplay=page;Refresh();}
            else close?.Invoke();
        }
    }
}
