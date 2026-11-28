using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        private Image ownDiscardSlot,discardDropGlow;
        private Outline discardSlotOutline;
        private TMP_Text discardCaption;
        private static Image MakeDiscardSlot(Transform parent,string name,Vector2 min,Vector2 max)
        {
            var slot=Panel(parent,name,Color.white,min,max);MenuArt(slot,"discard_slot",true);
            slot.raycastTarget=false;slot.color=new Color(.76f,.78f,.65f);
            return slot;
        }
        private void UpdateDiscardHint(Vector2 screen,bool dragging)
        {
            if(ownDiscardSlot==null || discardCaption==null || discardRect==null)return;
            bool over=dragging && RectTransformUtility.RectangleContainsScreenPoint(discardRect,screen,null);
            bool allowed=dragging && dragKind==0 && dragTiles!=null && dragTiles.Length==1 && CanDiscardTile;
            Color color=allowed?(over?new Color(.50f,1f,.76f):new Color(.28f,.85f,.60f)):
                over?new Color(1f,.38f,.30f):new Color(.76f,.78f,.65f);
            ownDiscardSlot.color=color;
            if(discardDropGlow!=null)discardDropGlow.color=allowed?new Color(.2f,.9f,.55f,over ? .18f : .08f):over?new Color(1f,.25f,.15f,.12f):Color.clear;
            if(discardSlotOutline!=null){discardSlotOutline.enabled=allowed || over;discardSlotOutline.effectColor=new Color(color.r,color.g,color.b,.70f);}
            discardCaption.color=allowed || over?color:Muted;
            discardCaption.text=over && allowed?T("release_discard"):
                over && dragKind!=0?T("put_on_rack"):
                over && dragTiles!=null && dragTiles.Length>1?T("single_discard"):
                over?T(NeedsDraw?"draw_first":"not_your_turn"):T("your_discard_pile");
        }
    }
}
