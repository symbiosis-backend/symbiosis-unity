using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeRestoredDoorHints : MonoBehaviour
    {
        private GameObject shown;
        private void OnEnable()=>StartCoroutine(Observe());
        private void OnDisable()
        {
            StopAllCoroutines();
            if(shown!=null && DLWQuestNavigationLesson.ActiveOverlay==shown)DLWQuestNavigationLesson.CancelActive();
            shown=null;
        }
        private IEnumerator Observe()
        {
            yield return new WaitForSecondsRealtime(1f);
            var shownThisVisit=new HashSet<string>();
            string[] rooms={"bedroom","hygiene_room","personal_storage"};
            string[] doors={"rest","hygiene","storage"};
            while(isActiveAndEnabled)
            {
                for(int i=0;i<rooms.Length;i++)
                {
                    string key=DLWMissingChildQuest.HomeManagementHintKey;
                    if(key==null || !DLWMissingChildQuest.HomeRoomRestored(rooms[i]))continue;
                    string ownerKey=key;
                    // A dedicated opt-out key ignores the former one-time completion flag.
                    key+=".restoredDoor."+rooms[i]+".hide";
                    if(shownThisVisit.Contains(key) || PlayerPrefs.GetInt(key,0)==1)continue;
                    while(DLWQuestNavigationLesson.ActiveOverlay!=null)yield return null;
                    if(ownerKey!=DLWMissingChildQuest.HomeManagementHintKey || PlayerPrefs.GetInt(key,0)==1)continue;
                    Button target=null;
                    foreach(var button in GetComponentsInChildren<Button>(true))
                        if(button.name==doors[i]+"Hit" && button.gameObject.activeInHierarchy){target=button;break;}
                    if(target==null)continue;
                    DLWQuestNavigationLesson.Show((RectTransform)transform,target,key,
                        DLWMissingChildQuest.HomeGiftText(doors[i]+"_ready_hint"),
                        persist:false,hideForeverKey:key,
                        hideForeverCaption:DLWMissingChildQuest.HomeGiftText("hide_hint"));
                    shownThisVisit.Add(key);
                    shown=DLWQuestNavigationLesson.ActiveOverlay;
                    while(shown!=null && DLWQuestNavigationLesson.ActiveOverlay==shown)yield return null;
                    shown=null;
                }
                yield return new WaitForSecondsRealtime(1f);
            }
        }
    }
}
