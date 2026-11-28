using UnityEngine;
using UnityEngine.EventSystems;

namespace MahjongGame.Cosmic
{
    // EventSystem pointer gestures work with both Input System touch and mouse.
    internal sealed class DLWOkeyTileTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler,
        IPointerClickHandler, ICancelHandler
    {
        internal DLWOkeyGame Owner;
        internal int TileId, Kind; // 0 own rack, 1 closed stock, 2 previous discard
        internal bool Held, PointerDown;
        internal float PressedAt;
        private bool accepted,dragged;
        private int pointerId;
        private Vector2 pressedPosition;
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left || Owner==null || PointerDown)return;
            if(!Owner.PointerPressed(this)){accepted=false;return;}
            pointerId=e.pointerId;accepted=true;PointerDown=true;Held=false;dragged=false;PressedAt=Time.unscaledTime;pressedPosition=e.position;
        }
        public void OnPointerUp(PointerEventData e)
        {if(!accepted || e.pointerId!=pointerId)return;PointerDown=false;Owner?.PointerReleased(this);}
        public void OnInitializePotentialDrag(PointerEventData e)=>e.useDragThreshold=true;
        public void OnBeginDrag(PointerEventData e)
        {
            if(!accepted || e.pointerId!=pointerId || Owner==null)return;
            TryBeginDrag(e);
        }
        private void TryBeginDrag(PointerEventData e)
        {
            bool hold=Held || Time.unscaledTime-PressedAt>=.38f;
            if(!hold && Vector2.Distance(pressedPosition,e.position)<18f)return;
            dragged=Owner!=null && Owner.BeginTileDrag(this,e.position,hold);
        }
        public void OnDrag(PointerEventData e)
        {
            if(!accepted || e.pointerId!=pointerId)return;
            if(!dragged)TryBeginDrag(e);
            if(dragged)Owner?.MoveTileDrag(e.position);
        }
        public void OnEndDrag(PointerEventData e)
        {
            if(!accepted || e.pointerId!=pointerId)return;
            if(dragged)Owner?.EndTileDrag(e.position);
            else {if(!Held && Vector2.Distance(pressedPosition,e.position)<18f)Owner?.TapTile(this);Owner?.PointerReleased(this);}
            accepted=false;dragged=false;PointerDown=false;
        }
        public void OnPointerClick(PointerEventData e)
        {
            if(!accepted || e.pointerId!=pointerId)return;
            if(!dragged && !Held && e.button==PointerEventData.InputButton.Left)Owner?.TapTile(this);
            accepted=false;
        }
        public void OnCancel(BaseEventData e)=>CancelPointer();
        internal void CancelFromOwner()=>CancelPointer();
        private void OnDisable()=>CancelPointer();
        private void CancelPointer()
        {
            bool notify=accepted || PointerDown || dragged;
            accepted=false;dragged=false;PointerDown=false;Held=false;
            if(notify)Owner?.PointerObjectDisabled(this);
        }
    }
}
