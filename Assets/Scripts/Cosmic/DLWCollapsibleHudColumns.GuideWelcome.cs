using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWCollapsibleHudColumns
    {
        private GameObject slumsGuideOverlay;

        private void BuildSlumsGuideWelcome(int guide,string guideName,string seenKey)
        {
            FindAnyObjectByType<DLWPlayerCapsuleController>()?.HoldPosition();
            if (PlayerPrefs.GetInt(DLWFirstCameraLesson.SaveKey, 0) == 0)
                FindAnyObjectByType<DLWOrbitalZoomController>()?.PrepareFirstCameraLesson(false);
            // Raw Image, deliberately outside Phone390Layout and every rounded-panel helper.
            var shade = GuideImage(null,"GuideTutorialFullscreenShade",new Color(0,0,0,.86f));
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(shade.gameObject,gameObject.scene);
            slumsGuideOverlay = shade.gameObject;
            Stretch(shade.rectTransform); shade.raycastTarget = true;
            var canvas = shade.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 32760;
            shade.gameObject.AddComponent<GraphicRaycaster>();
            DLWGameplayModalGuard.HoldFlight(shade.gameObject);
            var design = MakeRect(shade.rectTransform,"GuideWelcomeDesign");
            design.anchorMin = design.anchorMax = design.pivot = new Vector2(.5f,.5f);
            design.sizeDelta = new Vector2(1600,900);
            var fullscreenFit=design.gameObject.AddComponent<DLWSemQuestFit>();
            fullscreenFit.Parent=shade.rectTransform;fullscreenFit.FillScreen=true;
            var shell = GuideImage(design,"SingleGuideWindowShell",Color.white);
            shell.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsGuideWelcomeV05/shell");
            GuidePlace(shell.rectTransform,0,0,1600,900);
            var title=GuideLabel(design,"Title",GameLocalization.Text("dlw.slums.quest.first_step"),97,79,650,90,54,new Color(.95f,.79f,.54f));
            title.alignment=TextAlignmentOptions.MidlineLeft;
            var sector=GuideLabel(design,"Sector",GameLocalization.Text("dlw.slums.logistics.window.5"),775,79,710,90,38);
            sector.alignment=TextAlignmentOptions.MidlineRight;
            var portraitArea=MakeRect(design,"GuidePortraitArea");GuidePlace(portraitArea,89,230,426,426);
            var picture=GuideImage(portraitArea,"PictureWindow",Color.white);
            Stretch(picture.rectTransform);
            picture.sprite=guide==1?ProfileAvatarResources.GetDeveloperSprite():ProfileAvatarResources.GetWhiteYinSprite();
            picture.preserveAspect=true;
            DLWDialoguePortraitFrame.Decorate(portraitArea,forceSlums:true);
            var name=GuideLabel(design,"Name",guideName,89,681,426,72,48,new Color(.90f,.76f,.55f));name.alignment=TextAlignmentOptions.Center;
            var role=GuideLabel(design,"Role",GameLocalization.Text("dlw.mail.guide"),89,762,426,54,36);role.alignment=TextAlignmentOptions.Center;
            GuideScroll(design,"Message","dlw.hud.guide_camera_welcome",579,235,905,260,64);
            var objectiveCard=GuideImage(design,"ObjectiveCard",Color.white);
            objectiveCard.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsQuestJournalV01/panel");
            objectiveCard.type=Image.Type.Sliced;
            GuidePlace(objectiveCard.rectTransform,566,510,937,202);
            var objectiveIcon=GuideImage(design,"ObjectiveIcon",new Color(1f,.80f,.50f));
            objectiveIcon.sprite=DLWPhoneHudStyle.GetIcon("navigation",simple:true);
            objectiveIcon.preserveAspect=true;GuidePlace(objectiveIcon.rectTransform,590,568,64,64);
            var objectiveHeading=GuideLabel(design,"ObjectiveHeading",GameLocalization.Text("dlw.hud.guide_first_objective_v5"),680,524,790,52,40,new Color(.95f,.79f,.54f));
            objectiveHeading.alignment=TextAlignmentOptions.MidlineLeft;
            GuideScroll(design,"Objective","dlw.hud.guide_camera_objective",680,580,790,120,60);
            var hit=GuideImage(design,"ContinueHit",Color.clear);hit.raycastTarget=true;
            GuidePlace(hit.rectTransform,558,727,955,105);
            var next=hit.gameObject.AddComponent<Button>();next.targetGraphic=hit;
            var label=GuideLabel(hit.transform,"Label",GameLocalization.Text("dlw.hud.guide_next"),0,0,890,105,64,new Color(1f,.87f,.63f));
            Stretch(label.rectTransform);
            label.rectTransform.offsetMin=new Vector2(32,8);
            label.rectTransform.offsetMax=new Vector2(-88,-8);
            label.alignment=TextAlignmentOptions.Center;label.fontSize=64;label.enableAutoSizing=false;
            next.onClick.AddListener(() =>
            {
                PlayerPrefs.SetInt(seenKey,1);PlayerPrefs.Save();
                QueueQuestNavigationLesson();
                shade.gameObject.SetActive(false);Destroy(shade.gameObject);slumsGuideOverlay=null;
            });
            DLWStationClickSound.Bind(next);
        }

        private static Image GuideImage(Transform parent,string name,Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);image.color=color;image.raycastTarget=false;return image;
        }

        private static void GuidePlace(RectTransform rect,float x,float y,float w,float h)
        {
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);
        }

        private static TMP_Text GuideLabel(Transform parent,string name,string value,float x,float y,float w,float h,float size,Color? color=null)
        {
            TMP_Text label=DLWObjectWindowUi.Label(parent,name,value,size,Vector2.zero,Vector2.one);
            GuidePlace(label.rectTransform,x,y,w,h);label.enableAutoSizing=false;
            label.color=color??new Color(.86f,.81f,.72f);label.alignment=TextAlignmentOptions.TopLeft;
            label.raycastTarget=false;label.textWrappingMode=TextWrappingModes.Normal;return label;
        }

        private static void GuideScroll(RectTransform parent,string name,string key,float x,float y,float w,float h,float size)
        {
            var viewport=GuideImage(parent,name+"Viewport",Color.clear);viewport.raycastTarget=true;
            GuidePlace(viewport.rectTransform,x,y,w,h);viewport.gameObject.AddComponent<RectMask2D>();
            var label=GuideLabel(viewport.transform,name,GameLocalization.Text(key),0,0,w,h,size);
            label.overflowMode=TextOverflowModes.Overflow;
            label.rectTransform.anchorMin=new Vector2(0,1);label.rectTransform.anchorMax=Vector2.one;
            label.rectTransform.sizeDelta=new Vector2(0,h);
            var fit=label.gameObject.AddComponent<ContentSizeFitter>();fit.verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport.rectTransform;
            scroll.content=label.rectTransform;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;
        }
    }
}
