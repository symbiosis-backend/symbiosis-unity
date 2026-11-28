using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Visual layer only; existing home service cards retain their server callbacks.
    internal static class DLWRestRoomArt
    {
        internal static Image Build(RectTransform panel, UnityAction toggleChoices,
            string resource = "DynastyLegacy/dlw_lastlight_rest_interior_v117", string captionKey = "dlw.home.rest", UnityAction<int> chooseRest = null, string captionText = null)
        {
            var sprite = DLWHomeContentSprites.Load(resource);
            if (sprite == null) return null;
            var clip = new GameObject("RestRoomArt", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            clip.transform.SetParent(panel, false);
            DLWMarketUi.SetAnchors(clip.rectTransform, Vector2.zero, Vector2.one);
            clip.rectTransform.offsetMin = new Vector2(4f, 4f);
            clip.rectTransform.offsetMax = new Vector2(-4f, -4f);
            clip.color = Color.white;
            clip.raycastTarget = false;
            DLWPhoneHudStyle.Round(clip, 30f, Color.clear);
            if (clip.GetComponent<Outline>() is Outline outline) outline.enabled = false;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            DLWSlumsInteriorPresentation.Fullscreen(panel, clip.rectTransform);
            var art = new GameObject("Interior", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(clip.transform, false);
            DLWMarketUi.SetAnchors(art.rectTransform, Vector2.zero, Vector2.one);
            art.sprite = sprite;
            art.raycastTarget = false;
            var fit = art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = (float)sprite.texture.width / sprite.texture.height;
            var shade = new GameObject("RestChoicesShade", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            shade.transform.SetParent(clip.transform, false);
            DLWMarketUi.SetAnchors(shade.rectTransform, Vector2.zero, Vector2.one);
            shade.color = new Color(0f, 0f, 0f, .78f);
            shade.raycastTarget = false;
            shade.gameObject.SetActive(false);
            if (chooseRest != null)
            {
                var selection = new GameObject("SelectedBedOutline", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                selection.transform.SetParent(art.transform, false);
                DLWMarketUi.SetAnchors(selection.rectTransform, Vector2.zero, Vector2.one);
                selection.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_sleep_room_focus_v2");
                selection.raycastTarget = false;
                selection.gameObject.SetActive(false);
                var sofaSelection=new GameObject("SelectedSofaOutline",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                sofaSelection.transform.SetParent(art.transform,false);
                DLWMarketUi.SetAnchors(sofaSelection.rectTransform,Vector2.zero,Vector2.one);
                sofaSelection.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_rest_sofa_focus_v1");
                sofaSelection.raycastTarget=false;sofaSelection.gameObject.SetActive(false);
                var booksSelection=new GameObject("SelectedBooksOutline",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                booksSelection.transform.SetParent(art.transform,false);
                DLWMarketUi.SetAnchors(booksSelection.rectTransform,Vector2.zero,Vector2.one);
                booksSelection.sprite=global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_rest_books_focus_v1");
                booksSelection.raycastTarget=false;booksSelection.gameObject.SetActive(false);
                float pulseStarted=Time.unscaledTime;
                void AddInteraction(string name, Vector2 spot, Vector2 min, Vector2 max, string caption, int choice)
                {
                    var root = new GameObject(name + "Bubbles", typeof(RectTransform)).GetComponent<RectTransform>();
                    root.SetParent(art.transform, false);
                    DLWMarketUi.SetAnchors(root, Vector2.zero, Vector2.one);
                    root.gameObject.SetActive(false);
                    var sequence = root.gameObject.AddComponent<DLWInteractionBubbleSequence>();
                    if (name == "Bed") sequence.SelectionHighlight = selection.gameObject;
                    else if(name == "Sofa")sequence.SelectionHighlight=sofaSelection.gameObject;
                    else if(name == "Books")sequence.SelectionHighlight=booksSelection.gameObject;
                    for (int i = 0; i < 2; i++)
                    {
                        var dot = new GameObject("Dot" + i, typeof(RectTransform), typeof(Image), typeof(CanvasGroup)).GetComponent<Image>();
                        dot.transform.SetParent(root, false);
                        float direction = name == "Books" ? 1f : -1f;
                        Vector2 pos = spot + new Vector2(direction * .018f * (i + 1), .035f * (i + 1));
                        dot.rectTransform.anchorMin = dot.rectTransform.anchorMax = pos;
                        dot.rectTransform.anchoredPosition = Vector2.zero;
                        dot.rectTransform.sizeDelta = Vector2.one * (i == 0 ? 13f : 23f);
                        dot.color = new Color(.24f,.16f,.10f,.98f);
                        dot.raycastTarget = false;
                        DLWPhoneHudStyle.Round(dot, 20f, new Color(.76f,.54f,.30f));
                        sequence.Add(dot.rectTransform);
                    }
                    Vector2 center = spot + new Vector2(name == "Books" ? .105f : -.045f,.135f);
                    int gain = choice == 1 ? 60 : 20;
                    string actionTitle = "<color=#E8BD62><b>" + GameLocalization.Text(caption) + "</b></color>";
                    string bubbleText = GameLocalization.Format("dlw.home.activity.bubble", actionTitle,
                        choice == 1 ? 5 : 1, gain).Replace("+" + gain, "<color=#79E69B>+" + gain + "</color>");
                    RectTransform actions=root;
                    Vector2 buttonMin=center-new Vector2(.105f,.065f),buttonMax=center+new Vector2(.105f,.065f);
                    if(name=="Books")
                    {
                        actions=new GameObject("BookActions",typeof(RectTransform)).GetComponent<RectTransform>();
                        actions.SetParent(root,false);
                        DLWMarketUi.SetAnchors(actions,buttonMin,buttonMax+new Vector2(.23f,0f));
                        buttonMin=Vector2.zero;buttonMax=new Vector2(.48f,1f);
                        bubbleText=GameLocalization.Format("dlw.home.books.read_bubble",actionTitle);
                    }
                    var balloon = DLWObjectWindowUi.Button(actions, name + "Action", bubbleText, () =>
                    {
                        root.gameObject.SetActive(false);chooseRest(choice);
                    },buttonMin,buttonMax);
                    DLWPhoneHudStyle.StationButton(balloon);
                    DLWRadaMobileDialogue.StyleButton(balloon);
                    if (balloon.GetComponentInChildren<TMP_Text>() is TMP_Text bubbleLabel)
                    {
                        bubbleLabel.richText = true; bubbleLabel.fontSize = 36f; bubbleLabel.enableAutoSizing = false;
                        bubbleLabel.textWrappingMode = TextWrappingModes.Normal;
                        bubbleLabel.alignment=TextAlignmentOptions.MidlineLeft;
                        bubbleLabel.margin=new Vector4(24f,18f,24f,18f);
                        if(name!="Books")
                        {
                            float width=390f;
                            float height=Mathf.Max(144f,bubbleLabel.GetPreferredValues(bubbleText,width-48f,0f).y+40f);
                            var rect=balloon.image.rectTransform;
                            rect.anchorMin=rect.anchorMax=center;rect.pivot=new Vector2(.5f,.5f);
                            rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(width,height);
                        }
                    }
                    if(name=="Books")
                    {
                        var library=DLWObjectWindowUi.Button(actions,"MyBooks",GameLocalization.Text("dlw.home.books.title"),()=>
                        {root.gameObject.SetActive(false);chooseRest(4);},new Vector2(.52f,0f),Vector2.one);
                        DLWPhoneHudStyle.StationButton(library);
                        DLWRadaMobileDialogue.StyleButton(library);
                        actions.anchorMin=actions.anchorMax=new Vector2(.32f,center.y);
                        actions.pivot=new Vector2(.5f,.5f);actions.anchoredPosition=Vector2.zero;
                        actions.sizeDelta=new Vector2(800f,180f);
                        var libraryLabel=library.GetComponentInChildren<TMP_Text>(true);
                        libraryLabel.fontSize=36;libraryLabel.enableAutoSizing=false;
                        libraryLabel.alignment=TextAlignmentOptions.Center;
                        libraryLabel.margin=new Vector4(24,18,24,18);
                        sequence.Add(actions);
                    }
                    else sequence.Add(balloon.image.rectTransform);
                    var hit = DLWObjectWindowUi.Button(art.transform, name + "Hit", "", sequence.Toggle, min, max);
                    hit.image.color = Color.clear;
                    hit.transition = Selectable.Transition.None;
                    hit.transform.SetAsFirstSibling();
                    if(resource=="DynastyLegacy/dlw_lastlight_rest_interior_v117")
                    {
                        var outline=name=="Bed"?selection:name=="Sofa"?sofaSelection:booksSelection;
                        DLWHomeObjectContourPulse.Attach(outline,hit,pulseStarted);
                    }
                    var hand = DLWObjectWindowUi.Button(art.transform, name + "Interact", "", sequence.Toggle, Vector2.zero, Vector2.one);
                    hand.image.rectTransform.anchorMin = hand.image.rectTransform.anchorMax = spot;
                    hand.image.rectTransform.sizeDelta = new Vector2(72f,72f);
                    hand.image.rectTransform.anchoredPosition = Vector2.zero;
                    DLWPhoneHudStyle.Round(hand.image, 36f, new Color(.72f,.48f,.22f));
                    var icon = new GameObject("Hand", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    icon.transform.SetParent(hand.transform, false);
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.15f,.15f), new Vector2(.85f,.85f));
                    icon.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_tap_hand_copper_v1");
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    hand.gameObject.SetActive(false);
                }
                AddInteraction("Bed", new Vector2(.82f,.26f), new Vector2(.67f,.15f), new Vector2(.93f,.49f), "dlw.home.activity.sleep_action", 1);
                AddInteraction("Sofa", new Vector2(.45f,.31f), new Vector2(.31f,.25f), new Vector2(.59f,.48f), "dlw.home.rest", 0);
                AddInteraction("Books", new Vector2(.115f,.59f), new Vector2(.025f,.45f), new Vector2(.17f,.85f), "dlw.home.activity.read", 3);
                shade.raycastTarget = true;
                var dismiss = shade.gameObject.AddComponent<Button>();
                dismiss.targetGraphic = shade;
                dismiss.transition = Selectable.Transition.None;
                dismiss.onClick.AddListener(toggleChoices);
            }
            else
            {
                var button = DLWObjectWindowUi.Button(panel, "RestChoices", captionText ?? GameLocalization.Text(captionKey),
                    toggleChoices, new Vector2(.41f, .025f), new Vector2(.59f, .10f));
                DLWPhoneHudStyle.StationButton(button);
                DLWSlumsInteriorPresentation.Plaque(button);
            }
            if (panel.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)
            {
                var plate = new GameObject("RestTitlePlate", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                plate.transform.SetParent(panel, false);
                plate.rectTransform.anchorMin = plate.rectTransform.anchorMax = new Vector2(.5f, .9375f);
                plate.rectTransform.anchoredPosition = Vector2.zero;
                var size = heading.GetPreferredValues(heading.text);
                plate.rectTransform.sizeDelta = new Vector2(size.x + 40f, size.y + 16f);
                plate.raycastTarget = false;
                DLWPhoneHudStyle.GlassPanel(plate, 18f);
                heading.transform.SetAsLastSibling();
            }
            foreach (string name in new[] { "CloseBounds", "MinimizeBounds", "BackBounds" })
                panel.Find(name)?.SetAsLastSibling();
            return shade;
        }
    }
}
