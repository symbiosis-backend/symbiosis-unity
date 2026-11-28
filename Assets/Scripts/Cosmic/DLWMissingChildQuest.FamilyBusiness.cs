using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using MahjongGame.Monetization;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private RectTransform familyBusinessWindow,familyBusinessRewardWindow;
        private bool familyBusinessSaving,familyAdBusy;

        private bool AtFamilyBusinessStation()
        {
            int stage=SlumsProgress;var steps=LoadSlumsStory()?.steps;
            if(steps==null || stage<FamilyStart || stage>=steps.Length || capsule==null)return false;
            var target=FindStoryTarget(steps[stage].station);
            return target!=null && target.TryGetComponent<DLWStationEntryRuntime>(out var dock) && dock.IsDockedFor(capsule);
        }

        private void CloseFamilyBusinessStage()
        {
            if(familyBusinessSaving || familyBusinessWindow==null)return;
            familyBusinessWindow.gameObject.SetActive(false);Destroy(familyBusinessWindow.gameObject);familyBusinessWindow=null;
        }

        private IEnumerator CommitFamilyBusinessStage(int stage,Button finish)
        {
            if(familyBusinessSaving || !AtFamilyBusinessStation())yield break;
            familyBusinessSaving=true;
            yield return SaveRadaStep(stage+1,()=>
            {
                familyBusinessSaving=false;
                if(SlumsProgress!=stage)return;
                // The server owns reward-pending step 12. Keep the final local
                // conversation available until the separate reward claim succeeds.
                int localStage=stage>=FamilyStart+3?stage:stage+1;
                PlayerPrefs.SetInt(SaveKey+".slums",localStage);PlayerPrefs.Save();if(stage<FamilyStart+3)PlayQuestSound();
                CloseFamilyBusinessStage();
                if(stage>=FamilyStart+3)ShowFamilyBusinessReward();
                else ShowSlumsJobs();
            },finish);
            familyBusinessSaving=false;
        }

        private void OpenFamilyBusinessStage()
        {
            // Load while the player reads/visits the family, not after reward UI opens.
            MonetizationService.Ensure().CanShowFamilyBusinessRewardedAd();
            int stage=SlumsProgress;var steps=LoadSlumsStory()?.steps;
            if(steps==null || stage<FamilyStart || stage>=steps.Length || !AtFamilyBusinessStation())return;
            if(familyBusinessWindow!=null){familyBusinessWindow.gameObject.SetActive(true);familyBusinessWindow.SetAsLastSibling();return;}
            var panel=DLWObjectWindowUi.Frame(ui,"FamilyBusinessStage",DLWFamilyBusinessLocalization.Text("title"),CloseFamilyBusinessStage);
            familyBusinessWindow=panel;DLWMarketUi.SetAnchors(panel,Vector2.zero,Vector2.one);
            panel.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            var overlay=panel.gameObject.AddComponent<Canvas>();overlay.overrideSorting=true;overlay.sortingOrder=32760;
            panel.gameObject.AddComponent<GraphicRaycaster>();panel.SetAsLastSibling();
            DLWRadaMobileDialogue.StylePanel(panel.GetComponent<Image>());DLWGameplayModalGuard.HoldFlight(panel.gameObject);
            DLWStationNpcDialogueTemplate.ApplyHeader(panel);panel.Find("DialogueHeaderRail")?.gameObject.SetActive(false);
            if(panel.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title){title.fontSize=48;title.enableAutoSizing=false;}
            var reading=new GameObject("ReadingArea",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            reading.transform.SetParent(panel,false);DLWRadaMobileDialogue.StylePanel(reading);
            DLWMarketUi.SetAnchors(reading.rectTransform,new Vector2(.035f,.28f),new Vector2(.965f,.85f));
            var body=DLWObjectWindowUi.Label(reading.rectTransform,"Dialogue",DLWFamilyBusinessLocalization.Text("dialogue."+stage),58,new Vector2(.025f,.035f),new Vector2(.975f,.965f));
            body.alignment=TextAlignmentOptions.TopLeft;body.margin=new Vector4(12,8,12,8);body.enableAutoSizing=false;
            body.richText=true;body.textWrappingMode=TextWrappingModes.Normal;body.color=new Color(.94f,.90f,.81f);
            if(stage==FamilyStart+3)body.text+="\n\n"+DLWFamilyBusinessLocalization.Text("dialogue.12");
            string nextKey="objective."+Mathf.Min(stage+1,FamilyStart+3);
            var objective=DLWObjectWindowUi.Label(panel,"NextObjective",stage>=FamilyStart+3?DLWFamilyBusinessLocalization.Text("reward"):DLWFamilyBusinessLocalization.Text(nextKey),42,new Vector2(.045f,.19f),new Vector2(.955f,.26f));
            objective.enableAutoSizing=false;objective.richText=true;objective.textWrappingMode=TextWrappingModes.Normal;
            objective.color=stage>=FamilyStart+3?new Color(1f,.78f,.43f):new Color(.94f,.90f,.81f);
            var counter=DLWObjectWindowUi.Label(panel,"PageCounter","",32,new Vector2(.04f,.855f),new Vector2(.25f,.89f));
            counter.enableAutoSizing=false;counter.color=new Color(.73f,.67f,.57f);
            var finish=DLWObjectWindowUi.Button(panel,"FinishFamilyBusiness","",null,new Vector2(.39f,.045f),new Vector2(.955f,.165f));
            var back=DLWObjectWindowUi.Button(panel,"Back",GameLocalization.Text("dlw.slums.ui.back"),null,new Vector2(.045f,.045f),new Vector2(.36f,.165f));
            panel.gameObject.AddComponent<DLWSector34QuestPages>().Configure(panel,body,finish,back,counter,objective,
                GameLocalization.Text(stage==FamilyStart?"dlw.slums.quest.accept":"dlw.slums.quest.finish"),()=>
                {
                    if(SlumsProgress!=stage || !AtFamilyBusinessStation()){CloseFamilyBusinessStage();return;}
                    StartCoroutine(CommitFamilyBusinessStage(stage,finish));
                },CloseFamilyBusinessStage);
            DLWRadaMobileDialogue.StyleButton(finish);DLWRadaMobileDialogue.StyleButton(back);
        }

        [Serializable] private sealed class FamilyAdRequest { public string action,characterId,adTicket; }
        [Serializable] private sealed class FamilyAdResponse
        {
            public bool success,verified,claimed,duplicate;
            public float bonus,bonusAwarded;
            public DLWOnlineImperialWalletSnapshot wallet;
            public DLWProfessionSkillProgress negotiation;
            public string error,adTicket,adUnitId,adRewardItem,adSsvPath;
        }

        private IEnumerator SendFamilyAd(FamilyAdRequest payload,Action<FamilyAdResponse> completed)
        {
            string token=ProfileService.GetCurrentSessionToken();string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            if(string.IsNullOrEmpty(token)||string.IsNullOrEmpty(character)){completed?.Invoke(null);yield break;}
            payload.characterId=character;
            string url=BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/family-business-negotiation-ad");
            using var request=new UnityWebRequest(url,"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);request.timeout=12;
            yield return request.SendWebRequest();
            if(token!=ProfileService.GetCurrentSessionToken()||character!=DLWOnlineCharacterRosterService.ActiveCharacterId)
            {completed?.Invoke(null);yield break;}
            try{completed?.Invoke(JsonUtility.FromJson<FamilyAdResponse>(request.downloadHandler.text));}
            catch(ArgumentException){completed?.Invoke(null);}
        }

        private void ShowFamilyBusinessReward()
        {
            if(familyBusinessRewardWindow!=null){familyBusinessRewardWindow.gameObject.SetActive(true);familyBusinessRewardWindow.SetAsLastSibling();return;}
            var panel=DLWObjectWindowUi.Frame(ui,"FamilyBusinessReward",DLWFamilyBusinessLocalization.Text("title"),CloseFamilyBusinessReward);
            familyBusinessRewardWindow=panel;DLWMarketUi.SetAnchors(panel,Vector2.zero,Vector2.one);
            panel.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            var canvas=panel.gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=32764;
            panel.gameObject.AddComponent<GraphicRaycaster>();DLWRadaMobileDialogue.StylePanel(panel.GetComponent<Image>());
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);DLWStationNpcDialogueTemplate.ApplyHeader(panel);
            panel.Find("DialogueHeaderRail")?.gameObject.SetActive(false);panel.SetAsLastSibling();
            void Card(string name,Vector2 min,Vector2 max)
            {
                var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(panel,false);DLWMarketUi.SetAnchors(image.rectTransform,min,max);
                DLWRadaMobileDialogue.StylePanel(image);image.raycastTarget=false;
            }
            TMP_Text Copy(string name,string value,float size,Vector2 min,Vector2 max,Color color)
            {
                var text=DLWObjectWindowUi.Label(panel,name,value,size,min,max);
                text.enableAutoSizing=false;text.textWrappingMode=TextWrappingModes.Normal;
                text.color=color;text.alignment=TextAlignmentOptions.MidlineLeft;return text;
            }
            Color gold=new Color(1f,.80f,.48f),light=new Color(.94f,.90f,.81f),green=new Color(.45f,.90f,.58f);
            // One heading owns the top row; avoid the duplicate tiny frame caption.
            panel.Find("Title")?.gameObject.SetActive(false);
            Copy("RewardHeading",GameLocalization.Text("dlw.slums.quest.result_title")+" — "+
                DLWFamilyBusinessLocalization.Text("title"),64,new Vector2(.055f,.835f),new Vector2(.865f,.965f),gold);
            Copy("Result",DLWFamilyBusinessLocalization.Text("result"),48,new Vector2(.055f,.705f),new Vector2(.945f,.825f),light);
            Card("SkillRewardCard",new Vector2(.045f,.30f),new Vector2(.48f,.68f));
            Card("BonusCard",new Vector2(.50f,.30f),new Vector2(.955f,.68f));
            void RewardIcon(string name,string path,Vector2 min,Vector2 max)
            {
                var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(panel,false);image.sprite=global::DownloadedResources.Load<Sprite>(path);
                image.preserveAspect=true;image.raycastTarget=false;
                DLWMarketUi.SetAnchors(image.rectTransform,min,max);
            }
            const string negotiationIcon="DynastyLegacy/SkillIcons/negotiation";
            RewardIcon("NegotiationIcon",negotiationIcon,new Vector2(.065f,.455f),new Vector2(.18f,.655f));
            Copy("SkillEyebrow",DLWFamilyBusinessLocalization.Text("new_skill"),26,new Vector2(.195f,.605f),new Vector2(.46f,.65f),gold);
            Copy("SkillUnlocked",DLWFamilyBusinessLocalization.Text("skill_name"),48,new Vector2(.195f,.535f),new Vector2(.46f,.605f),gold);
            Copy("SkillHint",DLWFamilyBusinessLocalization.Text("skill_hint"),26,new Vector2(.195f,.465f),new Vector2(.46f,.535f),light);
            Card("SolCell",new Vector2(.06f,.32f),new Vector2(.255f,.435f));
            Card("ReputationCell",new Vector2(.265f,.32f),new Vector2(.465f,.435f));
            RewardIcon("SolRewardIcon",DLWImperialCurrencyService.IconPath,new Vector2(.071f,.337f),new Vector2(.108f,.405f));
            Copy("SolLabel","SOL",24,new Vector2(.12f,.385f),new Vector2(.245f,.425f),light);
            Copy("SolReward","50",44,new Vector2(.12f,.325f),new Vector2(.245f,.39f),gold);
            RewardIcon("SectorReputationIcon",SlumsReputationIconPath,new Vector2(.275f,.337f),new Vector2(.31f,.405f));
            Copy("ReputationLabel",DLWFamilyBusinessLocalization.Text("reputation_short"),24,new Vector2(.32f,.385f),new Vector2(.455f,.425f),light);
            Copy("SectorReputationReward","+10",44,new Vector2(.32f,.325f),new Vector2(.455f,.39f),green);
            Copy("BonusTitle",DLWFamilyBusinessLocalization.Text("bonus_title"),38,new Vector2(.525f,.60f),new Vector2(.93f,.665f),gold);
            Copy("BonusDescription",DLWFamilyBusinessLocalization.Text("bonus_detail"),26,new Vector2(.525f,.55f),new Vector2(.93f,.60f),light);
            string[] paths={DLWImperialCurrencyService.IconPath,SlumsReputationIconPath,negotiationIcon};
            string[] values={"+20 SOL","+5  "+DLWFamilyBusinessLocalization.Text("reputation_short"),DLWFamilyBusinessLocalization.Text("skill_bonus")};
            for(int i=0;i<3;i++)
            {
                float y=.505f-i*.06f;
                RewardIcon("AdBonusIcon"+i,paths[i],new Vector2(.53f,y),new Vector2(.56f,y+.052f));
                Copy("AdBonus"+i,values[i],34,new Vector2(.575f,y),new Vector2(.93f,y+.055f),i==1?green:gold);
            }
            var total=Copy("RewardTotal",DLWFamilyBusinessLocalization.Text("ad_total"),32,new Vector2(.055f,.225f),new Vector2(.945f,.29f),gold);
            total.alignment=TextAlignmentOptions.Center;
            var status=Copy("AdStatus",DLWFamilyBusinessLocalization.Text("base_first"),24,new Vector2(.055f,.175f),new Vector2(.945f,.22f),light);
            status.alignment=TextAlignmentOptions.Center;
            Button ad=DLWObjectWindowUi.Button(panel,"NegotiationAd",DLWFamilyBusinessLocalization.Text("ad"),null,new Vector2(.525f,.315f),new Vector2(.93f,.385f));
            Button close=DLWObjectWindowUi.Button(panel,"Continue",GameLocalization.Text("dlw.slums.quest.claim"),null,new Vector2(.30f,.055f),new Vector2(.70f,.175f));
            DLWRadaMobileDialogue.StyleButton(ad);DLWRadaMobileDialogue.StyleButton(close);
            var claimCaption=close.GetComponentInChildren<TMP_Text>(true);
            if(claimCaption!=null)
            {
                claimCaption.alignment=TextAlignmentOptions.Center;
                claimCaption.margin=new Vector4(28,10,28,10);
                claimCaption.textWrappingMode=TextWrappingModes.NoWrap;
                var rect=(RectTransform)close.transform;
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.115f);
                rect.anchoredPosition=Vector2.zero;
                rect.sizeDelta=new Vector2(Mathf.Ceil(claimCaption.GetPreferredValues(claimCaption.text).x)+72f,112f);
            }
            AddRewardedVideoButtonIcon(ad);
            var adCaption=ad.GetComponentInChildren<TMP_Text>(true);
            if(adCaption!=null)
            {
                adCaption.alignment=TextAlignmentOptions.Center;
                adCaption.enableAutoSizing=true;adCaption.fontSizeMin=24;adCaption.fontSizeMax=36;
                adCaption.textWrappingMode=TextWrappingModes.Normal;
                adCaption.margin=new Vector4(4,3,4,3);
            }
            DLWStationClickSound.Bind(ad);DLWStationClickSound.Bind(close);
            ad.interactable=false;
            MonetizationService.Ensure().CanShowFamilyBusinessRewardedAd();
            close.onClick.RemoveAllListeners();close.onClick.AddListener(()=>StartCoroutine(ClaimFamilyBusinessBase(panel,close,ad,status)));
            DLWStationClickSound.Bind(close);
            StartCoroutine(PrepareFamilyBusinessAd(panel,ad,status));
            StartCoroutine(RefreshFamilyNeedRewardPreview(panel));
        }

        private IEnumerator RefreshFamilyNeedRewardPreview(RectTransform panel)
        {
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
            using var request=UnityWebRequest.Get(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/rada-quest?questVersion=2"));
            BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);request.timeout=8;
            yield return request.SendWebRequest();
            if(panel==null || familyBusinessRewardWindow!=panel || character!=DLWOnlineCharacterRosterService.ActiveCharacterId || token!=ProfileService.GetCurrentSessionToken() || BackendEndpoints.RequestFailed(request))yield break;
            RadaResponse response=null;try{response=JsonUtility.FromJson<RadaResponse>(request.downloadHandler.text);}catch(ArgumentException){}
            if(response?.success!=true || response.characterId!=character || response.rewardPreview==null)yield break;
            var reward=response.rewardPreview;
            if(panel.Find("SolReward")?.GetComponent<TMP_Text>() is TMP_Text amount)amount.text=reward.bonusSolars>0?reward.baseSolars+" + "+reward.bonusSolars:reward.baseSolars.ToString();
            if(panel.Find("RewardTotal")?.GetComponent<TMP_Text>() is TMP_Text total)
            {
                total.text=DLWFamilyBusinessLocalization.Text("ad_total").Replace("70 SOL",(reward.totalSolars+20)+" SOL");
                if(reward.bonusSolars>0)total.text=GameLocalization.Format("dlw.active_effects.quest_bonus",reward.bonusSolars)+"\n"+total.text;
                total.fontSize=28;
            }
        }

        private void PlayFamilyRewardSound()
        {
            if(AppSettings.I!=null && !AppSettings.I.SoundEnabled)return;
            var clip=global::DownloadedResources.Load<AudioClip>("DynastyLegacy/quest_completion");
            if(clip==null)return;
            var audio=GetComponent<AudioSource>();if(audio==null)audio=gameObject.AddComponent<AudioSource>();
            audio.playOnAwake=false;audio.spatialBlend=0;audio.ignoreListenerPause=true;audio.PlayOneShot(clip);
        }

        private void CloseFamilyBusinessReward()
        {
            if(familyAdBusy || familyBusinessRewardWindow==null)return;
            // Closing is not claiming: keep the pending reward available in the quest list.
            if(FamilyDone && CampaignKey!=null)
            {PlayerPrefs.SetInt(CampaignKey+".familyResultSeen",1);PlayerPrefs.Save();}
            familyBusinessRewardWindow.gameObject.SetActive(false);Destroy(familyBusinessRewardWindow.gameObject);familyBusinessRewardWindow=null;
            if(slumsQuestWindow!=null)ReturnToSlumsConversation();
            else if(!FamilyDone)ShowSlumsJobs();
            else ShowSlumsConversation();
        }

        private IEnumerator ClaimFamilyBusinessBase(RectTransform panel,Button close,Button ad,TMP_Text status,bool boosted=false)
        {
            if(familyAdBusy || panel==null || familyBusinessRewardWindow!=panel)yield break;
            familyAdBusy=true;ad.interactable=false;
            yield return SaveRadaStep(FamilyStart+5,()=>
            {
                PlayerPrefs.SetInt(SaveKey+".slums",FamilyStart+5);PlayerPrefs.Save();
                DLWScrapPickupFeed.RefreshSlumsReputation();
                StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));
                familyAdBusy=false;close.onClick.RemoveAllListeners();close.onClick.AddListener(CloseFamilyBusinessReward);
                DLWStationClickSound.Bind(close);
                close.GetComponentInChildren<TMP_Text>(true).text=DLWFamilyBusinessLocalization.Text("continue");
                if(!boosted){PlayFamilyRewardSound();CloseFamilyBusinessReward();}
            },close);
            familyAdBusy=false;
        }

        private IEnumerator PrepareFamilyBusinessAd(RectTransform panel,Button ad,TMP_Text status)
        {
            MonetizationService.Ensure().CanShowFamilyBusinessRewardedAd();
            status.text=DLWFamilyBusinessLocalization.Text("ad_loading");
            FamilyAdResponse prepared=null;
            yield return SendFamilyAd(new FamilyAdRequest{action="prepare"},value=>prepared=value);
            if(panel==null || familyBusinessRewardWindow!=panel)yield break;
            if(prepared?.success!=true || prepared.claimed)
            {
                status.text=prepared?.claimed==true?DLWFamilyBusinessLocalization.Text("ad_done"):DLWFamilyBusinessLocalization.Text("ad_unavailable");
                ad.interactable=false;ad.GetComponentInChildren<TMP_Text>(true).text=DLWFamilyBusinessLocalization.Text(prepared?.claimed==true?"ad_done":"ad_unavailable");yield break;
            }
            // The actual provider preload above has already started before this
            // optional action enters the visible reward layout.
            ad.gameObject.SetActive(true);
            string ticket=prepared.adTicket;
            if(prepared.verified)
            {
                ad.GetComponentInChildren<TMP_Text>(true).text=DLWFamilyBusinessLocalization.Text("ad");ad.interactable=true;
                status.text=DLWFamilyBusinessLocalization.Text("ad_ready");
                ad.onClick.RemoveAllListeners();ad.onClick.AddListener(()=>StartCoroutine(ClaimFamilyBusinessAd(panel,ad,status,ticket,true)));
                DLWStationClickSound.Bind(ad);yield break;
            }
            ad.GetComponentInChildren<TMP_Text>(true).text=DLWFamilyBusinessLocalization.Text("ad_loading");
            while(panel!=null && panel.gameObject.activeInHierarchy && !MonetizationService.Ensure().CanShowFamilyBusinessRewardedAd())
            {ad.interactable=false;yield return new WaitForSecondsRealtime(.75f);}
            if(panel==null || familyBusinessRewardWindow!=panel)yield break;
            ad.GetComponentInChildren<TMP_Text>(true).text=DLWFamilyBusinessLocalization.Text("ad");ad.interactable=true;
            status.text=DLWFamilyBusinessLocalization.Text("ad_ready");
            ad.onClick.RemoveAllListeners();ad.onClick.AddListener(()=>StartCoroutine(ClaimFamilyBusinessAd(panel,ad,status,ticket,prepared.verified)));
            DLWStationClickSound.Bind(ad);
        }

        private IEnumerator ClaimFamilyBusinessAd(RectTransform panel,Button ad,TMP_Text status,string ticket,bool alreadyVerified)
        {
            if(familyAdBusy || panel==null || familyBusinessRewardWindow!=panel)yield break;
            familyAdBusy=true;ad.interactable=false;
            var ordinary=panel.Find("Continue")?.GetComponent<Button>();
            if(ordinary!=null)ordinary.interactable=false;
            if(!alreadyVerified)
            {
                RewardedAdResult? shown=null;
                MonetizationService.Ensure().ShowFamilyBusinessRewardedAd(ticket,value=>shown=value);
                yield return new WaitUntil(()=>shown.HasValue || panel==null || familyBusinessRewardWindow!=panel);
                if(panel==null || familyBusinessRewardWindow!=panel){familyAdBusy=false;yield break;}
                if(shown?.IsCompleted!=true){status.text=DLWFamilyBusinessLocalization.Text("ad_unavailable");familyAdBusy=false;ad.interactable=true;if(ordinary!=null)ordinary.interactable=true;yield break;}
            }
            status.text=DLWFamilyBusinessLocalization.Text("ad_verifying");
            // No base reward until the network has verified this completed video.
            bool verified=alreadyVerified;
            for(int attempt=0;!verified && attempt<12;attempt++)
            {
                FamilyAdResponse check=null;
                yield return SendFamilyAd(new FamilyAdRequest{action="prepare"},value=>check=value);
                if(panel==null || familyBusinessRewardWindow!=panel){familyAdBusy=false;yield break;}
                verified=check?.verified==true;
                if(!verified)yield return new WaitForSecondsRealtime(2f);
            }
            if(!verified){status.text=DLWFamilyBusinessLocalization.Text("ad_verifying");familyAdBusy=false;ad.interactable=true;if(ordinary!=null)ordinary.interactable=true;yield break;}
            if(!FamilyDone && ordinary!=null)
            {
                familyAdBusy=false;ordinary.interactable=true;
                yield return ClaimFamilyBusinessBase(panel,ordinary,ad,status,boosted:true);
                if(!FamilyDone){familyAdBusy=false;ad.interactable=true;yield break;}
                familyAdBusy=true;ordinary.interactable=false;
            }
            for(int attempt=0;attempt<8;attempt++)
            {
                FamilyAdResponse claimed=null;
                yield return SendFamilyAd(new FamilyAdRequest{action="claim",adTicket=ticket},value=>claimed=value);
                if(panel==null || familyBusinessRewardWindow!=panel){familyAdBusy=false;yield break;}
                if(claimed?.success==true && (claimed.claimed||claimed.duplicate||claimed.bonusAwarded>0))
                {status.text=DLWFamilyBusinessLocalization.Text("ad_done");ad.gameObject.SetActive(false);
                    if(claimed.wallet!=null)DLWImperialCurrencyService.ApplyServer(claimed.wallet,playCreditSound:false);
                    DLWScrapPickupFeed.RefreshSlumsReputation();
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));familyAdBusy=false;PlayFamilyRewardSound();CloseFamilyBusinessReward();yield break;}
                if(claimed?.error!="ad-verification-pending")break;
                yield return new WaitForSecondsRealtime(2f);
            }
            status.text=DLWFamilyBusinessLocalization.Text("ad_unavailable");familyAdBusy=false;ad.interactable=true;if(ordinary!=null)ordinary.interactable=true;
        }
    }
}
