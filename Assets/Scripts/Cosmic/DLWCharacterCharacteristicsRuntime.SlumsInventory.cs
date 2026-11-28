using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using MahjongGame.Networking;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWCharacterCharacteristicsRuntime
    {
        private bool protectedTransferBusy;
        private string protectedPendingId, protectedPendingKey;
        private RectTransform slumsArt;
        private GameObject slumsItemActions;
        private readonly Dictionary<string,RectTransform> slumsItemCells = new Dictionary<string,RectTransform>();
        private GameObject slumsSelection;
        private bool UseSlumsInventory => activeTab == 1 && selectedCharacter?.locationId == "34";
        private static Color SlumsInk => new Color(.08f,.12f,.13f,1f);
        private static Color SlumsIvory => new Color(.87f,.81f,.69f,1f);
        private static Color SlumsGold => new Color(.94f,.77f,.51f,1f);
        private bool SlumsFemale()
        {
            bool female = selectedCharacter?.portraitId?.StartsWith("female_", StringComparison.OrdinalIgnoreCase) == true;
            if (selectedCharacter?.kind == "player" && GameCharacterProfileStore.Current is { } profile)
                female = profile.Gender == PlayerGender.Female || (profile.Gender != PlayerGender.Male && profile.PortraitId?.StartsWith("female_", StringComparison.OrdinalIgnoreCase) == true);
            return female;
        }
        private bool RenderSlumsInventory(CharacterInventorySnapshot data)
        {
            Sprite shell = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsInventoryV10/background_" + (SlumsFemale() ? "female" : "male"));
            if (shell == null) return false;
            if(slumsItemActions!=null)Destroy(slumsItemActions);
            foreach (Transform old in inventoryRoot) old.gameObject.SetActive(false);
            Clear(inventoryRoot);
            slumsItemCells.Clear();slumsSelection=null;
            SetAnchors(inventoryRoot, Vector2.zero, Vector2.one);
            slumsArt = new GameObject("SlumsInventoryV10",typeof(RectTransform)).GetComponent<RectTransform>();
            slumsArt.SetParent(inventoryRoot,false);
            slumsArt.anchorMin = slumsArt.anchorMax = new Vector2(.5f,.5f);
            slumsArt.sizeDelta = new Vector2(sector34Style?1472:1600,sector34Style?680:900);
            slumsArt.anchoredPosition = Vector2.zero;
            var fit = slumsArt.gameObject.AddComponent<DLWSlumsInventoryFit>(); fit.Parent=inventoryRoot;
            fit.Sector34Body=sector34Style;
            fit.Ready = () => !requestInFlight && !protectedTransferBusy;
            var image = CreateImage(slumsArt,"Artwork",Color.white); image.sprite=shell; Stretch(image.rectTransform);
            if(sector34Style)
            {
                // Display only the functional artwork body. The full-screen dossier owns header/actions.
                var artworkClip=new GameObject("ArtworkClip",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
                artworkClip.SetParent(slumsArt,false);artworkClip.anchorMin=artworkClip.anchorMax=new Vector2(0,1);
                artworkClip.pivot=new Vector2(0,1);artworkClip.sizeDelta=new Vector2(1472,648);
                image.transform.SetParent(artworkClip,false);
                image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(0,1);
                image.rectTransform.pivot=new Vector2(0,1);image.rectTransform.sizeDelta=new Vector2(1600,900);
                image.rectTransform.anchoredPosition=new Vector2(-64,176);image.raycastTarget=false;
            }
            else SlumsText(slumsArt,"Heading",GameLocalization.Text("dlw.inventory.title"),300,65,1000,58,36);
            SlumsText(slumsArt,"EquipmentTitle",GameLocalization.Text("dlw.inventory.equipment"),90,194,465,43,sector34Style?34:25);
            SlumsText(slumsArt,"PersonalTitle",GameLocalization.Text("dlw.inventory.personal"),621,197,178,58,sector34Style?28:21);
            SlumsText(slumsArt,"CapsuleTitle",GameLocalization.Text("dlw.inventory.capsule"),860,194,650,43,sector34Style?34:25);
            bool supported=data.protectedCapacity==3 && data.protectedItems!=null;
            SlumsText(slumsArt,"Protection",GameLocalization.Text(supported?"dlw.inventory.protected":"dlw.inventory.storage_unavailable"),620,sector34Style?260:270,180,sector34Style?70:34,sector34Style?24:18);
            SlumsText(slumsArt,"PersonalCapacity",Mathf.Clamp(data.protectedSlotCount,0,3)+" / 3",630,764,160,sector34Style?42:35,sector34Style?28:20);
            var walletCoin=CreateImage(slumsArt,"WalletCoin",Color.white);walletCoin.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);walletCoin.preserveAspect=true;SlumsPlace(walletCoin.rectTransform,880,270,40,40);
            SlumsText(slumsArt,"Cash",data.cashSolars+" SOL",934,270,210,43,24,TextAlignmentOptions.Left);
            var premiumCoin=CreateImage(slumsArt,"ViolitCoin",Color.white);
            premiumCoin.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/HudPolished/dlw_currency_violit_v1");premiumCoin.preserveAspect=true;SlumsPlace(premiumCoin.rectTransform,1160,270,40,40);
            fit.PremiumBalance=SlumsText(slumsArt,"ViolitBalance",(CurrencyService.I!=null?CurrencyService.I.GetOzAmetist():0)+" VLT",1206,270,128,43,24,TextAlignmentOptions.Left);
            SlumsText(slumsArt,"Capacity",Mathf.Min(Mathf.Clamp(data.slotCount,6,24),data.usedSlots+(!data.cashOccupiesSlot&&data.cashSolars>0?1:0))+" / "+Mathf.Clamp(data.slotCount,6,24),1360,270,125,43,24,TextAlignmentOptions.Right);
            if(data.cashSolars>0)SlumsHit(slumsArt,"CashBalanceAction",878,258,270,65,()=>ShowSlumsCashActions(false));
            if(data.cashSlotOverflow)SlumsText(slumsArt,"CashOverflow",GameLocalization.Text("dlw.inventory.cash_overflow"),220,829,1100,30,20);
            if(sector34Style)ConfigureFullscreenSlumsHeaderControls(fit);
            else
            {
                Button refresh = SlumsHit(slumsArt,"Refresh",1295,55,106,72,Refresh);
                fit.RefreshButton=refresh;
                refresh.gameObject.AddComponent<DLWSlumsHeaderPress>();
                SlumsHit(slumsArt,"Close",1419,55,106,72,Close).gameObject.AddComponent<DLWSlumsHeaderPress>();
            }
            string[] roles={"head","right_ear","left_ear","neck","body","belt","left_wrist","right_wrist","left_ring","right_ring","artifact_left","artifact_right"};
            for(int i=0;i<roles.Length;i++)
            {
                string role=roles[i]; float x=i%2==0?82:482, y=250+(i/2)*92;
                var equipped=Array.Find(data.equipment??Array.Empty<CharacterEquipmentSlot>(),e=>e!=null&&e.slotId==role)?.item;
                Button slot=SlumsHit(slumsArt,"Equipment_"+role,x,y,84,84,()=>{if(equipped!=null)HandleInventoryItem(equipped);});
                slot.interactable=equipped!=null;
                string type=role.Contains("ear")?"earring":role.Contains("wrist")?"bracelet":role.Contains("ring")?"ring":role.Contains("artifact")?"artifact":role;
                var icon=DLWPhoneHudStyle.Icon(slot.image.rectTransform,"equip-"+type,SlumsGold,40f,0f,"EquipmentGlyph");
                if(equipped!=null) { var actual=DLWPersonalItemPresentation.ResolveSprite(equipped.itemId,equipped.iconResourcePath);if(actual!=null){icon.sprite=actual;icon.color=Color.white;} }
                SetAnchors(icon.rectTransform,new Vector2(.16f,.16f),new Vector2(.84f,.84f));
            }
            int capacity=Mathf.Clamp(data.slotCount,6,24);
            bool cashShown=false;
            for(int i=0;i<24;i++)
            {
                int index=i;var item=Array.Find(data.items??Array.Empty<CharacterInventoryItem>(),v=>v!=null&&v.slotIndex==index);
                bool cashCell=item==null&&data.cashSolars>0&&(data.cashOccupiesSlot?i==data.cashSlotIndex:(!cashShown&&i<capacity));
                Button cell=SlumsHit(slumsArt,"CapsuleSlot_"+index,878+(i%6)*104,350+(i/6)*108,92,92,()=>{if(item!=null)ShowSlumsItemActions(item,false);else if(cashCell)ShowSlumsCashActions(false);});
                cell.interactable=item!=null||cashCell;
                BindSlumsDrag(cell,item,index,false,i<capacity||item!=null,cashCell);
                if(item!=null)SlumsItemIcon(cell,item);
                else if(i>=capacity) {var locked=DLWPhoneHudStyle.Icon(cell.image.rectTransform,"locked",new Color(.47f,.51f,.49f),sector34Style?40:28,0,"Locked");SetAnchors(locked.rectTransform,sector34Style?new Vector2(.25f,.20f):new Vector2(.3f,.27f),sector34Style?new Vector2(.75f,.80f):new Vector2(.7f,.73f));}
                else if(cashCell)
                {
                    cashShown=true;var coin=CreateImage(cell.transform,"Cash",Color.white);coin.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);coin.preserveAspect=true;SetAnchors(coin.rectTransform,new Vector2(.25f,.34f),new Vector2(.75f,.90f));
                    SlumsText(cell.image.rectTransform,"CashAmount",data.cashSolars.ToString(),2,65,88,23,18);
                }
            }
            for(int i=0;i<3;i++)
            {
                int index=i;var item=Array.Find(data.protectedItems??Array.Empty<CharacterInventoryItem>(),v=>v!=null&&v.protectedSlotIndex==index);
                bool protectedCash=i==0&&data.protectedSolars>0;
                Button cell=SlumsHit(slumsArt,"ProtectedSlot_"+i,650,331+i*150,120,120,()=>{if(item!=null)ShowSlumsItemActions(item,true);else if(protectedCash)ShowSlumsCashActions(true);});
                bool available=supported&&i<Mathf.Clamp(data.protectedSlotCount,0,3);
                cell.interactable=available&&(item!=null||protectedCash);
                BindSlumsDrag(cell,item,index,true,available,protectedCash);
                if(available&&item!=null)SlumsItemIcon(cell,item);
                else if(available&&protectedCash)
                {
                    var coin=CreateImage(cell.transform,"ProtectedCash",Color.white);coin.sprite=global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath);coin.preserveAspect=true;SetAnchors(coin.rectTransform,new Vector2(.23f,.3f),new Vector2(.77f,.86f));
                    SlumsText(cell.transform,"ProtectedCashAmount",data.protectedSolars.ToString(),4,90,112,26,20);
                }
                else if(!available){var locked=DLWPhoneHudStyle.Icon(cell.image.rectTransform,"locked",new Color(.47f,.51f,.49f),32,0,"Locked");SetAnchors(locked.rectTransform,new Vector2(.32f,.28f),new Vector2(.68f,.72f));}
            }
            return true;
        }
        private void ConfigureFullscreenSlumsHeaderControls(DLWSlumsInventoryFit fit)
        {
            // The raster body is clipped below the dossier header. Reuse the two
            // existing controls (and their callbacks) in that free header lane;
            // do not put another hit target over the inventory artwork or slots.
            if(refreshButton==null)return;
            RectTransform card=inventoryRoot!=null?inventoryRoot.parent as RectTransform:null;
            if(card==null)return;
            Button close=null;
            foreach(Button candidate in card.GetComponentsInChildren<Button>(true))
                if(candidate.name=="CloseCharacteristics"){close=candidate;break;}
            RectTransform refreshBounds=refreshButton.transform.parent as RectTransform;
            RectTransform closeBounds=close!=null?close.transform.parent as RectTransform:null;
            if(close==null||refreshBounds==null||closeBounds==null)return;

            refreshButton.gameObject.SetActive(true);
            close.gameObject.SetActive(true);
            SetAnchors(refreshBounds,new Vector2(.735f,.875f),new Vector2(.895f,.975f));
            SetAnchors(closeBounds,new Vector2(.905f,.875f),new Vector2(.975f,.975f));
            SetAnchors(refreshButton.image.rectTransform,Vector2.zero,Vector2.one);
            SetAnchors(close.image.rectTransform,Vector2.zero,Vector2.one);
            AspectRatioFitter refreshAspect=refreshButton.GetComponent<AspectRatioFitter>();
            if(refreshAspect!=null)refreshAspect.enabled=false;
            AspectRatioFitter closeAspect=close.GetComponent<AspectRatioFitter>();
            if(closeAspect!=null)closeAspect.enabled=false;
            StyleDossierButton(refreshButton,30f);
            StyleDossierButton(close,42f);

            Transform refreshIcon=refreshButton.transform.Find("ActionIcon");
            if(refreshIcon!=null)refreshIcon.gameObject.SetActive(false);
            TMP_Text refreshLabel=refreshButton.GetComponentInChildren<TMP_Text>(true);
            if(refreshLabel!=null)
            {
                refreshLabel.gameObject.SetActive(true);
                refreshLabel.text=DossierUi("Обновить","Refresh","Yenile","Aktualisieren");
                refreshLabel.textWrappingMode=TextWrappingModes.NoWrap;
            }

            Transform closeIcon=close.transform.Find("ActionIcon");
            if(closeIcon!=null)closeIcon.gameObject.SetActive(false);
            Transform oldCloseGlyph=close.transform.Find("Sector34CloseGlyph");
            if(oldCloseGlyph!=null)oldCloseGlyph.gameObject.SetActive(false);
            TMP_Text closeLabel=close.GetComponentInChildren<TMP_Text>(true);
            if(closeLabel!=null)
            {
                closeLabel.gameObject.SetActive(true);
                closeLabel.text="×";
                closeLabel.enableAutoSizing=false;
                closeLabel.fontSize=closeLabel.fontSizeMin=closeLabel.fontSizeMax=44f;
                closeLabel.alignment=TextAlignmentOptions.Center;
                closeLabel.textWrappingMode=TextWrappingModes.NoWrap;
            }
            if(fit!=null)fit.RefreshButton=refreshButton;
        }
        private static void SlumsPlace(RectTransform rect,float x,float y,float w,float h)
        {if(rect.parent!=null&&rect.parent.GetComponent<DLWSlumsInventoryFit>() is {Sector34Body:true}){x-=64;if(y>=820)y=824;y-=176;}rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(w,h);}
        private TMP_Text SlumsText(Transform parent,string name,string value,float x,float y,float w,float h,float size,TextAlignmentOptions align=TextAlignmentOptions.Center)
        {
            if(sector34Style&&(name=="NetworkState"||name=="TransferNotice"||name=="CashOverflow")){size=Mathf.Max(size,26);h=Mathf.Max(h,32);}
            var t=CreateText(parent,name,value,size,FontStyles.Normal,align,SlumsIvory);SlumsPlace(t.rectTransform,x,y,w,h);
            if(sector34Style)DLWCharacterSelectionMenuSkin.ApplyFont(t);t.enableAutoSizing=true;t.fontSizeMin=sector34Style?Mathf.Max(18,size-4):12;t.fontSizeMax=size;t.textWrappingMode=TextWrappingModes.Normal;t.raycastTarget=false;return t;
        }
        private Button SlumsHit(Transform parent,string name,float x,float y,float w,float h,Action action)
        {
            var image=CreateImage(parent,name,Color.clear);image.raycastTarget=true;SlumsPlace(image.rectTransform,x,y,w,h);
            var button=image.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;button.onClick.AddListener(()=>action());DLWStationClickSound.Bind(button);return button;
        }
        private void SlumsItemIcon(Button cell,CharacterInventoryItem item)
        {
            slumsItemCells[item.instanceId]=cell.image.rectTransform;
            var icon=DLWPhoneHudStyle.Icon(cell.image.rectTransform,DLWPersonalItemPresentation.IconKey(item.itemId),SlumsIvory,40,0,"Item");
            var sprite=DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath);if(sprite!=null){icon.sprite=sprite;icon.color=Color.white;}
            SetAnchors(icon.rectTransform,new Vector2(.16f,.18f),new Vector2(.84f,.86f));
            if(item.quantity>1)SlumsText(cell.transform,"Quantity","\u00d7"+item.quantity,4,cell.image.rectTransform.sizeDelta.y-(sector34Style?34:28),cell.image.rectTransform.sizeDelta.x-8,sector34Style?32:24,sector34Style?24:18,TextAlignmentOptions.Right);
        }
        private void ShowSlumsCashActions(bool personal)
        {
            long amount=personal?inventorySnapshot?.protectedSolars??0:inventorySnapshot?.cashSolars??0;
            if(amount<=0)return;
            ShowSlumsItemActions(new CharacterInventoryItem{instanceId="cash-solars",itemId="cash-solars",title=amount+" SOL",category="currency",quantity=1},personal);
        }
        private void ShowSlumsItemActions(CharacterInventoryItem item,bool personal)
        {
            if(slumsArt==null||protectedTransferBusy||requestInFlight)return;
            if(slumsItemActions!=null)Destroy(slumsItemActions);
            if(slumsSelection!=null)Destroy(slumsSelection);
            if(slumsItemCells.TryGetValue(item.instanceId,out var selected))
            {
                var focus=new GameObject("Selection",typeof(RectTransform)).GetComponent<RectTransform>();focus.SetParent(selected,false);Stretch(focus);slumsSelection=focus.gameObject;
                float width=selected.sizeDelta.x,height=selected.sizeDelta.y;
                foreach(var edge in new[]{new Vector4(2,2,width-4,2.5f),new Vector4(2,height-4.5f,width-4,2.5f),new Vector4(2,2,2.5f,height-4),new Vector4(width-4.5f,2,2.5f,height-4)})
                {var mark=CreateImage(focus,"SelectionEdge",SlumsGold);SlumsPlace(mark.rectTransform,edge.x,edge.y,edge.z,edge.w);}
            }
            if(sector34Style){ShowFullscreenSlumsItemActions(item,personal);return;}
            var panel=CreatePanel(slumsArt,"ItemActions",SlumsInk,SlumsGold,1);slumsItemActions=panel.gameObject;SlumsPlace(panel.rectTransform,850,340,660,430);panel.raycastTarget=true;
            SlumsText(panel.transform,"ItemTitle",ItemLabel(item),20,20,620,80,28);
            SlumsText(panel.transform,"TransferState",inventorySnapshot?.protectedCapacity==3?"":GameLocalization.Text("dlw.inventory.storage_unavailable"),20,100,620,75,23);
            ActionButton("Inspect",GameLocalization.Text("dlw.inventory.inspect"),190,()=>{Destroy(slumsItemActions);if(personal)ShowItemDetails(item,true);else HandleInventoryItem(item);});
            var transfer=ActionButton("Transfer",GameLocalization.Text(personal?"dlw.inventory.move_to_capsule":"dlw.inventory.move_to_personal"),270,()=>StartCoroutine(TransferProtectedItem(item,personal)));
            transfer.interactable=inventorySnapshot?.protectedCapacity==3 && inventorySnapshot.protectedItems!=null && !protectedTransferBusy && selectedCharacter?.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId;
            SlumsHit(panel.transform,"CloseActions",590,10,55,55,()=>Destroy(slumsItemActions));
            SlumsText(panel.transform,"CloseGlyph","\u00d7",590,10,55,55,34);
            Button ActionButton(string name,string label,float y,Action action)
            {
                var button=SlumsHit(panel.transform,name,24,y,612,64,action);button.image.color=new Color(.22f,.23f,.21f);SlumsText(button.transform,"Label",label,8,4,596,56,25);return button;
            }
        }
        private void ShowFullscreenSlumsItemActions(CharacterInventoryItem item,bool personal)
        {
            var page=CreateImage(window.transform,"ItemActions",new Color(.125f,.153f,.161f,1));
            Stretch(page.rectTransform);page.raycastTarget=true;slumsItemActions=page.gameObject;
            DLWGameplayModalGuard.Attach(page.gameObject);
            var heading=DLWObjectWindowUi.Label(page.transform,"ItemTitle",ItemLabel(item),48,new Vector2(.045f,.83f),new Vector2(.79f,.96f));
            TextStyle(heading,48);
            var state=DLWObjectWindowUi.Label(page.transform,"TransferState",inventorySnapshot?.protectedCapacity==3?"":GameLocalization.Text("dlw.inventory.storage_unavailable"),32,new Vector2(.38f,.58f),new Vector2(.94f,.78f));
            TextStyle(state,32);
            var picture=CreateImage(page.transform,"Item",Color.white);
            picture.sprite=item.instanceId=="cash-solars"?global::DownloadedResources.Load<Sprite>(DLWImperialCurrencyService.IconPath):DLWPersonalItemPresentation.ResolveSprite(item.itemId,item.iconResourcePath);
            picture.preserveAspect=true;picture.raycastTarget=false;
            SetAnchors(picture.rectTransform,new Vector2(.07f,.24f),new Vector2(.30f,.72f));
            if(picture.sprite==null)picture.enabled=false;
            ActionButton("Inspect",GameLocalization.Text("dlw.inventory.inspect"),.35f,.52f,()=>{Destroy(page.gameObject);if(personal)ShowItemDetails(item,true);else HandleInventoryItem(item);});
            var transfer=ActionButton("Transfer",GameLocalization.Text(personal?"dlw.inventory.move_to_capsule":"dlw.inventory.move_to_personal"),.14f,.31f,()=>StartCoroutine(TransferProtectedItem(item,personal)));
            transfer.interactable=inventorySnapshot?.protectedCapacity==3&&inventorySnapshot.protectedItems!=null&&!protectedTransferBusy&&selectedCharacter?.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId;
            var back=DLWObjectWindowUi.Button(page.rectTransform,"Back",GameLocalization.Text("common.back"),()=>Destroy(page.gameObject),new Vector2(.82f,.84f),new Vector2(.96f,.96f));
            StyleDossierButton(back,34);
            Button ActionButton(string name,string caption,float bottom,float top,Action callback)
            {
                var button=DLWObjectWindowUi.Button(page.rectTransform,name,caption,()=>callback(),new Vector2(.38f,bottom),new Vector2(.94f,top));
                StyleDossierButton(button,38);return button;
            }
            void TextStyle(TMP_Text text,float size)
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(text);text.color=SlumsIvory;text.fontSize=text.fontSizeMax=size;text.fontSizeMin=size-4;
                text.enableAutoSizing=true;text.textWrappingMode=TextWrappingModes.Normal;text.raycastTarget=false;
            }
        }
        private void BindSlumsDrag(Button cell,CharacterInventoryItem item,int index,bool personal,bool available,bool cash)
        {
            var drag=cell.gameObject.AddComponent<DLWSlumsInventoryDrag>();drag.Owner=slumsArt;
            drag.InstanceId=cash?"cash-solars":item?.instanceId;drag.Personal=personal;drag.SlotIndex=index;
            drag.CanDrag=()=>inventorySnapshot?.cashOccupiesSlot==true&&!protectedTransferBusy&&!requestInFlight&&available&&!string.IsNullOrEmpty(drag.InstanceId)&&selectedCharacter?.characterId==DLWOnlineCharacterRosterService.ActiveCharacterId;
            drag.DropFrom=source=>
            {
                if(!available||source.Owner!=slumsArt||protectedTransferBusy||requestInFlight)return;
                CharacterInventoryItem moving=source.InstanceId=="cash-solars"?new CharacterInventoryItem{instanceId="cash-solars",itemId="cash-solars",protectedSlotIndex=0}:
                    Array.Find(source.Personal?inventorySnapshot.protectedItems??Array.Empty<CharacterInventoryItem>():inventorySnapshot.items??Array.Empty<CharacterInventoryItem>(),v=>v!=null&&v.instanceId==source.InstanceId);
                if(moving==null)return;
                if(!source.Personal&&!personal)StartCoroutine(TransferProtectedItem(moving,false,index,true));
                else if(source.Personal&&!personal)StartCoroutine(TransferProtectedItem(moving,true,index));
                else if(!source.Personal&&personal)StartCoroutine(TransferProtectedItem(moving,false));
            };
        }
        [Serializable] private sealed class ProtectedTransferRequest { public string transactionId,direction,instanceId;public long expectedInventoryRevision,expectedWalletRevision,amount;public int protectedSlotIndex,targetSlotIndex; }
        [Serializable] private sealed class ProtectedTransferResponse { public bool success;public string error,characterId;public CharacterInventorySnapshot inventory;public DLWOnlineImperialWalletSnapshot wallet; }
        private IEnumerator TransferProtectedItem(CharacterInventoryItem item,bool fromPersonal,int targetBagSlot = -1,bool bagMove = false)
        {
            if(protectedTransferBusy||requestInFlight||inventorySnapshot==null||selectedCharacter==null)yield break;
            string character=selectedCharacter.characterId,token=ProfileService.GetCurrentSessionToken();int generation=dossierGeneration;
            bool cash=item.instanceId=="cash-solars";
            long amount=cash&&!bagMove?(fromPersonal?inventorySnapshot.protectedSolars:inventorySnapshot.cashSolars):0;
            string direction=cash?(fromPersonal?"solars_to_bag":"solars_to_protected"):(fromPersonal?"protected_to_bag":"bag_to_protected");
            if(bagMove)direction="bag_move";
            string key=character+":"+direction+":"+item.instanceId+":"+inventorySnapshot.revision+":"+amount+":"+targetBagSlot;
            if(protectedPendingKey!=key){protectedPendingKey=key;protectedPendingId=Guid.NewGuid().ToString("N");}
            var body=new ProtectedTransferRequest{transactionId=protectedPendingId,direction=direction,instanceId=item.instanceId,protectedSlotIndex=fromPersonal?item.protectedSlotIndex:0,expectedInventoryRevision=inventorySnapshot.revision,expectedWalletRevision=0,amount=amount,targetSlotIndex=targetBagSlot};
            protectedTransferBusy=true;
            string url=BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/"+UnityWebRequest.EscapeURL(character)+"/protected-storage/transfer");
            using var request=new UnityWebRequest(url,"POST");request.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));request.downloadHandler=new DownloadHandlerBuffer();request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,token);request.timeout=12;
            yield return request.SendWebRequest();protectedTransferBusy=false;
            if(window==null||selectedCharacter?.characterId!=character||generation!=dossierGeneration||token!=ProfileService.GetCurrentSessionToken())yield break;
            ProtectedTransferResponse response=null;try{response=JsonUtility.FromJson<ProtectedTransferResponse>(request.downloadHandler.text);}catch(ArgumentException){}
            if(!BackendEndpoints.RequestFailed(request)&&response?.success==true&&response.characterId==character&&response.inventory!=null)
            {protectedPendingId=protectedPendingKey=null;if(response.wallet!=null)DLWImperialCurrencyService.ApplyServer(response.wallet,false);inventorySnapshot=response.inventory;RenderInventory(inventorySnapshot);}
            else
            {
                string message=GameLocalization.Text(response?.error=="protected-storage-slot-occupied"?"dlw.inventory.personal_full":response?.error=="character-inventory-full"?"dlw.inventory.capsule_full":response?.error=="character-inventory-revision-conflict"||response?.error=="wallet-revision-conflict"||response?.error=="cash-solars-mirror-conflict"?"dlw.inventory.balance_changed":"dlw.inventory.transfer_failed");
                var text=slumsItemActions!=null?slumsItemActions.transform.Find("TransferState")?.GetComponent<TMP_Text>():null;
                if(text!=null)text.text=message;
                else if(slumsArt!=null){var prior=slumsArt.Find("TransferNotice");if(prior!=null)Destroy(prior.gameObject);SlumsText(slumsArt,"TransferNotice",message,220,829,1100,30,20);}
            }
        }
    }
    internal sealed class DLWSlumsInventoryDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        private static DLWSlumsInventoryDrag current;
        internal RectTransform Owner;internal string InstanceId;internal bool Personal;internal int SlotIndex;
        internal Func<bool> CanDrag;internal Action<DLWSlumsInventoryDrag> DropFrom;
        private Image ghost;
        public void OnBeginDrag(PointerEventData e)
        {
            if(CanDrag?.Invoke()!=true)return;current=this;
            var original=GetComponentInChildren<Image>();
            foreach(var img in GetComponentsInChildren<Image>())if(img.sprite!=null){original=img;break;}
            var obj=new GameObject("DraggedItem",typeof(RectTransform),typeof(Image));ghost=obj.GetComponent<Image>();ghost.transform.SetParent(Owner,false);ghost.sprite=original?.sprite;ghost.color=ghost.sprite!=null?Color.white:new Color(.94f,.77f,.51f,.45f);ghost.preserveAspect=true;ghost.raycastTarget=false;ghost.rectTransform.sizeDelta=new Vector2(64,64);OnDrag(e);
        }
        public void OnDrag(PointerEventData e){if(current!=this||ghost==null)return;if(RectTransformUtility.ScreenPointToLocalPointInRectangle(Owner,e.position,e.pressEventCamera,out var p))ghost.rectTransform.localPosition=p;}
        public void OnDrop(PointerEventData e){if(current!=null&&current!=this)DropFrom?.Invoke(current);}
        public void OnEndDrag(PointerEventData e){if(current==this)current=null;if(ghost!=null)Destroy(ghost.gameObject);}
        private void OnDisable(){if(current==this)current=null;if(ghost!=null)Destroy(ghost.gameObject);}
    }
    internal sealed class DLWSlumsHeaderPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Image face;private Button target;private bool pressed;
        private void Awake(){face=GetComponent<Image>();target=GetComponent<Button>();}
        public void OnPointerDown(PointerEventData e){pressed=target!=null&&target.interactable;}
        public void OnPointerUp(PointerEventData e){pressed=false;}
        public void OnPointerExit(PointerEventData e){pressed=false;}
        private void Update(){if(face!=null)face.color=target!=null&&!target.interactable?new Color(.12f,.15f,.15f,.55f):pressed?new Color(.08f,.11f,.12f,.3f):Color.clear;}
        private void OnDisable(){pressed=false;}
    }
    internal sealed class DLWSlumsInventoryFit : MonoBehaviour
    {
        internal RectTransform Parent;internal Func<bool> Ready;internal Button RefreshButton;internal TMP_Text PremiumBalance;internal bool Sector34Body;
        private void LateUpdate(){if(Parent!=null)transform.localScale=Vector3.one*Mathf.Min(Parent.rect.width/(Sector34Body?1472f:1600f),Parent.rect.height/(Sector34Body?680f:900f));if(RefreshButton!=null)RefreshButton.interactable=Ready?.Invoke()!=false;if(PremiumBalance!=null)PremiumBalance.text=(CurrencyService.I!=null?CurrencyService.I.GetOzAmetist():0)+" VLT";}
    }
}
