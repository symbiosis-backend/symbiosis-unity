using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Skin only. The existing activity coroutine owns time, progress and settlement.
    internal static class DLWHygieneProcedurePresentation
    {
        private static string L(string ru,string en,string tr,string de) =>
            (AppSettings.I!=null ? AppSettings.I.Language : GameLanguage.Russian) switch
            {GameLanguage.English=>en,GameLanguage.Turkish=>tr,GameLanguage.German=>de,_=>ru};

        internal static void Apply(RectTransform card,TMP_Text heading,TMP_Text timer,
            Image track,Image fill,TMP_Text percent,TMP_Text status)
        {
            DLWMarketUi.SetAnchors(card,Vector2.zero,Vector2.one);
            var surface=card.GetComponent<Image>();
            if(surface!=null)
            {
                surface.overrideSprite=null;surface.sprite=null;surface.type=Image.Type.Simple;
                surface.color=new Color(.125f,.157f,.161f,1f);surface.raycastTarget=true;
            }
            card.Find("GlassSurface")?.gameObject.SetActive(false);
            Plate(card,"HeaderBand",new Vector2(.025f,.79f),new Vector2(.975f,.975f),new Color(.24f,.25f,.21f,1f));
            Line(card,"HeaderSeam",new Vector2(.04f,.79f),new Vector2(.96f,.793f));
            Line(card,"ColumnSeam",new Vector2(.335f,.13f),new Vector2(.337f,.74f));
            DLWMarketUi.SetAnchors(heading.rectTransform,new Vector2(.06f,.82f),new Vector2(.92f,.95f));
            Text(heading,54f,new Color(.93f,.88f,.80f));heading.alignment=TextAlignmentOptions.MidlineLeft;
            TMP_Text description=card.Find("ProcedureDescription")?.GetComponent<TMP_Text>();
            if(description!=null)
            {
                DLWMarketUi.SetAnchors(description.rectTransform,new Vector2(.055f,.20f),new Vector2(.30f,.43f));
                Text(description,34f,new Color(.77f,.73f,.65f));description.alignment=TextAlignmentOptions.TopLeft;
            }
            var icon=Plate(card,"ProcedureSymbol",new Vector2(.09f,.48f),new Vector2(.26f,.73f),Color.white);
            icon.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV02/water") ??
                global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsStationActionsV01/housing");
            icon.preserveAspect=true;
            Label(card,"RemainingCaption",L("Осталось","Time remaining","Kalan süre","Verbleibende Zeit"),30f,
                new Vector2(.39f,.66f),new Vector2(.94f,.74f));
            DLWMarketUi.SetAnchors(timer.rectTransform,new Vector2(.39f,.46f),new Vector2(.94f,.66f));
            Text(timer,88f,new Color(.93f,.88f,.80f));timer.alignment=TextAlignmentOptions.Center;
            DLWMarketUi.SetAnchors(track.rectTransform,new Vector2(.39f,.36f),new Vector2(.94f,.415f));
            track.overrideSprite=null;track.sprite=null;track.type=Image.Type.Simple;
            track.color=new Color(.065f,.09f,.09f,1f);track.raycastTarget=false;
            var border=track.GetComponent<Outline>() ?? track.gameObject.AddComponent<Outline>();
            border.effectColor=new Color(.64f,.50f,.34f,1f);border.effectDistance=new Vector2(2f,-2f);
            fill.overrideSprite=null;fill.sprite=null;fill.type=Image.Type.Simple;
            fill.color=new Color(.82f,.66f,.46f,1f);fill.raycastTarget=false;
            for(int i=1;i<10;i++)
            {
                float x=.39f+.55f*i/10f;
                Plate(card,"ProgressDivision"+i,new Vector2(x,.335f),new Vector2(x+.0015f,.348f),new Color(.64f,.56f,.44f,1f));
            }
            DLWMarketUi.SetAnchors(percent.rectTransform,new Vector2(.39f,.235f),new Vector2(.94f,.32f));
            Text(percent,40f,new Color(.89f,.74f,.53f));percent.alignment=TextAlignmentOptions.Center;
            DLWMarketUi.SetAnchors(status.rectTransform,new Vector2(.39f,.08f),new Vector2(.94f,.21f));
            Text(status,30f,new Color(.77f,.73f,.65f));status.alignment=TextAlignmentOptions.Center;
            // The band is created after the original labels; keep the title above it.
            heading.transform.SetAsLastSibling();
        }

        private static void Text(TMP_Text text,float size,Color color)
        {
            DLWCharacterSelectionMenuSkin.ApplyFont(text);text.enableAutoSizing=false;
            text.fontSize=text.fontSizeMin=text.fontSizeMax=size;text.color=color;
            text.textWrappingMode=TextWrappingModes.Normal;text.raycastTarget=false;
        }
        private static void Label(RectTransform parent,string name,string value,float size,Vector2 min,Vector2 max)
        {
            var label=DLWObjectWindowUi.Label(parent,name,value,size,min,max);
            Text(label,size,new Color(.77f,.73f,.65f));label.alignment=TextAlignmentOptions.Center;
        }
        private static Image Plate(RectTransform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent,false);DLWMarketUi.SetAnchors(image.rectTransform,min,max);
            image.color=color;image.raycastTarget=false;return image;
        }
        private static void Line(RectTransform parent,string name,Vector2 min,Vector2 max) =>
            Plate(parent,name,min,max,new Color(.58f,.49f,.38f,1f));
    }
}
