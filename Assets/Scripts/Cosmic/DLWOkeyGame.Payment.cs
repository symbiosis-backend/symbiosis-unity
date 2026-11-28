using System;
using System.Collections;
using System.Text;
using System.Globalization;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame
    {
        [Serializable] private sealed class EntryRequest {public string token,connectionId,commandId,sessionId;}
        [Serializable] private sealed class EntryReply {public bool success;public string error,status,sessionId,soloSessionId;public long walletSolars,walletRevision,entryCost;}
        private long walletSolars,walletRevision,entryCost=10;
        private UnityEngine.UI.Button menuWalletAction;
        private RectTransform walletFocusPage;
        private bool walletKnown,paymentBusy,walletLoading,walletError;
        private string soloSessionId,soloCommand,soloCommandToken;
        private void OnOkeyCurrencyChanged()
        {
            if(localPlaytest || !DLWImperialCurrencyService.TryGetCurrent(out long solars,out long revision) || revision<walletRevision)return;
            walletSolars=solars;walletRevision=revision;walletKnown=true;walletError=false;
            ShowWallet();
        }
        private void ApplyOkeyWallet(long solars,long revision)
        {
            // A status request may finish after a newer paid-entry/table reply.
            if(revision<walletRevision)return;
            walletSolars=Math.Max(0,solars);walletKnown=true;walletError=false;
            if(revision<=0)return;
            walletRevision=revision;
            DLWImperialCurrencyService.ApplyServer(new DLWOnlineImperialWalletSnapshot{solars=walletSolars,revision=revision},false);
            // A world-state update can already contain a newer wallet revision.
            if(DLWImperialCurrencyService.TryGetCurrent(out long currentSolars,out long currentRevision) && currentRevision>walletRevision)
            {walletSolars=currentSolars;walletRevision=currentRevision;}
        }
        private void ShowWallet()
        {
            if(body==null)return;
            var events=UnityEngine.EventSystems.EventSystem.current;
            var previous=body.Find("Wallet");
            if(previous!=null)
            {
                if(events!=null && events.currentSelectedGameObject==previous.gameObject)walletFocusPage=body;
                previous.gameObject.SetActive(false);
                // Destroy is deferred. Keep the canonical name on the current wallet only.
                previous.name="RetiredWallet";
                Destroy(previous.gameObject);
            }
            Vector2 minimum=tablePage?new Vector2(.015f,.918f):MenuMin(DLWOkeyMenuGeometry.Wallet);
            Vector2 maximum=tablePage?new Vector2(.155f,.985f):MenuMax(DLWOkeyMenuGeometry.Wallet);
            var pill=Panel(body,"Wallet",new Color(.04f,.11f,.08f),minimum,maximum);
            if(!MenuV3Art(pill,"secondary_button"))MenuArt(pill,"wallet_pill");
            var well=Panel(pill.transform,"AmountField",new Color(.015f,.06f,.045f,.65f),new Vector2(.25f,.20f),new Vector2(.94f,.80f));well.raycastTarget=false;
            var coin=Panel(pill.transform,"Sol",Color.white,new Vector2(.04f,.15f),new Vector2(.235f,.85f));
            coin.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);coin.preserveAspect=true;coin.raycastTarget=false;coin.enabled=coin.sprite!=null;
            bool failed=walletError && !walletLoading;
            bool statusCaption=failed || walletLoading;
            string value=failed?T("retry"):walletLoading?T("loading"):!walletKnown?"…":walletSolars.ToString("N0",CultureInfo.InvariantCulture).Replace(',',' ');
            var amount=Label(pill.transform,"Amount",value,statusCaption?24:tablePage?26:34,
                new Vector2(.27f,.12f),new Vector2(statusCaption?.94f:.78f,.88f),statusCaption);
            amount.fontSizeMin=statusCaption?18:tablePage?20:26;amount.color=Cream;
            amount.fontStyle=TMPro.FontStyles.Normal;amount.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
            if(!statusCaption)
            {
                amount.alignment=TMPro.TextAlignmentOptions.MidlineRight;
                var unit=Label(pill.transform,"Unit","SOL",tablePage?18:20,new Vector2(.81f,.15f),new Vector2(.96f,.85f),true);
                unit.fontSizeMin=tablePage?16:18;unit.color=Gold;unit.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
            }
            var button=pill.gameObject.AddComponent<UnityEngine.UI.Button>();button.targetGraphic=pill;
            ApplyMenuButtonStates(button,false);
            menuWalletAction=button;button.interactable=!walletLoading && !paymentBusy && !requestBusy;
            button.onClick.AddListener(()=>{if(CashInventorySuggested)OpenCashInventory();else if(!walletLoading && !paymentBusy)StartCoroutine(LoadWallet());});DLWStationClickSound.Bind(button);
            if(!walletLoading)
            {
                if(walletFocusPage==body && events!=null &&
                    (events.currentSelectedGameObject==null || (previous!=null && events.currentSelectedGameObject==previous.gameObject)) &&
                    !helpOpen && !CashInventoryVisible && button.IsInteractable())button.Select();
                walletFocusPage=null;
            }
        }
        private IEnumerator LoadWallet()
        {
#if UNITY_EDITOR
            if(localPlaytest){walletKnown=true;walletError=false;walletSolars=DLWOkeyEditorPlaytest.Wallet;entryCost=10;ShowWallet();yield break;}
#endif
            if(walletLoading)yield break;
            var token=ProfileService.GetCurrentSessionToken();
            if(string.IsNullOrEmpty(token)){walletKnown=false;walletError=true;ShowWallet();yield break;}
            long requestedRevision=walletRevision;
            walletLoading=true;ShowWallet();
            using(var request=EntryHttp("status",new EntryRequest{token=token,connectionId=DLWOnlineWorldRuntime.CurrentConnectionId}))
            {
                yield return request.SendWebRequest();
                walletLoading=false;
                if(token!=ProfileService.GetCurrentSessionToken())yield break;
                EntryReply response=ReadEntry(request);
                if(response!=null && response.success)
                {
                    ApplyOkeyWallet(response.walletSolars,response.walletRevision);entryCost=response.entryCost;
                    if(rules==null && !onlinePage && !string.IsNullOrEmpty(response.soloSessionId))soloSessionId=response.soloSessionId;
                    ShowWallet();
                }
                else
                {
                    // A newer world or payment snapshot can arrive while this read is pending.
                    if(walletRevision<=requestedRevision){walletKnown=false;walletError=true;}
                    ShowWallet();
                }
            }
        }
        private void StartPaidRound()
        {
            if(paymentBusy || onlinePage)return;
            paymentBusy=true;
            StartCoroutine(BuySoloRound());
        }
        private IEnumerator BuySoloRound()
        {
#if UNITY_EDITOR
            if(localPlaytest)
            {
                if(soloCommand==null)soloCommand=Guid.NewGuid().ToString("N");
                if(!DLWOkeyEditorPlaytest.TryCharge(soloCommand,out var testRound,out var testWallet))
                {soloCommand=null;paymentBusy=false;PaymentNotice("funds");yield break;}
                soloSessionId=testRound;soloCommand=null;walletKnown=true;walletSolars=testWallet;entryCost=10;paymentBusy=false;
                StartRound();ShowWallet();yield break;
            }
#endif
            string token=ProfileService.GetCurrentSessionToken(),connection=DLWOnlineWorldRuntime.CurrentConnectionId;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            if(string.IsNullOrEmpty(token)||string.IsNullOrEmpty(connection)){paymentBusy=false;PaymentNotice("connection_required");yield break;}
            if(soloCommand==null && !string.IsNullOrEmpty(soloSessionId))
            {
                yield return EndSoloTicket();
                if(!string.IsNullOrEmpty(soloSessionId)){paymentBusy=false;PaymentNotice("request_failed");yield break;}
            }
            if(soloCommand==null || soloCommandToken!=token){soloCommand=Guid.NewGuid().ToString("N");soloCommandToken=token;}
            PaymentNotice("paying",false);
            using(var request=EntryHttp("solo/begin",new EntryRequest{token=token,connectionId=connection,commandId=soloCommand}))
            {
                yield return request.SendWebRequest();paymentBusy=false;
                if(token!=ProfileService.GetCurrentSessionToken() || character!=DLWOnlineCharacterRosterService.ActiveCharacterId)yield break;
                EntryReply response=ReadEntry(request);
                if(request.result==UnityWebRequest.Result.ConnectionError || request.responseCode>=500 || response==null)
                {PaymentNotice("payment_uncertain");yield break;}
                if(!response.success)
                {
                    soloCommand=null;
                    bool insufficient=response.error!=null && (response.error.Contains("fund")||response.error.Contains("insufficient"));
                    PaymentNotice(OkeyCashErrorKey(response.error)??(insufficient?"funds":"request_failed"));
                    // Another purchase may have changed the balance since this menu opened.
                    // Error replies do not carry a wallet value: read status instead of inventing one.
                    if(insufficient){walletKnown=false;StartCoroutine(LoadWallet());}
                    yield break;
                }
                if(string.IsNullOrEmpty(response.sessionId)){PaymentNotice("payment_uncertain");yield break;}
                if(!string.IsNullOrEmpty(response.status) && response.status!="active"){soloCommand=null;PaymentNotice("request_failed");yield break;}
                soloSessionId=response.sessionId;soloCommand=null;ApplyOkeyWallet(response.walletSolars,response.walletRevision);entryCost=response.entryCost;
                StartRound();ShowWallet();
            }
        }
        private string paymentNoticeKey;
        private bool paymentNoticeError;
        private void PaymentNotice(string key,bool error=true,bool playSound=true)
        {
            paymentNoticeKey=key;paymentNoticeError=error;
            if(body==null)return;var old=body.Find("PaymentNotice");if(old!=null){old.gameObject.SetActive(false);Destroy(old.gameObject);}
            var benefits=body.Find("Benefits");if(benefits!=null)benefits.gameObject.SetActive(false);
            var test=body.Find("TestNotice");if(test!=null)test.gameObject.SetActive(false);
            bool inRound=rules!=null || OnlineMatch;
            Vector2 noticeMinimum=inRound && tablePage?new Vector2(.25f,RoundStatusMin.y):
                inRound?RoundStatusMin:new Vector2(.06f,.01f);
            Vector2 noticeMaximum=inRound && tablePage?new Vector2(.75f,RoundStatusMax.y):
                inRound?RoundStatusMax:new Vector2(.94f,.075f);
            var notice=Panel(body,"PaymentNotice",error?new Color(.20f,.075f,.035f,.98f):new Color(.045f,.15f,.105f,.98f),
                noticeMinimum,noticeMaximum);
            Label(notice.transform,"Message",T(key),22,new Vector2(.02f,.06f),new Vector2(.98f,.94f),true);
            if(error && playSound)DLWOkeyAudio.Play(gameObject,"error",.25f);
        }
        private static UnityWebRequest EntryHttp(string route,EntryRequest payload)
        {
            var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/oz-okey/"+route),"POST");
            request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;
            request.SetRequestHeader("Content-Type","application/json");ProfileService.ApplySessionAuthorization(request,payload.token);BackendEndpoints.ApplyClientVersionHeaders(request);return request;
        }
        private static EntryReply ReadEntry(UnityWebRequest request)
        {try{return JsonUtility.FromJson<EntryReply>(request.downloadHandler.text);}catch(ArgumentException){return null;}}
        private IEnumerator EndSoloTicket()
        {
#if UNITY_EDITOR
            if(localPlaytest){soloSessionId=null;yield break;}
#endif
            if(string.IsNullOrEmpty(soloSessionId))yield break;
            using(var request=EntryHttp("solo/end",new EntryRequest{token=ProfileService.GetCurrentSessionToken(),connectionId=DLWOnlineWorldRuntime.CurrentConnectionId,sessionId=soloSessionId}))
            {
                yield return request.SendWebRequest();var reply=ReadEntry(request);
                if(reply!=null && reply.success)soloSessionId=null;
            }
        }
        private IEnumerator EndSoloAndReturn(bool close)
        {
            if(paymentBusy)yield break;paymentBusy=true;
            bool fromRound=rules!=null || OnlineMatch;
            CancelInteractions();if(fromRound)RenderRound();
            yield return EndSoloTicket();paymentBusy=false;
            if(!string.IsNullOrEmpty(soloSessionId)){if(fromRound)RenderRound();PaymentNotice("request_failed");yield break;}
            if(close)CloseGame();else ShowLobby();
        }
    }
}
