using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private readonly DLWOkeyRack rackLayout=new DLWOkeyRack();
        private readonly Dictionary<int,RectTransform> handViews=new Dictionary<int,RectTransform>();
        private readonly Dictionary<int,GameObject> handHighlights=new Dictionary<int,GameObject>();
        private readonly List<int> selectedTiles=new List<int>();
        private readonly Dictionary<int,int> previewSlots=new Dictionary<int,int>();
        private RectTransform rackRect,stockRect,stockTopRect,discardRect,ownDiscardFace,previousDiscardRect,dragRoot,insertionMarker;
        private Button discardAction;
        private DLWOkeyTileTouch pressedTouch,dragTouch;
        private int[] dragTiles;
        private int dragKind,dragAnchor,drawTarget=-1;
        private string interactionMessage;
        private bool layoutReady,draggingTiles,deferredRound,flightActive;
        private Vector2 dragOrigin;
        private HashSet<int> beforeDraw;
        private Vector2 actionOrigin;
        private int pendingDiscardId=-1,pendingDiscardFace;
        private bool awaitingDraw;
        private RectTransform flight;
        private Image hiddenFlightTarget;
        private Coroutine flightRoutine;

        private bool GestureLocked=>(rules==null && !OnlineMatch) || helpOpen || SortChoicesOpen || paymentBusy || requestBusy || pendingRequest!=null || !focused || paused || MatchFinished || flightActive;
        private bool CanDrawTile=>!GestureLocked && CurrentSeat==0 && NeedsDraw;
        private bool CanDiscardTile=>!GestureLocked && CurrentSeat==0 && !NeedsDraw;
        private Sprite SeatAvatar(int relative)
        {
            if(relative==0)return DLWOkeyProfileAvatar.Local();
            if(OnlineMatch && currentTable.players!=null)foreach(var player in currentTable.players)
                if(player.seatIndex==AbsoluteSeat(relative))return DLWOkeyProfileAvatar.BuiltIn(player.avatarId,player.gender);
            return DLWOkeyProfileAvatar.BuiltIn(1+relative*2,relative==2?"female":"male");
        }
        private float rackFrameMinX=.035f;
        private void BuildPhysicalStock()
        {
            float stockWidth=.14f*body.rect.height/Mathf.Max(1f,body.rect.width)*128f/176f;
            stockRect=Panel(body,"ClosedStock",Color.clear,new Vector2(.535f-stockWidth*.5f,.58f),new Vector2(.535f+stockWidth*.5f,.72f)).rectTransform;
            // One shared pile; shallow edge layers suggest thickness without rendering many fake stacks.
            stockTopRect=null;
            int layers=Mathf.Min(6,StockCount);
            for(int layer=0;layer<layers;layer++)
            {
                var back=Face(stockRect,53,Vector2.zero,Vector2.one);back.raycastTarget=false;
                back.rectTransform.anchoredPosition=new Vector2(layer*1.2f,layer*1.6f);stockTopRect=back.rectTransform;
                back.color=CanDrawTile?Color.white:new Color(.87f,.89f,.85f);
            }
            if(StockCount>0)
            {
                Label(stockTopRect,"StockCount",StockCount.ToString(),22,new Vector2(.08f,.25f),new Vector2(.92f,.75f),true).color=new Color(.19f,.09f,.035f);
                var touch=stockRect.gameObject.AddComponent<DLWOkeyTileTouch>();touch.Owner=this;touch.Kind=1;touch.TileId=-1;
                Label(body,"DrawHint",T("draw"),16,new Vector2(.505f,.55f),new Vector2(.625f,.575f),true).color=CanDrawTile?Gold:Muted;
            }
            else
            {
                var end=Button(stockRect,"DrawStock",T("end_draw"),()=>Draw(false),new Vector2(-.25f,.20f),new Vector2(1.25f,.78f));
                end.interactable=CanDrawTile;
            }
        }
        private static int FaceIndex(DLWOkeyRules.Tile tile)=>tile.IsFalseJoker?52:tile.Color*13+tile.Number-1;
        private int HandIndex(int tileId)
        {for(int i=0;i<MyHand.Count;i++)if(MyHand[i].Id==tileId)return i;return -1;}
        private List<int> OwnedIds(){var result=new List<int>(MyHand.Count);foreach(var tile in MyHand)result.Add(tile.Id);return result;}
        private void ArrangeRack()
        {
            rackLayout.Reset(OwnedIds(),true);
            layoutReady=true;
        }
        private void SyncRack()
        {
            var ids=OwnedIds();
            bool membershipChanged=layoutReady && !RackMembershipMatches(ids);
            if(!layoutReady)ArrangeRack();else rackLayout.Sync(ids);
            if(membershipChanged)rackSortMode=null;
            if(awaitingDraw && beforeDraw!=null)
            {
                foreach(int id in ids)if(!beforeDraw.Contains(id))
                {
                    if(drawTarget>=0)rackLayout.Move(new[]{id},drawTarget,true);
                    selected=HandIndex(id);selectedTiles.Clear();selectedTiles.Add(id);break;
                }
            }
            selectedTiles.RemoveAll(id=>!ids.Contains(id));
        }
        private bool RackMembershipMatches(List<int> ids)
        {
            int count=0;
            foreach(int id in rackLayout.Slots)
            {
                if(id==DLWOkeyRack.Empty)continue;
                count++;
                if(!ids.Contains(id))return false;
            }
            return count==ids.Count;
        }
        private void RackGeometry(out float left,out float pitch,out float height)
        {
            left=DLWOkeyTableGeometry.InnerLeft/DLWOkeyTableGeometry.NativeWidth;
            pitch=DLWOkeyTableGeometry.Pitch/DLWOkeyTableGeometry.NativeWidth;
            height=DLWOkeyTableGeometry.TileHeight/DLWOkeyTableGeometry.NativeHeight;
        }
        private void RackCell(int slot,out Vector2 min,out Vector2 max)
        {
            var cell=DLWOkeyTableGeometry.Cell(slot);
            min=new Vector2(cell.X,cell.Y);max=new Vector2(cell.X+cell.Width,cell.Y+cell.Height);
        }
        private readonly Sprite[] snugSprites=new Sprite[54];
        private Image RackFace(Transform parent,int index,Vector2 min,Vector2 max)
        {
            var image=Face(parent,index,min,max);
            if(snugSprites[index]==null && image.sprite!=null)
            {
                // Original atlas has an outer gutter. Crop it consistently for rack and drag ghosts.
                snugSprites[index]=Sprite.Create(image.sprite.texture,
                    new Rect(index%8*128+4,1232-(index/8+1)*176+8,118,167),new Vector2(.5f,.5f),100);
            }
            if(snugSprites[index]!=null)image.sprite=snugSprites[index];
            return image;
        }
        private void BuildRack()
        {
            handViews.Clear();handHighlights.Clear();discardAction=null;moveLeftAction=moveRightAction=null;
            var frame=DLWOkeyTableGeometry.Frame(body.rect.width,body.rect.height);
            rackFrameMinX=frame.X;
            rackRect=Panel(body,"Rack",Color.white,new Vector2(frame.X,frame.Y),new Vector2(frame.X+frame.Width,frame.Y+frame.Height)).rectTransform;
            if(!TableArt(rackRect.GetComponent<Image>(),"rack"))Art(rackRect.GetComponent<Image>(),"rack",false);
            rackRect.GetComponent<Image>().type=Image.Type.Simple;
            for(int slot=0;slot<DLWOkeyRack.SlotCount;slot++)
            {
                RackCell(slot,out var min,out var max);
                // Keep empty wood quiet; the insertion marker appears only during a real drag.
                int id=rackLayout.Slots[slot],index=HandIndex(id);
                if(index<0)continue;
                var tile=MyHand[index];
                var face=RackFace(rackRect,FaceIndex(tile),min,max);
                var touch=face.gameObject.AddComponent<DLWOkeyTileTouch>();touch.Owner=this;touch.Kind=0;touch.TileId=id;
                handViews[id]=face.rectTransform;
                var highlight=Panel(face.transform,"Selected",Color.white,Vector2.zero,Vector2.one);Art(highlight,"selected",true);highlight.raycastTarget=false;
                handHighlights[id]=highlight.gameObject;highlight.gameObject.SetActive(selectedTiles.Contains(id));
                if(IsWildTile(tile))Label(face.transform,"Wild","✦",19,new Vector2(.65f,.71f),new Vector2(.97f,.97f),true).color=Gold;
            }
            insertionMarker=Panel(rackRect,"InsertionMarker",Gold,Vector2.zero,Vector2.zero).rectTransform;
            insertionMarker.GetComponent<Image>().raycastTarget=false;insertionMarker.gameObject.SetActive(false);
        }
        private bool ValidGroup(IReadOnlyList<int> ids)
        {
            var tiles=new List<DLWOkeyRules.Tile>(ids.Count);
            foreach(int id in ids){int index=HandIndex(id);if(index<0)return false;tiles.Add(MyHand[index]);}
            if(tiles.Count==2)return IsWildTile(tiles[0]) || IsWildTile(tiles[1]) || (tiles[0].Color==tiles[1].Color && tiles[0].Number==tiles[1].Number);
            return DLWOkeyRules.ValidateMeld(tiles,WildColor,WildNumber);
        }
        private void Highlight(int tileId,bool group)
        {
            interactionMessage=null;
            selected=HandIndex(tileId);selectedTiles.Clear();
            if(selected<0)return;
            var ids=group?rackLayout.FindGroup(tileId,ValidGroup):new[]{tileId};
            foreach(int id in ids)selectedTiles.Add(id);
            foreach(var pair in handHighlights)if(pair.Value!=null)pair.Value.SetActive(selectedTiles.Contains(pair.Key));
            if(discardAction!=null)discardAction.interactable=selectedTiles.Count==1 && CanDiscardTile;
            RefreshMoveActions();
        }
        internal bool PointerPressed(DLWOkeyTileTouch touch)
        {
            if(touch==null || pressedTouch!=null || GestureLocked)return false;
            pressedTouch=touch;return true;
        }
        internal void PointerReleased(DLWOkeyTileTouch touch){if(pressedTouch==touch)pressedTouch=null;}
        internal void PointerObjectDisabled(DLWOkeyTileTouch touch)
        {if(pressedTouch==touch)pressedTouch=null;if(dragTouch==touch)CancelTileDrag();}
        private void TickGestures()
        {
            if(pressedTouch!=null && !GestureLocked && pressedTouch.PointerDown && !pressedTouch.Held && !draggingTiles && pressedTouch.Kind==0 && Time.unscaledTime-pressedTouch.PressedAt>=.38f)
            {pressedTouch.Held=true;Highlight(pressedTouch.TileId,true);DLWOkeyAudio.Play(gameObject,"tile_pick",.32f);}
            if(draggingTiles)
            {
                foreach(var pair in previewSlots)if(handViews.TryGetValue(pair.Key,out var view) && view!=null)
                {RackCell(pair.Value,out var min,out var max);view.anchorMin=Vector2.Lerp(view.anchorMin,min,Time.unscaledDeltaTime*22);view.anchorMax=Vector2.Lerp(view.anchorMax,max,Time.unscaledDeltaTime*22);}
            }
            if(deferredRound && !draggingTiles && !flightActive && pressedTouch==null && (rules!=null || OnlineMatch))
            {deferredRound=false;RenderRound();}
        }
        internal void TapTile(DLWOkeyTileTouch touch)
        {
            if(GestureLocked)return;
            if(touch.Kind==0){Highlight(touch.TileId,false);DLWOkeyAudio.Play(gameObject,"tile_pick",.32f);}
            else if(CanDrawTile){PrepareDraw(touch.Kind==2,-1);Draw(touch.Kind==2);}
        }
        internal bool BeginTileDrag(DLWOkeyTileTouch touch,Vector2 screen,bool wholeGroup)
        {
            if(GestureLocked || draggingTiles || (pressedTouch!=null && pressedTouch!=touch) || (touch.Kind!=0 && !CanDrawTile))return false;
            if(touch.Kind==0)
            {
                Highlight(touch.TileId,wholeGroup);if(selectedTiles.Count==0)return false;
                dragTiles=selectedTiles.ToArray();
            }
            else dragTiles=Array.Empty<int>();
            draggingTiles=true;dragTouch=touch;dragKind=touch.Kind;dragOrigin=screen;
            dragAnchor=dragKind==0?Mathf.Max(0,Array.IndexOf(dragTiles,touch.TileId)):0;
            dragRoot=Panel(safe,"DraggedTiles",Color.clear,Vector2.one*.5f,Vector2.one*.5f).rectTransform;
            dragRoot.GetComponent<Image>().raycastTarget=false;
            var group=dragRoot.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
            int count=Mathf.Max(1,dragTiles.Length);RackGeometry(out _,out float rackPitch,out _);float width=rackPitch*rackRect.rect.width;
            dragRoot.sizeDelta=new Vector2(width*count,width*167f/118f);
            for(int i=0;i<count;i++)
            {
                int face=53;
                if(dragKind==0)face=FaceIndex(MyHand[HandIndex(dragTiles[i])]);
                else if(dragKind==2 && CurrentPreviousDiscard.HasValue)face=FaceIndex(CurrentPreviousDiscard.Value);
                RackFace(dragRoot,face,new Vector2(i/(float)count,0),new Vector2((i+1)/(float)count,1)).raycastTarget=false;
            }
            foreach(int id in dragTiles)if(handViews.TryGetValue(id,out var view))view.GetComponent<Image>().color=new Color(1,1,1,.22f);
            MoveTileDrag(screen);DLWOkeyAudio.Play(gameObject,"tile_pick",.35f);return true;
        }
        internal void MoveTileDrag(Vector2 screen)
        {
            if(!draggingTiles || dragRoot==null)return;
            UpdateDiscardHint(screen,true);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,screen,null,out var point);
            int count=Mathf.Max(1,dragTiles.Length);float tileWidth=dragRoot.rect.width/count;
            dragRoot.anchoredPosition=point+new Vector2((count*.5f-dragAnchor-.5f)*tileWidth,70f);
            int target=GroupTarget(DropSlot(screen));previewSlots.Clear();insertionMarker.gameObject.SetActive(false);
            if(target<0 || (dragKind!=0 && !CanDrawTile)){RestoreRackPreview();return;}
            if(dragKind==0)
            {
                var preview=rackLayout.PreviewMove(dragTiles,target,true);if(preview==null){RestoreRackPreview();return;}
                for(int slot=0;slot<preview.Count;slot++)if(preview[slot]>=0 && Array.IndexOf(dragTiles,preview[slot])<0)previewSlots[preview[slot]]=slot;
            }
            else RestoreRackPreview();
            RackCell(target,out var min,out var max);
            // A compact underline marks the destination, without drawing a full-height divider across the rack.
            var markerPoint=new Vector2((min.x+max.x)*.5f,min.y+(max.y-min.y)*.025f);
            Place(insertionMarker,markerPoint,markerPoint);
            insertionMarker.sizeDelta=new Vector2(Mathf.Min(24f,rackRect.rect.width*(max.x-min.x)*.42f),3f);
            insertionMarker.gameObject.SetActive(true);
        }
        private void RestoreRackPreview()
        {
            foreach(var pair in handViews)
            {
                if(dragTiles!=null && Array.IndexOf(dragTiles,pair.Key)>=0)continue;
                int slot=rackLayout.SlotOf(pair.Key);if(slot>=0)previewSlots[pair.Key]=slot;
            }
        }
        private int DropSlot(Vector2 screen)
        {
            if(rackRect==null || !RectTransformUtility.RectangleContainsScreenPoint(rackRect,screen,null))return -1;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rackRect,screen,null,out var point);
            var rect=rackRect.rect;float x=(point.x-rect.xMin)/rect.width,y=(point.y-rect.yMin)/rect.height;
            return DLWOkeyTableGeometry.Hit(x,y);
        }
        private int GroupTarget(int slot)
        {
            if(slot<0 || dragKind!=0)return slot;
            int count=Mathf.Max(1,dragTiles?.Length??1),row=slot/DLWOkeyRack.Columns,column=slot%DLWOkeyRack.Columns;
            return row*DLWOkeyRack.Columns+Mathf.Clamp(column-dragAnchor,0,DLWOkeyRack.Columns-count);
        }
        internal void EndTileDrag(Vector2 screen)
        {
            if(!draggingTiles)return;
            int target=GroupTarget(DropSlot(screen));var ids=dragTiles;int kind=dragKind;
            bool discard=discardRect!=null && RectTransformUtility.RectangleContainsScreenPoint(discardRect,screen,null);
            CancelTileDrag();
            if(kind==0 && target>=0)
            {
                if(rackLayout.Move(ids,target,true)){rackSortMode=null;DLWOkeyAudio.Play(gameObject,"tile_place",.4f);}
                else DLWOkeyAudio.Play(gameObject,"error",.25f);
                RenderRound();
            }
            else if(kind==0 && discard && ids.Length==1 && CanDiscardTile)
            {selected=HandIndex(ids[0]);PrepareDiscard(ids[0],screen);Discard();}
            else if(kind!=0 && target>=0 && CanDrawTile)
            {PrepareDraw(kind==2,target);Draw(kind==2);}
            else
            {
                interactionMessage=discard?(ids.Length>1?T("group_rack_only"):NeedsDraw?T("draw_first"):T("not_your_turn")):T("drop_cancelled");
                DLWOkeyAudio.Play(gameObject,"error",.22f);RenderRound();
            }
        }
        private void CancelTileDrag()
        {
            var pressed=pressedTouch;var dragged=dragTouch;
            draggingTiles=false;dragTouch=null;pressedTouch=null;dragTiles=null;previewSlots.Clear();
            if(pressed!=null)pressed.CancelFromOwner();
            if(dragged!=null && dragged!=pressed)dragged.CancelFromOwner();
            UpdateDiscardHint(Vector2.zero,false);
            if(dragRoot!=null)Destroy(dragRoot.gameObject);dragRoot=null;
            if(insertionMarker!=null)insertionMarker.gameObject.SetActive(false);
            foreach(var pair in handViews)if(pair.Value!=null)
            {pair.Value.GetComponent<Image>().color=Color.white;int slot=rackLayout.SlotOf(pair.Key);if(slot>=0){RackCell(slot,out var min,out var max);Place(pair.Value,min,max);}}
        }
        private void PrepareDraw(bool previous,int target)
        {
            beforeDraw=new HashSet<int>(OwnedIds());awaitingDraw=true;drawTarget=target;
            if(drawTarget<0)
            {
                for(int row=0;row<2;row++)
                {
                    int last=-1;for(int col=0;col<DLWOkeyRack.Columns;col++)if(rackLayout.Slots[row*DLWOkeyRack.Columns+col]>=0)last=col;
                    if(last<DLWOkeyRack.Columns-1){drawTarget=row*DLWOkeyRack.Columns+last+1;break;}
                }
            }
            actionOrigin=ScreenCenter(previous?previousDiscardRect:(stockTopRect!=null?stockTopRect:stockRect));
        }
        private void PrepareDiscard(int id,Vector2? screen=null)
        {
            int index=HandIndex(id);if(index<0)return;pendingDiscardId=id;pendingDiscardFace=FaceIndex(MyHand[index]);
            actionOrigin=screen??(handViews.TryGetValue(id,out var view)?ScreenCenter(view):ScreenCenter(rackRect));
        }
        private static Vector2 ScreenCenter(RectTransform rect)=>rect==null?Vector2.zero:RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        private void AnimateAcceptedMove()
        {
            if(awaitingDraw && beforeDraw!=null)foreach(var tile in MyHand)if(!beforeDraw.Contains(tile.Id))
            {
                awaitingDraw=false;beforeDraw=null;drawTarget=-1;
                if(handViews.TryGetValue(tile.Id,out var target))StartTileFlight(FaceIndex(tile),actionOrigin,target);
                return;
            }
            if(pendingDiscardId>=0 && HandIndex(pendingDiscardId)<0)
            {pendingDiscardId=-1;StartTileFlight(pendingDiscardFace,actionOrigin,ownDiscardFace??discardRect);}
        }
        private void StartTileFlight(int face,Vector2 from,RectTransform to)
        {
            if(to==null)return;if(flightRoutine!=null)StopCoroutine(flightRoutine);if(flight!=null)Destroy(flight.gameObject);
            flightRoutine=StartCoroutine(TileFlight(face,from,to));
        }
        private IEnumerator TileFlight(int face,Vector2 from,RectTransform target)
        {
            flightActive=true;
            hiddenFlightTarget=target.GetComponent<Image>();
            if(hiddenFlightTarget!=null)hiddenFlightTarget.color=new Color(1,1,1,0);
            flight=Face(safe,face,Vector2.one*.5f,Vector2.one*.5f).rectTransform;flight.GetComponent<Image>().raycastTarget=false;
            flight.sizeDelta=new Vector2(80,110);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,from,null,out var start);
            Vector2 end=Vector2.zero;RectTransformUtility.ScreenPointToLocalPointInRectangle(safe,ScreenCenter(target),null,out end);
            for(float time=0;time<.20f;time+=Time.unscaledDeltaTime)
            {if(flight==null)break;float t=Mathf.SmoothStep(0,1,time/.2f);flight.anchoredPosition=Vector2.Lerp(start,end,t)+Vector2.up*Mathf.Sin(t*Mathf.PI)*35;yield return null;}
            if(flight!=null)Destroy(flight.gameObject);flight=null;flightActive=false;flightRoutine=null;
            if(hiddenFlightTarget!=null)hiddenFlightTarget.color=Color.white;hiddenFlightTarget=null;
            if(deferredRound){deferredRound=false;if(rules!=null || OnlineMatch)RenderRound();}
        }
        private void CancelInteractions()
        {
            CancelTileDrag();if(flightRoutine!=null)StopCoroutine(flightRoutine);flightRoutine=null;flightActive=false;
            if(flight!=null)Destroy(flight.gameObject);flight=null;deferredRound=false;
            if(hiddenFlightTarget!=null)hiddenFlightTarget.color=Color.white;hiddenFlightTarget=null;
        }
    }
}
