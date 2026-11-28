using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [DefaultExecutionOrder(220)]
    internal sealed class DLWStationSelectionCoordinator : MonoBehaviour
    {
        private sealed class Entry
        {
            internal RectTransform Target, UiRoot;
            internal DLWStationSilhouetteCollision Shape;
            internal Button HitButton;
            internal readonly List<DLWObjectActionRuntime> Runtimes = new List<DLWObjectActionRuntime>();
        }

        private static DLWStationSelectionCoordinator active;
        private readonly Dictionary<RectTransform,Entry> entries = new Dictionary<RectTransform,Entry>();
        private RectTransform worldRoot;
        private DLWOrbitalZoomController zoom;
        private DLWStationSelectionContour contour;
        private Entry selected;
        private DLWObjectActionRuntime queuedRuntime;
        private RectTransform queuedTarget;
        private DLWPlayerCapsuleController queuedPlayer;
        private string queuedCharacter, queuedNavigationName;
        private float queueDeadline;
        private bool queueArrived;
        private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
        private Vector2 pointerStart;
        private bool pointerTracking;
        private int selectedAtFrame=-10;
        private string selectedCharacter;

        internal static RectTransform SelectedStation => active?.selected?.Target;
        internal static bool ActionsExpanded => active != null && active.selected != null;

        internal static bool Register(DLWObjectActionRuntime runtime, RectTransform target, RectTransform uiRoot)
        {
            if (runtime == null || target == null || uiRoot == null || !IsStation(target)) return false;
            RectTransform world = FindWorldRoot(target);
            if (world == null) return false;
            var coordinator = world.GetComponent<DLWStationSelectionCoordinator>();
            if (!runtime.SelectionEligible)
            {
                coordinator?.UnregisterRuntime(runtime,target);
                return false;
            }
            if (coordinator == null) coordinator = world.gameObject.AddComponent<DLWStationSelectionCoordinator>();
            coordinator.worldRoot = world;
            coordinator.zoom = world.GetComponent<DLWOrbitalZoomController>();
            active = coordinator;
            coordinator.RegisterRuntime(runtime,target,uiRoot);
            return true;
        }

        internal static bool IsManaged(RectTransform target) => active != null && target != null && active.entries.ContainsKey(target);
        internal static bool IsSelected(RectTransform target) => active?.selected?.Target == target;
        internal static Button FirstStationTutorialButton
        {
            get
            {
                if(active==null)return null;
                foreach(var entry in active.entries.Values)
                    if(entry.Target!=null&&entry.Target.name=="SlumsHive01"&&entry.HitButton!=null&&
                        entry.HitButton.gameObject.activeInHierarchy&&entry.HitButton.interactable)return entry.HitButton;
                return null;
            }
        }
        internal static bool ShowFirstStationLesson(RectTransform parent,string progressKey=null)
        {
            if(parent==null||active==null||active.queuedRuntime!=null||DLWQuestNavigationLesson.ActiveOverlay!=null||
                DLWGameplayModalGuard.HasVisibleModal||DLWStationEntryRuntime.HasActiveStationPresentation)return false;
            Button target=FirstStationTutorialButton;
            if(target==null)return false;
            // Put the real distant target on screen; never fly merely to show its hint.
            active.zoom?.PrepareStationLessonOverview();
            DLWQuestNavigationLesson.Show(parent,target,progressKey,"dlw.hud.guide_expand_station",persist:!string.IsNullOrEmpty(progressKey));
            return true;
        }
        internal static void Select(RectTransform target)
        {
            if (active != null && target != null && active.entries.TryGetValue(target,out var entry)) active.SelectEntry(entry);
        }
        internal static bool TryFocusQuestStation(RectTransform target)
        {
            if(!IsManaged(target))return false;
            Select(target);
            return IsSelected(target);
        }
        internal static void CancelSelection() => active?.ClearSelection(true);
        internal static void ClearFromBlankTap() => active?.ClearSelection(true);
        internal static bool QueueRemoteEnter(DLWObjectActionRuntime runtime,RectTransform target) =>
            active != null && active.BeginRemoteEnter(runtime,target);
        internal static void ReleaseFocusForAction(RectTransform target)
        {
            if(active != null && active.selected?.Target==target) active.ReleaseSelectionPresentation(true);
        }

        private static bool IsStation(RectTransform target) =>
            target.GetComponent<DLWOrbitalObstacle>() != null &&
            target.GetComponentInChildren<DLWWorldInteractionTarget>(true) == null;
        private static RectTransform FindWorldRoot(RectTransform target)
        {
            RectTransform value=target;
            while(value!=null&&value.name!="WorldObjects")value=value.parent as RectTransform;
            return value;
        }

        private void RegisterRuntime(DLWObjectActionRuntime runtime,RectTransform target,RectTransform uiRoot)
        {
            if(!entries.TryGetValue(target,out var entry))
            {
                entry=new Entry{Target=target,UiRoot=uiRoot};
                DLWStationSilhouetteCollision.TryCreate(target,worldRoot,out entry.Shape);
                entry.HitButton=CreateHit(entry);
                entries.Add(target,entry);
            }
            if(!entry.Runtimes.Contains(runtime))entry.Runtimes.Add(runtime);
        }

        private void UnregisterRuntime(DLWObjectActionRuntime runtime,RectTransform target)
        {
            if(target==null||!entries.TryGetValue(target,out var entry))return;
            entry.Runtimes.Remove(runtime);
            if(entry.Runtimes.Count>0)return;
            if(selected==entry)ClearSelection(true);
            if(entry.HitButton!=null)Destroy(entry.HitButton.gameObject);
            entries.Remove(target);
        }

        private Button CreateHit(Entry entry)
        {
            var go=new GameObject("StationSelectionHit",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(DLWStationSelectionButton),typeof(DLWStationSelectionHit));
            var rect=(RectTransform)go.transform;rect.SetParent(entry.Target,false);
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=true;
            var button=go.GetComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
            // The tutorial invokes this Button directly; pointer input is additionally
            // filtered by DLWStationSelectionHit to the non-transparent silhouette.
            button.onClick.AddListener(()=>{if(entry.Target!=null)SelectEntry(entry);});
            go.GetComponent<DLWStationSelectionHit>().Configure(this,entry.Target);
            return button;
        }

        private bool Hit(Entry entry,Vector2 screen,Camera camera)
        {
            if(entry.Shape!=null&&entry.Shape.IsValid&&RectTransformUtility.ScreenPointToLocalPointInRectangle(worldRoot,screen,camera,out var point))
                return entry.Shape.Contains(point,0f);
            return RectTransformUtility.RectangleContainsScreenPoint(entry.Target,screen,camera);
        }
        internal bool IsHit(RectTransform target,Vector2 screen,Camera camera) =>
            target!=null&&entries.TryGetValue(target,out var entry)&&Hit(entry,screen,camera);
        private void SelectEntry(Entry entry)
        {
            if(entry==null||entry.Target==null)return;
            bool ownLesson=entry.Target.name=="SlumsHive01"&&DLWMissingChildQuest.FirstStepPending&&
                DLWQuestNavigationLesson.ActiveOverlay!=null;
            if(DLWStationEntryRuntime.HasActiveStationPresentation||DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen||
                DLWCollapsibleHudColumns.IsGuideTutorialActive&&!ownLesson||
                DLWGameplayModalGuard.HasVisibleModalExcept(ownLesson?DLWQuestNavigationLesson.ActiveOverlay:null))return;
            if(selected!=entry){CancelQueue(true);HideRows();selected=entry;}
            selectedAtFrame=Time.frameCount;
            selectedCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;
            if(contour==null)contour=DLWStationSelectionContour.Create(worldRoot);
            contour.SetTarget(entry.Target,entry.Shape);contour.SetVisible(true);
            if(zoom!=null)zoom.SelectedStationFocus=entry.Target;
            RefreshRows();
        }
        private void ReleaseSelectionPresentation(bool shipView = false)
        {
            HideRows();var previous=selected?.Target;selected=null;
            selectedCharacter=null;
            contour?.SetTarget(null,null);
            if(zoom!=null&&zoom.SelectedStationFocus==previous)zoom.SelectedStationFocus=null;
            if(shipView&&zoom!=null)zoom.FrameShipForStationApproach();
            DLWQuestNavigationLesson.CancelActive();
        }
        private void ClearSelection(bool cancelNavigation){CancelQueue(cancelNavigation);ReleaseSelectionPresentation();}

        private void LateUpdate()
        {
            if(active!=this)return;TickQueue();
            if(selected!=null&&(selected.Target==null||selectedCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId))
                ClearSelection(true);
            if(selected==null){TryShowFirstHiveLesson();return;}
            bool suppress=DLWStationEntryRuntime.HasActiveStationPresentation||
                DLWGameplayModalGuard.HasVisibleModalExcept(DLWQuestNavigationLesson.ActiveOverlay)||
                DLWCharacterQuickSlotsRuntime.IsMenuOverlayOpen||DLWCollapsibleHudColumns.IsGuideTutorialActive;
            contour?.SetVisible(!suppress);if(suppress)HideRows();else RefreshRows();
        }

        private void Update()
        {
            if(active!=this||(selected==null&&queuedRuntime==null)){pointerTracking=false;return;}
            if(DLWOrbitalZoomController.BlocksWorldPointer||DLWGameplayModalGuard.HasVisibleModal)
            {pointerTracking=false;return;}
            var touchscreen=Touchscreen.current;
            if(touchscreen!=null)
            {
                var touch=touchscreen.primaryTouch;Vector2 point=touch.position.ReadValue();
                if(touch.press.wasPressedThisFrame){pointerTracking=!IsInteractiveAt(point);pointerStart=point;}
                if(touch.press.isPressed)return;
                if(touch.press.wasReleasedThisFrame)
                {
                    bool clear=pointerTracking&&!IsInteractiveAt(point)&&(point-pointerStart).sqrMagnitude<144f&&Time.frameCount>selectedAtFrame;
                    pointerTracking=false;if(clear)ClearSelection(true);return;
                }
            }
            var mouse=Mouse.current;if(mouse==null)return;Vector2 mousePoint=mouse.position.ReadValue();
            if(mouse.leftButton.wasPressedThisFrame){pointerTracking=!IsInteractiveAt(mousePoint);pointerStart=mousePoint;}
            if(mouse.leftButton.wasReleasedThisFrame)
            {
                bool clear=pointerTracking&&!IsInteractiveAt(mousePoint)&&(mousePoint-pointerStart).sqrMagnitude<144f&&Time.frameCount>selectedAtFrame;
                pointerTracking=false;if(clear)ClearSelection(true);
            }
        }

        private bool IsInteractiveAt(Vector2 point)
        {
            if(EventSystem.current==null)return false;
            pointerHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},pointerHits);
            foreach(var result in pointerHits)
            {
                Transform hit=result.gameObject.transform;
                if(hit.GetComponentInParent<DLWStationSelectionHit>()!=null||hit.GetComponentInParent<DLWWorldInteractionTarget>()!=null)return true;
                if(worldRoot!=null&&(hit==worldRoot||hit.IsChildOf(worldRoot)))continue;
                if(hit.GetComponentInParent<Selectable>()!=null||hit.GetComponentInParent<IPointerClickHandler>()!=null||
                    hit.GetComponentInParent<IPointerDownHandler>()!=null||hit.GetComponentInParent<IDragHandler>()!=null)return true;
            }
            return false;
        }
        private void TryShowFirstHiveLesson()
        {
            // Enter clears selection while its approach is still in progress. Do not
            // reopen the selection lesson: Show holds flight and cancels that route.
            if(queuedRuntime!=null||DLWStationEntryRuntime.HasActiveStationPresentation)return;
            if(!DLWMissingChildQuest.FirstStepPending||!DLWCollapsibleHudColumns.FirstNavigationLessonCompleted||
                DLWQuestNavigationLesson.ActiveOverlay!=null||DLWGameplayModalGuard.HasVisibleModal)return;
            Button target=FirstStationTutorialButton;
            if(target==null)return;
            foreach(var entry in entries.Values)
                if(entry.HitButton==target){ShowFirstStationLesson(entry.UiRoot);return;}
        }
        private void RefreshRows()
        {
            if(selected==null)return;DLWObjectActionRuntime preferred=null;int score=int.MinValue;
            for(int i=selected.Runtimes.Count-1;i>=0;i--){var runtime=selected.Runtimes[i];if(runtime==null){selected.Runtimes.RemoveAt(i);continue;}
                if(!runtime.SelectionEligible||runtime.SelectionTarget!=selected.Target)continue;
                if(runtime.SelectionScore>score){score=runtime.SelectionScore;preferred=runtime;}}
            foreach(var runtime in selected.Runtimes)if(runtime!=null&&runtime.SelectionEligible)runtime.RefreshSelectionPresentation(runtime==preferred);
        }
        private void HideRows(){if(selected==null)return;foreach(var runtime in selected.Runtimes)runtime?.RefreshSelectionPresentation(false);}

        private bool BeginRemoteEnter(DLWObjectActionRuntime runtime,RectTransform target)
        {
            if(runtime==null||selected?.Target!=target)return false;
            if(!DLWSpyContracts.AllowsObjectAction(target))
            {runtime.ShowSelectionFeedback("dlw.station.selection.unavailable");return false;}
            var player=worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if(player==null||player.IsMovementLocked||!DLWOnlineWorldRuntime.CanUseServerWorld)
            {runtime.ShowSelectionFeedback("dlw.station.selection.unavailable");return false;}
            CancelQueue(true);
            queuedRuntime=runtime;queuedTarget=target;queuedPlayer=player;
            queuedCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;queuedNavigationName=runtime.SelectionTitle?.Trim();
            queueDeadline=Time.unscaledTime+180f;queueArrived=false;player.NavigationArrived+=OnArrived;
            if(!player.NavigateTo(target,queuedNavigationName,650f))
            {CancelQueue(false);runtime.ShowSelectionFeedback("dlw.station.selection.unreachable");return false;}
            queuedNavigationName=player.NavigationTargetName;
            ReleaseSelectionPresentation(true);
            return true;
        }
        private void OnArrived(string name){if(queuedPlayer!=null&&name==queuedNavigationName)queueArrived=true;}
        private void TickQueue()
        {
            if(queuedRuntime==null)return;
            if(queuedTarget==null||queuedRuntime.SelectionTarget!=queuedTarget||queuedCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId)
            {FailQueue("dlw.station.selection.interrupted",true);return;}
            if(Time.unscaledTime>=queueDeadline){FailQueue("dlw.station.selection.unreachable",true);return;}
            if(queuedPlayer==null){CancelQueue(false);return;}
            if(DLWGameplayModalGuard.HasVisibleModal){queueDeadline+=Time.unscaledDeltaTime;return;}
            if(queuedPlayer.IsMovementLocked){FailQueue("dlw.station.selection.interrupted",false);return;}
            if(queuedPlayer.IsAutoNavigating){if(queuedPlayer.NavigationTargetName!=queuedNavigationName)FailQueue("dlw.station.selection.interrupted",false);return;}
            if(!queueArrived){FailQueue("dlw.station.selection.interrupted",false);return;}
            var runtime=queuedRuntime;var target=queuedTarget;
            CancelQueue(false);
            if(!runtime.TryInvokeQueuedEnter(target))runtime.ShowSelectionFeedback("dlw.station.selection.unavailable");
        }
        private void FailQueue(string key,bool stop)
        {
            var runtime=queuedRuntime;CancelQueue(stop);runtime?.ShowSelectionFeedback(key);
        }
        private void CancelQueue(bool cancelNavigation)
        {
            if(queuedPlayer!=null){queuedPlayer.NavigationArrived-=OnArrived;
                if(cancelNavigation&&queuedPlayer.IsAutoNavigating&&queuedPlayer.NavigationTargetName==queuedNavigationName)queuedPlayer.HoldPosition();}
            queuedRuntime=null;queuedTarget=null;queuedPlayer=null;queuedCharacter=queuedNavigationName=null;queueDeadline=0;queueArrived=false;
        }
        private void OnDestroy(){CancelQueue(false);if(active==this)active=null;}
    }

    internal sealed class DLWStationSelectionButton:Button
    {
        public override void OnPointerClick(PointerEventData eventData)
        {
            if(eventData==null||eventData.button!=PointerEventData.InputButton.Left||eventData.dragging||
                (eventData.position-eventData.pressPosition).sqrMagnitude>=144f||DLWOrbitalZoomController.BlocksWorldPointer)return;
            base.OnPointerClick(eventData);
        }
    }

    internal sealed class DLWStationSelectionHit:MonoBehaviour,ICanvasRaycastFilter
    {
        private DLWStationSelectionCoordinator owner;private RectTransform target;
        internal void Configure(DLWStationSelectionCoordinator value,RectTransform station){owner=value;target=station;}
        public bool IsRaycastLocationValid(Vector2 screenPoint,Camera eventCamera) =>
            owner!=null&&owner.IsHit(target,screenPoint,eventCamera);
    }
}
