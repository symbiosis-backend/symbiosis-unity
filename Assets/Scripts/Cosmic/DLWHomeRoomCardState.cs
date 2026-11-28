using TMPro;
using UnityEngine;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeRoomCardState : MonoBehaviour
    {
        private TMP_Text label,buttonLabel;private RectTransform button;private string room;
        internal void Configure(TMP_Text text,string id){label=text;room=id;Refresh();}
        internal void BindButton(TMP_Text text,RectTransform buttonRect){buttonLabel=text;button=buttonRect;Refresh();}
        private void Update()=>Refresh();
        private void Refresh()
        {
            if(label==null)return;
            bool restored=!DLWMissingChildQuest.NewHomeGiftActive || DLWMissingChildQuest.HomeRoomRestored(room);
            int seconds=restored?0:DLWMissingChildQuest.HomeRoomRepairRemaining(room);
            label.text=DLWHomeRoomRepairLocalization.Text(restored?"restored":seconds>0?"repairing":"not_restored");
            label.fontSize=restored?42f:30f;
            label.color=restored?new Color(.45f,.9f,.58f):new Color(.82f,.73f,.52f);
            if(buttonLabel==null)return;
            buttonLabel.text=seconds>0?DLWHomeRoomRepairLocalization.Text("repair_short")+" · "+seconds/60+":"+(seconds%60).ToString("00"):DLWMissingChildQuest.HomeGiftText("inspect");
            if(button!=null)button.sizeDelta=new Vector2(Mathf.Ceil(buttonLabel.GetPreferredValues(buttonLabel.text).x)+64f,112f);
            // The button callback remains available while work is running.
        }
    }
}
