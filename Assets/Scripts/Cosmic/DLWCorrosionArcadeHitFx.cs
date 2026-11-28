using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>Lightweight, pooled impact feedback for the Corrosion arcade playfield.</summary>
    [DisallowMultipleComponent]
    internal sealed class DLWCorrosionArcadeHitFx : MonoBehaviour
    {
        private const int PoolSize = 24;
        private readonly HitSlot[] slots = new HitSlot[PoolSize];
        private RectTransform playfield;
        private int nextSlot;

        internal static DLWCorrosionArcadeHitFx Attach(RectTransform playfield)
        {
            if (playfield == null) return null;
            var existing = playfield.GetComponentInChildren<DLWCorrosionArcadeHitFx>(true);
            if (existing != null) return existing;

            var root = new GameObject("CorrosionArcadeHitFx", typeof(RectTransform), typeof(RectMask2D), typeof(DLWCorrosionArcadeHitFx));
            root.transform.SetParent(playfield, false);
            var effect = root.GetComponent<DLWCorrosionArcadeHitFx>();
            effect.playfield = playfield;
            effect.BuildPool();
            return effect;
        }

        internal void Show(Vector2 normalizedPosition, float actualDamage, bool critical, bool destroyed)
        {
            var slot = FindSlot();
            slot.active = true;
            slot.age = 0f;
            slot.duration = destroyed ? .82f : (critical ? .68f : .54f);
            slot.critical = critical;
            slot.destroyed = destroyed;
            slot.seed = (nextSlot * 37 + Mathf.RoundToInt(actualDamage * 11f)) % 360;

            normalizedPosition.x = Mathf.Clamp01(normalizedPosition.x);
            normalizedPosition.y = Mathf.Clamp01(normalizedPosition.y);
            slot.riseLimit = Mathf.Max(18f, playfield.rect.height * (1f-normalizedPosition.y)-20f);
            slot.ring.rectTransform.anchorMin = slot.ring.rectTransform.anchorMax = normalizedPosition;
            slot.impact.rectTransform.anchorMin = slot.impact.rectTransform.anchorMax = normalizedPosition;
            slot.shards.rectTransform.anchorMin = slot.shards.rectTransform.anchorMax = normalizedPosition;
            slot.damage.rectTransform.anchorMin = slot.damage.rectTransform.anchorMax = normalizedPosition;
            slot.damage.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            slot.damage.text = actualDamage < .1f ? "<0.1" : actualDamage.ToString(actualDamage < 10f ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture);
            slot.damage.fontSize = critical ? 42f : 32f;
            slot.damage.fontStyle = critical ? FontStyles.Bold : FontStyles.Normal;
            slot.damage.color = critical ? new Color(1f, .63f, .18f, 1f) : new Color(1f, .93f, .76f, 1f);
            slot.damage.gameObject.SetActive(actualDamage > 0f);
            slot.ring.gameObject.SetActive(true);
            slot.impact.gameObject.SetActive(true);
            slot.shards.gameObject.SetActive(destroyed);
            UpdateSlot(slot, 0f);
        }

        internal void Clear()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null) continue;
                slots[i].active = false;
                slots[i].ring.gameObject.SetActive(false);
                slots[i].impact.gameObject.SetActive(false);
                slots[i].shards.gameObject.SetActive(false);
                slots[i].damage.gameObject.SetActive(false);
            }
        }

        private void OnDisable() => Clear();

        private void Update()
        {
            // Clamp the first frame after a background/focus pause: effects should continue gracefully,
            // rather than all disappearing in one oversized unscaled step.
            float dt = Mathf.Min(.05f, Mathf.Max(0f, Time.unscaledDeltaTime));
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot == null || !slot.active) continue;
                slot.age += dt;
                if (slot.age >= slot.duration)
                {
                    slot.active = false;
                    slot.ring.gameObject.SetActive(false);
                    slot.impact.gameObject.SetActive(false);
                    slot.shards.gameObject.SetActive(false);
                    slot.damage.gameObject.SetActive(false);
                    continue;
                }
                UpdateSlot(slot, slot.age / slot.duration);
            }
        }

        private HitSlot FindSlot()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                int index = (nextSlot + i) % slots.Length;
                if (!slots[index].active)
                {
                    nextSlot = (index + 1) % slots.Length;
                    return slots[index];
                }
            }
            var result = slots[nextSlot];
            nextSlot = (nextSlot + 1) % slots.Length;
            return result;
        }

        private void BuildPool()
        {
            var root = (RectTransform)transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.pivot = new Vector2(.5f, .5f);
            for (int i = 0; i < slots.Length; i++) slots[i] = CreateSlot(i);
            Clear();
        }

        private HitSlot CreateSlot(int index)
        {
            var slot = new HitSlot();
            var holder = new GameObject("Hit_" + index, typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(transform, false);
            holder.anchorMin = Vector2.zero;
            holder.anchorMax = Vector2.one;
            holder.offsetMin = holder.offsetMax = Vector2.zero;
            slot.ring = CreateGraphic<ArcadeRingGraphic>(holder, "Ring");
            slot.impact = CreateGraphic<ArcadeImpactGraphic>(holder, "Impact");
            slot.shards = CreateGraphic<ArcadeShardGraphic>(holder, "ShellShards");

            var number = new GameObject("Damage", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            number.transform.SetParent(holder, false);
            slot.damage = number.GetComponent<TextMeshProUGUI>();
            slot.damage.alignment = TextAlignmentOptions.Center;
            slot.damage.textWrappingMode = TextWrappingModes.NoWrap;
            slot.damage.raycastTarget = false;
            slot.damage.outlineWidth = .15f;
            slot.damage.outlineColor = new Color32(6,12,9,230);
            slot.damage.overflowMode = TextOverflowModes.Overflow;
            slot.damage.rectTransform.sizeDelta = new Vector2(136f, 62f);
            slot.damage.rectTransform.pivot = new Vector2(.5f, 0f);
            MainLobbyButtonStyle.ApplyFont(slot.damage);
            return slot;
        }

        private static T CreateGraphic<T>(RectTransform parent, string name) where T : Graphic
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T)).GetComponent<T>();
            item.transform.SetParent(parent, false);
            var rect = item.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(2f, 2f);
            item.raycastTarget = false;
            return item;
        }

        private static void UpdateSlot(HitSlot slot, float t)
        {
            float fade = 1f - t;
            float pop = Mathf.Sin(Mathf.Min(1f, t * 5f) * Mathf.PI * .5f);
            float ringSize = Mathf.Lerp(slot.critical ? 30f : 20f, slot.critical ? 104f : 76f, 1f - (1f - t) * (1f - t));
            slot.ring.rectTransform.sizeDelta = new Vector2(ringSize, ringSize);
            slot.ring.Color = slot.critical ? new Color(1f, .48f, .08f, fade * .85f) : new Color(1f, .9f, .58f, fade * .7f);
            slot.ring.SetVerticesDirty();

            float impactSize = Mathf.Lerp(slot.critical ? 76f : 54f, slot.critical ? 28f : 18f, t);
            slot.impact.rectTransform.sizeDelta = new Vector2(impactSize, impactSize);
            slot.impact.rectTransform.localEulerAngles = new Vector3(0f, 0f, slot.seed + t * 60f);
            slot.impact.Color = slot.critical ? new Color(1f, .55f, .14f, fade) : new Color(1f, .97f, .78f, fade * pop);
            slot.impact.SetVerticesDirty();

            if (slot.destroyed)
            {
                float shardSize = Mathf.Lerp(34f, 122f, t);
                slot.shards.rectTransform.sizeDelta = new Vector2(shardSize, shardSize);
                slot.shards.rectTransform.localEulerAngles = new Vector3(0f, 0f, slot.seed * .35f + t * 85f);
                slot.shards.Color = new Color(.86f, .89f, .62f, fade * fade * .9f);
                slot.shards.SetVerticesDirty();
            }

            slot.damage.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Min(slot.riseLimit,Mathf.Lerp(16f, slot.critical ? 86f : 68f, t)));
            var numberColor = slot.critical ? new Color(1f, .63f, .18f, fade) : new Color(1f, .93f, .76f, fade);
            slot.damage.color = numberColor;
            float scale = (slot.critical ? 1.18f : 1f) * Mathf.Lerp(.78f, 1f, pop);
            slot.damage.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        private sealed class HitSlot
        {
            internal ArcadeRingGraphic ring;
            internal ArcadeImpactGraphic impact;
            internal ArcadeShardGraphic shards;
            internal TextMeshProUGUI damage;
            internal bool active, critical, destroyed;
            internal float age, duration, seed, riseLimit;
        }
    }

    internal abstract class DLWArcadeMeshGraphic : MaskableGraphic
    {
        internal Color Color { get => color; set => color = value; }
        protected static void Quad(VertexHelper vh, Vector2 center, Vector2 size, Color tint, float angle = 0f)
        {
            float radians = angle * Mathf.Deg2Rad;
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            Vector2 dx = new Vector2(c, s) * (size.x * .5f);
            Vector2 dy = new Vector2(-s, c) * (size.y * .5f);
            int n = vh.currentVertCount;
            vh.AddVert(center - dx - dy, tint, Vector2.zero);
            vh.AddVert(center - dx + dy, tint, Vector2.up);
            vh.AddVert(center + dx + dy, tint, Vector2.one);
            vh.AddVert(center + dx - dy, tint, Vector2.right);
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    internal sealed class ArcadeRingGraphic : DLWArcadeMeshGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float radius = rectTransform.rect.width * .42f;
            float thickness = Mathf.Max(1.5f, radius * .075f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 22.5f * Mathf.Deg2Rad;
                Quad(vh, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, new Vector2(thickness, radius * .42f), color, i * 22.5f + 90f);
            }
        }
    }

    internal sealed class ArcadeImpactGraphic : DLWArcadeMeshGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float size = rectTransform.rect.width;
            Quad(vh, Vector2.zero, new Vector2(size, size * .11f), color, 0f);
            Quad(vh, Vector2.zero, new Vector2(size, size * .11f), color, 90f);
            Quad(vh, Vector2.zero, new Vector2(size * .66f, size * .075f), color, 45f);
            Quad(vh, Vector2.zero, new Vector2(size * .66f, size * .075f), color, -45f);
        }
    }

    internal sealed class ArcadeShardGraphic : DLWArcadeMeshGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float radius = rectTransform.rect.width * .42f;
            for (int i = 0; i < 5; i++)
            {
                float angle = i * 72f + 18f;
                float a = angle * Mathf.Deg2Rad;
                Quad(vh, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, new Vector2(radius * .34f, radius * .13f), color, angle + 24f);
            }
        }
    }
}
