using System;
using System.Collections;
using MahjongGame.Networking;
using MahjongGame.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        [Serializable] private sealed class SemIntroAd
        {public string ticket;public bool verified,claimed;public long expiresAtUnix;public float practice;}
        private bool semIntroBonusAvailable;

        private void OpenSemLogisticsReward(RectTransform parent)
        {
            if(parent==null||parent.Find("SemLogisticsReward")!=null)return;
            RectTransform panel=null;
            void Close(){if(panel!=null)Destroy(panel.gameObject);}
            panel=FullStationOverlay(parent,"SemLogisticsReward",GameLocalization.Text("dlw.slums.logistics.reward_ui.title"),Close,copper:true);
            foreach(Transform child in panel)child.gameObject.SetActive(false);
            var design=new GameObject("Design",typeof(RectTransform)).GetComponent<RectTransform>();design.SetParent(panel,false);
            design.anchorMin=design.anchorMax=design.pivot=new Vector2(.5f,.5f);design.sizeDelta=new Vector2(1600,900);
            var fit=design.gameObject.AddComponent<DLWSemQuestFit>();fit.Parent=panel;fit.Apply();
            var skin=new GameObject("Shell",typeof(RectTransform),typeof(Image)).GetComponent<Image>();skin.transform.SetParent(design,false);
            QuestArtPlace(skin.rectTransform,0,0,1600,900);skin.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SemLogisticsQuestV03/reward-shell");skin.raycastTarget=false;
            BuildSemRewardLabels(design);
            var notice=QuestArtLabel(design,"",82,832,600,35,19,"#D9C7A8",false);
            var ad=QuestArtHit(design,"WatchAd",707,780,485,68,()=>{});
            QuestArtHit(design,"Continue",1218,780,306,68,Close);QuestArtHit(design,"Close",1438,54,97,75,Close);
            bool busy=false;ad.interactable=false;LogisticsResponse cached=null;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
            bool SamePlayer()=>character==DLWOnlineCharacterRosterService.ActiveCharacterId&&token==ProfileService.GetCurrentSessionToken();
            ad.onClick.AddListener(()=>{if(!busy)StartCoroutine(Bonus());});
            StartCoroutine(Read());
            StartCoroutine(RefreshAdAvailability());

            IEnumerator RefreshAdAvailability()
            {
                while(panel!=null&&SamePlayer())
                {
                    if(!busy&&cached?.success==true)
                    {
                        ad.interactable=cached.deliveries>0&&cached.introAd?.claimed!=true&&
                            (cached.introAd?.verified==true||MonetizationService.Ensure().CanShowSemWorkRewardedAd());
                        var caption=design.Find("dlw.slums.logistics.reward_ui.15")?.GetComponent<TMP_Text>();
                        if(caption!=null)caption.text=GameLocalization.Text(cached.introAd?.claimed==true?
                            "dlw.slums.logistics.reward_ui.bonus_received":ad.interactable?
                            "dlw.slums.logistics.reward_ui.15":"dlw.slums.logistics.reward_ui.loading_ad");
                        if(ad.interactable&&notice.text==GameLocalization.Text("dlw.slums.work.ad_unavailable"))
                            notice.text=GameLocalization.Text("dlw.slums.logistics.reward_ui.optional");
                    }
                    yield return new WaitForSecondsRealtime(.5f);
                }
            }

            IEnumerator Read()
            {
                LogisticsResponse state=null;yield return SendLogisticsRequest(character,token,"status",r=>state=r);
                if(!SamePlayer())yield break;
                if(state?.success==true)ApplySemLogisticsStatus(character,token,state);
                if(panel==null)yield break;
                SetState(state);
            }
            void SetState(LogisticsResponse state)
            {
                if(state?.success==true)cached=state;
                bool claimed=state?.introAd?.claimed==true;
                ad.interactable=!busy&&state?.success==true&&state.deliveries>0&&!claimed&&
                    (state.introAd?.verified==true||MonetizationService.Ensure().CanShowSemWorkRewardedAd());
                notice.text=GameLocalization.Text(claimed?"dlw.slums.logistics.reward_ui.bonus_received":
                    ad.interactable?"dlw.slums.logistics.reward_ui.optional":"dlw.slums.work.ad_unavailable");
                foreach(var text in design.GetComponentsInChildren<TMP_Text>())
                    if(text.name=="dlw.slums.logistics.reward_ui.15"&&claimed)
                        text.text=GameLocalization.Text("dlw.slums.logistics.reward_ui.bonus_received");
            }
            IEnumerator Bonus()
            {
                busy=true;ad.interactable=false;notice.text=GameLocalization.Text("dlw.home.activity.loading");
                LogisticsResponse prepared=null;yield return SendLogisticsRequest(character,token,"prepare_intro_bonus",r=>prepared=r);
                if(!SamePlayer())yield break;
                if(panel==null)yield break;
                string ticket=prepared?.introAd?.ticket;
                if(prepared?.success!=true||string.IsNullOrEmpty(ticket)||prepared.introAd.claimed)
                {busy=false;SetState(prepared);yield break;}
                if(!prepared.introAd.verified)
                {
                    RewardedAdResult? watched=null;
                    MonetizationService.Ensure().ShowSemWorkRewardedAd(ticket,r=>watched=r);
                    double deadline=Time.realtimeSinceStartupAsDouble+180;
                    while(!watched.HasValue&&SamePlayer()&&Time.realtimeSinceStartupAsDouble<deadline)yield return null;
                    if(!SamePlayer())yield break;
                    if(panel==null)yield break;
                    if(watched?.IsCompleted!=true)
                    {busy=false;SetState(prepared);notice.text=GameLocalization.Text("dlw.slums.work.ad_unavailable");yield break;}
                }
                // The provider callback only triggers polling. Only verified server state credits practice.
                LogisticsResponse claimed=null;
                for(int attempt=0;attempt<10;attempt++)
                {
                    yield return SendLogisticsRequest(character,token,"claim_intro_bonus",r=>claimed=r);
                    if(!SamePlayer())yield break;
                    if(claimed?.success==true&&claimed.introAd?.claimed==true)break;
                    yield return new WaitForSecondsRealtime(1f);
                }
                busy=false;
                if(claimed?.success==true)
                {
                    ApplySemLogisticsStatus(character,token,claimed);
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));
                }
                if(panel!=null)
                {
                    SetState(claimed);
                    if(claimed?.introAd?.claimed!=true)notice.text=GameLocalization.Text("dlw.slums.logistics.reward_ui.pending");
                }
            }
        }
        private static void BuildSemRewardLabels(RectTransform design)
        {
                        QuestArtLabel(design,"dlw.slums.logistics.reward_ui.0",80f,61.1f,1090f,28.5f,19f,"#baa17d",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.1",80f,84.3f,1090f,55.5f,37f,"#ead3a6",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.2",405f,217.8f,1090f,33f,22f,"#b7a080",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.3",405f,249.2f,1090f,72f,48f,"#ffc76e",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.4",405f,316.8f,1090f,48f,32f,"#71e68c",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.5",405f,376.3f,1090f,40.5f,27f,"#dcd0b8",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.6",405f,421.5f,1090f,37.5f,25f,"#c5b89f",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.7",90f,553.9f,480f,31.5f,21f,"#baa17d",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.8",191f,602f,379f,60f,40f,"#ffc76e",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.9",191f,668.6f,379f,36f,24f,"#71e68c",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.10",707f,553.9f,803f,31.5f,21f,"#baa17d",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.11",707f,583.8f,803f,93f,62f,"#ffc76e",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.12",930f,603f,580f,45f,30f,"#ead3a6",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.13",707f,673.5f,803f,37.5f,25f,"#d0c3aa",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.14",90f,772.8f,595f,33f,22f,"#b6aa92",false);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.15",709f,796.5f,480f,37.5f,25f,"#e9d4aa",true);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.16",1218f,795.4f,306f,39f,26f,"#d9c7a8",true);
            QuestArtLabel(design,"dlw.slums.logistics.reward_ui.17",656f,715.6f,480f,21f,14f,"#d9c7a8",true);
        }
    }
}
