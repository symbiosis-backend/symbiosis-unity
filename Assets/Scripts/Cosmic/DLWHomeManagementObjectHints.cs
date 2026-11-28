using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeManagementObjectHints : MonoBehaviour
    {
        private GameObject shown;
        private void OnEnable()=>StartCoroutine(ShowHints());
        private void OnDisable()
        {StopAllCoroutines();if(shown!=null && DLWQuestNavigationLesson.ActiveOverlay==shown)DLWQuestNavigationLesson.CancelActive();shown=null;}
        private IEnumerator ShowHints()
        {
            yield return null;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            foreach(string id in new[]{"condition","supplies","upgrades"})
            {
                if(id=="upgrades" && DLWMissingChildQuest.NewHomeGiftActive && DLWMissingChildQuest.HomeRestoredRoomCount<3)continue;
                string key=DLWMissingChildQuest.HomeManagementObjectHintKey(id);
                if(key==null || PlayerPrefs.GetInt(key,0)==1)continue;
                while(DLWQuestNavigationLesson.ActiveOverlay!=null)yield return null;
                if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId)yield break;
                Button target=null;
                foreach(var button in GetComponentsInChildren<Button>(true))
                    if(button.name==id+"Hit" && button.gameObject.activeInHierarchy){target=button;break;}
                if(target==null)continue;
                DLWQuestNavigationLesson.Show((RectTransform)transform,target,key+".visit",
                    DLWMissingChildQuest.HomeGiftText(id=="condition"?"control_hint":id=="upgrades"?"workbench_hint":"shelf_hint"),persist:false,
                    hideForeverKey:key,hideForeverCaption:DLWMissingChildQuest.HomeGiftText("hide_hint"));
                shown=DLWQuestNavigationLesson.ActiveOverlay;
                while(shown!=null && DLWQuestNavigationLesson.ActiveOverlay==shown)yield return null;
                shown=null;yield return null;
            }
        }
    }
}
