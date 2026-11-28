using System.Collections.Generic;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWCollapsibleHudColumns
    {
        private const string SlumsMenuFolder = "DynastyLegacy/SlumsWorldMenuV22/";
        private static readonly string[] SlumsMenuKeys = {
            "reputation", "objects", "sector-info", "achievements", "navigation", "profile", "characters",
            "inventory", "professions", "contacts", "wallet", "quests", "lineage", "dynasty" };
        private readonly Dictionary<string, Sprite> slumsMenuCards = new Dictionary<string, Sprite>();
        private RectTransform slumsMenuRoot;
        private RectTransform slumsMenuPager;
        private Button slumsMenuPrevious, slumsMenuNext;
        private TMP_Text slumsMenuPage;
        private Material slumsMenuMaterial;
        private TMP_Text slumsMenuTitle, slumsMenuSector, slumsMenuWorld, slumsMenuPlayer;

        private bool TryRenderSlumsWorldMenu(Column column)
        {
            if (column != left || gameObject.scene.name != "DLW_ShadowsQuarter") return false;
            if (slumsMenuRoot == null && !CreateSlumsWorldMenu()) return false;
            var world = new List<Item>();
            var player = new List<Item>();
            foreach (Item item in items)
            {
                if (item.Rect == null || (item.Group != Group.World && item.Group != Group.Player)) continue;
                // Object interaction has its own entry flow; omit only this duplicate menu shortcut.
                if (item.Rect.name == "ObjectsNavigationButton") { item.Cell.SetParent(parking, false); continue; }
                item.WasActive = item.Rect.gameObject.activeSelf;
                if (!item.WasActive) { item.Cell.SetParent(parking, false); continue; }
                (item.Group == Group.World ? world : player).Add(item);
            }
            world.Sort(CompareSlumsMenuItems);
            player.Sort(CompareSlumsMenuItems);
            // The former three-column layout fitted every shortcut at once, leaving
            // cards too shallow for phone text. A paged 2×3 grid keeps the same
            // callbacks while giving each action a native-height card.
            var cards = new List<Item>(world.Count + player.Count);
            cards.AddRange(world); cards.AddRange(player);
            const int capacity = 6;
            int pages = Mathf.Max(1, Mathf.CeilToInt(cards.Count / (float)capacity));
            left.Page = (left.Page % pages + pages) % pages;
            for (int i = 0; i < cards.Count; i++)
            {
                Item item = cards[i];
                int slot = i - left.Page * capacity;
                bool visible = slot >= 0 && slot < capacity;
                Transform parent = visible ? left.Content : parking;
                if (item.Cell.parent != parent) item.Cell.SetParent(parent, false);
                if (visible) PlaceSlumsMenuItem(item, slot % 2, slot / 2, 154f);
            }
            LayoutSlumsMenuPager(pages);
            LayoutSlumsWorldMenuHeader();
            Transform chevron = left.Dock.transform.Find("PhoneHudChevron");
            if (chevron != null) chevron.localEulerAngles = new Vector3(0, 0, left.Expanded ? 180 : 0);
            HideLegacyIcons();
            left.Drawer.gameObject.SetActive(left.Expanded);
            if (left.Expanded && !DLWCharacterQuickSlotsRuntime.IsDraggingShortcut) left.Root.SetAsLastSibling();
            dismiss.gameObject.SetActive(left.Expanded || right.Expanded || activePanel != null);
            DLWCharacterQuickSlotsRuntime.SetMenuOverlay(left.Expanded || right.Expanded || activePanel != null);
            return true;
        }

        private bool CreateSlumsWorldMenu()
        {
            Sprite shell = global::DownloadedResources.Load<Sprite>(SlumsMenuFolder + "frame");
            Sprite close = global::DownloadedResources.Load<Sprite>(SlumsMenuFolder + "close");
            slumsMenuMaterial = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (!ValidSlumsMenuSprite(shell) || !ValidSlumsMenuSprite(close) || slumsMenuMaterial == null) return false;
            foreach (string key in SlumsMenuKeys)
            {
                Sprite sprite = global::DownloadedResources.Load<Sprite>(SlumsMenuFolder + "card_" + key);
                if (!ValidSlumsMenuSprite(sprite)) return false;
                slumsMenuCards[key] = sprite;
            }
            slumsMenuRoot = MakeRect(left.Drawer, "SlumsWorldPlayerVectorV22");
            Stretch(slumsMenuRoot); slumsMenuRoot.SetAsFirstSibling();
            // The vector frame has transparent cutouts. This opaque graphite backing
            // makes the menu a real fullscreen layer rather than a drawer over space.
            Image backing = new GameObject("OpaqueBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            backing.transform.SetParent(slumsMenuRoot, false); Stretch(backing.rectTransform);
            backing.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/panel");
            backing.type = Image.Type.Sliced; backing.color = Color.white; backing.raycastTarget = false;
            SlumsMenuGraphic(slumsMenuRoot, "Frame", shell);
            var closeGraphic = SlumsMenuGraphic(slumsMenuRoot, "CloseArtwork", close);
            left.Close.gameObject.AddComponent<DLWSlumsWorldMenuCloseTint>().Graphic = closeGraphic;
            slumsMenuTitle = SlumsMenuText(slumsMenuRoot, "MenuCaption");
            slumsMenuSector = SlumsMenuText(slumsMenuRoot, "SectorCaption");
            slumsMenuWorld = SlumsMenuText(slumsMenuRoot, "WorldCaption");
            slumsMenuPlayer = SlumsMenuText(slumsMenuRoot, "PlayerCaption");
            left.Title.gameObject.SetActive(false);
            left.FirstTab.gameObject.SetActive(false); left.SecondTab.gameObject.SetActive(false);
            left.Pager.gameObject.SetActive(false);
            Stretch(left.Content);
            // Fit against the root canvas, as other sector 34 fullscreen windows do.
            if (left.Drawer.GetComponent<DLWSector34InformationFullscreen>() == null)
                left.Drawer.gameObject.AddComponent<DLWSector34InformationFullscreen>();
            CreateSlumsMenuPager();
            ClearSlumsMenuImage(left.Drawer.GetComponent<Image>());
            foreach (Transform child in left.Close.transform) child.gameObject.SetActive(false);
            ClearSlumsMenuImage(left.Close.image);
            var legacyCloseImage = left.Close.GetComponent<DLWLegacyImageStyle>();
            if (legacyCloseImage != null) legacyCloseImage.enabled = false;
            left.Close.transition = Selectable.Transition.None;
            return true;
        }

        private static bool ValidSlumsMenuSprite(Sprite sprite)
            => sprite != null && sprite.vertices.Length > 0 && sprite.vertices.Length < 65000;

        private void LayoutSlumsWorldMenuHeader()
        {
            ClearSlumsMenuImage(left.Drawer.GetComponent<Image>());
            ClearSlumsMenuImage(left.Close.image);
            float scale = Mathf.Min(left.Drawer.rect.width / 1400f, left.Drawer.rect.height / 760f);
            SetSlumsMenuCaption(slumsMenuTitle, GameLocalization.Text("dlw.hud.world_player"), 250, 25, 900, 58, 44, scale, true);
            SetSlumsMenuCaption(slumsMenuSector, GameLocalization.Text("dlw.hud.sector_info") + " · 34", 78, 40, 250, 32, 22, scale);
            SetSlumsMenuCaption(slumsMenuWorld, GameLocalization.Text("dlw.slums.menu.fullscreen_subtitle"), 250, 88, 900, 31, 24, scale, true);
            SetSlumsMenuCaption(slumsMenuPlayer, string.Empty, 0, 0, 0, 0, 1, scale);
            // CharacterActionIcon reparents Close into CloseBounds. Layout that
            // container in drawer coordinates, then fill it with the hit image.
            RectTransform closeRect = left.Close.image.rectTransform;
            RectTransform closeBounds = closeRect.parent as RectTransform;
            AspectRatioFitter closeAspect = left.Close.GetComponent<AspectRatioFitter>();
            if (closeAspect != null) closeAspect.enabled = false;
            if (closeBounds != null && closeBounds != left.Drawer)
            {
                SlumsMenuRegion(closeBounds, 1250, 8, 112, 104);
                closeBounds.SetAsLastSibling();
                Stretch(closeRect);
            }
            else SlumsMenuRegion(closeRect, 1250, 8, 112, 104);
            closeRect.SetAsLastSibling();
            left.Close.image.raycastTarget = true;
            // The visual is a separate vector Graphic. A sprite-free Image uses
            // its entire rectangle and never samples an unreadable glass texture.
            left.Close.image.overrideSprite = null;
            left.Close.image.sprite = null;
            left.Close.image.type = Image.Type.Simple;
            slumsMenuRoot.SetAsFirstSibling();
            slumsMenuRoot.Find("CloseArtwork")?.gameObject.SetActive(true);
            slumsMenuSector.enabled = true;
            slumsMenuWorld.enabled = true;
            slumsMenuPlayer.enabled = true;
            DLWMenuScreenHeader.Attach(left.Drawer,slumsMenuTitle,left.Close);
        }

        private void PlaceSlumsMenuItem(Item item, int col, int row, float height)
        {
            if (item.Cell.parent != left.Content) item.Cell.SetParent(left.Content, false);
            SlumsMenuRegion(item.Cell, 75 + col * 625, 155 + row * (height + 14f), 610f, height);
            Button button = item.Rect.GetComponent<Button>();
            if (button == null) button = item.Rect.GetComponentInChildren<Button>(true);
            if (button == null) return;
            var visual = button.GetComponent<DLWSlumsWorldMenuLabel>();
            if (visual == null)
            {
                TMP_Text source = button.GetComponentInChildren<TMP_Text>(true);
                if (source == null) return;
                string key = SlumsMenuKey(item.Rect.name);
                var art = SlumsMenuGraphic(button.transform, "SlumsMenuCardV22", slumsMenuCards[key]);
                TMP_Text caption = SlumsMenuText(button.transform, "SlumsMenuCaption");
                TMP_Text subtitle = SlumsMenuText(button.transform, "SlumsMenuCharacterName");
                visual = button.gameObject.AddComponent<DLWSlumsWorldMenuLabel>();
                visual.Initialize(button, source, caption, subtitle, art, key == "characters");
            }
            visual.Refresh();
        }

        private void CreateSlumsMenuPager()
        {
            slumsMenuPager = MakeRect(slumsMenuRoot, "SlumsMenuPager");
            SlumsMenuRegion(slumsMenuPager, 510, 674, 380, 62);
            slumsMenuPrevious = MakeButton(slumsMenuPager, "Previous", "‹", Gold, () => { left.Page--; Render(left); });
            slumsMenuNext = MakeButton(slumsMenuPager, "Next", "›", Gold, () => { left.Page++; Render(left); });
            slumsMenuPage = SlumsMenuText(slumsMenuPager, "Page");
            Region(slumsMenuPrevious.image.rectTransform, new Vector2(0f, 0f), new Vector2(.24f, 1f));
            Region(slumsMenuNext.image.rectTransform, new Vector2(.76f, 0f), Vector2.one);
            Region(slumsMenuPage.rectTransform, new Vector2(.27f, 0f), new Vector2(.73f, 1f));
            slumsMenuPage.alignment = TextAlignmentOptions.Center;
            foreach (Button button in new[] { slumsMenuPrevious, slumsMenuNext })
            {
                Image image = button.image;
                image.transform.Find("GlassSurface")?.gameObject.SetActive(false);
                image.overrideSprite = null;
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
                image.type = Image.Type.Sliced; image.color = Color.white;
                if (image.GetComponent<Outline>() is Outline border) border.enabled = false;
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                label.fontSize = label.fontSizeMax = 42f; label.fontSizeMin = 32f;
                label.alignment = TextAlignmentOptions.Center; label.color = new Color(.82f, .66f, .43f);
            }
        }

        private void LayoutSlumsMenuPager(int pages)
        {
            if (slumsMenuPager == null) return;
            bool visible = pages > 1;
            slumsMenuPager.gameObject.SetActive(visible);
            if (!visible) return;
            slumsMenuPage.text = (left.Page + 1) + " / " + pages;
            slumsMenuPage.fontSizeMax = 26f; slumsMenuPage.fontSizeMin = 20f;
            slumsMenuPrevious.interactable = left.Page > 0;
            slumsMenuNext.interactable = left.Page < pages - 1;
        }

        private static int SlumsMenuOrder(Item item)
            => System.Array.IndexOf(SlumsMenuKeys, SlumsMenuKey(item.Rect.name));

        private static int CompareSlumsMenuItems(Item a, Item b)
        {
            int order = SlumsMenuOrder(a).CompareTo(SlumsMenuOrder(b));
            return order != 0 ? order : string.CompareOrdinal(a.Rect.name, b.Rect.name);
        }

        private static string SlumsMenuKey(string name)
        {
            if (name.Contains("Reputation")) return "reputation";
            if (name.Contains("LocationInfo")) return "sector-info";
            if (name.Contains("Expansion")) return "achievements";
            if (name.Contains("Map")) return "navigation";
            if (name.Contains("Professions")) return "professions";
            if (name.Contains("Contacts")) return "contacts";
            if (name.Contains("Inventory")) return "inventory";
            if (name.Contains("Profile")) return "profile";
            if (name.Contains("Character")) return "characters";
            if (name.Contains("Lineage")) return "lineage";
            if (name.Contains("Dynasty")) return "dynasty";
            if (name.Contains("Quest")) return "quests";
            if (name.Contains("Wallet")) return "wallet";
            return "objects";
        }

        private DLWVectorStationGraphic SlumsMenuGraphic(Transform parent, string name, Sprite sprite)
        {
            RectTransform rect = MakeRect(parent, name); Stretch(rect);
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite; graphic.material = slumsMenuMaterial;
            graphic.color = Color.white; graphic.raycastTarget = false;
            return graphic;
        }

        private static TMP_Text SlumsMenuText(Transform parent, string name)
        {
            var label = MakeRect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            LocalizedTextStyle.Apply(label);
            label.raycastTarget = false; label.margin = Vector4.zero;
            label.color = new Color(.89f, .85f, .78f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.enableAutoSizing = true;
            return label;
        }

        private static void SetSlumsMenuCaption(TMP_Text label, string text, float x, float y,
            float width, float height, float size, float scale, bool centered = false)
        {
            SlumsMenuRegion(label.rectTransform, x, y, width, height);
            label.text = text; label.alignment = centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            label.fontSizeMax = Mathf.Max(8f, size * scale); label.fontSizeMin = label.fontSizeMax * .7f;
        }

        internal static void ClearSlumsMenuImage(Image image)
        {
            if (image == null) return;
            image.color = Color.clear;
            foreach (Outline border in image.GetComponents<Outline>()) border.enabled = false;
            Transform glass = image.transform.Find("GlassSurface");
            if (glass != null) glass.gameObject.SetActive(false);
        }

        internal static void SlumsMenuRegion(RectTransform rect, float x, float y, float w, float h)
            => Region(rect, new Vector2(x / 1400f, 1f - (y + h) / 760f), new Vector2((x + w) / 1400f, 1f - y / 760f));
    }

    // Mirrors existing launcher text instead of replacing its cached references or events.
    // New labels bypass legacy prose layout; the original source remains available for refresh/localization.
    internal sealed class DLWSlumsWorldMenuLabel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button button;
        private TMP_Text source, caption, subtitle;
        private DLWVectorStationGraphic art;
        private bool character, pressed;
        private string previousText;
        private Vector2 previousSize;
        private TMP_FontAsset previousFont;
        private bool previousPressed, previousInteractable;
        private Transform legacyIcon;
        private TMP_Text[] legacyTexts;
        internal void Initialize(Button owner, TMP_Text original, TMP_Text title, TMP_Text name,
            DLWVectorStationGraphic graphic, bool isCharacter)
        {
            button = owner; source = original; caption = title; subtitle = name; art = graphic; character = isCharacter;
            legacyIcon = owner.transform.Find("PhoneHudIcon");
            legacyTexts = owner.GetComponentsInChildren<TMP_Text>(true);
        }
        private void LateUpdate() => Refresh();
        internal void Refresh()
        {
            if (source == null) return;
            foreach (TMP_Text old in legacyTexts)
                if (old != null && old != caption && old != subtitle && old.enabled) old.enabled = false;
            if (button.image != null && button.image.color != Color.clear)
                DLWCollapsibleHudColumns.ClearSlumsMenuImage(button.image);
            if (button.transition != Selectable.Transition.None) button.transition = Selectable.Transition.None;
            if (legacyIcon != null && legacyIcon.gameObject.activeSelf) legacyIcon.gameObject.SetActive(false);
            Vector2 size = ((RectTransform)button.transform).rect.size;
            string text = source.text ?? string.Empty;
            if (character)
            {
                int delimiter = text.LastIndexOf('·');
                string nickname = delimiter >= 0 ? text.Substring(delimiter + 1).Trim() : string.Empty;
                if (DLWOnlineCharacterRosterService.TryGetActive(out var current) && !string.IsNullOrWhiteSpace(current.nickname))
                    nickname = current.nickname;
                else if (string.IsNullOrWhiteSpace(nickname))
                    nickname = GameCharacterProfileStore.Current?.Nickname ?? string.Empty;
                text = GameLocalization.Text("dlw.hud.characters") + (string.IsNullOrWhiteSpace(nickname) ? "" : " · " + nickname);
            }
            float scale = size.y / 154f;
            float titleSize = Mathf.Max(7f, 34 * scale);
            float nameSize = Mathf.Max(7f, 23 * scale);
            bool typographyChanged = caption.enableAutoSizing || subtitle.enableAutoSizing ||
                !Mathf.Approximately(caption.fontSize, titleSize) || !Mathf.Approximately(subtitle.fontSize, nameSize) ||
                caption.font != LocalizedTextStyle.TmpFont || subtitle.font != LocalizedTextStyle.TmpFont;
            if (previousText == text && previousSize == size && previousFont == source.font &&
                previousPressed == pressed && previousInteractable == button.interactable && !typographyChanged) return;
            previousText = text; previousSize = size; previousFont = source.font;
            previousPressed = pressed; previousInteractable = button.interactable;
            LocalizedTextStyle.Apply(caption);
            LocalizedTextStyle.Apply(subtitle);
            int split = character ? text.LastIndexOf('·') : -1;
            caption.text = split >= 0 ? text.Substring(0, split).Trim() : text;
            subtitle.text = split >= 0 ? text.Substring(split + 1).Trim() : string.Empty;
            if (character && split < 0 && DLWOnlineCharacterRosterService.TryGetActive(out var active))
                subtitle.text = active.nickname;
            caption.alignment = subtitle.alignment = TextAlignmentOptions.MidlineLeft;
            Layout(caption, 116, character ? 39 : 45, 425, character ? 40 : 64, titleSize);
            Layout(subtitle, 116, 81, 425, 34, 23 * scale);
            subtitle.gameObject.SetActive(character && subtitle.text.Length > 0);
            art.color = !button.interactable ? new Color(.65f, .65f, .65f) : pressed ? new Color(.83f, .86f, .82f) : Color.white;
        }
        private static void Layout(TMP_Text text, float x, float y, float w, float h, float size)
        {
            text.rectTransform.anchorMin = new Vector2(x / 602f, 1f - (y + h) / 154f);
            text.rectTransform.anchorMax = new Vector2((x + w) / 602f, 1f - y / 154f);
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            text.enableAutoSizing = false;
            text.fontStyle = FontStyles.Normal;
            text.fontSize = Mathf.Max(7f, size);
            text.fontSizeMin = text.fontSizeMax = text.fontSize;
        }
        public void OnPointerDown(PointerEventData e) { pressed = true; Refresh(); }
        public void OnPointerUp(PointerEventData e) { pressed = false; Refresh(); }
        public void OnPointerExit(PointerEventData e) { pressed = false; Refresh(); }
        private void OnDisable() { pressed = false; }
    }

    internal sealed class DLWSlumsWorldMenuCloseTint : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        internal DLWVectorStationGraphic Graphic;
        private void Tint(bool pressed) { if (Graphic != null) Graphic.color = pressed ? new Color(.83f, .86f, .82f) : Color.white; }
        public void OnPointerDown(PointerEventData e) => Tint(true);
        public void OnPointerUp(PointerEventData e) => Tint(false);
        public void OnPointerExit(PointerEventData e) => Tint(false);
        private void OnDisable() => Tint(false);
    }
}
