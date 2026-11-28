using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using MahjongGame.Networking;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private RectTransform newHomeGiftWindow;
        private bool newHomeGiftSyncing,newHomeGiftSaving;
        private string newHomeGiftSyncedKey,newHomeGiftWindowKey;
        private float newHomeGiftRetryAt;
        internal static int NewHomeGiftStage => SaveKey==null?0:PlayerPrefs.GetInt(SaveKey+".slums.newHomeGiftStage",0);
        internal static string HomeManagementHintKey=>SaveKey==null?null:SaveKey+".homeManagementHint.hide";
        internal static string HomeManagementObjectHintKey(string id)=>SaveKey==null?null:SaveKey+".homeManagementObjects."+id+".hide";
        internal static bool NewHomeGiftActive => NewHomeGiftStage>0;
        [Serializable] private sealed class HomeRoomRestoration { public bool bedroom,hygiene,personalStorage; }
        internal static bool HomeRoomRestored(string room)=>SaveKey!=null && PlayerPrefs.GetInt(SaveKey+".slums.homeRestored."+room,0)==1;
        internal static int HomeRestoredRoomCount=>(HomeRoomRestored("bedroom")?1:0)+(HomeRoomRestored("hygiene_room")?1:0)+(HomeRoomRestored("personal_storage")?1:0);
        internal static string HomeRestorationChecklist()
        {
            string result=HomeGiftText("restore_rooms")+" · "+HomeRestoredRoomCount+" / 3";
            foreach(string room in new[]{"bedroom","hygiene_room","personal_storage"})
                result+="\n\n"+(HomeRoomRestored(room)?"<color=#71E68C>✓  ":"<color=#DDD2B8>□  ")+HomeGiftText(room)+"</color>";
            return result;
        }
        internal static bool NewHomeGiftDoorPending => NewHomeGiftStage==3;
        private static bool GiftMaleGuide => PlayerPrefs.GetInt("DynastyLegacy.Guide."+ProfileService.I?.Current?.PublicPlayerId,1)!=2;
        internal static string HomeGiftText(string key)=>DLWNewHomeGiftLocalization.Text(key,GiftMaleGuide);

        private void ApplyNewHomeGiftResponse(NewHomeResponse response)
        {
            if(response?.success!=true || CampaignKey==null || !response.homeGiftGranted)return;
            int previousRestored=HomeRestoredRoomCount;
            PlayerPrefs.SetInt(CampaignKey+".newHomeGiftStage",Mathf.Max(NewHomeGiftStage,response.homeGiftStage));
            PlayerPrefs.SetInt(CampaignKey+".newHomeStage",response.stage);
            if(response.homeRoomRestoration!=null)
            {
                PlayerPrefs.SetInt(CampaignKey+".homeRestored.bedroom",response.homeRoomRestoration.bedroom?1:0);
                PlayerPrefs.SetInt(CampaignKey+".homeRestored.hygiene_room",response.homeRoomRestoration.hygiene?1:0);
                PlayerPrefs.SetInt(CampaignKey+".homeRestored.personal_storage",response.homeRoomRestoration.personalStorage?1:0);
            }
            PlayerPrefs.Save();
            if(previousRestored!=HomeRestoredRoomCount)
            {
                ui?.GetComponent<DLWQuestLogRuntime>()?.UpdateQuestCards();
                if(HomeRestoredRoomCount>previousRestored)PlayQuestSound();
            }
        }
        private void TickNewHomeGift()
        {
            if(newHomeGiftWindow!=null && newHomeGiftWindowKey!=CampaignKey)
            {newHomeGiftWindow.gameObject.SetActive(false);Destroy(newHomeGiftWindow.gameObject);newHomeGiftWindow=null;}
            if(!slums || !FamilyDone || CampaignKey==null || ui==null)return;
            if(newHomeGiftSyncedKey!=CampaignKey && !newHomeGiftSyncing && Time.unscaledTime>=newHomeGiftRetryAt)
                StartCoroutine(SyncGift());
            if(newHomeGiftSyncedKey!=CampaignKey || newHomeGiftWindow!=null || familyBusinessRewardWindow!=null ||
                familyBusinessWindow!=null || familyAdBusy || newHomeGiftSaving || DLWQuestNavigationLesson.ActiveOverlay!=null)return;
            if(NewHomeStage==0 && NewHomeGiftStage==0)ShowNewHomeGiftDialogue(true);
            if(NewHomeGiftDoorPending && slumsStationStep?.station=="SlumsHive01" && slumsStationWindow!=null &&
                slumsStationWindow.Find("StationContactWindow")?.gameObject.activeInHierarchy!=true && slumsStationWindow.Find("PersonalHome")==null)
            {
                string key=CampaignKey+".newHomeGiftDoorLesson";
                if(PlayerPrefs.GetInt(key,0)==2)return;
                foreach(var button in slumsStationWindow.GetComponentsInChildren<Button>(true))
                    if(button.name=="HiveServiceHit" && button.gameObject.activeInHierarchy)
                    {DLWQuestNavigationLesson.Show(ui,button,key,HomeGiftText("door_tip"));break;}
            }
            IEnumerator SyncGift()
            {
                newHomeGiftSyncing=true;string key=CampaignKey;bool ok=false;
                yield return NewHomeAction("status",null,null,false,value=>ok=value);
                if(key==CampaignKey && ok)newHomeGiftSyncedKey=key;
                newHomeGiftRetryAt=Time.unscaledTime+5;newHomeGiftSyncing=false;
            }
        }
        private void CloseNewHomeGiftDialogue()
        {
            if(newHomeGiftSaving || newHomeGiftWindow==null)return;
            if(newHomeGiftWindowKey==CampaignKey && NewHomeStage==0 && NewHomeGiftStage==0 && CampaignKey!=null)
            {PlayerPrefs.SetInt(CampaignKey+".newHomeGiftStage",1);PlayerPrefs.Save();}
            newHomeGiftWindow.gameObject.SetActive(false);Destroy(newHomeGiftWindow.gameObject);newHomeGiftWindow=null;
        }
        private void ShowNewHomeGiftDialogue(bool guide)
        {
            if(newHomeGiftWindow!=null || !FamilyDone)return;
            if(!guide && (slumsStationStep?.station!="SlumsHive01" || storyDock==null || !storyDock.IsDockedFor(capsule)))return;
            var panel=DLWObjectWindowUi.Frame(ui,"NewHomeGiftDialogue",HomeGiftText("title"),CloseNewHomeGiftDialogue);
            newHomeGiftWindow=panel;newHomeGiftWindowKey=CampaignKey;panel.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            var canvas=panel.gameObject.AddComponent<Canvas>();canvas.overrideSorting=true;canvas.sortingOrder=32764;
            panel.gameObject.AddComponent<GraphicRaycaster>();DLWRadaMobileDialogue.StylePanel(panel.GetComponent<Image>());
            DLWGameplayModalGuard.HoldFlight(panel.gameObject);DLWStationNpcDialogueTemplate.ApplyHeader(panel);
            if(panel.Find("Title") is RectTransform heading && heading.GetComponent<TMP_Text>() is TMP_Text title)
            {
                DLWMarketUi.SetAnchors(heading,new Vector2(.17f,.875f),new Vector2(.83f,.975f));
                title.fontSize=68f;title.fontSizeMin=68f;title.fontSizeMax=68f;title.enableAutoSizing=false;
                title.alignment=TextAlignmentOptions.Center;
                title.margin=Vector4.zero;title.textWrappingMode=TextWrappingModes.NoWrap;
                heading.SetAsLastSibling();
            }
            string name=guide?(GiftMaleGuide?"Black Yang":"White Yin"):HomeGiftText("rada_name");
            var portraitArea=new GameObject("PortraitArea",typeof(RectTransform)).GetComponent<RectTransform>();
            portraitArea.SetParent(panel,false);DLWMarketUi.SetAnchors(portraitArea,new Vector2(.04f,.34f),new Vector2(.27f,.79f));
            var square=new GameObject("PortraitSquare",typeof(RectTransform),typeof(AspectRatioFitter)).GetComponent<RectTransform>();
            square.SetParent(portraitArea,false);var fit=square.GetComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;fit.aspectRatio=1;
            var avatar=new GameObject("PictureWindow",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            avatar.transform.SetParent(square,false);avatar.preserveAspect=true;avatar.raycastTarget=false;
            avatar.sprite=guide?(GiftMaleGuide?ProfileAvatarResources.GetDeveloperSprite():ProfileAvatarResources.GetWhiteYinSprite()):ProfileAvatarBuilderCatalog.GetPortraitSprite("female_11");
            DLWMarketUi.SetAnchors(avatar.rectTransform,Vector2.zero,Vector2.one);
            DLWDialoguePortraitFrame.Decorate(square);
            var speaker=DLWObjectWindowUi.Label(panel,"Speaker",name,48,new Vector2(.04f,.23f),new Vector2(.27f,.33f));
            speaker.alignment=TextAlignmentOptions.Center;speaker.enableAutoSizing=false;
            var role=DLWObjectWindowUi.Label(panel,"SpeakerRole",HomeGiftText(guide?"guide_role":"rada_role"),34,
                new Vector2(.035f,.155f),new Vector2(.28f,.24f));
            role.alignment=TextAlignmentOptions.Center;role.enableAutoSizing=false;
            role.textWrappingMode=TextWrappingModes.Normal;role.color=new Color(.82f,.76f,.64f);
            var reading=new GameObject("ReadingArea",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            reading.transform.SetParent(panel,false);DLWRadaMobileDialogue.StylePanel(reading);
            DLWMarketUi.SetAnchors(reading.rectTransform,new Vector2(.30f,.25f),new Vector2(.965f,.85f));
            var body=DLWObjectWindowUi.Label(reading.rectTransform,"Dialogue",HomeGiftText(guide?"guide":"rada"),52,new Vector2(.025f,.035f),new Vector2(.975f,.965f));
            body.alignment=TextAlignmentOptions.TopLeft;body.enableAutoSizing=false;body.richText=true;
            body.textWrappingMode=TextWrappingModes.Normal;body.color=new Color(.94f,.90f,.81f);
            var counter=DLWObjectWindowUi.Label(panel,"PageCounter","",28,new Vector2(.31f,.85f),new Vector2(.50f,.89f));
            var next=DLWObjectWindowUi.Button(panel,"AcceptGift",HomeGiftText(guide?"guide_answer":"keys"),null,new Vector2(.49f,.05f),new Vector2(.96f,.19f));
            var back=DLWObjectWindowUi.Button(panel,"Back",GameLocalization.Text("dlw.slums.ui.back"),CloseNewHomeGiftDialogue,new Vector2(.30f,.05f),new Vector2(.47f,.19f));
            var objective=DLWObjectWindowUi.Label(panel,"NextObjective",HomeGiftText(guide?"rada_objective":"door_objective"),30,new Vector2(.30f,.195f),new Vector2(.96f,.245f));
            panel.gameObject.AddComponent<DLWSector34QuestPages>().Configure(panel,body,next,back,counter,objective,
                HomeGiftText(guide?"guide_answer":"keys"),()=>
                {
                    if(newHomeGiftWindowKey!=CampaignKey)return;
                    if(guide)
                    {
                        PlayerPrefs.SetInt(CampaignKey+".newHomeGiftStage",1);PlayerPrefs.Save();CloseNewHomeGiftDialogue();
                        ui.GetComponent<DLWQuestLogRuntime>()?.UpdateQuestCards();
                    }
                    else StartCoroutine(ClaimGift(panel,next));
                },CloseNewHomeGiftDialogue);
            DLWRadaMobileDialogue.StyleButton(next);DLWRadaMobileDialogue.StyleButton(back);
        }
        private IEnumerator ClaimGift(RectTransform panel,Button button)
        {
            if(newHomeGiftSaving || slumsStationStep?.station!="SlumsHive01" || storyDock==null || !storyDock.IsDockedFor(capsule))yield break;
            newHomeGiftSaving=true;button.interactable=false;
            string key=CampaignKey,character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/new-home"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new NewHomeRequest{characterId=character,action="gift_home",stationId="SlumsHive01"})));
            request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);request.timeout=12;
            yield return request.SendWebRequest();
            newHomeGiftSaving=false;
            if(panel==null || key!=CampaignKey || character!=DLWOnlineCharacterRosterService.ActiveCharacterId || token!=ProfileService.GetCurrentSessionToken())yield break;
            NewHomeResponse response=null;try{response=JsonUtility.FromJson<NewHomeResponse>(request.downloadHandler.text);}catch(ArgumentException){}
            if(response?.success==true && response.homeGiftGranted)
            {
                ApplyNewHomeGiftResponse(response);PlayQuestSound();CloseNewHomeGiftDialogue();
                if(slumsQuestWindow!=null)ReturnToSlumsConversation();
                slumsStationWindow?.Find("StationContactWindow")?.gameObject.SetActive(false);
                ui.GetComponent<DLWQuestLogRuntime>()?.UpdateQuestCards();
            }
            else {button.interactable=true;button.GetComponentInChildren<TMP_Text>(true).text=GameLocalization.Text("dlw.slums.quest.retry");}
        }
    }
}
