using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeDoorAvailability : MonoBehaviour
    {
        private Button button;private Image contour;private Func<bool> available;private string title;
        private bool initialized,last;
        internal void Configure(Button target,Image outline,Func<bool> access,string caption)
        {button=target;contour=outline;available=access;title=caption;Update();}
        private void Update()
        {
            if(button==null || available==null)return;
            bool unlocked=available();if(initialized && last==unlocked)return;
            initialized=true;last=unlocked;button.interactable=unlocked;
            if(contour!=null)contour.color=unlocked?Color.white:new Color(.60f,.58f,.51f);
            var label=button.GetComponentInChildren<TMP_Text>(true);
            if(label!=null)label.text=unlocked?title:title+" — "+DLWMissingChildQuest.HomeGiftText("room_locked");
        }
    }
}
