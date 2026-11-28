using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using MahjongGame.Networking;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWOkeyTableScroll : UnityEngine.UI.ScrollRect
    {
        private bool dragging;
        internal bool IsScrolling=>dragging || Mathf.Abs(velocity.y)>5f ||
            (verticalScrollbar is DLWOkeyScrollbar bar && bar.PointerHeld);

        public override void OnBeginDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            base.OnBeginDrag(eventData);
            if(eventData.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left)dragging=true;
        }

        public override void OnEndDrag(UnityEngine.EventSystems.PointerEventData eventData)
        {
            base.OnEndDrag(eventData);
            if(eventData.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left)dragging=false;
        }

        protected override void OnDisable()
        {
            dragging=false;
            base.OnDisable();
        }

        private void OnApplicationFocus(bool focused)
        {
            if(!focused)ReleaseDrag();
        }

        private void OnApplicationPause(bool paused)
        {
            if(paused)ReleaseDrag();
        }

        private void ReleaseDrag()
        {
            if(dragging)
                OnEndDrag(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    {button=UnityEngine.EventSystems.PointerEventData.InputButton.Left});
            StopMovement();
        }
    }

    internal sealed partial class DLWOkeyGame
    {
        [Serializable] private sealed class NetTile { public int id,color,number;public bool isFalseJoker;public DLWOkeyRules.Tile Value=>new DLWOkeyRules.Tile(id,color,Mathf.Max(1,number),isFalseJoker); }
        [Serializable] private sealed class NetPlayer {public int seatIndex,avatarId;public string characterId,displayName,profileName,gender,publicPlayerId;public bool ready;}
        [Serializable] private sealed class NetMatch
        {
            public string state;public bool started,finished,needsDraw;public int currentPlayer,winner=-1,version,stockCount,seatIndex;
            public NetTile indicator,previousDiscard;public int wildcardColor,wildcardNumber;public NetTile[] hand;
            public int[] handCounts;public NetTile[] discards;public bool[] pairIntents;
        }
        [Serializable] private sealed class NetTable
        {
            public string tableId,status;public int seatCount,capacity,hostSeat,selfSeat=-1;public bool isHost;
            public NetPlayer[] players;public NetMatch match;
        }
        [Serializable] private sealed class NetReply
        {
            public long walletSolars,walletRevision,entryCost,potSolars;
            public bool success,left,replayed;public string error,tableId,status;public int seatCount,capacity,hostSeat,selfSeat=-1;public bool isHost;
            public NetPlayer[] players;public NetMatch match;public NetTable[] tables;
            public NetTable Table=>new NetTable{tableId=tableId,status=status,seatCount=seatCount,capacity=capacity,hostSeat=hostSeat,selfSeat=selfSeat,isHost=isHost,players=players,match=match};
        }
        [Serializable] private sealed class NetRequest
        {
            public string token,connectionId,commandId,tableId,source;public bool ready;public int expectedVersion,tileId;
        }
        private NetTable currentTable;
        private NetTable[] availableTables;
        private bool onlinePage,requestBusy;
        private string networkNoticeKey,pendingOperation;
        private NetRequest pendingRequest;
        private float pollAt;
        private DLWOkeyTableScroll tableListScrollView;
        private bool tableListRenderPending;
        private float tableListOffset;
        private string tableFocusPath;
        private string boundToken,boundCharacter,boundConnection;
        private bool OnlineMatch=>onlinePage && currentTable?.match!=null && currentTable.match.started && currentTable.match.indicator!=null && currentTable.match.hand!=null;
        private readonly List<DLWOkeyRules.Tile> networkHand=new List<DLWOkeyRules.Tile>();
        private int SelfSeat=>Mathf.Max(0,currentTable?.selfSeat??0);
        private int RelativeSeat(int absolute)=>absolute<0?-1:(absolute-SelfSeat+4)%4;
        private int AbsoluteSeat(int relative)=>(SelfSeat+relative)%4;
        private bool MatchFinished=>OnlineMatch?currentTable.match.finished:rules.Finished;
        private int CurrentSeat=>OnlineMatch?RelativeSeat(currentTable.match.currentPlayer):rules.CurrentPlayer;
        private int WinnerSeat=>OnlineMatch?RelativeSeat(currentTable.match.winner):rules.Winner;
        private bool NeedsDraw=>OnlineMatch?currentTable.match.needsDraw:rules.NeedsDraw;
        private DLWOkeyRules.Tile IndicatorTile=>OnlineMatch?currentTable.match.indicator.Value:rules.Indicator;
        private int WildColor=>OnlineMatch?currentTable.match.wildcardColor:rules.WildcardColor;
        private int WildNumber=>OnlineMatch?currentTable.match.wildcardNumber:rules.WildcardNumber;
        private int StockCount=>OnlineMatch?currentTable.match.stockCount:rules.StockCount;
        private bool HasPreviousDiscard=>OnlineMatch?currentTable.match.previousDiscard!=null:rules.PreviousDiscard.HasValue;
        private DLWOkeyRules.Tile? CurrentPreviousDiscard=>OnlineMatch?currentTable.match.previousDiscard?.Value:rules.PreviousDiscard;
        private IReadOnlyList<DLWOkeyRules.Tile> MyHand=>OnlineMatch?networkHand:rules.Hands[0];
        private int HandCount(int seat)=>OnlineMatch?(currentTable.match.handCounts?[AbsoluteSeat(seat)]??0):rules.Hands[seat].Count;
        private bool IsWildTile(DLWOkeyRules.Tile tile)=>!tile.IsFalseJoker && tile.Color==WildColor && tile.Number==WildNumber;
        private DLWOkeyRules.Tile? SeatDiscard(int seat)
        {
            if(OnlineMatch)return currentTable.match.discards?[AbsoluteSeat(seat)]?.Value;
            var pile=rules.Discards[seat];return pile.Count==0?(DLWOkeyRules.Tile?)null:pile[pile.Count-1];
        }
        private string SeatName(int seat)
        {
            if(OnlineMatch && currentTable.players!=null)foreach(var player in currentTable.players)
                if(player.seatIndex==AbsoluteSeat(seat))return player.displayName;
            return L("opponent",seat);
        }
        private void SortRack(){ApplyRackSort(DLWOkeyRackSortMode.Colors);}
        private void SyncNetworkHand()
        {
            if(!OnlineMatch)return;
            string key="table:"+currentTable.tableId;
            if(rackSessionKey!=key)ResetRackSession(key,true);
            var incoming=currentTable.match.hand??Array.Empty<NetTile>();
            int chosenId=selected>=0 && selected<networkHand.Count?networkHand[selected].Id:-1;
            networkHand.RemoveAll(tile=>Array.FindIndex(incoming,item=>item.id==tile.Id)<0);
            foreach(var tile in incoming)if(networkHand.FindIndex(item=>item.Id==tile.id)<0)networkHand.Add(tile.Value);
            selected=networkHand.FindIndex(item=>item.Id==chosenId);
        }
        private bool returnToMainAfterLeave;
        private void ReturnToLobby()
        {
            if(paymentBusy || requestBusy)return;
            if(pendingRequest!=null){if(pendingOperation=="leave")Retry();return;}
            CancelInteractions();
            if(onlinePage && currentTable!=null){returnToMainAfterLeave=true;Send("leave");return;}
            if(!string.IsNullOrEmpty(soloSessionId)){StartCoroutine(EndSoloAndReturn(false));return;}
            onlinePage=false;currentTable=null;boundToken=boundConnection=boundCharacter=null;ShowLobby();
        }
        private void ShowTables()
        {
            tableListOffset=0;tableListScrollView=null;tableFocusPath=null;tableListRenderPending=false;
            mainMenuPage=false;
            rules=null;onlinePage=true;ResetRackSession(null,true);networkNoticeKey=null;RenderTables();
            if(!requestBusy)Send("list");
        }
        private void RenderTables()
        {
            if(!onlinePage || OnlineMatch){if(OnlineMatch)RenderRound();return;}
            if(currentTable==null && tableListScrollView!=null && tableListScrollView.IsScrolling)
            {
                tableListRenderPending=true;
                return;
            }
            tableListRenderPending=false;
            string selectedPath=MenuSelectionPath(UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject);
            if(selectedPath!=null)tableFocusPath=selectedPath;
            string helpReturnPath=MenuSelectionPath(helpPreviousSelection);
            if(tableListScrollView!=null)tableListOffset=tableListScrollView.content.anchoredPosition.y;
            tableListScrollView=null;
            ResetPage();
            Label(body,"Title",T(currentTable==null?"tables":"waiting_room"),38,new Vector2(.06f,.77f),new Vector2(.65f,.86f)).color=Gold;
            Label(body,"Stakes",L("entry_pot",entryCost,entryCost*4),24,new Vector2(.06f,.70f),new Vector2(.94f,.77f)).color=Muted;
            var back=LobbyButton(body,"Back",T(requestBusy && pendingOperation=="leave"?"working":"back"),LeaveOnline,new Vector2(.06f,.04f),new Vector2(.24f,.12f));back.interactable=!requestBusy && pendingRequest==null;
            var refresh=LobbyButton(body,"Refresh",T(requestBusy?"loading":pendingRequest!=null?"retry":"refresh"),()=>{if(pendingRequest!=null)Retry();else Send(currentTable==null?"list":"state");},new Vector2(.78f,.04f),new Vector2(.94f,.12f));refresh.interactable=!requestBusy;
            bool emptyList=currentTable==null && (availableTables==null || availableTables.Length==0);
            string statusKey=requestBusy?"loading":networkNoticeKey;
            if(!emptyList && statusKey!=null)
                Label(body,"Notice",T(statusKey),22,new Vector2(.26f,.04f),new Vector2(.76f,.12f),true);
            if(currentTable==null)
            {
                bool confirmedEmpty=availableTables!=null && availableTables.Length==0;
                Vector2 createMin=confirmedEmpty?new Vector2(.34f,.28f):new Vector2(.70f,.78f);
                Vector2 createMax=confirmedEmpty?new Vector2(.66f,.39f):new Vector2(.94f,.86f);
                var create=LobbyButton(body,"Create",T(requestBusy && pendingOperation=="create"?"working":"create_table"),()=>Send("create"),createMin,createMax,true);
                create.interactable=!requestBusy && pendingRequest==null;
                if(emptyList)
                {
                    string emptyKey=statusKey??(availableTables==null?"loading":"no_tables");
                    Label(body,"Empty",T(emptyKey),26,new Vector2(.10f,.43f),new Vector2(.90f,.63f),true);
                }
                if(!emptyList)
                {
                    // A scroll list keeps all returned tables reachable on short landscape screens.
                    var host=Panel(body,"TableList",Color.clear,new Vector2(.06f,.17f),new Vector2(.94f,.69f)).rectTransform;
                    var scroll=host.gameObject.AddComponent<DLWOkeyTableScroll>();
                    host.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                    var content=Panel(host,"Content",Color.clear,new Vector2(0,1),new Vector2(1,1)).rectTransform;
                    // Keep the scrollbar hit area outside every row, even when it auto-hides.
                    content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(-34,(availableTables?.Length??0)*110);
                    scroll.viewport=host;scroll.content=content;scroll.horizontal=false;scroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;
                    AddOkeyScrollBar(scroll);
                    if(availableTables!=null)for(int i=0;i<availableTables.Length;i++)
                    {
                        var table=availableTables[i];
                        var row=Panel(content,"Table_"+table.tableId,new Color(.04f,.10f,.08f),new Vector2(0,1),new Vector2(1,1)).rectTransform;
                        if(!MenuV3Art(row.GetComponent<UnityEngine.UI.Image>(),"mode_card"))MenuArt(row.GetComponent<UnityEngine.UI.Image>(),"card");
                        row.pivot=new Vector2(.5f,1);row.sizeDelta=new Vector2(0,100);row.anchoredPosition=new Vector2(0,-i*110);
                        string owner=table.players!=null && table.players.Length>0?table.players[0].displayName:T("table");
                        var symbol=Panel(row,"SeatSymbol",Color.white,new Vector2(.025f,.15f),new Vector2(.085f,.85f));Art(symbol,"seat",true);symbol.raycastTarget=false;
                        var ownerName=Label(row,"Name",owner,28,new Vector2(.11f,.18f),new Vector2(.52f,.88f));ownerName.color=Gold;ownerName.textWrappingMode=TMPro.TextWrappingModes.NoWrap;ownerName.richText=false;ownerName.overflowMode=TMPro.TextOverflowModes.Ellipsis;
                        Label(row,"Occupancy",L("seats",table.seatCount),24,new Vector2(.52f,.18f),new Vector2(.70f,.88f),true).color=Cream;
                        bool joining=requestBusy && pendingOperation=="join" && pendingRequest?.tableId==table.tableId;
                        bool full=table.seatCount>=4;
                        var join=LobbyButton(row,"Join",T(joining?"working":full?"table_full":"sit"),()=>Send("join",table.tableId),new Vector2(.74f,.15f),new Vector2(.97f,.85f),!full);
                        join.interactable=!requestBusy && pendingRequest==null && !full;
                    }
                    UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(host);
                    content.anchoredPosition=new Vector2(-17,Mathf.Clamp(tableListOffset,0,Mathf.Max(0,content.rect.height-host.rect.height)));
                    tableListScrollView=scroll;
                }
            }
            else
            {
                BuildWaitingTable();
            }
            if(helpReturnPath!=null)helpPreviousSelection=body.Find(helpReturnPath)?.gameObject;
            RestoreTableFocus();
        }
        private void RestoreTableFocus()
        {
            if(tableFocusPath==null || requestBusy || helpOpen || CashInventoryVisible)return;
            var target=body.Find(tableFocusPath)?.GetComponent<UnityEngine.UI.Selectable>();
            if(target==null || !target.IsActive() || !target.IsInteractable())
            {
                string fallback="Refresh";
                if(pendingRequest==null)
                {
                    if(currentTable!=null)fallback="Ready";
                    else if(networkNoticeKey==null && availableTables?.Length==0)fallback="Create";
                }
                target=body.Find(fallback)?.GetComponent<UnityEngine.UI.Selectable>();
            }
            if(target==null || !target.IsActive() || !target.IsInteractable())return;
            target.Select();tableFocusPath=MenuSelectionPath(target.gameObject);
        }

        private void Send(string operation,string tableId=null,bool ready=false,int tileId=-1,string source=null)
        {
#if UNITY_EDITOR
            if(localPlaytest){LocalLobbyRequest(operation,ready);return;}
#endif
            if(requestBusy || pendingRequest!=null)return;
            var token=ProfileService.GetCurrentSessionToken();var connection=DLWOnlineWorldRuntime.CurrentConnectionId;
            if(string.IsNullOrEmpty(token)||string.IsNullOrEmpty(connection)){networkNoticeKey="connection_required";RenderTables();return;}
            if(boundToken==null){boundToken=token;boundConnection=connection;boundCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;}
            pendingOperation=operation;
            pendingRequest=new NetRequest{token=token,connectionId=connection,commandId=Guid.NewGuid().ToString("N"),tableId=tableId??currentTable?.tableId,
                ready=ready,tileId=tileId,source=source,expectedVersion=currentTable?.match?.version??0};
            Retry();
        }
        private void Retry(){if(requestBusy || pendingRequest==null)return;StartCoroutine(Request(pendingOperation,pendingRequest));}
        private IEnumerator Request(string operation,NetRequest payload)
        {
            requestBusy=true;RenderTables();
            using(var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/oz-okey/tables/"+operation),"POST"))
            {
                request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));request.downloadHandler=new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type","application/json");ProfileService.ApplySessionAuthorization(request,payload.token);BackendEndpoints.ApplyClientVersionHeaders(request);request.timeout=8;
                yield return request.SendWebRequest();
                requestBusy=false;
                if(!onlinePage || payload.token!=ProfileService.GetCurrentSessionToken() || boundCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId)yield break;
                NetReply response=null;try{response=JsonUtility.FromJson<NetReply>(request.downloadHandler.text);}catch(ArgumentException){}
                if(response==null || request.result==UnityWebRequest.Result.ConnectionError || request.responseCode>=500)
                {networkNoticeKey="request_uncertain";if(operation=="list"||operation=="state")pendingRequest=null;RenderTables();yield break;}
                pendingRequest=null;
                if(!response.success)
                {
                    bool vanishedLeave=operation=="leave" && returnToMainAfterLeave && response.error=="oz-okey-table-not-found";
                    if(operation=="leave")returnToMainAfterLeave=false;
                    RejectRackAction();
                    if(response.error=="oz-okey-table-not-found")
                    {
                        if(operation=="join" && currentTable==null && availableTables!=null)
                            availableTables=System.Array.FindAll(availableTables,table=>table.tableId!=payload.tableId);
                        else
                        {
                            currentTable=null;networkHand.Clear();selected=-1;availableTables=null;
                        }
                    }
                    if(vanishedLeave){onlinePage=false;boundToken=boundConnection=boundCharacter=null;ShowLobby();yield break;}
                    networkNoticeKey=OkeyCashErrorKey(response.error)??(response.error switch
                    {
                        "invalid-session"=>"connection_required",
                        "oz-okey-table-full" when operation=="join"=>"join_table_full",
                        "oz-okey-table-not-found" when operation=="join"=>"join_table_gone",
                        _=>"request_failed"
                    });
                    RenderTables();
                    pollAt=response.error=="oz-okey-version-conflict"?Time.unscaledTime:Time.unscaledTime+5;yield break;
                }
                networkNoticeKey=null;
                if(operation=="draw")DLWOkeyAudio.Play(gameObject,"tile_draw",.45f);
                if(operation=="discard")DLWOkeyAudio.Play(gameObject,"tile_place",.48f);
                if(response.entryCost>0){ApplyOkeyWallet(response.walletSolars,response.walletRevision);entryCost=response.entryCost;}
                if(response.left){ResetRackSession(null,true);currentTable=null;availableTables=null;}
                else if(operation=="list")
                {
                    availableTables=response.tables??Array.Empty<NetTable>();
                    foreach(var table in availableTables)if(table.players!=null)foreach(var player in table.players)
                        if(player.characterId==boundCharacter)currentTable=table;
                }
                else if(!string.IsNullOrEmpty(response.tableId))currentTable=response.Table;
                SyncNetworkHand();
                pollAt=response.replayed?Time.unscaledTime:Time.unscaledTime+4;
                if(response.left && returnToMainAfterLeave)
                {
                    onlinePage=false;boundToken=boundConnection=boundCharacter=null;ShowLobby();yield break;
                }
                RenderTables();
            }
        }
        private void UpdateOnline()
        {
            if(!onlinePage)return;
            if(boundToken!=null && (boundToken!=ProfileService.GetCurrentSessionToken() || boundCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId || boundConnection!=DLWOnlineWorldRuntime.CurrentConnectionId))
            {networkNoticeKey="connection_required";onlinePage=false;currentTable=null;pendingRequest=null;boundToken=boundCharacter=boundConnection=null;ShowLobby();return;}
            if(tableListScrollView!=null && tableListScrollView.IsScrolling)return;
            if(tableListRenderPending)RenderTables();
            if(requestBusy || pendingRequest!=null || helpOpen || CashInventoryVisible || SortChoicesOpen || pressedTouch!=null || draggingTiles || flightActive || !focused || paused || Time.unscaledTime<pollAt)return;
            pollAt=Time.unscaledTime+4;Send(currentTable==null?"list":"state");
        }
        private void LeaveOnline()
        {
            if(requestBusy || pendingRequest!=null)return;
            if(currentTable!=null){Send("leave");return;}
            onlinePage=false;boundToken=boundConnection=boundCharacter=null;ShowModeSelection();
        }
    }
}
