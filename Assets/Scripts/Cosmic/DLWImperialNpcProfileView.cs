using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Presentation only: never creates player characters, inventory or combat state.
    internal sealed class DLWImperialNpcProfileView
    {
        private readonly GameObject root;
        private readonly Image background, portrait, ship;
        private readonly TMP_Text name, details;
        private readonly Button pilotTab, shipTab;
        private readonly ScrollRect scroll;
        private DLWImperialNpcProfile profile;
        private DLWWorldInteractionTarget target;
        internal bool ShowingShip { get; private set; }
        internal bool Visible => root != null && root.activeSelf;
        private static readonly Color Gold = new Color(1f, .72f, .25f);

        internal DLWImperialNpcProfileView(RectTransform parent)
        {
            RectTransform content = new GameObject("ImperialPilotProfile", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(parent, false);
            DLWMarketUi.Stretch(content, Vector2.zero, Vector2.zero);
            root = content.gameObject;
            DLWGameplayModalGuard.Attach(root);
            RectTransform slot = new GameObject("PortraitSlot", typeof(RectTransform)).GetComponent<RectTransform>();
            slot.SetParent(content, false);
            DLWMarketUi.SetAnchors(slot, new Vector2(.05f, .24f), new Vector2(.37f, .78f));
            RectTransform square = new GameObject("Portrait", typeof(RectTransform)).GetComponent<RectTransform>();
            square.SetParent(slot, false);
            var aspect = square.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectRatio = 1f;
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            background = CreateSquadronBackground(square);
            portrait = Layer(square, "PictureWindow", null);
            ship = Layer(square, "Ship", null);
            DLWMarketUi.SetAnchors(ship.rectTransform, new Vector2(.145f, .145f), new Vector2(.855f, .855f));
            DLWDialoguePortraitFrame.Decorate(square);
            name = DLWMarketUi.CreateText(content, "PilotName", "", 25f, FontStyles.Bold, TextAlignmentOptions.Center);
            DLWMarketUi.SetAnchors(name.rectTransform, new Vector2(.045f, .09f), new Vector2(.38f, .20f));
            name.enableAutoSizing = true; name.fontSizeMin = 17f; name.fontSizeMax = 25f;
            name.color = Gold;
            name.richText = false;
            pilotTab = Tab(content, "PilotTab", GameLocalization.Text("dlw.contact.profile"), "profile", .42f, .66f, () => Select(false));
            shipTab = Tab(content, "ShipTab", GameLocalization.Text("dlw.hud.ship"), "ship", .68f, .94f, () => Select(true));
            Image viewport = DLWMarketUi.CreateImage(content, "DetailsViewport", new Color(0f, 0f, 0f, .01f));
            viewport.raycastTarget = true;
            DLWMarketUi.SetAnchors(viewport.rectTransform, new Vector2(.42f, .18f), new Vector2(.95f, .68f));
            viewport.gameObject.AddComponent<RectMask2D>();
            scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            details = DLWMarketUi.CreateText(viewport.rectTransform, "ProfileDetails", "", 24f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            details.rectTransform.anchorMin = new Vector2(0f, 1f);
            details.rectTransform.anchorMax = Vector2.one;
            details.rectTransform.pivot = new Vector2(.5f, 1f);
            details.rectTransform.sizeDelta = Vector2.zero;
            details.rectTransform.anchoredPosition = Vector2.zero;
            details.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = details.rectTransform;
            details.overflowMode = TextOverflowModes.Overflow;
            details.richText = false;
            root.SetActive(false);
        }

        internal void Show(DLWImperialNpcProfile value, DLWWorldInteractionTarget selected)
        {
            profile = value; target = selected;
            portrait.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Avatars/dlw_imperial_pilot_" +
                (value.Gender == PlayerGender.Female ? "female" : "male") + "_v2");
            ship.sprite = FindShipSprite(selected.PositionRoot);
            root.SetActive(true);
            Select(false);
        }

        internal void Hide() { root.SetActive(false); profile = null; target = null; }

        private void Select(bool showShip)
        {
            if (profile == null || target == null) return;
            ShowingShip = showShip;
            portrait.gameObject.SetActive(!showShip);
            ship.gameObject.SetActive(showShip && ship.sprite != null);
            pilotTab.interactable = showShip;
            shipTab.interactable = !showShip;
            name.text = showShip ? target.DisplayName : profile.FullName;
            details.text = showShip
                ? "ФРАКЦИЯ: Империя Соларис\nКЛАСС: " + (string.IsNullOrWhiteSpace(target.ModelName) ? profile.ShipClass : target.ModelName) +
                  "\nПИЛОТ: " + profile.FullName + "\nНАЗНАЧЕНИЕ: " + target.Subtitle +
                  (string.IsNullOrWhiteSpace(target.Description) ? "" : "\n\n" + target.Description)
                : "ИМЯ: " + profile.FullName + "\nВОЗРАСТ: " + profile.Age +
                  "\nСЛУЖБА: " + profile.Role + "\nФРАКЦИЯ: Империя Соларис\n\n" + profile.Biography;
            scroll.StopMovement();
            details.rectTransform.anchoredPosition = Vector2.zero;
        }

        private static Sprite FindShipSprite(RectTransform root)
        {
            if (root == null) return null;
            Image fallback = null;
            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.sprite == null || image.GetComponentInParent<DLWWorldInteractionTarget>() != null) continue;
                if (image.name == "Body" || image.name == "ShipImage" || image.name == "Ship") return image.sprite;
                if (fallback == null) fallback = image;
            }
            return fallback != null ? fallback.sprite : null;
        }

        internal static Image CreateSquadronBackground(RectTransform parent)
        {
            var image = Layer(parent, "Squadron", "DynastyLegacy/UI/Avatars/dlw_imperial_squadron_background_v1");
            DLWMarketUi.SetAnchors(image.rectTransform, new Vector2(.055f,.055f), new Vector2(.945f,.945f));
            return image;
        }

        internal static Image CreateImperialFrame(RectTransform parent) =>
            Layer(parent, "ImperialFrame", "DynastyLegacy/UI/dlw_imperial_avatar_frame_v1");

        private static Image Layer(RectTransform parent, string name, string resource)
        {
            Image image = DLWMarketUi.CreateImage(parent, name, Color.white);
            DLWMarketUi.Stretch(image.rectTransform, Vector2.zero, Vector2.zero);
            image.sprite = resource == null ? null : global::DownloadedResources.Load<Sprite>(resource);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private static Button Tab(RectTransform parent, string name, string label, string iconKey, float left, float right, UnityEngine.Events.UnityAction action)
        {
            Button button = DLWMarketUi.CreateButton(parent, name, label, new Color(.04f, .06f, .07f), Gold, action, 22f);
            DLWMarketUi.SetAnchors(button.image.rectTransform, new Vector2(left, .73f), new Vector2(right, .84f));
            DLWPhoneHudStyle.StationButton(button);
            TMP_Text text = button.GetComponentInChildren<TMP_Text>(true);
            text.fontSizeMin = 16f; text.fontSizeMax = 24f;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            DLWMarketUi.SetAnchors(text.rectTransform, new Vector2(.30f,.08f), new Vector2(.94f,.92f));
            Image icon = DLWPhoneHudStyle.Icon(button.image.rectTransform, iconKey, Gold, 34f, 0f, "TabIcon");
            DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.08f,.18f), new Vector2(.26f,.82f));
            return button;
        }
    }
}
