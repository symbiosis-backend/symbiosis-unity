using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MahjongGame.Networking;
using MahjongGame.Monetization;

namespace MahjongGame.Cosmic
{
    [DisallowMultipleComponent]
    internal sealed class DLWCrewTavernRuntime : MonoBehaviour
    {
        private const float InteractionDistance = 1800f;
        private bool terminalRecruitment;
        private bool isLastLight;
        internal static string LastLightTitle => GameLocalization.Text("dlw.slums.info.tavern");
        internal static string LastLightLore => GameLocalization.Text("dlw.slums.info.tavern_lore");
        private Func<bool> terminalAvailable;
        private Action terminalClosed;
        private string terminalSession, terminalCharacter;
        private string RecruitmentPath(string action) => "/dynasty/world/" +
            (terminalRecruitment ? "spaceport-recruitment/" : "crew-tavern/") + action;
        private string TavernLocationId => isLastLight ? "34" : "12";
        private static readonly Color Ink = new Color(0.008f, 0.022f, 0.034f, 0.99f);
        private static readonly Color Panel = new Color(0.018f, 0.07f, 0.085f, 0.98f);
        private static readonly Color Gold = new Color(0.96f, 0.65f, 0.16f, 1f);
        private static readonly Color Cyan = new Color(0.18f, 0.86f, 1f, 1f);
        private static readonly Color Ivory = new Color(0.93f, 0.95f, 0.91f, 1f);
        private static readonly Color Green = new Color(0.32f, 0.88f, 0.58f, 1f);
        private static readonly Color Red = new Color(1f, 0.34f, 0.25f, 1f);

        [Serializable] private class RequestBase { public string token; public string connectionId; }
        [Serializable] private sealed class HireRequest : RequestBase
        {
            public string captainId;
            public string transactionId;
            public long expectedRevision;
        }
        [Serializable] private sealed class CaptainDto
        {
            public string captainId;
            public string name;
            public string title;
            public string trait;
            public string gender, portraitId, backgroundId, frameId, biography;
            public int age, hourlySalarySolars;
            public int hirePriceSolars;
            public int hireBasePriceSolars, aptitudePremiumSolars;
            public float pilotingMastery;
            public float primarySkillMastery;
            public string channel, recruitmentRole, profileId, primarySkillId;
            public DLWCharacterAptitudes aptitudes;
            public bool hired;
            public int residentialSlotIndex;
        }
        [Serializable] private sealed class CaptainRosterDto { public long revision; public CaptainDto[] captains; }
        [Serializable] private sealed class HousingDto
        {
            public string unitCode;
            public int occupantSlots;
            public int occupiedSlots;
            public int freeSlots;
            public bool hasHive;
        }
        [Serializable] private sealed class TavernResponse
        {
            public bool success;
            public string error;
            public CaptainRosterDto roster;
            public HousingDto housing;
            public long salaryDebtSolars;
            [NonSerialized] public long httpStatus;
            // Kept for backwards-compatible deserialization while old tavern UI objects are phased out.
            public DLWOnlinePlayerHangarSnapshot playerHangar;
        }
        private sealed class CaptainCard
        {
            internal CaptainDto Captain;
            internal TMP_Text Text;
            internal TMP_Text Heading, Price;
            internal Image Portrait, Background, Frame;
            internal ScrollRect Scroll;
            internal RectTransform Details;
            internal Button Hire;
        }

        private readonly List<CaptainCard> cards = new List<CaptainCard>(2);
        private Button refreshCandidates;
        private string pendingHireTransaction, pendingHireCaptain, pendingRefreshTransaction;
        private long pendingHireRevision, pendingRefreshRevision;
        private RectTransform tavern;
        private DLWStationEntryRuntime entry;
        private Button restoreWindow;
        private RectTransform safeArea;
        private RectTransform world;
        private DLWPlayerCapsuleController capsule;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button mapButton;
        private GameObject proximityButton;
        private GameObject window;
        private RectTransform shipSelector;
        private RectTransform shipList;
        private TMP_Text notice;
        private TMP_Text selectorTitle;
        private Button confirmShip;
        private CaptainDto selectedCaptain;
        private string selectedShipInstanceId = string.Empty;
        private TavernResponse current;
        private bool requestInFlight;
        [Serializable] private sealed class ServiceRequest : RequestBase
        {
            public string characterId;
            public string activityId;
            public string transactionId;
            public string locationId;
            public string adTicket;
        }
        [Serializable] private sealed class ActivityDto
        {
            public string activityId, title, needId;
            public int gain, durationSeconds, priceSolars, rationCost, socialGain;
        }
        [Serializable] private sealed class CurrentActivityDto
        {
            public string activityId, characterId, transactionId;
            public double endsUnix;
            public int remainingSeconds;
        }
        [Serializable] private sealed class ServicesResponse
        {
            public bool success;
            public string error, characterId, characterName, lastCompletedTransactionId, adTicket, pendingAdTicket;
            public bool adAvailable;
            public int food, leisure, social;
            public long walletSolars, rationStock, rationCoupons;
            public ActivityDto[] activities;
            public CurrentActivityDto currentActivity;
        }
        private sealed class ActivityCard
        {
            internal string needId, activityId;
            internal TMP_Text details;
            internal TMP_Text leisureTitle, leisureGains, leisureTime, leisurePrice;
            internal GameObject leisurePriceGroup;
            internal Button button, coupon, ad;
            internal Image solIcon;
            internal ActivityDto activity;
        }
        private readonly List<ActivityCard> activityCards = new List<ActivityCard>();
        private readonly Button[] serviceTabs = new Button[4];
        private Button serviceSubtab, alternateSubtab;
        [Serializable] private sealed class Conversation { public string id, name, role, portrait, background, frame; public DialogueNode[] nodes; }
        [Serializable] private sealed class DialogueNode { public string id, text; public DialogueChoice[] choices; }
        [Serializable] private sealed class DialogueChoice { public string label, target; }
        private Conversation ownerConversation;
        private GameObject conversationPanel;
        private TMP_Text dialogueText;
        private ScrollRect dialogueScroll;
        private readonly List<Button> dialogueChoices = new List<Button>();
        private GameObject crewPanel, foodPanel, leisurePanel;
        private RectTransform symbiGridPanel;
        private RectTransform kitchenPanel;
        private DLWProfessionDutyRuntime cookingDuty;
        private DLWGameVenueRuntime symbiGridVenue;
        private readonly GameObject[] tabBackdrops = new GameObject[4];
        private TMP_Text serviceSummary;
        private int selectedTab;
        // Last Light uses the station-menu pattern: cards are the first level and
        // the legacy tavern sections are its child views.
        private GameObject lastLightMenuPanel;
        private RectTransform lastLightWorkWindow;
        private readonly List<GameObject> lastLightSectionPages = new();
        private Action lastLightSectionBack;
        private GameObject lastLightContacts;
        private Button lastLightBack;
        private Button lastLightFoxCard;
        private TMP_Text lastLightFoxVisitStatus;
        private TMP_Text lastLightContactsSummary;
        private int lastLightShownVisitorCount = int.MinValue;
        private GameObject lastLightStaffList, lastLightVisitorList;
        private GameObject lastLightContactCategories;
        private Button lastLightStaffTab, lastLightVisitorTab;
        private GameObject lastLightLobbyCategories, lastLightLobbyNames;
        private Button lastLightLobbyBobo, lastLightLobbyFox;
        private Button lastLightBoboCard;
        private int lastLightShownStaffCount = -99;
        private bool lastLightVisitorsSelected;
        private enum LastLightContact { Illar, Fox, Orhan, Bobo }
        private Conversation foxConversation, orhanConversation, boboConversation;
        private Image lastLightPortrait;
        private Sprite illarPortrait, foxPortrait, orhanPortrait, boboPortrait;
        private TMP_Text lastLightContactName, lastLightContactRole;
        private LastLightContact activeLastLightContact;
        private bool alternateSelected;
        private GameObject lastLightLeisureOverlay;
        private bool ShowingServices => !alternateSelected && (selectedTab == 1 || selectedTab == 2);
        private bool serviceRequestInFlight;
        private bool serviceStartInFlight;
        private bool waitingForRationStock;
        private int serviceActionGeneration;
        private ServicesResponse services;
        private Coroutine serviceRefreshRoutine;
        private GameObject mealOverlay;
        private RectTransform mealViewport;
        private EventSystem mealEventSystem;
        private bool mealNavigationWasEnabled;
        private Image mealArt, mealProgress;
        private TMP_Text mealRation, mealPercent;
        private AudioSource mealAudio;
        private Coroutine mealAnimation;
        private string animatedMealTransaction;
        private string pendingServiceTransaction, pendingServiceActivity, pendingServiceCharacter;
        private string pendingAdTicket, pendingAdCharacter, pendingAdSession;

        private void SelectTab(int index)
        {
            if (terminalRecruitment) index = 0;
            selectedTab = index;
            if (isLastLight && lastLightMenuPanel != null)
            {
                lastLightMenuPanel.SetActive(false);
                lastLightContacts?.SetActive(false);
                if (lastLightBack != null) lastLightBack.gameObject.SetActive(true);
            }
            Anchor(notice.rectTransform, new Vector2(.115f,isLastLight && (index == 1 || index == 2) ? .025f : index == 1 ? .015f : .07f),
                new Vector2(.885f,isLastLight && (index == 1 || index == 2) ? .115f : index == 1 ? .08f : .15f));
            alternateSelected = false;
            if (refreshCandidates != null) refreshCandidates.gameObject.SetActive(index == 0);
            SetTavernBackdrop(index);
            crewPanel.SetActive(index == 0);
            conversationPanel.SetActive(index == 3);
            SelectServiceSubtab(false);
            for (int i = 0; i < serviceTabs.Length; i++)
                if (isLastLight) DLWPhoneHudStyle.Tab(serviceTabs[i], i == index);
                else serviceTabs[i].image.color = i == index ? new Color(.65f, .9f, 1f) : Color.white;
            if (index == 0) RefreshCards();
            else if (index == 3) { notice.text = ""; ShowDialogue("greeting"); }
        }

        private void SetTavernBackdrop(int index)
        {
            for (int i = 0; i < tabBackdrops.Length; i++)
                if (tabBackdrops[i] != null) tabBackdrops[i].SetActive(index == i);
            bool hasBackdrop = index >= 0 && index < tabBackdrops.Length && tabBackdrops[index] != null;
            Image surface = window.GetComponent<Image>();
            Color tint = surface.color;
            tint.a = hasBackdrop ? 0f : 1f;
            surface.color = tint;
            Transform glass = window.transform.Find("GlassSurface");
            if (glass != null) glass.gameObject.SetActive(!hasBackdrop);
            Outline edge = surface.GetComponent<Outline>();
            if (edge != null) edge.enabled = !hasBackdrop;
        }

        private void SelectServiceSubtab(bool alternate)
        {
            alternateSelected = alternate;
            foodPanel.SetActive(ShowingServices && selectedTab == 1);
            leisurePanel.SetActive(ShowingServices && selectedTab == 2);
            serviceSummary.gameObject.SetActive(ShowingServices);
            if (serviceSubtab == null) return;
            bool showSubtabs = !isLastLight && (selectedTab == 2 || selectedTab == 1);
            serviceSubtab.gameObject.SetActive(showSubtabs);
            alternateSubtab.gameObject.SetActive(showSubtabs);
            SetButtonLabel(serviceSubtab, GameLocalization.Text(selectedTab == 1 ? "dlw.tavern.service_ui.3" : "dlw.tavern.restore"));
            SetButtonLabel(alternateSubtab, selectedTab == 1 ? GameLocalization.Text("dlw.tavern.service_ui.4") : "SYMBIGRID");
            Color selected = new Color(.65f, .9f, 1f);
            if (isLastLight)
            {
                DLWPhoneHudStyle.Tab(serviceSubtab, !alternate);
                DLWPhoneHudStyle.Tab(alternateSubtab, alternate);
            }
            else
            {
                serviceSubtab.image.color = alternate ? Color.white : selected;
                alternateSubtab.image.color = alternate ? selected : Color.white;
            }
            symbiGridPanel.gameObject.SetActive(!isLastLight && alternate && selectedTab == 2);
            bool showCook = alternate && selectedTab == 1;
            kitchenPanel.gameObject.SetActive(showCook);
            if (!showSubtabs)
            {
                if(ShowingServices) RenderServices();
                return;
            }
            notice.text = "";
            if (showCook) cookingDuty.RefreshEmbedded();
            if (ShowingServices) RenderServices();
        }

