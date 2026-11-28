using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace MahjongGame.Cosmic
{
    internal sealed class DLWHomeHygieneMeter : MonoBehaviour
    {
        private static readonly HashSet<DLWHomeHygieneMeter> meters=new HashSet<DLWHomeHygieneMeter>();
        private DLWHomeNeedGaugeGraphic gauge;
        private uint confirmedRevision;
        private string character,token,needId="hygiene";
        internal static void Attach(RectTransform artwork) => AttachForNeed(artwork,false);
        internal static void AttachRest(RectTransform artwork) => AttachForNeed(artwork,true);
        private static void AttachForNeed(RectTransform artwork,bool rest)
        {
            if(artwork==null || artwork.Find(rest?"WallRestIndicator":"WallHygieneIndicator")!=null)return;
            var texture=global::DownloadedResources.Load<Texture2D>(rest?"DynastyLegacy/dlw_home_rest_gauge_v9":"DynastyLegacy/dlw_home_hygiene_gauge_v9");
            if(texture==null){Debug.LogWarning("Home need gauge artwork is unavailable.");return;}
            var panel=new GameObject(rest?"WallRestIndicator":"WallHygieneIndicator",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            panel.transform.SetParent(artwork,false);
            DLWMarketUi.SetAnchors(panel.rectTransform,Vector2.zero,Vector2.one);
            panel.texture=texture;
            panel.raycastTarget=false;
            var graphic=new GameObject("LiveSegmentsAndValue",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWHomeNeedGaugeGraphic)).GetComponent<DLWHomeNeedGaugeGraphic>();
            graphic.transform.SetParent(panel.transform,false);DLWMarketUi.SetAnchors(graphic.rectTransform,Vector2.zero,Vector2.one);graphic.Configure(rest);
            var meter=panel.gameObject.AddComponent<DLWHomeHygieneMeter>();meter.needId=rest?"rest":"hygiene";meter.gauge=graphic;
        }
        private void OnEnable(){meters.Add(this);StartCoroutine(Refresh());}
        private void OnDisable(){meters.Remove(this);StopAllCoroutines();}
        private void Update()
        {
            if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId || token!=ProfileService.GetCurrentSessionToken())gauge?.SetValue(null);
        }
        internal static void ApplyConfirmed(string id,float value) => ApplyConfirmedNeed(id,"hygiene",value);
        internal static void ApplyConfirmedNeed(string id,string need,float value)
        {
            foreach(var meter in meters)if(meter!=null && meter.character==id && meter.needId==need && meter.token==ProfileService.GetCurrentSessionToken()){meter.confirmedRevision++;meter.gauge?.SetValue(value);}
        }
        private IEnumerator Refresh()
        {
            yield return null;
            while(isActiveAndEnabled)
            {
                string id=DLWOnlineCharacterRosterService.ActiveCharacterId,session=ProfileService.GetCurrentSessionToken();
                if(character!=id || token!=session) {character=id;token=session;gauge?.SetValue(null);}
                uint requestRevision=confirmedRevision;
                if(!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(session))yield return DLWCharacterNeedsService.Fetch(id,result=>{
                    if(this==null || !isActiveAndEnabled || id!=DLWOnlineCharacterRosterService.ActiveCharacterId || session!=ProfileService.GetCurrentSessionToken())return;
                    var need=result?.success==true && result.needs!=null?Array.Find(result.needs,item=>item!=null && item.needId==needId):null;
                    if(need!=null && requestRevision==confirmedRevision)gauge?.SetValue(need.value);
                });
                yield return new WaitForSecondsRealtime(5f);
            }
        }
    }
}
