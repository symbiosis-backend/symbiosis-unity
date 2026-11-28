using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private Button moveLeftAction,moveRightAction;

        private static bool TableArt(Image image,string name,bool preserve=false)
        {
            var sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/TableStyle/"+name);
            if(sprite==null)return false;
            image.sprite=sprite;image.material=null;image.color=Color.white;image.preserveAspect=preserve;
            image.type=preserve || name=="felt"?Image.Type.Simple:Image.Type.Sliced;
            return true;
        }

        private void PhysicalAnchors(Vector2 center,float normalizedHeight,float widthToHeight,out Vector2 min,out Vector2 max)
        {
            float bodyWidth=Mathf.Max(1f,body.rect.width),bodyHeight=Mathf.Max(1f,body.rect.height);
            float normalizedWidth=normalizedHeight*(bodyHeight/bodyWidth)*widthToHeight;
            Vector2 half=new Vector2(normalizedWidth*.5f,normalizedHeight*.5f);
            min=center-half;max=center+half;
        }

        private Button TableButton(string name,string text,UnityEngine.Events.UnityAction action,Vector2 min,Vector2 max,bool primary=false)
        {
            var button=Button(body,name,text,action,min,max,primary);
            TableArt(button.GetComponent<Image>(),"nameplate");
            var caption=button.GetComponentInChildren<TMP_Text>();
            if(caption!=null)
            {
                caption.fontSizeMax=20;caption.fontSizeMin=13;caption.color=new Color(.19f,.09f,.035f);
                caption.textWrappingMode=TextWrappingModes.NoWrap;caption.overflowMode=TextOverflowModes.Ellipsis;
                caption.rectTransform.anchorMin=Vector2.zero;caption.rectTransform.anchorMax=Vector2.one;
                caption.rectTransform.offsetMin=new Vector2(18,12);caption.rectTransform.offsetMax=new Vector2(-18,-12);
            }
            return button;
        }

        private void BuildTableShell()
        {
            var felt=Panel(body,"FullTableFelt",new Color(.035f,.20f,.15f),Vector2.zero,Vector2.one);
            if(!TableArt(felt,"felt"))felt.color=new Color(.035f,.20f,.15f);
            felt.raycastTarget=false;
            TableButton("Rules",T("rules"),ShowRules,new Vector2(.80f,.918f),new Vector2(.885f,.985f));
            var back=TableButton("MainMenu",T(paymentBusy || requestBusy?"working":pendingRequest!=null && pendingOperation=="leave"?"retry":"main_menu"),ReturnToLobby,new Vector2(.895f,.918f),new Vector2(.982f,.985f));
            back.interactable=!paymentBusy && !requestBusy && (pendingRequest==null || pendingOperation=="leave");
            ShowWallet();
        }

        private void BuildRoundTabletop()
        {
            Seat(3,new Vector2(.085f,.72f));
            Seat(2,new Vector2(.50f,.91f));
            Seat(1,new Vector2(.915f,.72f));
            BuildTableDiscards();
            if(MatchFinished)return;

            PhysicalAnchors(new Vector2(.465f,.65f),.14f,128f/176f,out var indicatorMin,out var indicatorMax);
            Tile(body,IndicatorTile,indicatorMin,indicatorMax,-1,false);
            Label(body,"IndicatorCaption",T("indicator"),16,
                new Vector2(.405f,.55f),new Vector2(.505f,.575f),true).color=Cream;
            BuildPhysicalStock();
        }

        private void BuildTableDiscards()
        {
            BuildSeatDiscard(3,new Vector2(.24f,.52f));
            BuildSeatDiscard(2,new Vector2(.24f,.78f));
            BuildSeatDiscard(1,new Vector2(.76f,.78f));

            PhysicalAnchors(new Vector2(.76f,.52f),.14f,128f/176f,out var ownMin,out var ownMax);
            ownDiscardSlot=MakeDiscardSlot(body,"DiscardSeat0",ownMin,ownMax);
            discardRect=ownDiscardSlot.rectTransform;
            discardDropGlow=Panel(ownDiscardSlot.transform,"DropGlow",Color.clear,new Vector2(-.10f,-.05f),new Vector2(1.10f,1.05f));
            discardDropGlow.raycastTarget=false;
            discardSlotOutline=ownDiscardSlot.gameObject.AddComponent<Outline>();
            discardSlotOutline.effectDistance=new Vector2(3,-3);discardSlotOutline.enabled=false;
            discardCaption=Label(body,"OwnDiscardCaption",T("your_discard_pile"),15,
                new Vector2(ownMin.x-.045f,ownMin.y-.04f),new Vector2(ownMax.x+.045f,ownMin.y-.008f),true);
            discardCaption.color=Muted;
            ownDiscardFace=null;
            var own=SeatDiscard(0);
            if(own.HasValue)
            {
                var face=Face(ownDiscardSlot.transform,FaceIndex(own.Value),new Vector2(.06f,.04f),new Vector2(.94f,.96f));
                face.raycastTarget=false;ownDiscardFace=face.rectTransform;
            }
            UpdateDiscardHint(Vector2.zero,false);
            if(discardCaption!=null)discardCaption.text=T("your_discard_pile");
        }

        private void BuildSeatDiscard(int seat,Vector2 center)
        {
            PhysicalAnchors(center,.14f,128f/176f,out var min,out var max);
            var slot=MakeDiscardSlot(body,"DiscardSeat"+seat,min,max);
            var caption=Label(body,"DiscardOwner"+seat,SeatName(seat),14,
                new Vector2(min.x-.035f,min.y-.036f),new Vector2(max.x+.035f,min.y-.006f),true);
            caption.color=Muted;caption.richText=false;caption.overflowMode=TextOverflowModes.Ellipsis;
            var discard=SeatDiscard(seat);
            if(!discard.HasValue)return;
            var face=Face(slot.transform,FaceIndex(discard.Value),new Vector2(.06f,.04f),new Vector2(.94f,.96f));
            if(seat==3)
            {
                previousDiscardRect=face.rectTransform;
                var touch=face.gameObject.AddComponent<DLWOkeyTileTouch>();touch.Owner=this;touch.Kind=2;touch.TileId=discard.Value.Id;
            }
            else face.raycastTarget=false;
        }

        private void RefreshMoveActions()
        {
            bool allowed=!GestureLocked && selected>=0 && selected<MyHand.Count;
            if(moveLeftAction!=null)moveLeftAction.interactable=false;
            if(moveRightAction!=null)moveRightAction.interactable=false;
            if(!allowed)return;
            var ids=selectedTiles.Count>0?selectedTiles:new System.Collections.Generic.List<int>{MyHand[selected].Id};
            int first=rackLayout.SlotOf(ids[0]);
            if(moveLeftAction!=null)moveLeftAction.interactable=first>0 && rackLayout.PreviewMove(ids,first-1,true)!=null;
            if(moveRightAction!=null)moveRightAction.interactable=first+1<DLWOkeyRack.SlotCount && rackLayout.PreviewMove(ids,first+1,true)!=null;
        }

        private void BuildRoundActions()
        {
            moveLeftAction=moveRightAction=null;
            if(MatchFinished)
            {
                if(!resultSoundPlayed){resultSoundPlayed=true;StartCoroutine(ResultSound(WinnerSeat==0));}
                if(!OnlineMatch)
                {
                    var again=TableButton("Again",T("again")+" · "+entryCost+" SOL",StartPaidRound,
                        new Vector2(.165f,.918f),new Vector2(.295f,.985f),true);
                    again.interactable=!paymentBusy;
                }
                return;
            }

            BuildRackSideActions();
            if(pendingRequest!=null && !requestBusy && pendingOperation!="leave")
            {
                string key=pendingOperation=="draw"?"retry_draw":pendingOperation=="discard"?"retry_discard":pendingOperation=="declare-pairs"?"retry_pairs":"retry";
                TableButton("RetryPendingAction",T(key),Retry,new Vector2(.37f,.3925f),new Vector2(.63f,.4675f));
            }

            if(ownDiscardSlot!=null)
            {
                ownDiscardSlot.raycastTarget=true;
                var discard=ownDiscardSlot.gameObject.GetComponent<Button>();
                if(discard==null)discard=ownDiscardSlot.gameObject.AddComponent<Button>();
                discard.targetGraphic=ownDiscardSlot;discard.onClick.RemoveAllListeners();
                discard.onClick.AddListener(()=>
                {
                    DLWOkeyAudio.Play(gameObject,"menu_tap",.35f);
                    Discard();
                });
                discard.interactable=!requestBusy && pendingRequest==null &&
                    selected>=0 && selected<MyHand.Count && selectedTiles.Count<=1 && CanDiscardTile;
                discardAction=discard;
            }
        }
    }
}
