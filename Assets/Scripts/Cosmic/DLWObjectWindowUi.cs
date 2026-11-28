using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSlumsCopperWindowStyle : MonoBehaviour { }
    internal sealed class DLWSpyGuildWindowStyle : MonoBehaviour { }
    internal sealed class DLWThievesGuildWindowStyle : MonoBehaviour { }

    // Shared visual contract for object windows. Entry, exit and jobs remain with the caller.
    internal static class DLWObjectWindowUi
    {
        internal static RectTransform Frame(RectTransform parent, string name, string caption,
            UnityAction close, UnityAction minimize = null, bool copper = false, bool spyGuild = false,
            bool thievesGuild = false)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            DLWMarketUi.Stretch(image.rectTransform, new Vector2(24, 20), new Vector2(-24, -20));
            image.color = new Color(.012f, .03f, .045f, .985f);
            if (spyGuild) image.gameObject.AddComponent<DLWSpyGuildWindowStyle>();
            else if (thievesGuild) image.gameObject.AddComponent<DLWThievesGuildWindowStyle>();
            else if (copper) image.gameObject.AddComponent<DLWSlumsCopperWindowStyle>();
            DLWPhoneHudStyle.GlassPanel(image, 34f);
            DLWGameplayModalGuard.Attach(image.gameObject);
            Label(image.transform, "Title", caption, 30, new Vector2(.035f,.89f), new Vector2(.79f,.975f));
            Button menuClose = null;
            if (close != null)
            {
                var exit = Button(image.transform, "Close", "", close, Vector2.zero, Vector2.one);
                menuClose = exit;
                DLWCharacterSwitcherRuntime.CharacterActionIcon(exit, "close", new Vector2(.90f,.895f),
                    new Vector2(.965f,.98f), new Color(.94f,.73f,.35f));
                PositionHeaderAction(exit, 20f);
                ApplyStationHeaderStyle(exit);
            }
            if (minimize != null)
            {
                var hide = Button(image.transform, "Minimize", "", minimize, Vector2.zero, Vector2.one);
                DLWCharacterSwitcherRuntime.CharacterActionIcon(hide, "minimize", new Vector2(.815f,.895f),
                    new Vector2(.88f,.98f), new Color(.3f,.85f,1f));
                PositionHeaderAction(hide, close == null ? 20f : 112f);
                ApplyStationHeaderStyle(hide);
            }
            DLWMenuScreenHeaderRoutes.AttachKnownFrame(image.rectTransform,
                image.transform.Find("Title")?.GetComponent<TMP_Text>(),menuClose);
            return image.rectTransform;
        }

        internal static void PositionHeaderAction(Button button, float rightInset, float parentScale = 1f)
        {
            if (button.transform.parent is not RectTransform bounds) return;
            bounds.anchorMin = bounds.anchorMax = bounds.pivot = Vector2.one;
            bounds.sizeDelta = new Vector2(76f, 76f) / parentScale;
            bounds.anchoredPosition = new Vector2(-rightInset, -20f) / parentScale;
            if (button.transform.Find("ActionIcon") is RectTransform glyph)
                glyph.sizeDelta = new Vector2(42f, 42f) / parentScale;
        }

        internal static TMP_Text Label(Transform parent, string name, string value, float size, Vector2 min, Vector2 max)
        {
            var text = DLWIceStationWindow.Text(parent, name, value, size, min, max);
            text.enableAutoSizing = true;
            text.fontSizeMin = Mathf.Min(18, size);
            text.fontSizeMax = size;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        internal static void CenterStationTitle(RectTransform panel)
        {
            var heading = panel.Find("Title")?.GetComponent<TMP_Text>();
            if (heading == null) return;
            DLWMarketUi.SetAnchors(heading.rectTransform, new Vector2(.12f,.89f), new Vector2(.88f,.985f));
            heading.alignment = TextAlignmentOptions.Center;
            heading.fontStyle = FontStyles.Bold;
            heading.fontSizeMin = 28f;
            heading.fontSizeMax = 48f;
            heading.textWrappingMode = TextWrappingModes.NoWrap;
        }

        internal static void AddStationHeaderAction(RectTransform panel, string name, string icon, float inset, UnityAction action)
        {
            var button = Button(panel, name, "", action, Vector2.zero, Vector2.one);
            DLWCharacterSwitcherRuntime.CharacterActionIcon(button, icon, Vector2.zero, Vector2.one,
                new Color(.45f,.86f,.96f));
            PositionHeaderAction(button, inset);
            ApplyStationHeaderStyle(button);
            ((RectTransform)button.transform.parent).sizeDelta = new Vector2(88f,88f);
        }

        internal static void EnlargeStationClose(RectTransform panel)
        {
            if (panel.Find("CloseBounds") is not RectTransform bounds) return;
            bounds.sizeDelta = new Vector2(88f,88f);
            if (bounds.Find("Close")?.GetComponent<Button>() is Button close)
                ApplyStationHeaderStyle(close);
        }

        internal static void ApplyStationHeaderStyle(Button button)
        {
            bool spyGuild = DLWPhoneHudStyle.IsSpyGuildWindow(button.transform);
            bool thievesGuild = DLWPhoneHudStyle.IsThievesGuildWindow(button.transform);
            if (!spyGuild && !thievesGuild && !DLWPhoneHudStyle.IsCopperStationWindow(button.transform)) return;
            DLWPhoneHudStyle.ApplyGlass(button.image);
            DLWStationClickSound.Bind(button);
            if (button.transform.Find("ActionIcon")?.GetComponent<Image>() is Image icon)
                icon.color = thievesGuild ? DLWPhoneHudStyle.ThievesGuildAccent :
                    spyGuild ? new Color(.84f,.78f,.91f) : new Color(1f,.76f,.52f,1f);
            ColorBlock colors = button.colors;
            colors.pressedColor = spyGuild ? new Color(.66f,.62f,.77f) : new Color(.76f,.64f,.52f,1f);
            button.colors = colors;
        }

        internal static Button StationMenuCard(RectTransform parent, string name, string title, string description,
            string iconKey, UnityAction action, float bottom, float top)
        {
            var card = Button(parent, name, title, action, new Vector2(.075f,bottom), new Vector2(.925f,top));
            DLWPhoneHudStyle.StationButton(card);
            bool modernSlums = DLWStationNpcDialogueTemplate.Supports(card.transform);
            if (modernSlums) DLWRadaMobileDialogue.StyleButton(card);
            DLWStationClickSound.Bind(card);
            RectTransform surface = card.image.rectTransform;
            var caption = card.GetComponentInChildren<TMP_Text>();
            float titleBottom = string.IsNullOrEmpty(description) ? .14f : .48f;
            DLWMarketUi.SetAnchors(caption.rectTransform, new Vector2(.18f,titleBottom), new Vector2(.72f,.88f));
            caption.margin = Vector4.zero;
            caption.alignment = TextAlignmentOptions.MidlineLeft;
            caption.fontSizeMin = 25f;
            caption.fontSizeMax = 48f;
            if (modernSlums) { caption.fontSize = 48f; caption.enableAutoSizing = false; }
            caption.fontStyle = FontStyles.Bold;
            caption.raycastTarget = false;
            if (!string.IsNullOrEmpty(description))
            {
                var copy = Label(surface, "Description", description, 31f, new Vector2(.18f,.10f), new Vector2(.72f,.48f));
                copy.alignment = TextAlignmentOptions.MidlineLeft;
                copy.color = new Color(.71f,.82f,.89f);
                copy.textWrappingMode = TextWrappingModes.Normal;
                copy.raycastTarget = false;
                if (modernSlums) { copy.fontSize = 36f; copy.enableAutoSizing = false; copy.color = new Color(.86f,.82f,.71f); }
            }
            Color iconColor = DLWPhoneHudStyle.IsThievesGuildWindow(surface) ? DLWPhoneHudStyle.ThievesGuildAccent :
                DLWPhoneHudStyle.IsSpyGuildWindow(surface) ? new Color(.84f,.78f,.91f) :
                DLWPhoneHudStyle.IsCopperStationWindow(surface) ? new Color(.98f,.72f,.48f) : new Color(.48f,.85f,.97f);
            var icon = DLWPhoneHudStyle.Icon(surface, iconKey, iconColor, 88f, 0f);
            bool hasApprovedCopperArt = false;
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.045f,.20f), new Vector2(.14f,.80f));
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (iconKey == "shop-buy" || iconKey == "shop-sell")
            {
                string resource = iconKey == "shop-buy" ? "DynastyLegacy/UI/dlw_shop_buy_polished_v1" : "DynastyLegacy/UI/dlw_shop_sell_polished_v1";
                Sprite tradeArt = global::DownloadedResources.Load<Sprite>(resource);
                if (tradeArt != null)
                {
                    icon.sprite = tradeArt;
                    icon.color = Color.white;
                    hasApprovedCopperArt = true;
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
                }
            }
            if (iconKey == "tavern-staff" || iconKey == "tavern-visitors")
            {
                string resource = iconKey == "tavern-staff" ? "DynastyLegacy/UI/dlw_tavern_staff_polished_v1" : "DynastyLegacy/UI/dlw_tavern_visitors_polished_v1";
                Sprite portraitIcon = global::DownloadedResources.Load<Sprite>(resource);
                if (portraitIcon != null)
                {
                    icon.sprite = portraitIcon;
                    icon.color = Color.white;
                    hasApprovedCopperArt = true;
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
                }
            }
            if (iconKey == "work-available" || iconKey == "professions")
            {
                string professionResource = (DLWPhoneHudStyle.IsCopperStationWindow(surface) || DLWPhoneHudStyle.IsThievesGuildWindow(surface))
                    ? "DynastyLegacy/UI/dlw_tavern_menu_workprofessions_v1" : "DynastyLegacy/UI/dlw_professions_briefcase_v1";
                Sprite sectionIcon = global::DownloadedResources.Load<Sprite>(iconKey == "work-available" ?
                    "DynastyLegacy/UI/dlw_work_order_polished_v1" : professionResource);
                if (sectionIcon != null)
                {
                    icon.sprite = sectionIcon;
                    icon.color = Color.white;
                    hasApprovedCopperArt = true;
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
                }
            }
            if (DLWPhoneHudStyle.IsCopperStationWindow(surface))
            {
                string serviceArt = iconKey == "tavern-dining" ? "dining" : iconKey == "mood-happy" ? "leisure" :
                    iconKey == "game" ? "games" : iconKey == "warehouse" ? "warehouse" : iconKey == "kitchen" ? "kitchen" : null;
                Sprite serviceIcon = serviceArt == null ? null : global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_tavern_service_" + serviceArt + "_v1");
                if (serviceIcon != null)
                {
                    icon.sprite = serviceIcon;
                    icon.color = Color.white;
                    hasApprovedCopperArt = true;
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
                }
            }
            if (DLWPhoneHudStyle.IsCopperStationWindow(surface))
            {
                string copperResource = iconKey == "users" ? "DynastyLegacy/UI/dlw_tavern_menu_contact_v1" :
                    iconKey is "wrench" or "repair-station" or "sliders" or "ship" or "quest" or "book"
                    ? "DynastyLegacy/UI/dlw_slums_service_" + iconKey.Replace('-', '_') + "_v1" : null;
                Sprite copperIcon = copperResource == null ? null : global::DownloadedResources.Load<Sprite>(copperResource);
                if (copperIcon != null)
                {
                    icon.sprite = copperIcon;
                    icon.color = Color.white;
                    hasApprovedCopperArt = true;
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
                }
            }
            ApplyPolishedStationMenuIcon(surface, icon, iconKey, hasApprovedCopperArt);
            return card;
        }

        // The legacy portrait/trade/work assets above are individually approved art. Only apply the
        // shared station set when a card still carries its standard Phone HUD fallback icon.
        private static void ApplyPolishedStationMenuIcon(RectTransform surface, Image icon, string iconKey,
            bool hasApprovedCopperArt)
        {
            if (surface == null || icon == null || string.IsNullOrEmpty(iconKey)) return;
            bool copper = DLWPhoneHudStyle.IsCopperStationWindow(surface);
            bool spyGuild = DLWPhoneHudStyle.IsSpyGuildWindow(surface);
            bool thievesGuild = DLWPhoneHudStyle.IsThievesGuildWindow(surface);
            if (!copper && !spyGuild && !thievesGuild) return;

            string normalizedKey = iconKey.Replace('-', '_');
            if ((copper || thievesGuild) && hasApprovedCopperArt) return;

            // Quiet Drain keeps its own warm station skin. Its internal icons must
            // use warm complete artwork, rather than blue HUD fills with a gold tint.
            if (thievesGuild && iconKey == "rooms")
            {
                Sprite rooms = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/dlw_tavern_menu_rooms_v1");
                if (rooms != null)
                {
                    icon.sprite = rooms;
                    icon.color = Color.white;
                    DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
                    return;
                }
            }

            string resource = (copper || thievesGuild)
                ? "DynastyLegacy/UI/StationPolished/dlw_station_" + normalizedKey + "_v1"
                : "DynastyLegacy/UI/HudPolished/dlw_hud_" + normalizedKey + "_v1";
            Sprite polished = global::DownloadedResources.Load<Sprite>(resource);
            if (polished == null) return;

            icon.sprite = polished;
            // Guild assets carry their own gold/graphite treatment; tinting them would spoil their skins.
            icon.color = Color.white;
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.025f,.10f), new Vector2(.165f,.90f));
        }

        internal static void AddAirlockBenefits(RectTransform parent, Vector2 min, Vector2 max)
        {
            var strip = DLWMarketUi.CreateImage(parent, "AirlockBenefits", Color.white);
            DLWPhoneHudStyle.GlassPanel(strip, 20f);
            strip.raycastTarget = false;
            DLWMarketUi.SetAnchors(strip.rectTransform, min, max);
            var heading = Label(strip.transform, "BenefitsTitle", GameLocalization.Text("dlw.hangar.repair.benefits"),
                28f, new Vector2(.04f,.63f), new Vector2(.96f,.98f));
            heading.alignment = TextAlignmentOptions.Center;
            heading.color = new Color(1f,.78f,.34f);
            heading.fontStyle = FontStyles.Bold;

            AddBenefit("storage", "package", .025f);
            AddBenefit("hangar", "ship", .350f);
            AddBenefit("workshop", "wrench", .675f);

            void AddBenefit(string section, string iconKey, float left)
            {
                var tile = DLWMarketUi.CreateImage(strip.rectTransform, section, Color.white);
                DLWPhoneHudStyle.GlassPanel(tile, 16f);
                tile.raycastTarget = false;
                DLWMarketUi.SetAnchors(tile.rectTransform, new Vector2(left,.07f), new Vector2(left + .30f,.63f));
                var icon = DLWPhoneHudStyle.Icon(tile.rectTransform, iconKey, new Color(1f,.79f,.39f), 42f, 0f);
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.06f,.12f), new Vector2(.26f,.88f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var title = Label(tile.transform, "Benefit", GameLocalization.Text("dlw.home." + section),
                    28f, new Vector2(.30f,.10f), new Vector2(.96f,.90f));
                title.alignment = TextAlignmentOptions.MidlineLeft;
                title.textWrappingMode = TextWrappingModes.NoWrap;
                title.raycastTarget = false;
            }
        }

        internal static void StyleStationTabs(params Button[] tabs)
        {
            const float gap = .02f;
            float width = tabs.Length == 1 ? .30f : (.93f - gap * (tabs.Length - 1)) / tabs.Length;
            float left = tabs.Length == 1 ? .35f : .035f;
            foreach (var tab in tabs)
            {
                DLWMarketUi.SetAnchors(tab.image.rectTransform, new Vector2(left,.79f), new Vector2(left + width,.875f));
                DLWPhoneHudStyle.StationButton(tab);
                var label = tab.GetComponentInChildren<TMP_Text>(true);
                label.fontSizeMin = 22f;
                label.fontSizeMax = 38f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                left += width + gap;
            }
        }

        internal static Button Button(Transform parent, string name, string caption, UnityAction action,
            Vector2 min, Vector2 max)
        {
            var button = DLWIceStationWindow.Button(parent, name, caption, action);
            DLWMarketUi.SetAnchors((RectTransform)button.transform, min, max);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = 28;
            label.margin = new Vector4(12, 4, 12, 4);
            return button;
        }

        internal static TMP_Text ScrollText(RectTransform parent, string name, float size = 28)
        {
            var scroll = parent.gameObject.AddComponent<ScrollRect>();
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            viewport.SetParent(parent, false);
            DLWMarketUi.Stretch(viewport, new Vector2(16, 12), new Vector2(-16, -12));
            viewport.GetComponent<Image>().color = new Color(0,0,0,.001f);
            var text = DLWIceStationWindow.Text(viewport, name, "", size, Vector2.up, Vector2.one);
            text.overflowMode = TextOverflowModes.Overflow;
            text.rectTransform.pivot = Vector2.up;
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = viewport; scroll.content = text.rectTransform; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return text;
        }
    }
}