        private void BuildServicePanels(RectTransform parent)
        {
            foodPanel = CreateRect(parent, "DiningPanel").gameObject;
            leisurePanel = CreateRect(parent, "LeisurePanel").gameObject;
            Stretch((RectTransform)foodPanel.transform);
            Stretch((RectTransform)leisurePanel.transform);
            serviceSummary = CreateText(parent, "ServiceSummary", GameLocalization.Text("dlw.tavern.service_ui.10"), 24f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(serviceSummary.rectTransform, new Vector2(.04f,.645f), new Vector2(.96f,.71f));
            if(isLastLight)
            {
                var diningBody=CreateRect(foodPanel.transform,"OrhanDiningBody");
                Anchor(diningBody,new Vector2(.035f,.14f),new Vector2(.965f,.84f));
                DLWOrhanMealRuntime.BuildDining(diningBody);
            }
            else
            {
                BuildActivityCard((RectTransform)foodPanel.transform,"food",.055f,.49f,"meal");
                BuildActivityCard((RectTransform)foodPanel.transform,"food",.51f,.945f,"luxury_meal");
            }
            for (int i = 0; i < 3; i++)
            {
                float left = .035f + i * (isLastLight ? .316667f : .318f);
                BuildActivityCard((RectTransform)leisurePanel.transform, "recreation", left, left + (isLastLight ? .296667f : .29f),
                    i == 0 ? "star_dice" : i == 1 ? "holo_show" : "music_evening");
            }
            foodPanel.SetActive(false);
            leisurePanel.SetActive(false);
            serviceSummary.gameObject.SetActive(false);
        }

        private void BuildActivityCard(RectTransform parent, string needId, float left, float right, string activityId = null)
        {
            Image panel = CreatePanel(parent, "ActivityCard_" + activityCards.Count, Panel, Cyan);
            Anchor(panel.rectTransform, new Vector2(left,needId == "food" ? (isLastLight ? .135f : .09f) : isLastLight ? .17f : .22f), new Vector2(right,.635f));
            var card = new ActivityCard { needId = needId, activityId = activityId };
            if(isLastLight && needId == "recreation")
                Anchor(panel.rectTransform,new Vector2(left,.13f),new Vector2(right,.79f));
            card.details = CreateText(panel.rectTransform, "ActivityDetails", GameLocalization.Text("dlw.tavern.service_ui.9"), 28f,
                FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
            Anchor(card.details.rectTransform, new Vector2(.055f,.34f), new Vector2(.945f,.95f));
            if (needId == "food")
            {
                Image rationIcon = CreateImage(panel.rectTransform, "RationIcon", Color.white);
                rationIcon.sprite = global::DownloadedResources.Load<Sprite>(activityId == "luxury_meal"
                    ? "DynastyLegacy/dlw_icon_luxury_ration_v1"
                    : "DynastyLegacy/dlw_icon_expedition_ration_v1");
                rationIcon.preserveAspect = true;
                rationIcon.raycastTarget = false;
                rationIcon.enabled = rationIcon.sprite != null;
                Anchor(rationIcon.rectTransform, new Vector2(.065f, .48f), new Vector2(.32f, .92f));
                Anchor(card.details.rectTransform, new Vector2(.35f, .47f), new Vector2(.945f, .96f));
            }
            else
            {
                string iconKey = activityId == "star_dice" ? "dice" : activityId == "holo_show" ? "scan" : "music";
                var icon = DLWPhoneHudStyle.Icon(panel.rectTransform, iconKey, Gold, 72f, 0f);
                Anchor(icon.rectTransform, new Vector2(.38f,.75f), new Vector2(.62f,.96f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Anchor(card.details.rectTransform, new Vector2(.055f,.30f), new Vector2(.945f,.74f));
            }
            card.details.enableAutoSizing = true;
            card.details.fontSizeMin = 22f;
            card.details.fontSizeMax = 32f;
            card.button = CreateButton(panel.rectTransform, "StartActivity", GameLocalization.Text("dlw.tavern.service_ui.9"), () => StartService(card), Green);
            Anchor(card.button.image.rectTransform, new Vector2(.07f,.055f), new Vector2(.93f,.28f));
            card.button.interactable = false;
            if (needId == "food")
            {
                card.solIcon = AddPaymentIcon(card.button, DLWImperialCurrencyService.IconPath, .38f, .46f, .47f);
                card.solIcon.gameObject.SetActive(false);
            }
            if (activityId == "meal")
            {
                card.coupon = CreateButton(panel.rectTransform, "PayWithVoucher", "", () => StartService(card, "meal_coupon"), Green);
                AddPaymentIcon(card.coupon, "DynastyLegacy/dlw_home_ration_coupon", .06f, .19f, .22f);
                card.coupon.gameObject.SetActive(false);
            }
            if (activityId == "luxury_meal")
            {
                card.ad = CreateButton(panel.rectTransform, "RewardedMeal", GameLocalization.Text("dlw.tavern.ad_unavailable"),
                    () => StartCoroutine(StartRewardedMeal()), Green);
                AddPaymentIcon(card.ad, "DynastyLegacy/dlw_icon_rewarded_video_v2", .07f, .23f, .24f);
                card.ad.interactable = false;
            }
            if (needId == "food") LayoutMealPayments(card, false);
            if(isLastLight && needId == "recreation") StyleLastLightLeisureCard(panel.rectTransform,card);
            activityCards.Add(card);
        }

        private void StyleLastLightLeisureCard(RectTransform panel, ActivityCard card)
        {
            Transform oldIcon=panel.Find("PhoneHudIcon");
            if(oldIcon is RectTransform glyph) Anchor(glyph,new Vector2(.36f,.76f),new Vector2(.64f,.95f));
            card.leisureTitle=DLWObjectWindowUi.Label(panel,"LeisureTitle",GameLocalization.Text("dlw.tavern."+card.activityId),32f,
                new Vector2(.05f,.62f),new Vector2(.95f,.76f));
            card.leisureTitle.fontStyle=FontStyles.Bold;
            card.leisureTitle.alignment=TextAlignmentOptions.Center;
            card.leisureTitle.color=new Color(1f,.78f,.43f);
            Anchor(card.details.rectTransform,new Vector2(.07f,.46f),new Vector2(.93f,.62f));
            card.details.fontSizeMin=22f; card.details.fontSizeMax=27f;
            card.leisureGains=DLWObjectWindowUi.Label(panel,"Benefits","—",29f,
                new Vector2(.05f,.29f),new Vector2(.95f,.46f));
            card.leisureGains.alignment=TextAlignmentOptions.Center;
            card.leisureGains.color=new Color(.44f,.90f,.55f);
            card.leisureTime=DLWObjectWindowUi.Label(panel,"Duration","—",25f,
                new Vector2(.08f,.205f),new Vector2(.92f,.29f));
            card.leisureTime.alignment=TextAlignmentOptions.Center;
            Anchor(card.button.image.rectTransform,new Vector2(.06f,.045f),new Vector2(.94f,.19f));
            TMP_Text caption=card.button.GetComponentInChildren<TMP_Text>();
            Anchor(caption.rectTransform,new Vector2(.05f,.08f),new Vector2(.58f,.92f));
            caption.fontSizeMin=23f; caption.fontSizeMax=34f; caption.fontStyle=FontStyles.Bold;
            var price=CreateRect(card.button.transform,"PriceGroup");
            Anchor(price,new Vector2(.59f,.12f),new Vector2(.95f,.88f));
            card.leisurePriceGroup=price.gameObject;
            var layout=price.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment=TextAnchor.MiddleCenter; layout.spacing=6f;
            layout.childControlWidth=layout.childControlHeight=true;
            layout.childForceExpandWidth=layout.childForceExpandHeight=false;
            var coin=CreateImage(price,"CurrencyIcon",Color.white);
            coin.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            coin.preserveAspect=true; coin.raycastTarget=false;
            var coinSize=coin.gameObject.AddComponent<LayoutElement>();
            coinSize.preferredWidth=coinSize.preferredHeight=34f;
            card.leisurePrice=DLWObjectWindowUi.Label(price,"Price","",32f,Vector2.zero,Vector2.one);
            card.leisurePrice.alignment=TextAlignmentOptions.MidlineLeft;
            card.leisurePrice.color=Gold;
            var amount=card.leisurePrice.gameObject.AddComponent<LayoutElement>();
            amount.preferredWidth=50f; amount.preferredHeight=40f;
        }

        private static void LayoutMealPayments(ActivityCard card, bool showCoupon)
        {
            Button alternate = card.ad != null ? card.ad : showCoupon ? card.coupon : null;
            Anchor(card.button.image.rectTransform, new Vector2(.07f,.08f), new Vector2(alternate != null ? .40f : .93f,.28f));
            FitMealPaymentLabel(card.button);
            if (alternate == null) return;
            Anchor(alternate.image.rectTransform, new Vector2(.43f,.08f), new Vector2(.93f,.28f));
            FitMealPaymentLabel(alternate);
        }

        private static void FitMealPaymentLabel(Button button)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 19f;
            label.fontSizeMax = 32f;
        }

        private IEnumerator RefreshServiceLoop()
        {
            while (window != null && window.activeSelf)
            {
                if (ShowingServices && !serviceRequestInFlight)
                {
                    serviceRequestInFlight = true;
                    RenderServices();
                    yield return SendService("state", new ServiceRequest(), response =>
                    {
                        services = response;
                        if (response.success && !string.IsNullOrEmpty(pendingServiceTransaction) &&
                            (response.currentActivity?.transactionId == pendingServiceTransaction ||
                             response.lastCompletedTransactionId == pendingServiceTransaction))
                            pendingServiceTransaction = null;
                        RenderServices();
                    });
                    serviceRequestInFlight = false;
                    RenderServices();
                }
                yield return new WaitForSecondsRealtime(services?.currentActivity != null ? 1f : 3f);
            }
        }

        private void RenderServices()
        {
            if(isLastLight && selectedTab == 1)
            {
                serviceSummary?.gameObject.SetActive(false);
                return;
            }
            if (!ShowingServices || serviceSummary == null) return;
            UpdateMealOverlay();
            bool ok = services != null && services.success;
            bool loading = services == null && serviceRequestInFlight;
            bool busy = ok && services.currentActivity != null && !string.IsNullOrEmpty(services.currentActivity.activityId);
            serviceSummary.text = ok ? GameLocalization.Format("dlw.tavern.summary", services.characterName, services.food,
                services.leisure, services.walletSolars)
                : loading ? GameLocalization.Text("dlw.tavern.service_ui.10") : GameLocalization.Text("dlw.tavern.service_ui.5");
            notice.color = ok ? Gold : Red;
            notice.text = waitingForRationStock ? GameLocalization.Text("dlw.tavern.preparing_meal") : loading ? "" : !ok ? ServiceError(services?.error) : busy
                ? GameLocalization.Format("dlw.tavern.busy", services.currentActivity.remainingSeconds)
                : selectedTab == 1 ? ""
                    : GameLocalization.Text("dlw.tavern.leisure_max");
            if(isLastLight && selectedTab == 2)
            {
                bool leisurePopup = lastLightLeisureOverlay != null && lastLightLeisureOverlay.activeSelf;
                Anchor(serviceSummary.rectTransform,new Vector2(.04f,leisurePopup ? .715f : .805f),new Vector2(.96f,leisurePopup ? .785f : .875f));
                serviceSummary.text=ok ? GameLocalization.Format("dlw.lastlight.leisure.summary",services.characterName,
                    services.leisure,services.social) : serviceSummary.text;
                if(ok && !busy) notice.text="";
            }
            int leisureIndex = 0;
            foreach (var card in activityCards)
            {
                // Öz Okey is an interactive table, not the old paid timed dice service.
                if (isLastLight && card.activityId == "star_dice")
                {
                    card.details.text=GameLocalization.Text("dlw.okey.subtitle");
                    if(card.leisureTitle!=null)card.leisureTitle.text="Öz Okey";
                    if(card.leisurePriceGroup!=null)card.leisurePriceGroup.SetActive(false);
                    if(card.leisureGains!=null)card.leisureGains.text="";
                    if(card.leisureTime!=null)card.leisureTime.text="";
                    SetButtonLabel(card.button,GameLocalization.Text("dlw.okey.play"));
                    card.button.interactable=!busy;
                    continue;
                }
                int wanted = card.needId == "food" ? 0 : leisureIndex++;
                card.activity = null;
                if (ok && services.activities != null)
                {
                    int found = 0;
                    foreach (var activity in services.activities)
                        if (activity != null && (card.activityId != null ? activity.activityId == card.activityId :
                            activity.needId == card.needId && found++ == wanted))
                        { card.activity = activity; break; }
                }
                var a = card.activity;
                if (a == null)
                {
                    if(card.leisurePriceGroup != null)
                    {
                        card.leisurePriceGroup.SetActive(false);
                        card.leisureGains.text="—"; card.leisureTime.text="—";
                    }
                    if (card.coupon != null) card.coupon.gameObject.SetActive(false);
                    if (card.needId == "food") LayoutMealPayments(card, false);
                    if (card.ad != null) card.ad.interactable = false;
                    if (card.solIcon != null) SetPaymentIconVisible(card.button, card.solIcon, false);
                    card.details.text = loading ? GameLocalization.Text("dlw.tavern.service_ui.9") : GameLocalization.Text("dlw.tavern.service_ui.6");
                    SetButtonLabel(card.button, GameLocalization.Text("dlw.tavern.service_ui.7")); card.button.interactable = false; continue;
                }
                int rationCost = a.needId == "food" ? Mathf.Max(1, a.rationCost) : 0;
                long price = a.priceSolars;
                string title = "<b>" + GameLocalization.Text("dlw.tavern." + a.activityId) + "</b>";
                card.details.text = a.needId == "food"
                    ? title + "\n\n" + GameLocalization.Format("dlw.tavern.food_stats_count", a.gain, a.durationSeconds, price, rationCost)
                    : title + "\n" + GameLocalization.Text("dlw.tavern." + a.activityId + "_description") + "\n" +
                        GameLocalization.Format("dlw.tavern.leisure_social", a.gain, a.socialGain, a.durationSeconds);
                if(card.leisureTitle != null)
                {
                    card.details.text=GameLocalization.Text("dlw.tavern."+a.activityId+"_description");
                    card.leisureGains.text=GameLocalization.Format("dlw.lastlight.leisure.benefits",a.gain,a.socialGain);
                    card.leisureTime.text=GameLocalization.Format("dlw.lastlight.leisure.duration",a.durationSeconds);
                    card.leisurePrice.text=price.ToString();
                }
                bool full = a.needId == "food" ? services.food >= 100 :
                    services.leisure >= 100 && (a.socialGain <= 0 || services.social >= 100);
                string blocked = busy ? GameLocalization.Text("dlw.tavern.in_progress") :
                    full ? GameLocalization.Text("dlw.tavern.full") :
                    services.walletSolars < price ? GameLocalization.Text("dlw.tavern.funds") :
                    services.rationStock < rationCost ? GameLocalization.Text("dlw.tavern.no_rations") : null;
                bool showPriceIcon = blocked == null && card.solIcon != null && card.solIcon.sprite != null;
                if (card.solIcon != null) SetPaymentIconVisible(card.button, card.solIcon, showPriceIcon);
                SetButtonLabel(card.button, blocked ?? (showPriceIcon ? price.ToString() :
                    GameLocalization.Format("dlw.tavern.select", price)));
                if(card.leisureTitle != null)
                {
                    SetButtonLabel(card.button,blocked ?? GameLocalization.Text("dlw.lastlight.leisure.choose"));
                    card.leisurePriceGroup.SetActive(blocked == null);
                    var caption=card.button.GetComponentInChildren<TMP_Text>();
                    Anchor(caption.rectTransform,new Vector2(.05f,.08f),new Vector2(blocked == null ? .58f : .95f,.92f));
                }
                card.button.interactable = !waitingForRationStock && !serviceRequestInFlight && !requestInFlight && !busy && !full &&
                    services.walletSolars >= price && services.rationStock >= rationCost;
                if (card.ad != null)
                {
                    bool retry = !string.IsNullOrEmpty(RewardedMealTicket());
                    bool ready = retry || (services.adAvailable && MonetizationService.Ensure().CanShowTavernRewardedAd());
                    card.ad.interactable = ready && !waitingForRationStock && !serviceRequestInFlight && !requestInFlight && !busy && !full &&
                        services.rationStock >= rationCost;
                    SetButtonLabel(card.ad, GameLocalization.Text(retry ? "dlw.tavern.ad_claim" :
                        ready ? "dlw.tavern.ad_watch" : "dlw.tavern.ad_unavailable"));
                }
                if (card.coupon != null)
                {
                    bool show = services.rationCoupons > 0 && Array.Exists(services.activities,
                        activity => activity != null && activity.activityId == "meal_coupon");
                    card.coupon.gameObject.SetActive(show);
                    LayoutMealPayments(card, show);
                    if (show)
                    {
                        SetButtonLabel(card.coupon, GameLocalization.Format("dlw.tavern.coupon_count", services.rationCoupons));
                        card.coupon.interactable = !waitingForRationStock && !serviceRequestInFlight && !requestInFlight && !busy && !full &&
                            services.rationStock >= rationCost;
                    }
                }
            }
        }

        private void UpdateMealOverlay()
        {
            var activity = services?.currentActivity;
            bool luxury = activity?.activityId is "luxury_meal" or "luxury_meal_ad";
            bool meal = luxury || (activity?.activityId is "meal" or "meal_coupon");
            if (!meal)
            {
                if (services?.success == true) HideMealOverlay();
                return;
            }
            if (window == null || !window.activeInHierarchy ||
                activity.characterId != DLWOnlineCharacterRosterService.ActiveCharacterId ||
                (mealOverlay != null && mealOverlay.activeSelf && animatedMealTransaction == activity.transactionId)) return;

            if (mealOverlay == null) BuildMealOverlay();
            HideMealOverlay();
            animatedMealTransaction = activity.transactionId;
            string ration = luxury ? "luxury_meal" : "meal";
            mealRation.text = GameLocalization.Text("dlw.tavern." + ration);
            mealArt.sprite = global::DownloadedResources.Load<Sprite>(luxury
                ? "DynastyLegacy/dlw_icon_luxury_ration_v1"
                : "DynastyLegacy/dlw_icon_expedition_ration_v1");
            mealArt.enabled = mealArt.sprite != null;
            var option = Array.Find(services.activities ?? Array.Empty<ActivityDto>(), item => item?.activityId == ration);
            float duration = Mathf.Max(1f, option?.durationSeconds ?? (luxury ? 20 : 10));
            mealOverlay.transform.SetAsLastSibling();
            mealOverlay.SetActive(true);
            FitMealOverlayToViewport();
            mealEventSystem = EventSystem.current;
            if (mealEventSystem != null)
            {
                mealNavigationWasEnabled = mealEventSystem.sendNavigationEvents;
                mealEventSystem.sendNavigationEvents = false;
                mealEventSystem.SetSelectedGameObject(null);
            }
            var clip = mealAudio.clip;
            float elapsed = Mathf.Clamp(duration - activity.remainingSeconds, 0f, duration);
            if (clip != null && clip.length > 0f)
            {
                AppSettings.I?.RefreshAndApplyAudio();
                mealAudio.loop = duration > clip.length + .1f;
                mealAudio.timeSamples = Mathf.Min(clip.samples - 1,
                    Mathf.FloorToInt((elapsed % clip.length) * clip.frequency));
                mealAudio.Play();
            }
            SceneMusicController.SetTavernMealDucking(this, clip != null);
            mealAnimation = StartCoroutine(AnimateMeal(activity.characterId, activity.remainingSeconds, duration));
        }

        private void BuildMealOverlay()
        {
            var shade = CreateImage(window.transform, "MealOverlay", new Color(.003f, .006f, .012f, 1f));
            mealViewport = window.GetComponentInParent<Canvas>()?.rootCanvas.transform as RectTransform;
            mealOverlay = shade.gameObject;
            DLWGameplayModalGuard.Attach(mealOverlay);
            DLWGameplayModalGuard.HoldFlight(mealOverlay);
            mealOverlay.SetActive(false);
            var mealCanvas = mealOverlay.AddComponent<Canvas>();
            mealCanvas.overrideSorting = true;
            mealCanvas.sortingOrder = short.MaxValue;
            mealOverlay.AddComponent<GraphicRaycaster>();
            shade.raycastTarget = true;
            mealAudio = mealOverlay.AddComponent<AudioSource>();
            mealAudio.playOnAwake = false;
            mealAudio.spatialBlend = 0f;
            mealAudio.volume = .65f;
            mealAudio.clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/tavern-eat-then-drink-10s");

            var panel = shade;
            var heading = CreateText(panel.transform, "MealTitle", GameLocalization.Text("dlw.tavern.eating"), 52f,
                FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            Anchor(heading.rectTransform, new Vector2(.08f, .81f), new Vector2(.92f, .97f));
            mealRation = CreateText(panel.transform, "RationName", "", 35f,
                FontStyles.Normal, TextAlignmentOptions.Center, Color.white);
            Anchor(mealRation.rectTransform, new Vector2(.08f, .70f), new Vector2(.92f, .82f));

            mealArt = CreateImage(panel.transform, "MealArt", Color.white);
            mealArt.preserveAspect = true;
            mealArt.raycastTarget = false;
            Anchor(mealArt.rectTransform, new Vector2(.27f, .28f), new Vector2(.73f, .69f));
            var track = CreateImage(panel.transform, "ProgressTrack", new Color(.035f, .10f, .15f));
            Anchor(track.rectTransform, new Vector2(.27f, .19f), new Vector2(.73f, .215f));
            mealProgress = CreateImage(track.transform, "ProgressFill", Gold);
            mealProgress.raycastTarget = false;
            mealPercent = CreateText(panel.transform, "MealPercent", "", 33f,
                FontStyles.Bold, TextAlignmentOptions.Center, Color.white);
            Anchor(mealPercent.rectTransform, new Vector2(.22f, .05f), new Vector2(.78f, .17f));
        }

        private void FitMealOverlayToViewport()
        {
            var overlay = (RectTransform)mealOverlay.transform;
            var parent = (RectTransform)overlay.parent;
            var viewport = mealViewport != null ? mealViewport : safeArea;
            if (viewport == null) return;
            Vector2 min = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            Vector2 max = parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = min - parent.rect.min;
            overlay.offsetMax = max - parent.rect.max;
        }

        private IEnumerator AnimateMeal(string characterId, float remaining, float duration)
        {
            float startedAt = Time.unscaledTime - Mathf.Clamp(duration - remaining, 0f, duration);
            while (mealOverlay != null && mealOverlay.activeInHierarchy)
            {
                if (DLWOnlineCharacterRosterService.ActiveCharacterId != characterId)
                {
                    ReleaseMealNavigation();
                    SceneMusicController.SetTavernMealDucking(this, false);
                    mealOverlay.SetActive(false);
                    break;
                }
                FitMealOverlayToViewport();
                float elapsed = Mathf.Max(0f, Time.unscaledTime - startedAt);
                float progress = Mathf.Min(.99f, elapsed / duration);
                float bite = Mathf.Sin(Mathf.PI * Mathf.Clamp01(elapsed % 1.65f / .42f));
                mealArt.rectTransform.localScale = Vector3.one * (1f - .13f * progress - .075f * bite);
                mealArt.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 24f) * 3f * bite);
                mealArt.color = Color.Lerp(Color.white, new Color(.60f, .70f, .77f), progress * .45f);
                Anchor(mealProgress.rectTransform, Vector2.zero, new Vector2(progress, 1f));
                mealPercent.text = Mathf.FloorToInt(progress * 100f) + "%";
                yield return null;
            }
            mealAnimation = null;
        }

        private void HideMealOverlay()
        {
            if (mealAnimation != null) StopCoroutine(mealAnimation);
            mealAnimation = null;
            ReleaseMealNavigation();
            if (mealAudio != null) mealAudio.Stop();
            SceneMusicController.SetTavernMealDucking(this, false);
            if (mealOverlay != null) mealOverlay.SetActive(false);
        }

        private void ReleaseMealNavigation()
        {
            if (mealEventSystem != null)
                mealEventSystem.sendNavigationEvents = mealNavigationWasEnabled;
            mealEventSystem = null;
        }

        private string RewardedMealTicket()
        {
            if (services == null) return null;
            return services.characterId == pendingAdCharacter && pendingAdSession == ProfileService.GetCurrentSessionToken() &&
                !string.IsNullOrEmpty(pendingAdTicket) ? pendingAdTicket : services.pendingAdTicket;
        }

        private IEnumerator StartRewardedMeal()
        {
            if (waitingForRationStock || serviceRequestInFlight || requestInFlight || services?.success != true) yield break;
            string character = services.characterId;
            string session = ProfileService.GetCurrentSessionToken();
            bool SamePlayer() => session == ProfileService.GetCurrentSessionToken() &&
                character == DLWOnlineCharacterRosterService.ActiveCharacterId;
            string ticket = RewardedMealTicket();
            serviceRequestInFlight = serviceStartInFlight = true;
            RenderServices();
            ServicesResponse result = null;
            string message = null;
            if (string.IsNullOrEmpty(ticket))
            {
                yield return SendService("ad-prepare", new ServiceRequest { characterId = character }, response => result = response);
                ticket = string.IsNullOrEmpty(result?.pendingAdTicket) ? result?.adTicket : result.pendingAdTicket;
                if (!SamePlayer() || result?.success != true || string.IsNullOrEmpty(ticket))
                    message = "dlw.tavern.ad_unavailable";
                else if (string.IsNullOrEmpty(result.pendingAdTicket))
                {
                    RewardedAdResult? ad = null;
                    MonetizationService.Ensure().ShowTavernRewardedAd(ticket, response => ad = response);
                    yield return new WaitUntil(() => ad.HasValue || !SamePlayer());
                    if (!SamePlayer() || ad?.IsCompleted != true) message = "dlw.tavern.ad_unavailable";
                }
            }
            if (message == null && SamePlayer())
            {
                pendingAdTicket = ticket;
                pendingAdCharacter = character;
                pendingAdSession = session;
                for (int attempt = 0; attempt < 5 && SamePlayer(); attempt++)
                {
                    yield return SendService("start", new ServiceRequest { characterId = character,
                        activityId = "luxury_meal_ad", transactionId = ticket, adTicket = ticket }, response => result = response);
                    if (result?.error != "ad-verification-pending" || attempt == 4) break;
                    yield return new WaitForSecondsRealtime(2f);
                }
                if (result?.success == true && SamePlayer())
                {
                    services = result;
                    pendingAdTicket = null;
                }
                else if (result?.error == "ad-ticket-invalid-or-expired")
                {
                    pendingAdTicket = null;
                    message = "dlw.tavern.ad_unavailable";
                }
                else if (result?.error == "ad-verification-pending") message = "dlw.tavern.ad_pending";
            }
            serviceRequestInFlight = serviceStartInFlight = false;
            RenderServices();
            if (ShowingServices && SamePlayer() && result?.success != true)
            {
                notice.color = Red;
                notice.text = message != null ? GameLocalization.Text(message) : ServiceError(result?.error);
            }
            else if (ShowingServices && SamePlayer() && message != null)
                notice.text = GameLocalization.Text(message);
        }

        private void StartService(ActivityCard card, string paymentActivity = null)
        {
            if (isLastLight && card.activityId == "star_dice")
            {
                window.GetComponentInChildren<DLWLastLightOkeyStation>()?.Begin();
                return;
            }
            if (waitingForRationStock || serviceRequestInFlight || services == null || !services.success || card.activity == null) return;
            StartCoroutine(StartServiceRequest(paymentActivity ?? card.activity.activityId, services.characterId));
        }

        private IEnumerator StartServiceRequest(string activityId, string characterId)
        {
            int operation = ++serviceActionGeneration;
            string token = ProfileService.GetCurrentSessionToken();
            bool IsCurrent() => operation == serviceActionGeneration && window != null && window.activeInHierarchy &&
                token == ProfileService.GetCurrentSessionToken() && characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
            serviceRequestInFlight = true;
            serviceStartInFlight = true;
            RenderServices();
            if (string.IsNullOrEmpty(pendingServiceTransaction) || pendingServiceActivity != activityId || pendingServiceCharacter != characterId)
            {
                pendingServiceTransaction = Guid.NewGuid().ToString("N");
                pendingServiceActivity = activityId;
                pendingServiceCharacter = characterId;
            }
            ServicesResponse result = null;
            try
            {
            var payload = new ServiceRequest { characterId = characterId, activityId = activityId, transactionId = pendingServiceTransaction };
            float deadline = Time.unscaledTime + 125f;
            do
            {
                yield return SendService("start", payload, response => result = response);
                if (!IsCurrent()) yield break;
                if (result?.error != "ration-stock-busy" || Time.unscaledTime >= deadline) break;
                waitingForRationStock = true;
                serviceRequestInFlight = serviceStartInFlight = false;
                RenderServices();
                yield return new WaitForSecondsRealtime(2f);
                while (IsCurrent() && serviceRequestInFlight) yield return null;
                if (!IsCurrent()) yield break;
                serviceRequestInFlight = serviceStartInFlight = true;
            } while (IsCurrent());
            if (result?.success == true)
                {
                    services = result;
                    pendingServiceTransaction = null;
                }
            waitingForRationStock = false;
            serviceRequestInFlight = false;
            serviceStartInFlight = false;
            RenderServices();
            if (result?.success != true && ShowingServices)
            {
                notice.color = Red;
                notice.text = ServiceError(result?.error);
            }
            }
            finally
            {
                if (operation == serviceActionGeneration)
                {
                    waitingForRationStock = false;
                    serviceRequestInFlight = serviceStartInFlight = false;
                }
            }
        }

        private IEnumerator SendService(string action, ServiceRequest payload, Action<ServicesResponse> completed)
        {
            payload.locationId = TavernLocationId;
            payload.token = ProfileService.GetCurrentSessionToken();
            payload.connectionId = DLWOnlineWorldRuntime.CurrentConnectionId;
            string characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            using var request = new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,
                "/dynasty/world/crew-tavern/services/" + action), "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            BackendEndpoints.ApplyClientVersionHeaders(request);
            ProfileService.ApplySessionAuthorization(request, payload.token);
            request.timeout = 8;
            yield return request.SendWebRequest();
            if (payload.token != ProfileService.GetCurrentSessionToken() ||
                characterId != DLWOnlineCharacterRosterService.ActiveCharacterId)
            {
                completed?.Invoke(new ServicesResponse { error = "active-character-required" });
                yield break;
            }
            ServicesResponse response = null;
            try { response = JsonUtility.FromJson<ServicesResponse>(request.downloadHandler.text); }
            catch (ArgumentException) { }
            completed?.Invoke(response ?? new ServicesResponse { error = "tavern-service-unavailable" });
        }

        private string ServiceError(string error)
        {
            switch (error)
            {
                case "need-already-full":
                case "character-need-full": return GameLocalization.Text("dlw.tavern.full");
                case "not-enough-sol": return GameLocalization.Text("dlw.tavern.funds");
                case "ration-coupon-required": return GameLocalization.Text("dlw.tavern.no_coupons");
                case "ration-stock-empty": return GameLocalization.Text("dlw.tavern.no_rations");
                case "character-busy": return GameLocalization.Text("dlw.tavern.character_busy");
                case "character-busy-tavern":
                case "tavern-activity-in-progress": return GameLocalization.Text("dlw.tavern.in_progress");
                case "active-character-required": return GameLocalization.Text("dlw.tavern.character_changed");
                case "tavern-presence-required": return GameLocalization.Text(
                    entry != null && entry.IsDockedFor(capsule) ? "dlw.tavern.arrival_pending" : "dlw.tavern.service_ui.8");
                case "invalid-session": return GameLocalization.Text("dlw.tavern.session_expired");
                case "ration-stock-busy": return GameLocalization.Text("dlw.tavern.stock_busy");
                default: return GameLocalization.Text("dlw.tavern.service_unavailable");
            }
        }

        internal static DLWCrewTavernRuntime CreateTerminal(RectTransform terminal, RectTransform ui,
            RectTransform worldRoot, Func<bool> available, Action closed)
        {
            var runtime = terminal.gameObject.AddComponent<DLWCrewTavernRuntime>();
            runtime.terminalRecruitment = true;
            runtime.terminalAvailable = available;
            runtime.terminalClosed = closed;
            runtime.Configure(terminal, ui, worldRoot);
            return runtime;
        }

        internal void ShowTerminal()
        {
            if (!terminalRecruitment || terminalAvailable == null || !terminalAvailable()) return;
            string session = ProfileService.GetCurrentSessionToken();
            if (terminalSession != session)
            { pendingHireTransaction = pendingRefreshTransaction = pendingHireCaptain = null; current = null; }
            terminalSession = session;
            terminalCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            window.SetActive(true); window.transform.SetAsLastSibling();
            SelectTab(0);
            if (!requestInFlight) StartCoroutine(LoadState());
        }

        internal void HideTerminal(bool returnToHangar = false)
        {
            if (!terminalRecruitment) return;
            StopAllCoroutines(); requestInFlight = false;
            if (window != null) window.SetActive(false);
            if (returnToHangar) terminalClosed?.Invoke();
        }

        internal void Configure(RectTransform tavernRoot, RectTransform safeAreaRoot, RectTransform worldRoot, bool lastLight = false)
        {
            isLastLight = lastLight;
            tavern = tavernRoot;
            safeArea = safeAreaRoot;
            world = worldRoot;
            capsule = world != null ? world.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            zoom = world != null ? world.GetComponent<DLWOrbitalZoomController>() : null;
            transit = world != null ? world.GetComponent<DLWOrbitalTransitSystem>() : null;
            if (safeArea != null)
            {
                Button[] buttons = safeArea.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < buttons.Length; i++)
                    if (buttons[i].name == "OpenImperialMap") { mapButton = buttons[i]; break; }
            }
            if (!terminalRecruitment)
            {
                DLWStationEntryRuntime.Get(tavern).OmnidirectionalEntrance = true;
                BuildProximityButton();
            }
            BuildWindow();
        }

