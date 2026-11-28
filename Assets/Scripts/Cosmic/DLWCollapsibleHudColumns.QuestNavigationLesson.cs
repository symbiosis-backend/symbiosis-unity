using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWCollapsibleHudColumns
    {
        internal static void HideArrivalForQuestLesson()
        {
            if(current!=null && current.arrivalNotice!=null)
                current.arrivalNotice.gameObject.SetActive(false);
        }

        internal static void ResetFirstStepGuide()
        {
            DLWQuestNavigationLesson.CancelActive();
            DLWFirstCameraLesson.CancelActive();
            DLWStationSelectionCoordinator.CancelSelection();
            if(current==null)return;
            if(current.navigationLessonWait!=null)current.StopCoroutine(current.navigationLessonWait);
            current.navigationLessonWait=null;current.guideTutorialChecked=false;
            if(current.slumsGuideOverlay!=null){Destroy(current.slumsGuideOverlay);current.slumsGuideOverlay=null;}
        }

        private Coroutine navigationLessonWait;
        internal static bool FirstNavigationLessonCompleted => current != null &&
            PlayerPrefs.GetInt(current.NavigationLessonKey,0) == 2;
        // Legacy persistence key, now acknowledged by choosing the actual station.
        internal static string FirstStationLessonProgressKey => current != null ? current.NavigationLessonKey : null;
        private string NavigationLessonKey => "DynastyLegacy.QuestNavigationLesson." +
            ProfileService.I?.Current?.PublicPlayerId + "." + DLWOnlineCharacterRosterService.ActiveCharacterId;

        private void QueueQuestNavigationLesson()
        {
            PlayerPrefs.SetInt(NavigationLessonKey, 1); PlayerPrefs.Save();
            ResumeQuestNavigationLesson();
        }

        private void ResumeQuestNavigationLesson()
        {
            if (navigationLessonWait == null && PlayerPrefs.GetInt(NavigationLessonKey, 0) == 1)
                navigationLessonWait = StartCoroutine(WaitForQuestNavigationLesson());
        }

        private IEnumerator WaitForQuestNavigationLesson()
        {
            string key = NavigationLessonKey;
            // Do not retrofit a mandatory lesson onto characters who already navigated to the hive.
            string cameraKey = DLWFirstCameraLesson.SaveKey;
            while (key == NavigationLessonKey && DLWMissingChildQuest.FirstStepPending &&
                PlayerPrefs.GetInt(cameraKey, 0) < 2)
            {
                if (!DLWGameplayModalGuard.HasVisibleModal && DLWFirstCameraLesson.ActiveOverlay == null)
                {
                    var zoom = FindAnyObjectByType<DLWOrbitalZoomController>();
                    if (zoom != null && zoom.enabled) DLWFirstCameraLesson.Show(phone, zoom, cameraKey);
                }
                yield return null;
            }
            if (key != NavigationLessonKey || !DLWMissingChildQuest.FirstStepPending)
            { navigationLessonWait = null; yield break; }
            while (key == NavigationLessonKey && phone != null && gameObject.scene.name == "DLW_ShadowsQuarter")
            {
                if (!DLWGameplayModalGuard.HasVisibleModal)
                {
                    if (DLWStationSelectionCoordinator.ShowFirstStationLesson(phone, key)) break;
                }
                yield return null;
            }
            navigationLessonWait = null;
        }
    }

    // A full-screen raycast shield with one proxy for the actual HUD action.
    internal sealed class DLWQuestNavigationLesson : MonoBehaviour
    {
        private RectTransform root, sourceRect, proxyRect, note, tether, highlight;
        private TMP_Text explanation, explanationTitle;
        private Button hideHintButton,understoodHintButton;
        private TMP_Text hideHintLabel;
        private RectTransform counterContour, counterArtwork;
        private RectTransform divider, accent, tetherStart, tetherEnd;
        private Canvas liftedCanvas;
        private GraphicRaycaster liftedRaycaster;
        private bool addedCanvas,addedRaycaster,oldOverride;
        private int oldSorting;
        private string oldSortingLayer;
        private GameObject hiddenHotspotGlass;
        private bool oldHotspotGlassActive;
        private Button source;
        private Button.ButtonClickedEvent originalClick, tutorialClick;
        private bool persistCompletion;
        private static DLWQuestNavigationLesson activeLesson;
        internal static GameObject ActiveOverlay => activeLesson != null && activeLesson.gameObject.activeInHierarchy ? activeLesson.gameObject : null;
        internal static void CancelActive()
        {
            var lesson=activeLesson;
            if(lesson==null)return;
            var overlay=lesson.gameObject;
            activeLesson=null;
            // OnDisable clears activeLesson synchronously; retain the actual object.
            overlay.SetActive(false);
#if UNITY_EDITOR
            if(!Application.isPlaying){DestroyImmediate(overlay);return;}
#endif
            Destroy(overlay);
        }
        private void OnDisable()
        {
            if(activeLesson==this)activeLesson=null;
            if(source!=null && source.onClick==tutorialClick)source.onClick=originalClick;
            if(hiddenHotspotGlass!=null)hiddenHotspotGlass.SetActive(oldHotspotGlassActive);
            if(liftedRaycaster!=null && addedRaycaster)Destroy(liftedRaycaster);
            if(liftedCanvas!=null)
            {
                if(addedCanvas)Destroy(liftedCanvas);
                else {liftedCanvas.overrideSorting=oldOverride;liftedCanvas.sortingOrder=oldSorting;liftedCanvas.sortingLayerName=oldSortingLayer;}
            }
        }
        private string savedKey, character;
        private Canvas sourceCanvas;
        private readonly Vector3[] corners = new Vector3[4];

        internal static void Show(RectTransform parent, Button target, string key, string explanationKey = "dlw.hud.guide_navigation_lesson", bool persist = true, string hideForeverKey = null, string hideForeverCaption = null, string dismissCaption = null)
        {
            DLWCollapsibleHudColumns.HideArrivalForQuestLesson();
            var go = new GameObject("QuestNavigationLesson", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
            // A root overlay Canvas cannot inherit the Phone390 scale, safe-area clip or masks.
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go,parent.gameObject.scene);
            var rt = go.GetComponent<RectTransform>(); DLWMarketUi.SetAnchors(rt, Vector2.zero, Vector2.one);
            var canvas = go.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.overrideSorting = true; canvas.sortingOrder = 32762;
            go.GetComponent<Image>().color = new Color(0,0,0,.78f);
            DLWGameplayModalGuard.HoldFlight(go);
            FindAnyObjectByType<DLWPlayerCapsuleController>()?.HoldPosition();
            var lesson = go.AddComponent<DLWQuestNavigationLesson>();
            activeLesson=lesson; lesson.persistCompletion=persist;
            lesson.root = rt; lesson.source = target; lesson.sourceRect = (RectTransform)target.transform;
            lesson.sourceCanvas = target.GetComponentInParent<Canvas>(); lesson.savedKey = key;
            lesson.character = DLWOnlineCharacterRosterService.ActiveCharacterId;
            // Lift the real control above the dimmer. No copied button, text or callback proxy.
            bool stationTarget=target.GetComponent<DLWStationSelectionHit>()!=null&&target.transform.parent!=null;
            // A transparent hit button alone would leave the actual distant station
            // under the shade. Lift its artwork and quest contour together.
            GameObject liftRoot=stationTarget?target.transform.parent.gameObject:target.gameObject;
            lesson.liftedCanvas=liftRoot.GetComponent<Canvas>();
            lesson.addedCanvas=lesson.liftedCanvas==null;
            if(lesson.addedCanvas)lesson.liftedCanvas=liftRoot.AddComponent<Canvas>();
            lesson.oldOverride=lesson.liftedCanvas.overrideSorting;
            lesson.oldSorting=lesson.liftedCanvas.sortingOrder;
            lesson.oldSortingLayer=lesson.liftedCanvas.sortingLayerName;
            lesson.liftedCanvas.overrideSorting=true;lesson.liftedCanvas.sortingOrder=32763;
            lesson.liftedRaycaster=liftRoot.GetComponent<GraphicRaycaster>();
            lesson.addedRaycaster=lesson.liftedRaycaster==null;
            if(lesson.addedRaycaster)lesson.liftedRaycaster=liftRoot.AddComponent<GraphicRaycaster>();
            lesson.originalClick=target.onClick;
            lesson.tutorialClick=new Button.ButtonClickedEvent();
            lesson.tutorialClick.AddListener(()=>
            {
                // Docking validates movement/modal state inside its real click callback.
                // Release only this lesson's hold before that validation, not afterwards.
                var guard=go.GetComponent<DLWGameplayModalGuard>();
                if(guard!=null)guard.enabled=false;
            });
            lesson.tutorialClick.AddListener(lesson.originalClick.Invoke);
            lesson.tutorialClick.AddListener(lesson.Accept);
            target.onClick=lesson.tutorialClick;
            lesson.proxyRect=new GameObject("TargetBounds",typeof(RectTransform)).GetComponent<RectTransform>();
            lesson.proxyRect.SetParent(rt,false);
            if(target.name=="ConversationHit" || target.name=="managementHit" || target.name=="restHit" || target.name=="hygieneHit" || target.name=="storageHit" || target.name=="conditionHit" || target.name=="suppliesHit")
            {
                var glass=target.transform.Find("GlassSurface");
                if(glass!=null){lesson.hiddenHotspotGlass=glass.gameObject;lesson.oldHotspotGlassActive=glass.gameObject.activeSelf;glass.gameObject.SetActive(false);}
                foreach(var graphic in target.transform.parent.GetComponentsInChildren<Image>(true))
                {
                    string focusName=target.name=="ConversationHit"?"ConversationFocus":target.name.Substring(0,target.name.Length-3)+"DoorFocus";
                    if(graphic.name!=focusName)continue;
                    var contour=lesson.CreateImage(rt,"CounterObjectContour",Color.white);
                    contour.sprite=graphic.sprite;lesson.counterContour=contour.rectTransform;
                    lesson.counterArtwork=graphic.rectTransform;break;
                }
            }
            if(target.name=="conditionHit" || target.name=="suppliesHit" || target.name=="upgradesHit" || target.name=="ElectricPanelHit")
            {
                string contourName=target.name=="ElectricPanelHit"?"ElectricPanelContour":target.name=="conditionHit"?"conditionSelectionContour":target.name=="upgradesHit"?"upgradesSelectionContour":"suppliesSelectionContour";
                foreach(var sourceContour in target.transform.parent.GetComponentsInChildren<DLWHomeManagementContour>(true))
                {
                    if(sourceContour.name!=contourName)continue;
                    var contour=new GameObject("ManagementObjectContour",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeManagementContour)).GetComponent<DLWHomeManagementContour>();
                    contour.transform.SetParent(rt,false);contour.CopyFrom(sourceContour);
                    contour.color=new Color(1f,.80f,.25f);contour.raycastTarget=false;
                    lesson.counterContour=contour.rectTransform;lesson.counterArtwork=sourceContour.rectTransform;break;
                }
            }
            Image highlightImage=lesson.CreateImage(rt,"YellowButtonPerimeter",Color.white);
            highlightImage.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstHiveTutorialV01/navigation-button-contour");
            highlightImage.type=Image.Type.Sliced;
            lesson.highlight=highlightImage.rectTransform;
            if(stationTarget)highlightImage.gameObject.SetActive(false);
            Image noteImage=lesson.CreateImage(rt,"NavigationExplanation",Color.white);
            noteImage.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/FirstHiveTutorialV01/tutorial-callout-v03");noteImage.type=Image.Type.Sliced;
            lesson.note=noteImage.rectTransform;lesson.note.pivot=new Vector2(.5f,.5f);
            noteImage.pixelsPerUnitMultiplier=1;
            string copy=GameLocalization.Text(explanationKey);
            int split=copy.IndexOf('\n');
            string title=split>=0?copy.Substring(0,split):copy;
            string body=split>=0?copy.Substring(split+1):"";
            lesson.explanationTitle=DLWObjectWindowUi.Label(lesson.note,"Heading",title,26,Vector2.zero,Vector2.one);
            lesson.explanationTitle.enableAutoSizing=false;lesson.explanationTitle.fontStyle=FontStyles.Bold;
            lesson.explanationTitle.color=new Color(1,.81f,.5f);lesson.explanationTitle.alignment=TextAlignmentOptions.TopLeft;
            TMP_Text label=DLWObjectWindowUi.Label(lesson.note,"Explanation",body,22f,Vector2.zero,Vector2.one);
            lesson.explanation=label;label.enableAutoSizing=false;
            label.color=new Color(.94f,.90f,.81f);label.alignment=TextAlignmentOptions.TopLeft;
            label.textWrappingMode=TextWrappingModes.Normal;
            if(!string.IsNullOrEmpty(hideForeverKey))
            {
                lesson.understoodHintButton=DLWObjectWindowUi.Button(lesson.note,"UnderstoodHint",
                    DLWMissingChildQuest.HomeGiftText("hint_understood"),lesson.Accept,Vector2.zero,Vector2.one);
                lesson.hideHintButton=DLWObjectWindowUi.Button(lesson.note,"HideHint",hideForeverCaption,null,Vector2.zero,Vector2.one);
                DLWRadaMobileDialogue.StyleButton(lesson.understoodHintButton);
                DLWRadaMobileDialogue.StyleButton(lesson.hideHintButton);
                lesson.hideHintLabel=lesson.hideHintButton.GetComponentInChildren<TMP_Text>(true);
                lesson.hideHintButton.onClick.AddListener(()=>
                {
                    PlayerPrefs.SetInt(hideForeverKey,1);PlayerPrefs.Save();lesson.Accept();
                });
                DLWStationClickSound.Bind(lesson.understoodHintButton);
                DLWStationClickSound.Bind(lesson.hideHintButton);
            }
            if(lesson.understoodHintButton==null && !string.IsNullOrEmpty(dismissCaption))
            {
                lesson.understoodHintButton=DLWObjectWindowUi.Button(lesson.note,"DismissHint",dismissCaption,lesson.Accept,Vector2.zero,Vector2.one);
                DLWRadaMobileDialogue.StyleButton(lesson.understoodHintButton);
                DLWStationClickSound.Bind(lesson.understoodHintButton);
            }
            lesson.divider=lesson.CreateImage(lesson.note,"HeaderSeam",new Color(.47f,.39f,.29f)).rectTransform;
            lesson.accent=lesson.CreateImage(lesson.note,"CopperAccent",new Color(.75f,.57f,.34f)).rectTransform;
            lesson.tetherStart=lesson.CreateImage(rt,"TargetPin",new Color(1,.81f,.25f)).rectTransform;
            lesson.tetherEnd=lesson.CreateImage(rt,"CardPin",new Color(1,.81f,.25f)).rectTransform;
            lesson.tether=lesson.CreateImage(rt,"YellowTether",new Color(1f,.81f,.18f)).rectTransform;
            lesson.tether.pivot=new Vector2(0,.5f);
            Canvas.ForceUpdateCanvases();
            lesson.LateUpdate();
        }

        private Image CreateImage(Transform parent,string name,Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);image.color=color;image.raycastTarget=false;return image;
        }

        private void LateUpdate()
        {
            if(source==null || !source.gameObject.activeInHierarchy || character!=DLWOnlineCharacterRosterService.ActiveCharacterId)
            {gameObject.SetActive(false);Destroy(gameObject);return;}
            sourceRect.GetWorldCorners(corners);
            Camera camera=sourceCanvas!=null && sourceCanvas.renderMode!=RenderMode.ScreenSpaceOverlay ? sourceCanvas.worldCamera : null;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(camera,corners[0]),null,out var min);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(camera,corners[2]),null,out var max);
            proxyRect.anchorMin=proxyRect.anchorMax=proxyRect.pivot=new Vector2(.5f,.5f);
            proxyRect.localScale=Vector3.one;
            proxyRect.anchoredPosition=(min+max)*.5f;proxyRect.sizeDelta=max-min;
            highlight.anchorMin=highlight.anchorMax=highlight.pivot=new Vector2(.5f,.5f);
            highlight.anchoredPosition=proxyRect.anchoredPosition;highlight.sizeDelta=proxyRect.sizeDelta+new Vector2(10,10);
            if(counterContour!=null && counterArtwork!=null)
            {
                highlight.gameObject.SetActive(false);
                counterArtwork.GetWorldCorners(corners);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(camera,corners[0]),null,out var contourMin);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root,RectTransformUtility.WorldToScreenPoint(camera,corners[2]),null,out var contourMax);
                counterContour.anchorMin=counterContour.anchorMax=counterContour.pivot=new Vector2(.5f,.5f);
                counterContour.anchoredPosition=(contourMin+contourMax)*.5f;
                counterContour.sizeDelta=contourMax-contourMin;
            }
            // Size by the game viewport, not a tiny fixed physical-pixel cap in Game View.
            float width=Mathf.Min(root.rect.width*.50f,root.rect.width-32f);
            float clearance=Mathf.Max(24f,root.rect.width*.025f);
            float leftSpace=min.x-root.rect.xMin-clearance-24f,rightSpace=root.rect.xMax-max.x-clearance-24f;
            bool noteOnLeft=leftSpace>=rightSpace;
            if(understoodHintButton!=null)width=Mathf.Min(width,Mathf.Max(leftSpace,rightSpace));
            float textSize=Mathf.Clamp(root.rect.height*.0625f,28f,72f);
            float padding=Mathf.Clamp(root.rect.height*.035f,20f,36f);
            explanation.fontSize=textSize;explanation.margin=Vector4.zero;
            explanationTitle.fontSize=textSize*1.08f;explanationTitle.margin=Vector4.zero;
            float innerWidth=width-padding*2f;
            float headingHeight=explanationTitle.GetPreferredValues(explanationTitle.text,innerWidth,0).y+8;
            float bodyHeight=explanation.GetPreferredValues(explanation.text,innerWidth,0).y+8;
            float gap=textSize*.55f;
            float checkboxHeight=understoodHintButton!=null?textSize*1.85f:0f;
            float height=padding*2f+headingHeight+gap+bodyHeight+(understoodHintButton!=null?gap+checkboxHeight:0f);
            if(hideHintButton!=null)
            {
                float rowY=padding+headingHeight+gap+bodyHeight+gap;
                float buttonGap=16f,leftWidth=innerWidth*.30f;
                PlaceNotePart(understoodHintButton.image.rectTransform,padding,rowY,leftWidth,checkboxHeight);
                PlaceNotePart(hideHintButton.image.rectTransform,padding+leftWidth+buttonGap,rowY,innerWidth-leftWidth-buttonGap,checkboxHeight);
                foreach(var button in new[]{understoodHintButton,hideHintButton})
                {
                    var caption=button.GetComponentInChildren<TMP_Text>(true);
                    caption.fontSize=textSize*.72f;caption.enableAutoSizing=false;
                    caption.alignment=TextAlignmentOptions.Center;caption.textWrappingMode=TextWrappingModes.Normal;
                    caption.margin=new Vector4(10,4,10,4);
                }
            }
            if(understoodHintButton!=null && hideHintButton==null)
            {
                float rowY=padding+headingHeight+gap+bodyHeight+gap;
                PlaceNotePart(understoodHintButton.image.rectTransform,padding,rowY,innerWidth,checkboxHeight);
                var caption=understoodHintButton.GetComponentInChildren<TMP_Text>(true);
                caption.fontSize=textSize*.86f;caption.enableAutoSizing=false;
                caption.alignment=TextAlignmentOptions.Center;caption.textWrappingMode=TextWrappingModes.Normal;
                caption.margin=new Vector4(14,6,14,6);
            }
            PlaceNotePart(explanationTitle.rectTransform,padding,padding,innerWidth,headingHeight);
            PlaceNotePart(divider,padding,padding+headingHeight+gap*.35f,innerWidth,1.5f);
            PlaceNotePart(explanation.rectTransform,padding,padding+headingHeight+gap,innerWidth,bodyHeight);
            PlaceNotePart(accent,11,padding,3,headingHeight);
            float below=min.y-height*.5f-28;
            float y=below>=root.rect.yMin+height*.5f+12 ? below : max.y+height*.5f+28;
            y=Mathf.Clamp(y,root.rect.yMin+height*.5f+12,root.rect.yMax-height*.5f-12);
            float x=Mathf.Clamp((min.x+max.x)*.5f,root.rect.xMin+width*.5f+12,root.rect.xMax-width*.5f-12);
            if(understoodHintButton!=null)
            {
                // Choose the clear side of the object instead of covering its silhouette.
                x=noteOnLeft?root.rect.xMin+width*.5f+12f:root.rect.xMax-width*.5f-12f;
                y=Mathf.Clamp((min.y+max.y)*.5f,root.rect.yMin+height*.5f+12,root.rect.yMax-height*.5f-12);
            }
            note.anchorMin=note.anchorMax=new Vector2(.5f,.5f);note.anchoredPosition=new Vector2(x,y);note.sizeDelta=new Vector2(width,height);
            Vector2 from=new Vector2((min.x+max.x)*.5f,y<min.y?min.y-7:max.y+7);
            Vector2 to=new Vector2(x,y+(y<min.y?height*.5f:-height*.5f));Vector2 delta=to-from;
            if(understoodHintButton!=null)
            {
                from=new Vector2(noteOnLeft?min.x-8f:max.x+8f,(min.y+max.y)*.5f);
                to=new Vector2(x+(noteOnLeft?width*.5f:-width*.5f),y);delta=to-from;
            }
            tether.anchorMin=tether.anchorMax=new Vector2(.5f,.5f);tether.anchoredPosition=from;tether.sizeDelta=new Vector2(delta.magnitude,2);
            tether.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
            foreach(var pin in new[]{tetherStart,tetherEnd})
            { pin.anchorMin=pin.anchorMax=pin.pivot=new Vector2(.5f,.5f);pin.sizeDelta=new Vector2(6,6);pin.localRotation=Quaternion.Euler(0,0,45); }
            tetherStart.anchoredPosition=from;tetherEnd.anchoredPosition=to;
        }

        private static void PlaceNotePart(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
            rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
        }

        private void Accept()
        {
            gameObject.SetActive(false); // Release our flight/modal hold before invoking navigation.
            if(persistCompletion) { PlayerPrefs.SetInt(savedKey,2);PlayerPrefs.Save(); }
            // The real Button already dispatched its own action exactly once.
            Destroy(gameObject);
        }
    }
}
