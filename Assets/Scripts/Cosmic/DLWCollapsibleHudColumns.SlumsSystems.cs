using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed partial class DLWCollapsibleHudColumns
    {
        private const string SystemsArtFolder = "DynastyLegacy/SlumsSystemsMenuV06/";
        private static readonly string[] SystemsArtKeys = { "status", "hold", "mode", "settings", "controls", "camera", "abilities", "radio", "voice", "chat", "chronology", "mainmenu", "unknown" };
        private readonly Dictionary<string, Sprite> systemsCards = new Dictionary<string, Sprite>();
        private RectTransform systemsArtRoot;
        private TMP_Text systemsTitle, systemsSector;
        private DLWVectorStationGraphic systemsLockArt;
        private Sprite systemsLocked, systemsUnlocked;

        private bool TryRenderSlumsSystemsMenu(Column column)
        {
            if (column != right || gameObject.scene.name != "DLW_ShadowsQuarter") return false;
            if (systemsArtRoot == null && !CreateSlumsSystemsMenu()) return false;
            var active = new List<Item>();
            foreach (Item item in items)
            {
                if (item.Rect == null || (item.Group != Group.Ship && item.Group != Group.Tools)) continue;
                item.WasActive = item.Rect.gameObject.activeSelf;
                if (!item.WasActive) { item.Cell.SetParent(parking, false); continue; }
                active.Add(item);
            }
            active.Sort((a,b) => {
                int ai = System.Array.IndexOf(SystemsArtKeys, SystemsKey(a.Rect.name));
                int bi = System.Array.IndexOf(SystemsArtKeys, SystemsKey(b.Rect.name));
                if (ai < 0) ai = 100; if (bi < 0) bi = 100;
                int order = ai.CompareTo(bi);
                return order != 0 ? order : string.CompareOrdinal(a.Rect.name, b.Rect.name);
            });
            int rows = Mathf.Max(4, (active.Count + 2) / 3);
            float gap = 30f, height = (504.4f - gap * (rows - 1)) / rows;
            for (int i = 0; i < active.Count; i++)
            {
                Item item = active[i];
                if (item.Cell.parent != right.Content) item.Cell.SetParent(right.Content, false);
                SlumsMenuRegion(item.Cell, 78 + (i % 3) * 421, 144 + (i / 3) * (height + gap), 400.33f, height);
                Button button = item.Rect.GetComponent<Button>() ?? item.Rect.GetComponentInChildren<Button>(true);
                if (button == null) continue;
                if (button.transform != item.Rect) Stretch((RectTransform)button.transform);
                var visual = button.GetComponent<DLWSlumsSystemsMenuLabel>();
                if (visual == null)
                {
                    TMP_Text source = button.GetComponentInChildren<TMP_Text>(true);
                    if (source == null) continue;
                    string key = SystemsKey(item.Rect.name);
                    Sprite card = systemsCards.ContainsKey(key) ? systemsCards[key] : systemsCards["unknown"];
                    var art = SlumsMenuGraphic(button.transform, "SystemsCardV06", card);
                    TMP_Text title = SlumsMenuText(button.transform, "SystemsCaption");
                    TMP_Text subtitle = SlumsMenuText(button.transform, "SystemsSubtitle");
                    visual = button.gameObject.AddComponent<DLWSlumsSystemsMenuLabel>();
                    visual.Initialize(button, source, title, subtitle, art, key);
                }
                visual.Refresh();
            }
            LayoutSlumsSystemsHeader();
            Transform chevron = right.Dock.transform.Find("PhoneHudChevron");
            if (chevron != null) chevron.localEulerAngles = new Vector3(0,0,right.Expanded ? 180 : 0);
            HideLegacyIcons();
            right.Drawer.gameObject.SetActive(right.Expanded);
            if (right.Expanded && !DLWCharacterQuickSlotsRuntime.IsDraggingShortcut) right.Root.SetAsLastSibling();
            dismiss.gameObject.SetActive(left.Expanded || right.Expanded || activePanel != null);
            DLWCharacterQuickSlotsRuntime.SetMenuOverlay(left.Expanded || right.Expanded || activePanel != null);
            return true;
        }

        private bool CreateSlumsSystemsMenu()
        {
            Sprite shell = global::DownloadedResources.Load<Sprite>(SystemsArtFolder + "frame");
            Sprite close = global::DownloadedResources.Load<Sprite>(SystemsArtFolder + "close");
            systemsLocked = global::DownloadedResources.Load<Sprite>(SystemsArtFolder + "lock_locked");
            systemsUnlocked = global::DownloadedResources.Load<Sprite>(SystemsArtFolder + "lock_unlocked");
            slumsMenuMaterial = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            if (!ValidSlumsMenuSprite(shell) || !ValidSlumsMenuSprite(close) || !ValidSlumsMenuSprite(systemsLocked) || !ValidSlumsMenuSprite(systemsUnlocked) || slumsMenuMaterial == null) return false;
            foreach (string key in SystemsArtKeys)
            {
                Sprite sprite = global::DownloadedResources.Load<Sprite>(SystemsArtFolder + "card_" + key);
                if (!ValidSlumsMenuSprite(sprite)) return false;
                systemsCards[key] = sprite;
            }
            systemsArtRoot = MakeRect(right.Drawer, "SlumsSystemsVectorV06");
            Stretch(systemsArtRoot); systemsArtRoot.SetAsFirstSibling();
            SlumsMenuGraphic(systemsArtRoot, "Frame", shell);
            var closeArt = SlumsMenuGraphic(systemsArtRoot, "CloseArtwork", close);
            right.Close.gameObject.AddComponent<DLWSlumsWorldMenuCloseTint>().Graphic = closeArt;
            systemsLockArt = SlumsMenuGraphic(systemsArtRoot, "LayoutLockArtwork", systemsLocked);
            systemsTitle = SlumsMenuText(systemsArtRoot, "SystemsTitle");
            systemsSector = SlumsMenuText(systemsArtRoot, "SystemsSector");
            right.Title.gameObject.SetActive(false);
            right.FirstTab.gameObject.SetActive(false); right.SecondTab.gameObject.SetActive(false); right.Pager.gameObject.SetActive(false);
            Stretch(right.Content);
            PrepareSystemsHitButton(right.Close);
            PrepareSystemsHitButton(layoutLock);
            return true;
        }

        private static void PrepareSystemsHitButton(Button button)
        {
            if (button == null) return;
            foreach (Transform child in button.transform) child.gameObject.SetActive(false);
            var legacy = button.GetComponent<DLWLegacyImageStyle>(); if (legacy != null) legacy.enabled = false;
            var aspect = button.GetComponent<AspectRatioFitter>(); if (aspect != null) aspect.enabled = false;
            ClearSlumsMenuImage(button.image);
            button.image.overrideSprite = null; button.image.sprite = null; button.image.type = Image.Type.Simple;
            button.image.raycastTarget = true; button.transition = Selectable.Transition.None;
        }
        private void PositionSystemsHit(Button button, float x, float y, float w, float h)
        {
            RectTransform rect = button.image.rectTransform;
            RectTransform bounds = rect.parent as RectTransform;
            if (bounds != null && bounds != right.Drawer)
            { SlumsMenuRegion(bounds,x,y,w,h); bounds.SetAsLastSibling(); Stretch(rect); }
            else SlumsMenuRegion(rect,x,y,w,h);
            rect.SetAsLastSibling();
        }
        private void LayoutSlumsSystemsHeader()
        {
            ClearSlumsMenuImage(right.Drawer.GetComponent<Image>());
            float scale = Mathf.Min(right.Drawer.rect.width / 1400f, right.Drawer.rect.height / 760f);
            SetSlumsMenuCaption(systemsTitle,GameLocalization.Text("dlw.hud.ship_systems"),390,30,710,52,34,scale,true);
            SetSlumsMenuCaption(systemsSector,GameLocalization.Text("dlw.hud.sector_info") + " · 34",84,37,350,35,17,scale);
            PrepareSystemsHitButton(right.Close); PositionSystemsHit(right.Close,1250,8,112,104);
            PrepareSystemsHitButton(layoutLock); PositionSystemsHit(layoutLock,1136,20,112,78);
            systemsLockArt.sprite = DLWCharacterQuickSlotsRuntime.LayoutLocked ? systemsLocked : systemsUnlocked;
            systemsArtRoot.SetAsFirstSibling();
            systemsArtRoot.Find("CloseArtwork")?.gameObject.SetActive(true);
            systemsLockArt.enabled = true;
            systemsSector.enabled = true;

        }
        private static string SystemsKey(string name)
        {
            switch (name)
            {
                case "StatusTab": return "status";
                case "CargoStorageToggle": return "hold";
                case "ShipModesPanelLauncher": return "mode";
                case "SettingsPanelLauncher": return "settings";
                case "ControlsPanelLauncher": return "controls";
                case "CameraPanelLauncher": return "camera";
                case "CharacterAbilitiesShortcut": return "abilities";
                case "RadioLauncher": return "radio";
                case "ProximityVoiceShortcut": return "voice";
                case "ChronologyPanelLauncher": return "chronology";
                case "MainMenuLauncher": return "mainmenu";
                case "Closed": return "chat";
                default: return "unknown";
            }
        }
    }

    internal sealed class DLWSlumsSystemsMenuLabel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Button button;
        private TMP_Text source, caption, subtitle;
        private TMP_Text[] legacyTexts;
        private DLWVectorStationGraphic art;
        private Transform legacyIcon;
        private string key, previousText;
        private Vector2 previousSize;
        private GameLanguage previousLanguage;
        private bool pressed, previousPressed, previousInteractable;
        internal void Initialize(Button owner,TMP_Text original,TMP_Text title,TMP_Text hint,DLWVectorStationGraphic graphic,string semantic)
        {
            button=owner;source=original;caption=title;subtitle=hint;art=graphic;key=semantic;
            legacyTexts=owner.GetComponentsInChildren<TMP_Text>(true);legacyIcon=owner.transform.Find("PhoneHudIcon");
        }
        private void LateUpdate() => Refresh();
        internal void Refresh()
        {
            if (source == null) return;
            foreach (TMP_Text old in legacyTexts) if (old != null && old != caption && old != subtitle) old.enabled=false;
            DLWCollapsibleHudColumns.ClearSlumsMenuImage(button.image);
            button.transition=Selectable.Transition.None;
            if (legacyIcon != null) legacyIcon.gameObject.SetActive(false);
            GameLanguage language=AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Turkish;
            string text=source.text ?? string.Empty;
            Vector2 size=((RectTransform)button.transform).rect.size;
            float scale=size.y /154f;
            bool changed=caption.enableAutoSizing || !Mathf.Approximately(caption.fontSize,40*scale) || caption.font != LocalizedTextStyle.TmpFont;
            if (previousText==text && previousSize==size && previousLanguage==language && previousPressed==pressed && previousInteractable==button.interactable && !changed) return;
            previousText=text;previousSize=size;previousLanguage=language;previousPressed=pressed;previousInteractable=button.interactable;
            string loc=LocalizationKey(key);
            caption.text=loc != null ? GameLocalization.Text(loc) : text;
            if (key=="voice")
            {
                caption.text=VoiceText(language,false);subtitle.text=VoiceText(language,true);
            }
            else subtitle.text=string.Empty;
            subtitle.gameObject.SetActive(key=="voice");
            Style(caption,116,key=="voice" ? 28 : 22,430,key=="voice" ? 54 : 100,40*scale,true);
            Style(subtitle,116,78,425,38,28*scale,false);
            art.color=!button.interactable ? new Color(.65f,.65f,.65f) : pressed ? new Color(.83f,.86f,.82f) : Color.white;
        }
        private static string LocalizationKey(string value)
        {
            switch(value)
            {
                case "status":return "dlw.hud.status";case "hold":return "dlw.hud.cargo";case "mode":return "dlw.hud.ship_mode";
                case "settings":return "dlw.hud.settings";case "controls":return "dlw.hud.controls";case "camera":return "dlw.hud.camera";
                case "abilities":return "dlw.hud.abilities";case "chat":return "dlw.hud.message";case "chronology":return "dlw.hud.chronology";
                case "mainmenu":return "dlw.hud.main_menu";default:return null;
            }
        }
        private static string VoiceText(GameLanguage language,bool hint)
        {
            switch(language)
            {
                case GameLanguage.Russian:return hint ? "Перетащите в слот" : "Микрофон";
                case GameLanguage.English:return hint ? "Drag to a slot" : "Microphone";
                case GameLanguage.German:return hint ? "In einen Slot ziehen" : "Mikrofon";
                default:return hint ? "Yuvaya sürükle" : "Mikrofon";
            }
        }
        private static void Style(TMP_Text label,float x,float y,float w,float h,float fontSize,bool wrap)
        {
            LocalizedTextStyle.Apply(label);
            label.rectTransform.anchorMin=new Vector2(x/602f,1-(y+h)/154f);
            label.rectTransform.anchorMax=new Vector2((x+w)/602f,1-y/154f);
            label.rectTransform.offsetMin=label.rectTransform.offsetMax=Vector2.zero;
            label.enableAutoSizing=false;label.fontStyle=FontStyles.Normal;label.fontSize=Mathf.Max(7,fontSize);
            label.fontSizeMin=label.fontSizeMax=label.fontSize;
            label.textWrappingMode=wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode=TextOverflowModes.Ellipsis;label.alignment=TextAlignmentOptions.MidlineLeft;
        }
        public void OnPointerDown(PointerEventData e){pressed=true;Refresh();}
        public void OnPointerUp(PointerEventData e){pressed=false;Refresh();}
        public void OnPointerExit(PointerEventData e){pressed=false;Refresh();}
        private void OnDisable(){pressed=false;}
    }
}