        private void Update()
        {
            if (isLastLight)
            {
                RefreshLastLightContactCount();
                bool home = DLWBoboTavernLogisticsRuntime.IsHome;
                if(lastLightBoboCard != null) lastLightBoboCard.gameObject.SetActive(home);
                RefreshLastLightLobbyRoster();
                if(window != null && window.activeSelf && selectedTab == 3 &&
                    activeLastLightContact == LastLightContact.Bobo && !home &&
                    (lastLightContacts == null || !lastLightContacts.activeSelf))
                { ShowLastLightMenu(); activeLastLightContact=LastLightContact.Illar; }
            }
            if (isLastLight && window != null && window.activeSelf && selectedTab == 3 &&
                (lastLightContacts == null || !lastLightContacts.activeSelf) && activeLastLightContact == LastLightContact.Fox &&
                !DLWShadowFoxVisitRuntime.IsAtStation(DLWMissingChildQuest.OldSignBuyerStation))
            {
                ShowLastLightMenu();
                if (notice != null) notice.text = string.Empty;
                activeLastLightContact = LastLightContact.Illar;
            }
            if (isLastLight && lastLightContacts != null && lastLightContacts.activeInHierarchy)
                RefreshLastLightFoxPresence();
            if (terminalRecruitment)
            {
                if (window != null && window.activeSelf && (terminalAvailable == null || !terminalAvailable() ||
                    terminalSession != ProfileService.GetCurrentSessionToken() ||
                    terminalCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId)) HideTerminal();
                return;
            }
            ResolveRuntimeReferences();
            if (tavern == null || capsule == null || proximityButton == null || window == null)
                return;
            RectTransform player = capsule.transform as RectTransform;
            bool nearby = player != null &&
                (player.anchoredPosition - (Vector2)world.InverseTransformPoint(tavern.position)).sqrMagnitude <= InteractionDistance * InteractionDistance;
            bool minimizedInside = entry != null && entry.Docked && restoreWindow != null && restoreWindow.gameObject.activeSelf;
            bool show = minimizedInside || (nearby && capsule.enabled && !capsule.IsMovementLocked && !window.activeSelf && (entry == null || !entry.Busy));
            proximityButton.GetComponent<Button>().interactable = !minimizedInside;
            if (proximityButton.activeSelf != show) proximityButton.SetActive(show);
        }

        private void OnDisable()
        {
            ++serviceActionGeneration;
            waitingForRationStock = false;
            serviceRequestInFlight = serviceStartInFlight = false;
            if (terminalRecruitment) { HideTerminal(); return; }
            entry?.Cancel();
            SceneMusicController.SetTavernMusic(this, false);
        }

        private void OnEnable()
        {
            if (terminalRecruitment) return;
            if (window != null && window.activeInHierarchy)
                SceneMusicController.SetTavernMusic(this, true);
        }

        private void OnDestroy()
        {
            HideMealOverlay();
            if (terminalRecruitment)
            { if (window != null) Destroy(window); if (restoreWindow != null) Destroy(restoreWindow.gameObject); return; }
            SceneMusicController.SetTavernMusic(this, false);
            RestoreControls();
        }

        private void BuildProximityButton()
        {
            Button button = CreateButton(safeArea, "OpenCrewTavern", "ТАВЕРНА", OpenWindow, Gold);
            RectTransform rect = button.image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 120f);
            rect.sizeDelta = new Vector2(390f, 72f);
            proximityButton = button.gameObject;
            DLWObjectActionRuntime.Bind(proximityButton, button, safeArea, tavern,
                isLastLight ? LastLightTitle : GameLocalization.Text("dlw.sector12.tavern.title"),
                isLastLight ? LastLightLore :
                GameLocalization.Text("dlw.sector12.tavern.lore"));
            if (isLastLight)
                DLWObjectActionRuntime.BindQuests(proximityButton, null, () => DLWMissingChildQuest.OldSignStage == 1 || DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1","illar-vek"),
                    null, () => DockAtTavern(openOldSign: !DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1","illar-vek")));
            DLWObjectActionRuntime.SetInformationCards(proximityButton,
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.tavern.hiring.title"), IconKey = "users",
                    Description = GameLocalization.Text("dlw.sector12.tavern.hiring") },
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.sector12.tavern.food.title"), IconKey = "food",
                    Description = GameLocalization.Text("dlw.sector12.tavern.food") },
                new DLWObjectActionRuntime.InformationCard { Title = GameLocalization.Text("dlw.tavern.service_ui.1"), IconKey = "mood-happy",
                    Description = GameLocalization.Text("dlw.sector12.tavern.leisure") });
            proximityButton.SetActive(false);
        }

