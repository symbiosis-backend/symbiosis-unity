using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using MahjongGame.Networking;
namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWMissingChildQuest
    {
        [Serializable] private sealed class HomeResident {public string characterId,nickname;public bool registered;}
        [Serializable] private sealed class HomeResidentsResponse
        {public bool success;public string error,characterId,stationId;public int revision;public HomeResident[] residents;public string[] selectedCharacterIds;}
        [Serializable] private sealed class HomeResidentsRequest
        {public string action,characterId,transactionId;public int expectedRevision;public string[] residentCharacterIds;}
        private sealed class HomeResidentsView
        {
            public RectTransform page,content;public string character,token,pendingTransaction;public int revision;
            public bool busy,loaded;public TMP_Text note;public Button save,refresh;
            public HomeResident[] residents;public readonly HashSet<string> selected=new HashSet<string>();
            public readonly List<Button> choices=new List<Button>();
        }
        private bool ResidentsCurrent(HomeResidentsView view)=>view.page!=null &&
            view.character==DLWOnlineCharacterRosterService.ActiveCharacterId && view.token==ProfileService.GetCurrentSessionToken();
        private void OpenHomeResidentsWindow(RectTransform owner)
        {
            if(owner==null || owner.Find("HomeResidents")!=null)return;
            var view=new HomeResidentsView{character=DLWOnlineCharacterRosterService.ActiveCharacterId,token=ProfileService.GetCurrentSessionToken()};
            view.page=StationSection(owner,"HomeResidents",HomeGiftText("residents_title"),()=>{
                if(view.busy)return;view.page.gameObject.SetActive(false);Destroy(view.page.gameObject);
            });
            StyleHomeInspectionFrame(view.page);
            RepairLabel(view.page,"HouseDescription",HomeGiftText("residents_description"),34,new Vector2(.05f,.745f),new Vector2(.95f,.85f));
            var viewport=new GameObject("ResidentsViewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D)).GetComponent<RectTransform>();
            viewport.SetParent(view.page,false);DLWMarketUi.SetAnchors(viewport,new Vector2(.05f,.23f),new Vector2(.95f,.73f));
            viewport.GetComponent<Image>().color=new Color(.12f,.15f,.14f,.97f);
            view.content=new GameObject("ResidentsContent",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            view.content.SetParent(viewport,false);view.content.anchorMin=new Vector2(0,1);view.content.anchorMax=Vector2.one;view.content.pivot=new Vector2(.5f,1);
            view.content.anchoredPosition=Vector2.zero;view.content.sizeDelta=Vector2.zero;
            var layout=view.content.GetComponent<VerticalLayoutGroup>();layout.spacing=14;layout.padding=new RectOffset(8,8,8,8);
            layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            view.content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=view.content;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            view.refresh=RepairButton(view.page,"RefreshResidents",HomeGiftText("residents_refresh"),new Vector2(.05f,.08f),new Vector2(.36f,.195f),()=>StartCoroutine(HomeResidentsOperation(view,false)));
            view.save=RepairButton(view.page,"SaveResidents",HomeGiftText("residents_save"),new Vector2(.55f,.08f),new Vector2(.95f,.195f),()=>StartCoroutine(HomeResidentsOperation(view,true)));
            view.note=RepairLabel(view.page,"ResidentsStatus",RepairText("loading"),28,new Vector2(.05f,.015f),new Vector2(.95f,.07f));view.note.alignment=TextAlignmentOptions.Center;
            view.save.interactable=false;StartCoroutine(HomeResidentsOperation(view,false));
        }
        private void RenderHomeResidents(HomeResidentsView view)
        {
            foreach(Transform child in view.content){child.gameObject.SetActive(false);Destroy(child.gameObject);}view.choices.Clear();
            foreach(var resident in view.residents??Array.Empty<HomeResident>())
            {
                string id=resident.characterId;var row=DLWObjectWindowUi.Button(view.content,"Resident_"+id,"",()=>{
                    if(view.busy)return;
                    if(!view.selected.Add(id))view.selected.Remove(id);view.pendingTransaction=null;
                    RenderHomeResidents(view);view.note.text=HomeGiftText("residents_unsaved");
                },Vector2.zero,Vector2.one);
                DLWRadaMobileDialogue.StyleButton(row);row.gameObject.AddComponent<LayoutElement>().preferredHeight=112f;
                var label=row.GetComponentInChildren<TMP_Text>(true);label.enableAutoSizing=false;label.fontSize=38;label.richText=false;
                label.alignment=TextAlignmentOptions.MidlineLeft;label.textWrappingMode=TextWrappingModes.Normal;label.margin=new Vector4(28,12,28,12);
                label.text=(view.selected.Contains(id)?"✓  ":"□  ")+resident.nickname+"  ·  "+HomeGiftText(view.selected.Contains(id)?"resident_selected":"resident_not_selected");
                row.interactable=!view.busy;view.choices.Add(row);
            }
            view.save.interactable=view.loaded && !view.busy;view.refresh.interactable=!view.busy;
        }
        private IEnumerator HomeResidentsOperation(HomeResidentsView view,bool save)
        {
            if(!ResidentsCurrent(view) || view.busy)yield break;
            view.busy=true;view.save.interactable=false;view.refresh.interactable=false;
            foreach(var button in view.choices)if(button!=null)button.interactable=false;
            var selected=new List<string>(view.selected);selected.Sort(StringComparer.Ordinal);
            if(save && string.IsNullOrEmpty(view.pendingTransaction))view.pendingTransaction=Guid.NewGuid().ToString("N");
            var body=new HomeResidentsRequest{action=save?"set":"status",characterId=view.character,
                residentCharacterIds=selected.ToArray(),expectedRevision=view.revision,transactionId=save?view.pendingTransaction:null};
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/home-residents"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));request.downloadHandler=new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,view.token);request.timeout=12;
            yield return request.SendWebRequest();if(!ResidentsCurrent(view))yield break;
            HomeResidentsResponse response=null;try{response=JsonUtility.FromJson<HomeResidentsResponse>(request.downloadHandler.text);}catch(ArgumentException){}
            view.busy=false;
            if(response?.success==true)
            {
                view.pendingTransaction=null;view.loaded=true;view.revision=response.revision;view.residents=response.residents;
                view.selected.Clear();
                bool activeCharacterRegistered=false;
                foreach(var id in response.selectedCharacterIds??Array.Empty<string>())
                {
                    view.selected.Add(id);
                    activeCharacterRegistered|=string.Equals(id,view.character,StringComparison.Ordinal);
                }
                if(save)
                {
                    // The save changes formal residence. Request both authoritative views instead
                    // of manufacturing a local effect: the next full world snapshot applies status/effects,
                    // while this request updates the canonical character-needs/efficiency snapshot now.
                    DLWOnlineWorldRuntime.NotifyLocalCharacterSelectionChanged();
                    yield return DLWCharacterNeedsService.Fetch(view.character,_=>{});
                    if(!ResidentsCurrent(view))yield break;
                }
                view.note.text=HomeGiftText(!save?"residents_select":view.selected.Count==0
                    ?"residents_registration_cleared":activeCharacterRegistered
                        ?"residents_registration_completed":"residents_registration_updated");
            }
            else
            {
                if(response!=null)view.pendingTransaction=null;
                view.note.text=HomeGiftText(response?.error=="home-residents-revision-conflict"?"residents_changed":"residents_failed");
            }
            RenderHomeResidents(view);
        }
    }
}
