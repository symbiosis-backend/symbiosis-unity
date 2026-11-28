using System;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private void ShowFirstHiveArrivalResult(string acknowledgmentKey)
        {
            var shade=ArrivalImage(null,"FirstHiveArrivalOverlay",new Color(0,0,0,.86f));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shade.gameObject,gameObject.scene);
            var canvas=shade.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting=true;canvas.sortingOrder=32764;
            shade.gameObject.AddComponent<GraphicRaycaster>();
            DLWMarketUi.SetAnchors(shade.rectTransform,Vector2.zero,Vector2.one);shade.raycastTarget=true;
            DLWGameplayModalGuard.HoldFlight(shade.gameObject);slumsIntroResult=shade.rectTransform;
            var design=new GameObject("FirstHiveArrivalDesign",typeof(RectTransform)).GetComponent<RectTransform>();
            design.SetParent(shade.transform,false);design.anchorMin=design.anchorMax=design.pivot=new Vector2(.5f,.5f);
            design.sizeDelta=new Vector2(1600,900);design.gameObject.AddComponent<DLWSlumsJournalFit>().Parent=shade.rectTransform;
            var shell=ArrivalImage(design,"ApprovedArrivalShell",Color.white);
            shell.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstHiveArrivalV01/shell");ArrivalPlace(shell.rectTransform,0,0,1600,900);
            ArrivalText(design,"Completed",GameLocalization.Text("dlw.first_arrival.completed"),120,95,1300,42,27,new Color(.55f,.85f,.64f));
            ArrivalText(design,"Welcome",GameLocalization.Text("dlw.first_arrival.title"),120,145,1300,72,51,new Color(1f,.80f,.50f));
            ArrivalText(design,"Arrived",GameLocalization.Text("dlw.first_arrival.arrived"),579,265,850,55,40);
            ArrivalText(design,"Station",GameLocalization.Text("dlw.slums.ui.warm"),579,318,850,60,45,new Color(1,.80f,.50f));
            var body=ArrivalText(design,"NextStep",GameLocalization.Text("dlw.first_arrival.body"),579,393,850,170,40);
            body.textWrappingMode=TextWrappingModes.Normal;
            var station=ArrivalText(design,"IllustrationCaption",GameLocalization.Text("dlw.slums.ui.warm"),123,677,390,46,33);station.alignment=TextAlignmentOptions.Center;
            var sector=ArrivalText(design,"Sector",GameLocalization.Text("dlw.slums.logistics.window.5"),123,731,390,42,25);sector.alignment=TextAlignmentOptions.Center;
            ArrivalText(design,"RewardLabel",GameLocalization.Text("dlw.first_arrival.reward"),596,615,520,45,29);
            ArrivalText(design,"Amount","50 SOL",1214,613,210,50,35,new Color(1,.84f,.55f));
            var hit=ArrivalImage(design,"ExploreStation",Color.clear);hit.raycastTarget=true;ArrivalPlace(hit.rectTransform,570,711,889,100);
            var claim=hit.gameObject.AddComponent<Button>();claim.targetGraphic=hit;
            var caption=ArrivalText(hit.transform,"Label",GameLocalization.Text("dlw.first_arrival.explore"),15,0,859,100,38,new Color(1,.85f,.63f));caption.alignment=TextAlignmentOptions.Center;
            claim.onClick.AddListener(()=>StartCoroutine(SaveRadaStep(-1,()=>
            {
                PlayerPrefs.SetInt(acknowledgmentKey,1);PlayerPrefs.Save();
                shade.gameObject.SetActive(false);Destroy(shade.gameObject);slumsIntroResult=null;
                // The station was already docked and its lobby built beneath this acknowledgment.
                if(slumsStationWindow!=null)slumsStationWindow.gameObject.SetActive(true);
                QueueFirstCounterLesson();
            },claim)));
            DLWStationClickSound.Bind(claim);
            if(AppSettings.I==null || AppSettings.I.SoundEnabled)
            {
                var clip=global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
                if(clip!=null){var audio=shade.gameObject.AddComponent<AudioSource>();audio.spatialBlend=0;audio.PlayOneShot(clip);}
            }
        }

        private Coroutine firstCounterLessonRoutine;
        private void QueueFirstCounterLesson()
        {
            if(firstCounterLessonRoutine!=null || SaveKey==null || slumsStationWindow==null ||
                !slumsStationWindow.gameObject.activeInHierarchy || SlumsProgress!=0 ||
                PlayerPrefs.GetInt(SaveKey+".slums.firstStepResultSeen",0)==0 ||
                PlayerPrefs.GetInt(SaveKey+".firstCounterLesson.offer",0)==2 ||
                DLWQuestNavigationLesson.ActiveOverlay!=null)return;
            if(slumsStationWindow.GetComponentInChildren<DLWWarmSeamBalloonFit>(true)==null)return;
            firstCounterLessonRoutine=StartCoroutine(RunFirstCounterLesson());
        }
        private System.Collections.IEnumerator RunFirstCounterLesson()
        {
            try { yield return FirstCounterLesson(); }
            finally { firstCounterLessonRoutine=null; }
        }
        private System.Collections.IEnumerator FirstCounterLesson()
        {
            string key=SaveKey+".firstCounterLesson";
            if(slumsStationWindow==null)yield break;
            Button hit=null,plaque=null;
            if(slumsStationWindow==null)yield break;
            foreach(var button in slumsStationWindow.GetComponentsInChildren<Button>(true))
            {
                if(button.name=="ConversationHit")hit=button;
                if(button.name=="ConversationAction")plaque=button;
            }
            if(hit==null || plaque==null)yield break;
            yield return null;
            if(PlayerPrefs.GetInt(key+".counter",0)!=2)
                DLWQuestNavigationLesson.Show(ui,hit,key+".counter","dlw.hud.first_counter_lesson");
            while(slumsStationWindow!=null && PlayerPrefs.GetInt(key+".counter",0)!=2)yield return null;
            if(slumsStationWindow==null)yield break;
            yield return null;
            if(PlayerPrefs.GetInt(key,0)!=2)
            {
                if(!plaque.gameObject.activeInHierarchy)hit.onClick.Invoke();
                yield return null;
                DLWQuestNavigationLesson.Show(ui,plaque,key,"dlw.hud.first_name_lesson");
            }
            while(slumsStationWindow!=null && PlayerPrefs.GetInt(key,0)!=2)yield return null;
            if(slumsStationWindow==null)yield break;
            yield return null;
            Button quests=null;
            if(slumsStationWindow==null)yield break;
            foreach(var button in slumsStationWindow.GetComponentsInChildren<Button>(true))
                if(button.name=="EdgeCategory2" && button.gameObject.activeInHierarchy)quests=button;
            if(quests==null)yield break;
            if(PlayerPrefs.GetInt(key+".quests",0)!=2)
                DLWQuestNavigationLesson.Show(ui,quests,key+".quests","dlw.hud.first_quests_tab_lesson");
            while(slumsStationWindow!=null && PlayerPrefs.GetInt(key+".quests",0)!=2)yield return null;
            if(slumsStationWindow==null)yield break;
            yield return null;
            Button firstQuest=null;
            string questTitle=GameLocalization.Text("dlw.slums.quest.intro");
            if(slumsStationWindow==null)yield break;
            foreach(var button in slumsStationWindow.GetComponentsInChildren<Button>(true))
            {
                if(button==null)continue;
                var label=button.GetComponentInChildren<TMP_Text>(true);
                if(button.gameObject.activeInHierarchy && label!=null && label.text==questTitle)
                {firstQuest=button;break;}
            }
            if(firstQuest!=null)DLWQuestNavigationLesson.Show(ui,firstQuest,key+".offer","dlw.hud.first_quest_offer_lesson");
        }

        private static Image ArrivalImage(Transform parent,string name,Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);image.color=color;image.raycastTarget=false;return image;
        }
        private static void ArrivalPlace(RectTransform rect,float x,float y,float w,float h)
        {rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
        private static TMP_Text ArrivalText(Transform parent,string name,string value,float x,float y,float w,float h,float size,Color? color=null)
        {
            var label=DLWObjectWindowUi.Label(parent,name,value,size,Vector2.zero,Vector2.one);
            ArrivalPlace(label.rectTransform,x,y,w,h);label.enableAutoSizing=false;label.raycastTarget=false;
            label.color=color??new Color(.91f,.87f,.79f);label.alignment=TextAlignmentOptions.TopLeft;return label;
        }

        private static void ApplyFirstStepReplay(string revision)
        {
            string key=SaveKey;
            if(key==null || string.IsNullOrEmpty(revision) || PlayerPrefs.GetString(key+".firstStepReplayRevision","")==revision)return;
            PlayerPrefs.SetInt(key+".slums",0);PlayerPrefs.DeleteKey(key+".slums.firstStepResultSeen");
            PlayerPrefs.DeleteKey(key+".slums.introAbandoned");
            PlayerPrefs.DeleteKey(key+".firstCounterLesson");
            PlayerPrefs.DeleteKey(key+".firstCounterLesson.counter");
            PlayerPrefs.DeleteKey(key+".firstCounterLesson.quests");
            PlayerPrefs.DeleteKey(key+".firstCounterLesson.offer");
            PlayerPrefs.SetString(key+".firstStepReplayRevision",revision);
            string player=ProfileService.I?.Current?.PublicPlayerId;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            foreach(string prefix in new[]{"DynastyLegacy.SlumsGuideWelcome.","DynastyLegacy.SlumsGuideWelcome.v2.","DynastyLegacy.QuestNavigationLesson.","DynastyLegacy.FirstCameraLesson.v1."})
                PlayerPrefs.DeleteKey(prefix+player+"."+character);
            PlayerPrefs.Save();DLWCollapsibleHudColumns.ResetFirstStepGuide();
        }
    }
}
