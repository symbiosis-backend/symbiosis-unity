using System;
using System.Collections;
using MahjongGame.Monetization;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepSkipActions : MonoBehaviour
    {
        [Serializable] private sealed class RequestBody { public string action,characterId,activityId,transactionId,adTicket; }
        [Serializable] private sealed class Response
        {
            public bool success,sleepAdVerified,hangarRepairAdVerified;
            public string error,sleepAdTicket,hangarRepairAdTicket,adTicket;
            public int amethystBalance;
        }
        private string character,session,transaction,activity,watchedTicket;
        private Button adButton,violitButton;
        private TMP_Text notice;
        internal bool Busy { get; private set; }
        internal bool Completed { get; private set; }
        private bool StillHere => this != null && gameObject.activeInHierarchy &&
            character==DLWOnlineCharacterRosterService.ActiveCharacterId && session==ProfileService.GetCurrentSessionToken();
        internal static DLWSleepSkipActions Build(RectTransform root,string character,string session,string transaction,string activity)
        {
            var state=root.gameObject.AddComponent<DLWSleepSkipActions>();
            state.character=character;state.session=session;state.transaction=transaction;state.activity=activity;
            state.adButton=DLWObjectWindowUi.Button(root,"SkipSleepAd",GameLocalization.Text("dlw.home.sleep.skip_ad"),
                ()=>state.Begin(true),new Vector2(.735f,.80f),new Vector2(.975f,.90f));
            DLWSleepUiStyle.Button(state.adButton);
            DLWMissingChildQuest.AddRewardedVideoButtonIcon(state.adButton);
            state.violitButton=DLWObjectWindowUi.Button(root,"SkipSleepViolit",GameLocalization.Format("dlw.home.sleep.skip_violit",3),
                ()=>state.Begin(false),new Vector2(.735f,.68f),new Vector2(.975f,.78f));
            DLWSleepUiStyle.Button(state.violitButton);
            var coin=new GameObject("ViolitIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            coin.transform.SetParent(state.violitButton.transform,false);
            DLWMarketUi.SetAnchors(coin.rectTransform,new Vector2(.80f,.12f),new Vector2(.96f,.88f));
            coin.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/HudPolished/dlw_currency_violit_v1");
            coin.preserveAspect=true;coin.raycastTarget=false;
            var label=state.violitButton.GetComponentInChildren<TMP_Text>();
            DLWMarketUi.SetAnchors(label.rectTransform,new Vector2(.03f,0f),new Vector2(.79f,1f));
            foreach(var pair in new[]{state.adButton,state.violitButton})
            {
                var rect=pair.image.rectTransform;
                rect.anchorMin=rect.anchorMax=new Vector2(pair == state.adButton ? .25f : .75f,.10f);
                rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;
                DLWSleepUiReveal.Attach(pair.gameObject);
            }
            DLWSleepButtonFit.Attach(state.adButton,state.adButton.transform.Find("AdIcon") as RectTransform,true);
            DLWSleepButtonFit.Attach(state.violitButton,coin.rectTransform,false);
            var sheenObject=new GameObject("MetallicSheen",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWRewardButtonSheen));
            sheenObject.transform.SetParent(state.adButton.transform,false);sheenObject.transform.SetAsFirstSibling();
            DLWMarketUi.SetAnchors((RectTransform)sheenObject.transform,Vector2.zero,Vector2.one);
            var sheen=sheenObject.GetComponent<DLWRewardButtonSheen>();sheen.Target=state.adButton;sheen.raycastTarget=false;
            state.notice=DLWObjectWindowUi.Label(root,"SleepSkipNotice","",27f,new Vector2(.19f,.18f),new Vector2(.81f,.25f));
            state.notice.alignment=TextAlignmentOptions.Center;state.notice.raycastTarget=false;
            DLWSleepUiReveal.Attach(state.notice.gameObject);
            return state;
        }
        private void Update()
        {
            if(adButton==null)return;
            adButton.interactable=!Busy && !Completed && (watchedTicket!=null || MonetizationService.Ensure().CanShowAsyaRepairRewardedAd());
            violitButton.interactable=!Busy && !Completed;
        }
        private void Begin(bool useAd)
        {
            if(Busy || Completed || !StillHere)return;
            Busy=true;
            StartCoroutine(Skip(useAd));
        }
        private IEnumerator Skip(bool useAd)
        {
            try
            {
                notice.text=GameLocalization.Text("dlw.home.activity.loading");
                Response result=null;
                if(useAd)
                {
                    yield return Send("home_sleep_ad_prepare",null,value=>result=value);
                    if(!StillHere)yield break;
                    string ticket=result?.sleepAdTicket ?? result?.hangarRepairAdTicket ?? result?.adTicket;
                    if(result?.success!=true || string.IsNullOrEmpty(ticket)) { Fail(result?.error);yield break; }
                    if(!result.sleepAdVerified && !result.hangarRepairAdVerified && watchedTicket!=ticket)
                    {
                        RewardedAdResult? reward=null;
                        MonetizationService.Ensure().ShowAsyaRepairRewardedAd(ticket,value=>reward=value);
                        yield return new WaitUntil(()=>!StillHere || reward.HasValue);
                        if(!StillHere)yield break;
                        if(reward?.IsCompleted!=true){Fail("ad-unavailable");yield break;}
                        watchedTicket=ticket;
                    }
                    notice.text=GameLocalization.Text("dlw.spy.reward.verifying");
                    float until=Time.unscaledTime+30f;
                    do
                    {
                        yield return Send("home_sleep_ad_claim",ticket,value=>result=value);
                        if(!StillHere)yield break;
                        if(result?.success==true || result?.error!="ad-verification-pending")break;
                        yield return new WaitForSecondsRealtime(2f);
                    }while(Time.unscaledTime<until);
                }
                else yield return Send("home_sleep_violit_claim",null,value=>result=value);
                if(!StillHere)yield break;
                if(result?.success!=true){Fail(result?.error);yield break;}
                if(!useAd && CurrencyService.I!=null)CurrencyService.I.SetOzAmetist(Mathf.Max(0,result.amethystBalance));
                Completed=true;
                notice.text="";
            }
            finally { Busy=false; }
        }
        internal void Finish()
        {
            Completed=true;
            adButton.interactable=false;
            violitButton.interactable=false;
            enabled=false;
        }
        private void Fail(string error)
        {
            notice.text=GameLocalization.Text(error=="not-enough-violit" ? "dlw.home.sleep.no_violit" :
                error=="ad-verification-pending" ? "dlw.home.sleep.ad_pending" :
                error=="ad-unavailable" ? "dlw.tavern.ad_unavailable" : "dlw.slums.quest.retry");
            Debug.LogWarning("[HomeSleep] Skip failed: "+(error??"network-error"));
        }
        private IEnumerator Send(string action,string ticket,Action<Response> done)
        {
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/new-home"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new RequestBody
                {action=action,characterId=character,activityId=activity,transactionId=transaction,adTicket=ticket})));
            request.downloadHandler=new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type","application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request,session);
            request.timeout=15;
            yield return request.SendWebRequest();
            if(!StillHere){done(null);yield break;}
            Response response=null;
            try {response=JsonUtility.FromJson<Response>(request.downloadHandler.text);}catch(ArgumentException){}
            done(response);
        }
    }
}
