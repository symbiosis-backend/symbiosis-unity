using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWOkeyGame : MonoBehaviour
    {
        private DLWOkeyRules rules;
        private RectTransform safe, body;
        private Action onClose;
        private int selected=-1, turnCount;
        private float botAt;
        private readonly DLWOkeyTurnTiming botTiming=new DLWOkeyTurnTiming();
        private bool helpOpen, focused=true, paused;
        private GameObject help;
        private readonly Sprite[] tileSprites=new Sprite[54];
        private static readonly Vector2 RoundStatusMin=new Vector2(.38f,.485f),RoundStatusMax=new Vector2(.62f,.535f);
        private static readonly Color Gold=new Color(.94f,.79f,.48f);
        private static string T(string key)=>GameLocalization.Text("dlw.okey."+key);
        private static string L(string key,params object[] args)=>GameLocalization.Format("dlw.okey."+key,args);
        internal static GameObject Open(Transform parent,Action close)
        {
            // Own screen-space canvas: never inherit the tavern window's bounds or masks.
            var image=Panel(null,"OzOkeyFullscreenCanvas",Color.black,Vector2.zero,Vector2.one);
            // Page art belongs to SafeArea; the cutout margins stay solid black.
            var canvas=image.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30000;
            var scaler=image.gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
            image.gameObject.AddComponent<GraphicRaycaster>();
            var game=image.gameObject.AddComponent<DLWOkeyGame>();game.onClose=close;
#if UNITY_EDITOR
            game.localPlaytest=DLWOkeyEditorPlaytest.Enabled;
#endif
            game.ownerToken=MahjongGame.ProfileService.GetCurrentSessionToken();
            game.ownerCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;
            DLWGameplayModalGuard.Attach(image.gameObject);
            DLWGameplayModalGuard.HoldFlight(image.gameObject);
            game.safe=Panel(image.transform,"SafeArea",Color.clear,Vector2.zero,Vector2.one).rectTransform;
            game.ownCanvas=canvas;
            DLWOkeyRecreationMeter.Attach(image.gameObject,
                ()=>!game.localPlaytest && game.isActiveAndEnabled && !game.paymentBusy && !game.helpOpen && !game.CashInventoryVisible && !game.SortChoicesOpen && game.focused && !game.paused &&
                    ((game.rules!=null && !game.rules.Finished) || (game.OnlineMatch && !game.MatchFinished)),
                ()=>game.OnlineMatch?null:game.soloSessionId,()=>game.OnlineMatch?game.currentTable.tableId:null);
            game.RefreshSafeArea();
            game.ShowLobby();return image.gameObject;
        }
        private Vector2 lastScreenSize;
        private Rect lastSafeArea;
        private bool RefreshSafeArea()
        {
            if(safe==null || Screen.width<=0 || Screen.height<=0)return false;
            var size=new Vector2(Screen.width,Screen.height);var area=Screen.safeArea;
            if(size==lastScreenSize && area==lastSafeArea)return false;
            CancelInteractions();lastScreenSize=size;lastSafeArea=area;
            Place(safe,new Vector2(area.xMin/Screen.width,area.yMin/Screen.height),
                new Vector2(area.xMax/Screen.width,area.yMax/Screen.height));
            return true;
        }
        private bool tablePage,mainMenuPage;
        private void ResetPage(bool table=false)
        {
            CloseSortChoices();
            CancelInteractions();
            if(body!=null){body.gameObject.SetActive(false);Destroy(body.gameObject);}
            body=Panel(safe,"Page",Color.clear,Vector2.zero,Vector2.one).rectTransform;
            tablePage=table;
            if(table)BuildTableShell();else BuildMenuShell();
            // An entry reply or table poll may rebuild the page while help is open.
            // Keep its modal blocker and close button above the new page.
            RefreshHelpInteraction();
        }
        private void ShowLobby()
        {
            bool returningWithFocus=!mainMenuPage &&
                MenuSelectionPath(UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject)!=null;
            mainMenuPage=true;returnToMainAfterLeave=false;
            onlinePage=false;
            ResetRackSession(null,true);
            rules=null;selected=-1;ResetPage();
            BuildMainMenu();
            if(returningWithFocus && !helpOpen && !CashInventoryVisible)
            {
                var begin=body.Find("Begin")?.GetComponent<Button>();
                if(begin!=null && begin.IsInteractable())begin.Select();
            }
            if(!paymentBusy)StartCoroutine(LoadWallet());
        }
        private void ShowModeSelection()
        {
            bool hadMenuFocus=MenuSelectionPath(UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject)!=null;
            mainMenuPage=false;
            onlinePage=false;rules=null;selected=-1;ResetPage();
            BuildModeMenu();
            if(hadMenuFocus && !helpOpen && !CashInventoryVisible)
            {
                var solo=body.Find("SoloMode/Choose")?.GetComponent<Button>();
                if(solo!=null && solo.IsInteractable())solo.Select();
                else
                {
                    var online=body.Find("OnlineMode/Choose")?.GetComponent<Button>();
                    if(online!=null && online.IsInteractable())online.Select();
                }
            }
        }
        private void StartRound()
        {
            onlinePage=false;
            rules=new DLWOkeyRules();rules.NewRound(Environment.TickCount);
            ResetRackSession("solo:"+soloSessionId,true);
            turnCount=0;rules.SortHand();RenderRound();
            DLWOkeyAudio.Play(gameObject,"deal",.48f);
        }
        private void Update()
        {
            if(ownerToken!=MahjongGame.ProfileService.GetCurrentSessionToken() || ownerCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId)
            {CloseGame();return;}
            TickCashInventory();
            RefreshMenuLanguage();
            if(RefreshSafeArea() && (rules!=null || OnlineMatch))RenderRound();
            RefreshMenuControls();
            TickGestures();
#if UNITY_EDITOR
            if(localPlaytest && rules!=null)
            {
                if(!rules.Finished && !helpOpen && !CashInventoryVisible && !SortChoicesOpen && focused && !paused && !paymentBusy)DLWOkeyEditorPlaytest.AdvanceActive(Time.unscaledDeltaTime);
                if(editorMeterLabel!=null)editorMeterLabel.text=L("editor_recreation",DLWOkeyEditorPlaytest.Recreation);
            }
#endif
            UpdateOnline();
            if(paymentBusy || draggingTiles || flightActive || pressedTouch!=null)return;
            if(rules==null || rules.Finished || rules.CurrentPlayer==0 || helpOpen || CashInventoryVisible || SortChoicesOpen || !focused || paused || Time.unscaledTime<botAt)return;
            if(rules.NeedsDraw){if(rules.Draw(rules.BotShouldDrawDiscard()))DLWOkeyAudio.Play(gameObject,"tile_draw",.24f);}
            else {if(rules.Discard(rules.BotChooseDiscard()))DLWOkeyAudio.Play(gameObject,"tile_place",.28f);turnCount++;}
            RenderRound();
        }
        private void RenderRound()
        {
            if(draggingTiles || flightActive || (pressedTouch!=null && pressedTouch.PointerDown)){deferredRound=true;return;}
            mainMenuPage=false;
            ResetPage(true);
            if(rules!=null && botTiming.Observe(rules,rules.CurrentPlayer,rules.NeedsDraw,rules.Finished,Time.unscaledTime,out float nextBotAt))botAt=nextBotAt;
            SyncRack();
            previousDiscardRect=null;
            BuildRoundTabletop();
            if(MatchFinished)BuildResultCard();
            BuildRack();
            string state=MatchFinished ? (WinnerSeat<0?T("draw_round"):WinnerSeat==0?T("won"):L("opponent_won",WinnerSeat))
                :CurrentSeat==0?(NeedsDraw?T("your_draw"):T("your_discard")):L("opponent_turn",CurrentSeat);
            if(OnlineMatch && networkNoticeKey!=null)state=T(networkNoticeKey);
            if(interactionMessage!=null)state=interactionMessage;
            if(!MatchFinished)
            {
                var status=Label(body,"RoundStatus",state,22,RoundStatusMin,RoundStatusMax,true);
                status.overflowMode=TextOverflowModes.Ellipsis;
                status.color=CurrentSeat==0?Gold:Cream;status.fontStyle=FontStyles.Bold;
            }
            BuildRoundActions();
            AnimateAcceptedMove();
        }
        private void Seat(int seat,Vector2 center)
        {
            PhysicalAnchors(center,.11f,1f,out var avatarMin,out var avatarMax);
            var avatar=Panel(body,"SeatAvatar"+seat,Color.clear,avatarMin,avatarMax);avatar.raycastTarget=false;
            DrawSeatProfile(avatar.rectTransform,seat,CurrentSeat==seat && !MatchFinished);

            Vector2 plateCenter=new Vector2(center.x,center.y-.078f);
            PhysicalAnchors(plateCenter,.040f,4f,out var plateMin,out var plateMax);
            var plate=Panel(body,"SeatNameplate"+seat,new Color(.20f,.105f,.045f,.96f),plateMin,plateMax);
            TableArt(plate,"profile_plate");
            plate.type=Image.Type.Simple;
            var edge=plate.gameObject.AddComponent<Outline>();edge.effectColor=new Color(.72f,.52f,.25f,.65f);edge.effectDistance=new Vector2(1,-1);
            plate.raycastTarget=false;
            string displayName=seat==0?(ProfileService.I?.Current?.DisplayName??"Öz Okey"):SeatName(seat);
            var nameLabel=Label(plate.transform,"Name",displayName,17,new Vector2(.04f,.08f),new Vector2(.96f,.92f),true);
            nameLabel.color=Cream;nameLabel.textWrappingMode=TextWrappingModes.NoWrap;nameLabel.richText=false;nameLabel.overflowMode=TextOverflowModes.Ellipsis;

            if(seat!=0)
            {
                PhysicalAnchors(new Vector2(center.x,center.y-.114f),.024f,4.5f,out var countMin,out var countMax);
                var count=Label(body,"SeatCount"+seat,L("hand_count",HandCount(seat)),14,countMin,countMax,true);
                count.color=Muted;
                if(SeatPairIntent(seat))
                {
                    PhysicalAnchors(new Vector2(center.x,center.y-.151f),.024f,5f,out var intentMin,out var intentMax);
                    Label(body,"PairIntentSeat"+seat,T("pair_intent_badge"),14,intentMin,intentMax,true).color=Gold;
                }
            }
        }
        private void Draw(bool discard)
        {
            if(!CanDrawTile)return;
            interactionMessage=null;
            if(!awaitingDraw)PrepareDraw(discard,-1);
            if(OnlineMatch)Send("draw",source:discard?"discard":"stock");else if(rules.Draw(discard))DLWOkeyAudio.Play(gameObject,"tile_draw",.45f);
            selected=-1;RenderRound();
        }
        private void Discard()
        {
            if(selected<0 || selected>=MyHand.Count || selectedTiles.Count>1 || !CanDiscardTile)return;
            interactionMessage=null;
            if(pendingDiscardId<0)PrepareDiscard(MyHand[selected].Id);
            if(OnlineMatch)Send("discard",tileId:MyHand[selected].Id);else if(rules.Discard(selected))DLWOkeyAudio.Play(gameObject,"tile_place",.48f);
            selected=-1;turnCount++;RenderRound();
        }
        private void Move(int delta)
        {
            if(GestureLocked || selected<0 || selected>=MyHand.Count)return;
            int tileId=MyHand[selected].Id,slot=rackLayout.SlotOf(selectedTiles.Count>0?selectedTiles[0]:tileId),next=slot+delta;
            if(next<0 || next>=DLWOkeyRack.SlotCount)return;
            var ids=selectedTiles.Count>0?selectedTiles:new System.Collections.Generic.List<int>{tileId};
            if(rackLayout.Move(ids,next,true)){rackSortMode=null;DLWOkeyAudio.Play(gameObject,"tile_place",.35f);}
            RenderRound();
        }
        private void Tile(Transform parent,DLWOkeyRules.Tile tile,Vector2 min,Vector2 max,int index,bool chosen)
        {
            var face=Face(parent,tile.IsFalseJoker?52:tile.Color*13+tile.Number-1,min,max);
            face.raycastTarget=index>=0;
            if(index>=0)
            {
                var button=face.gameObject.AddComponent<Button>();button.targetGraphic=face;
                button.onClick.AddListener(()=>{selected=index;RenderRound();});DLWStationClickSound.Bind(button);
            }
            if(chosen){var border=Panel(face.transform,"Selected",Color.white,Vector2.zero,Vector2.one);Art(border,"selected",true);border.raycastTarget=false;}
            if(IsWildTile(tile))Label(face.transform,"Wild","✦",20,new Vector2(.65f,.71f),new Vector2(.97f,.97f),true).color=Gold;
        }
        private Image Face(Transform parent,int index,Vector2 min,Vector2 max)
        {
            var image=Panel(parent,"Tile"+index,Color.white,min,max);image.preserveAspect=true;
            if(tileSprites[index]==null)
            {
                var source=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/tiles");
                if(source!=null)tileSprites[index]=Sprite.Create(source.texture,new Rect(index%8*128,1232-(index/8+1)*176,128,176),new Vector2(.5f,.5f),100);
            }
            image.sprite=tileSprites[index];return image;
        }
        private void ShowRules()
        {
            if(help!=null)return;
            CloseSortChoices();CancelInteractions();
            helpOpen=true;BuildRulesDialog();
        }
        private void Exit()
        {
            if(!mainMenuPage){ReturnToLobby();return;}
            if(paymentBusy || requestBusy || pendingRequest!=null)return;
            if(!string.IsNullOrEmpty(soloSessionId)){StartCoroutine(EndSoloAndReturn(true));return;}
            CloseGame();
        }
        private void CloseGame(){gameObject.SetActive(false);onClose?.Invoke();Destroy(gameObject);}
        private void OnApplicationFocus(bool value){focused=value;if(!value)CancelInteractions();}
        private void OnApplicationPause(bool value){paused=value;if(value)CancelInteractions();}
        private Canvas ownCanvas;
        private bool resultSoundPlayed;
        private System.Collections.IEnumerator ResultSound(bool won)
        {yield return new WaitForSecondsRealtime(.12f);DLWOkeyAudio.Play(gameObject,won?"win":"round_end",.5f);}
        private string ownerToken,ownerCharacter;
        private bool localPlaytest;
        private void OnDestroy(){CancelInteractions();foreach(var sprite in tileSprites)if(sprite!=null)Destroy(sprite);foreach(var sprite in snugSprites)if(sprite!=null)Destroy(sprite);}
        internal static Image Panel(Transform parent,string name,Color color,Vector2 min,Vector2 max)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();image.transform.SetParent(parent,false);image.color=color;Place(image.rectTransform,min,max);return image;
        }
        internal static void Place(RectTransform rect,Vector2 min,Vector2 max){rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;}
        private static TMP_Text Label(Transform parent,string name,string text,int size,Vector2 min,Vector2 max,bool center=false)
        {
            var label=DLWObjectWindowUi.Label(parent,name,text,size,min,max);label.color=new Color(.93f,.89f,.77f);label.raycastTarget=false;
            label.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            label.enableAutoSizing=true;label.fontSizeMin=Mathf.Min(14,size);label.fontSizeMax=size;return label;
        }
        private static Button Button(Transform parent,string name,string text,UnityAction action,Vector2 min,Vector2 max,bool primary=false)
        {
            var image=Panel(parent,name,primary?new Color(.75f,.54f,.22f):new Color(.055f,.13f,.10f),min,max);
            MenuArt(image,primary?"button_gold":"button_dark");
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var owner=parent.GetComponentInParent<DLWOkeyGame>();
            if(owner!=null)button.onClick.AddListener(()=>DLWOkeyAudio.Play(owner.gameObject,"menu_tap",.40f));
            if(action!=null)button.onClick.AddListener(action);
            var caption=Label(image.transform,"Label",text,30,new Vector2(.04f,.08f),new Vector2(.96f,.92f),true);
            caption.fontStyle=FontStyles.Bold;caption.color=primary?new Color(.13f,.085f,.035f):Cream;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.96f,.85f);
            colors.pressedColor=new Color(.78f,.74f,.61f);colors.disabledColor=new Color(.43f,.43f,.40f,.8f);button.colors=colors;
            return button;
        }
        private static void Art(Image image,string name,bool preserve)
        {var sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/OzOkey/"+name);if(sprite!=null){image.sprite=sprite;image.color=Color.white;image.preserveAspect=preserve;}}
    }
}
