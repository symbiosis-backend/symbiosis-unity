using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWFreeMeridianEscapePodRegistry
    {
        private static readonly Dictionary<string, RectTransform> Views = new(StringComparer.Ordinal);
        private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);

        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(string entityId, int sourceShipId, int combatEntityId, string captainId, string captainName,
            string status, float x, float y, float angle, int survivorCount,
            float health, float maximumHealth, bool visible, DLWPlayerCapsuleController player)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out RectTransform root) || root == null)
            {
                RectTransform parent = player != null ? player.transform.parent as RectTransform : null;
                if (parent == null) return;
                root = new GameObject("FreeMeridianEscapePod_" + entityId, typeof(RectTransform),
                    typeof(Image), typeof(Outline)).GetComponent<RectTransform>();
                root.SetParent(parent, false);
                root.sizeDelta = new Vector2(170f, 255f);
                Image image = root.GetComponent<Image>();
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_free_meridian_npc_escape_capsule_v1");
                image.preserveAspect = true;
                image.raycastTarget = true;
                Outline outline = root.GetComponent<Outline>();
                outline.effectColor = new Color(.05f, .92f, 1f, .95f);
                outline.effectDistance = new Vector2(2f, -2f);

                TMP_Text label = new GameObject("EscapePodLabel", typeof(RectTransform),
                    typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                label.transform.SetParent(root, false);
                label.rectTransform.anchorMin = new Vector2(-.75f, -.24f);
                label.rectTransform.anchorMax = new Vector2(1.75f, .05f);
                label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.alignment = TextAlignmentOptions.Center;
                label.fontSize = 15f;
                label.fontStyle = FontStyles.Bold;
                label.color = new Color(.12f, .95f, 1f, 1f);
                MainLobbyButtonStyle.ApplyFont(label);
                DLWWorldInteractionTarget target = DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc, entityId,
                    "СПАСКАПСУЛА ВОЛЬНОГО МЕРИДИАНА", "ТОРГОВЫЙ АВАРИЙНЫЙ МАЯК",
                    new Vector2(270f, 320f), null, "Эвакуация капитана",
                    "Физическая капсула возвращает выжившего пилота к станции №32. Пока пилот в пути, новый челнок не выходит на маршрут.");
                target.SetPersistentNpc(captainId);
                root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(52f, 78f));
                root.gameObject.AddComponent<DLWImperialExpeditionCombatEntity>().Configure(combatEntityId);
                Views[entityId] = root;
            }
            root.GetComponent<DLWImperialExpeditionCombatEntity>()?.ApplySnapshot(health, maximumHealth);
            DLWWorldInteractionTarget existingTarget = root.GetComponentInChildren<DLWWorldInteractionTarget>(true);
            existingTarget?.SetPersistentNpc(captainId);
            root.gameObject.SetActive(visible);
            root.anchoredPosition = new Vector2(x, y);
            root.localEulerAngles = new Vector3(0f, 0f, angle);
            TMP_Text text = root.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
                text.text = "КАПСУЛА МЕРИДИАНА · БОРТ " + sourceShipId + "\n" +
                    (string.IsNullOrWhiteSpace(captainName) ? "ПИЛОТ НЕ ОПОЗНАН" : captainName.ToUpperInvariant()) +
                    " · ВЫЖИВШИХ " + Mathf.Max(0, survivorCount) + " · " + (status ?? "эвакуация").ToUpperInvariant();
        }

        internal static void EndSnapshot()
        {
            List<string> stale = null;
            foreach (var pair in Views) if (!Seen.Contains(pair.Key)) { stale ??= new(); stale.Add(pair.Key); }
            if (stale == null) return;
            foreach (string id in stale)
            {
                if (Views[id] != null) UnityEngine.Object.Destroy(Views[id].gameObject);
                Views.Remove(id);
            }
        }
    }
}
