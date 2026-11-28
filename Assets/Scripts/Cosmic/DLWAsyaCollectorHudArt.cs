using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Authored SVG skin only. Values remain owned by the existing ship/inventory runtime.
    internal sealed class DLWAsyaCollectorHudArt
    {
        private const string Folder = "DynastyLegacy/AsyaCollectorHudV2/";
        private readonly RectTransform root, hullFill, cargoFill, shieldFill;
        private readonly DLWVectorStationGraphic hullGraphic;
        private readonly Sprite healthy, warning, critical;
        private readonly TMP_Text hullTitle, cargoTitle, hullValue, cargoValue;

        internal static DLWAsyaCollectorHudArt TryCreate(RectTransform parent)
        {
            Sprite frame = global::DownloadedResources.Load<Sprite>(Folder + "asya_hud_frame_v02");
            Sprite hull = global::DownloadedResources.Load<Sprite>(Folder + "asya_hud_hull_fill_v02");
            Sprite cargo = global::DownloadedResources.Load<Sprite>(Folder + "asya_hud_cargo_fill_v02");
            Sprite warning = global::DownloadedResources.Load<Sprite>(Folder + "asya_hud_hull_warning_v02");
            Sprite critical = global::DownloadedResources.Load<Sprite>(Folder + "asya_hud_hull_critical_v02");
            Material material = global::DownloadedResources.Load<Material>("DynastyLegacy/Materials/dlw_station_vector_ui");
            foreach (Sprite sprite in new[] { frame, hull, cargo, warning, critical })
                if (sprite == null || sprite.vertices.Length == 0 || sprite.vertices.Length >= 65000) return null;
            return material == null ? null : new DLWAsyaCollectorHudArt(parent, frame, hull, cargo, warning, critical, material);
        }

        private DLWAsyaCollectorHudArt(RectTransform parent, Sprite frame, Sprite hull, Sprite cargo,
            Sprite warningSprite, Sprite criticalSprite, Material material)
        {
            healthy = hull; warning = warningSprite; critical = criticalSprite;
            root = new GameObject("AsyaCollectorVectorReadoutV2", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            Vector("Frame", frame, material, 0, 0, 665, 72, true);
            hullGraphic = Vector("HullFill", hull, material, 75, 44, 256, 7);
            hullFill = hullGraphic.rectTransform;
            cargoFill = Vector("CargoFill", cargo, material, 423, 44, 216, 7).rectTransform;
            shieldFill = Plain("ShieldFill", 74, 58, 258, 1, new Color(.46f,.68f,.73f)).rectTransform;
            for (int n = 0; n < 9; n++)
                Plain("HullTick" + n, 99 + n * 26, 44, .6f, 7, new Color(.09f,.15f,.14f,.5f));
            hullTitle = Label("HullTitle", 73, 12, 100, 23, 11, TextAlignmentOptions.MidlineLeft);
            cargoTitle = Label("CargoTitle", 421, 12, 110, 23, 11, TextAlignmentOptions.MidlineLeft);
            hullValue = Label("HullValue", 176, 9, 157, 28, 22, TextAlignmentOptions.MidlineRight);
            cargoValue = Label("CargoValue", 535, 9, 106, 28, 22, TextAlignmentOptions.MidlineRight);
            hullTitle.color = cargoTitle.color = new Color(.69f,.72f,.69f);
            hullValue.fontStyle = cargoValue.fontStyle = FontStyles.Bold;
            cargoValue.color = new Color(.90f,.74f,.47f);
            root.gameObject.SetActive(false);
        }

        internal void SetVisible(bool visible) => root.gameObject.SetActive(visible);

        internal void Refresh(float current, float maximum, float shieldRatio, bool hasShield, float cargoRatio)
        {
            float hullRatio = Mathf.Clamp01(current / Mathf.Max(1f, maximum));
            hullFill.gameObject.SetActive(hullRatio > 0f);
            hullFill.sizeDelta = new Vector2(256f * hullRatio, 7f);
            hullGraphic.sprite = hullRatio <= .25f ? critical : hullRatio <= .55f ? warning : healthy;
            cargoFill.gameObject.SetActive(cargoRatio > 0f);
            cargoFill.sizeDelta = new Vector2(216f * Mathf.Clamp01(cargoRatio), 7f);
            shieldFill.gameObject.SetActive(hasShield);
            shieldFill.sizeDelta = new Vector2(258f * Mathf.Clamp01(shieldRatio), 1f);
            hullTitle.text = GameLocalization.Text("dlw.ship.hud.hull_title").ToUpperInvariant();
            cargoTitle.text = GameLocalization.Text("dlw.ship.hud.cargo_title").ToUpperInvariant();
            hullValue.text = GameLocalization.Format("dlw.ship.hud.hull_values", Mathf.CeilToInt(current), Mathf.CeilToInt(maximum));
            cargoValue.text = Mathf.FloorToInt(Mathf.Clamp01(cargoRatio) * 100f) + "%";
        }

        private DLWVectorStationGraphic Vector(string name, Sprite sprite, Material material,
            float x, float y, float width, float height, bool aspect = false)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(root, false); Place(rect, x, y, width, height);
            var graphic = rect.gameObject.AddComponent<DLWVectorStationGraphic>();
            graphic.sprite = sprite; graphic.material = material; graphic.color = Color.white;
            graphic.preserveAspect = aspect; graphic.raycastTarget = false;
            return graphic;
        }

        private Image Plain(string name, float x, float y, float width, float height, Color color)
        {
            Image image = DLWMarketUi.CreateImage(root, name, color);
            Place(image.rectTransform, x, y, width, height); image.raycastTarget = false;
            return image;
        }

        private TMP_Text Label(string name, float x, float y, float width, float height, float size, TextAlignmentOptions alignment)
        {
            // Keep compact HUD labels out of the legacy prose layout pass.
            var labelObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(root, false);
            TMP_Text text = labelObject.GetComponent<TextMeshProUGUI>();
            MainLobbyButtonStyle.ApplyFont(text);
            text.text = string.Empty;
            text.fontSize = size;
            text.fontStyle = FontStyles.Normal;
            text.alignment = alignment;
            text.margin = Vector4.zero;
            Place(text.rectTransform, x, y, width, height);
            text.color = new Color(.88f,.90f,.86f); text.raycastTarget = false;
            text.enableAutoSizing = true; text.fontSizeMin = size == 22 ? 14 : 9; text.fontSizeMax = size;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
    }
}
