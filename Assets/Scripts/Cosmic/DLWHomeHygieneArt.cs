using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal static class DLWHomeHygieneArt
    {
        internal static Image Build(RectTransform panel,UnityAction<int> choose,Func<bool> available)
        {
            var shade=DLWRestRoomArt.Build(panel,null,"DynastyLegacy/dlw_slums_hygiene_interior_v173","dlw.home.hygiene");
            if(shade==null)return null;
            panel.Find("RestChoices")?.gameObject.SetActive(false);
            panel.Find("RestTitlePlate")?.gameObject.SetActive(false);
            if(panel.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title)title.text=DLWMissingChildQuest.HomeGiftText("bathroom");
            DLWStationEntranceTitle.Attach(panel);
            var art=panel.Find("RestRoomArt/Interior") as RectTransform;if(art==null)return shade;
            DLWHomeHygieneMeter.Attach(art);
            float started=Time.unscaledTime;
            var dismiss=DLWObjectWindowUi.Button(art,"DismissHygieneInteraction","",()=>{
                foreach(var sequence in art.GetComponentsInChildren<DLWInteractionBubbleSequence>(true))sequence.gameObject.SetActive(false);
            },Vector2.zero,Vector2.one);
            dismiss.image.color=Color.clear;dismiss.transition=Selectable.Transition.None;dismiss.transform.SetAsFirstSibling();
            void Object(string name,int kind,int choice,string activity,Vector2 min,Vector2 max,Vector2 center,int seconds,int gain,int sol,int water)
            {
                var outline=new GameObject(name+"Outline",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeHygieneContour)).GetComponent<DLWHomeHygieneContour>();
                outline.transform.SetParent(art,false);DLWMarketUi.SetAnchors(outline.rectTransform,Vector2.zero,Vector2.one);
                outline.Configure(kind);outline.color=new Color(1f,.80f,.25f);outline.raycastTarget=false;outline.gameObject.SetActive(false);
                var bubbles=new GameObject(name+"Bubbles",typeof(RectTransform)).GetComponent<RectTransform>();
                bubbles.SetParent(art,false);DLWMarketUi.SetAnchors(bubbles,Vector2.zero,Vector2.one);bubbles.gameObject.SetActive(false);
                var sequence=bubbles.gameObject.AddComponent<DLWInteractionBubbleSequence>();sequence.SelectionHighlight=outline.gameObject;
                string text="<color=#E8BD62><b>"+GameLocalization.Text("dlw.home.activity."+activity)+"</b></color>\n"+
                    GameLocalization.Format("dlw.home.activity.hygiene_details",seconds,gain,sol,water);
                var action=DLWObjectWindowUi.Button(bubbles,name+"Action",text,()=>{
                    if(available!=null && !available())return;bubbles.gameObject.SetActive(false);choose?.Invoke(choice);
                },Vector2.zero,Vector2.one);
                DLWRadaMobileDialogue.StyleButton(action);DLWStationClickSound.Bind(action);
                var label=action.GetComponentInChildren<TMP_Text>(true);label.enableAutoSizing=false;label.fontSize=36;
                label.alignment=TextAlignmentOptions.MidlineLeft;label.textWrappingMode=TextWrappingModes.Normal;label.margin=new Vector4(24,18,24,18);
                float width=430f,height=Mathf.Max(170f,label.GetPreferredValues(text,width-48f,0f).y+40f);
                var rect=action.image.rectTransform;rect.anchorMin=rect.anchorMax=center;rect.pivot=new Vector2(.5f,.5f);
                rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(width,height);sequence.Add(rect);
                var hit=DLWObjectWindowUi.Button(art,name+"Hit","",()=>{if(available==null || available())sequence.Toggle();},min,max);
                hit.image.color=Color.clear;hit.transition=Selectable.Transition.None;
                foreach(var image in hit.GetComponentsInChildren<Image>(true))if(image!=hit.image)image.enabled=false;
                hit.transform.SetAsFirstSibling();
                DLWHomeObjectContourPulse.Attach(outline,hit,started);
            }
            Object("Mirror",0,2,"hygiene_full",new Vector2(.455f,.545f),new Vector2(.535f,.705f),new Vector2(.49f,.75f),40,80,35,3);
            Object("Shower",1,1,"shower",new Vector2(.635f,.19f),new Vector2(.79f,.78f),new Vector2(.71f,.65f),20,50,24,2);
            Object("Washstand",2,0,"wash",new Vector2(.435f,.24f),new Vector2(.55f,.53f),new Vector2(.49f,.50f),10,20,12,1);
            // Keep the full-art dismissal surface behind all three real hotspots.
            dismiss.transform.SetAsFirstSibling();
            foreach(string header in new[]{"EntranceTitlePlaque","Title","BackBounds","MinimizeBounds","CloseBounds"})panel.Find(header)?.SetAsLastSibling();
            return shade;
        }
    }
}
