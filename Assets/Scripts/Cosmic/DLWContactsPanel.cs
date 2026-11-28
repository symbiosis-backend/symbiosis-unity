using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWContactWindowOwner : MonoBehaviour
    {
        private string character, token;
        private void Awake() { character=DLWOnlineCharacterRosterService.ActiveCharacterId;token=ProfileService.GetCurrentSessionToken(); }
        private void Update()
        {
            if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId || token!=ProfileService.GetCurrentSessionToken()) Destroy(gameObject);
        }
    }
    internal sealed class DLWContactsPanel : MonoBehaviour
    {
        private RectTransform content;
        private string signature, character;
        private bool invitations;
        private float nextRefresh;
        private Button contactsTab, invitationsTab;
        private TMP_Text heading, subtitle;
        private ScrollRect listScroll;
        private void OnEnable() { AppSettings.OnLanguageChanged += LanguageChanged; }
        private void OnDisable() { AppSettings.OnLanguageChanged -= LanguageChanged; }
        private void LanguageChanged(GameLanguage language) { signature=null; RefreshLabels(); }
        private void RefreshLabels()
        {
            if(heading!=null)heading.text=GameLocalization.Text("dlw.contact.contacts");
            if(subtitle!=null)subtitle.text=GameLocalization.Text("dlw.contact.window_subtitle");
            if(transform.Find("PresenceLegend")?.GetComponent<TMP_Text>() is TMP_Text legend)
                legend.text="<color=#83B795>●</color> "+GameLocalization.Text("dlw.contact.controlled")+"    <color=#D4A56C>●</color> "+GameLocalization.Text("dlw.contact.autonomous")+"    <color=#A5A29C>●</color> "+GameLocalization.Text("dlw.contact.offline");
            foreach(var tab in new[]{contactsTab,invitationsTab})
            {
                if(tab==null)continue;
                var label=tab.GetComponentInChildren<TMP_Text>(true);
                label.text=GameLocalization.Text(tab==contactsTab?"dlw.contact.contacts":"dlw.contact.invitations");
                label.color=(tab==invitationsTab)==invitations?new Color(.82f,.66f,.43f):new Color(.90f,.85f,.75f);
            }
        }
        private void SelectTab(bool incoming) { invitations=incoming;signature=null;RefreshLabels();if(listScroll!=null){listScroll.StopMovement();listScroll.verticalNormalizedPosition=1f;} }
        private static bool Slums(Transform root) => root.gameObject.scene.name=="DLW_ShadowsQuarter";
        private static void Surface(Image image, bool panel=false)
        {
            if(!Slums(image.transform)){DLWAccountMenuStyle.Surface(image,panel?"panel-shell":"row-shell");return;}
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            image.overrideSprite=null;image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/"+(panel?"panel":"button"));
            image.type=Image.Type.Sliced;image.color=Color.white;
            if(image.GetComponent<Outline>() is Outline edge)edge.enabled=false;
        }
        private static void DecorateWindow(RectTransform root)
        {
            RectTransform previous=root.parent as RectTransform;
            if(Slums(root))
            {
                Canvas owner=root.GetComponentInParent<Canvas>();if(owner!=null){root.SetParent(owner.rootCanvas.transform,false);root.localScale=Vector3.one;}
                if(root.GetComponent<DLWSector34InformationFullscreen>()==null)root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
                if(previous!=null&&previous.GetComponent<DLWContactsPanel>()!=null)
                    root.gameObject.AddComponent<DLWContactPageReturn>().Hide(previous);
                var background=root.GetComponent<Image>();background.transform.Find("GlassSurface")?.gameObject.SetActive(false);background.overrideSprite=null;background.sprite=null;background.color=new Color(.125f,.153f,.161f,1);background.raycastTarget=true;
                foreach(Shadow edge in background.GetComponents<Shadow>())edge.enabled=false;
            }
            else Surface(root.GetComponent<Image>(),true);
            if(root.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading){Caption(heading,48);DLWMarketUi.SetAnchors(heading.rectTransform,new Vector2(.045f,.865f),new Vector2(.84f,.97f));}
            if(root.Find("CloseBounds/Close")?.GetComponent<Button>() is Button close)
            {
                Surface(close.image);
                if(close.transform.parent is RectTransform bounds)DLWMarketUi.SetAnchors(bounds,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
                if(close.GetComponent<AspectRatioFitter>() is AspectRatioFitter fit)fit.enabled=false;
                DLWMarketUi.SetAnchors(close.image.rectTransform,Vector2.zero,Vector2.one);
                if(close.transform.Find("ActionIcon") is Transform old)old.gameObject.SetActive(false);
                var glyph=new GameObject("ContactsCloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                glyph.transform.SetParent(close.transform,false);glyph.raycastTarget=false;glyph.color=new Color(.82f,.66f,.43f);
                glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);glyph.rectTransform.sizeDelta=new Vector2(40f,40f);
            }
        }
        private static void Caption(TMP_Text label,float size=36f)
        {
            DLWCharacterSelectionMenuSkin.ApplyFont(label);
            label.fontSize=label.fontSizeMax=size;label.fontSizeMin=size-8f;label.enableAutoSizing=true;
            label.color=new Color(.90f,.85f,.75f);label.raycastTarget=false;label.richText=false;
        }

        internal static RectTransform Open(RectTransform parent)
        {
            DLWPlayerAcquaintancesRuntime.Ensure();
            if(parent!=null&&parent.gameObject.scene.name=="DLW_ShadowsQuarter")
            {Canvas owner=parent.GetComponentInParent<Canvas>();if(owner!=null)parent=owner.rootCanvas.transform as RectTransform;}
            var existing=parent.Find("PlayerContacts") as RectTransform;
            if (existing!=null) { existing.gameObject.SetActive(true); existing.SetAsLastSibling(); return existing; }
            RectTransform root=null;
            root=DLWObjectWindowUi.Frame(parent,"PlayerContacts",GameLocalization.Text("dlw.contact.contacts"),()=>Destroy(root.gameObject));
            root.gameObject.AddComponent<DLWContactWindowOwner>();
            var view=root.gameObject.AddComponent<DLWContactsPanel>();
            view.character=DLWOnlineCharacterRosterService.ActiveCharacterId;
            root.gameObject.AddComponent<DLWSector34InformationFullscreen>();DecorateWindow(root);
            view.heading=root.Find("Title").GetComponent<TMP_Text>();Caption(view.heading,48f);
            DLWMarketUi.SetAnchors(view.heading.rectTransform,new Vector2(.04f,.875f),new Vector2(.82f,.97f));
            view.subtitle=DLWObjectWindowUi.Label(root,"Subtitle","",29f,new Vector2(.043f,.805f),new Vector2(.87f,.88f));Caption(view.subtitle,29f);
            var contacts=DLWObjectWindowUi.Button(root,"Contacts",GameLocalization.Text("dlw.contact.contacts"),()=>view.SelectTab(false),new Vector2(.035f,.69f),new Vector2(.49f,.79f));
            var invites=DLWObjectWindowUi.Button(root,"Invitations",GameLocalization.Text("dlw.contact.invitations"),()=>view.SelectTab(true),new Vector2(.51f,.69f),new Vector2(.965f,.79f));
            view.contactsTab=contacts;view.invitationsTab=invites;
            foreach(var tab in new[]{contacts,invites}){Surface(tab.image);Caption(tab.GetComponentInChildren<TMP_Text>(true),40f);}
            view.RefreshLabels();
            var viewport=new GameObject("Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D),typeof(ScrollRect)).GetComponent<RectTransform>();
            viewport.SetParent(root,false); DLWMarketUi.SetAnchors(viewport,new Vector2(.035f,.09f),new Vector2(.965f,.66f));
            viewport.GetComponent<Image>().color=new Color(0f,0f,0f,.08f);
            var scroll=viewport.GetComponent<ScrollRect>(); scroll.viewport=viewport;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;view.listScroll=scroll;
            view.content=new GameObject("Content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            view.content.SetParent(viewport,false);view.content.anchorMin=new Vector2(0f,1f);view.content.anchorMax=Vector2.one;view.content.pivot=new Vector2(.5f,1f);view.content.sizeDelta=Vector2.zero;
            var layout=view.content.GetComponent<VerticalLayoutGroup>();layout.spacing=16f;layout.padding=new RectOffset(8,8,8,8);layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandHeight=false;
            view.content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=view.content;
            var legend=DLWObjectWindowUi.Label(root,"PresenceLegend",
                "<color=#55E98A>●</color> "+GameLocalization.Text("dlw.contact.controlled")+"    "+
                "<color=#FFAE42>●</color> "+GameLocalization.Text("dlw.contact.autonomous")+"    "+
                "<color=#F16B6B>●</color> "+GameLocalization.Text("dlw.contact.offline"),26f,
                new Vector2(.06f,.015f),new Vector2(.94f,.07f));
            legend.alignment=TextAlignmentOptions.Center;Caption(legend,26f);legend.richText=true;view.RefreshLabels();
            return root;
        }

        private void Update()
        {
            if(character!=DLWOnlineCharacterRosterService.ActiveCharacterId) {Destroy(gameObject);return;}
            if(Time.unscaledTime<nextRefresh)return; nextRefresh=Time.unscaledTime+.5f;
            var key=new StringBuilder(invitations?"requests":"contacts");
            if(invitations) foreach(var request in DLWPlayerAcquaintancesRuntime.Incoming ?? Array.Empty<DLWPlayerAcquaintancesRuntime.Invitation>()) key.Append(request.requestId).Append(request.kind);
            else foreach(var contact in DLWPlayerAcquaintancesRuntime.Contacts ?? Array.Empty<DLWPlayerAcquaintancesRuntime.Contact>())key.Append(contact.publicPlayerId).Append(contact.characterId).Append(contact.name).Append(contact.profileNickname).Append(contact.controlState).Append(contact.isFriend);
            if(signature==key.ToString())return;signature=key.ToString();
            foreach(Transform child in content) {child.gameObject.SetActive(false);Destroy(child.gameObject);}
            int count=0;
            if(invitations)
            {
                foreach(var request in DLWPlayerAcquaintancesRuntime.Incoming ?? Array.Empty<DLWPlayerAcquaintancesRuntime.Invitation>())
                {
                    var item=request;
                    Row(GameLocalization.Text(item.kind=="friend"?"dlw.contact.friend_title":"dlw.contact.title"),"message",()=>OpenInvitation((RectTransform)transform,item),GameLocalization.Text("dlw.contact.open_invitation")); count++;
                }
            }
            else
            {
                foreach(var contact in DLWPlayerAcquaintancesRuntime.Contacts ?? Array.Empty<DLWPlayerAcquaintancesRuntime.Contact>())
                {
                    var item=contact;
                    Row(item.name,"profile",()=>OpenProfile((RectTransform)transform,item.publicPlayerId,item.characterId),item.profileNickname,item.controlState,GameLocalization.Text(item.isFriend?"dlw.contact.friend":"dlw.contact.known")); count++;
                }
            }
            if(count==0)
            {
                var empty=DLWObjectWindowUi.Label(content,"Empty",GameLocalization.Text(invitations?"dlw.contact.no_invites":"dlw.contact.empty"),34f,Vector2.zero,Vector2.one);
                empty.alignment=TextAlignmentOptions.Center;
                empty.gameObject.AddComponent<LayoutElement>().preferredHeight=150f;
            }
        }

        private void Row(string caption,string icon,UnityEngine.Events.UnityAction clicked,string account="",string state=null,string relation="")
        {
            var row=DLWObjectWindowUi.Button(content,"Contact",caption,clicked,Vector2.zero,Vector2.one);
            Surface(row.image);row.gameObject.AddComponent<LayoutElement>().preferredHeight=156f;
            var text=row.GetComponentInChildren<TMP_Text>(true);Caption(text,40f);text.text=caption;
            text.alignment=TextAlignmentOptions.MidlineLeft;
            DLWMarketUi.SetAnchors(text.rectTransform,new Vector2(.105f,.47f),new Vector2(.53f,.94f));
            var secondary=DLWObjectWindowUi.Label(row.transform,"Account",account??"",29f,new Vector2(.108f,.12f),new Vector2(.53f,.48f));Caption(secondary,29f);
            if(state!=null)
            {
                var status=DLWObjectWindowUi.Label(row.transform,"Presence",GameLocalization.Text(state=="controlled"?"dlw.contact.controlled":state=="auto"?"dlw.contact.autonomous":"dlw.contact.offline"),29f,new Vector2(.55f,.49f),new Vector2(.81f,.91f));Caption(status,29f);
                status.color=state=="controlled"?new Color(.51f,.72f,.58f):state=="auto"?new Color(.83f,.65f,.42f):new Color(.65f,.64f,.61f);
                var kind=DLWObjectWindowUi.Label(row.transform,"Relation",relation,29f,new Vector2(.55f,.12f),new Vector2(.81f,.49f));Caption(kind,29f);
            }
            var action=DLWObjectWindowUi.Label(row.transform,"Action",GameLocalization.Text(state==null?"dlw.contact.open_short":"dlw.contact.profile_short")+"  ›",30f,new Vector2(.82f,.2f),new Vector2(.98f,.8f));Caption(action,30f);action.alignment=TextAlignmentOptions.Center;
            var picture=DLWPhoneHudStyle.Icon(row.image.rectTransform,icon,new Color(.82f,.66f,.43f),72f,0f,"ContactIcon");
            DLWMarketUi.SetAnchors(picture.rectTransform,new Vector2(.02f,.18f),new Vector2(.085f,.82f));
        }

        internal static RectTransform OpenInvitation(RectTransform parent,DLWPlayerAcquaintancesRuntime.Invitation invitation)
        {
            RectTransform root=null;
            bool friends=invitation.kind=="friend";
            TMP_Text message=null;
            root=DLWObjectWindowUi.Frame(parent,"ContactInvitation",GameLocalization.Text(friends?"dlw.contact.friend_title":"dlw.contact.title"),()=>{Respond(false);if(root!=null)Destroy(root.gameObject);});
            root.gameObject.AddComponent<DLWContactWindowOwner>();
            DecorateWindow(root);
            var icon=DLWPhoneHudStyle.Icon(root,"users",new Color(1f,.78f,.3f),160f,0f,"InvitationIcon");
            DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.40f,.62f),new Vector2(.60f,.83f));
            message=DLWObjectWindowUi.Label(root,"Message",GameLocalization.Text(friends?"dlw.contact.friend_invitation":"dlw.contact.invitation"),36f,new Vector2(.12f,.28f),new Vector2(.88f,.61f));
            message.alignment=TextAlignmentOptions.Center;
            var yes=DLWObjectWindowUi.Button(root,"Accept",GameLocalization.Text(friends?"dlw.contact.add_friend":"dlw.contact.meet"),()=>Respond(true),new Vector2(.12f,.10f),new Vector2(.48f,.23f));
            var no=DLWObjectWindowUi.Button(root,"Decline",GameLocalization.Text("dlw.contact.decline"),()=>Respond(false),new Vector2(.52f,.10f),new Vector2(.88f,.23f));
            Surface(yes.image);Surface(no.image);
            foreach(var button in new[]{yes,no}) {var text=button.GetComponentInChildren<TMP_Text>(true);text.fontSize=text.fontSizeMax=38f;text.fontSizeMin=26f;}
            return root;

            void Respond(bool accept)
            {
                if(DLWPlayerAcquaintancesRuntime.Busy)return;
                DLWPlayerAcquaintancesRuntime.Respond(invitation.requestId,accept,response=>{
                    if(root==null)return;
                    if(response.success || response.error=="introduction-request-expired" || response.error=="introduction-request-unavailable")Destroy(root.gameObject);
                    else message.text=GameLocalization.Text("dlw.contact.failed");
                });
            }
        }

        internal static void OpenProfile(RectTransform parent,string publicId,string characterId)
        {
            RectTransform root=null;
            root=DLWObjectWindowUi.Frame(parent,"AcquaintanceProfile",GameLocalization.Text("dlw.contact.profile"),()=>Destroy(root.gameObject));
            root.gameObject.AddComponent<DLWContactWindowOwner>();
            DecorateWindow(root);
            string ownCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;
            var text=DLWObjectWindowUi.Label(root,"Profile",GameLocalization.Text("dlw.home.activity.loading"),38f,new Vector2(.38f,.20f),new Vector2(.91f,.78f));
            text.alignment=TextAlignmentOptions.MidlineLeft;Caption(text,38);
            DLWPlayerAcquaintancesRuntime.LoadProfile(publicId,characterId,response=>{
                if(root==null)return;
                if(ownCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId){Destroy(root.gameObject);return;}
                if(!response.success||response.profile==null){text.text=GameLocalization.Text("dlw.contact.failed");return;}
                var profile=response.profile;
                text.richText=false;
                text.text=profile.name+(string.IsNullOrWhiteSpace(profile.profileNickname)?"":" ("+profile.profileNickname+")")+"\n\n"+(string.IsNullOrEmpty(profile.dynastyName)?"":GameLocalization.Format("dlw.contact.dynasty",profile.dynastyName)+"\n\n")+GameLocalization.Text("dlw.contact.known");
                var portrait=string.IsNullOrEmpty(profile.portraitResource)?null:ProfileAvatarBuilderCatalog.GetPortraitSprite(profile.portraitResource);
                portrait ??= global::DownloadedResources.Load<Sprite>(profile.portraitResource ?? "");
                if(portrait!=null)
                {
                    var image=DLWMarketUi.CreateImage(root,"Portrait",Color.white);image.sprite=portrait;image.preserveAspect=true;image.raycastTarget=false;
                    DLWMarketUi.SetAnchors(image.rectTransform,new Vector2(.08f,.25f),new Vector2(.32f,.75f));
                }
                else
                {
                    var icon=DLWPhoneHudStyle.Icon(root,"profile",new Color(.35f,.9f,1f),180f,0f,"PortraitFallback");
                    DLWMarketUi.SetAnchors(icon.rectTransform,new Vector2(.08f,.25f),new Vector2(.32f,.75f));
                }
            });
        }
    }
    internal sealed class DLWContactPageReturn : MonoBehaviour
    {
        private CanvasGroup source;
        private float alpha;
        private bool interactable,raycasts;
        internal void Hide(RectTransform page)
        {
            source=page.GetComponent<CanvasGroup>();if(source==null)source=page.gameObject.AddComponent<CanvasGroup>();
            alpha=source.alpha;interactable=source.interactable;raycasts=source.blocksRaycasts;
            source.alpha=0;source.interactable=false;source.blocksRaycasts=false;
        }
        private void OnDestroy(){if(source!=null){source.alpha=alpha;source.interactable=interactable;source.blocksRaycasts=raycasts;}}
    }

}
