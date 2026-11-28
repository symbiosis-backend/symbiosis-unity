using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Presentation-only, fullscreen dialogue layout for Sector 34 NPC conversations.
    /// It never owns dialogue callbacks or creates quest/work destinations.
    /// </summary>
    internal sealed class DLWSlumsDialogueStandard : MonoBehaviour
    {
        private const string Art = "DynastyLegacy/UI/SlumsDialogueEdgeTabsV01/";

        private RectTransform root, frame, speakerCard, conversationCard, portraitArea;
        private TMP_Text speakerName, speakerRole, body;
        private Button[] choices;
        private Button characterTab, talkTab, questsTab, workTab;
        private Image categoryPanel;
        private Action questsAction, workAction;
        private string introductionQuestTitle;
        private Func<bool> introductionQuestAvailable;
        private Func<bool> optionalTalkRefusalEligible;
        private Action introductionQuestOpen;
        private Image introductionQuestPanel;
        private Button introductionQuestEntry;
        private TMP_Text introductionQuestEmpty, introductionQuestMarker;
        private bool showingCharacter;
        private int selectedCategory=1;
        private readonly Vector3[] viewportCorners=new Vector3[4];

        internal void Configure(RectTransform dialogueRoot, Image speaker, Image conversation,
            RectTransform portrait, TMP_Text name, TMP_Text role, TMP_Text dialogueBody, Button[] dialogueChoices)
        {
            Configure(dialogueRoot, speaker == null ? null : speaker.rectTransform,
                conversation == null ? null : conversation.rectTransform, portrait, name, role, dialogueBody, dialogueChoices);
        }

        internal void Configure(RectTransform dialogueRoot, RectTransform speaker, RectTransform conversation,
            RectTransform portrait, TMP_Text name, TMP_Text role, TMP_Text dialogueBody, Button[] dialogueChoices)
        {
            root = dialogueRoot;
            speakerCard = speaker;
            conversationCard = conversation;
            portraitArea = portrait;
            speakerName = name;
            speakerRole = role;
            body = dialogueBody;
            choices = dialogueChoices ?? Array.Empty<Button>();
            frame = FindOwningFrame(root);

            // Rada has its own four-category hub and paging logic; do not layer a second standard over it.
            if (root == null || root.GetComponentInChildren<DLWRadaQuestHub>(true) != null)
            {
                Cleanup();
                enabled = false;
                return;
            }

            EnsureRootSurface();
            if (DLWStationNpcDialogueTemplate.Supports(root))
            {
                if (speakerCard != null && speakerCard.GetComponent<Image>() is Image speakerSurface)
                    DLWRadaMobileDialogue.StylePanel(speakerSurface);
                if (conversationCard != null && conversationCard.GetComponent<Image>() is Image conversationSurface)
                    DLWRadaMobileDialogue.StylePanel(conversationSurface);
            }
            CreateTabs();
            ApplyFrameChrome();
            ShowCharacter();
        }

        // Hooks are deliberately opt-in. This class neither invents categories nor decides what a quest/work action means.
        internal void SetActions(Action quests, Action work)
        {
            questsAction = quests;
            workAction = work;
            if (questsAction != null) questsTab = CreateTab("SlumsDialogueQuestsTab", "quests", "dlw.slums.ui.jobs", OpenQuestsCategory);
            if (workAction != null) workTab = CreateTab("SlumsDialogueWorkTab", "work", "dlw.slums.ui.work", InvokeWork);
            LayoutTabs();
        }

        internal void SetIntroductionQuest(string title, Func<bool> available, Action open)
        {
            introductionQuestTitle = title ?? string.Empty;
            introductionQuestAvailable = available;
            introductionQuestOpen = open;
            if (introductionQuestAvailable != null)
                questsTab = CreateTab("SlumsDialogueQuestsTab", "quests", "dlw.slums.ui.jobs", OpenQuestsCategory);
            LayoutTabs();
        }

        internal void SetOptionalTalkRefusal(Func<bool> eligible)=>optionalTalkRefusalEligible=eligible;
        private void OpenOptionalTalk()
        {
            bool critical=introductionQuestAvailable?.Invoke()==true;
            if(!critical && optionalTalkRefusalEligible?.Invoke()==true && DLWNeedEffectNotice.TryRefuseOptionalTalk(root))return;
            ShowTalk();
        }
        internal void InvokeQuests() => OpenQuestsCategory();
        private void InvokeLegacyQuests() { ShowTalk(); selectedCategory=2;questsAction?.Invoke();LayoutTabs(); }
        internal void InvokeWork() { ShowTalk(); selectedCategory=3;workAction?.Invoke();LayoutTabs(); }

        private void OpenQuestsCategory()
        {
            if (introductionQuestAvailable != null)
            {
                if (introductionQuestAvailable()) { ShowIntroductionQuestList(); return; }
                if (questsAction != null) { InvokeLegacyQuests(); return; }
                ShowIntroductionQuestList();
                return;
            }
            InvokeLegacyQuests();
        }

        private static RectTransform FindOwningFrame(RectTransform start)
        {
            if (start == null) return start;
            for (Transform current = start; current != null; current = current.parent)
                if (current is RectTransform candidate && candidate.Find("Title") != null) return candidate;
            return start;
        }

        private void EnsureRootSurface()
        {
            if (root == null) return;
            Image shell = root.GetComponent<Image>();
            if (shell == null) shell = root.gameObject.AddComponent<Image>();
            // Do not borrow a parent station skin: this root is the opaque fullscreen dialogue boundary.
            if(DLWStationNpcDialogueTemplate.Supports(root))
                DLWRadaMobileDialogue.StylePanel(shell);
            if (shell.sprite == null) shell.color = new Color(.12f,.14f,.14f,1f);
            else shell.color = Color.white;
            shell.raycastTarget = true;
            FitViewport();
        }

        private void CreateTabs()
        {
            if (frame == null) frame = root;
            if (frame == null) return;
            if(categoryPanel==null)
            {
                categoryPanel=new GameObject("SlumsDialogueCategoryPanel",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                categoryPanel.transform.SetParent(root,false);DLWRadaMobileDialogue.StylePanel(categoryPanel);
                categoryPanel.raycastTarget=false;categoryPanel.transform.SetAsFirstSibling();
            }
            DLWMarketUi.SetAnchors(categoryPanel.rectTransform,new Vector2(.008f,.025f),new Vector2(.235f,.88f));
            characterTab = CreateTab("SlumsDialogueCharacterTab", "character", "dlw.rada.hub.character", ShowCharacter);
            talkTab = CreateTab("SlumsDialogueTalkTab", "talk", "dlw.rada.hub.talk", OpenOptionalTalk);
        }

        private Button CreateTab(string name, string iconName, string labelKey, UnityEngine.Events.UnityAction action)
        {
            if (root.Find(name)?.GetComponent<Button>() is Button existing) return existing;
            Button tab = DLWObjectWindowUi.Button(root, name, GameLocalization.Text(labelKey), action, Vector2.zero, Vector2.one);
            var image = tab.image;
            image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
            image.overrideSprite = null;
            image.type = Image.Type.Sliced;
            image.color = Color.white; image.pixelsPerUnitMultiplier = 1f;
            var icon = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            icon.transform.SetParent(image.transform, false);
            icon.sprite = global::DownloadedResources.Load<Sprite>(Art + "icon-" + iconName + "-v02");
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin=icon.rectTransform.anchorMax=new Vector2(0,.5f);
            icon.rectTransform.anchoredPosition=new Vector2(51,0);icon.rectTransform.sizeDelta=new Vector2(68,68);
            icon.color=new Color(1f,.80f,.49f);
            return tab;
        }

        internal void ShowCharacter()
        {
            showingCharacter = true;selectedCategory=0;
            if (introductionQuestPanel != null) introductionQuestPanel.gameObject.SetActive(false);
            if (speakerCard != null) speakerCard.gameObject.SetActive(true);
            if (conversationCard != null) conversationCard.gameObject.SetActive(false);
            LayoutTabs();
        }

        internal void ShowTalk()
        {
            showingCharacter = false;selectedCategory=1;
            if (introductionQuestPanel != null) introductionQuestPanel.gameObject.SetActive(false);
            if (speakerCard != null) speakerCard.gameObject.SetActive(false);
            if (conversationCard != null) conversationCard.gameObject.SetActive(true);
            LayoutTabs();
            RefreshConversation();
        }

        private void ShowIntroductionQuestList()
        {
            showingCharacter = false; selectedCategory = 2;
            if (speakerCard != null) speakerCard.gameObject.SetActive(false);
            if (conversationCard != null) conversationCard.gameObject.SetActive(false);
            EnsureIntroductionQuestPanel();
            introductionQuestPanel.gameObject.SetActive(true);
            RefreshIntroductionQuestList();
            LayoutTabs();
        }

        private void EnsureIntroductionQuestPanel()
        {
            if (introductionQuestPanel != null) return;
            introductionQuestPanel = new GameObject("SlumsDialogueIntroductionQuestPanel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            introductionQuestPanel.transform.SetParent(root, false);
            DLWRadaMobileDialogue.StylePanel(introductionQuestPanel);
            introductionQuestPanel.color = Color.white;
            introductionQuestEntry = DLWObjectWindowUi.Button(introductionQuestPanel.rectTransform, "IntroductionQuest",
                string.Empty, OpenIntroductionQuest, new Vector2(.04f,.78f), new Vector2(.96f,.94f));
            DLWRadaMobileDialogue.StyleButton(introductionQuestEntry);
            var entryLabel = introductionQuestEntry.GetComponentInChildren<TMP_Text>(true);
            entryLabel.fontSize = 46f; entryLabel.enableAutoSizing = false;
            entryLabel.alignment = TextAlignmentOptions.MidlineLeft;
            entryLabel.margin = new Vector4(48f, 8f, 90f, 8f);
            introductionQuestMarker = DLWObjectWindowUi.Label(introductionQuestEntry.image.rectTransform, "QuestMarker", "?", 54f,
                new Vector2(.87f,.10f), new Vector2(.96f,.90f));
            introductionQuestMarker.alignment = TextAlignmentOptions.Center;
            introductionQuestMarker.color = new Color(1f,.78f,.32f);
            introductionQuestMarker.raycastTarget = false;
            introductionQuestEmpty = DLWObjectWindowUi.Label(introductionQuestPanel.rectTransform, "NoIntroductionQuest",
                GameLocalization.Text("dlw.slums.ui.empty"), 42f, new Vector2(.08f,.43f), new Vector2(.92f,.62f));
            introductionQuestEmpty.alignment = TextAlignmentOptions.Center;
            introductionQuestEmpty.textWrappingMode = TextWrappingModes.Normal;
        }

        private void RefreshIntroductionQuestList()
        {
            if (introductionQuestPanel == null) return;
            bool available = introductionQuestAvailable != null && introductionQuestAvailable();
            introductionQuestEntry.gameObject.SetActive(available);
            introductionQuestMarker.gameObject.SetActive(available);
            introductionQuestEmpty.gameObject.SetActive(!available);
            if (available)
            {
                TMP_Text caption = introductionQuestEntry.GetComponentInChildren<TMP_Text>(true);
                if (caption != null) caption.text = introductionQuestTitle;
            }
        }

        private void OpenIntroductionQuest()
        {
            if (introductionQuestAvailable?.Invoke() == true) introductionQuestOpen?.Invoke();
            else RefreshIntroductionQuestList();
        }

        private void LateUpdate()
        {
            if (!enabled || root == null || root.GetComponentInChildren<DLWRadaQuestHub>(true) != null)
            {
                Cleanup();
                enabled = false;
                return;
            }
            FitViewport();
            ApplyFrameChrome();
            LayoutTabs();
            if (selectedCategory == 2 && introductionQuestPanel != null && introductionQuestPanel.gameObject.activeSelf)
                RefreshIntroductionQuestList();
            else if (!showingCharacter) RefreshConversation();
        }

        internal void RefreshPresentation()
        {
            if (!enabled || root == null) return;
            FitViewport();
            ApplyFrameChrome();
            LayoutTabs();
            if (selectedCategory == 2 && introductionQuestPanel != null && introductionQuestPanel.gameObject.activeSelf)
                RefreshIntroductionQuestList();
            else if (!showingCharacter) RefreshConversation();
        }

        private void LayoutTabs()
        {
            if (frame == null) return;
            const float left = .018f, right = .225f;
            if (speakerCard != null && speakerCard.gameObject.activeSelf)
                DLWMarketUi.SetAnchors(speakerCard, new Vector2(.245f,.035f), new Vector2(.985f,.87f));
            if (conversationCard != null && conversationCard.gameObject.activeSelf)
                DLWMarketUi.SetAnchors(conversationCard, new Vector2(.245f,.035f), new Vector2(.985f,.87f));
            if (introductionQuestPanel != null && introductionQuestPanel.gameObject.activeSelf)
                DLWMarketUi.SetAnchors(introductionQuestPanel.rectTransform, new Vector2(.245f,.035f), new Vector2(.985f,.87f));
            if(showingCharacter)
            {
                if(portraitArea!=null)DLWMarketUi.SetAnchors(portraitArea,new Vector2(.035f,.30f),new Vector2(.35f,.95f));
                if(speakerName!=null){speakerName.fontSize=48;speakerName.enableAutoSizing=false;DLWMarketUi.SetAnchors(speakerName.rectTransform,new Vector2(.39f,.57f),new Vector2(.95f,.78f));}
                if(speakerRole!=null){speakerRole.fontSize=42;speakerRole.enableAutoSizing=false;DLWMarketUi.SetAnchors(speakerRole.rectTransform,new Vector2(.39f,.28f),new Vector2(.95f,.56f));}
            }
            SetCaption(characterTab,"dlw.rada.hub.character");SetCaption(talkTab,"dlw.rada.hub.talk");
            SetCaption(questsTab,"dlw.slums.ui.jobs");SetCaption(workTab,"dlw.slums.ui.work");
            LayoutTab(characterTab, new Vector2(left,.70f), new Vector2(right,.87f), selectedCategory==0);
            LayoutTab(talkTab, new Vector2(left,.51f), new Vector2(right,.68f), selectedCategory==1);
            LayoutTab(questsTab, new Vector2(left,.32f), new Vector2(right,.49f), selectedCategory==2);
            if (questsTab != null && introductionQuestAvailable != null)
                DLWRadaQuestHub.Detail(questsTab.image.rectTransform, "IntroductionQuestNotice",
                    new Vector2(.93f,.82f), new Vector2(.975f,.94f),
                    introductionQuestAvailable() ? new Color(1f,.72f,.25f) : Color.clear);
            LayoutTab(workTab, new Vector2(left,.13f), new Vector2(right,.30f), selectedCategory==3);
        }

        // Legacy builders can still change their local button positions while switching a
        // topic. The shared shell remains the last writer for frame chrome and fullscreen
        // dialogue geometry, without touching their callbacks or content.
        private void ApplyFrameChrome()
        {
            if (frame != null && frame != root)
                DLWStationNpcDialogueTemplate.ApplyHeader(frame);
        }

        private static void SetCaption(Button tab,string key)
        {
            if(tab==null)return;var label=tab.GetComponentInChildren<TMP_Text>(true);
            if(label!=null)label.text=GameLocalization.Text(key);
        }
        private static void LayoutTab(Button tab, Vector2 min, Vector2 max, bool active)
        {
            if (tab == null) return;
            DLWMarketUi.SetAnchors(tab.image.rectTransform, min, max);
            tab.image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
            tab.image.type = Image.Type.Sliced;tab.image.pixelsPerUnitMultiplier=1f;
            tab.image.color=active?new Color(1,.90f,.73f):new Color(.80f,.81f,.80f);
            DLWRadaQuestHub.Detail(tab.image.rectTransform,"SelectionRail",new Vector2(.015f,.15f),new Vector2(.027f,.85f),active?new Color(1,.75f,.39f):new Color(.43f,.39f,.33f));
            TMP_Text label = tab.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                DLWMarketUi.SetAnchors(label.rectTransform,Vector2.zero,Vector2.one);
                label.margin=new Vector4(100,8,18,8);
                label.fontSize = 48f;
                label.enableAutoSizing = false;
                label.alignment = TextAlignmentOptions.MidlineLeft;
            }
        }

        private void RefreshConversation()
        {
            int normalCount = 0;
            bool hasBack = false;
            foreach (Button choice in choices)
                if (choice != null && choice.gameObject.activeInHierarchy)
                    if (IsBack(choice)) hasBack = true; else normalCount++;
            const float choiceHeight = .14f, gap = .018f;
            float normalBottom = hasBack ? .19f : .05f;
            float normalTop = normalBottom + normalCount * choiceHeight + Mathf.Max(0, normalCount - 1) * gap;
            bool isQuestPick = body != null && body.text == GameLocalization.Text("dlw.slums.ui.pick");
            if (body != null)
            {
                body.fontSize = 58f;
                body.enableAutoSizing = false;
                body.textWrappingMode = TextWrappingModes.Normal;
                if (body.GetComponentInParent<ScrollRect>(true) is ScrollRect scroll)
                {
                    scroll.gameObject.SetActive(!isQuestPick);
                    if (!isQuestPick) DLWMarketUi.SetAnchors((RectTransform)scroll.transform,
                        new Vector2(.035f, Mathf.Min(.88f, normalTop + .02f)), new Vector2(.965f,.94f));
                }
            }
            int normalIndex = 0;
            bool singleAction=normalCount+(hasBack?1:0)==1;
            foreach (Button choice in choices)
            {
                if (choice == null || !choice.gameObject.activeInHierarchy) continue;
                // All Sector 34 conversations now share the approved control shapes.
                if (DLWStationNpcDialogueTemplate.Supports(choice.transform))
                    DLWRadaMobileDialogue.StyleButton(choice);
                TMP_Text label = choice.GetComponentInChildren<TMP_Text>(true);
                if (label != null) { label.fontSize = 48f; label.enableAutoSizing = false; }
                if (IsBack(choice) || (singleAction && !isQuestPick))
                    DLWMarketUi.SetAnchors(choice.image.rectTransform, new Vector2(.035f,.035f), new Vector2(.965f,.175f));
                else
                {
                    float bottom = isQuestPick ? .78f - normalIndex * (choiceHeight + gap) : normalTop-choiceHeight-normalIndex * (choiceHeight + gap);
                    normalIndex++;
                    DLWMarketUi.SetAnchors(choice.image.rectTransform,
                        new Vector2(.035f,bottom), new Vector2(.965f,bottom + choiceHeight));
                }
            }
        }

        private void FitViewport()
        {
            if(frame==null || frame.parent is not RectTransform parent)return;
            var canvas=frame.GetComponentInParent<Canvas>();
            var viewport=canvas!=null?canvas.rootCanvas.transform as RectTransform:null;
            if(viewport==null)return;
            viewport.GetWorldCorners(viewportCorners);
            frame.anchorMin=frame.anchorMax=Vector2.zero;
            frame.offsetMin=(Vector2)parent.InverseTransformPoint(viewportCorners[0])-parent.rect.min;
            frame.offsetMax=(Vector2)parent.InverseTransformPoint(viewportCorners[2])-parent.rect.min;
            if (root != frame) DLWMarketUi.SetAnchors(root,new Vector2(.02f,.025f),new Vector2(.98f,.865f));
        }
        private void Cleanup()
        {
            foreach (Button tab in new[] { characterTab, talkTab, questsTab, workTab })
                if (tab != null) Destroy(tab.gameObject);
            characterTab = talkTab = questsTab = workTab = null;
            if(categoryPanel!=null)Destroy(categoryPanel.gameObject);categoryPanel=null;
            if(introductionQuestPanel!=null)Destroy(introductionQuestPanel.gameObject);introductionQuestPanel=null;
            introductionQuestEntry=null;introductionQuestEmpty=null;introductionQuestMarker=null;
            if(root!=null && root.GetComponentInChildren<DLWRadaQuestHub>(true)!=null && root.GetComponent<Image>() is Image backing)backing.enabled=false;
        }

        private static bool IsBack(Button button)
        {
            TMP_Text label = button == null ? null : button.GetComponentInChildren<TMP_Text>(true);
            return label != null && label.text == GameLocalization.Text("dlw.slums.ui.back");
        }
    }
}
