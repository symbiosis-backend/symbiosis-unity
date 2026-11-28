using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Hosts existing HUD settings controls as pages; callbacks and settings remain with their runtimes.
    internal sealed class DLWSector34SystemPage : MonoBehaviour
    {
        private static readonly Dictionary<RectTransform,DLWSector34SystemPage> Pages=new Dictionary<RectTransform,DLWSector34SystemPage>();
        private RectTransform panel, parking;
        private TMP_Text title;
        private string titleKey;
        private bool controls;
        internal static bool TryOpen(RectTransform panel,RectTransform parking,RectTransform canvas,string key)
        {
            if(panel==null||panel.gameObject.scene.name!="DLW_ShadowsQuarter"||(panel.name!="SettingsPanel"&&panel.name!="ControlsPanel"))return false;
            if(Pages.TryGetValue(panel,out var existing)&&existing!=null){existing.transform.SetAsLastSibling();return true;}
            var image=new GameObject(panel.name+"FullscreenPage",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(canvas,false);image.color=new Color(.125f,.153f,.161f,1);image.raycastTarget=true;image.gameObject.AddComponent<DLWSector34InformationFullscreen>();DLWGameplayModalGuard.Attach(image.gameObject);
            var page=image.gameObject.AddComponent<DLWSector34SystemPage>();page.panel=panel;page.parking=parking;page.titleKey=key;page.controls=panel.name=="ControlsPanel";Pages[panel]=page;
            page.title=DLWObjectWindowUi.Label(image.transform,"Title",GameLocalization.Text(key),48,new Vector2(.045f,.865f),new Vector2(.84f,.97f));Font(page.title,48);
            var close=DLWObjectWindowUi.Button(image.rectTransform,"Close","×",()=>page.ClosePage(),new Vector2(.91f,.865f),new Vector2(.975f,.97f));Skin(close.image);Font(close.GetComponentInChildren<TMP_Text>(),44);
            foreach(TMP_Text label in close.GetComponentsInChildren<TMP_Text>(true))label.gameObject.SetActive(false);
            var glyph=new GameObject("CloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
            glyph.transform.SetParent(close.transform,false);glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);glyph.rectTransform.sizeDelta=new Vector2(40,40);glyph.color=new Color(.82f,.66f,.43f);glyph.raycastTarget=false;
            panel.SetParent(image.transform,false);panel.localScale=Vector3.one;DLWMarketUi.SetAnchors(panel,new Vector2(.04f,.06f),new Vector2(.96f,.81f));
            DLWMenuScreenHeader.Attach(image.rectTransform,page.title,close);
            page.Layout();image.transform.SetAsLastSibling();return true;
        }
        private void OnEnable(){AppSettings.OnLanguageChanged+=Language;}
        private void OnDisable(){AppSettings.OnLanguageChanged-=Language;}
        private void Language(GameLanguage language){if(title!=null)title.text=GameLocalization.Text(titleKey);}
        private void ClosePage()
        {
            if(panel!=null){Pages.Remove(panel);if(parking!=null){panel.SetParent(parking,false);panel.localScale=Vector3.one;}}
            panel=null;Destroy(gameObject);
        }
        private void OnDestroy(){if(!ReferenceEquals(panel,null))Pages.Remove(panel);}
        private void LateUpdate(){if(panel!=null)Layout();}
        private void Layout()
        {
            if(controls)
            {
                string[] names={"DirectControlStyle","TapToMoveControlStyle","TwinStickControlStyle"};
                for(int i=0;i<names.Length;i++)
                {
                    var row=panel.Find(names[i]) as RectTransform;if(row==null)continue;float top=.99f-i*.25f;
                    DLWMarketUi.SetAnchors(row,new Vector2(0,top-.22f),new Vector2(1,top));Skin(row.GetComponent<Image>());
                    var heading=row.Find("Title")?.GetComponent<TMP_Text>();if(heading!=null){Font(heading,38);DLWMarketUi.SetAnchors(heading.rectTransform,new Vector2(.035f,.53f),new Vector2(.96f,.92f));}
                    var hint=row.Find("Hint")?.GetComponent<TMP_Text>();if(hint!=null){Font(hint,28);DLWMarketUi.SetAnchors(hint.rectTransform,new Vector2(.035f,.08f),new Vector2(.96f,.53f));}
                    bool selected=AppSettings.I!=null&&(int)AppSettings.I.ShipControlStyle==i;if(heading!=null)heading.color=selected?new Color(.86f,.69f,.44f):new Color(.89f,.85f,.78f);
                }
                if(panel.Find("SwapJoysticks") is RectTransform swap){DLWMarketUi.SetAnchors(swap,new Vector2(.20f,0),new Vector2(.80f,.21f));Skin(swap.GetComponent<Image>());Font(swap.GetComponentInChildren<TMP_Text>(),30);}
            }
            else
            {
                string[] names={"SoundSetting","MusicSetting","VibrationSetting"};
                for(int i=0;i<names.Length;i++)
                {
                    var row=panel.Find(names[i]) as RectTransform;if(row==null)continue;float left=i*.34f;
                    DLWMarketUi.SetAnchors(row,new Vector2(left,.55f),new Vector2(left+.32f,.97f));Skin(row.GetComponent<Image>());
                    var label=row.Find("Label")?.GetComponent<TMP_Text>();if(label!=null){Font(label,36);DLWMarketUi.SetAnchors(label.rectTransform,new Vector2(.18f,.51f),new Vector2(.94f,.92f));}
                    var state=row.Find("State")?.GetComponent<TMP_Text>();if(state!=null){Font(state,30);DLWMarketUi.SetAnchors(state.rectTransform,new Vector2(.18f,.10f),new Vector2(.94f,.46f));}
                    var icon=row.Find("PhoneHudIcon") as RectTransform;if(icon!=null)DLWMarketUi.SetAnchors(icon,new Vector2(.035f,.60f),new Vector2(.15f,.85f));
                }
                if(panel.Find("LanguageTitle")?.GetComponent<TMP_Text>() is TMP_Text caption){Font(caption,32);DLWMarketUi.SetAnchors(caption.rectTransform,new Vector2(0,.36f),new Vector2(1,.50f));}
                string[] languages={"RU","EN","TR","DE"};for(int i=0;i<4;i++)if(panel.Find("Language"+languages[i]) is RectTransform button){float left=i*.255f;DLWMarketUi.SetAnchors(button,new Vector2(left,.08f),new Vector2(left+.235f,.32f));Skin(button.GetComponent<Image>());Font(button.GetComponentInChildren<TMP_Text>(),36);}
            }
        }
        private static void Skin(Image image){if(image==null)return;image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");image.type=Image.Type.Sliced;image.color=Color.white;foreach(Shadow edge in image.GetComponents<Shadow>())edge.enabled=false;}
        private static void Font(TMP_Text text,float size){if(text==null)return;DLWCharacterSelectionMenuSkin.ApplyFont(text);text.fontSize=text.fontSizeMax=size;text.fontSizeMin=size-6;text.enableAutoSizing=true;text.textWrappingMode=TextWrappingModes.Normal;text.raycastTarget=false;text.color=new Color(.89f,.85f,.78f);}
    }
}
