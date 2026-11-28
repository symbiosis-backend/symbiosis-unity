using MahjongGame;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Account overview and photo-album entry for HUD profile pages.</summary>
    internal sealed class DLWAccountProfileWindow : MonoBehaviour
    {
        private const string RootName = "DLWAccountProfileWindow";
        private const string PanelPath = "DynastyLegacy/UI/Sector34InformationV01/panel";
        private const string ButtonPath = "DynastyLegacy/UI/Sector34InformationV01/button";
        private TMP_Text title, subtitle, accountName, accountNameValue, publicId, visibility;
        private Image avatar;
        private Button photoAlbumButton;

        internal static void Show(RectTransform parent)
        {
            if (parent == null) return;
            Transform existing = parent.Find(RootName);
            if (existing != null && existing.TryGetComponent(out DLWAccountProfileWindow current))
            {
                current.transform.SetAsLastSibling();
                current.Refresh();
                return;
            }
            GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasRenderer),
                typeof(Image), typeof(GraphicRaycaster), typeof(DLWAccountProfileWindow));
            root.transform.SetParent(parent, false);
            current = root.GetComponent<DLWAccountProfileWindow>();
            current.Build();
        }

        private void OnEnable()
        {
            ProfileRuntimeBootstrap.EnsureServices();
            ProfilePhotoAlbumRuntime.Ensure();
            ProfileService.ProfileChanged += Refresh;
            ProfilePhotoAlbumRuntime.Changed += Refresh;
            AppSettings.OnLanguageChanged += OnLanguageChanged;
            Refresh();
        }

        private void OnDisable()
        {
            ProfileService.ProfileChanged -= Refresh;
            ProfilePhotoAlbumRuntime.Changed -= Refresh;
            AppSettings.OnLanguageChanged -= OnLanguageChanged;
        }

        private void OnLanguageChanged(GameLanguage language) => Refresh();

        private void Build()
        {
            RectTransform root = transform as RectTransform;
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true; canvas.sortingOrder = 32745;
            Image shade = GetComponent<Image>();
            shade.color = new Color(.008f,.012f,.012f,1f); shade.raycastTarget = true;

            RectTransform safe = new GameObject("SafeArea", typeof(RectTransform)).GetComponent<RectTransform>();
            safe.SetParent(root, false);
            bool sector34=gameObject.scene.name=="DLW_ShadowsQuarter";
            SetAnchors(safe, sector34?Vector2.zero:new Vector2(.025f,.045f), sector34?Vector2.one:new Vector2(.975f,.955f));
            RectTransform frame = DLWObjectWindowUi.Frame(safe, "AccountOverviewFrame",
                GameLocalization.Text("dlw.account_overview.title"), Close);
            ApplyPanel(frame.GetComponent<Image>());
            if(sector34)SetAnchors(frame,Vector2.zero,Vector2.one);
            DLWGameplayModalGuard.Attach(frame.gameObject);
            Button close = frame.Find("CloseBounds/Close")?.GetComponent<Button>();
            if (close != null)
            {
                ApplyButton(close);
                if(sector34)
                {
                    if(close.transform.parent is RectTransform bounds)SetAnchors(bounds,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
                    if(close.GetComponent<AspectRatioFitter>() is AspectRatioFitter aspect)aspect.enabled=false;
                    SetAnchors(close.image.rectTransform,Vector2.zero,Vector2.one);
                    close.transform.Find("ActionIcon")?.gameObject.SetActive(false);
                    foreach(TMP_Text label in close.GetComponentsInChildren<TMP_Text>(true))label.gameObject.SetActive(false);
                    var glyph=new GameObject("AccountCloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                    glyph.transform.SetParent(close.transform,false);glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);
                    glyph.rectTransform.sizeDelta=new Vector2(40,40);glyph.color=new Color(.82f,.66f,.43f);glyph.raycastTarget=false;
                }
            }

            title = frame.Find("Title")?.GetComponent<TMP_Text>();
            if (title != null)
            {
                title.alignment=TextAlignmentOptions.MidlineLeft;title.color=new Color(.91f,.79f,.60f);
                DLWCharacterSelectionMenuSkin.ApplyFont(title);title.fontSize=title.fontSizeMax=48;title.fontSizeMin=40;
                if(sector34)SetAnchors(title.rectTransform,new Vector2(.045f,.865f),new Vector2(.84f,.97f));
            }
            subtitle = Text(frame, "Subtitle", "", 32f, new Vector2(.055f,.825f), new Vector2(.945f,.875f),
                TextAlignmentOptions.MidlineLeft, new Color(.67f,.61f,.51f));

            Image identity = Panel(frame, "IdentityPanel", new Vector2(.055f,.13f), new Vector2(.39f,.78f));
            Image account = Panel(frame, "AccountPanel", new Vector2(.42f,.13f), new Vector2(.945f,.78f));
            RectTransform avatarSlot = new GameObject("AvatarSlot", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            avatarSlot.SetParent(identity.transform, false);
            SetAnchors(avatarSlot, new Vector2(.16f,.30f), new Vector2(.84f,.84f));
            avatarSlot.GetComponent<Image>().color = new Color(.025f,.04f,.045f,.96f);
            AspectRatioFitter fit = avatarSlot.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1f;
            avatar = new GameObject("AccountAvatar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            avatar.transform.SetParent(avatarSlot, false); SetAnchors(avatar.rectTransform, new Vector2(.07f,.07f), new Vector2(.93f,.93f));
            avatar.preserveAspect = true; avatar.raycastTarget = false;
            accountName = Text(identity.rectTransform, "AccountName", "", 40f, new Vector2(.08f,.12f), new Vector2(.92f,.26f),
                TextAlignmentOptions.Center, new Color(.94f,.87f,.72f));
            accountName.fontStyle = FontStyles.Bold;

            Label(account.rectTransform, "AccountNameLabel", "dlw.account_overview.account_name", .10f, .80f);
            TMP_Text nameValue = Text(account.rectTransform, "AccountNameValue", "", 40f, new Vector2(.10f,.62f), new Vector2(.90f,.77f),
                TextAlignmentOptions.MidlineLeft, Color.white);
            nameValue.name = "AccountNameValue";
            Label(account.rectTransform, "PublicIdLabel", "dlw.account_overview.public_id", .10f, .48f);
            publicId = Text(account.rectTransform, "PublicIdValue", "", 40f, new Vector2(.10f,.31f), new Vector2(.90f,.45f),
                TextAlignmentOptions.MidlineLeft, new Color(.82f,.83f,.76f));
            Label(account.rectTransform, "VisibilityLabel", "dlw.account_overview.visibility", .10f, .18f);
            visibility = Text(account.rectTransform, "VisibilityValue", "", 40f, new Vector2(.10f,.04f), new Vector2(.90f,.17f),
                TextAlignmentOptions.MidlineLeft, new Color(.82f,.83f,.76f));
            accountNameValue=nameValue;
            photoAlbumButton=DLWObjectWindowUi.Button(frame,"PhotoAlbum",GameLocalization.Text("profile.photos.title"),
                ()=>ProfilePhotoAlbumRuntime.Open(root,root,false),new Vector2(.055f,.025f),new Vector2(.39f,.115f));
            ApplyButton(photoAlbumButton);
            if(photoAlbumButton.GetComponentInChildren<TMP_Text>(true) is TMP_Text albumCaption)
            {DLWCharacterSelectionMenuSkin.ApplyFont(albumCaption);albumCaption.fontSize=albumCaption.fontSizeMax=36;albumCaption.fontSizeMin=30;albumCaption.color=new Color(.90f,.85f,.76f);}
            Refresh();
        }

        private void Refresh()
        {
            if (title == null) return;
            ProfileRuntimeBootstrap.EnsureServices();
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            if(photoAlbumButton!=null)photoAlbumButton.interactable=profile!=null;
            title.text = GameLocalization.Text("dlw.account_overview.title");
            subtitle.text = GameLocalization.Text("dlw.account_overview.subtitle");
            if(photoAlbumButton!=null&&photoAlbumButton.GetComponentInChildren<TMP_Text>(true) is TMP_Text albumCaption)
                albumCaption.text=GameLocalization.Text("profile.photos.title");
            foreach (TMP_Text label in GetComponentsInChildren<TMP_Text>(true))
            {
                string key = label.name switch
                {
                    "AccountNameLabel" => "dlw.account_overview.account_name",
                    "PublicIdLabel" => "dlw.account_overview.public_id",
                    "VisibilityLabel" => "dlw.account_overview.visibility",
                    _ => null
                };
                if (key != null) label.text = GameLocalization.Text(key);
            }
            if (profile == null)
            {
                accountName.text = GameLocalization.Text("dlw.account_overview.unavailable"); publicId.text = "—"; visibility.text = "—"; avatar.sprite = null;
                accountNameValue.text=accountName.text;
                return;
            }
            profile.EnsureData();
            accountName.text = string.IsNullOrWhiteSpace(profile.DisplayName) ? GameLocalization.Text("common.player") : profile.DisplayName;
            accountNameValue.text=accountName.text;
            publicId.text = string.IsNullOrWhiteSpace(profile.PublicPlayerId) ? "—" : profile.PublicPlayerId;
            visibility.text = GameLocalization.Text(profile.IsProfilePublic ? "profile.privacy.public" : "profile.privacy.private");
            avatar.sprite = ProfilePhotoAlbumRuntime.GetSelectedAvatarSprite(profile) ?? ProfileAvatarResources.GetDisplaySprite(profile);
        }

        private void Close() => Destroy(gameObject);

        private static Image Panel(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            Image panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(parent, false); SetAnchors(panel.rectTransform, min, max); ApplyPanel(panel); return panel;
        }
        private static void ApplyPanel(Image image)
        {
            if (image == null) return; image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            if(image.gameObject.scene.name!="DLW_ShadowsQuarter")
            {DLWAccountMenuStyle.Surface(image,"panel-shell");return;}
            image.sprite = global::DownloadedResources.Load<Sprite>(PanelPath); image.type = Image.Type.Sliced; image.color = Color.white; image.pixelsPerUnitMultiplier = 1f; image.raycastTarget = false;
        }
        private static void ApplyButton(Button button)
        {
            if(button.gameObject.scene.name!="DLW_ShadowsQuarter")
            {DLWAccountMenuStyle.Surface(button.image,"row-shell");return;}
            button.image.transform.Find("GlassSurface")?.gameObject.SetActive(false); button.image.sprite = global::DownloadedResources.Load<Sprite>(ButtonPath);
            button.image.type = Image.Type.Sliced; button.image.color = Color.white; button.image.pixelsPerUnitMultiplier = 1f;
        }
        private static void Label(RectTransform parent, string name, string key, float left, float bottom)
        {
            Text(parent, name, GameLocalization.Text(key), 32f, new Vector2(left,bottom), new Vector2(.90f,bottom+.10f), TextAlignmentOptions.MidlineLeft, new Color(.78f,.69f,.55f));
        }
        private static TMP_Text Text(RectTransform parent, string name, string value, float size, Vector2 min, Vector2 max, TextAlignmentOptions align, Color color)
        {
            TMP_Text text = DLWObjectWindowUi.Label(parent, name, value, size, min, max); DLWCharacterSelectionMenuSkin.ApplyFont(text);text.alignment = align; text.color = color; text.richText=false;text.enableAutoSizing = true; text.fontSizeMin = size >= 40f ? 32f : 26f; text.fontSizeMax = size; text.raycastTarget = false; return text;
        }
        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        { rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    }

}
