using System;
using System.Collections;
using MahjongGame.Networking;
using MahjongGame.Monetization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        // Temporarily excluded from NPC quest offers while its chain is being redesigned.
        private static bool SemIntroQuestListed => false;
        private const string SemParcelArt = "DynastyLegacy/UI/SemLogisticsQuestV03/parcel";
        private int semLogisticsDeliveries;
        private bool semLogisticsUnlocked;
        private static void PrewarmSemQuestAd() => _ = MonetizationService.Ensure().CanShowSemWorkRewardedAd();

        private static bool ApplySemQuestReset(long revision)
        {
            string key=SaveKey;
            if(key==null||revision<=0)return false;
            string marker=key+".questResetRevision";
            long.TryParse(PlayerPrefs.GetString(marker,"0"),out long applied);
            if(revision<=applied)return false;
            foreach(string suffix in new[]{".slums",".slums.newHomeStage",".slums.mailRegistered",
                ".slums.guideLetterRead",".slums.firstStepResultSeen",".slums.introAbandoned",".slums.introResultSeen",".slums.familyResultSeen"})
                PlayerPrefs.DeleteKey(key+suffix);
            PlayerPrefs.SetString(marker,revision.ToString(System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            oldSignCharacter=oldSignSession=null;oldSignStage=-1;
            oldSignRequestSerial++;
            miranJournalCharacter=miranJournalToken=null;
            DLWSpyContracts.InvalidateQuestCache();
            return true;
        }

        internal static bool TryGetSemLogisticsJournal(RectTransform world, out bool completed, out string objective)
        {
            var story = world != null ? world.GetComponent<DLWMissingChildQuest>() : null;
            completed = story != null && story.HasCurrentLogisticsStatus && story.semLogisticsDeliveries > 0;
            bool active = story != null && story.ActiveLogisticsSeconds > 0;
            objective = GameLocalization.Text(completed ? "dlw.slums.logistics.unlocked" : "dlw.slums.logistics.quest_target");
            if (active) objective += "\n" + LogisticsTimer(story.ActiveLogisticsSeconds);
            return completed || (active && story.logisticsIntroductory);
        }

        internal bool NavigateToSemLogisticsTarget()
        {
            if (ActiveLogisticsSeconds <= 0 || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || DLWOnlineWorldRuntime.IsObservingContract ||
                FindStoryTarget(BlindBeaconStationId) == null) return false;
            NavigateToSlumsWorkTarget(BlindBeaconStationId);
            return true;
        }

        private void ShowSemLogistics(LogisticsResponse response)
        {
            ApplySemLogisticsStatus(DLWOnlineCharacterRosterService.ActiveCharacterId, ProfileService.GetCurrentSessionToken(), response);
            if(response.deliveries>0 && response.introAd?.claimed != true) OpenSemLogisticsReward(slumsStationWindow);
            else if(response.active || response.remainingSeconds>0) ShowSemLogisticsLegacy(response);
            else OpenSemLogisticsQuest();
        }

        private bool SemParcelVisible => HasCurrentLogisticsStatus && ActiveLogisticsSeconds == 0 &&
            !semLogisticsUnlocked && semLogisticsDeliveries == 0 &&
            (!DLWOnlineCharacterRosterService.TryGetActive(out var active) || !DLWProfessionProgress.IsUnlocked(active.professionSkills, "logistics"));

        private void BuildSemRoomParcel(RectTransform art)
        {
            if (art == null) return;
            PrewarmSemQuestAd();
            var root = new GameObject("SemQuestParcel", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(art, false);
            DLWMarketUi.SetAnchors(root, new Vector2(.665f,.12f),new Vector2(.835f,.365f));
            var picture = new GameObject("Parcel",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(root,false);
            DLWMarketUi.SetAnchors(picture.rectTransform,Vector2.zero,Vector2.one);
            picture.sprite=global::DownloadedResources.Load<Sprite>(SemParcelArt);picture.preserveAspect=true;picture.raycastTarget=false;
            var actions = new GameObject("ParcelActions",typeof(RectTransform)).GetComponent<RectTransform>();
            actions.SetParent(art,false);DLWMarketUi.SetAnchors(actions,new Vector2(.48f,.37f),new Vector2(.93f,.61f));
            actions.gameObject.SetActive(false);
            var sequence = actions.gameObject.AddComponent<DLWInteractionBubbleSequence>();
            var selection = new GameObject("ParcelSelection", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            selection.transform.SetParent(root, false);
            selection.transform.SetAsFirstSibling();
            DLWMarketUi.SetAnchors(selection.rectTransform, Vector2.zero, Vector2.one);
            selection.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SemLogisticsQuestV03/parcel-selection");
            selection.preserveAspect = true;
            selection.raycastTarget = false;
            selection.gameObject.SetActive(false);
            sequence.SelectionHighlight = selection.gameObject;
            var buttons=new GameObject("Choices",typeof(RectTransform)).GetComponent<RectTransform>();buttons.SetParent(actions,false);
            DLWMarketUi.SetAnchors(buttons,Vector2.zero,Vector2.one);sequence.Add(buttons);
            var free=DLWObjectWindowUi.Button(buttons,"ReputationQuest",GameLocalization.Text("dlw.slums.logistics.unlock_quest"),()=>
            {actions.gameObject.SetActive(false);OpenSemLogisticsQuest();},new Vector2(0,.52f),new Vector2(1,1));
            StyleParcelAction(free);
            DLWObjectActionRuntime.BindQuestTab(free,()=>SemParcelVisible,()=>false,rightAligned:true);
            var paid=DLWObjectWindowUi.Button(buttons,"PaidUnlock",GameLocalization.Text("dlw.slums.logistics.unlock_paid"),()=>
            {actions.gameObject.SetActive(false);OpenSemLogisticsQuest(paid:true);},Vector2.zero,new Vector2(1,.48f));
            StyleParcelAction(paid);
            var hit=DLWObjectWindowUi.Button(root,"ParcelHit","",sequence.Toggle,Vector2.zero,Vector2.one);
            hit.image.color=Color.clear;
            DLWObjectActionRuntime.BindQuestTab(hit,()=>SemParcelVisible,()=>false,rightAligned:true);
            var visibility=art.gameObject.AddComponent<DLWSemParcelVisibility>();
            visibility.Root=root.gameObject;visibility.Actions=actions.gameObject;visibility.Visible=()=>SemParcelVisible;
        }

        private static void StyleParcelAction(Button button)
        {
            if (button == null) return;
            // Keep both 50-reputation and 1000-SOL choices in the established
            // Slums graphite/copper double frame, including its press treatment.
            DLWRadaMobileDialogue.StyleButton(button);
            DLWStationClickSound.Bind(button);
            if (button.GetComponentInChildren<TMP_Text>(true) is TMP_Text label)
            {
                label.enableAutoSizing = false;
                label.fontSize = 40f;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.Normal;
                // Uniform breathing room without occupying the quest-marker gutter.
                label.margin = new Vector4(34f, 12f, button.name=="ReputationQuest"?88f:34f, 12f);
                if (button.name == "PaidUnlock" || button.name == "Buy")
                {
                    var sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
                    if (sprite != null)
                    {
                        label.text = GameLocalization.Text("dlw.slums.logistics.unlock_paid_icon");
                        label.margin = new Vector4(100f, 12f, 34f, 12f);
                        var coin = new GameObject("SolarIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        coin.transform.SetParent(button.transform, false);
                        coin.sprite = sprite;
                        coin.preserveAspect = true;
                        coin.raycastTarget = false;
                        coin.rectTransform.anchorMin = coin.rectTransform.anchorMax = new Vector2(0f, .5f);
                        coin.rectTransform.anchoredPosition = new Vector2(56f, 0f);
                        coin.rectTransform.sizeDelta = new Vector2(56f, 56f);
                    }
                }
            }
        }

        private void OpenSemLogisticsQuest(bool paid=false)
        {
            PrewarmSemQuestAd();
            if(paid){OpenSemPaidUnlock();return;}
            if (slumsStationWindow == null || slumsStationWindow.Find("SemLogisticsQuest")!=null) return;
            string character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            string token=ProfileService.GetCurrentSessionToken();
            RectTransform panel=null;
            void Close(){if(panel!=null)Destroy(panel.gameObject);}
            panel=FullStationOverlay(slumsStationWindow,"SemLogisticsQuest",GameLocalization.Text("dlw.slums.logistics.first"),Close,copper:true);
            panel.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            foreach(Transform child in panel)child.gameObject.SetActive(false);
            panel.GetComponent<Image>().color=new Color(.035f,.055f,.06f,1);
            var design=new GameObject("Design",typeof(RectTransform)).GetComponent<RectTransform>();
            design.SetParent(panel,false);design.anchorMin=design.anchorMax=design.pivot=new Vector2(.5f,.5f);
            design.sizeDelta=new Vector2(1600,900);design.anchoredPosition=Vector2.zero;
            var fit=design.gameObject.AddComponent<DLWSemQuestFit>();fit.Parent=panel;fit.FillScreen=true;fit.Apply();
            var skin=new GameObject("Shell",typeof(RectTransform),typeof(Image)).GetComponent<Image>();skin.transform.SetParent(design,false);
            QuestArtPlace(skin.rectTransform,0,0,1600,900);skin.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SemLogisticsQuestV03/shell");skin.raycastTarget=false;
            BuildSemQuestLabels(design);
            foreach(var label in design.GetComponentsInChildren<TMP_Text>())
            {
                string key=label.name;
                if(key is "dlw.slums.logistics.window.2" or "dlw.slums.logistics.window.12" or
                    "dlw.slums.logistics.window.17")label.gameObject.SetActive(false);
                if(key is "dlw.slums.logistics.window.22" or "dlw.slums.logistics.window.23" or
                    "dlw.slums.logistics.window.24" or "dlw.slums.logistics.window.25")label.gameObject.SetActive(false);
            }
            var reading=new GameObject("OfferReading",typeof(RectTransform)).GetComponent<RectTransform>();
            reading.SetParent(design,false);QuestArtPlace(reading,505,240,1010,200);
            var speech=DLWObjectWindowUi.ScrollText(reading,"OfferSpeech",36f);
            speech.enableAutoSizing=false;
            speech.text=GameLocalization.Text("dlw.slums.logistics.window.22")+"\n"+
                GameLocalization.Text("dlw.slums.logistics.window.23")+"\n"+
                GameLocalization.Text("dlw.slums.logistics.window.24")+"\n\n"+
                GameLocalization.Text("dlw.slums.logistics.window.25");
            var status=QuestArtLabel(design,"",520,443,970,25,19,"#FFBE80",false);
            status.text=GameLocalization.Text("dlw.home.activity.loading");
            bool busy=false,ready=false;
            Button accept=null;
            accept=QuestArtHit(design,"Accept",1008,782,521,68,()=>StartCoroutine(Accept()));
            QuestArtHit(design,"Later",720,782,260,68,Close);
            QuestArtHit(design,"Close",1438,54,97,75,Close);
            accept.interactable=false;
            if(paid)
            {
                foreach(var label in design.GetComponentsInChildren<TMP_Text>())
                    if(label.name=="dlw.slums.logistics.window.21")label.text=GameLocalization.Text("dlw.slums.logistics.unlock_paid");
            }
            StartCoroutine(Read());
            IEnumerator Read()
            {
                LogisticsResponse response=null;
                yield return SendLogisticsRequest(character,token,"status",r=>response=r);
                if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                if(response?.success==true)ApplySemLogisticsStatus(character,token,response);
                int reputation=-1;
                if(!paid)yield return FetchSlumsReputation(_=>{},points=>reputation=points);
                if(panel==null||character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                ready=response?.success==true&&!response.active&&response.remainingSeconds==0&&(paid||reputation>=50);
                accept.interactable=ready;
                status.text=response?.success!=true?GameLocalization.Text("dlw.slums.quest.retry"):
                    response.active?GameLocalization.Text("dlw.slums.logistics.in_transit"):
                    response.remainingSeconds>0?LogisticsCooldown(response):
                    !paid&&reputation<50?GameLocalization.Text("dlw.slums.logistics.reputation_required"):
                    paid?GameLocalization.Text("dlw.slums.logistics.paid_notice"):"";
            }
            IEnumerator Accept()
            {
                if(busy||!ready||character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                busy=true;accept.interactable=false;
                bool previouslyActive=ActiveLogisticsSeconds>0;
                LogisticsResponse response=null;
                yield return SendLogisticsRequest(character,token,paid?"unlock_sol":"accept",r=>response=r);
                if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                if(response?.success==true)
                {
                    ApplySemLogisticsStatus(character,token,response);
                    if(!previouslyActive&&(response.active||paid))PlayQuestSound();
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));
                    DLWScrapPickupFeed.RefreshQuestItems();
                    PrewarmSemQuestAd();
                    Close();yield break;
                }
                busy=false;
                if(panel!=null)
                {
                    status.text=GameLocalization.Text(response?.error switch
                    {
                        "character-inventory-full"=>"dlw.slums.logistics.inventory_full",
                        "logistics-introduction-solars-required"=>"dlw.slums.logistics.sol_required",
                        "logistics-introduction-reputation-required"=>"dlw.slums.logistics.reputation_required",
                        _=>"dlw.slums.quest.retry"
                    });
                    accept.interactable=ready;
                }
            }
        }

        private void OpenSemPaidUnlock()
        {
            if(slumsStationWindow==null||slumsStationWindow.Find("SemPaidUnlock")!=null)return;
            RectTransform panel=null;
            void Close(){if(panel!=null)Destroy(panel.gameObject);}
            panel=FullStationOverlay(slumsStationWindow,"SemPaidUnlock",GameLocalization.Text("dlw.professions.skill.logistics"),Close,copper:true);
            var body=DLWObjectWindowUi.Label(panel,"Description",GameLocalization.Text("dlw.slums.logistics.paid_notice"),32,
                new Vector2(.15f,.45f),new Vector2(.85f,.72f));body.alignment=TextAlignmentOptions.Center;
            var state=DLWObjectWindowUi.Label(panel,"Status","",27,new Vector2(.15f,.32f),new Vector2(.85f,.45f));state.alignment=TextAlignmentOptions.Center;
            bool busy=false;
            var buy=DLWObjectWindowUi.Button(panel,"Buy",GameLocalization.Text("dlw.slums.logistics.unlock_paid"),()=>{},
                new Vector2(.28f,.17f),new Vector2(.72f,.29f));
            StyleParcelAction(buy);
            buy.onClick.AddListener(()=>{if(!busy)StartCoroutine(Buy());});
            IEnumerator Buy()
            {
                busy=true;buy.interactable=false;
                string character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken();
                bool wasUnlocked=semLogisticsUnlocked;
                LogisticsResponse response=null;yield return SendLogisticsRequest(character,token,"unlock_sol",r=>response=r);
                if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId||token!=ProfileService.GetCurrentSessionToken())yield break;
                if(response?.success==true)
                {
                    ApplySemLogisticsStatus(character,token,response);DLWScrapPickupFeed.RefreshQuestItems();
                    StartCoroutine(DLWOnlineCharacterRosterService.Refresh((_,__)=>{}));
                    if(!wasUnlocked&&response.unlocked)PlayQuestSound();Close();yield break;
                }
                busy=false;if(panel==null)yield break;buy.interactable=true;
                state.text=GameLocalization.Text(response?.error=="logistics-introduction-solars-required"?
                    "dlw.slums.logistics.sol_required":"dlw.slums.quest.retry");
            }
        }

        private static void QuestArtPlace(RectTransform r,float x,float y,float w,float h)
        {r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);}
        private static TMP_Text QuestArtLabel(RectTransform parent,string key,float x,float y,float w,float h,float size,string html,bool centered)
        {
            var t=DLWObjectWindowUi.Label(parent,key,string.IsNullOrEmpty(key)?"":GameLocalization.Text(key),size,Vector2.zero,Vector2.one);
            QuestArtPlace(t.rectTransform,x,y,w,h);t.enableAutoSizing=false;t.fontSize=size;t.textWrappingMode=TextWrappingModes.Normal;
            t.overflowMode=TextOverflowModes.Overflow;t.alignment=centered?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            if(ColorUtility.TryParseHtmlString(html,out var color))t.color=color;t.raycastTarget=false;return t;
        }
        private static Button QuestArtHit(RectTransform parent,string name,float x,float y,float w,float h,UnityEngine.Events.UnityAction action)
        {
            var button=DLWObjectWindowUi.Button(parent,name,"",action,Vector2.zero,Vector2.one);
            QuestArtPlace(button.image.rectTransform,x,y,w,h);button.image.color=Color.clear;
            button.transition=Selectable.Transition.None;DLWStationClickSound.Bind(button);
            var tint=new GameObject("InteractionTint",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            tint.transform.SetParent(button.transform,false);DLWMarketUi.SetAnchors(tint.rectTransform,Vector2.zero,Vector2.one);
            tint.color=Color.clear;tint.raycastTarget=false;
            var feedback=button.gameObject.AddComponent<DLWSemQuestButtonFeedback>();feedback.Button=button;feedback.Tint=tint;
            return button;
        }
        private static void BuildSemQuestLabels(RectTransform design)
        {
                        QuestArtLabel(design, "dlw.slums.logistics.window.0", 151f,58.1f,1347f,29.45f,19f, "#b5a38a", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.1", 150f,81.1f,1348f,60.45f,39f, "#ebd9b2", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.2", 74f,542.5f,360f,23.25f,15f, "#b8aa90", true);
            QuestArtLabel(design, "dlw.slums.logistics.window.3", 74f,572.4f,360f,55.8f,36f, "#ffc76e", true);
            QuestArtLabel(design, "dlw.slums.logistics.window.4", 74f,625.8f,360f,34.1f,22f, "#c0b7a5", true);
            QuestArtLabel(design, "dlw.slums.logistics.window.5", 74f,694.8f,360f,34.1f,22f, "#b6aa92", true);
            QuestArtLabel(design, "dlw.slums.logistics.window.6", 520f,209f,978f,31f,20f, "#bea17b", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.7", 501f,513.1f,614f,29.45f,19f, "#baa17d", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.8", 703f,546.4f,413f,40.3f,26f, "#FFC76E", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.9", 703f,593.4f,413f,24.8f,16f, "#b69a70", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.10", 703f,627.9f,413f,48.05f,31f, "#ffc76e", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.11", 703f,672.6f,413f,37.2f,24f, "#FFC76E", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.12", 703f,710.2f,413f,27.9f,18f, "#a99f8b", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.13", 1185f,514.2f,323f,27.9f,18f, "#baa17d", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.14", 1264f,558.1f,244f,44.95f,29f, "#ffc76e", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.15", 1185f,629.8f,323f,34.1f,22f, "#71E68C", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.16", 1185f,662.8f,323f,34.1f,22f, "#71E68C", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.17", 1185f,715.2f,323f,27.9f,18f, "#aba08a", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.18", 140f,784.3f,540f,26.35f,17f, "#a89e88", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.19", 140f,805.3f,540f,41.85f,27f, "#71E68C", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.20", 720f,795.2f,260f,43.4f,28f, "#c6bda9", true);
            QuestArtLabel(design, "dlw.slums.logistics.window.21", 1035.5f,795.2f,490f,43.4f,28f, "#f0dfba", true);
            QuestArtLabel(design, "dlw.slums.logistics.window.22", 520f,249.2f,978f,43.4f,28f, "#e2d7c3", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.23", 520f,293.2f,978f,43.4f,28f, "#e2d7c3", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.24", 520f,337.2f,978f,43.4f,28f, "#e2d7c3", false);
            QuestArtLabel(design, "dlw.slums.logistics.window.25", 520f,394.2f,978f,43.4f,28f, "#e2d7c3", false);
        }
    }
    internal sealed class DLWSemQuestFit:MonoBehaviour
    {
        internal RectTransform Parent;
        internal bool FillScreen;
        private readonly System.Collections.Generic.Dictionary<RectTransform,float> textSizes = new();
        private readonly System.Collections.Generic.HashSet<RectTransform> placed = new();
        internal void Apply()
        {
            if(Parent==null)return;
            if(!FillScreen)
            {
                transform.localScale=Vector3.one*Mathf.Min(Parent.rect.width/1600f,Parent.rect.height/900f);
                return;
            }
            // Reflow authored coordinates into the canvas. Never stretch text transforms.
            var design=(RectTransform)transform;
            design.localScale=Vector3.one;
            design.anchorMin=Vector2.zero;design.anchorMax=Vector2.one;
            design.offsetMin=design.offsetMax=Vector2.zero;
            float scale=Mathf.Min(Parent.rect.width/1548f,Parent.rect.height/842f);
            foreach(Transform child in transform)
            {
                if(child is not RectTransform rect)continue;
                if(placed.Add(rect))
                {
                    Vector2 position=rect.anchoredPosition,size=rect.sizeDelta;
                    rect.anchorMin=new Vector2((position.x-26f)/1548f,1f-(-position.y+size.y-28f)/842f);
                    rect.anchorMax=new Vector2((position.x+size.x-26f)/1548f,1f-(-position.y-28f)/842f);
                    rect.offsetMin=rect.offsetMax=Vector2.zero;
                    if(rect.GetComponent<TMP_Text>() is TMP_Text label)
                        textSizes[rect]=Mathf.Max(26f,label.fontSize);
                }
                if(textSizes.TryGetValue(rect,out float sizeValue) && rect.GetComponent<TMP_Text>() is TMP_Text text)
                    text.fontSize=sizeValue*scale;
            }
        }
        private void LateUpdate()=>Apply();
    }
    internal sealed class DLWSemParcelVisibility:MonoBehaviour
    {
        internal GameObject Root,Actions;internal Func<bool> Visible;
        private void LateUpdate(){bool show=Visible?.Invoke()==true;if(Root!=null)Root.SetActive(show);if(!show&&Actions!=null)Actions.SetActive(false);}
    }
    internal sealed class DLWSemQuestButtonFeedback:MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        internal Button Button;internal Image Tint;private bool pressed;
        private void LateUpdate(){if(Tint!=null)Tint.color=new Color(0,0,0,Button != null && !Button.interactable ? .38f : pressed ? .16f : 0f);}
        public void OnPointerDown(PointerEventData e){pressed=Button!=null&&Button.interactable;}
        public void OnPointerUp(PointerEventData e){pressed=false;}
        public void OnPointerExit(PointerEventData e){pressed=false;}
        private void OnDisable(){pressed=false;}
    }
}
