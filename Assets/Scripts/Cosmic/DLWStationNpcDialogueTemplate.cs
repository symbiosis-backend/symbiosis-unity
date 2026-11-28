using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWStationNpcDialogueScope : MonoBehaviour { }
    /// <summary>Presentation-only skin for station NPC dialogue controls.</summary>
    internal static class DLWStationNpcDialogueTemplate
    {
        private const string ResourceRoot = "DynastyLegacy/UI/StationDialogueV01/";
        private static readonly Color CopperInk = new Color(1f, .86f, .67f, 1f);
        internal static bool Supports(Transform target) => target != null && target.gameObject.scene.name == "DLW_ShadowsQuarter";

        internal static void Apply(RectTransform root, Image speakerCard, Image conversationCard,
            RectTransform portraitArea, TMP_Text name, TMP_Text role, TMP_Text body, params Button[] choices)
        {
            if (!Supports(root)) return;
            if (root.GetComponent<DLWStationNpcDialogueScope>() == null) root.gameObject.AddComponent<DLWStationNpcDialogueScope>();
            Color accent = Accent(root);
            ApplySurface(speakerCard, "card", new Color(.025f, .05f, .075f, .96f));
            ApplySurface(conversationCard, "card", new Color(.025f, .05f, .075f, .96f));
            if (portraitArea != null)
            {
                DLWMarketUi.SetAnchors(portraitArea, new Vector2(.06f,.36f), new Vector2(.94f,.96f));
                // Decorate the existing square Avatar, never its rectangular layout area.
                foreach (AspectRatioFitter fit in portraitArea.GetComponentsInChildren<AspectRatioFitter>(true))
                {
                    if (fit.transform.Find("PictureWindow") is not RectTransform picture) continue;
                    DLWDialoguePortraitFrame.Decorate((RectTransform)fit.transform);
                    if (picture.GetComponent<RectMask2D>() == null) picture.gameObject.AddComponent<RectMask2D>();
                    if (picture.GetComponent<Image>() is Image image) image.preserveAspect = false;
                }
            }
            Layout(name, new Vector2(.04f,.22f), new Vector2(.96f,.33f), 44f, accent, FontStyles.Bold);
            Layout(role, new Vector2(.04f,.04f), new Vector2(.96f,.21f), 28f, Color.Lerp(accent, Color.white, .42f), FontStyles.Normal);
            if (body != null)
            {
                ScrollRect scroll = body.GetComponentInParent<ScrollRect>(true);
                if ((scroll != null ? scroll.transform : body.transform.parent) is RectTransform textParent)
                    DLWMarketUi.SetAnchors(textParent, new Vector2(.035f,.50f), new Vector2(.965f,.95f));
                body.color = new Color(.92f,.90f,.84f,1f); body.fontSize = Mathf.Max(body.fontSize, 32f); body.enableAutoSizing = false;
            }
            // Apply the old builders' skin first. Configure is deliberately last: it owns the
            // fullscreen geometry, and direct quest routes must not overwrite it afterwards.
            if (choices != null)
            {
                int count = 0; foreach (Button choice in choices) if (choice != null) count++;
                int index = 0;
                foreach (Button choice in choices)
                {
                    if (choice == null) continue;
                    ApplyChoice(choice);
                    float gap = .018f, height = (.415f - gap * (count - 1)) / Mathf.Max(1, count);
                    float top = .46f - index * (height + gap);
                    DLWMarketUi.SetAnchors(choice.image.rectTransform,
                        new Vector2(.045f, top - height), new Vector2(.955f, top));
                    index++;
                }
            }
            var standard=root.GetComponent<DLWSlumsDialogueStandard>();
            if(standard==null)standard=root.gameObject.AddComponent<DLWSlumsDialogueStandard>();
            standard.Configure(root,speakerCard,conversationCard,portraitArea,name,role,body,choices);
        }

        // Convenience scaffold for dialogue builders that provide content only. It is deliberately
        // restricted to the given root: unrelated station actions and callbacks stay outside it.
        internal static void Apply(RectTransform root, RectTransform portraitArea, TMP_Text name, TMP_Text role,
            TMP_Text body, params Button[] choices)
        {
            if (!Supports(root)) return;
            Image speakerCard = CreateCard(root, "StationNpcSpeakerCard", new Vector2(.015f,.02f), new Vector2(.30f,.96f));
            Image conversationCard = CreateCard(root, "StationNpcConversationCard", new Vector2(.32f,.02f), new Vector2(.985f,.96f));
            if (portraitArea != null) portraitArea.SetParent(speakerCard.transform, false);
            if (name != null) name.transform.SetParent(speakerCard.transform, false);
            if (role != null) role.transform.SetParent(speakerCard.transform, false);
            ScrollRect scroll = body == null ? null : body.GetComponentInParent<ScrollRect>(true);
            if (scroll != null) scroll.transform.SetParent(conversationCard.transform, false);
            else if (body != null) body.transform.SetParent(conversationCard.transform, false);
            if (choices != null) foreach (Button choice in choices) if (choice != null) choice.transform.SetParent(conversationCard.transform, false);
            Apply(root, speakerCard, conversationCard, portraitArea, name, role, body, choices);
        }

        // Does not change callbacks, targetGraphic, parentage, marker names, or quest configuration.
        internal static void ApplyChoice(Button button, string marker = null)
        {
            if (button == null || !Supports(button.transform) || button.GetComponentInParent<DLWStationNpcDialogueScope>(true) == null) return;
            ApplySurface(button.image, "button", Color.white);
            TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
            if (label != null) {
                label.color = new Color(.92f,.90f,.84f); label.fontStyle = FontStyles.Normal;
                label.enableAutoSizing = false; label.fontSize = 48f; label.fontSizeMax = 48f;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                DLWMarketUi.SetAnchors(label.rectTransform,Vector2.zero,Vector2.one);
                label.margin=new Vector4(24,8,124,8);label.textWrappingMode=TextWrappingModes.Normal;
            }
            if (!button.TryGetComponent<DLWStationNpcDialogueChoicePulse>(out var pulse)) pulse = button.gameObject.AddComponent<DLWStationNpcDialogueChoicePulse>();
            if (marker != null) pulse.ExplicitQuest = marker == "!" || marker == "active-quest";
            if (button.transform.Find("AnswerMarker") is RectTransform badge)
            {
                badge.anchorMin=badge.anchorMax=badge.pivot=new Vector2(1f,.5f);
                badge.anchoredPosition=new Vector2(-62f,0f);badge.sizeDelta=new Vector2(86f,86f);
                if (badge.GetComponent<TMP_Text>() is TMP_Text glyph)
                {
                    glyph.enableAutoSizing=false;glyph.fontSize=72f;
                    glyph.fontSizeMin=72f;glyph.fontSizeMax=72f;
                    glyph.alignment=TextAlignmentOptions.Center;glyph.raycastTarget=false;
                }
                if(badge.Find("ExclamationIcon") is RectTransform icon)icon.sizeDelta=new Vector2(78f,78f);
                button.image.rectTransform.offsetMax = Vector2.zero;
            }
        }

        // Styles existing header controls only; listeners, placement and hierarchy stay untouched.
        internal static void ApplyHeader(RectTransform frame)
        {
            if (!Supports(frame)) return;
            if (frame.GetComponent<Image>() is Image shell) ApplySurface(shell, "shell", Color.white);
            frame.Find("StationBackdrop")?.gameObject.SetActive(false);
            string[] actions = { "Back", "Minimize", "Close" };
            // Every header button owns its frame; never create a separate backing
            // plaque that can outlive or cover the actual station controls.
            frame.Find("DialogueHeaderRail")?.gameObject.SetActive(false);
            for (int i=0;i<actions.Length;i++)
            {
                Transform bounds=frame.Find(actions[i]+"Bounds");
                Button button=bounds == null ? null : bounds.GetComponentInChildren<Button>(true);
                if (button == null) continue;
                DLWMarketUi.SetAnchors((RectTransform)bounds,new Vector2(.765f+i*.0717f,.885f),new Vector2(.8367f+i*.0717f,.975f));
                if (button.TryGetComponent<AspectRatioFitter>(out var fit)) fit.enabled=false;
                DLWMarketUi.SetAnchors(button.image.rectTransform,Vector2.zero,Vector2.one);
                ApplySurface(button.image,"header_cell",Color.white);
                if(button.transform.Find("ActionIcon") is RectTransform glyph) {
                    glyph.sizeDelta=new Vector2(46f,46f);
                    if(glyph.GetComponent<Image>() is Image icon) icon.color=Accent(frame);
                }
                bounds.SetAsLastSibling();
            }
            if(frame.Find("Title") is RectTransform title) {
                DLWMarketUi.SetAnchors(title,new Vector2(.045f,.89f),new Vector2(.73f,.975f));
                if(title.GetComponent<TMP_Text>() is TMP_Text label) label.alignment=TextAlignmentOptions.MidlineLeft;
                title.SetAsLastSibling();
            }
        }

        private static void Layout(TMP_Text label, Vector2 min, Vector2 max, float size, Color color, FontStyles style)
        {
            if (label == null) return;
            DLWMarketUi.SetAnchors(label.rectTransform, min, max); label.color = color; label.fontStyle = style;
            label.fontSizeMax = Mathf.Max(label.fontSizeMax, size); label.fontSize = Mathf.Max(label.fontSize, size);
        }

        private static void ApplySurface(Image image, string resource, Color fallback)
        {
            if (image == null) return;
            bool copper = Supports(image.transform);
            Transform legacy = image.transform.Find("GlassSurface");
            if (!copper)
            {
                // Reuse the project's blue/spy/thieves skins instead of tinting copper art.
                if (resource == "card") DLWPhoneHudStyle.GlassPanel(image, 26f);
                else DLWPhoneHudStyle.ApplyGlass(image);
                return;
            }
            if (legacy != null) legacy.gameObject.SetActive(false);
            foreach (Shadow effect in image.GetComponents<Shadow>()) effect.enabled=false;
            string skinPath=resource=="button" || resource=="header_cell"
                ? "DynastyLegacy/UI/SlumsQuestJournalV01/button"
                : "DynastyLegacy/UI/SlumsQuestJournalV01/panel";
            Sprite skin = global::DownloadedResources.Load<Sprite>(skinPath);
            image.sprite = skin; image.overrideSprite = null; image.type = Image.Type.Sliced; image.preserveAspect = false;
            image.color = skin == null ? fallback : Color.white; image.pixelsPerUnitMultiplier = 1f;
        }

        private static Color Accent(Transform target)
        {
            if (DLWPhoneHudStyle.IsThievesGuildWindow(target)) return DLWPhoneHudStyle.ThievesGuildAccent;
            if (DLWPhoneHudStyle.IsSpyGuildWindow(target)) return new Color(.84f,.78f,.91f);
            if (Supports(target)) return CopperInk;
            return new Color(.48f,.85f,.97f);
        }

        private static Image CreateCard(RectTransform parent, string name, Vector2 min, Vector2 max)
        {
            if (parent.Find(name)?.GetComponent<Image>() is Image existing) return existing;
            Image image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            DLWMarketUi.SetAnchors(image.rectTransform, min, max);
            image.raycastTarget = false;
            return image;
        }

        private sealed class DLWStationNpcDialogueChoicePulse : MonoBehaviour
        {
            [SerializeField] internal bool ExplicitQuest;
            private static readonly string[] QuestMarkerNames = { "ActiveQuestRight", "AvailableQuestRight", "ActiveQuestLeft", "AvailableQuestLeft" };
            [SerializeField] private Image contour;
            private void Awake()
            {
                Image image = GetComponent<Button>()?.image; if (image == null) return;
                contour = new GameObject("StationDialogueQuestContour", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                contour.transform.SetParent(image.transform, false); contour.transform.SetAsLastSibling();
                contour.rectTransform.anchorMin = Vector2.zero; contour.rectTransform.anchorMax = Vector2.one;
                contour.rectTransform.offsetMin = new Vector2(-3f,-3f); contour.rectTransform.offsetMax = new Vector2(3f,3f);
                contour.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SlumsDialogueEdgeTabsV01/quest-contour-v03"); contour.type = Image.Type.Sliced; contour.pixelsPerUnitMultiplier=1f; contour.raycastTarget = false; contour.gameObject.SetActive(false);
            }
            private void Update()
            {
                if (contour == null) return;
                bool visible = ExplicitQuest;
                foreach (string name in QuestMarkerNames)
                {
                    Transform marker = transform.Find(name); if (marker == null) continue;
                    bool active = marker.gameObject.activeInHierarchy; marker.localScale = active ? Vector3.one * 1.16f : Vector3.one; visible |= active;
                }
                contour.gameObject.SetActive(visible);
                if (visible) contour.color = new Color(1f,.79f,.36f, .60f + .20f * (1f + Mathf.Sin(Time.unscaledTime * 5f)));
            }
        }
    }
}
