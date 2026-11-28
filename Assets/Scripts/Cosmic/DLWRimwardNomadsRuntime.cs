using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Views only: positions, hull health and the finite roster belong to the server.
    internal static class DLWRimwardNomadsRegistry
    {
        internal const string CitySprite = "DynastyLegacy/dlw_rimward_nomad_city_v2";
        internal const string GuardSprite = "DynastyLegacy/dlw_rimward_nomad_guard_v1";
        private sealed class View
        {
            internal RectTransform Root;
            internal RectTransform Hull;
            internal TMP_Text Label;
            internal DLWImperialExpeditionCombatEntity Combat;
        }

        private static readonly Dictionary<string, View> Views = new(StringComparer.Ordinal);
        private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(string entityId, string entityType, int combatEntityId,
            string title, string captainName, string status, float health, float maximumHealth,
            bool visible, float x, float y, float angle, DLWPlayerCapsuleController player)
        {
            if (string.IsNullOrWhiteSpace(entityId) || !visible) return;
            bool city = entityType == "rimward_nomad_migrating_city";
            bool capsule = entityType == "rimward_nomad_captain_escape_pod";
            if (!city && !capsule && entityType != "rimward_nomad_defense_ship") return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out View view) || view?.Root == null)
            {
                RectTransform parent = player != null ? player.transform.parent as RectTransform : null;
                if (parent == null) return;
                Sprite sprite = global::DownloadedResources.Load<Sprite>(city ? CitySprite : capsule
                    ? "DynastyLegacy/dlw_player_emergency_capsule_v2" : GuardSprite);
                if (sprite == null) return;
                RectTransform root = new GameObject("RimwardNomad_" + entityId,
                    typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(parent, false);
                root.sizeDelta = city ? new Vector2(960f, 540f) : capsule
                    ? new Vector2(95f, 140f) : new Vector2(170f, 255f);
                RectTransform hull = new GameObject("Hull", typeof(RectTransform),
                    typeof(Image)).GetComponent<RectTransform>();
                hull.SetParent(root, false);
                hull.anchorMin = Vector2.zero; hull.anchorMax = Vector2.one;
                hull.offsetMin = hull.offsetMax = Vector2.zero;
                Image picture = hull.GetComponent<Image>();
                picture.sprite = sprite; picture.preserveAspect = true; picture.raycastTarget = true;
                TMP_Text label = new GameObject("Label", typeof(RectTransform),
                    typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                label.transform.SetParent(root, false);
                label.rectTransform.anchorMin = new Vector2(-.5f, -.25f);
                label.rectTransform.anchorMax = new Vector2(1.5f, -.02f);
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.alignment = TextAlignmentOptions.Center;
                label.fontSize = city ? 21f : 15f;
                label.color = new Color(.75f, .9f, .92f);
                label.raycastTarget = false;
                MainLobbyButtonStyle.ApplyFont(label);
                DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc, entityId,
                    title, "КОЧЕВНИКИ ПРЕДЕЛА", city ? new Vector2(1060f, 640f) : new Vector2(340f, 330f),
                    null, city ? "Кочующий город" : capsule ? "Капсула капитана" : "Охрана кочующего города",
                    city ? "Единая мобильная база Кочевников Предела. Город следует по межсекторным маршрутам вместе со своим охранником. По умолчанию нейтрален."
                        : capsule ? "Физическое тело выжившего капитана охранника. Ожидает спасения; потерянный корабль не восстанавливается автоматически."
                        : "Единственный стандартный корабль сопровождения города. Защищает свою базу от подтверждённого нападающего.");
                root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero,
                    city ? new Vector2(350f, 200f) : capsule ? new Vector2(30f, 45f) : new Vector2(56f, 90f));
                view = new View { Root = root, Hull = hull, Label = label };
                Views[entityId] = view;
            }
            if (combatEntityId > 0 && view.Combat == null)
            {
                view.Combat = view.Root.gameObject.AddComponent<DLWImperialExpeditionCombatEntity>();
                view.Combat.Configure(combatEntityId);
            }
            view.Combat?.ApplySnapshot(health, maximumHealth);
            view.Root.anchoredPosition = new Vector2(x, y);
            view.Hull.localRotation = Quaternion.Euler(0f, 0f, angle - (city ? 0f : 90f));
            string captain = string.IsNullOrWhiteSpace(captainName) ? "" : " · " + captainName;
            string hullHealth = maximumHealth > 0f
                ? " · КОРПУС " + Mathf.RoundToInt(Mathf.Clamp01(health / maximumHealth) * 100f) + "%" : "";
            view.Label.text = (string.IsNullOrWhiteSpace(title) ? "КОЧЕВНИКИ ПРЕДЕЛА" : title.ToUpperInvariant()) +
                captain + "\n" + StatusLabel(status) + hullHealth;
        }

        internal static void ApplyDefenseTrace(string entityId, float startX, float startY,
            float targetX, float targetY, DLWPlayerCapsuleController player)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            RectTransform parent = player != null ? player.transform.parent as RectTransform : null;
            if (parent == null) return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out View view) || view?.Root == null)
            {
                RectTransform root = new GameObject("NomadDefenseTrace_" + entityId,
                    typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                root.SetParent(parent, false);
                Image image = root.GetComponent<Image>();
                image.color = new Color(.25f, .9f, 1f, .8f); image.raycastTarget = false;
                view = new View { Root = root }; Views[entityId] = view;
            }
            Vector2 start = new Vector2(startX, startY), end = new Vector2(targetX, targetY);
            Vector2 direction = end - start;
            view.Root.anchoredPosition = (start + end) * .5f;
            view.Root.sizeDelta = new Vector2(direction.magnitude, 3f);
            view.Root.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private static string StatusLabel(string status) => status switch
        {
            "docked_neutral" => "СТОЯНКА · НЕЙТРАЛЕН",
            "migrating_neutral_corridor" => "МИГРАЦИЯ",
            "formation_entering_sector" => "ПРИБЫТИЕ В СЕКТОР",
            "escorting_city" => "СОПРОВОЖДЕНИЕ ГОРОДА",
            "defending_city" => "ЗАЩИТА ГОРОДА",
            "awaiting_energy" => "ОЖИДАЕТ ЭНЕРГИЮ",
            "migration_blocked_guard_destroyed" => "ОХРАННИК ПОТЕРЯН · МИГРАЦИЯ ОСТАНОВЛЕНА",
            "migration_blocked_energy" => "МИГРАЦИЯ ОСТАНОВЛЕНА · НУЖНА ЭНЕРГИЯ",
            "adrift_awaiting_physical_rescue" => "ОЖИДАЕТ СПАСЕНИЯ",
            "destroyed" => "КОРПУС УНИЧТОЖЕН",
            _ => (status ?? "").Replace('_', ' ').ToUpperInvariant()
        };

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
}
