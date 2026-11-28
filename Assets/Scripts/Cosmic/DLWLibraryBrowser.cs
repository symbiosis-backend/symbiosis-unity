using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Read-only catalog browser. Character progression remains in DLWProfessionsPanel.
    internal sealed class DLWLibraryBrowser : MonoBehaviour
    {
        private RectTransform entries;
        private ScrollRect listScroll, articleScroll;
        private TMP_Text article, title, subtitle;
        private Button professionTab, factionTab;
        private bool professions=true;
        private int selected;
        private DLWProfessionCatalog catalog;
        private static readonly string[] Factions={"solaris","shadows","orbit","vector","meridian","inquisition"};
        private static readonly Color Ink=new Color(.89f,.85f,.78f), Accent=new Color(.71f,.56f,.38f);
        private void OnEnable(){AppSettings.OnLanguageChanged+=LanguageChanged;}
        private void OnDisable(){AppSettings.OnLanguageChanged-=LanguageChanged;}
        private void LanguageChanged(GameLanguage language){Refresh();}
        internal void Build(RectTransform root)
        {
            catalog=global::DownloadedResources.Load<DLWProfessionCatalog>("DynastyLegacy/ProfessionCatalog");
            Skin(root.GetComponent<Image>(),true);
            title=Label(root,"LibraryHeading","",48f,new Vector2(.04f,.87f),new Vector2(.85f,.97f));
            subtitle=Label(root,"LibrarySubtitle","",28f,new Vector2(.043f,.80f),new Vector2(.89f,.88f));
            professionTab=Tab(root,"Professions",true,new Vector2(.035f,.69f),new Vector2(.49f,.79f));
            factionTab=Tab(root,"Factions",false,new Vector2(.51f,.69f),new Vector2(.965f,.79f));
            listScroll=Scroll(root,"CatalogList",new Vector2(.035f,.065f),new Vector2(.37f,.665f),out entries);
            var layout=entries.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=12;layout.padding=new RectOffset(12,12,12,12);layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            RectTransform articleContent;
            articleScroll=Scroll(root,"Article",new Vector2(.385f,.065f),new Vector2(.965f,.665f),out articleContent);
            article=Label(articleContent,"Text","",34f,Vector2.zero,Vector2.one);
            article.enableAutoSizing=false;article.alignment=TextAlignmentOptions.TopLeft;article.margin=new Vector4(30,24,30,24);
            article.rectTransform.anchorMin=new Vector2(0,1);article.rectTransform.anchorMax=Vector2.one;article.rectTransform.pivot=new Vector2(.5f,1);article.rectTransform.sizeDelta=Vector2.zero;
            article.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            // Article text itself is the scroll content; it expands to its actual preferred height.
            articleScroll.content=article.rectTransform;
            Destroy(articleContent.GetComponent<ContentSizeFitter>());
            Refresh();
        }
        private Button Tab(RectTransform root,string name,bool value,Vector2 min,Vector2 max)
        {
            var b=DLWObjectWindowUi.Button(root,name,"",()=>{professions=value;selected=0;Refresh();listScroll.StopMovement();listScroll.verticalNormalizedPosition=1;},min,max);
            Skin(b.image);Font(b.GetComponentInChildren<TMP_Text>(true),39);return b;
        }
        private void Refresh()
        {
            if(title==null)return;
            title.text=GameLocalization.Text("dlw.main.library");subtitle.text=GameLocalization.Text("dlw.library.browser_subtitle");
            professionTab.GetComponentInChildren<TMP_Text>(true).text=GameLocalization.Text("dlw.professions.title");
            factionTab.GetComponentInChildren<TMP_Text>(true).text=GameLocalization.Text("dlw.library.factions");
            professionTab.GetComponentInChildren<TMP_Text>(true).color=professions?Accent:Ink;
            factionTab.GetComponentInChildren<TMP_Text>(true).color=professions?Ink:Accent;
            foreach(Transform child in entries){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            int count=professions?(catalog?.directions?.Length??0):Factions.Length;
            selected=Mathf.Clamp(selected,0,Mathf.Max(0,count-1));
            for(int i=0;i<count;i++)
            {
                int index=i;
                string key=professions?catalog.directions[i].nameKey:"dlw.library."+Factions[i];
                var b=DLWObjectWindowUi.Button(entries,"Entry_"+i,GameLocalization.Text(key)+"  ›",()=>{selected=index;Refresh();},Vector2.zero,Vector2.one);
                Skin(b.image);b.gameObject.AddComponent<LayoutElement>().preferredHeight=98;
                var label=b.GetComponentInChildren<TMP_Text>(true);Font(label,31);label.fontSizeMin=26;label.textWrappingMode=TextWrappingModes.Normal;label.alignment=TextAlignmentOptions.MidlineLeft;label.margin=new Vector4(18,8,18,8);label.color=i==selected?Accent:Ink;
            }
            var body=new StringBuilder();
            if(count==0)body.Append(GameLocalization.Text("dlw.main.library_empty"));
            else if(professions)
            {
                var d=catalog.directions[selected];
                body.Append("<size=42><b>").Append(GameLocalization.Text(d.nameKey)).Append("</b></size>\n\n<color=#B68E60>").Append(GameLocalization.Text("dlw.professions.section.professions")).Append("</color>\n").Append(GameLocalization.Text(d.professionsKey)).Append("\n\n");
                foreach(var skill in catalog.skills??Array.Empty<DLWProfessionCatalog.Skill>())
                    if(skill.directionId==d.id)body.Append("<color=#B68E60><b>").Append(GameLocalization.Text(skill.nameKey)).Append("</b></color>\n").Append(GameLocalization.Text(skill.descriptionKey)).Append("\n\n");
            }
            else body.Append("<size=42><b>").Append(GameLocalization.Text("dlw.library."+Factions[selected])).Append("</b></size>\n\n").Append(GameLocalization.Text("dlw.library."+Factions[selected]+".role"));
            article.text=body.ToString();LayoutRebuilder.ForceRebuildLayoutImmediate(article.rectTransform);articleScroll.StopMovement();articleScroll.verticalNormalizedPosition=1;
        }
        private static void Skin(Image image,bool panel=false)
        {
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;
            image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/"+(panel?"panel":"button"));image.type=Image.Type.Sliced;image.color=Color.white;
            if(image.GetComponent<Outline>() is Outline edge)edge.enabled=false;
        }
        private static void Font(TMP_Text text,float size){text.fontSize=text.fontSizeMax=size;text.fontSizeMin=size-7;text.color=Ink;text.raycastTarget=false;}
        private static TMP_Text Label(Transform root,string name,string caption,float size,Vector2 min,Vector2 max){var t=DLWObjectWindowUi.Label(root,name,caption,size,min,max);Font(t,size);return t;}
        private static ScrollRect Scroll(RectTransform root,string name,Vector2 min,Vector2 max,out RectTransform content)
        {
            var image=DLWMarketUi.CreateImage(root,name,Color.white);Skin(image,true);DLWMarketUi.SetAnchors(image.rectTransform,min,max);
            image.gameObject.AddComponent<RectMask2D>();var scroll=image.gameObject.AddComponent<ScrollRect>();scroll.viewport=image.rectTransform;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=48;
            content=new GameObject("Content",typeof(RectTransform),typeof(ContentSizeFitter)).GetComponent<RectTransform>();content.SetParent(image.transform,false);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;
            content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=content;return scroll;
        }
    }
}
