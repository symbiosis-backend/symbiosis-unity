using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Presentation-only landscape skin for Sector 34 information windows.</summary>
    internal static class DLWSector34InformationStyle
    {
        private const string IconPath = "DynastyLegacy/UI/SlumsStationActionsV01/";
        private const string SidebarName = "Sector34InformationSidebar";
        private static readonly Color Graphite = new Color32(0x20, 0x28, 0x29, 0xff);
        private static readonly Color Row = new Color32(0x29, 0x31, 0x2e, 0xff);
        private static readonly Color Copper = new Color32(0xc4, 0x99, 0x69, 0xff);
        private static readonly Color Ink = new Color32(0xee, 0xe1, 0xcb, 0xff);
        private static readonly Color Dim = new Color32(0xc4, 0xb9, 0xa6, 0xff);
        private static readonly Color ActiveLabel = new Color32(0xe4, 0xbc, 0x88, 0xff);
        private static readonly Color ActiveSurface = new Color32(0x45, 0x48, 0x3a, 0xff);

        internal static void ApplyFrame(RectTransform panel, TMP_Text population, TMP_Text reputation)
        {
            if (panel == null) return;
            if (panel.GetComponent<DLWSector34InformationFullscreen>() == null)
                panel.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            Image root = panel.GetComponent<Image>();
            if (root != null)
            {
                ApplyPanel(root);
                root.raycastTarget = true;
            }
            panel.Find("GlassSurface")?.gameObject.SetActive(false);
            EnsureHeaderSurface(panel);

            if (panel.Find("Title") is RectTransform title)
            {
                DLWMarketUi.SetAnchors(title, new Vector2(.12f, .86f), new Vector2(.58f, .97f));
                if (title.GetComponent<TMP_Text>() is TMP_Text label)
                {
                    DLWCharacterSelectionMenuSkin.ApplyFont(label);
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.fontSize = label.fontSizeMax = 42f;
                    label.fontSizeMin = 32f;
                    label.color = Ink;
                }
            }
            PlaceBadge(population, .60f, .88f);
            PlaceBadge(reputation, .60f, .88f);
            if (population != null)
                DLWMarketUi.SetAnchors(population.rectTransform, new Vector2(.60f, .855f), new Vector2(.88f, .905f));
            if (reputation != null)
                DLWMarketUi.SetAnchors(reputation.rectTransform, new Vector2(.60f, .915f), new Vector2(.88f, .965f));
            TMP_Text number = panel.Find("SectorNumber")?.GetComponent<TMP_Text>();
            if (number == null)
                number = DLWObjectWindowUi.Label(panel, "SectorNumber", "34", 60f,
                    new Vector2(.035f, .86f), new Vector2(.105f, .97f));
            DLWCharacterSelectionMenuSkin.ApplyFont(number);
            number.alignment = TextAlignmentOptions.Center;
            number.color = Copper;

            if (panel.Find("CloseBounds") is RectTransform bounds)
            {
                DLWMarketUi.SetAnchors(bounds, new Vector2(.91f, .86f), new Vector2(.975f, .97f));
                Button close = bounds.GetComponentInChildren<Button>(true);
                if (close != null)
                {
                    if (close.TryGetComponent<AspectRatioFitter>(out var fit)) fit.enabled = false;
                    DLWMarketUi.SetAnchors(close.image.rectTransform, Vector2.zero, Vector2.one);
                    ApplyButton(close);
                    close.transform.Find("ActionIcon")?.gameObject.SetActive(false);
                    DLWSector34CloseGlyph glyph = close.transform.Find("CenteredCloseGlyph")?.GetComponent<DLWSector34CloseGlyph>();
                    if (glyph == null)
                    {
                        glyph = new GameObject("CenteredCloseGlyph", typeof(RectTransform), typeof(CanvasRenderer),
                            typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                        glyph.transform.SetParent(close.transform, false);
                    }
                    glyph.color = Ink;
                    glyph.raycastTarget = false;
                    glyph.rectTransform.anchorMin = glyph.rectTransform.anchorMax = new Vector2(.5f, .5f);
                    glyph.rectTransform.pivot = new Vector2(.5f, .5f);
                    glyph.rectTransform.anchoredPosition = Vector2.zero;
                    glyph.rectTransform.sizeDelta = new Vector2(44f, 44f);
                }
            }
            EnsureSidebar(panel);
        }

        internal static Button CreateTab(RectTransform panel, int index, string key, Action callback)
        {
            if (panel == null) return null;
            RectTransform sidebar = EnsureSidebar(panel);
            index = Mathf.Clamp(index, 0, 4);
            string name = "Sector34InfoTab_" + index;
            Button button = sidebar.Find(name)?.GetComponent<Button>();
            if (button == null)
                button = DLWObjectWindowUi.Button(sidebar, name, GameLocalization.Text(key),
                    () => callback?.Invoke(), Vector2.zero, Vector2.one);
            else if (PrimaryLabel(button) is TMP_Text existing)
                existing.text = GameLocalization.Text(key);
            float rowHeight = (1f - .04f * 4f) / 5f;
            float top = 1f - index * (rowHeight + .04f);
            DLWMarketUi.SetAnchors(button.image.rectTransform, new Vector2(.06f, top - rowHeight), new Vector2(.94f, top));
            StyleTab(button, IconFor(index));
            return button;
        }

        internal static void SetTab(Button button, bool selected)
        {
            if (button == null || button.image == null) return;
            ColorBlock colors = button.colors;
            colors.normalColor = selected ? ActiveSurface : Row;
            colors.selectedColor = colors.normalColor;
            colors.highlightedColor = selected ? new Color(.34f, .35f, .28f, 1f) : new Color(.20f, .24f, .22f, 1f);
            colors.pressedColor = new Color(.16f, .19f, .18f, 1f);
            button.colors = colors;
            button.image.color = Color.white;
            if (PrimaryLabel(button) is TMP_Text label) label.color = selected ? ActiveLabel : Ink;
            Transform stripe = button.transform.Find("Sector34TabActiveStripe");
            if (stripe != null) stripe.gameObject.SetActive(selected);
            if (button.transform.Find("Sector34TabIcon")?.GetComponent<Image>() is Image icon)
                icon.color = selected ? Copper : Dim;
        }

        // Styles direct row buttons only; it neither changes their actions nor moves quest badges.
        internal static void StyleRows(RectTransform list)
        {
            if (list == null) return;
            int rowCount = 0;
            for (int i = 0; i < list.childCount; i++)
            {
                Button button = list.GetChild(i).GetComponent<Button>();
                if (button == null) continue;
                ApplyButton(button);
                LayoutElement layout = button.GetComponent<LayoutElement>();
                if (layout == null) layout = button.gameObject.AddComponent<LayoutElement>();
                layout.minHeight = layout.preferredHeight = 196f;
                layout.flexibleHeight = 0f;
                RectTransform rect = button.image.rectTransform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(.5f, 1f);
                rect.sizeDelta = new Vector2(0f, 196f);

                if (PrimaryLabel(button) is TMP_Text label)
                {
                    DLWCharacterSelectionMenuSkin.ApplyFont(label);
                    label.fontSize = label.fontSizeMax = 40f;
                    label.fontSizeMin = 38f;
                    label.enableAutoSizing = true;
                    label.textWrappingMode = TextWrappingModes.Normal;
                    label.richText = true;
                    label.overflowMode = TextOverflowModes.Ellipsis;
                    label.margin = new Vector4(6f, 4f, 6f, 4f);
                    DLWMarketUi.SetAnchors(label.rectTransform, new Vector2(.105f, .06f),
                        new Vector2(button.name == "QuestRoute" ? .80f : .75f, .94f));
                    label.alignment = TextAlignmentOptions.MidlineLeft;
                    label.color = Ink;
                    label.raycastTarget = false;
                }

                Image icon = button.transform.Find("SectorRowIcon")?.GetComponent<Image>();
                if (icon == null)
                {
                    icon = new GameObject("SectorRowIcon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    icon.transform.SetParent(button.transform, false);
                    string fallback = button.name == "NeighbourRoute" ? "expand" :
                        button.name == "QuestRoute" ? "quest-available" : "enter";
                    icon.sprite = global::DownloadedResources.Load<Sprite>(IconPath + fallback);
                }
                icon.raycastTarget = false;
                icon.preserveAspect = true;
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.018f, .25f), new Vector2(.09f, .75f));

                if (button.name != "QuestRoute")
                {
                    Image action = button.transform.Find("RouteCaptionSurface")?.GetComponent<Image>();
                    if (action == null)
                    {
                        action = new GameObject("RouteCaptionSurface", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        action.transform.SetParent(button.transform, false);
                    }
                    ApplyRouteSurface(action);
                    DLWMarketUi.SetAnchors(action.rectTransform, new Vector2(.78f, .26f), new Vector2(.975f, .74f));
                    TMP_Text copy = action.transform.Find("RouteCaption")?.GetComponent<TMP_Text>();
                    if (copy == null)
                        copy = DLWObjectWindowUi.Label(action.transform, "RouteCaption", "", 36f,
                            new Vector2(.04f, .04f), new Vector2(.96f, .96f));
                    DLWCharacterSelectionMenuSkin.ApplyFont(copy);
                    copy.text = GameLocalization.Text("dlw.sector.route_short") + "  ›";
                    copy.alignment = TextAlignmentOptions.Center;
                    copy.enableAutoSizing = true;
                    copy.fontSizeMax = 36f;
                    copy.fontSizeMin = 30f;
                    copy.color = Ink;
                    copy.margin = Vector4.zero;
                    copy.raycastTarget = false;
                }
                rowCount++;
            }
            if (list.TryGetComponent<VerticalLayoutGroup>(out var group)) group.spacing = 10f;
            if (rowCount > 0)
                list.sizeDelta = new Vector2(list.sizeDelta.x, Mathf.Max(list.sizeDelta.y, rowCount * 206f - 10f));
        }

        private static RectTransform EnsureSidebar(RectTransform panel)
        {
            RectTransform sidebar = panel.Find(SidebarName) as RectTransform;
            Image image;
            if (sidebar == null)
            {
                image = new GameObject(SidebarName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(panel, false);
                sidebar = image.rectTransform;
            }
            else image = sidebar.GetComponent<Image>();
            DLWMarketUi.SetAnchors(sidebar, new Vector2(.02f, .08f), new Vector2(.205f, .80f));
            if (image != null)
            {
                ApplyFlatSurface(image, Row);
                image.raycastTarget = false;
                if (image.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            }
            return sidebar;
        }

        private static void PlaceBadge(TMP_Text badge, float left, float right)
        {
            if (badge == null) return;
            DLWCharacterSelectionMenuSkin.ApplyFont(badge);
            DLWMarketUi.SetAnchors(badge.rectTransform, new Vector2(left, .875f), new Vector2(right, .955f));
            badge.alignment = TextAlignmentOptions.Center;
            badge.fontSize = badge.fontSizeMax = 34f;
            badge.fontSizeMin = 28f;
            badge.color = Copper;
            badge.enableAutoSizing = true;
        }

        private static string IconFor(int index) => index switch
        {
            0 => "enter", 1 => "workshop", 2 => "expand", 3 => "quest-available", _ => "info"
        };

        private static void StyleTab(Button button, string iconName)
        {
            ApplyButton(button);
            if (PrimaryLabel(button) is TMP_Text label)
            {
                DLWCharacterSelectionMenuSkin.ApplyFont(label);
                label.fontSize = label.fontSizeMax = 42f;
                label.fontSizeMin = 32f;
                label.enableAutoSizing = true;
                label.textWrappingMode = TextWrappingModes.Normal;
                label.alignment = TextAlignmentOptions.MidlineLeft;
                label.margin = new Vector4(100f, 5f, 10f, 5f);
                label.color = Ink;
            }
            Image icon = button.transform.Find("Sector34TabIcon")?.GetComponent<Image>();
            if (icon == null)
            {
                icon = new GameObject("Sector34TabIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
                icon.transform.SetParent(button.transform, false);
            }
            icon.sprite = global::DownloadedResources.Load<Sprite>(IconPath + iconName);
            icon.color = Dim;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f, .19f), new Vector2(.28f, .81f));

            Image stripe = button.transform.Find("Sector34TabActiveStripe")?.GetComponent<Image>();
            if (stripe == null)
            {
                stripe = new GameObject("Sector34TabActiveStripe", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                stripe.transform.SetParent(button.transform, false);
            }
            stripe.color = Copper;
            stripe.raycastTarget = false;
            stripe.gameObject.SetActive(false);
            DLWMarketUi.SetAnchors(stripe.rectTransform, Vector2.zero, new Vector2(.025f, 1f));
        }

        private static void ApplyPanel(Image image)
        {
            if (image == null) return;
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            ApplyFlatSurface(image, Graphite);
            image.raycastTarget = false;
            Outline outline = image.GetComponent<Outline>();
            if (outline == null) outline = image.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = Copper;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;
        }

        private static void ApplyButton(Button button)
        {
            if (button == null || button.image == null) return;
            button.transform.Find("GlassSurface")?.gameObject.SetActive(false);
            ApplyFlatSurface(button.image, Row);
            // Selectable applies the palette through CanvasRenderer tint; avoid squaring it.
            button.image.color = Color.white;
            button.image.raycastTarget = true;
            button.transition = Selectable.Transition.ColorTint;
            if (button.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
            ColorBlock colors = button.colors;
            colors.normalColor = Row;
            colors.highlightedColor = new Color(.20f, .24f, .22f, 1f);
            colors.pressedColor = new Color(.16f, .19f, .18f, 1f);
            colors.selectedColor = Row;
            colors.disabledColor = new Color(.16f, .18f, .17f, .78f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        private static void ApplyFlatSurface(Image image, Color color)
        {
            image.overrideSprite = null;
            image.sprite = null;
            image.type = Image.Type.Simple;
            image.pixelsPerUnitMultiplier = 1f;
            image.color = color;
        }

        private static void ApplyRouteSurface(Image image)
        {
            ApplyFlatSurface(image, ActiveSurface);
            image.raycastTarget = false;
            Outline outline = image.GetComponent<Outline>();
            if (outline == null) outline = image.gameObject.AddComponent<Outline>();
            outline.enabled = true;
            outline.effectColor = Copper;
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = true;
        }

        private static TMP_Text PrimaryLabel(Button button)
        {
            if (button == null) return null;
            if (button.transform.Find("Label")?.GetComponent<TMP_Text>() is TMP_Text direct) return direct;
            foreach (TMP_Text candidate in button.GetComponentsInChildren<TMP_Text>(true))
                if (candidate.transform.parent == button.transform) return candidate;
            return button.GetComponentInChildren<TMP_Text>(true);
        }

        private static void EnsureHeaderSurface(RectTransform panel)
        {
            Image header = panel.Find("Sector34HeaderSurface")?.GetComponent<Image>();
            if (header == null)
            {
                header = new GameObject("Sector34HeaderSurface", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                header.transform.SetParent(panel, false);
            }
            ApplyFlatSurface(header, Row);
            header.raycastTarget = false;
            DLWMarketUi.SetAnchors(header.rectTransform, new Vector2(.015f, .84f), new Vector2(.985f, .985f));
            header.transform.SetAsFirstSibling();
        }
    }

    internal sealed class DLWSector34InformationFullscreen : MonoBehaviour
    {
        private readonly Vector3[] corners = new Vector3[4];
        private void OnEnable() => Fit();
        private void LateUpdate() => Fit();
        private void Fit()
        {
            if (transform is not RectTransform frame || frame.parent is not RectTransform parent) return;
            Canvas canvas = frame.GetComponentInParent<Canvas>();
            if (canvas == null || canvas.rootCanvas.transform is not RectTransform viewport) return;
            viewport.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            frame.anchorMin = frame.anchorMax = Vector2.zero;
            frame.offsetMin = min - parent.rect.min;
            frame.offsetMax = max - parent.rect.min;
        }
    }

    internal sealed class DLWSector34CloseGlyph : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 c = r.center;
            float h = Mathf.Min(r.width, r.height) * .34f;
            Line(vh, c + new Vector2(-h, -h), c + new Vector2(h, h));
            Line(vh, c + new Vector2(-h, h), c + new Vector2(h, -h));
        }
        private void Line(VertexHelper vh, Vector2 a, Vector2 b)
        {
            Vector2 n = new Vector2(-(b - a).y, (b - a).x).normalized * 2f;
            int start = vh.currentVertCount;
            foreach (Vector2 p in new[] { a - n, a + n, b + n, b - n }) vh.AddVert(p, color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
