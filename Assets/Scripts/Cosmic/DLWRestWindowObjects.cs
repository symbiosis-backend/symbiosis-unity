using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWRestWindowObjects : MonoBehaviour
    {
        [Serializable] private sealed class Body { public string action,characterId,activityId="nap",transactionId,objectId; }
        [Serializable] private sealed class Reply
        {
            public bool success,duplicate;
            public string error,objectId;
            public int kind,rewardSolars;
            public float remainingSeconds,lifetimeSeconds;
            public DLWOnlineImperialWalletSnapshot wallet;
        }
        private string character,session,transaction,currentId;
        private RectTransform pane,feedbackRoot,flyby;
        private DLWRestFlybyClick hit;
        private float deadline,flightStarted,flightDuration;
        private int kind;
        private bool busy,finished;
        private readonly System.Collections.Generic.HashSet<string> caught = new System.Collections.Generic.HashSet<string>();
        private readonly System.Collections.Generic.HashSet<string> passed = new System.Collections.Generic.HashSet<string>();
        private bool StillHere => this!=null && !finished && gameObject.activeInHierarchy && character==DLWOnlineCharacterRosterService.ActiveCharacterId && session==ProfileService.GetCurrentSessionToken();
        internal static DLWRestWindowObjects Build(RectTransform pane,RectTransform feedbackRoot,string character,string session,string transaction)
        {
            var controller=pane.gameObject.AddComponent<DLWRestWindowObjects>();
            controller.pane=pane;controller.feedbackRoot=feedbackRoot;controller.character=character;controller.session=session;controller.transaction=transaction;
            var image=new GameObject("RewardFlyby",typeof(RectTransform),typeof(Image),typeof(DLWRestFlybyClick)).GetComponent<Image>();
            image.transform.SetParent(pane,false);controller.flyby=image.rectTransform;
            controller.flyby.anchorMin=controller.flyby.anchorMax=new Vector2(.5f,.5f);
            controller.flyby.sizeDelta=new Vector2(27f,27f);
            image.preserveAspect=true;controller.hit=image.GetComponent<DLWRestFlybyClick>();controller.hit.Click=controller.Hit;
            image.gameObject.SetActive(false);controller.StartCoroutine(controller.Poll());return controller;
        }
        private IEnumerator Poll()
        {
            yield return new WaitForSecondsRealtime(5.5f);
            while(StillHere)
            {
                if(!busy)
                {
                    Reply reply=null;yield return Send("home_window_object_status",null,r=>reply=r);
                    if(!StillHere)yield break;
                    if(reply?.success==true && !busy)
                    {
                        if(!string.IsNullOrEmpty(reply.objectId) && !caught.Contains(reply.objectId) && !passed.Contains(reply.objectId) && reply.remainingSeconds>0f)
                        {
                            if(currentId==reply.objectId){yield return new WaitForSecondsRealtime(1f);continue;}
                            if(reply.remainingSeconds<1.5f){passed.Add(reply.objectId);yield return new WaitForSecondsRealtime(1f);continue;}
                            currentId=reply.objectId;kind=Mathf.Clamp(reply.kind,0,2);
                            hit.Radius=new Vector2(.48f,kind==0?.26f:.43f);
                            flightStarted=Time.unscaledTime;
                            flightDuration=Mathf.Min(4f,reply.remainingSeconds-.2f);
                            deadline=Time.unscaledTime+reply.remainingSeconds;
                            flyby.GetComponent<Image>().sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_rest_flyby_"+kind);
                            PositionFlyby(0f);
                            flyby.gameObject.SetActive(true);
                        }
                        else {currentId=null;flyby.gameObject.SetActive(false);}
                    }
                }
                yield return new WaitForSecondsRealtime(1f);
            }
        }
        private void Update()
        {
            if(flyby==null || !flyby.gameObject.activeSelf)return;
            float remaining=deadline-Time.unscaledTime;
            if(remaining<=0f){flyby.gameObject.SetActive(false);return;}
            float t=Mathf.Clamp01((Time.unscaledTime-flightStarted)/flightDuration);
            if(t>=1f){passed.Add(currentId);flyby.gameObject.SetActive(false);return;}
            PositionFlyby(t);
            hit.Enabled=StillHere && !busy;
        }
        private void PositionFlyby(float t)
        {
            bool reverse=kind==1;
            float outside=.5f+flyby.rect.width/(2f*Mathf.Max(1f,pane.rect.width))+.03f;
            float x=Mathf.Lerp(-outside,outside,t)*(reverse?-1f:1f);
            float y=kind==0?.18f:kind==1?-.12f:.04f;
            y+=Mathf.Sin(t*Mathf.PI)*.07f;
            flyby.anchoredPosition=new Vector2(x*pane.rect.width,y*pane.rect.height);
            flyby.localRotation=Quaternion.Euler(0,0,kind==1?t*80f:Mathf.Sin(t*Mathf.PI)*-8f);
        }
        private void Hit(Vector2 screenPoint,Camera camera)
        {
            if(!StillHere || busy || string.IsNullOrEmpty(currentId) || Time.unscaledTime>=deadline)return;
            busy=true;hit.Enabled=false;flyby.gameObject.SetActive(false);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(feedbackRoot,screenPoint,camera,out Vector2 local);
            StartCoroutine(Claim(currentId,local));
        }
        private IEnumerator Claim(string id,Vector2 local)
        {
            Reply reply=null;yield return Send("home_window_object_claim",id,r=>reply=r);
            if(!StillHere)yield break;
            if(reply?.success==true)
            {
                caught.Add(id);
                if(reply.wallet!=null)DLWImperialCurrencyService.ApplyServer(reply.wallet);
                if(reply.rewardSolars==1 && !reply.duplicate)StartCoroutine(RewardPopup(local));
                currentId=null;
            }
            else if(Time.unscaledTime<deadline)flyby.gameObject.SetActive(true);
            busy=false;
        }
        private IEnumerator RewardPopup(Vector2 at)
        {
            var root=new GameObject("CaughtObjectSolReward",typeof(RectTransform),typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(feedbackRoot,false);root.anchorMin=root.anchorMax=feedbackRoot.pivot;root.sizeDelta=new Vector2(100f,48f);root.anchoredPosition=at;
            var group=root.GetComponent<CanvasGroup>();group.interactable=group.blocksRaycasts=false;
            var text=DLWObjectWindowUi.Label(root,"Reward","+1",36f,new Vector2(0,0),new Vector2(.55f,1));
            text.color=new Color(.4f,1f,.52f);text.fontStyle=FontStyles.Bold;text.alignment=TextAlignmentOptions.Right;text.raycastTarget=false;
            var icon=new GameObject("Sol",typeof(RectTransform),typeof(Image)).GetComponent<Image>();icon.transform.SetParent(root,false);
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.62f,.17f),new Vector2(.95f,.83f));
            icon.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);icon.preserveAspect=true;icon.raycastTarget=false;
            float elapsed=0f;
            while(elapsed<1.25f && root!=null)
            {
                elapsed+=Time.unscaledDeltaTime;float t=Mathf.Clamp01(elapsed/1.25f);
                root.anchoredPosition=at+Vector2.up*(52f*t);group.alpha=1f-Mathf.SmoothStep(0f,1f,t);yield return null;
            }
            if(root!=null)Destroy(root.gameObject);
        }
        private IEnumerator Send(string action,string objectId,Action<Reply> callback)
        {
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/new-home"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Body{action=action,characterId=character,transactionId=transaction,objectId=objectId})));
            request.downloadHandler=new DownloadHandlerBuffer();request.timeout=8;
            request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,session);
            yield return request.SendWebRequest();Reply reply=null;
            try{reply=JsonUtility.FromJson<Reply>(request.downloadHandler.text);}catch(ArgumentException){}
            callback(StillHere?reply:null);
        }
        internal void StopInteraction(){finished=true;StopAllCoroutines();if(flyby!=null)flyby.gameObject.SetActive(false);}
    }
    internal sealed class DLWRestFlybyClick : MonoBehaviour,IPointerClickHandler
    {
        internal Action<Vector2,Camera> Click;
        internal bool Enabled=true;
        internal Vector2 Radius=new Vector2(.48f,.43f);
        public void OnPointerClick(PointerEventData e)
        {
            if(!Enabled || e.button!=PointerEventData.InputButton.Left)return;
            var rect=(RectTransform)transform;
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect,e.position,e.pressEventCamera,out var point))return;
            Vector2 center=rect.rect.center;
            float x=(point.x-center.x)/(rect.rect.width*Radius.x),y=(point.y-center.y)/(rect.rect.height*Radius.y);
            if(x*x+y*y<=1f)Click?.Invoke(e.position,e.pressEventCamera);
        }
    }
}
