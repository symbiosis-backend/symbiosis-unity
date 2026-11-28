using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    // A visit-scoped hint. Only the explicit checkbox suppresses future visits.
    internal sealed class DLWHomeManagementHint : MonoBehaviour
    {
        private void OnEnable()=>StartCoroutine(ShowOnEntry());
        private void OnDisable()=>StopAllCoroutines();
        private IEnumerator ShowOnEntry()
        {
            yield return null;
            string key=DLWMissingChildQuest.HomeManagementHintKey;
            if(key==null || PlayerPrefs.GetInt(key,0)==1)yield break;
            while(DLWQuestNavigationLesson.ActiveOverlay!=null)yield return null;
            if(key!=DLWMissingChildQuest.HomeManagementHintKey || PlayerPrefs.GetInt(key,0)==1)yield break;
            Button target=null;
            foreach(var button in GetComponentsInChildren<Button>(true))
                if(button.name=="managementHit" && button.gameObject.activeInHierarchy){target=button;break;}
            if(target==null)yield break;
            DLWQuestNavigationLesson.Show((RectTransform)transform,target,key+".visit",
                DLWMissingChildQuest.HomeGiftText("management_hint"),persist:false,
                hideForeverKey:key,hideForeverCaption:DLWMissingChildQuest.HomeGiftText("hide_hint"));
        }
    }
}
