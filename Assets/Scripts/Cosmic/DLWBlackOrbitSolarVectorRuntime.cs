using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWBlackOrbitSolarVectorRegistry
    {
        internal const string BlackOrbitSprite = "DynastyLegacy/dlw_black_orbit_raider_v1";
        internal const string SolarVectorSprite = "DynastyLegacy/dlw_solar_vector_interceptor_v1";
        internal const string BlackOrbitEscapePodSprite = "DynastyLegacy/dlw_black_orbit_escape_pod_v1";
        internal const string FrontierConvoySprite = "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
        internal const string BlackOrbitCrest = "DynastyLegacy/UI/Heraldry/black_orbit_crest_approved";
        internal const string SolarVectorCrest = "DynastyLegacy/UI/Heraldry/solar_vector_crest_approved";

        private sealed class View
        {
            internal RectTransform Root;
            internal Image Image;
            internal TMP_Text Label;
        }

        private static readonly Dictionary<string, View> Views = new(StringComparer.Ordinal);
        private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(string entityId, string entityType, int shipId, int combatEntityId, string title,
            string captainName, string status, float health, float maximumHealth,
            bool visible, float x, float y, DLWPlayerCapsuleController player)
        {
            if (string.IsNullOrWhiteSpace(entityId) || !visible) return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out View view) || view?.Root == null)
            {
                RectTransform parent = player != null ? player.transform.parent as RectTransform : null;
                if (parent == null) return;
                bool procurementCarrier = entityType == "black_orbit_procurement_carrier";
                bool pirate = entityType == "black_orbit_raider_ship" || procurementCarrier;
                bool vector = entityType == "solar_vector_service_ship";
                bool escapePod = entityType == "black_orbit_captain_escape_pod";
                string spritePath = pirate ? BlackOrbitSprite : vector ? SolarVectorSprite :
                    escapePod ? BlackOrbitEscapePodSprite : FrontierConvoySprite;
                Sprite sprite = global::DownloadedResources.Load<Sprite>(spritePath);
                if (sprite == null) return;

                RectTransform root = new GameObject("RouteFactionShip_" + entityId,
                    typeof(RectTransform), typeof(Image), typeof(Outline)).GetComponent<RectTransform>();
                root.SetParent(parent, false);
                root.sizeDelta = pirate || vector ? new Vector2(240f, 360f) :
                    escapePod ? new Vector2(180f, 190f) : new Vector2(300f, 210f);
                Image image = root.GetComponent<Image>(); image.sprite = sprite;
                image.preserveAspect = true; image.raycastTarget = true;
                Outline outline = root.GetComponent<Outline>();
                outline.effectColor = pirate || escapePod ? new Color(.8f, .04f, .06f, .92f) :
                    vector ? new Color(1f, .72f, .16f, .92f) : new Color(.38f, .72f, 1f, .85f);
                outline.effectDistance = new Vector2(2f, -2f);

                TMP_Text label = new GameObject("ShipLabel", typeof(RectTransform),
                    typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                label.transform.SetParent(root, false);
                label.rectTransform.anchorMin = new Vector2(-.5f, -.12f);
                label.rectTransform.anchorMax = new Vector2(1.5f, .08f);
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.alignment = TextAlignmentOptions.Center; label.fontSize = 15f;
                label.fontStyle = FontStyles.Bold; label.color = Color.white;
                MainLobbyButtonStyle.ApplyFont(label);
                if (pirate || vector || escapePod)
                {
                    Sprite crest = global::DownloadedResources.Load<Sprite>(pirate || escapePod ? BlackOrbitCrest : SolarVectorCrest);
                    if (crest != null)
                    {
                        RectTransform badge = new GameObject("FactionCrest", typeof(RectTransform),
                            typeof(Image)).GetComponent<RectTransform>();
                        badge.SetParent(root, false); badge.anchorMin = badge.anchorMax = new Vector2(.88f, .9f);
                        badge.sizeDelta = new Vector2(54f, 54f);
                        Image badgeImage = badge.GetComponent<Image>(); badgeImage.sprite = crest;
                        badgeImage.preserveAspect = true; badgeImage.raycastTarget = false;
                    }
                }

                string faction = pirate || escapePod ? "ЧЁРНАЯ ОРБИТА" : vector ? "СОЛНЕЧНЫЙ ВЕКТОР" : "ИМПЕРСКИЙ КОНВОЙ";
                string description = procurementCarrier
                    ? "Конечный контрабандный перевозчик коалиции. Физически везёт захваченную добычу на рынок и возвращает provenanced снабжение."
                    : pirate
                    ? "Рейдер одного из семи союзов. Добыча должна быть физически погружена и вывезена."
                    : vector ? "Лицензированный имперский перехватчик. Огонь разрешён только по подтверждённому мандату."
                    : escapePod ? "Спаскапсула несёт конкретного капитана к тайнику его союза."
                    : "Физический грузовой рейс во внешнем секторе риска.";
                DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc, entityId,
                    title, faction, new Vector2(410f, 350f), escapePod
                        ? () => DLWBlackOrbitPodTowWindow.Open(entityId, title, captainName, player)
                        : null, "Корабль маршрута", description);
                root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero,
                    pirate || vector ? new Vector2(72f, 118f) : escapePod ? new Vector2(52f, 56f) : new Vector2(105f, 68f));
                if (escapePod)
                    root.gameObject.AddComponent<DLWImperialExpeditionCombatEntity>().Configure(combatEntityId);
                view = new View { Root = root, Image = image, Label = label }; Views[entityId] = view;
            }

            if (entityType == "black_orbit_captain_escape_pod")
                view.Root.GetComponent<DLWImperialExpeditionCombatEntity>()?.ApplySnapshot(health, maximumHealth);

            view.Root.anchoredPosition = new Vector2(x, y);
            float hull = maximumHealth > 0f ? Mathf.Clamp01(health / maximumHealth) : 1f;
            string captain = string.IsNullOrWhiteSpace(captainName) ? string.Empty : " · " + captainName;
            view.Label.text = (string.IsNullOrWhiteSpace(title) ? "КОРАБЛЬ №" + shipId : title.ToUpperInvariant()) +
                captain + "\n" + (status ?? string.Empty).Replace('_', ' ').ToUpperInvariant() +
                " · КОРПУС " + Mathf.RoundToInt(hull * 100f) + "%";
        }

        internal static void EndSnapshot()
        {
            List<string> stale = null;
            foreach (var pair in Views)
                if (!Seen.Contains(pair.Key)) { stale ??= new List<string>(); stale.Add(pair.Key); }
            if (stale == null) return;
            foreach (string id in stale)
            {
                if (Views[id]?.Root != null) UnityEngine.Object.Destroy(Views[id].Root.gameObject);
                Views.Remove(id);
            }
        }
    }

    internal static class DLWBlackOrbitPodTowWindow
    {
        private static GameObject window;
        private static TMP_Text status;
        private static Button assistButton;
        private static Button vectorButton;
        private static string podEntityId;

        internal static void Open(string entityId, string title, string captainName,
            DLWPlayerCapsuleController player)
        {
            if (player == null || string.IsNullOrWhiteSpace(entityId)) return;
            Close(); podEntityId = entityId;
            Canvas canvas = player.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            RectTransform safeArea = canvas.transform.Find("SafeArea") as RectTransform ?? canvas.transform as RectTransform;
            if (safeArea == null) return;
            RectTransform frame = DLWObjectWindowUi.Frame(safeArea, "BlackOrbitPodTowWindow",
                "КАПСУЛА ЧЁРНОЙ ОРБИТЫ", Close);
            window = frame.gameObject;
            status = DLWObjectWindowUi.Label(frame, "Status", "ВЫБЕРИТЕ ФИЗИЧЕСКИЙ МАРШРУТ БУКСИРОВКИ", 22f,
                new Vector2(.035f, .78f), new Vector2(.965f, .87f));
            RectTransform bodyPanel = new GameObject("TowContract", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            bodyPanel.SetParent(frame, false); DLWMarketUi.SetAnchors(bodyPanel, new Vector2(.035f, .27f), new Vector2(.965f, .755f));
            bodyPanel.GetComponent<Image>().color = new Color(.02f, .045f, .065f, .94f);
            TMP_Text body = DLWObjectWindowUi.ScrollText(bodyPanel, "Description", 22f);
            body.text = (string.IsNullOrWhiteSpace(title) ? "СПАСКАПСУЛА" : title.ToUpperInvariant()) + "\n" +
                (string.IsNullOrWhiteSpace(captainName) ? "Капитан не опознан." : "Капитан: " + captainName) +
                "\n\nДля операции нужна открытая профессия rescue и исправный корабль с грузовыми слотами. " +
                "Капсула будет физически следовать за вашим кораблём. Возврат в сектор 102 спасёт капитана и поможет его союзу построить замену. " +
                "Доставка в сектор 114 передаст капитана Солнечному Вектору, остановит замену и вызовет противоположную реакцию фракций.";
            assistButton = DLWObjectWindowUi.Button(frame, "AssistHome", "ВЕРНУТЬ В СЕКТОР 102",
                () => Submit("assist_home"), new Vector2(.035f, .07f), new Vector2(.485f, .22f));
            vectorButton = DLWObjectWindowUi.Button(frame, "DeliverVector", "ДОСТАВИТЬ В СЕКТОР 114",
                () => Submit("deliver_to_vector"), new Vector2(.515f, .07f), new Vector2(.965f, .22f));
            frame.SetAsLastSibling();
        }

        private static void Submit(string mode)
        {
            if (window == null || string.IsNullOrWhiteSpace(podEntityId)) return;
            assistButton.interactable = vectorButton.interactable = false;
            status.text = "СЕРВЕР ПРОВЕРЯЕТ КАПСУЛУ, ПРОФЕССИЮ И КОРАБЛЬ…";
            bool started = DLWOnlineWorldRuntime.TryTowBlackOrbitPod(podEntityId, mode, (accepted, error) =>
            {
                if (window == null) return;
                if (accepted)
                {
                    status.text = mode == "assist_home"
                        ? "ТРОС ЗАКРЕПЛЁН · ДОСТАВЬТЕ КАПСУЛУ В СЕКТОР 102"
                        : "ТРОС ЗАКРЕПЛЁН · ДОСТАВЬТЕ КАПСУЛУ В СЕКТОР 114";
                }
                else
                {
                    status.text = "ОПЕРАЦИЯ ОТКЛОНЕНА · " + (string.IsNullOrWhiteSpace(error) ? "ПРОВЕРЬТЕ ДИСТАНЦИЮ И ДОПУСК" : error);
                    assistButton.interactable = vectorButton.interactable = true;
                }
            });
            if (!started)
            {
                status.text = "НЕТ СВЯЗИ С АВТОРИТЕТНЫМ МИРОМ ИЛИ ЗАПРОС УЖЕ ВЫПОЛНЯЕТСЯ";
                assistButton.interactable = vectorButton.interactable = true;
            }
        }

        private static void Close()
        {
            if (window != null) UnityEngine.Object.Destroy(window);
            window = null; status = null; assistButton = null; vectorButton = null; podEntityId = string.Empty;
        }
    }
}