        private void ResolveRuntimeReferences()
        {
            if (world == null) return;
            if (capsule == null)
                capsule = world.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (zoom == null)
                zoom = world.GetComponent<DLWOrbitalZoomController>();
            if (transit == null)
                transit = world.GetComponent<DLWOrbitalTransitSystem>();
            if (mapButton != null || safeArea == null) return;
            Button[] buttons = safeArea.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].name == "OpenImperialMap") { mapButton = buttons[i]; break; }
        }

        private void BuildWindow()
        {
            Image background = CreatePanel(safeArea, "CrewTavernWindow", Ink, Gold);
            Vector2 inset = isLastLight ? new Vector2(24f, 20f) : new Vector2(28f, 24f);
            Stretch(background.rectTransform, inset, -inset);
            window = background.gameObject;
            if (isLastLight) window.AddComponent<DLWSlumsFullscreenFrame>();
            if (isLastLight)
            {
                window.AddComponent<DLWSlumsCopperWindowStyle>();
                DLWPhoneHudStyle.GlassPanel(background, 34f);
            }
            DLWGameplayModalGuard.Attach(window);
            if (terminalRecruitment)
            {
                var modalCanvas = window.AddComponent<Canvas>();
                modalCanvas.overrideSorting = true; modalCanvas.sortingOrder = 1210;
                window.AddComponent<GraphicRaycaster>();
            }
            if (!isLastLight)
            {
                if (!terminalRecruitment) BuildTabBackdrop(background.rectTransform, 0, "dlw_tavern_crew_window_v1");
                BuildTabBackdrop(background.rectTransform, 1, "dlw_tavern_dining_window_v3");
                BuildTabBackdrop(background.rectTransform, 2, "dlw_tavern_leisure_window_v1");
                BuildTabBackdrop(background.rectTransform, 3, "dlw_tavern_conversation_window_v1");
            }

            TMP_Text title = CreateText(background.rectTransform, "Title", terminalRecruitment ? "ЛАНТЕР · НАЙМ КАПИТАНОВ" : isLastLight ? LastLightTitle : GameLocalization.Text("dlw.sector12.tavern.title"), 32f,
                FontStyles.Bold, TextAlignmentOptions.Left, Ivory);
            Anchor(title.rectTransform, new Vector2(0.035f, 0.89f), new Vector2(0.62f, 0.965f));
            if (isLastLight)
            {
                DLWObjectWindowUi.CenterStationTitle(background.rectTransform);
                title.rectTransform.anchorMin = new Vector2(.20f,.89f);
                title.rectTransform.anchorMax = new Vector2(.80f,.985f);
                title.enableAutoSizing = true;
            }
            string[] tabTitles = { terminalRecruitment ? "КАПИТАНЫ" : "СПЕЦИАЛИСТЫ", GameLocalization.Text("dlw.tavern.service_ui.0"), GameLocalization.Text("dlw.tavern.service_ui.1"),
                GameLocalization.Text(isLastLight ? "dlw.slums.ui.contact" : "dlw.tavern.service_ui.2") };
            for (int i = 0; i < serviceTabs.Length; i++)
            {
                int index = i;
                serviceTabs[i] = CreateButton(background.rectTransform, "TavernTab_" + i, tabTitles[i], () => SelectTab(index), Gold);
                // Last Light lists the contact first; service indices also select the content and backdrop.
                int slot = isLastLight && i > 0 ? i % 3 : i;
                float left = .035f + slot * (isLastLight ? .316667f : .237f);
                Anchor(serviceTabs[i].image.rectTransform, new Vector2(left,.795f),
                    new Vector2(left + (isLastLight ? .296667f : .219f),.88f));
                TMP_Text tabLabel = serviceTabs[i].GetComponentInChildren<TMP_Text>();
                tabLabel.enableAutoSizing = true;
                tabLabel.fontSizeMin = isLastLight ? 22f : 13f;
                tabLabel.fontSizeMax = isLastLight ? 38f : 18f;
                if (terminalRecruitment) serviceTabs[i].gameObject.SetActive(i == 0);
                else if (isLastLight) serviceTabs[i].gameObject.SetActive(false);
            }
            crewPanel = CreateRect(background.rectTransform, "CrewPanel").gameObject;
            Stretch((RectTransform)crewPanel.transform);
            Button close = CreateButton(background.rectTransform, "CloseTavern", "Закрыть ×", CloseWindow, Red);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.9f,.895f), new Vector2(.965f,.98f), Red);
            Button minimize = CreateButton(background.rectTransform, "MinimizeTavern", "Свернуть", MinimizeWindow, Cyan);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(minimize, "minimize", new Vector2(.823f,.895f), new Vector2(.888f,.98f), Cyan);
            if (isLastLight)
            {
                DLWObjectWindowUi.PositionHeaderAction(close, 20f);
                DLWObjectWindowUi.PositionHeaderAction(minimize, 122f);
                lastLightBack = CreateButton(background.rectTransform, "LastLightBack", "", BackFromLastLightSection, Cyan);
                DLWCharacterSwitcherRuntime.CharacterActionIcon(lastLightBack, "back", new Vector2(.74f,.895f), new Vector2(.805f,.98f), Cyan);
                DLWObjectWindowUi.PositionHeaderAction(lastLightBack, 224f);
                foreach (var action in new[] { close, minimize, lastLightBack })
                {
                    ((RectTransform)action.transform.parent).sizeDelta = new Vector2(88f,88f);
                    DLWObjectWindowUi.ApplyStationHeaderStyle(action);
                    DLWRadaMobileDialogue.StyleButton(action, header: true);
                }
                lastLightBack.gameObject.SetActive(false);
            }
            if (terminalRecruitment) minimize.gameObject.SetActive(false);
            restoreWindow = CreateButton(safeArea, "RestoreTavern", "В ТАВЕРНЕ · РАЗВЕРНУТЬ", RestoreWindow, Cyan);
            Anchor(restoreWindow.image.rectTransform, new Vector2(.34f,.025f), new Vector2(.66f,.12f));
            restoreWindow.gameObject.SetActive(false);
            if (isLastLight)
            {
                restoreWindow.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.Text("dlw.slums.station.return");
                var restoreRect = restoreWindow.image.rectTransform;
                restoreRect.anchorMin = restoreRect.anchorMax = new Vector2(.5f,0f);
                restoreRect.pivot = new Vector2(.5f,0f);
                restoreRect.anchoredPosition = new Vector2(0f,28f);
                DLWSlumsInteriorPresentation.Plaque(restoreWindow);
                DLWStationEntranceTitle.Attach(background.rectTransform);
            }
            if (!terminalRecruitment && !isLastLight)
            {
                restoreWindow.transform.SetParent(proximityButton.transform, false);
                DLWObjectActionRuntime.BindAdditional(proximityButton, restoreWindow, "expand", GameLocalization.Text("dlw.sector12.tavern.restore"),
                    () => entry != null && entry.Docked && restoreWindow != null && restoreWindow.gameObject.activeSelf);
            }
            refreshCandidates = CreateButton(background.rectTransform, "RefreshCandidates", "Обновить кандидатов", RefreshCandidates, Cyan);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(refreshCandidates, "refresh",
                terminalRecruitment ? new Vector2(.815f,.895f) : new Vector2(.9f,.065f),
                terminalRecruitment ? new Vector2(.88f,.98f) : new Vector2(.965f,.15f), Cyan);
            if (isLastLight) refreshCandidates.gameObject.SetActive(false);

            for (int i = 0; i < 2; i++)
            {
                float left = 0.035f + i * 0.478f;
                Image cardPanel = CreatePanel(crewPanel.transform, "CaptainCard_" + i, Panel, Cyan);
                Anchor(cardPanel.rectTransform, new Vector2(left, 0.19f), new Vector2(left + 0.452f, 0.765f));
                var view = new CaptainCard();
                RectTransform portraitArea = CreateRect(cardPanel.transform, "PortraitArea");
                Anchor(portraitArea, new Vector2(.04f,.61f), new Vector2(.34f,.96f));
                RectTransform square = CreateRect(portraitArea, "Avatar");
                Stretch(square);
                var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
                aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent; aspect.aspectRatio = 1f;
                RectTransform picture = CreateRect(square, "PictureWindow");
                Anchor(picture, new Vector2(.15f,.15f), new Vector2(.85f,.85f));
                picture.gameObject.AddComponent<RectMask2D>();
                view.Background = CreateImage(picture, "Background", Color.white);
                view.Portrait = CreateImage(picture, "Portrait", Color.white);
                view.Frame = CreateImage(square, "Frame", Color.white);
                foreach (Image layer in new[] { view.Background, view.Portrait, view.Frame })
                { Stretch(layer.rectTransform); layer.raycastTarget = false; layer.preserveAspect = true; layer.enabled = false; }
                view.Heading = CreateText(cardPanel.transform, "CaptainHeading", GameLocalization.Text("dlw.tavern.service_ui.9"), 30f,
                    FontStyles.Bold, TextAlignmentOptions.MidlineLeft, Gold);
                Anchor(view.Heading.rectTransform, new Vector2(.37f,.62f), new Vector2(.95f,.96f));
                view.Heading.enableAutoSizing = true; view.Heading.fontSizeMin = 26f; view.Heading.fontSizeMax = 32f;
                RectTransform viewport = CreateRect(cardPanel.transform, "BiographyViewport");
                Anchor(viewport, new Vector2(.06f,.29f), new Vector2(.94f,.58f));
                viewport.gameObject.AddComponent<RectMask2D>();
                viewport.gameObject.AddComponent<Image>().color = Color.clear;
                RectTransform details = CreateRect(viewport, "CandidateDetails");
                details.anchorMin = new Vector2(0,1); details.anchorMax = Vector2.one;
                details.pivot = new Vector2(.5f,1); details.anchoredPosition = Vector2.zero;
                details.sizeDelta = Vector2.zero;
                var layout = details.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.childControlWidth = true; layout.childControlHeight = true;
                layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
                layout.spacing = 8f; layout.padding = new RectOffset(2, 2, 2, 6);
                details.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                view.Details = details;
                TMP_Text text = CreateText(details, "CaptainBiography", "", 28f,
                    FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
                text.fontSize = 28f; text.enableAutoSizing = false; text.overflowMode = TextOverflowModes.Overflow;
                text.rectTransform.anchorMin = new Vector2(0,1); text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.pivot = new Vector2(.5f,1); text.rectTransform.anchoredPosition = Vector2.zero;
                text.rectTransform.sizeDelta = Vector2.zero;
                view.Scroll = viewport.gameObject.AddComponent<ScrollRect>();
                view.Scroll.viewport = viewport; view.Scroll.content = details;
                view.Scroll.horizontal = false; view.Scroll.movementType = ScrollRect.MovementType.Clamped;
                view.Price = CreateText(cardPanel.transform, "Salary", "", 26f, FontStyles.Normal, TextAlignmentOptions.Center, Cyan);
                view.Price.fontSize = 26f;
                Anchor(view.Price.rectTransform, new Vector2(.04f,.205f), new Vector2(.96f,.285f));
                int cardIndex = i;
                Button hire = CreateButton(cardPanel.rectTransform, "HireCaptain", "НАНЯТЬ · 0 SOL",
                    () => SelectCaptain(cardIndex), Green);
                Anchor(hire.image.rectTransform, new Vector2(0.07f, 0.035f), new Vector2(0.93f, 0.185f));
                hire.interactable = false;
                view.Text = text; view.Hire = hire; cards.Add(view);
            }

            BuildServicePanels(background.rectTransform);
            BuildConversationPanel(background.rectTransform);
            if (!terminalRecruitment)
            {
                symbiGridPanel = CreateRect(background.rectTransform, "SymbiGridPanel");
                Anchor(symbiGridPanel, new Vector2(.035f, .18f), new Vector2(.965f, .705f));
                symbiGridVenue = DLWGameVenueRuntime.BindSymbiGridTab(safeArea, tavern, symbiGridPanel);
                symbiGridPanel.gameObject.SetActive(false);
                BuildKitchenPanel(background.rectTransform);
                serviceSubtab = CreateButton(background.rectTransform, "TavernServiceSubtab", "",
                    () => SelectServiceSubtab(false), Cyan);
                alternateSubtab = CreateButton(background.rectTransform, "TavernAlternateSubtab", "",
                    () => SelectServiceSubtab(true), Cyan);
                Anchor(serviceSubtab.image.rectTransform, new Vector2(.25f,.718f), new Vector2(.493f,.783f));
                Anchor(alternateSubtab.image.rectTransform, new Vector2(.507f,.718f), new Vector2(.75f,.783f));
                if (isLastLight)
                {
                    foreach (Button tab in new[] { serviceSubtab, alternateSubtab })
                    {
                        var label = tab.GetComponentInChildren<TMP_Text>();
                        label.enableAutoSizing = true;
                        label.fontSizeMin = 22f;
                        label.fontSizeMax = 34f;
                        label.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }
            }
            if (isLastLight) BuildLastLightMenu(background.rectTransform);
            notice = CreateText(background.rectTransform, "Notice", "", 16f, FontStyles.Bold,
                TextAlignmentOptions.Center, Gold);
            Anchor(notice.rectTransform, new Vector2(.115f, .07f), new Vector2(.885f, .15f));
            // Keep the header controls above every tab's content and raycast surface.
            minimize.transform.parent.SetAsLastSibling();
            close.transform.parent.SetAsLastSibling();
            window.SetActive(false);
        }

        private void BuildLastLightMenu(RectTransform parent)
        {
            lastLightMenuPanel = CreateRect(parent, "LastLightStationMenu").gameObject;
            Anchor((RectTransform)lastLightMenuPanel.transform, new Vector2(.035f,.075f), new Vector2(.965f,.84f));
            var entryArt = DLWLastLightEntryArt.Build((RectTransform)lastLightMenuPanel.transform);
            if (entryArt != null)
            {
                Anchor((RectTransform)lastLightMenuPanel.transform, Vector2.zero, Vector2.one);
                Button Link(string key, string title, Action open, Vector2 spot, Vector2 min, Vector2 max)
                {
                    return DLWLastLightEntryArt.Interaction(entryArt, key, title,
                        () => DLWRoomBlinkTransition.Play(safeArea, open), spot, min, max,
                        key == "Reception" ? () => DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1","illar-vek") ||
                            DLWMissingChildQuest.OldSignStage == 1 : null);
                }
                Link("Dining", GameLocalization.Text("dlw.tavern.service_ui.0"), ShowLastLightDining,
                    new Vector2(.50f,.48f),new Vector2(.445f,.345f),new Vector2(.555f,.64f));
                Link("Kitchen", GameLocalization.Text("dlw.lastlight.rooms.kitchen"), () => ShowLastLightRoomsCore(true),
                    new Vector2(.104f,.46f),new Vector2(.075f,.315f),new Vector2(.130f,.61f));
                Link("Storage", GameLocalization.Text("dlw.lastlight.rooms.storage"), () => ShowLastLightRoomsCore(false),
                    new Vector2(.939f,.46f),new Vector2(.903f,.295f),new Vector2(.975f,.62f));
                Link("Games", GameLocalization.Text("dlw.tavern.service_ui.1"), () => ShowLastLightLeisureCore(ShowLastLightMenu),
                    new Vector2(.720f,.48f),new Vector2(.675f,.345f),new Vector2(.765f,.61f));
                var reception = Link("Reception", GameLocalization.Text("dlw.slums.ui.contact"), ShowLastLightContacts,
                    new Vector2(.258f,.37f),new Vector2(.190f,.31f),new Vector2(.325f,.51f));
                BindLastLightReceptionRoster(reception);
            }
            else
            {
                AddCard("Contact", GameLocalization.Text("dlw.slums.ui.contact"),
                    GameLocalization.Text("dlw.slums.station.contact_description"), "users", .81f, ShowLastLightContacts);
                AddCard("Services", GameLocalization.Text("dlw.lastlight.services"),
                    GameLocalization.Text("dlw.lastlight.services_description"), "services", .615f, ShowLastLightServices);
                AddCard("Shop", GameLocalization.Text("dlw.lastlight.shop.title"),
                    GameLocalization.Text("dlw.lastlight.shop.description"), "shop", .42f, ShowLastLightShop);
                AddCard("WorkProfessions", GameLocalization.Text("dlw.slums.station.work_professions"),
                    GameLocalization.Text("dlw.lastlight.work_description"), "work-available", .225f, ShowLastLightWork);
                AddCard("Rooms", GameLocalization.Text("dlw.lastlight.rooms.title"),
                    GameLocalization.Text("dlw.lastlight.rooms.description"), "rooms", .03f, ShowLastLightRooms);
            }

            var contacts = CreateRect(parent, "LastLightContacts");
            Stretch(contacts);
            lastLightContacts = contacts.gameObject;
            var categories = CreateRect(contacts,"ContactCategories");
            Stretch(categories);
            lastLightContactCategories = categories.gameObject;
            lastLightStaffTab = DLWObjectWindowUi.StationMenuCard(categories,"Staff",GameLocalization.Text("dlw.lastlight.contacts.staff"),
                null,"tavern-staff",()=>SelectLastLightContactsTab(false),.53f,.79f);
            lastLightVisitorTab = DLWObjectWindowUi.StationMenuCard(categories,"Visitors",GameLocalization.Text("dlw.lastlight.contacts.visitors"),
                null,"tavern-visitors",()=>SelectLastLightContactsTab(true),.20f,.46f);
            var staff = CreateRect(contacts,"StaffList");
            var visitors = CreateRect(contacts,"VisitorsList");
            Anchor(staff,new Vector2(.035f,.09f),new Vector2(.965f,.85f));
            Anchor(visitors,new Vector2(.035f,.09f),new Vector2(.965f,.85f));
            lastLightStaffList = staff.gameObject;
            lastLightVisitorList = visitors.gameObject;
            var illarCard=DLWObjectWindowUi.StationMenuCard(staff, "Illar", GameLocalization.Text("dlw.lastlight.name"),
                GameLocalization.Text("dlw.lastlight.role"), "users", () => OpenLastLightContact(LastLightContact.Illar), .69f,.98f);
            DLWObjectActionRuntime.BindQuestTab(illarCard,()=>false,
                ()=>DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1","illar-vek"),rightAligned:true);
            DLWObjectWindowUi.StationMenuCard(staff, "Orhan", GameLocalization.Text("dlw.lastlight.orhan.name"),
                GameLocalization.Text("dlw.lastlight.orhan.role"), "food", () => OpenLastLightContact(LastLightContact.Orhan), .355f,.645f);
            lastLightBoboCard = DLWObjectWindowUi.StationMenuCard(staff, "Bobo", GameLocalization.Text("dlw.lastlight.bobo.name"),
                GameLocalization.Text("dlw.lastlight.bobo.role"), "package", () => OpenLastLightContact(LastLightContact.Bobo), .02f,.31f);
            lastLightFoxCard = DLWObjectWindowUi.StationMenuCard(visitors, "Fox", GameLocalization.Text("dlw.lastlight.fox.name"),
                GameLocalization.Text("dlw.lastlight.fox.role"), "users", () => OpenLastLightContact(LastLightContact.Fox), .69f,.98f);
            lastLightFoxVisitStatus = DLWObjectWindowUi.Label(visitors, "FoxVisitStatus", "", 32f,
                new Vector2(.08f,.28f), new Vector2(.92f,.62f));
            lastLightFoxVisitStatus.alignment = TextAlignmentOptions.Center;
            lastLightFoxVisitStatus.enableAutoSizing = true;
            lastLightFoxVisitStatus.fontSizeMin = 26f;
            lastLightFoxVisitStatus.fontSizeMax = 34f;
            lastLightContacts.SetActive(false);

            void AddCard(string name, string heading, string description, string iconKey, float bottom,
                UnityEngine.Events.UnityAction open)
            {
                Button card = CreateButton(lastLightMenuPanel.transform, "LastLight" + name + "Card", heading, open, Cyan);
                RectTransform surface = card.image.rectTransform;
                Anchor(surface, new Vector2(.04f,bottom), new Vector2(.96f,bottom + .16f));
                DLWPhoneHudStyle.StationButton(card);
                TMP_Text caption = card.GetComponentInChildren<TMP_Text>();
                Anchor(caption.rectTransform, new Vector2(.18f,.48f), new Vector2(.84f,.88f));
                caption.margin = Vector4.zero;
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                caption.enableAutoSizing = true;
                caption.fontSizeMin = 25f;
                caption.fontSizeMax = 46f;
                caption.fontStyle = FontStyles.Bold;
                TMP_Text detail = CreateText(surface, "Description", description, 26f, FontStyles.Normal,
                    TextAlignmentOptions.MidlineLeft, new Color(.71f,.82f,.89f));
                if (name == "Contact")
                {
                    lastLightContactsSummary = detail;
                    lastLightShownVisitorCount = int.MinValue;
                }
                Anchor(detail.rectTransform, new Vector2(.18f,.10f), new Vector2(.84f,.48f));
                detail.enableAutoSizing = true;
                detail.fontSizeMin = 18f;
                detail.fontSizeMax = 30f;
                detail.textWrappingMode = TextWrappingModes.Normal;
                Image icon = DLWPhoneHudStyle.Icon(surface, iconKey, new Color(.48f,.85f,.97f), 88f, 0f);
                Sprite menuArt = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_tavern_menu_" + name.ToLowerInvariant() + "_v1");
                if (menuArt != null) { icon.sprite = menuArt; icon.color = Color.white; }
                Anchor(icon.rectTransform, new Vector2(.025f,.09f), new Vector2(.165f,.91f));
                icon.raycastTarget = false;
            }
        }

        private void ShowLastLightMenu()
        {
            if (!isLastLight || lastLightMenuPanel == null) return;
            foreach (var page in lastLightSectionPages)
                if (page != null) { page.SetActive(false); Destroy(page); }
            lastLightSectionPages.Clear();
            lastLightLeisureOverlay = null;
            if (leisurePanel != null) Stretch((RectTransform)leisurePanel.transform);
            lastLightWorkWindow = null;
            lastLightSectionBack = null;
            SetLastLightSectionTitle(LastLightTitle);
            if (lastLightWorkWindow != null)
            {
                lastLightWorkWindow.gameObject.SetActive(false);
                Destroy(lastLightWorkWindow.gameObject);
                lastLightWorkWindow = null;
            }
            selectedTab = -1;
            alternateSelected = false;
            lastLightContacts?.SetActive(false);
            crewPanel?.SetActive(false);
            conversationPanel?.SetActive(false);
            foodPanel?.SetActive(false);
            leisurePanel?.SetActive(false);
            kitchenPanel?.gameObject.SetActive(false);
            symbiGridPanel?.gameObject.SetActive(false);
            serviceSummary?.gameObject.SetActive(false);
            serviceSubtab?.gameObject.SetActive(false);
            alternateSubtab?.gameObject.SetActive(false);
            SetTavernBackdrop(-1);
            notice.text = string.Empty;
            lastLightMenuPanel.SetActive(true);
            if (lastLightBack != null) lastLightBack.gameObject.SetActive(false);
            lastLightMenuPanel.transform.SetAsLastSibling();
            if (lastLightBack != null) lastLightBack.transform.SetAsLastSibling();
            foreach (var control in window.GetComponentsInChildren<Button>(true))
            {
                if (control.name != "CloseTavern" && control.name != "MinimizeTavern" && control.name != "LastLightBack") continue;
                Transform header = control.transform;
                while (header.parent != null && header.parent != window.transform) header = header.parent;
                header.SetAsLastSibling();
            }
            window.transform.Find("Title")?.SetAsLastSibling();
        }

        private void ShowLastLightWork()
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            var owner = (RectTransform)window.transform;
            lastLightWorkWindow = Section("LastLightWorkProfessions",
                GameLocalization.Text("dlw.slums.station.work_professions"),ShowLastLightMenu);
            var menu = lastLightWorkWindow;
            DLWObjectWindowUi.StationMenuCard(menu,"Work",GameLocalization.Text("dlw.slums.ui.work"),
                null,"work-available",()=>
                {
                    menu.gameObject.SetActive(false);
                    var page = Section("LastLightJobs",GameLocalization.Text("dlw.slums.ui.work"),ShowLastLightWork);
                    var body = CreateRect(page,"JobsBody");
                    Anchor(body,new Vector2(.08f,.20f),new Vector2(.92f,.78f));
                    var text = DLWObjectWindowUi.ScrollText(body,"JobsStatus",34f);
                    text.text = GameLocalization.Text("dlw.lastlight.work_empty");
                },.53f,.79f);
            DLWObjectWindowUi.StationMenuCard(menu,"Professions",GameLocalization.Text("dlw.professions.title"),
                null,"professions",()=>
                {
                    menu.gameObject.SetActive(false);
                    var page = Section("LastLightProfessions",GameLocalization.Text("dlw.professions.title"),ShowLastLightWork);
                    var body = CreateRect(page,"ProfessionsBody");
                    Anchor(body,new Vector2(.025f,.035f),new Vector2(.975f,.86f));
                    DLWProfessionsPanel.Create(body,embedded:true).Show();
                },.20f,.46f);

            RectTransform Section(string name,string title,Action back)
            {
                RectTransform page = CreateRect(owner,name);
                Anchor(page,new Vector2(.035f,.075f),new Vector2(.965f,.84f));
                lastLightSectionPages.Add(page.gameObject);
                SetLastLightSectionTitle(title);
                lastLightSectionBack = back;
                lastLightBack.gameObject.SetActive(true);
                lastLightBack.transform.parent.SetAsLastSibling();
                return page;
            }
        }

        private void SetLastLightSectionTitle(string title)
        {
            if (window != null && window.transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)
                heading.text = title;
        }

        private void ShowLastLightRooms() => ShowLastLightRoomsCore(null);

        private void ShowLastLightRoomsCore(bool? directRoom)
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            var page = CreateRect(window.transform,"LastLightRooms");
            Anchor(page,new Vector2(.035f,.075f),new Vector2(.965f,.84f));
            lastLightSectionPages.Add(page.gameObject);
            SetLastLightSectionTitle(GameLocalization.Text("dlw.lastlight.rooms.title"));
            lastLightSectionBack = ShowLastLightMenu;
            lastLightBack.gameObject.SetActive(true);
            DLWObjectWindowUi.StationMenuCard(page,"Storage",GameLocalization.Text("dlw.lastlight.rooms.storage"),
                GameLocalization.Text("dlw.lastlight.rooms.storage_description"),"warehouse",()=>OpenRoom(false),.53f,.79f);
            DLWObjectWindowUi.StationMenuCard(page,"Kitchen",GameLocalization.Text("dlw.lastlight.rooms.kitchen"),
                GameLocalization.Text("dlw.lastlight.rooms.kitchen_description"),"kitchen",()=>OpenRoom(true),.20f,.46f);

            if (directRoom.HasValue) OpenRoom(directRoom.Value);

            void OpenRoom(bool kitchen)
            {
                page.gameObject.SetActive(false);
                var room = CreateRect(window.transform,kitchen ? "LastLightKitchenRoom" : "LastLightStorageRoom");
                Anchor(room,new Vector2(.035f,.075f),new Vector2(.965f,.84f));
                lastLightSectionPages.Add(room.gameObject);
                SetLastLightSectionTitle(GameLocalization.Text(kitchen ? "dlw.lastlight.rooms.kitchen" : "dlw.lastlight.rooms.storage"));
                if (directRoom.HasValue) lastLightSectionBack = ShowLastLightMenu;
                else lastLightSectionBack = ShowLastLightRooms;
                var text = DLWObjectWindowUi.Label(room,"Description",GameLocalization.Text(kitchen
                    ? "dlw.lastlight.rooms.kitchen_description" : "dlw.lastlight.rooms.storage_description"),36f,
                    new Vector2(.10f,.46f),new Vector2(.90f,.75f));
                text.alignment = TextAlignmentOptions.Center;
                if (!kitchen)
                {
                    // Keep the established live warehouse data above the new environment instead of
                    // substituting a decorative screen for the server-fed stock and delivery status.
                    Anchor(room, Vector2.zero, Vector2.one);
                    room.offsetMin = new Vector2(4f, 4f);
                    room.offsetMax = new Vector2(-4f, -4f);
                    room.SetAsLastSibling(); // Full-window art sits over the copper glass, below header controls.
                    var clipSurface = room.gameObject.AddComponent<Image>();
                    clipSurface.color = Color.white;
                    clipSurface.raycastTarget = false;
                    DLWPhoneHudStyle.Round(clipSurface, 30f, Color.clear);
                    clipSurface.GetComponent<Outline>().enabled = false;
                    room.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                    var artwork = new GameObject("FoodStoreInterior", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    artwork.transform.SetParent(room, false);
                    Anchor(artwork.rectTransform, Vector2.zero, Vector2.one);
                    artwork.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_lastlight_food_store_interior_v54");
                    artwork.raycastTarget = false;
                    artwork.rectTransform.pivot = new Vector2(.5f, 0f);
                    artwork.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    if (artwork.sprite != null)
                        artwork.GetComponent<AspectRatioFitter>().aspectRatio = (float)artwork.sprite.texture.width / artwork.sprite.texture.height;
                    artwork.transform.SetAsFirstSibling();
                    var readabilityShade = CreateImage(room, "StorageDataShade", new Color(.025f, .035f, .03f, .24f));
                    Anchor(readabilityShade.rectTransform, new Vector2(.04f, .01f), new Vector2(.96f, .64f));
                    readabilityShade.raycastTarget = false;
                    readabilityShade.transform.SetSiblingIndex(1);
                    DLWMarketUi.SetAnchors(text.rectTransform,new Vector2(.24f,.64f),new Vector2(.94f,.92f));
                    var biomass = new GameObject("BiomassIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    biomass.transform.SetParent(room,false);
                    Anchor(biomass.rectTransform,new Vector2(.05f,.63f),new Vector2(.20f,.94f));
                    biomass.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_crop_biomass_v1");
                    biomass.preserveAspect=true; biomass.raycastTarget=false;
                    var stock = DLWObjectWindowUi.Label(room,"Stock","",38f,new Vector2(.08f,.42f),new Vector2(.92f,.63f));
                    stock.alignment=TextAlignmentOptions.Center;
                    stock.color=new Color(.44f,.90f,.55f);
                    var activity=DLWObjectWindowUi.Label(room,"DeliveryStatus","",30f,new Vector2(.08f,.26f),new Vector2(.92f,.40f));
                    activity.alignment=TextAlignmentOptions.Center;
                    var details=DLWObjectWindowUi.Label(room,"FreighterDetails","",28f,new Vector2(.08f,.04f),new Vector2(.92f,.25f));
                    details.alignment=TextAlignmentOptions.MidlineLeft;
                    Anchor(details.rectTransform,new Vector2(.28f,.03f),new Vector2(.95f,.25f));
                    var freighter = new GameObject("TavernFreighterPortrait",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                    freighter.transform.SetParent(room,false);
                    Anchor(freighter.rectTransform,new Vector2(.10f,.01f),new Vector2(.24f,.28f));
                    freighter.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_cargo_freighter_8_v1");
                    freighter.preserveAspect=true; freighter.raycastTarget=false;
                    DLWBoboFreighterV29Visual.TryCreate(freighter.rectTransform, freighter);
                    room.gameObject.AddComponent<DLWTavernWarehousePresentation>().Configure(stock,activity,details);
                    var titlePlate = CreateImage(room, "StorageTitlePlate", new Color(.045f, .065f, .07f, .94f));
                    titlePlate.rectTransform.anchorMin = titlePlate.rectTransform.anchorMax = new Vector2(.5f, .9375f);
                    titlePlate.rectTransform.pivot = new Vector2(.5f, .5f);
                    titlePlate.rectTransform.anchoredPosition = Vector2.zero;
                    if (window.transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text storageHeading)
                    {
                        Canvas.ForceUpdateCanvases();
                        storageHeading.ForceMeshUpdate();
                        Vector2 titleSize = storageHeading.GetPreferredValues(storageHeading.text);
                        titlePlate.rectTransform.sizeDelta = new Vector2(titleSize.x + 40f, titleSize.y + 16f);
                    }
                    titlePlate.raycastTarget = false;
                    DLWPhoneHudStyle.GlassPanel(titlePlate, 18f);
                    window.transform.Find("Title")?.SetAsLastSibling();
                    foreach (var headerButton in window.GetComponentsInChildren<Button>(true))
                    {
                        if (headerButton.name != "CloseTavern" && headerButton.name != "MinimizeTavern" &&
                            headerButton.name != "LastLightBack") continue;
                        Transform headerRoot = headerButton.transform;
                        while (headerRoot.parent != null && headerRoot.parent != window.transform)
                            headerRoot = headerRoot.parent;
                        headerRoot.SetAsLastSibling();
                    }
                }
                if (kitchen)
                {
                    text.gameObject.SetActive(false);
                    Anchor(room, Vector2.zero, Vector2.one);
                    room.offsetMin = new Vector2(4f, 4f);
                    room.offsetMax = new Vector2(-4f, -4f);
                    room.SetAsLastSibling(); // Above the copper glass decoration; header controls are raised below.
                    var clipSurface = room.gameObject.AddComponent<Image>();
                    clipSurface.color = Color.white;
                    clipSurface.raycastTarget = false;
                    DLWPhoneHudStyle.Round(clipSurface, 30f, Color.clear);
                    clipSurface.GetComponent<Outline>().enabled = false;
                    var clip = room.gameObject.AddComponent<Mask>();
                    clip.showMaskGraphic = false;
                    var artwork = new GameObject("KitchenInterior", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    artwork.transform.SetParent(room, false);
                    Anchor(artwork.rectTransform, Vector2.zero, Vector2.one);
                    artwork.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_lastlight_kitchen_interior_v48");
                    artwork.preserveAspect = false;
                    artwork.raycastTarget = false;
                    var titlePlate = CreateImage(room, "KitchenTitlePlate", new Color(.045f, .065f, .07f, .94f));
                    titlePlate.rectTransform.anchorMin = titlePlate.rectTransform.anchorMax = new Vector2(.5f, .9375f);
                    titlePlate.rectTransform.pivot = new Vector2(.5f, .5f);
                    titlePlate.rectTransform.anchoredPosition = Vector2.zero;
                    if (window.transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text kitchenHeading)
                    {
                        Canvas.ForceUpdateCanvases();
                        kitchenHeading.ForceMeshUpdate();
                        Vector2 titleSize = kitchenHeading.GetPreferredValues(kitchenHeading.text);
                        titlePlate.rectTransform.sizeDelta = new Vector2(titleSize.x + 40f, titleSize.y + 16f);
                    }
                    titlePlate.raycastTarget = false;
                    DLWPhoneHudStyle.GlassPanel(titlePlate, 18f);
                    window.transform.Find("Title")?.SetAsLastSibling();
                    foreach (var headerButton in window.GetComponentsInChildren<Button>(true))
                    {
                        if (headerButton.name != "CloseTavern" && headerButton.name != "MinimizeTavern" &&
                            headerButton.name != "LastLightBack") continue;
                        Transform headerRoot = headerButton.transform;
                        while (headerRoot.parent != null && headerRoot.parent != window.transform)
                            headerRoot = headerRoot.parent;
                        headerRoot.SetAsLastSibling();
                    }
                }
            }
        }

        private void ShowLastLightShop()
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            var page=CreateRect(window.transform,"LastLightFoodShop");
            Anchor(page,new Vector2(.035f,.075f),new Vector2(.965f,.84f));
            lastLightSectionPages.Add(page.gameObject);
            SetLastLightSectionTitle(GameLocalization.Text("dlw.lastlight.shop.title"));
            lastLightSectionBack = () =>
            {
                if (!DLWOrhanMealRuntime.TryBackFromShop(page)) ShowLastLightMenu();
            };
            lastLightBack.gameObject.SetActive(true);
            DLWOrhanMealRuntime.BuildShop(page);
        }

        private void ShowLastLightGames()
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            selectedTab=4;
            symbiGridPanel.gameObject.SetActive(true);
            Anchor(symbiGridPanel,new Vector2(.035f,.14f),new Vector2(.965f,.84f));
            lastLightSectionBack=ShowLastLightServices;
            lastLightBack.gameObject.SetActive(true);
            SetLastLightSectionTitle(GameLocalization.Text("dlw.lastlight.games.title"));
        }

        private void ShowLastLightLeisure() => ShowLastLightLeisureCore(ShowLastLightServices);

        private void ShowLastLightLeisureCore(Action back)
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            SelectTab(2);
            string caption = GameLocalization.Text("dlw.tavern.service_ui.1");
            SetLastLightSectionTitle(caption);
            lastLightSectionBack = back;
            var sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_lastlight_entertainment_arcade_v12")
                ?? global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_lastlight_entertainment_interior_v73");
            if (sprite == null) return;

            leisurePanel.SetActive(false);
            serviceSummary.gameObject.SetActive(false);
            var room = CreateRect(window.transform, "LastLightLeisureRoom");
            Anchor(room, Vector2.zero, Vector2.one);
            room.offsetMin = new Vector2(4f, 4f);
            room.offsetMax = new Vector2(-4f, -4f);
            lastLightSectionPages.Add(room.gameObject);
            var clipSurface = room.gameObject.AddComponent<Image>();
            clipSurface.color = Color.white;
            clipSurface.raycastTarget = false;
            DLWPhoneHudStyle.Round(clipSurface, 30f, Color.clear);
            clipSurface.GetComponent<Outline>().enabled = false;
            room.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var artwork = new GameObject("LeisureInterior", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            artwork.transform.SetParent(room, false);
            Anchor(artwork.rectTransform, Vector2.zero, Vector2.one);
            artwork.sprite = sprite;
            artwork.raycastTarget = false;
            artwork.rectTransform.pivot = new Vector2(.5f, 0f);
            var fit = artwork.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)sprite.texture.width / sprite.texture.height;
            if (sprite.name == "dlw_lastlight_entertainment_arcade_v12")
                DLWLastLightArcadeStation.Attach(artwork.rectTransform);
            DLWLastLightOkeyStation.Attach(artwork.rectTransform);

            void CloseChoices()
            {
                if (lastLightLeisureOverlay != null) lastLightLeisureOverlay.SetActive(false);
                leisurePanel.SetActive(false);
                serviceSummary.gameObject.SetActive(false);
                Stretch((RectTransform)leisurePanel.transform);
                notice.text = string.Empty;
                lastLightSectionBack = back;
            }
            void OpenChoices()
            {
                if (lastLightLeisureOverlay == null)
                {
                    var dimmer = CreateImage(room, "LeisureChoiceOverlay", new Color(0f, 0f, 0f, .60f));
                    Anchor(dimmer.rectTransform, Vector2.zero, Vector2.one);
                    dimmer.raycastTarget = true;
                    lastLightLeisureOverlay = dimmer.gameObject;
                    var popup = DLWObjectWindowUi.Frame(dimmer.rectTransform, "LeisureSelection", caption, CloseChoices, copper: true);
                    Anchor(popup, new Vector2(.025f, .04f), new Vector2(.975f, .89f));
                }
                lastLightLeisureOverlay.SetActive(true);
                lastLightLeisureOverlay.transform.SetAsLastSibling();
                // Keep the existing service cards alive under their original owner.
                // Reparenting them to a temporary room would destroy their callbacks on Back.
                Anchor((RectTransform)leisurePanel.transform, new Vector2(.015f, 0f), new Vector2(.985f, .88f));
                leisurePanel.SetActive(true);
                leisurePanel.transform.SetAsLastSibling();
                serviceSummary.gameObject.SetActive(true);
                serviceSummary.transform.SetAsLastSibling();
                notice.transform.SetAsLastSibling();
                RenderServices();
                lastLightSectionBack = CloseChoices;
            }
            var action = DLWObjectWindowUi.Button(artwork.transform, "LeisureChoicesButton", caption, OpenChoices,
                new Vector2(.425f, .035f), new Vector2(.575f, .11f));
            DLWPhoneHudStyle.GlassPanel(action.image, 14f);
            action.image.color = new Color(.14f, .075f, .04f, .98f);
            var titlePlate = CreateImage(room, "LeisureTitlePlate", new Color(.045f, .065f, .07f, .94f));
            titlePlate.rectTransform.anchorMin = titlePlate.rectTransform.anchorMax = new Vector2(.5f, .9375f);
            titlePlate.rectTransform.anchoredPosition = Vector2.zero;
            if (window.transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)
            {
                Vector2 size = heading.GetPreferredValues(heading.text);
                titlePlate.rectTransform.sizeDelta = new Vector2(size.x + 40f, size.y + 16f);
            }
            titlePlate.raycastTarget = false;
            DLWPhoneHudStyle.GlassPanel(titlePlate, 18f);
            window.transform.Find("Title")?.SetAsLastSibling();
            foreach (var button in window.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "CloseTavern" && button.name != "MinimizeTavern" && button.name != "LastLightBack") continue;
                Transform header = button.transform;
                while (header.parent != null && header.parent != window.transform) header = header.parent;
                header.SetAsLastSibling();
            }
        }

        private void ShowLastLightDining() => ShowLastLightDiningCore(ShowLastLightMenu);

        private void ShowLastLightDiningCore(Action back)
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            string caption = GameLocalization.Text("dlw.tavern.service_ui.0");
            var sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_lastlight_dining_interior_v76_bronze_v1")
                ?? global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_lastlight_dining_volume_v4");
            if (sprite == null)
            {
                SelectTab(1);
                SetLastLightSectionTitle(caption);
                lastLightSectionBack = back;
                return;
            }

            var room = CreateRect(window.transform, "LastLightDiningRoom");
            Anchor(room, Vector2.zero, Vector2.one);
            room.offsetMin = new Vector2(4f, 4f);
            room.offsetMax = new Vector2(-4f, -4f);
            lastLightSectionPages.Add(room.gameObject);
            SetLastLightSectionTitle(caption);
            lastLightSectionBack = back;
            lastLightBack.gameObject.SetActive(true);

            var clipSurface = room.gameObject.AddComponent<Image>();
            clipSurface.color = Color.white;
            clipSurface.raycastTarget = false;
            DLWPhoneHudStyle.Round(clipSurface, 30f, Color.clear);
            clipSurface.GetComponent<Outline>().enabled = false;
            room.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var artwork = new GameObject("DiningInterior", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            artwork.transform.SetParent(room, false);
            Anchor(artwork.rectTransform, Vector2.zero, Vector2.one);
            artwork.sprite = sprite;
            artwork.raycastTarget = false;
            // Crop the ceiling first on very wide screens; keep the foreground MENU reachable.
            artwork.rectTransform.pivot = new Vector2(.5f, 0f);
            artwork.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            artwork.GetComponent<AspectRatioFitter>().aspectRatio = (float)sprite.texture.width / sprite.texture.height;

            RectTransform mealOverlay = null;
            void CloseMeals()
            {
                if (mealOverlay != null) mealOverlay.gameObject.SetActive(false);
                lastLightSectionBack = back;
            }
            void OpenMeals()
            {
                if (mealOverlay == null)
                {
                    var dimmer = CreateImage(room, "DiningMealOverlay", new Color(0f, 0f, 0f, .48f));
                    Anchor(dimmer.rectTransform, Vector2.zero, Vector2.one);
                    dimmer.raycastTarget = true;
                    mealOverlay = dimmer.rectTransform;
                    var popup = DLWObjectWindowUi.Frame(mealOverlay, "DiningMealSelection", caption, CloseMeals, copper: true);
                    Anchor(popup, new Vector2(.055f, .10f), new Vector2(.945f, .89f));
                    var body = CreateRect(popup, "MealsBody");
                    Anchor(body, new Vector2(.02f, .025f), new Vector2(.98f, .875f));
                    DLWOrhanMealRuntime.BuildDining(body);
                }
                mealOverlay.gameObject.SetActive(true);
                mealOverlay.SetAsLastSibling();
                lastLightSectionBack = CloseMeals;
            }

            var menu = DLWObjectWindowUi.Button(artwork.transform, "DiningOrderButton",
                GameLocalization.Text("dlw.lastlight.orhan_meal.order_action"), OpenMeals,
                new Vector2(.428f, .037f), new Vector2(.572f, .111f));
            DLWPhoneHudStyle.GlassPanel(menu.image, 14f);
            menu.image.color = new Color(.14f, .075f, .04f, .98f);
            if (menu.image.GetComponent<Outline>() is Outline menuEdge)
                menuEdge.effectColor = new Color(.70f, .43f, .23f, .95f);
            var orderLabel = menu.GetComponentInChildren<TMP_Text>();
            orderLabel.color = new Color(.94f, .84f, .66f);
            orderLabel.fontStyle = FontStyles.Bold;
            orderLabel.fontSizeMax = 30f;

            void DiningLink(string key, string title, Action open, Vector2 spot, Vector2 min, Vector2 max)
            {
                DLWLastLightEntryArt.Interaction(artwork.rectTransform, key, title, () =>
                {
                    open();
                    lastLightSectionBack = ShowLastLightDining;
                }, spot, min, max);
            }
            DiningLink("DiningWork", GameLocalization.Text("dlw.slums.station.work_professions"), ShowLastLightWork,
                new Vector2(.107f,.71f),new Vector2(.06f,.61f),new Vector2(.155f,.82f));
            DiningLink("DiningShop", GameLocalization.Text("dlw.lastlight.shop.title"), ShowLastLightShop,
                new Vector2(.71f,.55f),new Vector2(.53f,.44f),new Vector2(.90f,.63f));
            DiningLink("DiningServices", GameLocalization.Text("dlw.lastlight.services"), ShowLastLightServices,
                new Vector2(.423f,.59f),new Vector2(.385f,.49f),new Vector2(.46f,.72f));

            var titlePlate = CreateImage(room, "DiningTitlePlate", new Color(.045f, .065f, .07f, .94f));
            titlePlate.rectTransform.anchorMin = titlePlate.rectTransform.anchorMax = new Vector2(.5f, .9375f);
            titlePlate.rectTransform.anchoredPosition = Vector2.zero;
            if (window.transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)
            {
                Canvas.ForceUpdateCanvases();
                Vector2 titleSize = heading.GetPreferredValues(heading.text);
                titlePlate.rectTransform.sizeDelta = new Vector2(titleSize.x + 40f, titleSize.y + 16f);
            }
            titlePlate.raycastTarget = false;
            DLWPhoneHudStyle.GlassPanel(titlePlate, 18f);
            window.transform.Find("Title")?.SetAsLastSibling();
            foreach (var button in window.GetComponentsInChildren<Button>(true))
            {
                if (button.name != "CloseTavern" && button.name != "MinimizeTavern" && button.name != "LastLightBack") continue;
                Transform headerRoot = button.transform;
                while (headerRoot.parent != null && headerRoot.parent != window.transform) headerRoot = headerRoot.parent;
                headerRoot.SetAsLastSibling();
            }
        }

        private void ShowLastLightServices()
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            var page = CreateRect(window.transform,"LastLightServices");
            Anchor(page,new Vector2(.035f,.075f),new Vector2(.965f,.84f));
            lastLightSectionPages.Add(page.gameObject);
            SetLastLightSectionTitle(GameLocalization.Text("dlw.lastlight.services"));
            lastLightSectionBack = ShowLastLightMenu;
            lastLightBack.gameObject.SetActive(true);
            DLWObjectWindowUi.StationMenuCard(page,"Dining",GameLocalization.Text("dlw.tavern.service_ui.0"),
                GameLocalization.Text("dlw.lastlight.dining.description"),"tavern-dining",()=>OpenService(1),.64f,.87f);
            DLWObjectWindowUi.StationMenuCard(page,"Leisure",GameLocalization.Text("dlw.tavern.service_ui.1"),
                GameLocalization.Text("dlw.lastlight.leisure.description"),"mood-happy",()=>OpenService(2),.355f,.585f);
            DLWObjectWindowUi.StationMenuCard(page,"Games",GameLocalization.Text("dlw.lastlight.games.title"),
                GameLocalization.Text("dlw.lastlight.games.description"),"game",ShowLastLightGames,.07f,.30f);
            void OpenService(int index)
            {
                if (index == 1)
                {
                    ShowLastLightDiningCore(ShowLastLightServices);
                    return;
                }
                if (index == 2)
                {
                    ShowLastLightLeisure();
                    return;
                }
                page.gameObject.SetActive(false);
                SelectTab(index);
                lastLightSectionBack = ShowLastLightServices;
                SetLastLightSectionTitle(GameLocalization.Text(index == 1 ? "dlw.tavern.service_ui.0" : "dlw.tavern.service_ui.1"));
            }
        }

        private void ShowLastLightContacts()
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            lastLightContacts.SetActive(true);
            lastLightBack.gameObject.SetActive(true);
            SetLastLightSectionTitle(GameLocalization.Text("dlw.slums.ui.contact"));
            lastLightContactCategories.SetActive(true);
            lastLightStaffList.SetActive(false);
            lastLightVisitorList.SetActive(false);
            lastLightSectionBack = ShowLastLightMenu;
            RefreshLastLightFoxPresence();
        }

        // The reception desk is the Last Light's physical contact list.  Keep the old
        // category pages as the no-art route only; the authored room opens names in place.
        private bool lastLightLobbyVisitorsSelected;
        private Button lastLightLobbyVisitorsCategory;
        private void BindLastLightReceptionRoster(Button summary)
        {
            if (summary == null || summary.transform.parent is not RectTransform bubbles) return;
            var categories = CreateRect(bubbles, "LastLightLobbyCategories");
            Stretch(categories);
            lastLightLobbyCategories = categories.gameObject;
            var names = CreateRect(bubbles, "LastLightLobbyNames");
            Stretch(names);
            lastLightLobbyNames = names.gameObject;
            Button illar = null;
            Button categoryStaff = LobbyPlaque(categories, "Personnel", GameLocalization.Text("dlw.lastlight.contacts.staff"), .54f,
                () => ShowLobbyNames(false));
            Button categoryVisitors = LobbyPlaque(categories, "Visitors", GameLocalization.Text("dlw.lastlight.contacts.visitors"), .41f,
                () => ShowLobbyNames(true));
            lastLightLobbyVisitorsCategory=categoryVisitors;
            DLWObjectActionRuntime.BindQuestTab(categoryStaff,()=>false,
                ()=>DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1","illar-vek"),rightAligned:true);
            DLWObjectActionRuntime.BindQuestTab(summary,()=>false,
                ()=>DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1","illar-vek"),rightAligned:true);
            illar = LobbyPlaque(names, "Illar", GameLocalization.Text("dlw.lastlight.name"), .60f,
                () => OpenLobbyContact(LastLightContact.Illar));
            DLWObjectActionRuntime.BindQuestTab(illar, () => false,
                () => DLWMissingChildQuest.Sector34IntroductionAt("DerelictHabitat_1", "illar-vek"), rightAligned: true);
            LobbyPlaque(names, "Orhan", GameLocalization.Text("dlw.lastlight.orhan.name"), .49f,
                () => OpenLobbyContact(LastLightContact.Orhan));
            lastLightLobbyBobo = LobbyPlaque(names, "Bobo", GameLocalization.Text("dlw.lastlight.bobo.name"), .38f,
                () => OpenLobbyContact(LastLightContact.Bobo));
            lastLightLobbyFox = LobbyPlaque(names, "Fox", GameLocalization.Text("dlw.lastlight.fox.name"), .60f,
                () => OpenLobbyContact(LastLightContact.Fox));
            categories.gameObject.SetActive(false);
            names.gameObject.SetActive(false);
            summary.onClick.RemoveAllListeners();
            summary.onClick.AddListener(() =>
            {
                summary.gameObject.SetActive(false);
                categories.gameObject.SetActive(true);
                names.gameObject.SetActive(false);
            });
            DLWStationClickSound.Bind(summary);
            bubbles.gameObject.AddComponent<DLWCopperTowerContactReset>().Configure(summary.gameObject, categories.gameObject);
            RefreshLastLightLobbyRoster();

            Button LobbyPlaque(RectTransform parent, string key, string title, float y, Action open)
            {
                var card = DLWObjectWindowUi.Button(parent, "Lobby" + key, title, ()=>open?.Invoke(), Vector2.zero, Vector2.one);
                card.image.rectTransform.anchorMin = card.image.rectTransform.anchorMax = new Vector2(.258f, y);
                card.image.rectTransform.anchoredPosition = Vector2.zero;
                DLWSlumsInteriorPresentation.Plaque(card);
                return card;
            }
            void ShowLobbyNames(bool visitors)
            {
                lastLightLobbyVisitorsSelected=visitors;
                categories.gameObject.SetActive(false);
                names.gameObject.SetActive(true);
                if(illar!=null)illar.gameObject.SetActive(!visitors);
                lastLightLobbyBobo.gameObject.SetActive(!visitors && DLWBoboTavernLogisticsRuntime.IsHome);
                names.Find("LobbyOrhan")?.gameObject.SetActive(!visitors);
                lastLightLobbyFox.gameObject.SetActive(visitors && DLWShadowFoxVisitRuntime.HasSnapshot &&
                    DLWShadowFoxVisitRuntime.IsAtStation(DLWMissingChildQuest.OldSignBuyerStation));
            }
            void OpenLobbyContact(LastLightContact contact)
            {
                bubbles.gameObject.SetActive(false);
                OpenLastLightContact(contact);
            }
        }

        private void RefreshLastLightLobbyRoster()
        {
            if(lastLightLobbyVisitorsCategory!=null)lastLightLobbyVisitorsCategory.gameObject.SetActive(
                DLWShadowFoxVisitRuntime.HasSnapshot && DLWShadowFoxVisitRuntime.IsAtStation(DLWMissingChildQuest.OldSignBuyerStation));
            if (lastLightLobbyBobo != null)
                lastLightLobbyBobo.gameObject.SetActive(!lastLightLobbyVisitorsSelected && DLWBoboTavernLogisticsRuntime.IsHome);
            if (lastLightLobbyFox != null)
                lastLightLobbyFox.gameObject.SetActive(lastLightLobbyVisitorsSelected && DLWShadowFoxVisitRuntime.HasSnapshot &&
                    DLWShadowFoxVisitRuntime.IsAtStation(DLWMissingChildQuest.OldSignBuyerStation));
        }

        private void ShowLastLightContactList(bool visitors)
        {
            ShowLastLightContacts();
            SelectLastLightContactsTab(visitors);
        }

        private void RefreshLastLightContactCount()
        {
            int visitors = DLWShadowFoxVisitRuntime.HasSnapshot
                ? (DLWShadowFoxVisitRuntime.IsAtStation(DLWMissingChildQuest.OldSignBuyerStation) ? 1 : 0) : -1;
            int staff = DLWBoboTavernLogisticsRuntime.Current == null ? -1 : DLWBoboTavernLogisticsRuntime.IsHome ? 3 : 2;
            if (lastLightShownVisitorCount == visitors && lastLightShownStaffCount == staff) return;
            lastLightShownStaffCount = staff;
            lastLightShownVisitorCount = visitors;
            string count = visitors >= 0 ? visitors.ToString() : "—";
            if (lastLightContactsSummary != null)
                lastLightContactsSummary.text = GameLocalization.Format("dlw.lastlight.contacts.counts",staff < 0 ? "—" : staff.ToString(),count);
            if (lastLightStaffTab != null)
                SetButtonLabel(lastLightStaffTab,GameLocalization.Text("dlw.lastlight.contacts.staff") + " · " + (staff < 0 ? "—" : staff.ToString()));
            if (lastLightVisitorTab != null)
                SetButtonLabel(lastLightVisitorTab,GameLocalization.Text("dlw.lastlight.contacts.visitors") + " · " + count);
        }

        private void SelectLastLightContactsTab(bool visitors)
        {
            lastLightVisitorsSelected = visitors;
            lastLightContactCategories?.SetActive(false);
            lastLightStaffList?.SetActive(!visitors);
            lastLightVisitorList?.SetActive(visitors);
            SetLastLightSectionTitle(GameLocalization.Text(visitors
                ? "dlw.lastlight.contacts.visitors" : "dlw.lastlight.contacts.staff"));
            lastLightSectionBack = ShowLastLightContacts;
            RefreshLastLightFoxPresence();
        }

        private void RefreshLastLightFoxPresence()
        {
            // Do not present a stale/default Fox card before the shared visit state
            // confirms that he is physically at Last Light.
            bool foxHere = DLWShadowFoxVisitRuntime.HasSnapshot &&
                DLWShadowFoxVisitRuntime.IsAtStation(DLWMissingChildQuest.OldSignBuyerStation);
            if (lastLightFoxCard != null) lastLightFoxCard.gameObject.SetActive(foxHere);
            if (lastLightFoxVisitStatus != null)
            {
                lastLightFoxVisitStatus.gameObject.SetActive(!foxHere);
                lastLightFoxVisitStatus.text = foxHere ? string.Empty : GameLocalization.Text("dlw.lastlight.contacts.no_visitors");
            }
        }

        private void BackFromLastLightSection()
        {
            if (lastLightSectionBack != null) lastLightSectionBack();
            else if (selectedTab == 3) ShowLastLightContacts();
            else ShowLastLightMenu();
        }

        private void OpenLastLightContact(LastLightContact contact)
        {
            if(contact == LastLightContact.Bobo && !DLWBoboTavernLogisticsRuntime.IsHome) return;
            if(contact == LastLightContact.Fox)
            {
                ShowLastLightFoxRefusal();
                return;
            }
            lastLightVisitorsSelected = contact == LastLightContact.Fox;
            activeLastLightContact = contact;
            if (isLastLight) DLWMissingChildQuest.BindSector34IntroductionTab(conversationPanel.GetComponent<DLWSlumsDialogueStandard>(),
                "DerelictHabitat_1", "illar-vek", () => activeLastLightContact == LastLightContact.Illar);
            string prefix = LastLightContactPrefix();
            if(isLastLight)conversationPanel.GetComponent<DLWSlumsDialogueStandard>()?.SetOptionalTalkRefusal(()=>
                activeLastLightContact==LastLightContact.Orhan || activeLastLightContact==LastLightContact.Illar && DLWMissingChildQuest.OldSignStage!=1);
            lastLightContactName.text = GameLocalization.Text(prefix + "name");
            lastLightContactRole.text = GameLocalization.Text(prefix + "role");
            if (lastLightPortrait != null)
            {
                lastLightPortrait.sprite = contact == LastLightContact.Fox ? foxPortrait :
                    contact == LastLightContact.Bobo ? boboPortrait :
                    contact == LastLightContact.Orhan ? orhanPortrait : illarPortrait;
                lastLightPortrait.enabled = lastLightPortrait.sprite != null;
            }
            SelectTab(3);
            conversationPanel.GetComponent<DLWSlumsDialogueStandard>()?.ShowCharacter();
            lastLightSectionBack = ShowLastLightMenu;
        }

        private void ShowLastLightFoxRefusal()
        {
            ShowLastLightMenu();
            lastLightMenuPanel.SetActive(false);
            var page = CreateRect((RectTransform)window.transform, "LastLightFoxRefusal");
            Anchor(page, new Vector2(.035f,.075f), new Vector2(.965f,.84f));
            page.gameObject.AddComponent<DLWSlumsFullscreenFrame>();
            lastLightSectionPages.Add(page.gameObject);
            var text = DLWObjectWindowUi.Label(page, "RefusalText", DLWEnergyStationStaffLocalization.Text("refusal_fox"), 48f,
                new Vector2(.08f,.32f), new Vector2(.92f,.78f));
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            SetLastLightSectionTitle(GameLocalization.Text("dlw.lastlight.fox.name"));
            lastLightSectionBack = ShowLastLightMenu;
            lastLightBack.gameObject.SetActive(true);
        }

        private string LastLightContactPrefix()
        {
            return activeLastLightContact == LastLightContact.Fox ? "dlw.lastlight.fox." :
                activeLastLightContact == LastLightContact.Bobo ? "dlw.lastlight.bobo." :
                activeLastLightContact == LastLightContact.Orhan ? "dlw.lastlight.orhan." : "dlw.lastlight.";
        }

        private void BuildKitchenPanel(RectTransform parent)
        {
            kitchenPanel = CreateRect(parent, "KitchenPanel");
            Anchor(kitchenPanel, new Vector2(.035f, .17f), new Vector2(.965f, .705f));
            RectTransform portraitArea = CreateRect(kitchenPanel, "CookPortraitArea");
            Anchor(portraitArea, new Vector2(.02f, .40f), new Vector2(.32f, .99f));
            RectTransform portrait = CreateRect(portraitArea, "CookAvatar");
            Stretch(portrait);
            var aspect = portrait.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            RectTransform picture = CreateRect(portrait, "PictureWindow");
            picture.gameObject.AddComponent<RectMask2D>();
            foreach (Sprite sprite in new[] { ProfileAvatarBuilderCatalog.GetBackgroundSprite("horizon"),
                ProfileAvatarBuilderCatalog.GetPortraitSprite("female_11") })
            {
                if (sprite == null) continue;
                Image layer = CreateImage(picture, sprite.name, Color.white);
                layer.sprite = sprite;
                layer.preserveAspect = true;
                layer.raycastTarget = false;
                Stretch(layer.rectTransform);
            }
            DLWDialoguePortraitFrame.Decorate(portrait);
            DLWObjectWindowUi.Label(kitchenPanel, "CookName", "ТЕЯ МАРРЕН", 28f,
                new Vector2(.02f, .29f), new Vector2(.32f, .40f)).alignment = TextAlignmentOptions.Center;
            DLWObjectWindowUi.Label(kitchenPanel, "CookRole", "ПОВАР «ДОЛГОЙ ОСТАНОВКИ»", 20f,
                new Vector2(.02f, .18f), new Vector2(.32f, .29f)).alignment = TextAlignmentOptions.Center;
            DLWObjectWindowUi.Label(kitchenPanel, "CookGreeting", "Хочешь освоить кухню? Начнём с допуска.",
                20f, new Vector2(.02f, .02f), new Vector2(.32f, .18f)).alignment = TextAlignmentOptions.Center;
            RectTransform duty = CreateRect(kitchenPanel, "CookingDuty");
            Anchor(duty, new Vector2(.35f, 0f), new Vector2(.99f, 1f));
            cookingDuty = DLWProfessionDutyRuntime.CreateEmbedded(tavern, duty, "cooking", "ПОВАРСКОЕ ДЕЛО",
                "Практика засчитывается после завершённой сервером трапезы: оплата заказа, расход пайка и восстановление питания.");
            kitchenPanel.gameObject.SetActive(false);
        }

        private void BuildTabBackdrop(RectTransform parent, int tabIndex, string resourceName)
        {
            Texture2D texture = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/" + resourceName);
            if (texture == null) return;
            RectTransform viewport = CreateRect(parent, "TavernBackdrop_" + tabIndex);
            Stretch(viewport);
            Image silhouette = viewport.gameObject.AddComponent<Image>();
            DLWPhoneHudStyle.Round(silhouette, 16f, Color.clear);
            silhouette.GetComponent<Outline>().enabled = false;
            silhouette.raycastTarget = false;
            viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var art = new GameObject("TavernInterior", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage))
                .GetComponent<RawImage>();
            art.transform.SetParent(viewport, false);
            art.texture = texture;
            // Trim only the generated outer black safety margin; retain all four baked edges.
            art.uvRect = new Rect(10f / 1672f, 14f / 941f, 1652f / 1672f, 917f / 941f);
            art.raycastTarget = false;
            Stretch(art.rectTransform);
            tabBackdrops[tabIndex] = viewport.gameObject;
            tabBackdrops[tabIndex].SetActive(false);
        }
        private void BuildConversationPanel(RectTransform parent)
        {
            TextAsset asset = global::DownloadedResources.Load<TextAsset>(isLastLight ? "DynastyLegacy/last_light_dialogue" : "DynastyLegacy/tavern_owner_dialogue");
            if (asset != null)
            {
                try { ownerConversation = JsonUtility.FromJson<Conversation>(asset.text); }
                catch (ArgumentException error) { Debug.LogWarning("[Tavern] Invalid dialogue: " + error.Message); }
            }
            if (isLastLight)
            {
                TextAsset foxDialogue = global::DownloadedResources.Load<TextAsset>("DynastyLegacy/last_light_fox_dialogue");
                if (foxDialogue != null) foxConversation = JsonUtility.FromJson<Conversation>(foxDialogue.text);
                illarPortrait = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_npc_illar_vek_slums_v1");
                foxPortrait = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_npc_fox_of_shadows_v4");
                orhanPortrait = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_npc_orhan_kes_slums_v4");
                boboPortrait = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_npc_bobo_tyuk_slums_v1");
                boboConversation = new Conversation
                {
                    id = "last-light-bobo-tyuk",
                    nodes = new[]
                    {
                        new DialogueNode { id = "greeting", choices = new[]
                        {
                            new DialogueChoice { target = "work" }, new DialogueChoice { target = "flights" },
                        } },
                        new DialogueNode { id = "work", choices = new[] { new DialogueChoice { target = "greeting" } } },
                        new DialogueNode { id = "flights", choices = new[] { new DialogueChoice { target = "greeting" } } },
                    },
                };
                orhanConversation = new Conversation
                {
                    id = "last-light-orhan-kes",
                    nodes = new[]
                    {
                        new DialogueNode { id = "greeting", choices = new[]
                        {
                            new DialogueChoice { target = "watch" }, new DialogueChoice { target = "stove" },
                        } },
                        new DialogueNode { id = "watch", choices = new[] { new DialogueChoice { target = "greeting" } } },
                        new DialogueNode { id = "stove", choices = new[] { new DialogueChoice { target = "greeting" } } },
                    },
                };
            }
            conversationPanel = CreateRect(parent, "ConversationPanel").gameObject;
            Stretch((RectTransform)conversationPanel.transform);
            Image owner = CreatePanel(conversationPanel.transform, "TavernOwner", Panel, Cyan);
            float cardBottom = isLastLight ? .042f : .18f;
            float cardTop = isLastLight ? .831f : .765f;
            Anchor(owner.rectTransform, new Vector2(.035f,cardBottom), new Vector2(isLastLight ? .308f : .315f,cardTop));
            RectTransform portraitArea = CreateRect(owner.transform, "PortraitArea");
            Anchor(portraitArea, isLastLight ? new Vector2(.045f,.40f) : new Vector2(.12f,.32f),
                isLastLight ? new Vector2(.955f,.98f) : new Vector2(.88f,.94f));
            RectTransform square = CreateRect(portraitArea, "Avatar");
            Stretch(square);
            var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = 1f;
            if (isLastLight || ownerConversation != null)
            {
                RectTransform picture = CreateRect(square, "PictureWindow");
                Anchor(picture, new Vector2(.15f,.15f), new Vector2(.85f,.85f));
                picture.gameObject.AddComponent<RectMask2D>();
                Sprite[] layers = isLastLight
                    ? new[] { illarPortrait }
                    : new[] { ProfileAvatarBuilderCatalog.GetBackgroundSprite(ownerConversation.background),
                        ProfileAvatarBuilderCatalog.GetPortraitSprite(ownerConversation.portrait) };
                for (int i = 0; i < layers.Length; i++)
                {
                    Image layer = CreateImage(picture, "AvatarLayer_" + i, Color.white);
                    layer.sprite = layers[i]; layer.enabled = layers[i] != null;
                    layer.raycastTarget = false; layer.preserveAspect = true; Stretch(layer.rectTransform);
                    if (isLastLight)
                    {
                        lastLightPortrait = layer;
                        layer.rectTransform.pivot = new Vector2(.5f, 0f);
                        layer.rectTransform.offsetMin = layer.rectTransform.offsetMax = Vector2.zero;
                        layer.rectTransform.localScale = new Vector3(.92f, .92f, 1f);
                    }
                }
            }
            DLWDialoguePortraitFrame.Decorate(square);
            TMP_Text name = CreateText(owner.transform, "OwnerName", isLastLight ? GameLocalization.Text("dlw.lastlight.name") : ownerConversation?.name ?? "ХОЗЯИН ТАВЕРНЫ",
                30f, FontStyles.Bold, TextAlignmentOptions.Center, Gold);
            Anchor(name.rectTransform, new Vector2(.04f,.19f), new Vector2(.96f,.30f));
            TMP_Text role = CreateText(owner.transform, "OwnerRole", isLastLight ? GameLocalization.Text("dlw.lastlight.role") : ownerConversation?.role ?? "", 24f,
                FontStyles.Normal, TextAlignmentOptions.Center, Ivory);
            role.fontSize = 24f;
            Anchor(role.rectTransform, new Vector2(.04f,.04f), new Vector2(.96f,.18f));
            if (isLastLight)
            {
                lastLightContactName = name;
                lastLightContactRole = role;
                Anchor(role.rectTransform, new Vector2(.06f,.25f), new Vector2(.94f,.40f));
                role.enableAutoSizing = true;
                role.fontSizeMin = 22f;
                role.fontSizeMax = 35f;
                Anchor(name.rectTransform, new Vector2(.06f,.145f), new Vector2(.94f,.275f));
                name.enableAutoSizing = true;
                name.fontSizeMin = 24f;
                name.fontSizeMax = 44f;
            }
            Image dialogue = CreatePanel(conversationPanel.transform, "Dialogue", Panel, Cyan);
            Anchor(dialogue.rectTransform, new Vector2(isLastLight ? .327f : .335f,cardBottom), new Vector2(.965f,cardTop));
            RectTransform viewport = CreateRect(dialogue.transform, "DialogueViewport");
            Anchor(viewport, new Vector2(.045f,.48f), new Vector2(.955f,.94f));
            viewport.gameObject.AddComponent<RectMask2D>();
            Image hitArea = viewport.gameObject.AddComponent<Image>();
            hitArea.color = Color.clear;
            dialogueText = CreateText(viewport, "DialogueText", "", 34f,
                FontStyles.Normal, TextAlignmentOptions.TopLeft, Ivory);
            RectTransform body = dialogueText.rectTransform;
            body.anchorMin = new Vector2(0f,1f); body.anchorMax = Vector2.one;
            body.pivot = new Vector2(.5f,1f); body.anchoredPosition = Vector2.zero; body.sizeDelta = Vector2.zero;
            dialogueText.fontSize = 34f; dialogueText.enableAutoSizing = false;
            dialogueText.overflowMode = TextOverflowModes.Overflow;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            dialogueScroll = viewport.gameObject.AddComponent<ScrollRect>();
            dialogueScroll.viewport = viewport; dialogueScroll.content = body;
            dialogueScroll.horizontal = false; dialogueScroll.movementType = ScrollRect.MovementType.Clamped;
            for (int i = 0; i < (isLastLight ? 4 : 3); i++)
            {
                Button choice = CreateButton(dialogue.transform, "DialogueChoice_" + i, "", () => { }, Cyan);
                Anchor(choice.image.rectTransform, new Vector2(.045f,.32f - i * .14f), new Vector2(.955f,.44f - i * .14f));
                TMP_Text label = choice.GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = false; label.fontSize = 30f;
                dialogueChoices.Add(choice);
            }
            DLWStationNpcDialogueTemplate.Apply((RectTransform)conversationPanel.transform, owner, dialogue,
                portraitArea, name, role, dialogueText, dialogueChoices.ToArray());
            conversationPanel.SetActive(false);
        }

        private void ShowDialogue(string nodeId)
        {
            Conversation conversation = activeLastLightContact == LastLightContact.Fox ? foxConversation :
                activeLastLightContact == LastLightContact.Bobo ? boboConversation :
                activeLastLightContact == LastLightContact.Orhan ? orhanConversation : ownerConversation;
            DialogueNode[] nodes = conversation?.nodes;
            DialogueNode node = nodes == null ? null : Array.Find(nodes, item => item != null && item.id == nodeId);
            string prefix = LastLightContactPrefix();
            dialogueText.text = isLastLight ? GameLocalization.Text(node == null ? "dlw.lastlight.dialogue_unavailable" : prefix + node.id)
                : node?.text ?? "Сейчас хозяин не может поговорить. Загляните позже.";
            int choiceCount = Mathf.Min(dialogueChoices.Count, node?.choices?.Length ?? 0);
            int oldSignIndex = isLastLight && activeLastLightContact == LastLightContact.Illar && nodeId == "greeting" && DLWMissingChildQuest.OldSignStage == 1
                && choiceCount < dialogueChoices.Count ? choiceCount++ : -1;
            if (isLastLight)
                Anchor(dialogueScroll.viewport, new Vector2(.045f,.10f + choiceCount * .135f), new Vector2(.955f,.94f));
            Canvas.ForceUpdateCanvases();
            dialogueScroll.StopMovement(); dialogueScroll.verticalNormalizedPosition = 1f;
            for (int i = 0; i < dialogueChoices.Count; i++)
            {
                DialogueChoice choice = node?.choices != null && i < node.choices.Length ? node.choices[i] : null;
                bool oldSign = i == oldSignIndex;
                Button button = dialogueChoices[i];
                button.gameObject.SetActive(choice != null || oldSign);
                button.onClick.RemoveAllListeners();
                if (choice == null && !oldSign) continue;
                SetButtonLabel(button, oldSign ? GameLocalization.Text("dlw.slums.old_sign.title") :
                    isLastLight ? GameLocalization.Text(choice.target == "greeting"
                    ? "dlw.lastlight.back" : prefix + "ask_" + choice.target) : choice.label);
                if (isLastLight)
                {
                    var rect = button.image.rectTransform;
                    var label = button.GetComponentInChildren<TMP_Text>();
                    label.enableAutoSizing = false;
                    label.fontSize = 34f;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    float available = ((RectTransform)rect.parent).rect.width;
                    float preferred = label.GetPreferredValues(label.text, float.PositiveInfinity, float.PositiveInfinity).x + 72f;
                    float width = available > 0f ? Mathf.Min(.91f, Mathf.Max(168f, preferred) / available) : .91f;
                    label.enableAutoSizing = available > 0f && preferred > available * .91f;
                    label.fontSizeMin = 24f;
                    label.fontSizeMax = 34f;
                    float bottom = .045f + (choiceCount - i - 1) * .135f;
                    Anchor(rect, new Vector2(.5f - width * .5f,bottom), new Vector2(.5f + width * .5f,bottom + .115f));
                    if (DLWStationNpcDialogueTemplate.Supports(rect))
                        Anchor(rect,new Vector2(.045f,bottom),new Vector2(.955f,bottom+.115f));
                }
                DLWStationNpcDialogueTemplate.ApplyChoice(button,oldSign ? "!" : "");
                if (oldSign) button.onClick.AddListener(OpenOldSignAtTavern);
                else button.onClick.AddListener(() => ShowDialogue(choice.target));
            }
            conversationPanel.GetComponent<DLWSlumsDialogueStandard>()?.RefreshPresentation();
        }

        private void BuildShipSelector(RectTransform parent)
        {
            Image shade = CreatePanel(parent, "ShipSelector", new Color(0.004f, 0.012f, 0.02f, 0.995f), Gold);
            Anchor(shade.rectTransform, new Vector2(0.17f, 0.12f), new Vector2(0.83f, 0.88f));
            shipSelector = shade.rectTransform;
            selectorTitle = CreateText(shipSelector, "SelectorTitle", "ВЫБЕРИТЕ КОРАБЛЬ", 25f,
                FontStyles.Bold, TextAlignmentOptions.Center, Ivory);
            Anchor(selectorTitle.rectTransform, new Vector2(0.06f, 0.86f), new Vector2(0.94f, 0.96f));
            shipList = CreateRect(shipSelector, "AvailableShips");
            Anchor(shipList, new Vector2(0.07f, 0.25f), new Vector2(0.93f, 0.82f));
            confirmShip = CreateButton(shipSelector, "ConfirmAssignment", "ПОДТВЕРДИТЬ НАЗНАЧЕНИЕ",
                ConfirmHire, Green);
            Anchor(confirmShip.image.rectTransform, new Vector2(0.18f, 0.08f), new Vector2(0.62f, 0.19f));
            confirmShip.interactable = false;
            Button cancel = CreateButton(shipSelector, "CancelAssignment", "ОТМЕНА", CloseShipSelector, Red);
            Anchor(cancel.image.rectTransform, new Vector2(0.66f, 0.08f), new Vector2(0.86f, 0.19f));
            shipSelector.gameObject.SetActive(false);
        }

        private void OpenWindow() => DockAtTavern(openOldSign: false);

        private void OpenOldSignAtTavern()
        {
            world.GetComponent<DLWMissingChildQuest>()?.OpenOldSign((RectTransform)window.transform,
                DLWMissingChildQuest.OldSignBuyerStation, () => ShowDialogue("greeting"));
        }

        private void DockAtTavern(bool openOldSign)
        {
            if (window == null || requestInFlight) return;
            RectTransform player = capsule != null ? capsule.transform as RectTransform : null;
            if (player == null || (player.anchoredPosition - (Vector2)world.InverseTransformPoint(tavern.position)).sqrMagnitude >
                InteractionDistance * InteractionDistance) return;
            entry = DLWStationEntryRuntime.Get(tavern);
            entry.Begin(capsule, tavern, world, mapButton, () =>
            {
                OpenDockedWindow();
                if (openOldSign)
                {
                    OpenLastLightContact(LastLightContact.Illar);
                    OpenOldSignAtTavern();
                }
            }, () => {
                if (restoreWindow != null) restoreWindow.gameObject.SetActive(false);
                if (window != null) window.SetActive(false);
                if (serviceRefreshRoutine != null) StopCoroutine(serviceRefreshRoutine);
                serviceRefreshRoutine = null;
                SceneMusicController.SetTavernMusic(this, false);
            });
        }

        internal static bool TryRestoreFromServer(DLWPlayerCapsuleController player, Vector2 position)
        {
            if (player == null || player.gameObject.scene.name != "DLW_ResidentialDistrict" ||
                !DLWOnlineWorldRuntime.CanUseServerWorld || DLWOnlineWorldRuntime.IsObservingContract ||
                !DLWOnlineCharacterRosterService.TryGetActive(out var character) || character.isBusy ||
                character.sceneName != player.gameObject.scene.name) return false;
            var playerRect = player.transform as RectTransform;
            if (playerRect == null || playerRect.parent == null) return false;
            foreach (var runtime in FindObjectsByType<DLWCrewTavernRuntime>())
            {
                if (runtime.terminalRecruitment || runtime.tavern == null || runtime.window == null ||
                    runtime.restoreWindow == null || runtime.gameObject.scene != player.gameObject.scene) continue;
                Vector2 center = playerRect.parent.InverseTransformPoint(runtime.tavern.position);
                if ((position - center).sqrMagnitude > 32f * 32f) continue;
                runtime.entry = DLWStationEntryRuntime.Get(runtime.tavern);
                if (runtime.entry.IsDockedFor(player)) return true;
                runtime.capsule = player;
                return runtime.entry.Begin(player, runtime.tavern, runtime.world, runtime.mapButton,
                    runtime.RestoreInsideTavern, runtime.DismissRestoredTavern, true);
            }
            return false;
        }

        private void RestoreInsideTavern()
        {
            services = null;
            if (isLastLight) ShowLastLightMenu();
            else SelectTab(0);
            window.SetActive(false);
            entry.SetWindowMinimized(true);
            restoreWindow.gameObject.SetActive(true);
            SceneMusicController.SetTavernMusic(this, true);
        }

        private void DismissRestoredTavern()
        {
            if (window != null) window.SetActive(false);
            if (restoreWindow != null) restoreWindow.gameObject.SetActive(false);
            if (serviceRefreshRoutine != null) StopCoroutine(serviceRefreshRoutine);
            serviceRefreshRoutine = null;
            SceneMusicController.SetTavernMusic(this, false);
        }

        private void OpenDockedWindow()
        {
            restoreWindow.gameObject.SetActive(false);
            capsule.HoldPosition();
            capsule.enabled = false;
            if (zoom != null) zoom.enabled = false;
            if (transit != null) transit.enabled = false;
            if (mapButton != null) mapButton.interactable = false;
            window.SetActive(true);
            SceneMusicController.SetTavernMusic(this, true);
            window.transform.SetAsLastSibling();
            proximityButton.SetActive(false);
            notice.color = Gold;
            notice.text = "СИНХРОНИЗАЦИЯ С ONLINE-МИРОМ...";
            if (!isLastLight) StartCoroutine(LoadState());
            services = null;
            if (isLastLight) ShowLastLightMenu();
            else SelectTab(0);
            if (serviceRefreshRoutine != null) StopCoroutine(serviceRefreshRoutine);
            serviceRefreshRoutine = StartCoroutine(RefreshServiceLoop());
        }

        private void MinimizeWindow()
        {
            if (mealOverlay != null && mealOverlay.activeInHierarchy) return;
            if (requestInFlight || serviceStartInFlight || symbiGridVenue?.IsJoining == true ||
                entry == null || !entry.Docked) return;
            HideMealOverlay();
            window.SetActive(false);
            if (serviceRefreshRoutine != null) StopCoroutine(serviceRefreshRoutine);
            serviceRefreshRoutine = null; serviceRequestInFlight = false;
            entry.SetWindowMinimized(true);
            restoreWindow.gameObject.SetActive(true);
            restoreWindow.transform.SetAsLastSibling();
        }

        private void RestoreWindow()
        {
            if (entry == null || !entry.Docked) { restoreWindow.gameObject.SetActive(false); return; }
            entry.SetWindowMinimized(false);
            restoreWindow.gameObject.SetActive(false);
            window.SetActive(true); window.transform.SetAsLastSibling();
            if (selectedTab == 5) cookingDuty.RefreshEmbedded();
            if (serviceRefreshRoutine != null) StopCoroutine(serviceRefreshRoutine);
            serviceRefreshRoutine = StartCoroutine(RefreshServiceLoop());
            if (!requestInFlight) StartCoroutine(LoadState());
        }

        private void CloseWindow()
        {
            if (mealOverlay != null && mealOverlay.activeInHierarchy) return;
            if (requestInFlight || serviceStartInFlight || symbiGridVenue?.IsJoining == true) return;
            if (terminalRecruitment) { HideTerminal(true); return; }
            ++serviceActionGeneration;
            waitingForRationStock = false;
            restoreWindow.gameObject.SetActive(false);
            if (serviceRefreshRoutine != null) StopCoroutine(serviceRefreshRoutine);
            serviceRefreshRoutine = null;
            serviceRequestInFlight = false;
            CloseShipSelector();
            HideMealOverlay();
            if (window != null) window.SetActive(false);
            SceneMusicController.SetTavernMusic(this, false);
            if (entry == null || !entry.Exit()) RestoreControls();
        }

        private void RestoreControls()
        {
            if (entry != null) { entry.Cancel(); return; }
            if (capsule != null)
            {
                capsule.HoldPosition();
                capsule.enabled = true;
            }
            if (zoom != null) zoom.enabled = true;
            if (transit != null) transit.enabled = true;
            if (mapButton != null) mapButton.interactable = true;
        }

        private IEnumerator LoadState()
        {
            // Reconcile uncertain mutations even when the hired offer has disappeared.
            if (!string.IsNullOrEmpty(pendingHireTransaction)) yield return HireCaptain();
            if (!string.IsNullOrEmpty(pendingRefreshTransaction)) yield return RefreshCandidatesRequest();
            requestInFlight = true;
            RequestBase payload = new RequestBase
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId
            };
            yield return Send(RecruitmentPath("state"), JsonUtility.ToJson(payload), response => current = response);
            requestInFlight = false;
            RefreshCards();
            if (!string.IsNullOrEmpty(pendingHireTransaction) && selectedTab == 0)
            { notice.color = Red; notice.text = "НАЙМ НЕ ПОДТВЕРЖДЁН · ЗАКРОЙТЕ И ОТКРОЙТЕ ОКНО НАЙМА ДЛЯ ПОВТОРА"; }
        }

        private void RefreshCandidates()
        {
            if (requestInFlight || !string.IsNullOrEmpty(pendingHireTransaction)) return;
            StartCoroutine(RefreshCandidatesRequest());
        }

        private IEnumerator RefreshCandidatesRequest()
        {
            requestInFlight = true;
            RefreshCards();
            if (string.IsNullOrEmpty(pendingRefreshTransaction))
            {
                pendingRefreshTransaction = Guid.NewGuid().ToString("N");
                pendingRefreshRevision = current?.roster?.revision ?? 0;
            }
            TavernResponse result = null;
            yield return Send(RecruitmentPath("refresh"), JsonUtility.ToJson(new HireRequest {
                token = ProfileService.GetCurrentSessionToken(), connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                expectedRevision = pendingRefreshRevision, transactionId = pendingRefreshTransaction
            }), response => result = response);
            requestInFlight = false;
            if (result.success || (result.httpStatus >= 400 && result.httpStatus < 500)) pendingRefreshTransaction = null;
            if (result.success) current = result;
            RefreshCards();
            if (!result.success && selectedTab == 0) { notice.color = Red; notice.text = TranslateError(result.error); }
            if (result.httpStatus == 409) yield return LoadState();
            if (!result.success && selectedTab == 0) { notice.color = Red; notice.text = TranslateError(result.error); }
        }

        private void RefreshCards()
        {
            if (selectedTab != 0) return;
            refreshCandidates.interactable = !requestInFlight && string.IsNullOrEmpty(pendingHireTransaction) && current?.roster != null;
            CaptainDto[] captains = current?.roster?.captains;
            if (current == null || !current.success || captains == null)
            {
                notice.color = Red;
                notice.text = TranslateError(current?.error);
                for (int i = 0; i < cards.Count; i++) cards[i].Hire.interactable = false;
                return;
            }
            notice.color = Gold;
            HousingDto housing = current.housing;
            notice.text = housing != null && housing.hasHive
                ? "ЖИЛЫЕ МЕСТА В СОТЕ: " + housing.occupiedSlots + "/" + housing.occupantSlots
                : "СНАЧАЛА ПОЛУЧИТЕ ЖИЛУЮ СОТУ В СЕКТОРЕ 12";
            if (current.salaryDebtSolars > 0) notice.text += " · ДОЛГ ПО ЗАРПЛАТЕ: " + current.salaryDebtSolars + " SOL";
            for (int i = 0; i < cards.Count; i++)
            {
                CaptainDto captain = i < captains.Length ? captains[i] : null;
                CaptainCard view = cards[i];
                bool changed = view.Captain?.captainId != captain?.captainId;
                view.Captain = captain;
                if (captain == null)
                {
                    ClearCandidateDetails(view);
                    view.Text.text = "МЕСТО СВОБОДНО";
                    view.Heading.text = "НЕТ КАНДИДАТА";
                    view.Price.text = "";
                    view.Portrait.enabled = view.Background.enabled = view.Frame.enabled = false;
                    view.Hire.interactable = false;
                    continue;
                }
                view.Heading.text = captain.name + "\n<color=#EEF2E8>" + captain.title + "</color>" +
                    (captain.age > 0 ? "\n<color=#8BD5E3>Возраст: " + captain.age + "</color>" : "");
                view.Text.text = string.IsNullOrWhiteSpace(captain.biography) ? captain.trait : captain.biography;
                RenderCandidateDetails(view, captain);
                view.Price.text = "Зарплата: " + captain.hourlySalarySolars + " SOL/ч · включая офлайн";
                if (changed)
                {
                    SetAvatarLayer(view.Portrait, ProfileAvatarBuilderCatalog.GetPortraitSprite(captain.portraitId));
                    SetAvatarLayer(view.Background, ProfileAvatarBuilderCatalog.GetBackgroundSprite(captain.backgroundId));
                    SetAvatarLayer(view.Frame, ProfileAvatarBuilderCatalog.GetFrameSprite(captain.frameId));
                    Canvas.ForceUpdateCanvases(); view.Scroll.StopMovement(); view.Scroll.verticalNormalizedPosition = 1f;
                }
                bool retry = !string.IsNullOrEmpty(pendingHireTransaction) && pendingHireCaptain == captain.captainId;
                view.Hire.interactable = !requestInFlight && string.IsNullOrEmpty(pendingRefreshTransaction) &&
                    (string.IsNullOrEmpty(pendingHireTransaction) || retry) && !captain.hired && housing != null && housing.freeSlots > 0;
                SetButtonLabel(view.Hire, retry ? "ПОВТОРИТЬ НАЙМ" : "НАНЯТЬ · " + captain.hirePriceSolars + " SOL");
            }
        }

        private static void ClearCandidateDetails(CaptainCard view)
        {
            for (int i = view.Details.childCount - 1; i >= 0; i--)
            {
                Transform child = view.Details.GetChild(i);
                if (child == view.Text.transform) continue;
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private static TMP_Text CandidateDetailText(RectTransform parent, string name, string value, Color color)
        {
            TMP_Text text = CreateText(parent, name, value, 24f, FontStyles.Normal, TextAlignmentOptions.TopLeft, color);
            text.fontSize = 24f;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private static void RenderCandidateDetails(CaptainCard view, CaptainDto captain)
        {
            ClearCandidateDetails(view);
            string skillId = captain.recruitmentRole == "specialist" ? captain.primarySkillId : "piloting";
            float mastery = captain.recruitmentRole == "specialist" ? captain.primarySkillMastery : captain.pilotingMastery;
            CandidateDetailText(view.Details, "PrimaryQualification", DLWCharacterAptitudePresentation.SkillName(skillId) + " · " +
                mastery.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), Cyan);
            var aptitudes = captain.aptitudes;
            if (aptitudes == null || aptitudes.version != 1)
                CandidateDetailText(view.Details, "AptitudesUnavailable", "Склонности: данные недоступны", Ivory);
            else
            {
                int count = 0;
                var seen = new HashSet<string>();
                foreach (var aptitude in aptitudes.entries ?? Array.Empty<DLWCharacterAptitudeEntry>())
                {
                    if (aptitude == null || string.IsNullOrEmpty(aptitude.skillId) || !seen.Add(aptitude.skillId)) continue;
                    if (count++ >= 3) break;
                    RectTransform row = CreateRect(view.Details, "Aptitude_" + aptitude.skillId);
                    row.gameObject.AddComponent<LayoutElement>().preferredHeight = 74f;
                    Color color = DLWCharacterAptitudePresentation.TierColor(aptitude.tier);
                    var icon = DLWPhoneHudStyle.Icon(row, DLWCharacterAptitudePresentation.IconKey(aptitude.tier), color, 28f, 2f);
                    icon.raycastTarget = false;
                    TMP_Text label = CreateText(row, "SkillAndBonus",
                        DLWCharacterAptitudePresentation.SkillName(aptitude.skillId) + "\n" +
                        DLWCharacterAptitudePresentation.TierName(aptitude.tier) + " · +" + aptitude.bonusPercent + "% опыта",
                        24f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft, color);
                    Anchor(label.rectTransform, new Vector2(0f,0f), Vector2.one);
                    label.rectTransform.offsetMin = new Vector2(40f, 0f);
                    label.rectTransform.offsetMax = new Vector2(-3f, 0f);
                    label.enableAutoSizing = true; label.fontSizeMin = 18f; label.fontSizeMax = 24f;
                }
                if (count == 0) CandidateDetailText(view.Details, "NoAptitudes", "Нет выраженных склонностей", Ivory);
            }
            if (captain.hireBasePriceSolars > 0 && captain.hirePriceSolars > captain.hireBasePriceSolars && captain.aptitudePremiumSolars > 0)
                CandidateDetailText(view.Details, "HirePremium", "Найм: " + captain.hirePriceSolars + " SOL\n" +
                    "База " + captain.hireBasePriceSolars + " + склонности " + captain.aptitudePremiumSolars + " SOL", Gold);
            view.Text.transform.SetAsLastSibling();
        }

        private static void SetAvatarLayer(Image image, Sprite sprite)
        { image.sprite = sprite; image.enabled = sprite != null; }

        private void SelectCaptain(int index)
        {
            if (requestInFlight || index < 0 || index >= cards.Count) return;
            selectedCaptain = cards[index].Captain;
            if (selectedCaptain == null || selectedCaptain.hired) return;
            StartCoroutine(HireCaptain());
        }

        private void RebuildShipList()
        {
            for (int i = shipList.childCount - 1; i >= 0; i--) Destroy(shipList.GetChild(i).gameObject);
            DLWOnlinePlayerHangarSnapshot hangar = current?.playerHangar;
            int row = 0;
            if (hangar?.slots != null)
            {
                for (int i = 0; i < hangar.slots.Length; i++)
                {
                    DLWOnlinePlayerShipSlotSnapshot slot = hangar.slots[i];
                    if (slot == null || slot.health <= 0 || !string.IsNullOrWhiteSpace(slot.captainId) ||
                        slot.instanceId == hangar.activeShipInstanceId) continue;
                    Button button = CreateButton(shipList, "Ship_" + slot.slotIndex,
                        ShipName(slot.definitionId) + "  ·  " + PortName(slot.dockedLocationId),
                        () => ChooseShip(slot.instanceId), Cyan);
                    button.image.rectTransform.anchorMin = new Vector2(0f, 1f);
                    button.image.rectTransform.anchorMax = new Vector2(1f, 1f);
                    button.image.rectTransform.pivot = new Vector2(0.5f, 1f);
                    button.image.rectTransform.anchoredPosition = new Vector2(0f, -row * 104f);
                    button.image.rectTransform.sizeDelta = new Vector2(0f, 86f);
                    row++;
                }
            }
            if (row == 0)
            {
                TMP_Text empty = CreateText(shipList, "NoShips", "НЕТ СВОБОДНЫХ КОРАБЛЕЙ НА СТОЯНКАХ",
                    19f, FontStyles.Bold, TextAlignmentOptions.Center, Red);
                Stretch(empty.rectTransform);
            }
            confirmShip.interactable = false;
        }

        private void ChooseShip(string instanceId)
        {
            selectedShipInstanceId = instanceId ?? string.Empty;
            confirmShip.interactable = !string.IsNullOrWhiteSpace(selectedShipInstanceId);
            Button[] buttons = shipList.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].image.color = buttons[i].name.EndsWith(FindSlotIndex(instanceId).ToString(), StringComparison.Ordinal)
                    ? new Color(.78f, 1f, .9f, 1f) : new Color(.82f, .9f, .94f, 1f);
        }

        private int FindSlotIndex(string instanceId)
        {
            DLWOnlinePlayerShipSlotSnapshot[] slots = current?.playerHangar?.slots;
            if (slots == null) return -1;
            for (int i = 0; i < slots.Length; i++) if (slots[i]?.instanceId == instanceId) return slots[i].slotIndex;
            return -1;
        }

        private void ConfirmHire()
        {
            if (requestInFlight || selectedCaptain == null) return;
            StartCoroutine(HireCaptain());
        }

        private IEnumerator HireCaptain()
        {
            requestInFlight = true;
            if (string.IsNullOrEmpty(pendingHireTransaction))
            {
                pendingHireTransaction = Guid.NewGuid().ToString("N");
                pendingHireCaptain = selectedCaptain.captainId;
                pendingHireRevision = current?.roster?.revision ?? 0;
            }
            RefreshCards();
            if (confirmShip != null) confirmShip.interactable = false;
            notice.color = Gold;
            notice.text = "РЕГИСТРАЦИЯ КОНТРАКТА · ПЕРСОНАЖ НАПРАВЛЯЕТСЯ В СОТЫ...";
            HireRequest payload = new HireRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                captainId = pendingHireCaptain,
                expectedRevision = pendingHireRevision,
                transactionId = pendingHireTransaction
            };
            TavernResponse response = null;
            yield return Send(RecruitmentPath("hire"), JsonUtility.ToJson(payload), value => response = value);
            requestInFlight = false;
            if (response.success || (response.httpStatus >= 400 && response.httpStatus < 500)) pendingHireTransaction = null;
            RefreshCards();
            if (response != null && response.success)
            {
                string hiredCaptainName = selectedCaptain != null ? selectedCaptain.name : "Персонаж";
                current = response;
                CloseShipSelector();
                RefreshCards();
                if (selectedTab == 0)
                {
                    notice.color = Green;
                    notice.text = hiredCaptainName + " принят в род. Капсула направлена в жилые соты.";
                }
            }
            else
            {
                if (selectedTab == 0)
                {
                    notice.color = Red;
                    notice.text = TranslateError(response?.error);
                }
                if (confirmShip != null) confirmShip.interactable = true;
            }
            if (response.httpStatus == 409) yield return LoadState();
            if (!response.success && selectedTab == 0) { notice.color = Red; notice.text = TranslateError(response.error); }
        }

        private IEnumerator Send(string path, string json, Action<TavernResponse> completed)
        {
            string requestSession = ProfileService.GetCurrentSessionToken();
            string requestCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            byte[] body = Encoding.UTF8.GetBytes(json ?? "{}");
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, path), "POST");
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, ProfileService.GetCurrentSessionToken());
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout = 12;
            yield return request.SendWebRequest();
            if (requestSession != ProfileService.GetCurrentSessionToken() ||
                requestCharacter != DLWOnlineCharacterRosterService.ActiveCharacterId)
            {
                if (requestSession != ProfileService.GetCurrentSessionToken())
                { pendingHireTransaction = pendingRefreshTransaction = pendingHireCaptain = null; current = null; }
                completed?.Invoke(new TavernResponse { success = false, error = "recruitment-context-changed" });
                yield break;
            }
            TavernResponse response = null;
            if (!string.IsNullOrWhiteSpace(request.downloadHandler.text))
            {
                try { response = JsonUtility.FromJson<TavernResponse>(request.downloadHandler.text); }
                catch (Exception exception) { Debug.LogWarning("[DynastyLegacy] Crew tavern response parse failed: " + exception.Message); }
            }
            if (response == null) response = new TavernResponse { success = false, error = request.error };
            response.httpStatus = request.responseCode;
            completed?.Invoke(response);
        }

        private void CloseShipSelector()
        {
            if (shipSelector != null) shipSelector.gameObject.SetActive(false);
            selectedCaptain = null;
            selectedShipInstanceId = string.Empty;
        }

        private static string ShipName(string definitionId)
        {
            DLWPlayerShipDefinition definition = DLWPlayerShipCatalog.Find(definitionId);
            return definition != null ? definition.DisplayName : "НЕИЗВЕСТНЫЙ КОРАБЛЬ";
        }

        private static string PortName(string locationId)
        {
            return string.IsNullOrWhiteSpace(locationId) || locationId == "20"
                ? "СТОЛИЧНЫЙ КОСМОПОРТ · №20"
                : "СТОЯНКА · СЕКТОР №" + locationId;
        }

        private static string TranslateError(string error)
        {
            if (string.IsNullOrWhiteSpace(error)) return "СЕРВЕР ТАВЕРНЫ НЕДОСТУПЕН";
            if (error.Contains("too far")) return "ПОДЛЕТИТЕ БЛИЖЕ К ТАВЕРНЕ";
            if (error.Contains("already hired")) return "ЭТОТ ПЕРСОНАЖ УЖЕ НАНЯТ";
            if (error.Contains("Not enough SOL", StringComparison.OrdinalIgnoreCase)) return "НЕДОСТАТОЧНО SOL · ПРОВЕРЬТЕ БАЛАНС И ДОЛГ ПО ЗАРПЛАТЕ";
            if (error.Contains("Candidate", StringComparison.OrdinalIgnoreCase)) return "КАНДИДАТЫ ИЗМЕНИЛИСЬ · СПИСОК ОБНОВЛЁН, ВЫБЕРИТЕ ЗАНОВО";
            if (error.Contains("timeout", StringComparison.OrdinalIgnoreCase) || error.Contains("connect", StringComparison.OrdinalIgnoreCase))
                return "СЕРВЕР НЕ ОТВЕТИЛ · ПОВТОРИТЕ ЗАПРОС";
            if (error.Contains("Residential hive", StringComparison.OrdinalIgnoreCase)) return "СНАЧАЛА ПОЛУЧИТЕ ЖИЛУЮ СОТУ";
            if (error.Contains("No free residential", StringComparison.OrdinalIgnoreCase)) return "В ЖИЛЫХ СОТАХ НЕТ СВОБОДНОГО МЕСТА";
            return error.ToUpperInvariant();
        }

        private static RectTransform CreateRect(Transform parent, string name)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.color = color;
            return image;
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color border)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(2f, -2f);
            DLWPhoneHudStyle.GlassPanel(panel, 34f); return panel;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size,
            FontStyles style, TextAlignmentOptions alignment, Color color)
        {
            TextMeshProUGUI text = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.transform.SetParent(parent, false);
            text.text = value;
            text.fontSize = Mathf.Max(32f, size);
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            if (name == "CaptainDetails" || name == "Details" || name == "List" || name == "Summary" ||
                name == "Description" || name == "Checklist" || name == "Text" || name == "Notice" || name == "Hint" || name == "Status")
                DLWPhoneHudStyle.ReadingText(text);
            return text;
        }


        private static Button CreateButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action, Color accent)
        {
            Image image = CreatePanel(parent, name, new Color(0.035f, 0.13f, 0.15f, 1f), accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image; DLWPhoneHudStyle.StationButton(button);
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, 18f, FontStyles.Bold,
                TextAlignmentOptions.Center, Ivory);
            Stretch(text.rectTransform, new Vector2(8f, 4f), new Vector2(-8f, -4f));
            return button;
        }

        private static Image AddPaymentIcon(Button button, string resourcePath, float left, float right, float textLeft)
        {
            var image = CreateImage(button.transform, "PaymentIcon", Color.white);
            image.sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            image.preserveAspect = true;
            image.raycastTarget = false;
            Anchor(image.rectTransform, new Vector2(left,.12f), new Vector2(right,.88f));
            image.gameObject.SetActive(image.sprite != null);
            if (image.sprite != null)
            {
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                Anchor(label.rectTransform, new Vector2(textLeft,.08f), new Vector2(.95f,.92f));
                label.alignment = TextAlignmentOptions.MidlineLeft;
            }
            return image;
        }

        private static void SetPaymentIconVisible(Button button, Image icon, bool visible)
        {
            icon.gameObject.SetActive(visible);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            Anchor(label.rectTransform, new Vector2(visible ? .47f : .04f,.08f), new Vector2(.96f,.92f));
            label.alignment = visible ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
        }

        private static void SetButtonLabel(Button button, string value)
        {
            TMP_Text text = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (text != null) text.text = value;
        }

        private static void Anchor(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2? min = null, Vector2? max = null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = min ?? Vector2.zero;
            rect.offsetMax = max ?? Vector2.zero;
        }
    }

    internal static class DLWOnlineCaptainEscortRegistry
    {
        private const string CapsuleResource = "DynastyLegacy/dlw_player_emergency_capsule_v2";
        private static readonly Dictionary<string, CaptainView> Views = new Dictionary<string, CaptainView>();
        private static readonly HashSet<string> SnapshotIds = new HashSet<string>();
        private static int sceneHandle = -1;

        internal static void BeginSnapshot()
        {
            int activeHandle = SceneManager.GetActiveScene().GetHashCode();
            if (sceneHandle != activeHandle)
            {
                foreach (CaptainView view in Views.Values)
                    if (view != null) UnityEngine.Object.Destroy(view.gameObject);
                Views.Clear();
                sceneHandle = activeHandle;
            }
            SnapshotIds.Clear();
        }

        internal static void Apply(string entityId, string captainName, string shipDefinitionId,
            string visualMode, string status, string previousLocationId, string nextLocationId,
            long routeStartedUnix, long routeEndsUnix,
            float routeStartX, float routeStartY, float routeEndX, float routeEndY,
            float x, float y, float angle,
            float health, float maximumHealth, int formationSlot, bool isOwner, string movementMode)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            SnapshotIds.Add(entityId);
            if (!Views.TryGetValue(entityId, out CaptainView view) || view == null)
            {
                RectTransform world = FindWorldRoot();
                if (world == null) return;
                RectTransform root = new GameObject("CaptainEscort_" + entityId, typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(world, false);
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
                root.sizeDelta = new Vector2(64f, 100f);
                Image body = new GameObject("Body", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                body.transform.SetParent(root, false);
                body.rectTransform.anchorMin = Vector2.zero;
                body.rectTransform.anchorMax = Vector2.one;
                body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;
                body.preserveAspect = true;
                body.raycastTarget = false;
                TextMeshProUGUI label = new GameObject("CaptainName", typeof(RectTransform), typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
                MainLobbyButtonStyle.ApplyFont(label);
                label.transform.SetParent(root, false);
                label.fontSize = 15f;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.color = new Color(0.95f, 0.72f, 0.24f, 1f);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                label.rectTransform.pivot = new Vector2(0.5f, 1f);
                label.rectTransform.anchoredPosition = new Vector2(0f, -8f);
                label.rectTransform.sizeDelta = new Vector2(360f, 46f);
                view = root.gameObject.AddComponent<CaptainView>();
                view.Configure(root, body, label);
                Views[entityId] = view;
            }

            bool ship = string.Equals(visualMode, "ship", StringComparison.Ordinal);
            DLWPlayerShipDefinition definition = ship ? DLWPlayerShipCatalog.Find(shipDefinitionId) : null;
            Sprite sprite = definition != null ? global::DownloadedResources.Load<Sprite>(definition.SpriteResourcePath) : global::DownloadedResources.Load<Sprite>(CapsuleResource);
            Vector2 size = definition != null ? definition.WorldSize : new Vector2(64f, 100f);
            Vector2 target = ResolveTarget(view.World, status, previousLocationId,
                nextLocationId, routeStartedUnix, routeEndsUnix,
                new Vector2(routeStartX, routeStartY), new Vector2(routeEndX, routeEndY),
                new Vector2(x, y));
            float targetAngle = angle;
            Vector2 travel = target - view.Root.anchoredPosition;
            if (travel.sqrMagnitude > 16f && status != "following_owner")
                targetAngle = Mathf.Atan2(travel.y, travel.x) * Mathf.Rad2Deg - 90f;
            view.Apply(sprite, size, captainName, ship, status, target, targetAngle, health, maximumHealth,
                formationSlot, isOwner, movementMode);
            if (isOwner)
                DLWFleetMovementModeControl.Observe(view.World, movementMode);
        }

        internal static void EndSnapshot()
        {
            List<string> stale = null;
            foreach (KeyValuePair<string, CaptainView> pair in Views)
            {
                if (SnapshotIds.Contains(pair.Key)) continue;
                stale ??= new List<string>();
                stale.Add(pair.Key);
            }
            if (stale == null) return;
            for (int i = 0; i < stale.Count; i++)
            {
                if (Views.TryGetValue(stale[i], out CaptainView view) && view != null)
                    UnityEngine.Object.Destroy(view.gameObject);
                Views.Remove(stale[i]);
            }
        }

        private static Vector2 ResolveTarget(RectTransform world, string status, string previousLocationId,
            string nextLocationId, long routeStartedUnix, long routeEndsUnix,
            Vector2 routeStart, Vector2 routeEnd, Vector2 fallback)
        {
            if (status == "transit_to_hive")
            {
                double hiveNow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
                float hiveDuration = Mathf.Max(0.1f, routeEndsUnix - routeStartedUnix);
                float hiveProgress = Mathf.Clamp01((float)((hiveNow - routeStartedUnix) / hiveDuration));
                return Vector2.Lerp(routeStart, routeEnd, Mathf.SmoothStep(0f, 1f, hiveProgress));
            }
            if (world == null || string.IsNullOrWhiteSpace(nextLocationId) || status == "following_owner" ||
                status == "waiting_owner" || status == "boarding_ship")
            {
                if (world != null && status == "arriving_owner")
                    return ResolveRing(world, previousLocationId, fallback);
                return fallback;
            }
            Vector2 start = ResolveRing(world, previousLocationId, Vector2.zero);
            Vector2 end = ResolveRing(world, nextLocationId, fallback);
            double now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
            float duration = Mathf.Max(0.1f, routeEndsUnix - routeStartedUnix);
            float progress = Mathf.Clamp01((float)((now - routeStartedUnix) / duration));
            return Vector2.Lerp(start, end, Mathf.SmoothStep(0f, 1f, progress));
        }

        private static Vector2 ResolveRing(RectTransform world, string locationId, Vector2 fallback)
        {
            if (string.IsNullOrWhiteSpace(locationId)) return fallback;
            string sceneName = string.Empty;
            if (DynastyOrbitCatalog.Capital.LocationId == locationId) sceneName = DynastyOrbitCatalog.Capital.SceneName;
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length && string.IsNullOrWhiteSpace(sceneName); i++)
                if (DynastyOrbitCatalog.Nodes[i].LocationId == locationId) sceneName = DynastyOrbitCatalog.Nodes[i].SceneName;
            for (int i = 0; i < DynastyOrbitCatalog.FrontierNodes.Length && string.IsNullOrWhiteSpace(sceneName); i++)
                if (DynastyOrbitCatalog.FrontierNodes[i].LocationId == locationId) sceneName = DynastyOrbitCatalog.FrontierNodes[i].SceneName;
            if (string.IsNullOrWhiteSpace(sceneName)) return fallback;
            RectTransform ring = world.Find("TransitTo_" + sceneName) as RectTransform;
            return ring != null ? ring.anchoredPosition : fallback;
        }

        private static RectTransform FindWorldRoot()
        {
            RectTransform[] roots = Resources.FindObjectsOfTypeAll<RectTransform>();
            Scene active = SceneManager.GetActiveScene();
            for (int i = 0; i < roots.Length; i++)
                if (roots[i] != null && roots[i].name == "WorldObjects" && roots[i].gameObject.scene == active)
                    return roots[i];
            return null;
        }

        private sealed class CaptainView : MonoBehaviour
        {
            internal RectTransform Root { get; private set; }
            internal RectTransform World { get; private set; }
            private Image body;
            private TMP_Text label;
            private Vector2 targetPosition;
            private Vector2 estimatedVelocity;
            private float targetAngle;
            private float lastSampleAt;
            private string lastStatus = string.Empty;
            private bool hasSample;
            private DLWPlayerCapsuleController localPlayer;
            private Vector2 localFollowVelocity;
            private Vector2 previousPresentedPosition;
            private int formationSlot;
            private bool followsLocalPlayer;
            private bool formationMode;

            internal void Configure(RectTransform root, Image bodyImage, TMP_Text nameLabel)
            {
                Root = root;
                World = root.parent as RectTransform;
                body = bodyImage;
                label = nameLabel;
                targetPosition = root.anchoredPosition;
                previousPresentedPosition = root.anchoredPosition;
                localPlayer = World != null ? World.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
            }

            internal void Apply(Sprite sprite, Vector2 size, string captainName, bool ship, string status,
                Vector2 position, float angle, float health, float maximumHealth,
                int slot, bool isOwner, string movementMode)
            {
                float now = Time.unscaledTime;
                if (!hasSample)
                {
                    Root.anchoredPosition = position;
                    estimatedVelocity = Vector2.zero;
                    hasSample = true;
                }
                else
                {
                    float sampleInterval = Mathf.Max(0.05f, now - lastSampleAt);
                    Vector2 delta = position - targetPosition;
                    bool enteringLocalFollow = isOwner && ship &&
                        string.Equals(status, "following_owner", StringComparison.Ordinal);
                    bool discontinuity = delta.sqrMagnitude > 2500f * 2500f ||
                        !string.Equals(lastStatus, status, StringComparison.Ordinal);
                    if (discontinuity)
                    {
                        estimatedVelocity = Vector2.zero;
                        if (delta.sqrMagnitude > 2500f * 2500f && !enteringLocalFollow)
                            Root.anchoredPosition = position;
                    }
                    else
                    {
                        Vector2 measuredVelocity = Vector2.ClampMagnitude(delta / sampleInterval, 1400f);
                        estimatedVelocity = Vector2.Lerp(estimatedVelocity, measuredVelocity, 0.72f);
                    }
                }
                Root.sizeDelta = size;
                body.sprite = sprite;
                body.color = Color.white;
                label.text = (ship ? "КАПИТАН · " : "КАПСУЛА · ") + (captainName ?? "").ToUpperInvariant();
                targetPosition = position;
                targetAngle = angle;
                lastSampleAt = now;
                lastStatus = status ?? string.Empty;
                formationSlot = Mathf.Max(0, slot);
                followsLocalPlayer = isOwner && ship && string.Equals(status, "following_owner", StringComparison.Ordinal);
                formationMode = followsLocalPlayer && string.Equals(movementMode, "formation", StringComparison.Ordinal);
                gameObject.SetActive(sprite != null && health > 0f && maximumHealth > 0f);
            }

            private void Update()
            {
                if (Root == null) return;
                float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (followsLocalPlayer)
                {
                    if (localPlayer == null)
                    {
                        localPlayer = World != null ? World.GetComponentInChildren<DLWPlayerCapsuleController>(true) : null;
                    }
                    if (localPlayer != null)
                    {
                        int place = formationSlot % 3;
                        float side = place == 0 ? -190f : place == 1 ? 190f : 0f;
                        float rear = place == 2 ? 520f : 340f;
                        if (formationMode)
                        {
                            if (Root.parent != localPlayer.transform)
                            {
                                Root.SetParent(localPlayer.transform, true);
                                localFollowVelocity = Vector2.zero;
                            }
                            Vector2 localTarget = new Vector2(side, -rear);
                            Root.anchoredPosition = Vector2.SmoothDamp(Root.anchoredPosition, localTarget,
                                ref localFollowVelocity, 0.14f, 1600f, deltaTime);
                            float localRotation = Mathf.LerpAngle(Root.localEulerAngles.z, 0f,
                                1f - Mathf.Exp(-10f * deltaTime));
                            Root.localRotation = Quaternion.Euler(0f, 0f, localRotation);
                            return;
                        }
                        if (Root.parent != World)
                        {
                            Root.SetParent(World, true);
                            localFollowVelocity = Vector2.zero;
                        }
                        float heading = (localPlayer.CurrentFacing + 90f) * Mathf.Deg2Rad;
                        Vector2 forward = new Vector2(Mathf.Cos(heading), Mathf.Sin(heading));
                        Vector2 right = new Vector2(forward.y, -forward.x);
                        Vector2 formationTarget = localPlayer.CurrentPosition - forward * rear + right * side;
                        previousPresentedPosition = Root.anchoredPosition;
                        Root.anchoredPosition = Vector2.SmoothDamp(Root.anchoredPosition, formationTarget,
                            ref localFollowVelocity, 0.24f, 1250f, deltaTime);
                        Vector2 presentedVelocity = Root.anchoredPosition - previousPresentedPosition;
                        if (presentedVelocity.sqrMagnitude > 0.04f)
                        {
                            float desiredAngle = Mathf.Atan2(presentedVelocity.y, presentedVelocity.x) * Mathf.Rad2Deg - 90f;
                            float rotationBlend = 1f - Mathf.Exp(-8f * deltaTime);
                            float localAngle = Mathf.LerpAngle(Root.localEulerAngles.z, desiredAngle, rotationBlend);
                            Root.localRotation = Quaternion.Euler(0f, 0f, localAngle);
                        }
                        return;
                    }
                }
                if (Root.parent != World && World != null)
                {
                    Root.SetParent(World, true);
                    localFollowVelocity = Vector2.zero;
                }
                float sampleAge = Mathf.Max(0f, Time.unscaledTime - lastSampleAt);
                float predictionTime = Mathf.Min(sampleAge, 0.55f);
                Vector2 predictedPosition = targetPosition + estimatedVelocity * predictionTime;
                if (sampleAge > 0.7f)
                    estimatedVelocity *= Mathf.Exp(-3.5f * deltaTime);
                float response = 1f - Mathf.Exp(-12f * deltaTime);
                Root.anchoredPosition = Vector2.Lerp(Root.anchoredPosition, predictedPosition, response);
                float angle = Mathf.LerpAngle(Root.localEulerAngles.z, targetAngle, response);
                Root.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFleetMovementModeControl : MonoBehaviour
    {
        private const string ModePath = "/dynasty/world/fleet/movement-mode";
        private static DLWFleetMovementModeControl current;
        private Button followButton;
        private Button formationButton;
        private TMP_Text followLabel;
        private TMP_Text formationLabel;
        private string activeMode = "follow";
        private bool requestInFlight;

        [Serializable] private sealed class ModeRequest
        {
            public string token;
            public string connectionId;
            public string movementMode;
        }

        [Serializable] private sealed class ModeResponse
        {
            public bool success;
            public string error;
            public string movementMode;
        }

        internal static void Observe(RectTransform world, string movementMode)
        {
            if (world == null) return;
            if (current == null)
            {
                RectTransform safeArea = world.parent != null ? world.parent.Find("SafeArea") as RectTransform : null;
                if (safeArea == null) return;
                RectTransform movementSlot = DLWUnifiedShipModesPanel.GetMovementSlot(safeArea);
                if (movementSlot == null) return;
                GameObject host = new GameObject("FleetMovementModes", typeof(RectTransform));
                RectTransform rect = host.GetComponent<RectTransform>();
                rect.SetParent(movementSlot, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                current = host.AddComponent<DLWFleetMovementModeControl>();
                current.Build(rect);
            }
            current.ApplyServerMode(movementMode);
        }

        private void Build(RectTransform root)
        {
            followButton = CreateModeButton(root, "FollowMode", "СЛЕДОВАТЬ", new Vector2(0f, 0f), out followLabel);
            formationButton = CreateModeButton(root, "FormationMode", "СТРОЙ", new Vector2(218f, 0f), out formationLabel);
            followButton.onClick.AddListener(() => RequestMode("follow"));
            formationButton.onClick.AddListener(() => RequestMode("formation"));
            RefreshVisuals();
        }

        private static Button CreateModeButton(RectTransform parent, string name, string caption,
            Vector2 position, out TMP_Text label)
        {
            GameObject host = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            RectTransform rect = host.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            bool second = position.x > 0f;
            rect.anchorMin = new Vector2(second ? 0.51f : 0f, 0f);
            rect.anchorMax = new Vector2(second ? 1f : 0.49f, 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = host.GetComponent<Image>();
            image.color = new Color(0.04f, 0.16f, 0.18f, 1f);
            Button button = host.GetComponent<Button>();
            button.targetGraphic = image;
            GameObject textHost = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            RectTransform textRect = textHost.GetComponent<RectTransform>();
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            label = textHost.GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(label);
            label.text = caption;
            label.fontSize = 17f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.raycastTarget = false;
            return button;
        }

        private void ApplyServerMode(string movementMode)
        {
            if (requestInFlight) return;
            activeMode = string.Equals(movementMode, "formation", StringComparison.Ordinal) ? "formation" : "follow";
            RefreshVisuals();
            transform.SetAsLastSibling();
        }

        private void RequestMode(string movementMode)
        {
            if (requestInFlight || activeMode == movementMode) return;
            StartCoroutine(SendMode(movementMode));
        }

        private IEnumerator SendMode(string movementMode)
        {
            requestInFlight = true;
            RefreshVisuals();
            ModeRequest payload = new ModeRequest
            {
                token = ProfileService.GetCurrentSessionToken(),
                connectionId = DLWOnlineWorldRuntime.CurrentConnectionId,
                movementMode = movementMode
            };
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));
            using UnityWebRequest request = new UnityWebRequest(
                BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl, ModePath), "POST");
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            ProfileService.ApplySessionAuthorization(request, payload.token);
            yield return request.SendWebRequest();
            ModeResponse response = null;
            if (!string.IsNullOrWhiteSpace(request.downloadHandler.text))
            {
                try { response = JsonUtility.FromJson<ModeResponse>(request.downloadHandler.text); }
                catch (Exception exception) { Debug.LogWarning("[DynastyLegacy] Fleet mode response parse failed: " + exception.Message); }
            }
            if (response != null && response.success)
                activeMode = string.Equals(response.movementMode, "formation", StringComparison.Ordinal)
                    ? "formation" : "follow";
            else
                Debug.LogWarning("[DynastyLegacy] Fleet movement mode was not changed: " + (response?.error ?? request.error));
            requestInFlight = false;
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            bool formation = activeMode == "formation";
            if (followButton != null)
            {
                followButton.interactable = !requestInFlight;
                followButton.image.color = formation ? new Color(0.7f, 0.77f, 0.82f, 1f) : new Color(0.72f, 1f, 0.85f, 1f);
            }
            if (formationButton != null)
            {
                formationButton.interactable = !requestInFlight;
                formationButton.image.color = formation ? new Color(0.72f, 1f, 0.85f, 1f) : new Color(0.7f, 0.77f, 0.82f, 1f);
            }
            if (followLabel != null) followLabel.color = Color.white;
            if (formationLabel != null) formationLabel.color = Color.white;
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }
    }
}
