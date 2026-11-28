using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Sector 34 skin for the existing reputation hub. Data and callbacks stay in the HUD.</summary>
    internal static class DLWSector34ReputationStyle
    {
        private const string PanelPath = "DynastyLegacy/UI/Sector34InformationV01/panel";
        private const string ButtonPath = "DynastyLegacy/UI/Sector34InformationV01/button";
        private const string IconPath = "DynastyLegacy/UI/SlumsStationActionsV01/";
        private static readonly Color Copper = new Color(.82f, .66f, .43f, 1f);
        private static readonly Color Ink = new Color(.90f, .85f, .75f, 1f);
        private static readonly Color Dim = new Color(.68f, .65f, .59f, 1f);
        private static readonly string[] DescriptionKeys =
        {
            "dlw.hud.reputation.people_description", "dlw.hud.reputation.sectors_description",
            "dlw.hud.reputation.guilds_description", "dlw.hud.reputation.factions_description"
        };
        private static readonly string[] Icons = { "info", "expand", "workshop", "work" };

        internal static void ApplyRoot(RectTransform detail, RectTransform body, TMP_Text title, Button close, Button[] cards)
        {
            if (detail == null || body == null || title == null || close == null || cards == null) return;
            var shell = detail.GetComponent<DLWSector34ReputationShell>();
            if (shell == null) shell = detail.gameObject.AddComponent<DLWSector34ReputationShell>();
            shell.Apply(body, title, close, true);
            DLWMenuScreenHeader.Attach(detail,title,close);
            for (int i = 0; i < Mathf.Min(cards.Length, 4); i++) StyleCard(cards[i], i);
        }

        /// <summary>
        /// Uses the same root-canvas shell as the hub for every nested reputation page.
        /// The content and callbacks remain owned by DLWCollapsibleHudColumns.
        /// </summary>
        internal static void ApplyPage(RectTransform detail, RectTransform body, TMP_Text title, Button close,
            RectTransform page)
        {
            if (detail == null || body == null || title == null || close == null || page == null) return;
            var shell = detail.GetComponent<DLWSector34ReputationShell>();
            if (shell == null) shell = detail.gameObject.AddComponent<DLWSector34ReputationShell>();
            shell.Apply(body, title, close, false);
            DLWMenuScreenHeader.Attach(detail,title,close);
            shell.StylePage(page);
        }

        internal static bool IsFullscreen(RectTransform detail) =>
            detail != null && detail.GetComponent<DLWSector34ReputationShell>() is { Applied: true };

        internal static void RefreshRoot(RectTransform detail, Button[] cards)
        {
            if (detail == null || detail.GetComponent<DLWSector34ReputationShell>() is not { Applied: true } shell) return;
            shell.RefreshText();
            for (int i = 0; i < Mathf.Min(cards?.Length ?? 0, 4); i++) StyleCard(cards[i], i);
        }

        internal static void Restore(RectTransform detail)
        {
            if (detail != null && detail.GetComponent<DLWSector34ReputationShell>() is { } shell) shell.Restore();
        }

        private static void StyleCard(Button card, int index)
        {
            if (card == null || card.image == null) return;
            float left = index % 2 == 0 ? .015f : .505f;
            float bottom = index < 2 ? .515f : .015f;
            DLWMarketUi.SetAnchors(card.image.rectTransform, new Vector2(left, bottom), new Vector2(left + .48f, bottom + .47f));
            card.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            card.image.overrideSprite = null; card.image.sprite = global::DownloadedResources.Load<Sprite>(ButtonPath);
            card.image.type = Image.Type.Sliced; card.image.color = Color.white;
            if (card.GetComponent<Outline>() is { } outline) outline.enabled = false;

            TMP_Text heading = card.transform.Find("Label")?.GetComponent<TMP_Text>();
            if (heading != null)
            {
                heading.fontSize = heading.fontSizeMax = 48f; heading.fontSizeMin = 34f; heading.enableAutoSizing = true;
                heading.fontStyle = FontStyles.Bold; heading.textWrappingMode = TextWrappingModes.NoWrap;
                heading.overflowMode = TextOverflowModes.Ellipsis; heading.alignment = TextAlignmentOptions.MidlineLeft;
                heading.margin = Vector4.zero; heading.color = Ink;
                DLWMarketUi.SetAnchors(heading.rectTransform, new Vector2(.25f,.55f), new Vector2(.90f,.91f));
            }
            TMP_Text description = card.transform.Find("Description")?.GetComponent<TMP_Text>();
            if (description == null)
                description = DLWObjectWindowUi.Label(card.transform,"Description","",30f,new Vector2(.25f,.17f),new Vector2(.89f,.58f));
            description.text = GameLocalization.Text(DescriptionKeys[index]);
            description.fontSize = description.fontSizeMax = 30f; description.fontSizeMin = 23f;
            description.enableAutoSizing = true; description.textWrappingMode = TextWrappingModes.Normal;
            description.alignment = TextAlignmentOptions.MidlineLeft; description.color = Dim; description.raycastTarget = false;

            Image icon = card.transform.Find("ReputationIcon")?.GetComponent<Image>();
            if (icon == null)
            {
                icon = new GameObject("ReputationIcon",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(card.transform,false);
            }
            icon.sprite = global::DownloadedResources.Load<Sprite>(IconPath + Icons[index]); icon.preserveAspect = true;
            icon.color = Color.white; icon.raycastTarget = false;
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.045f,.24f),new Vector2(.205f,.76f));

            TMP_Text arrow = card.transform.Find("OpenArrow")?.GetComponent<TMP_Text>();
            if (arrow == null)
                arrow = DLWObjectWindowUi.Label(card.transform,"OpenArrow","›",50f,new Vector2(.91f,.08f),new Vector2(.98f,.34f));
            arrow.text = "›"; arrow.fontSize = 50f; arrow.alignment = TextAlignmentOptions.Center;
            arrow.color = Copper; arrow.raycastTarget = false;
        }

        internal static Sprite PanelSprite => global::DownloadedResources.Load<Sprite>(PanelPath);
        internal static Sprite ButtonSprite => global::DownloadedResources.Load<Sprite>(ButtonPath);
        internal static Color HeadingColor => Ink;
        internal static Color AccentColor => Copper;
        internal static Color SecondaryColor => Dim;
    }

    internal sealed class DLWSector34ReputationShell : MonoBehaviour
    {
        private struct RectState
        {
            internal Vector2 Min, Max, Pivot, Position, Size;
            internal static RectState Get(RectTransform r) => new RectState
                { Min=r.anchorMin, Max=r.anchorMax, Pivot=r.pivot, Position=r.anchoredPosition, Size=r.sizeDelta };
            internal void Set(RectTransform r)
                { r.anchorMin=Min; r.anchorMax=Max; r.pivot=Pivot; r.anchoredPosition=Position; r.sizeDelta=Size; }
        }
        private struct ImageState
        {
            internal Sprite Sprite, Override; internal Image.Type Type; internal Color Color; internal bool Raycast;
            internal static ImageState Get(Image i) => new ImageState
                { Sprite=i.sprite, Override=i.overrideSprite, Type=i.type, Color=i.color, Raycast=i.raycastTarget };
            internal void Set(Image i)
                { i.sprite=Sprite; i.overrideSprite=Override; i.type=Type; i.color=Color; i.raycastTarget=Raycast; }
        }

        private RectTransform body, titleRect, closeRect;
        private Transform originalParent;
        private Vector3 originalScale;
        private int originalSiblingIndex;
        private TMP_Text title, closeText, subtitle;
        private Button close;
        private Image image;
        private RectState rootState, bodyState, titleState, closeState;
        private ImageState imageState, closeImageState;
        private TextAlignmentOptions titleAlignment;
        private float titleSize, titleMin, titleMax;
        private Color titleColor;
        private bool titleAutoSize, glassActive, closeGlassActive, fullscreenWasEnabled, fullscreenAdded, reparented;
        private string closeCaption;
        private DLWSector34InformationFullscreen fullscreen;
        private Outline rootOutline;
        private bool rootOutlineWasEnabled;
        private GameObject headerLine, closeGlyph;
        internal bool Applied { get; private set; }

        internal void Apply(RectTransform newBody, TMP_Text newTitle, Button newClose, bool root)
        {
            if (!Applied)
            {
                body=newBody; title=newTitle; close=newClose; image=GetComponent<Image>();
                titleRect=title.rectTransform; closeRect=close.image.rectTransform;
                rootState=RectState.Get((RectTransform)transform); bodyState=RectState.Get(body);
                titleState=RectState.Get(titleRect); closeState=RectState.Get(closeRect);
                imageState=ImageState.Get(image); closeImageState=ImageState.Get(close.image);
                rootOutline=image.GetComponent<Outline>(); rootOutlineWasEnabled=rootOutline != null && rootOutline.enabled;
                titleAlignment=title.alignment; titleSize=title.fontSize; titleMin=title.fontSizeMin;
                titleMax=title.fontSizeMax; titleAutoSize=title.enableAutoSizing; titleColor=title.color;
                closeText=close.GetComponentInChildren<TMP_Text>(true); closeCaption=closeText != null ? closeText.text : "";
                Transform glass=transform.Find("GlassSurface"); glassActive=glass != null && glass.gameObject.activeSelf;
                Transform closeGlass=close.transform.Find("GlassSurface"); closeGlassActive=closeGlass != null && closeGlass.gameObject.activeSelf;
                fullscreen=GetComponent<DLWSector34InformationFullscreen>(); fullscreenWasEnabled=fullscreen != null && fullscreen.enabled;
                if(fullscreen==null){fullscreen=gameObject.AddComponent<DLWSector34InformationFullscreen>();fullscreenAdded=true;}
                else fullscreen.enabled=true;
                MoveToRootCanvas();
                Applied=true;
            }
            else fullscreen.enabled=true;
            Draw(root);
            if (root) RefreshText();
        }

        private void MoveToRootCanvas()
        {
            Canvas canvas=GetComponentInParent<Canvas>();
            RectTransform canvasRoot=canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
            if(canvasRoot==null || transform.parent==canvasRoot)return;
            originalParent=transform.parent;
            originalScale=transform.localScale;
            originalSiblingIndex=transform.GetSiblingIndex();
            transform.SetParent(canvasRoot,false);
            transform.localScale=Vector3.one;
            reparented=true;
        }

        internal void RefreshText()
        {
            if(!Applied)return;
            title.text=GameLocalization.Text("dlw.hud.reputation");
            if(subtitle!=null)subtitle.text=GameLocalization.Text("dlw.hud.reputation.subtitle");
        }

        internal void Restore()
        {
            if(!Applied)return;
            if(fullscreen!=null)fullscreen.enabled=false;
            if(reparented && originalParent!=null)
            {
                transform.SetParent(originalParent,false);
                transform.localScale=originalScale;
                transform.SetSiblingIndex(Mathf.Clamp(originalSiblingIndex,0,originalParent.childCount-1));
            }
            rootState.Set((RectTransform)transform); bodyState.Set(body); titleState.Set(titleRect); closeState.Set(closeRect);
            imageState.Set(image); closeImageState.Set(close.image);
            if(rootOutline!=null)rootOutline.enabled=rootOutlineWasEnabled;
            title.alignment=titleAlignment; title.fontSize=titleSize; title.fontSizeMin=titleMin;
            title.fontSizeMax=titleMax; title.enableAutoSizing=titleAutoSize; title.color=titleColor;
            if(closeText!=null)closeText.text=closeCaption;
            if(transform.Find("GlassSurface") is Transform glass)glass.gameObject.SetActive(glassActive);
            if(close.transform.Find("GlassSurface") is Transform closeGlass)closeGlass.gameObject.SetActive(closeGlassActive);
            if(subtitle!=null)subtitle.gameObject.SetActive(false);
            if(headerLine!=null)headerLine.SetActive(false); if(closeGlyph!=null)closeGlyph.SetActive(false);
            if(fullscreen!=null && !fullscreenAdded)fullscreen.enabled=fullscreenWasEnabled;
            originalParent=null; reparented=false;
            Applied=false;
        }

        internal void StylePage(RectTransform page)
        {
            if(!Applied || page==null)return;
            foreach(TMP_Text label in page.GetComponentsInChildren<TMP_Text>(true))
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(label);
                label.color=label.color.a <= .01f ? DLWSector34ReputationStyle.HeadingColor : label.color;
                label.fontSizeMax=Mathf.Max(label.fontSizeMax,32f);
                label.fontSizeMin=Mathf.Max(label.fontSizeMin,22f);
                label.enableAutoSizing=true;
                label.raycastTarget=false;
            }
            foreach(Button button in page.GetComponentsInChildren<Button>(true))
            {
                Image buttonImage=button.image;
                if(buttonImage==null)continue;
                buttonImage.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                buttonImage.overrideSprite=null;buttonImage.sprite=DLWSector34ReputationStyle.ButtonSprite;
                buttonImage.type=Image.Type.Sliced;buttonImage.color=Color.white;
                if(buttonImage.GetComponent<Outline>() is Outline outline)outline.enabled=false;
                foreach(TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.fontSizeMax=Mathf.Max(label.fontSizeMax,32f);
                    label.fontSizeMin=Mathf.Max(label.fontSizeMin,24f);
                    label.color=DLWSector34ReputationStyle.HeadingColor;
                }
            }
            foreach(Image card in page.GetComponentsInChildren<Image>(true))
            {
                string name=card.name;
                if(name!="SlumsReputationCard" && !name.StartsWith("Unlock_"))continue;
                card.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                card.overrideSprite=null;card.sprite=DLWSector34ReputationStyle.PanelSprite;
                card.type=Image.Type.Sliced;card.color=Color.white;
                if(card.GetComponent<Outline>() is Outline outline)outline.enabled=false;
            }
            TMP_Text summary=page.Find("PeopleReputation")?.GetComponent<TMP_Text>() ??
                page.Find("GuildReputation")?.GetComponent<TMP_Text>() ??
                page.Find("FactionReputation")?.GetComponent<TMP_Text>();
            if(summary!=null)
            {
                DLWMarketUi.SetAnchors(summary.rectTransform,new Vector2(.08f,.24f),new Vector2(.92f,.74f));
                summary.alignment=TextAlignmentOptions.Center;
                summary.fontSize=summary.fontSizeMax=46f;summary.fontSizeMin=32f;
            }
        }

        private void LateUpdate()
        {
            if(!Applied)return;
            DLWMarketUi.SetAnchors(body,new Vector2(.035f,.055f),new Vector2(.965f,.79f));
            DLWMarketUi.SetAnchors(titleRect,new Vector2(.055f,.885f),new Vector2(.76f,.97f));
            DLWMarketUi.SetAnchors(closeRect,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
        }

        private void Draw(bool root)
        {
            transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite=null; image.sprite=DLWSector34ReputationStyle.PanelSprite;
            image.type=Image.Type.Sliced; image.color=Color.white; image.raycastTarget=true;
            if(image.GetComponent<Outline>() is { } outline)outline.enabled=false;
            DLWMarketUi.SetAnchors(body,new Vector2(.035f,.055f),new Vector2(.965f,.79f));
            DLWMarketUi.SetAnchors(titleRect,new Vector2(.055f,.885f),new Vector2(.76f,.97f));
            title.alignment=TextAlignmentOptions.MidlineLeft; title.fontSize=title.fontSizeMax=54f;
            title.fontSizeMin=40f; title.enableAutoSizing=true; title.color=DLWSector34ReputationStyle.HeadingColor;
            subtitle=transform.Find("ReputationSubtitle")?.GetComponent<TMP_Text>();
            if(subtitle==null)subtitle=DLWObjectWindowUi.Label(transform,"ReputationSubtitle","",29f,new Vector2(.055f,.815f),new Vector2(.78f,.885f));
            subtitle.gameObject.SetActive(root); subtitle.fontSize=subtitle.fontSizeMax=29f; subtitle.fontSizeMin=23f;
            subtitle.enableAutoSizing=true; subtitle.alignment=TextAlignmentOptions.MidlineLeft;
            subtitle.color=DLWSector34ReputationStyle.SecondaryColor;
            Image line=transform.Find("ReputationHeaderLine")?.GetComponent<Image>();
            if(line==null){line=new GameObject("ReputationHeaderLine",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)).GetComponent<Image>();line.transform.SetParent(transform,false);line.raycastTarget=false;}
            headerLine=line.gameObject;headerLine.SetActive(true);line.color=new Color(.70f,.56f,.37f,.78f);
            DLWMarketUi.SetAnchors(line.rectTransform,new Vector2(.035f,.795f),new Vector2(.965f,.799f));
            close.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            close.image.overrideSprite=null;close.image.sprite=DLWSector34ReputationStyle.ButtonSprite;
            close.image.type=Image.Type.Sliced;close.image.color=Color.white;if(closeText!=null)closeText.text="";
            DLWMarketUi.SetAnchors(closeRect,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
            var glyph=close.transform.Find("Sector34ReputationCloseGlyph")?.GetComponent<DLWSector34CloseGlyph>();
            if(glyph==null){glyph=new GameObject("Sector34ReputationCloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();glyph.transform.SetParent(close.transform,false);}
            closeGlyph=glyph.gameObject;closeGlyph.SetActive(true);glyph.color=DLWSector34ReputationStyle.AccentColor;glyph.raycastTarget=false;
            glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);glyph.rectTransform.sizeDelta=new Vector2(42f,42f);
        }
    }
}
