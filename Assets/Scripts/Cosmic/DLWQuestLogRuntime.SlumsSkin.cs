using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWQuestLogRuntime
    {
        private const string SlumsJournalShellPath = "DynastyLegacy/UI/SlumsQuestJournalV01/shell";
        private const string SlumsJournalPanelPath = "DynastyLegacy/UI/SlumsQuestJournalV01/panel";
        private const string SlumsJournalButtonPath = "DynastyLegacy/UI/SlumsQuestJournalV01/button";
        private const string SlumsJournalScene = "DLW_ShadowsQuarter";
        private RectTransform slumsJournalArt;
        private bool slumsJournalReady;
        private RectTransform slumsJournalDetail;
        private Image slumsJournalTarget, slumsJournalReward;
        private TMP_Text slumsJournalSector, slumsJournalDescriptionLabel, slumsJournalTargetLabel,
            slumsJournalTargetText, slumsJournalRewardText;
        private Image slumsJournalRewardIcon;
        private RectTransform slumsJournalList, slumsQuestListViewport, slumsQuestListContent;
        private ScrollRect slumsQuestListScroll;
        private QuestPage slumsLastListSelection;
        private bool slumsLastListCompleted;
        private int slumsLastListCount=-1;

        private bool ShouldUseSlumsJournalSkin()
        {
            UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool isShadowsQuarter = activeScene.IsValid() && activeScene.isLoaded
                ? activeScene.name == SlumsJournalScene
                : (world != null ? world.gameObject.scene.name : gameObject.scene.name) == SlumsJournalScene;
            return isShadowsQuarter && global::DownloadedResources.Load<Sprite>(SlumsJournalShellPath) != null;
        }

        private void InvalidateCachedWindowForThemeChange()
        {
            if (window == null) return;
            bool wantsSlums = ShouldUseSlumsJournalSkin();
            if ((slumsJournalArt != null) == wantsSlums && (!wantsSlums || slumsJournalReady)) return;
            if (window.activeSelf)
            {
                CloseCancelConfirmation();
                window.SetActive(false);
                RestoreControls();
            }
            Destroy(window);
            window = null;
            slumsJournalArt = null;
            slumsJournalReady = false;
            slumsJournalDetail = null;
            slumsJournalList = null;
            slumsQuestListViewport = null;
            slumsQuestListContent = null;
            slumsQuestListScroll = null;
            slumsLastListCount = -1;
        }

        private void ApplySlumsJournalSkin(RectTransform root, TMP_Text title, Button close, Image list,
            Image detail, Image viewport, RectTransform content)
        {
            slumsJournalReady = false;
            slumsJournalArt = new GameObject("SlumsJournalArt", typeof(RectTransform)).GetComponent<RectTransform>();
            slumsJournalArt.SetParent(root, false);
            slumsJournalArt.anchorMin = slumsJournalArt.anchorMax = slumsJournalArt.pivot = new Vector2(.5f, .5f);
            slumsJournalArt.sizeDelta = new Vector2(1600f, 900f);
            var fit = slumsJournalArt.gameObject.AddComponent<DLWSlumsJournalFit>();
            fit.Parent = root;

            Image shell = CreateImage(slumsJournalArt, "Shell", Color.white);
            // The old shell contains baked controls/panels. Use only a stretchable frame:
            // every visible control must be the actual clickable UI at that position.
            shell.sprite = global::DownloadedResources.Load<Sprite>(SlumsJournalPanelPath);
            shell.type = Image.Type.Sliced;
            shell.pixelsPerUnitMultiplier = 1f;
            shell.raycastTarget = false;
            SlumsJournalPlace(shell.rectTransform, 0f, 0f, 1600f, 900f);
            shell.transform.SetAsFirstSibling();

            var rootChildren = new System.Collections.Generic.List<Transform>();
            for (int index = 0; index < root.childCount; index++)
            {
                Transform child = root.GetChild(index);
                if (child != slumsJournalArt) rootChildren.Add(child);
            }
            foreach (Transform child in rootChildren)
            {
                if(child.name=="GlassSurface")child.gameObject.SetActive(false);
                child.SetParent(slumsJournalArt, false);
            }
            // The shell fills the viewport; content retains its readable, uniform design scale.
            shell.transform.SetParent(root,false);
            DLWMarketUi.SetAnchors(shell.rectTransform,Vector2.zero,Vector2.one);
            shell.preserveAspect=false;shell.transform.SetAsFirstSibling();
            Image rootSurface = root.GetComponent<Image>();
            if (rootSurface != null){rootSurface.overrideSprite=null;rootSurface.sprite=null;rootSurface.color=new Color(.12f,.14f,.14f,1f);}
            if(root.GetComponent<Outline>() is Outline rootOutline)rootOutline.enabled=false;

            SlumsJournalPlace(title.rectTransform, 150f, 77f, 1080f, 52f);
            title.alignment = TextAlignmentOptions.Left;
            title.color = new Color(.92f, .83f, .65f, 1f);
            slumsJournalSector = SlumsJournalText(slumsJournalArt, "Sector", "dlw.slums.logistics.window.5",
                150f, 53f, 900f, 24f, 17f, new Color(.71f, .62f, .48f, 1f));

            SlumsJournalHeaderHit(refreshButton, 1319f, 54f);
            SlumsJournalHeaderHit(close, 1430f, 54f);
            SlumsJournalPlace(activeTab.image.rectTransform, 60f, 177f, 310f, 64f);
            SlumsJournalPlace(completedTab.image.rectTransform, 390f, 177f, 360f, 64f);
            SlumsJournalButton(activeTab);
            SlumsJournalButton(completedTab);

            SlumsJournalPlace(list.rectTransform, 60f, 265f, 450f, 575f);
            slumsJournalList=list.rectTransform;
            SlumsJournalPanel(list, new Color(.075f, .12f, .13f, .98f));
            SlumsJournalPlace(listHeading.rectTransform, 28f, 24f, 394f, 44f);
            listHeading.color = new Color(.75f, .64f, .48f, 1f);
            SlumsJournalPlace(emptyList.rectTransform, 36f, 140f, 378f, 260f);

            SlumsJournalPlace(detail.rectTransform, 532f, 265f, 1006f, 575f);
            SlumsJournalPanel(detail, new Color(.075f, .12f, .13f, .98f));
            slumsJournalDetail = detail.rectTransform;
            SlumsJournalPlace(questTitle.rectTransform, 36f, 25f, 710f, 56f);
            questTitle.fontSize = 35f;
            SlumsJournalPlace(questState.rectTransform, 36f, 83f, 710f, 36f);
            SlumsJournalPlace(navigateQuestButton.image.rectTransform, 846f, 33f, 88f, 86f);
            SlumsJournalButton(navigateQuestButton);

            SlumsJournalPlace(viewport.rectTransform, 36f, 145f, 934f, 400f);
            viewport.color = new Color(.025f, .05f, .055f, .45f);
            content.offsetMin = new Vector2(12f, 0f);
            content.offsetMax = new Vector2(-22f, 0f);
            slumsJournalDescriptionLabel = SlumsJournalText(slumsJournalArt, "DescriptionLabel",
                "dlw.journal.slums.description", 568f, 388f, 400f, 27f, 17f,
                new Color(.70f, .61f, .48f, 1f));

            slumsJournalTarget = SlumsJournalSurface("CurrentObjective", 560f, 641f, 636f, 163f,
                new Color(.10f, .16f, .17f, .98f), new Color(.44f, .53f, .38f, 1f));
            slumsJournalTargetLabel = SlumsJournalText(slumsJournalTarget.rectTransform, "Label",
                "dlw.journal.citizen.objective", 24f, 20f, 520f, 26f, 18f,
                new Color(.72f, .65f, .50f, 1f));
            slumsJournalTargetText = SlumsJournalText(slumsJournalTarget.rectTransform, "Text", "",
                24f, 66f, 448f, 70f, 27f, new Color(.94f, .82f, .60f, 1f));
            slumsJournalTargetText.enableAutoSizing = true;
            slumsJournalTargetText.fontSizeMin = 20f;

            slumsJournalReward = SlumsJournalSurface("FirstStepReward", 1214f, 641f, 298f, 163f,
                new Color(.16f, .16f, .15f, .98f), new Color(.51f, .44f, .31f, 1f));
            SlumsJournalText(slumsJournalReward.rectTransform, "Label", "dlw.journal.reward", 22f, 20f,
                240f, 26f, 18f, new Color(.75f, .64f, .48f, 1f));
            slumsJournalRewardIcon = CreateImage(slumsJournalReward.rectTransform, "SolarIcon", Color.white);
            slumsJournalRewardIcon.sprite = global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            slumsJournalRewardIcon.preserveAspect = true;
            SlumsJournalPlace(slumsJournalRewardIcon.rectTransform, 22f, 55f, 70f, 70f);
            slumsJournalRewardText = SlumsJournalText(slumsJournalReward.rectTransform, "Amount", "50 SOL",
                105f, 77f, 170f, 48f, 34f, new Color(1f, .78f, .43f, 1f));

            SlumsJournalPlace(notice.rectTransform, 568f, 850f, 620f, 28f);
            notice.fontSize = 17f;
            SlumsJournalPlace(cancelQuestButton.image.rectTransform, 84f, 755f, 402f, 64f);
            SlumsJournalButton(cancelQuestButton);
            cancelQuestButton.GetComponentInChildren<TMP_Text>().fontSize = 24f;
            if (cancelConfirmation != null)
            {
                Transform dialog = cancelConfirmation.transform.Find("Dialog");
                if (dialog != null && dialog.TryGetComponent(out Image dialogImage)) SlumsJournalPanel(dialogImage,
                    new Color(.06f, .10f, .11f, 1f));
                foreach (Button button in cancelConfirmation.GetComponentsInChildren<Button>(true))
                    SlumsJournalButton(button);
            }
            foreach (Button button in slumsJournalArt.GetComponentsInChildren<Button>(true))
            {
                if (button != close && button != refreshButton) SlumsJournalButton(button);
            }
            if (cancelConfirmation != null && cancelConfirmation.transform.Find("Dialog") is RectTransform confirmation)
            {
                DLWMarketUi.SetAnchors(confirmation, new Vector2(.12f,.18f), new Vector2(.88f,.82f));
                if (confirmation.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)
                {
                    heading.fontSize = 48f; heading.enableAutoSizing = false;
                    DLWMarketUi.SetAnchors(heading.rectTransform, new Vector2(.055f,.78f), new Vector2(.945f,.94f));
                }
                cancelMessage.fontSize = 44f; cancelMessage.enableAutoSizing = false;
                cancelMessage.textWrappingMode = TextWrappingModes.Normal;
                DLWMarketUi.SetAnchors(cancelMessage.rectTransform, new Vector2(.055f,.31f), new Vector2(.945f,.75f));
                foreach (Button button in confirmation.GetComponentsInChildren<Button>(true))
                {
                    var label = button.GetComponentInChildren<TMP_Text>(true);
                    if (label != null)
                    {
                        label.fontSize = 40f; label.enableAutoSizing = false;
                        label.textWrappingMode = TextWrappingModes.Normal;
                        label.margin = new Vector4(20f, 10f, 20f, 10f);
                    }
                }
                var colors = confirmCancelButton.colors;
                colors.normalColor = new Color(.80f,.48f,.40f);
                colors.highlightedColor = new Color(.95f,.62f,.50f);
                colors.pressedColor = new Color(.62f,.31f,.26f);
                confirmCancelButton.colors = colors;
                confirmCancelButton.GetComponentInChildren<TMP_Text>(true).color = new Color(1f,.88f,.79f);
            }
            slumsJournalReady = true;
            RefreshSlumsJournalPresentation();
        }

        private void LateUpdate() => RefreshSlumsJournalPresentation();

        private void RefreshSlumsJournalPresentation()
        {
            if (!slumsJournalReady || slumsJournalArt == null) return;
            questTitle.fontSize=48;questTitle.enableAutoSizing=false;
            questState.enableAutoSizing=false;
            foreach(var text in new[]{description,objective,checklist})
            {
                text.fontSize=text==checklist?44:50;text.enableAutoSizing=false;
                text.overflowMode=TextOverflowModes.Overflow;text.textWrappingMode=TextWrappingModes.Normal;
            }
            objectiveTitle.fontSize=36;objectiveTitle.enableAutoSizing=false;
            if(detailScroll!=null && detailScroll.content!=null && detailScroll.content.GetComponent<VerticalLayoutGroup>() is VerticalLayoutGroup readingLayout)
                readingLayout.spacing=28;

            bool firstStep = selectedPage == QuestPage.SlumsIntro &&
                DLWMissingChildQuest.FirstStepPending && !showingCompleted;
            slumsJournalTarget.gameObject.SetActive(firstStep);
            slumsJournalReward.gameObject.SetActive(firstStep);
            slumsJournalDescriptionLabel.gameObject.SetActive(firstStep);
            cancelQuestButton.gameObject.SetActive(!firstStep && CanCancelSelectedQuest());
            objectiveTitle.gameObject.SetActive(!firstStep);
            objective.gameObject.SetActive(!firstStep);
            checklist.gameObject.SetActive(!firstStep);
            if (detailScroll != null)
            {
                SlumsJournalPlace(detailScroll.viewport, 36f, firstStep ? 154f : 171f, 934f,
                    firstStep ? 184f : 374f);
            }
            if (!firstStep)
            {
                if (navigateQuestButton.transform.parent != slumsJournalDetail)
                    navigateQuestButton.transform.SetParent(slumsJournalDetail, false);
                SlumsJournalPlace(navigateQuestButton.image.rectTransform, 846f, 33f, 88f, 86f);
                SlumsJournalPlace(questTitle.rectTransform,36f,20f,780f,74f);
                SlumsJournalPlace(questState.rectTransform,36f,104f,710f,44f);
                questState.alignment = TextAlignmentOptions.Left;
                questState.fontSize = 32f;
                return;
            }

            description.text = GameLocalization.Text("dlw.journal.slums.first_step_description");
            slumsJournalTargetText.text = GameLocalization.Text("dlw.slums.quest.first_step_objective_rich");
            if (navigateQuestButton.transform.parent != slumsJournalTarget.transform)
                navigateQuestButton.transform.SetParent(slumsJournalTarget.transform, false);
            SlumsJournalPlace(navigateQuestButton.image.rectTransform, 520f, 40f, 88f, 86f);
            SlumsJournalPlace(questState.rectTransform, 824f, 29f, 151f, 40f);
            questState.alignment = TextAlignmentOptions.Center;
            questState.fontSize = 18f;
            questState.color = new Color(.44f, .84f, .47f, 1f);
        }

        private static void SlumsJournalHeaderHit(Button button, float x, float y)
        {
            SlumsJournalPlace(button.image.rectTransform, x, y, 94f, 72f);
            if (button.TryGetComponent<AspectRatioFitter>(out var fit)) fit.enabled = false;
            DLWRadaMobileDialogue.StyleButton(button, header: true);
            button.image.raycastTarget = true;
            Outline outline = button.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            foreach (Image icon in button.GetComponentsInChildren<Image>(true))
                if (icon != button.image)
                {
                    bool glyph = icon.name == "ControlIcon";
                    icon.gameObject.SetActive(glyph);
                    if (!glyph) continue;
                    icon.raycastTarget = false;
                    icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = icon.rectTransform.pivot = new Vector2(.5f,.5f);
                    icon.rectTransform.anchoredPosition = Vector2.zero;
                    icon.rectTransform.sizeDelta = new Vector2(46f,46f);
                    icon.color = new Color(1f,.80f,.49f);
                }
            button.transform.SetAsLastSibling();
        }

        private static void SlumsJournalPanel(Image image, Color color)
        {
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite=null;
            image.sprite = global::DownloadedResources.Load<Sprite>(SlumsJournalPanelPath);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier=1;
            image.color = Color.white;
            image.raycastTarget=false;
            Outline outline = image.GetComponent<Outline>();
            if (outline != null) outline.effectColor = new Color(.50f, .42f, .30f, .85f);
        }

        private static void SlumsJournalButton(Button button)
        {
            if (button == null || button.image == null) return;
            button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            button.image.overrideSprite=null;
            button.image.sprite = global::DownloadedResources.Load<Sprite>(SlumsJournalButtonPath);
            button.image.type = Image.Type.Sliced;
            button.image.pixelsPerUnitMultiplier=1;
            button.image.color = Color.white;
            button.image.raycastTarget=true;
            button.transition = Selectable.Transition.ColorTint;
            foreach(var label in button.GetComponentsInChildren<TMP_Text>(true))
                label.color=new Color(.87f,.79f,.64f);
            foreach(var icon in button.GetComponentsInChildren<Image>(true))
                if(icon!=button.image && (icon.name=="ControlIcon"||icon.name=="TabIcon"))
                {icon.color=new Color(.86f,.76f,.58f);if(icon.name=="ControlIcon")icon.rectTransform.sizeDelta=new Vector2(56,56);}
            Outline outline = button.GetComponent<Outline>();
            if (outline != null) outline.effectColor = new Color(.42f, .34f, .23f, .9f);
        }

        private void LayoutSlumsQuestCards(System.Collections.Generic.List<Button> cards,bool reserveCancel)
        {
            if(slumsQuestListViewport==null)
            {
                var viewport=new GameObject("QuestCardsViewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D)).GetComponent<Image>();
                viewport.transform.SetParent(slumsJournalList,false);viewport.color=Color.clear;viewport.raycastTarget=true;
                slumsQuestListViewport=viewport.rectTransform;
                slumsQuestListContent=new GameObject("QuestCardsContent",typeof(RectTransform)).GetComponent<RectTransform>();
                slumsQuestListContent.SetParent(slumsQuestListViewport,false);
                slumsQuestListContent.anchorMin=new Vector2(0,1);slumsQuestListContent.anchorMax=Vector2.one;
                slumsQuestListContent.pivot=new Vector2(.5f,1);
                slumsQuestListScroll=viewport.gameObject.AddComponent<ScrollRect>();
                slumsQuestListScroll.viewport=slumsQuestListViewport;slumsQuestListScroll.content=slumsQuestListContent;
                slumsQuestListScroll.horizontal=false;slumsQuestListScroll.movementType=ScrollRect.MovementType.Clamped;
                slumsQuestListScroll.scrollSensitivity=35;
            }
            float height=reserveCancel?390:475;
            SlumsJournalPlace(slumsQuestListViewport,22,84,406,height);
            float contentHeight=Mathf.Max(height,cards.Count*154f-14);
            slumsQuestListContent.sizeDelta=new Vector2(0,contentHeight);
            for(int row=0;row<cards.Count;row++)
            {
                if(cards[row].transform.parent!=slumsQuestListContent)cards[row].transform.SetParent(slumsQuestListContent,false);
                SlumsJournalPlace(cards[row].image.rectTransform,0,row*154,406,140);
                var caption=cards[row].GetComponentInChildren<TMP_Text>();
                if(caption!=null){caption.fontSize=32;caption.enableAutoSizing=false;caption.textWrappingMode=TextWrappingModes.Normal;}
            }
            if(slumsLastListCount!=cards.Count||slumsLastListCompleted!=showingCompleted||slumsLastListSelection!=selectedPage)
            {
                slumsQuestListContent.anchoredPosition=new Vector2(0,Mathf.Clamp(slumsQuestListContent.anchoredPosition.y,0,contentHeight-height));
                if(slumsLastListCompleted!=showingCompleted)slumsQuestListContent.anchoredPosition=Vector2.zero;
                slumsLastListCount=cards.Count;slumsLastListCompleted=showingCompleted;slumsLastListSelection=selectedPage;
            }
        }

        private Image SlumsJournalSurface(string name, float x, float y, float width, float height,
            Color color, Color border)
        {
            Image surface = CreatePanel(slumsJournalArt, name, color, border, 1f);
            SlumsJournalPanel(surface,color);
            SlumsJournalPlace(surface.rectTransform, x, y, width, height);
            return surface;
        }

        private TMP_Text SlumsJournalText(Transform parent, string name, string value, float x, float y,
            float width, float height, float size, Color color)
        {
            TMP_Text text = CreateText(parent, name, GameLocalization.Text(value), size, FontStyles.Normal,
                TextAlignmentOptions.Left, color);
            SlumsJournalPlace(text.rectTransform, x, y, width, height);
            text.enableAutoSizing = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        private static void SlumsJournalPlace(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }

    internal sealed class DLWQuestConfirmationViewport : MonoBehaviour
    {
        private readonly Vector3[] corners = new Vector3[4];
        private void Awake()
        {
            var overlay = gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 32764;
            gameObject.AddComponent<GraphicRaycaster>();
        }
        private void OnEnable() => Fit();
        private void LateUpdate() => Fit();
        private void Fit()
        {
            if (transform is not RectTransform rect || rect.parent is not RectTransform parent) return;
            var canvas = parent.GetComponentInParent<Canvas>()?.rootCanvas;
            if (canvas == null || canvas.transform is not RectTransform viewport) return;
            viewport.GetWorldCorners(corners);
            Vector2 lower = parent.InverseTransformPoint(corners[0]);
            Vector2 upper = parent.InverseTransformPoint(corners[2]);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = (lower + upper) * .5f - parent.rect.center;
            rect.sizeDelta = upper - lower;
        }
    }

    internal sealed class DLWSlumsJournalFit : MonoBehaviour
    {
        internal RectTransform Parent;
        private readonly Vector3[] corners=new Vector3[4];
        private void LateUpdate()
        {
            if(Parent==null)return;
            var canvas=Parent.GetComponentInParent<Canvas>();
            var viewport=canvas!=null?canvas.rootCanvas.transform as RectTransform:null;
            if(viewport!=null && viewport!=Parent && Parent.parent is RectTransform parent)
            {
                viewport.GetWorldCorners(corners);
                Parent.anchorMin=Parent.anchorMax=Vector2.zero;
                Parent.offsetMin=(Vector2)parent.InverseTransformPoint(corners[0])-parent.rect.min;
                Parent.offsetMax=(Vector2)parent.InverseTransformPoint(corners[2])-parent.rect.min;
            }
            transform.localScale=Vector3.one*Mathf.Min(Parent.rect.width/1600f,Parent.rect.height/900f);
        }
    }
}
