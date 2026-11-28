using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        private RectTransform radaQuestDetails;
        private void CloseRadaQuestDetails()
        {
            if(radaQuestDetails==null)return;
            radaQuestDetails.gameObject.SetActive(false);
            Destroy(radaQuestDetails.gameObject);radaQuestDetails=null;
        }
        private void ShowRadaQuestDetails(string questTitle)
        {
            if(slumsContactWindow==null || !DLWStationNpcDialogueTemplate.Supports(slumsContactWindow))return;
            CloseRadaQuestDetails();
            void Back()
            {
                CloseRadaQuestDetails();
                if(slumsStationStep?.station==BlindBeaconStationId)ShowSlumsConversation();
                else ShowSlumsJobs();
            }
            var panel=DLWObjectWindowUi.Frame(slumsContactWindow,"RadaQuestDetails",questTitle,Back);
            radaQuestDetails=panel;
            if(panel.GetComponent<DLWStationNpcDialogueScope>()==null)panel.gameObject.AddComponent<DLWStationNpcDialogueScope>();
            DLWMarketUi.SetAnchors(panel,Vector2.zero,Vector2.one);
            DLWRadaMobileDialogue.StylePanel(panel.GetComponent<Image>());
            panel.SetAsLastSibling();
            // Use the same large, framed close control as the dialogue header.
            if(panel.Find("CloseBounds") is RectTransform closeBounds)
            {
                DLWMarketUi.SetAnchors(closeBounds,new Vector2(.907f,.885f),new Vector2(.971f,.975f));
                var close=closeBounds.GetComponentInChildren<Button>(true);
                if(close!=null)
                {
                    // The factory icon keeps a square fitter; remove it for the dialogue's wide cell.
                    if(close.TryGetComponent<AspectRatioFitter>(out var closeFit))closeFit.enabled=false;
                    DLWMarketUi.SetAnchors(close.image.rectTransform,Vector2.zero,Vector2.one);
                    close.image.preserveAspect=false;
                    close.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                    close.image.overrideSprite=null;close.image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/button");
                    close.image.type=Image.Type.Sliced;close.image.color=Color.white;
                    DLWRadaMobileDialogue.StyleButton(close,true);
                    foreach(var shadow in close.GetComponents<Shadow>())shadow.enabled=false;
                    if(close.transform.Find("ActionIcon") is RectTransform glyph)
                    {
                        glyph.anchorMin=glyph.anchorMax=glyph.pivot=new Vector2(.5f,.5f);
                        glyph.anchoredPosition=Vector2.zero;glyph.sizeDelta=new Vector2(42,42);
                        if(glyph.GetComponent<Image>() is Image icon)icon.color=new Color(1f,.80f,.49f);
                    }
                }
            }
            var heading=panel.Find("Title")?.GetComponent<TMP_Text>();
            if(heading!=null)
            {
                heading.enableAutoSizing=false;heading.fontSize=58;heading.fontStyle=FontStyles.Bold;
                heading.color=new Color(1f,.80f,.49f);heading.alignment=TextAlignmentOptions.MidlineLeft;
                DLWMarketUi.SetAnchors(heading.rectTransform,new Vector2(.045f,.84f),new Vector2(.83f,.97f));
            }
            DLWRadaQuestHub.Detail(panel,"HeaderSeam",new Vector2(.045f,.815f),new Vector2(.955f,.818f),new Color(.56f,.44f,.31f));
            DLWRadaQuestHub.Detail(panel,"HeaderAccent",new Vector2(.045f,.812f),new Vector2(.14f,.821f),new Color(.77f,.55f,.31f));
            var content=new GameObject("QuestDescription",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            content.transform.SetParent(panel,false);DLWRadaMobileDialogue.StylePanel(content);
            DLWMarketUi.SetAnchors(content.rectTransform,new Vector2(.035f,.34f),new Vector2(.965f,.79f));
            var body=DLWObjectWindowUi.ScrollText(content.rectTransform,"Description",58);
            if(content.transform.Find("Viewport") is RectTransform viewport)
            {viewport.offsetMin=new Vector2(36,26);viewport.offsetMax=new Vector2(-36,-26);}
            body.enableAutoSizing=false;body.fontSize=58;body.textWrappingMode=TextWrappingModes.Normal;
            body.color=new Color(.94f,.90f,.81f);body.text=GameLocalization.Text(openedStep==0?"dlw.slums.quest.intro_offer":"dlw.slums.quest.family_offer");
            var rewardPanel=new GameObject("RewardPanel",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            rewardPanel.transform.SetParent(panel,false);DLWRadaMobileDialogue.StylePanel(rewardPanel);
            rewardPanel.color=new Color(.91f,.87f,.79f);rewardPanel.raycastTarget=false;
            DLWMarketUi.SetAnchors(rewardPanel.rectTransform,new Vector2(.035f,.205f),new Vector2(.965f,.32f));
            var sol=new GameObject("RewardSolIcon",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            sol.transform.SetParent(rewardPanel.transform,false);sol.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);
            sol.preserveAspect=true;sol.raycastTarget=false;
            DLWMarketUi.SetAnchors(sol.rectTransform,new Vector2(.018f,.16f),new Vector2(.078f,.84f));
            var reward=DLWObjectWindowUi.Label(rewardPanel.rectTransform,"QuestReward",GameLocalization.Text(openedStep==0?"dlw.slums.quest.reward":"dlw.slums.service.housing_reward"),48,new Vector2(.095f,.10f),new Vector2(.98f,.90f));
            reward.enableAutoSizing=false;reward.color=new Color(1f,.80f,.49f);reward.textWrappingMode=TextWrappingModes.Normal;
            var back=DLWObjectWindowUi.Button(panel,"BackToQuestList",GameLocalization.Text("dlw.slums.ui.back"),Back,new Vector2(.045f,.045f),new Vector2(.36f,.175f));
            var originalAccept=next;
            var accept=DLWObjectWindowUi.Button(panel,"AcceptQuest",GameLocalization.Text("dlw.slums.quest.accept"),()=>
            {
                if(originalAccept==null || !originalAccept.interactable)return;
                CloseRadaQuestDetails();originalAccept.onClick.Invoke();
            },new Vector2(.39f,.045f),new Vector2(.955f,.175f));
            foreach(var button in new[]{back,accept})
            {
                DLWRadaMobileDialogue.StyleButton(button);
                DLWStationClickSound.Bind(button);
                if(button==accept)
                {
                    DLWStationNpcDialogueTemplate.ApplyChoice(button,"!");
                    DLWRadaMobileDialogue.StyleButton(button);
                    var contour=button.transform.Find("StationDialogueQuestContour")?.GetComponent<Image>();
                    if(contour!=null)
                    {
                        contour.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsDialogueEdgeTabsV01/quest-contour-v03");
                        contour.overrideSprite=null;contour.type=Image.Type.Sliced;contour.pixelsPerUnitMultiplier=1f;
                        contour.rectTransform.anchorMin=Vector2.zero;contour.rectTransform.anchorMax=Vector2.one;
                        contour.rectTransform.offsetMin=new Vector2(-3,-3);contour.rectTransform.offsetMax=new Vector2(3,3);
                    }
                }
            }
        }
    }
}
