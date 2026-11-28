using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWShipWreckRegistry
    {
        private static readonly Dictionary<string, RectTransform> Views = new(StringComparer.Ordinal);
        private static readonly HashSet<string> Seen = new(StringComparer.Ordinal);
        internal static void BeginSnapshot() => Seen.Clear();

        internal static void Apply(string entityId, int sourceShipId, string incidentStatus,
            long destroyedAtUnix, float x, float y, int[] amounts, bool salvageAuthorized,
            DLWPlayerCapsuleController player)
        {
            if (string.IsNullOrWhiteSpace(entityId)) return;
            Seen.Add(entityId);
            if (!Views.TryGetValue(entityId, out RectTransform root) || root == null)
            {
                RectTransform parent = player != null ? player.transform.parent as RectTransform : null;
                if (parent == null) return;
                root = new GameObject("ShipWreck_" + entityId, typeof(RectTransform), typeof(Image), typeof(Outline)).GetComponent<RectTransform>();
                root.SetParent(parent, false); root.sizeDelta = new Vector2(360f, 300f);
                Image image = root.GetComponent<Image>();
                image.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/CosmicResourceObjects/dlw_cosmos_object_debris_v1");
                image.preserveAspect = true; image.raycastTarget = true;
                Outline outline = root.GetComponent<Outline>(); outline.effectColor = new Color(1f,.35f,.12f,.9f);
                outline.effectDistance = new Vector2(3f,-3f);
                TMP_Text label = new GameObject("WreckLabel", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
                label.transform.SetParent(root, false); label.rectTransform.anchorMin = new Vector2(-.5f,-.3f);
                label.rectTransform.anchorMax = new Vector2(1.5f,.05f); label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                label.alignment = TextAlignmentOptions.Center; label.fontSize = 16f; label.fontStyle = FontStyles.Bold;
                label.color = new Color(1f,.55f,.25f,1f); MainLobbyButtonStyle.ApplyFont(label);
                DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc, entityId,
                    "ОБЛОМКИ КОРАБЛЯ", "МЕСТО ПРОИСШЕСТВИЯ", new Vector2(390f,330f), null,
                    "Следственный объект", "Корпус уничтожен. Телеметрия, грузовой манифест и следы боя сохранены сервером.");
                root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(110f,85f));
                Views[entityId] = root;
            }
            root.gameObject.SetActive(true);
            root.anchoredPosition = new Vector2(x,y);
            DLWWorldInteractionTarget target = root.GetComponentInChildren<DLWWorldInteractionTarget>(true);
            if (target != null)
            {
                target.SetPrimaryAction(salvageAuthorized ? () =>
                {
                    DLWOnlineWorldRuntime.TryPickupJettisonedCargo(entityId, (_, _) => { });
                } : null);
                target.UpdateDetails(salvageAuthorized ? "Разрешённый аварийный salvage" : "Следственный объект",
                    salvageAuthorized
                        ? "Подберите сохранённый сервером груз в физический отсек. Вместимость корабля ограничивает перенос."
                        : "Корпус уничтожен. Телеметрия и грузовой манифест сохранены сервером; изъятие пока запрещено.");
            }
            TMP_Text text = root.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                int cargo = 0; if (amounts != null) foreach (int amount in amounts) cargo += Mathf.Max(0, amount);
                string when = destroyedAtUnix > 0 ? DateTimeOffset.FromUnixTimeSeconds(destroyedAtUnix).ToLocalTime().ToString("dd.MM HH:mm") : "время неизвестно";
                text.text = "ОБЛОМКИ №" + sourceShipId + " · " + when + "\n" +
                    (incidentStatus == "confirmed_destroyed" ? "ПОТЕРЯ ПОДТВЕРЖДЕНА" : "ИДЁТ РАССЛЕДОВАНИЕ") +
                    (cargo > 0 ? " · МАНИФЕСТ " + cargo : "") +
                    (salvageAuthorized ? "\nSALVAGE РАЗРЕШЁН" : "");
            }
        }

        internal static void EndSnapshot()
        {
            List<string> stale = null;
            foreach (var pair in Views) if (!Seen.Contains(pair.Key)) { stale ??= new(); stale.Add(pair.Key); }
            if (stale == null) return;
            foreach (string id in stale) { if (Views[id] != null) UnityEngine.Object.Destroy(Views[id].gameObject); Views.Remove(id); }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialExpeditionCombatEntity : MonoBehaviour, IDLWCombatTarget
    {
        private float health = 100f, maximumHealth = 100f;
        private int combatEntityId = 38901;
        public int CombatEntityId => combatEntityId;
        public float CurrentHealth => health;
        public float MaximumHealth => maximumHealth;
        public bool IsDestroyed => health <= 0f;
        internal DLWImperialExpeditionCombatEntity Configure(int value)
        {
            combatEntityId = Mathf.Max(1, value);
            DLWCombatTargetRegistry.Register(this);
            return this;
        }
        internal void ApplySnapshot(float value, float maximum) { maximumHealth = Mathf.Max(1f, maximum); health = Mathf.Clamp(value, 0f, maximumHealth); }
        public bool ApplyDamage(float amount) { if (IsDestroyed || amount <= 0f) return false; health = Mathf.Max(0f, health - amount); return true; }
        public void Repair(float amount) { health = Mathf.Min(maximumHealth, health + Mathf.Max(0f, amount)); }
    }
}
