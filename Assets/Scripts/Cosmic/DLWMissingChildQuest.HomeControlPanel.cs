using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void OpenHomeControlPanel(RectTransform owner)
        {
            if(owner==null || owner.Find("HomeControlPanel")!=null)return;
            RectTransform page=null;
            page=StationSection(owner,"HomeControlPanel",HomeGiftText("control_panel"),()=>
            {page.gameObject.SetActive(false);Destroy(page.gameObject);});
            StyleHomeInspectionFrame(page);
            StartCoroutine(SyncHomeRoomRestoration(page));
            string[] rooms={"bedroom","hygiene_room","personal_storage"};
            string[] arts={"DynastyLegacy/dlw_lastlight_rest_interior_v117",
                "DynastyLegacy/dlw_slums_hygiene_interior_v173",DLWPersonalStorageArt.Resource};
            for(int i=0;i<rooms.Length;i++)
            {
                int index=i;float left=.035f+i*.32f;
                var card=new GameObject("RoomCard"+i,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                card.transform.SetParent(page,false);DLWRadaMobileDialogue.StylePanel(card);
                DLWMarketUi.SetAnchors(card.rectTransform,new Vector2(left,.18f),new Vector2(left+.29f,.83f));
                var heading=DLWObjectWindowUi.Label(card.transform,"RoomName",HomeGiftText(rooms[i]),44,
                    new Vector2(.035f,.82f),new Vector2(.965f,.97f));
                heading.enableAutoSizing=false;heading.alignment=TextAlignmentOptions.Center;
                heading.textWrappingMode=TextWrappingModes.Normal;heading.color=new Color(1f,.80f,.48f);
                var preview=RoomPreview(card.rectTransform,arts[i],new Vector2(.035f,.37f),new Vector2(.965f,.82f),true);
                DLWHomeRepairTape.Attach(preview,rooms[i]);
                var state=RepairLabel(card.rectTransform,"RoomStatus","",30,new Vector2(.04f,.235f),new Vector2(.96f,.315f));
                state.alignment=TextAlignmentOptions.Center;
                state.rectTransform.anchorMin=state.rectTransform.anchorMax=new Vector2(.5f,.13f);
                state.rectTransform.pivot=new Vector2(.5f,0f);
                state.rectTransform.anchoredPosition=new Vector2(0f,82f);
                state.rectTransform.sizeDelta=new Vector2(0f,76f);
                state.rectTransform.anchorMin=new Vector2(.04f,.13f);
                state.rectTransform.anchorMax=new Vector2(.96f,.13f);
                state.textWrappingMode=TextWrappingModes.Normal;
                card.gameObject.AddComponent<DLWHomeRoomCardState>().Configure(state,rooms[i]);
                var inspect=DLWObjectWindowUi.Button(card.transform,"InspectRoom"+i,HomeGiftText("inspect"),
                    ()=>OpenHomeRoomInspection(page,rooms[index],arts[index]),new Vector2(.07f,.055f),new Vector2(.93f,.225f));
                DLWRadaMobileDialogue.StyleButton(inspect);DLWStationClickSound.Bind(inspect);
                var caption=inspect.GetComponentInChildren<TMP_Text>(true);
                card.GetComponent<DLWHomeRoomCardState>().BindButton(caption,buttonRect:inspect.image.rectTransform);
                caption.fontSize=56;caption.fontSizeMin=caption.fontSizeMax=56;caption.enableAutoSizing=false;
                caption.alignment=TextAlignmentOptions.Center;caption.textWrappingMode=TextWrappingModes.NoWrap;
                caption.margin=new Vector4(28,8,28,8);
                var buttonRect=inspect.image.rectTransform;
                buttonRect.anchorMin=buttonRect.anchorMax=new Vector2(.5f,.13f);
                buttonRect.pivot=new Vector2(.5f,.5f);
                buttonRect.anchoredPosition=Vector2.zero;
                buttonRect.sizeDelta=new Vector2(Mathf.Ceil(caption.GetPreferredValues(caption.text).x)+64f,112f);
            }
            var allRooms=RepairButton(page,"AllRoomsMaintenance",RepairText("home_contract_button"),
                new Vector2(.27f,.035f),new Vector2(.73f,.145f),()=>OpenAllRoomsMiranContract(page));
            allRooms.GetComponentInChildren<TMP_Text>(true).fontSize=40;
        }
        private void OpenHomeRoomInspection(RectTransform owner,string room,string art)
        {
            OpenHomeRoomRepairWindow(owner,room,art);
        }
        private static RectTransform RoomPreview(RectTransform owner,string resource,Vector2 min,Vector2 max,bool fitArtwork=false)
        {
            var backing=new GameObject("RoomArtwork",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            backing.transform.SetParent(owner,false);DLWMarketUi.SetAnchors(backing.rectTransform,min,max);
            backing.color=new Color(.055f,.075f,.07f);backing.raycastTarget=false;
            if(fitArtwork)
            {
                var bounds=new GameObject("PreviewBounds",typeof(RectTransform)).GetComponent<RectTransform>();
                bounds.SetParent(owner,false);DLWMarketUi.SetAnchors(bounds,min,max);
                backing.transform.SetParent(bounds,false);
                var sprite=DLWHomeContentSprites.Load(resource);
                var fitter=backing.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio=sprite!=null?sprite.rect.width/sprite.rect.height:16f/9f;
            }
            var art=new GameObject("Picture",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(backing.transform,false);DLWMarketUi.SetAnchors(art.rectTransform,Vector2.zero,Vector2.one);
            art.sprite=DLWHomeContentSprites.Load(resource);art.preserveAspect=true;art.raycastTarget=false;
            return backing.rectTransform;
        }
        private static void StyleHomeInspectionFrame(RectTransform page)
        {
            page.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            DLWRadaMobileDialogue.StylePanel(page.GetComponent<Image>());
            if(page.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title)
            {
                DLWMarketUi.SetAnchors(title.rectTransform,new Vector2(.16f,.875f),new Vector2(.75f,.975f));
                title.fontSize=60;title.fontSizeMin=title.fontSizeMax=60;title.enableAutoSizing=false;
                title.alignment=TextAlignmentOptions.Center;
            }
        }
    }
}
