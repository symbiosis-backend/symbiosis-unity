using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Server-owned consent and character-pair identity. Never use cached contacts
    // belonging to another active character/session.
    internal sealed class DLWPlayerAcquaintancesRuntime : MonoBehaviour
    {
        [Serializable] internal sealed class Contact
        {
            public string publicPlayerId, characterId, name, dynastyName, profileNickname, controlState;
            public bool isFriend;
        }
        [Serializable] internal sealed class Invitation
        {
            public string requestId, publicPlayerId, characterId, kind;
        }
        [Serializable] internal sealed class Profile
        {
            public string name, dynastyName, role, portraitResource, profileNickname;
        }
        [Serializable] internal sealed class Response
        {
            public bool success;
            public string error;
            public Contact[] contacts;
            public Invitation[] incoming, outgoing;
            public Profile profile;
        }
        [Serializable] private sealed class Payload
        {
            public string token, characterId, targetPublicPlayerId, targetCharacterId, requestId, kind;
            public bool accept, blockFor24h;
        }
        private static DLWPlayerAcquaintancesRuntime instance;
        private Response state;
        private string character, token;
        private bool polling, acting;
        private float nextPoll;
        internal static bool Busy => instance != null && instance.acting;
        internal static string Stranger(string gender) => GameLocalization.Text(gender == "female"
            ? "dlw.player.stranger_female" : gender == "male" ? "dlw.player.stranger_male" : "dlw.player.stranger");
        internal static string DisplayName(Contact contact) => contact == null ? Stranger(null) :
            contact.name + (string.IsNullOrWhiteSpace(contact.profileNickname) ? "" : " (" + contact.profileNickname + ")");
        internal static string StatusName(string name, string state)
        {
            string color = state == "controlled" ? "55E98A" : state == "auto" ? "FFAE42" : state == "offline" ? "F16B6B" : "A4AFBC";
            return "<color=#" + color + ">●</color>  " + (name ?? "").Replace("<","‹").Replace(">","›");
        }
        internal static Invitation[] Incoming => instance != null && instance.IsCurrent ? instance.state?.incoming : null;
        internal static Contact[] Contacts => instance != null && instance.IsCurrent ? instance.state?.contacts : null;
        private bool IsCurrent => character == DLWOnlineCharacterRosterService.ActiveCharacterId && token == ProfileService.GetCurrentSessionToken();

        internal static void Ensure()
        {
            if (instance != null) return;
            var host = new GameObject("DLW_PlayerAcquaintances");
            PersistentObjectUtility.DontDestroyOnLoad(host);
            instance = host.AddComponent<DLWPlayerAcquaintancesRuntime>();
        }

        internal static Contact Find(string publicId, string characterId)
        {
            if (instance == null || !instance.IsCurrent || string.IsNullOrEmpty(characterId)) return null;
            foreach (var contact in instance.state?.contacts ?? Array.Empty<Contact>())
                if (contact.publicPlayerId == publicId && contact.characterId == characterId) return contact;
            return null;
        }

        internal static bool IsOutgoing(string publicId, string characterId, string kind = "meet")
        {
            if (instance == null || !instance.IsCurrent) return false;
            foreach (var request in instance.state?.outgoing ?? Array.Empty<Invitation>())
                if (request.publicPlayerId == publicId && request.characterId == characterId && request.kind == kind) return true;
            return false;
        }

        internal static void Request(string publicId, string characterId, Action<Response> completed, string kind = "meet")
        {
            Ensure();
            instance.StartCoroutine(instance.Send("request", new Payload { targetPublicPlayerId=publicId, targetCharacterId=characterId, kind=kind }, completed));
        }
        internal static void Respond(string requestId, bool accept, Action<Response> completed, bool blockFor24h = false)
        {
            Ensure();
            instance.StartCoroutine(instance.Send("respond", new Payload { requestId=requestId, accept=accept, blockFor24h=blockFor24h }, completed));
        }
        internal static void LoadProfile(string publicId, string characterId, Action<Response> completed)
        {
            Ensure();
            instance.StartCoroutine(instance.Send("profile", new Payload { targetPublicPlayerId=publicId, targetCharacterId=characterId }, completed));
        }

        // A compact consent card: the transparent root deliberately owns the modal/input guard,
        // while only the centered child is visually present. The adjacent controls are siblings
        // of the masked card so the close affordance never competes with the title or body text.
        internal static RectTransform OpenCompactInvitation(RectTransform parent, Invitation invitation)
        {
            if (parent == null || invitation == null) return null;
            RectTransform root = new GameObject("ContactInvitation", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            DLWMarketUi.SetAnchors(root, Vector2.zero, Vector2.one);
            Image blocker = root.GetComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, .30f);
            blocker.raycastTarget = true;
            DLWGameplayModalGuard.Attach(root.gameObject);

            RectTransform compact = new GameObject("CompactInvitationLayout", typeof(RectTransform), typeof(DLWCompactInvitationFit)).GetComponent<RectTransform>();
            compact.SetParent(root, false);
            compact.anchorMin = compact.anchorMax = compact.pivot = new Vector2(.5f, .5f);
            compact.sizeDelta = new Vector2(1160f, 440f);
            compact.anchoredPosition = Vector2.zero;

            RectTransform card = new GameObject("CompactCard", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            card.SetParent(compact, false);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, .5f);
            card.sizeDelta = new Vector2(1100f, 420f);
            card.anchoredPosition = Vector2.zero;
            Image surface = card.GetComponent<Image>();
            surface.color = new Color(.012f, .03f, .045f, .985f);
            ContactSurface(surface,true);
            bool fullscreen = root.gameObject.scene.name == "DLW_ShadowsQuarter";
            if(fullscreen)
            {
                Canvas canvas=root.GetComponentInParent<Canvas>();
                if(canvas!=null)root.SetParent(canvas.rootCanvas.transform,false);
                root.localScale=Vector3.one;root.gameObject.AddComponent<DLWSector34InformationFullscreen>();
                blocker.color=new Color(.125f,.153f,.161f,1);
                compact.GetComponent<DLWCompactInvitationFit>().enabled=false;
                DLWMarketUi.SetAnchors(compact,Vector2.zero,Vector2.one);
                DLWMarketUi.SetAnchors(card,new Vector2(.04f,.06f),new Vector2(.96f,.96f));
                surface.sprite=null;surface.overrideSprite=null;surface.color=new Color(.125f,.153f,.161f,1);
                root.gameObject.AddComponent<DLWContactWindowOwner>();
            }

            bool friends = invitation.kind == "friend";
            string details = GameLocalization.Text(friends ? "dlw.contact.friend_invitation" : "dlw.contact.invitation");
            int firstParagraph = details.IndexOf("\n\n", StringComparison.Ordinal);
            string brief = firstParagraph >= 0 ? details.Substring(0, firstParagraph) : details;
            string openedCharacter = DLWOnlineCharacterRosterService.ActiveCharacterId;
            string openedToken = ProfileService.GetCurrentSessionToken();
            TMP_Text message = null;
            bool IsInvitationCurrent()
            {
                bool current = root != null && openedCharacter == DLWOnlineCharacterRosterService.ActiveCharacterId &&
                    openedToken == ProfileService.GetCurrentSessionToken();
                if (!current && root != null) Destroy(root.gameObject);
                return current;
            }
            void CloseWithDecline()
            {
                if (Busy || !IsInvitationCurrent()) return;
                Respond(invitation.requestId, false, response =>
                {
                    if (!IsInvitationCurrent()) return;
                    if (response?.success == true || response?.error == "introduction-request-expired" || response?.error == "introduction-request-unavailable") Destroy(root.gameObject);
                    else if (message != null) message.text = GameLocalization.Text("dlw.contact.failed");
                });
            }
            void Answer(bool accept, bool blockFor24h = false)
            {
                if (Busy || !IsInvitationCurrent()) return;
                Respond(invitation.requestId, accept, response =>
                {
                    if (!IsInvitationCurrent()) return;
                    if (response?.success == true || response?.error == "introduction-request-expired" || response?.error == "introduction-request-unavailable") Destroy(root.gameObject);
                    else if (message != null) message.text = GameLocalization.Text("dlw.contact.failed");
                }, blockFor24h);
            }
            void OpenInformation()
            {
                if (!IsInvitationCurrent()) return;
                RectTransform infoRoot = new GameObject("InvitationInformation", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                infoRoot.SetParent(root, false);
                DLWMarketUi.SetAnchors(infoRoot, Vector2.zero, Vector2.one);
                Image infoBlocker = infoRoot.GetComponent<Image>();
                infoBlocker.color = new Color(0f, 0f, 0f, .001f);
                infoBlocker.raycastTarget = true;
                DLWGameplayModalGuard.Attach(infoRoot.gameObject);
                RectTransform infoCard = new GameObject("InformationCard", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                infoCard.SetParent(infoRoot, false);
                infoCard.anchorMin = infoCard.anchorMax = infoCard.pivot = new Vector2(.5f, .5f);
                infoCard.sizeDelta = new Vector2(600f, 330f);
                infoCard.GetComponent<Image>().color = new Color(.012f, .03f, .045f, .985f);
                ContactSurface(infoCard.GetComponent<Image>(),true);
                TMP_Text infoTitle = DLWObjectWindowUi.Label(infoCard, "Title", GameLocalization.Text(friends ? "dlw.contact.friend_title" : "dlw.contact.title"), 28f, new Vector2(.09f,.79f), new Vector2(.82f,.94f));
                infoTitle.fontStyle = FontStyles.Bold;
                infoTitle.alignment = TextAlignmentOptions.MidlineLeft;
                Button back = DLWObjectWindowUi.Button(infoCard, "Back", string.Empty, () => {compact.gameObject.SetActive(true);Destroy(infoRoot.gameObject);}, Vector2.zero, Vector2.one);
                DLWCharacterSwitcherRuntime.CharacterActionIcon(back, "back", new Vector2(.86f,.78f), new Vector2(.96f,.94f), new Color(.56f,.79f,.84f));
                RectTransform bodyHost = new GameObject("InformationBody", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                bodyHost.SetParent(infoCard, false);
                DLWMarketUi.SetAnchors(bodyHost, new Vector2(.08f,.12f), new Vector2(.92f,.72f));
                bodyHost.GetComponent<Image>().color = new Color(.025f,.065f,.08f,.72f);
                TMP_Text body = DLWObjectWindowUi.ScrollText(bodyHost, "Description", 22f);
                body.text = details;
                body.alignment = TextAlignmentOptions.TopLeft;
                body.textWrappingMode = TextWrappingModes.Normal;
                if(fullscreen)
                {
                    compact.gameObject.SetActive(false);
                    infoBlocker.color=new Color(.125f,.153f,.161f,1);
                    DLWMarketUi.SetAnchors(infoCard,new Vector2(.04f,.06f),new Vector2(.96f,.96f));
                    var background=infoCard.GetComponent<Image>();background.overrideSprite=null;background.sprite=null;background.color=infoBlocker.color;
                    DLWMarketUi.SetAnchors(infoTitle.rectTransform,new Vector2(.02f,.84f),new Vector2(.80f,.98f));
                    infoTitle.fontSize=infoTitle.fontSizeMax=48;infoTitle.fontSizeMin=40;
                    DLWMarketUi.SetAnchors(bodyHost,new Vector2(.02f,.03f),new Vector2(.98f,.78f));
                    bodyHost.GetComponent<Image>().color=new Color(0,0,0,.02f);
                    DLWCharacterSelectionMenuSkin.ApplyFont(body);body.fontSize=body.fontSizeMax=36;body.enableAutoSizing=false;
                    DLWCharacterSelectionMenuSkin.ApplyFont(infoTitle);ContactSurface(back.image);
                }
                infoRoot.SetAsLastSibling();
            }

            TMP_Text title = DLWObjectWindowUi.Label(card, "Title", GameLocalization.Text(friends ? "dlw.contact.friend_title" : "dlw.contact.title"), 42f, new Vector2(.045f,.76f), new Vector2(.77f,.94f));
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.fontStyle = FontStyles.Bold;
            Button info = DLWObjectWindowUi.Button(card, "Information", string.Empty, OpenInformation, Vector2.zero, Vector2.one);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(info, "info", new Vector2(.80f,.75f), new Vector2(.88f,.94f), new Color(.56f,.79f,.84f));
            Button close = DLWObjectWindowUi.Button(card, "Close", string.Empty, CloseWithDecline, Vector2.zero, Vector2.one);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(close, "close", new Vector2(.90f,.75f), new Vector2(.98f,.94f), new Color(.94f,.73f,.35f));
            Image icon = DLWPhoneHudStyle.Icon(card, "users", new Color(1f,.78f,.3f), 92f, 0f, "InvitationIcon");
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.045f,.34f), new Vector2(.16f,.68f));
            message = DLWObjectWindowUi.Label(card, "Message", brief, 40f, new Vector2(.20f,.32f), new Vector2(.95f,.68f));
            message.alignment = TextAlignmentOptions.MidlineLeft;
            message.textWrappingMode = TextWrappingModes.Normal;
            message.fontStyle = FontStyles.Bold;
            message.fontSize = message.fontSizeMax = 40f;
            message.fontSizeMin = 32f;
            Button yes = DLWObjectWindowUi.Button(card, "Accept", GameLocalization.Text(friends ? "dlw.contact.add_friend" : "dlw.contact.meet"), () => Answer(true), new Vector2(.045f,.07f), new Vector2(.48f,.26f));
            Button no = DLWObjectWindowUi.Button(card, "Decline", GameLocalization.Text("dlw.contact.decline_day"),
                () => Answer(false, blockFor24h: true), new Vector2(.52f,.07f), new Vector2(.955f,.26f));
            foreach(var action in new[]{yes,no,info,close})ContactSurface(action.image);
            foreach(var label in card.GetComponentsInChildren<TMP_Text>(true)){DLWCharacterSelectionMenuSkin.ApplyFont(label);label.color=new Color(.89f,.85f,.78f);}
            foreach (Button button in new[] { yes, no })
            {
                TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
                text.fontSize = text.fontSizeMax = 36f;
                text.fontSizeMin = 29f;
            }
            return root;
        }

        private static void ContactSurface(Image image,bool panel=false)
        {
            if(image.gameObject.scene.name!="DLW_ShadowsQuarter"){DLWCharacterSelectionMenuSkin.ApplySurface(image,panel?"panel-shell":"row-shell",new Color(.02f,.04f,.06f,1));return;}
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;
            image.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/"+(panel?"panel":"button"));image.type=Image.Type.Sliced;image.color=Color.white;
            foreach(Shadow effect in image.GetComponents<Shadow>())effect.enabled=false;
        }

        private void Update()
        {
            if (!IsCurrent) { state=null; character=DLWOnlineCharacterRosterService.ActiveCharacterId; token=ProfileService.GetCurrentSessionToken(); nextPoll=0f; }
            if (polling || acting || Time.unscaledTime < nextPoll || !DLWOnlineWorldRuntime.CanUseServerWorld ||
                string.IsNullOrEmpty(character) || string.IsNullOrEmpty(token)) return;
            nextPoll=Time.unscaledTime+4f;
            StartCoroutine(Send("state", new Payload(), null));
        }

        private IEnumerator Send(string operation, Payload payload, Action<Response> completed)
        {
            bool read=operation=="state";
            if (!read && acting) { completed?.Invoke(new Response { error="busy" }); yield break; }
            if (read) polling=true; else acting=true;
            string requestCharacter=DLWOnlineCharacterRosterService.ActiveCharacterId;
            string requestToken=ProfileService.GetCurrentSessionToken();
            payload.characterId=requestCharacter; payload.token=requestToken;
            bool get=read || operation=="profile";
            string path="/dynasty/world/acquaintances/"+operation;
            if (get) path+="?characterId="+UnityWebRequest.EscapeURL(requestCharacter ?? "")+
                "&targetPublicPlayerId="+UnityWebRequest.EscapeURL(payload.targetPublicPlayerId ?? "")+
                "&targetCharacterId="+UnityWebRequest.EscapeURL(payload.targetCharacterId ?? "");
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,path),get?"GET":"POST");
            request.downloadHandler=new DownloadHandlerBuffer();
            if (!get) { request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload))); request.SetRequestHeader("Content-Type","application/json"); }
            ProfileService.ApplySessionAuthorization(request,requestToken);
            BackendEndpoints.ApplyClientVersionHeaders(request);
            request.timeout=8;
            yield return request.SendWebRequest();
            if (read) polling=false; else acting=false;
            if (requestCharacter!=DLWOnlineCharacterRosterService.ActiveCharacterId || requestToken!=ProfileService.GetCurrentSessionToken()) yield break;
            Response response=null;
            try { response=JsonUtility.FromJson<Response>(request.downloadHandler.text); } catch (ArgumentException) { }
            if (response?.success==true && response.contacts!=null) { state=response; character=requestCharacter; token=requestToken; }
            if (!read) nextPoll=0f;
            completed?.Invoke(response ?? new Response { error="network" });
        }
        private void OnDestroy() { if(instance==this) instance=null; }
    }

    // Keeps the two external 60px controls inside a small landscape safe area without
    // letting them overlap the masked consent card on normal reference resolutions.
    internal sealed class DLWCompactInvitationFit : MonoBehaviour
    {
        private RectTransform rect;
        private void Awake() => rect = transform as RectTransform;
        private void LateUpdate()
        {
            if (rect == null || rect.parent is not RectTransform parent) return;
            float usableWidth = Mathf.Max(48f, parent.rect.width - 32f);
            float usableHeight = Mathf.Max(48f, parent.rect.height - 32f);
            float scale = Mathf.Min(1f, usableWidth / Mathf.Max(1f,rect.sizeDelta.x), usableHeight / Mathf.Max(1f,rect.sizeDelta.y));
            rect.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
