using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWArcadeWeaponKind
    {
        Cannon,
        Laser,
        Plasma,
        Rail,
        Shotgun,
        Flame,
        Tesla,
        Missile,
        Cryo,
        Ricochet,
        Acid,
        Ion,
        Gravity,
        Mortar,
        Sonic,
        Drone
    }

    internal readonly struct DLWArcadeWeaponSpec
    {
        internal readonly float Cooldown;
        internal readonly float Damage;
        internal readonly float Speed;
        internal readonly float Range;
        internal readonly int Projectiles;
        internal readonly int Pierce;
        internal readonly float Spread;
        internal readonly float Splash;
        internal readonly float Slow;

        internal DLWArcadeWeaponSpec(float cooldown, float damage, float speed, float range,
            int projectiles = 1, int pierce = 0, float spread = 0f, float splash = 0f, float slow = 0f)
        {
            Cooldown = cooldown;
            Damage = damage;
            Speed = speed;
            Range = range;
            Projectiles = projectiles;
            Pierce = pierce;
            Spread = spread;
            Splash = splash;
            Slow = slow;
        }
    }

    /// <summary>Code-native weapon catalog and the matching evolving player-ship silhouette.</summary>
    internal static class DLWCorrosionArcadeWeapons
    {
        internal const int Count = 16;
        internal const int MaxAdditional = 4;

        private static readonly DLWArcadeWeaponSpec[] Specs =
        {
            new DLWArcadeWeaponSpec(.24f, 10f, 1.15f, .80f),
            new DLWArcadeWeaponSpec(.38f, 14f, 3.00f, 1.00f, pierce: 2),
            new DLWArcadeWeaponSpec(.70f, 22f,  .80f,  .70f, splash: .065f),
            new DLWArcadeWeaponSpec(.85f, 32f, 3.50f, 1.10f, pierce: 4),
            new DLWArcadeWeaponSpec(.65f, 12f, 1.30f,  .40f, projectiles: 5, spread: .18f),
            new DLWArcadeWeaponSpec(.09f,  6f,  .80f,  .24f, pierce: 3),
            new DLWArcadeWeaponSpec(.65f, 14f, 1.70f,  .75f, splash: .05f),
            new DLWArcadeWeaponSpec(.95f, 28f,  .70f, 1.10f, splash: .08f),
            new DLWArcadeWeaponSpec(.55f,  7f, 1.00f,  .75f, slow: .25f),
            new DLWArcadeWeaponSpec(.42f,  9f, 1.40f, 1.80f, pierce: 1),
            new DLWArcadeWeaponSpec(.45f,  6f, 1.00f,  .60f),
            new DLWArcadeWeaponSpec(.70f, 12f, 2.00f,  .90f, pierce: 2),
            new DLWArcadeWeaponSpec(1.40f, 8f,  .65f,  .90f, splash: .10f, slow: .40f),
            new DLWArcadeWeaponSpec(1.20f,45f,  .65f,  .80f, splash: .10f),
            new DLWArcadeWeaponSpec(.70f, 18f,  .90f,  .30f, pierce: 5, spread: .60f),
            new DLWArcadeWeaponSpec(.65f,  8f, 1.40f,  .95f)
        };

        private static readonly string[] NameKeys =
        {
            "dlw.worm.weapon.cannon",
            "dlw.worm.weapon.laser",
            "dlw.worm.weapon.plasma",
            "dlw.worm.weapon.rail",
            "dlw.worm.weapon.shotgun",
            "dlw.worm.weapon.flame",
            "dlw.worm.weapon.tesla",
            "dlw.worm.weapon.missile",
            "dlw.worm.weapon.cryo",
            "dlw.worm.weapon.ricochet",
            "dlw.worm.weapon.acid",
            "dlw.worm.weapon.ion",
            "dlw.worm.weapon.gravity",
            "dlw.worm.weapon.mortar",
            "dlw.worm.weapon.sonic",
            "dlw.worm.weapon.drone"
        };

        internal static DLWArcadeWeaponSpec Get(DLWArcadeWeaponKind kind)
        {
            int index = Mathf.Clamp((int)kind, 0, Count - 1);
            return Specs[index];
        }

        internal static string NameKey(DLWArcadeWeaponKind kind)
        {
            int index = Mathf.Clamp((int)kind, 0, Count - 1);
            return NameKeys[index];
        }

        internal static DLWArcadeShipGraphic AttachShip(RectTransform cannon)
        {
            if (cannon == null) return null;
            var existing = cannon.GetComponentInChildren<DLWArcadeShipGraphic>(true);
            if (existing != null) return existing;

            var root = new GameObject("EvolvingShipGraphic", typeof(RectTransform),
                typeof(CanvasRenderer), typeof(DLWArcadeShipGraphic));
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(cannon, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-12f, -16f);
            rect.offsetMax = new Vector2(12f, 20f);
            var graphic = root.GetComponent<DLWArcadeShipGraphic>();
            graphic.raycastTarget = false;
            graphic.SetLoadout(null);
            return graphic;
        }
    }

    /// <summary>Top-view bronze/teal ship whose hardpoints describe the active weapon build.</summary>
    internal sealed class DLWArcadeShipGraphic : MaskableGraphic
    {
        private static readonly Vector2[] Hardpoints =
        {
            new Vector2(-.31f, .05f), new Vector2(.31f, .05f),
            new Vector2(-.23f, -.25f), new Vector2(.23f, -.25f)
        };

        private readonly int[] levels = new int[DLWCorrosionArcadeWeapons.Count];
        private readonly int[] mountOrder = { -1, -1, -1, -1 };
        private bool loadoutInitialized;
        private int animatingSlot = -1, animatingStage;
        private float animationStarted;
        private const float AssemblyDuration = .70f;
        private DLWCorrosionShipArt nativeArt;
        private bool hasNativeArt;

        private void SyncNativeArt()
        {
            if (nativeArt == null) nativeArt = gameObject.GetComponent<DLWCorrosionShipArt>() ?? gameObject.AddComponent<DLWCorrosionShipArt>();
            float progress = animatingSlot >= 0
                ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - animationStarted) / AssemblyDuration)) : 1f;
            hasNativeArt = nativeArt.UpdateVisual(levels, mountOrder, animatingSlot, animatingStage, progress);
        }

        internal void SetLoadout(int[] source)
        {
            if (source == null)
            {
                for (int i = 0; i < levels.Length; i++) levels[i] = 0;
                for (int i = 0; i < mountOrder.Length; i++) mountOrder[i] = -1;
                levels[0] = 1;
                loadoutInitialized = false;
                animatingSlot = -1;
                SyncNativeArt();
                SetVerticesDirty();
                return;
            }

            // Vacated slots remain holes until the next new type arrives; surviving modules never move.
            for (int slot = 0; slot < mountOrder.Length; slot++)
            {
                int kind = mountOrder[slot];
                if (kind > 0 && (kind >= source.Length || source[kind] <= 0)) mountOrder[slot] = -1;
            }
            int addedSlot = -1;
            for (int kind = 1; kind < levels.Length; kind++)
            {
                bool present = kind < source.Length && source[kind] > 0;
                if (!present || ContainsMount(kind)) continue;
                int empty = FirstEmptyMount();
                if (empty < 0) break;
                mountOrder[empty] = kind;
                if (loadoutInitialized && levels[kind] <= 0) addedSlot = empty;
            }
            for (int i = 0; i < levels.Length; i++)
                levels[i] = i < source.Length ? Mathf.Clamp(source[i], 0, 5) : 0;
            levels[(int)DLWArcadeWeaponKind.Cannon] = Mathf.Max(1, levels[(int)DLWArcadeWeaponKind.Cannon]);
            if (addedSlot >= 0)
            {
                animatingSlot = addedSlot;
                animatingStage = InstalledCount();
                animationStarted = Time.unscaledTime;
            }
            else if (!loadoutInitialized) animatingSlot = -1;
            loadoutInitialized = true;
            SyncNativeArt();
            SetVerticesDirty();
        }

        private bool ContainsMount(int kind)
        {
            for (int i = 0; i < mountOrder.Length; i++) if (mountOrder[i] == kind) return true;
            return false;
        }

        private int FirstEmptyMount()
        {
            for (int i = 0; i < mountOrder.Length; i++) if (mountOrder[i] < 0) return i;
            return -1;
        }

        private int InstalledCount()
        {
            int count = 0;
            for (int i = 0; i < mountOrder.Length; i++) if (mountOrder[i] > 0) count++;
            return count;
        }

        private void Update()
        {
            SyncNativeArt();
            if (animatingSlot < 0) return;
            if (Time.unscaledTime - animationStarted >= AssemblyDuration) animatingSlot = -1;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (hasNativeArt) return;
            Rect rect = rectTransform.rect;
            float unit = Mathf.Max(1f, Mathf.Min(rect.width / 1.05f, rect.height));
            Vector2 center = rect.center;
            float alpha = color.a;

            Color bronzeDark = new Color(.19f, .12f, .075f, alpha);
            Color bronze = new Color(.59f, .36f, .17f, alpha);
            Color bronzeLight = new Color(.88f, .62f, .29f, alpha);
            Color tealDark = new Color(.025f, .20f, .22f, alpha);
            Color teal = new Color(.08f, .62f, .62f, alpha);
            Color tealLight = new Color(.50f, 1f, .92f, alpha);

            Vector2[] hull =
            {
                P(center, unit, 0f, .49f), P(center, unit, .10f, .35f),
                P(center, unit, .17f, .13f), P(center, unit, .43f, -.18f),
                P(center, unit, .34f, -.43f), P(center, unit, .12f, -.34f),
                P(center, unit, 0f, -.48f), P(center, unit, -.12f, -.34f),
                P(center, unit, -.34f, -.43f), P(center, unit, -.43f, -.18f),
                P(center, unit, -.17f, .13f), P(center, unit, -.10f, .35f)
            };
            Polygon(vh, center, hull, bronzeDark);

            Vector2[] wings =
            {
                P(center, unit, 0f, .42f), P(center, unit, .13f, .10f),
                P(center, unit, .36f, -.20f), P(center, unit, .27f, -.33f),
                P(center, unit, .08f, -.25f), P(center, unit, 0f, -.41f),
                P(center, unit, -.08f, -.25f), P(center, unit, -.27f, -.33f),
                P(center, unit, -.36f, -.20f), P(center, unit, -.13f, .10f)
            };
            Polygon(vh, center, wings, bronze);
            Triangle(vh, P(center, unit, 0f, .43f), P(center, unit, .11f, -.22f),
                P(center, unit, -.11f, -.22f), tealDark);
            Triangle(vh, P(center, unit, 0f, .38f), P(center, unit, .065f, -.16f),
                P(center, unit, -.065f, -.16f), teal);
            Quad(vh, P(center, unit, 0f, -.30f), new Vector2(.15f, .19f) * unit, bronzeDark);
            Circle(vh, P(center, unit, 0f, .10f), .078f * unit, 12, tealLight);
            Circle(vh, P(center, unit, 0f, .10f), .047f * unit, 12, tealDark);

            // Engine lights remain visible even with four maximum-rank hardpoints.
            Engine(vh, P(center, unit, -.10f, -.39f), unit, teal, tealLight);
            Engine(vh, P(center, unit, .10f, -.39f), unit, teal, tealLight);
            Stroke(vh, P(center, unit, -.34f, -.39f), P(center, unit, -.13f, -.25f), .014f * unit, bronzeLight);
            Stroke(vh, P(center, unit, .34f, -.39f), P(center, unit, .13f, -.25f), .014f * unit, bronzeLight);

            int installed = InstalledCount();
            float assembly = animatingSlot >= 0
                ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - animationStarted) / AssemblyDuration)) : 1f;
            DrawHullEvolution(vh, center, unit, installed, animatingStage, assembly,
                bronzeDark, bronze, bronzeLight, teal, tealLight);

            DrawMount(vh, center + new Vector2(0f, .31f * unit), .16f * unit,
                DLWArcadeWeaponKind.Cannon, levels[0], bronzeDark, bronzeLight, tealLight);

            for (int slot = 0; slot < mountOrder.Length; slot++)
            {
                int kind = mountOrder[slot];
                if (kind <= 0 || levels[kind] <= 0) continue;
                float t = slot == animatingSlot ? assembly : 1f;
                Vector2 target = center + Hardpoints[slot] * unit;
                Vector2 mountCenter = Vector2.Lerp(center + new Vector2(0f, -.58f * unit), target, t);
                Color connector = Fade(bronzeLight, t);
                Vector2 hullSocket = center + new Vector2(0f, -.04f * unit);
                Stroke(vh, mountCenter, hullSocket, .045f * unit, Fade(bronzeDark,t));
                Stroke(vh, mountCenter, hullSocket, .028f * unit, Fade(bronze,t));
                Stroke(vh, mountCenter, hullSocket, .008f * unit, connector);
                Circle(vh,mountCenter,.067f*unit,12,Fade(bronzeDark,t));
                DrawMount(vh, mountCenter, .15f * unit * Mathf.Lerp(.42f, 1f, t),
                    (DLWArcadeWeaponKind)kind, levels[kind], Fade(bronzeDark, t),
                    Fade(WeaponColor((DLWArcadeWeaponKind)kind, alpha), t), Fade(tealLight, t));
            }
        }

        private static void DrawHullEvolution(VertexHelper vh, Vector2 center, float unit, int stage,
            int animatingStage, float assembly, Color dark, Color bronze, Color light, Color teal, Color core)
        {
            for (int current = 1; current <= stage; current++)
            {
                float t = current == animatingStage ? assembly : 1f;
                Color a = Fade(bronze, t), b = Fade(light, t), c = Fade(teal, t), d = Fade(core, t);
                if (current == 1)
                {
                    Triangle(vh, P(center, unit, -.43f, -.18f), P(center, unit, -.55f * t, -.30f), P(center, unit, -.32f, -.38f), a);
                    Triangle(vh, P(center, unit, .43f, -.18f), P(center, unit, .55f * t, -.30f), P(center, unit, .32f, -.38f), a);
                    Stroke(vh, P(center, unit, -.51f * t, -.29f), P(center, unit, -.35f, -.22f), .018f * unit, b);
                    Stroke(vh, P(center, unit, .51f * t, -.29f), P(center, unit, .35f, -.22f), .018f * unit, b);
                }
                else if (current == 2)
                {
                    Quad(vh, P(center, unit, -.20f, -.05f), new Vector2(.11f * t, .30f) * unit, a, -18f);
                    Quad(vh, P(center, unit, .20f, -.05f), new Vector2(.11f * t, .30f) * unit, a, 18f);
                    Stroke(vh, P(center, unit, -.25f, .08f), P(center, unit, -.16f, -.19f), .018f * unit, b);
                    Stroke(vh, P(center, unit, .25f, .08f), P(center, unit, .16f, -.19f), .018f * unit, b);
                }
                else if (current == 3)
                {
                    Engine(vh, P(center, unit, -.27f, -.34f), unit * t, c, d);
                    Engine(vh, P(center, unit, .27f, -.34f), unit * t, c, d);
                }
                else if (current == 4)
                {
                    Ring(vh, P(center, unit, 0f, -.31f), .13f * unit * t, .032f * unit, 18, c);
                    Circle(vh, P(center, unit, 0f, -.31f), .055f * unit * t, 12, d);
                    Stroke(vh, P(center, unit, -.13f, -.31f), P(center, unit, .13f, -.31f), .014f * unit, b);
                }
            }
        }

        private static Color Fade(Color color, float alpha)
        {
            color.a *= Mathf.Clamp01(alpha);
            return color;
        }

        private static void Engine(VertexHelper vh, Vector2 at, float unit, Color glow, Color core)
        {
            Triangle(vh, at + Vector2.down * .11f * unit, at + new Vector2(-.045f, .04f) * unit,
                at + new Vector2(.045f, .04f) * unit, new Color(glow.r, glow.g, glow.b, glow.a * .45f));
            Quad(vh, at, new Vector2(.075f, .055f) * unit, core);
        }

        internal static void DrawMount(VertexHelper vh, Vector2 at, float size, DLWArcadeWeaponKind kind,
            int rank, Color plate, Color accent, Color core)
        {
            rank = Mathf.Clamp(rank, 1, 5);
            Circle(vh, at, size * .38f, 10, plate);
            if (rank >= 3) Ring(vh, at, size * .47f, size * .07f, 14, accent);
            if (rank >= 5) Ring(vh, at, size * .60f, size * .045f, 18, new Color(core.r, core.g, core.b, core.a * .78f));

            switch (kind)
            {
                case DLWArcadeWeaponKind.Cannon:
                    Barrel(vh, at, size, rank >= 3 ? 2 : 1, .17f, accent, core);
                    if (rank >= 5) Quad(vh, at + Vector2.up * size * .55f, new Vector2(size * .58f, size * .12f), core);
                    break;
                case DLWArcadeWeaponKind.Laser:
                    Quad(vh, at + Vector2.up * size * .40f, new Vector2(size * .17f, size * 1.12f), accent);
                    Triangle(vh, at + Vector2.up * size * 1.03f, at + new Vector2(-.20f, .69f) * size,
                        at + new Vector2(.20f, .69f) * size, core);
                    if (rank >= 3) Stroke(vh, at + Vector2.up * size * .27f, at + Vector2.up * size * 1.12f, size * .045f, core);
                    break;
                case DLWArcadeWeaponKind.Plasma:
                    Circle(vh, at + Vector2.up * size * .43f, size * .31f, 12, accent);
                    Circle(vh, at + Vector2.up * size * .43f, size * .13f, 10, core);
                    Ring(vh, at + Vector2.up * size * .43f, size * (rank >= 3 ? .43f : .36f), size * .055f, 14, core);
                    break;
                case DLWArcadeWeaponKind.Rail:
                    Quad(vh, at + new Vector2(-.22f, .43f) * size, new Vector2(size * .11f, size * 1.18f), accent);
                    Quad(vh, at + new Vector2(.22f, .43f) * size, new Vector2(size * .11f, size * 1.18f), accent);
                    for (int i = 0; i < (rank >= 5 ? 4 : 2); i++)
                        Quad(vh, at + Vector2.up * size * (.12f + i * .25f), new Vector2(size * .52f, size * .07f), core);
                    break;
                case DLWArcadeWeaponKind.Shotgun:
                    FanBarrels(vh, at, size, rank >= 5 ? 5 : rank >= 3 ? 4 : 3, accent);
                    break;
                case DLWArcadeWeaponKind.Flame:
                    Quad(vh, at + Vector2.up * size * .34f, new Vector2(size * .37f, size * .62f), accent);
                    Triangle(vh, at + Vector2.up * size * 1.14f, at + new Vector2(-.31f, .60f) * size,
                        at + new Vector2(.31f, .60f) * size, core);
                    Triangle(vh, at + Vector2.up * size * .96f, at + new Vector2(-.13f, .62f) * size,
                        at + new Vector2(.13f, .62f) * size, accent);
                    break;
                case DLWArcadeWeaponKind.Tesla:
                    Stroke(vh, at + new Vector2(-.28f, .08f) * size, at + new Vector2(.12f, .38f) * size, size * .10f, accent);
                    Stroke(vh, at + new Vector2(.12f, .38f) * size, at + new Vector2(-.10f, .63f) * size, size * .10f, core);
                    Stroke(vh, at + new Vector2(-.10f, .63f) * size, at + new Vector2(.28f, .98f) * size, size * .10f, accent);
                    if (rank >= 3) Circle(vh, at + Vector2.up * size * .30f, size * .16f, 9, core);
                    break;
                case DLWArcadeWeaponKind.Missile:
                    Quad(vh, at + Vector2.up * size * .38f, new Vector2(size * .30f, size * .82f), accent);
                    Triangle(vh, at + Vector2.up * size * 1.04f, at + new Vector2(-.16f, .72f) * size,
                        at + new Vector2(.16f, .72f) * size, core);
                    Triangle(vh, at + new Vector2(-.28f, .05f) * size, at + new Vector2(-.14f, .45f) * size,
                        at + new Vector2(-.14f, .08f) * size, accent);
                    Triangle(vh, at + new Vector2(.28f, .05f) * size, at + new Vector2(.14f, .45f) * size,
                        at + new Vector2(.14f, .08f) * size, accent);
                    if (rank >= 5) Quad(vh, at + Vector2.up * size * .42f, new Vector2(size * .08f, size * .42f), core);
                    break;
                case DLWArcadeWeaponKind.Cryo:
                    for (int i = 0; i < 3; i++)
                    {
                        float angle = i * 60f;
                        Vector2 axis = Rotate(Vector2.up * size * .62f, angle);
                        Stroke(vh, at - axis, at + axis, size * .075f, i == 1 ? core : accent);
                    }
                    Circle(vh, at, size * (rank >= 3 ? .16f : .11f), 8, core);
                    break;
                case DLWArcadeWeaponKind.Ricochet:
                    Diamond(vh, at + Vector2.up * size * .42f, size * .43f, accent);
                    Stroke(vh, at + new Vector2(-.34f, .18f) * size, at + new Vector2(.22f, .55f) * size, size * .08f, core);
                    Stroke(vh, at + new Vector2(.22f, .55f) * size, at + new Vector2(-.10f, .91f) * size, size * .08f, core);
                    if (rank >= 5) Diamond(vh, at + Vector2.up * size * .42f, size * .20f, core);
                    break;
                case DLWArcadeWeaponKind.Acid:
                    Quad(vh, at + Vector2.up * size * .30f, new Vector2(size * .34f, size * .56f), accent);
                    Circle(vh, at + Vector2.up * size * .68f, size * .23f, 10, core);
                    Triangle(vh, at + Vector2.up * size * 1.10f, at + new Vector2(-.23f, .68f) * size,
                        at + new Vector2(.23f, .68f) * size, accent);
                    if (rank >= 3) Circle(vh, at + new Vector2(.33f, .38f) * size, size * .10f, 8, core);
                    break;
                case DLWArcadeWeaponKind.Ion:
                    Quad(vh, at + new Vector2(-.25f, .40f) * size, new Vector2(size * .12f, size * .82f), accent);
                    Quad(vh, at + new Vector2(.25f, .40f) * size, new Vector2(size * .12f, size * .82f), accent);
                    Stroke(vh, at + new Vector2(-.25f, .74f) * size, at + new Vector2(.25f, .74f) * size, size * .07f, core);
                    Circle(vh, at + Vector2.up * size * .77f, size * .16f, 10, core);
                    if (rank >= 5) Stroke(vh, at + Vector2.up * size * .80f, at + Vector2.up * size * 1.17f, size * .065f, core);
                    break;
                case DLWArcadeWeaponKind.Gravity:
                    Circle(vh, at + Vector2.up * size * .36f, size * .24f, 12, plate);
                    Ring(vh, at + Vector2.up * size * .36f, size * .39f, size * .065f, 16, accent);
                    Ring(vh, at + Vector2.up * size * .36f, size * .55f, size * .045f, 18, core);
                    Diamond(vh, at + Vector2.up * size * .36f, size * .12f, core);
                    if (rank >= 5) Ring(vh, at + Vector2.up * size * .36f, size * .69f, size * .035f, 20, accent);
                    break;
                case DLWArcadeWeaponKind.Mortar:
                    Quad(vh, at + Vector2.up * size * .24f, new Vector2(size * .58f, size * .53f), accent);
                    Circle(vh, at + Vector2.up * size * .58f, size * .33f, 12, plate);
                    Ring(vh, at + Vector2.up * size * .58f, size * .33f, size * .10f, 12, core);
                    Circle(vh, at + Vector2.up * size * .58f, size * .14f, 10, plate);
                    if (rank >= 3) Quad(vh, at + Vector2.up * size * .08f, new Vector2(size * .78f, size * .11f), core);
                    break;
                case DLWArcadeWeaponKind.Sonic:
                    Triangle(vh, at + Vector2.up * size * .92f, at + new Vector2(-.34f, .26f) * size,
                        at + new Vector2(.34f, .26f) * size, accent);
                    for (int i = 0; i < (rank >= 5 ? 3 : 2); i++)
                    {
                        float y = .60f + i * .25f;
                        float half = .22f + i * .13f;
                        Stroke(vh, at + new Vector2(-half, y) * size, at + new Vector2(0f, y + .13f) * size, size * .065f, core);
                        Stroke(vh, at + new Vector2(0f, y + .13f) * size, at + new Vector2(half, y) * size, size * .065f, core);
                    }
                    break;
                case DLWArcadeWeaponKind.Drone:
                    Ring(vh, at + Vector2.up * size * .35f, size * .53f, size * .055f, 18, accent);
                    Diamond(vh, at + Vector2.up * size * .35f, size * .18f, core);
                    DroneNode(vh, at + new Vector2(-.48f, .35f) * size, size, accent, core);
                    DroneNode(vh, at + new Vector2(.48f, .35f) * size, size, accent, core);
                    if (rank >= 3) DroneNode(vh, at + new Vector2(0f, .88f) * size, size, accent, core);
                    break;
            }
        }

        private static void DroneNode(VertexHelper vh, Vector2 at, float size, Color accent, Color core)
        {
            Diamond(vh, at, size * .17f, accent);
            Circle(vh, at, size * .065f, 8, core);
        }

        private static void Barrel(VertexHelper vh, Vector2 at, float size, int count, float spacing, Color body, Color tip)
        {
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) * .5f) * spacing * size;
                Quad(vh, at + new Vector2(x, .48f * size), new Vector2(.16f, .95f) * size, body);
                Quad(vh, at + new Vector2(x, .94f * size), new Vector2(.22f, .12f) * size, tip);
            }
        }

        private static void FanBarrels(VertexHelper vh, Vector2 at, float size, int count, Color tint)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0f : i / (float)(count - 1) - .5f;
                float angle = -t * 35f;
                Vector2 direction = Rotate(Vector2.up, angle);
                Quad(vh, at + direction * size * .49f, new Vector2(size * .12f, size * .85f), tint, angle);
            }
        }

        internal static Color WeaponColor(DLWArcadeWeaponKind kind, float alpha)
        {
            switch (kind)
            {
                case DLWArcadeWeaponKind.Laser: return new Color(.20f, .88f, 1f, alpha);
                case DLWArcadeWeaponKind.Plasma: return new Color(.88f, .30f, 1f, alpha);
                case DLWArcadeWeaponKind.Rail: return new Color(.95f, .78f, .30f, alpha);
                case DLWArcadeWeaponKind.Shotgun: return new Color(1f, .53f, .20f, alpha);
                case DLWArcadeWeaponKind.Flame: return new Color(1f, .24f, .08f, alpha);
                case DLWArcadeWeaponKind.Tesla: return new Color(.52f, .72f, 1f, alpha);
                case DLWArcadeWeaponKind.Missile: return new Color(.85f, .88f, .76f, alpha);
                case DLWArcadeWeaponKind.Cryo: return new Color(.52f, .96f, 1f, alpha);
                case DLWArcadeWeaponKind.Ricochet: return new Color(.52f, 1f, .43f, alpha);
                case DLWArcadeWeaponKind.Acid: return new Color(.58f, 1f, .16f, alpha);
                case DLWArcadeWeaponKind.Ion: return new Color(.25f, .72f, 1f, alpha);
                case DLWArcadeWeaponKind.Gravity: return new Color(.68f, .35f, 1f, alpha);
                case DLWArcadeWeaponKind.Mortar: return new Color(1f, .68f, .22f, alpha);
                case DLWArcadeWeaponKind.Sonic: return new Color(.24f, 1f, .83f, alpha);
                case DLWArcadeWeaponKind.Drone: return new Color(.94f, .88f, .52f, alpha);
                default: return new Color(.88f, .62f, .29f, alpha);
            }
        }

        private static Vector2 P(Vector2 center, float unit, float x, float y) => center + new Vector2(x, y) * unit;
        private static Vector2 Rotate(Vector2 value, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return new Vector2(value.x * c - value.y * s, value.x * s + value.y * c);
        }

        private static void Polygon(VertexHelper vh, Vector2 center, Vector2[] points, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < points.Length; i++) vh.AddVert(points[i], tint, Vector2.zero);
            for (int i = 0; i < points.Length; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
        }

        private static void Circle(VertexHelper vh, Vector2 center, float radius, int segments, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                vh.AddVert(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, tint, Vector2.zero);
            }
            for (int i = 0; i < segments; i++)
                vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }

        private static void Ring(VertexHelper vh, Vector2 center, float radius, float width, int segments, Color tint)
        {
            float inner = Mathf.Max(0f, radius - width);
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments, b = Mathf.PI * 2f * (i + 1) / segments;
                Vector2 aa = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Vector2 bb = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int start = vh.currentVertCount;
                vh.AddVert(center + aa * radius, tint, Vector2.zero);
                vh.AddVert(center + bb * radius, tint, Vector2.zero);
                vh.AddVert(center + bb * inner, tint, Vector2.zero);
                vh.AddVert(center + aa * inner, tint, Vector2.zero);
                vh.AddTriangle(start, start + 1, start + 2);
                vh.AddTriangle(start, start + 2, start + 3);
            }
        }

        private static void Stroke(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < .000001f) return;
            Vector2 n = new Vector2(-delta.y, delta.x).normalized * width * .5f;
            int start = vh.currentVertCount;
            vh.AddVert(a - n, tint, Vector2.zero); vh.AddVert(a + n, tint, Vector2.zero);
            vh.AddVert(b + n, tint, Vector2.zero); vh.AddVert(b - n, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Quad(VertexHelper vh, Vector2 center, Vector2 size, Color tint, float angle = 0f)
        {
            Vector2 x = Rotate(Vector2.right * size.x * .5f, angle);
            Vector2 y = Rotate(Vector2.up * size.y * .5f, angle);
            int start = vh.currentVertCount;
            vh.AddVert(center - x - y, tint, Vector2.zero); vh.AddVert(center - x + y, tint, Vector2.zero);
            vh.AddVert(center + x + y, tint, Vector2.zero); vh.AddVert(center + x - y, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2); vh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a, tint, Vector2.zero); vh.AddVert(b, tint, Vector2.zero); vh.AddVert(c, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
        }

        private static void Diamond(VertexHelper vh, Vector2 center, float size, Color tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(center + Vector2.up * size, tint, Vector2.zero);
            vh.AddVert(center + Vector2.right * size, tint, Vector2.zero);
            vh.AddVert(center + Vector2.down * size, tint, Vector2.zero);
            vh.AddVert(center + Vector2.left * size, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }

    /// <summary>Card-sized rendering of the same authored mount geometry used on the evolving ship.</summary>
    internal sealed class DLWArcadeWeaponIcon : MaskableGraphic
    {
        private DLWArcadeWeaponKind kind;
        private int rank = 1;
        public override Texture mainTexture
        {
            get
            {
                var sprite = DLWCorrosionShipArt.LoadWeaponPortrait(kind, rank);
                return sprite != null ? sprite.texture : base.mainTexture;
            }
        }

        internal static DLWArcadeWeaponIcon Attach(RectTransform parent, DLWArcadeWeaponKind kind, int rank)
        {
            if (parent == null) return null;
            var icon = parent.GetComponentInChildren<DLWArcadeWeaponIcon>(true);
            if (icon == null)
            {
                var root = new GameObject("WeaponMountIcon", typeof(RectTransform),
                    typeof(CanvasRenderer), typeof(DLWArcadeWeaponIcon));
                var rect = root.GetComponent<RectTransform>();
                rect.SetParent(parent, false);
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
                icon = root.GetComponent<DLWArcadeWeaponIcon>();
                icon.raycastTarget = false;
            }
            icon.SetWeapon(kind, rank);
            return icon;
        }

        internal void SetWeapon(DLWArcadeWeaponKind weaponKind, int weaponRank)
        {
            kind = weaponKind;
            rank = Mathf.Clamp(weaponRank, 1, 5);
            SetMaterialDirty();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            var sprite = DLWCorrosionShipArt.LoadWeaponPortrait(kind, rank);
            if (sprite != null)
            {
                float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
                float height = Mathf.Min(rect.height, rect.width / aspect);
                Vector2 half = new Vector2(height * aspect, height) * .5f;
                var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                vh.AddVert(rect.center - half, color, new Vector2(uv.x, uv.y));
                vh.AddVert(rect.center + new Vector2(-half.x, half.y), color, new Vector2(uv.x, uv.w));
                vh.AddVert(rect.center + half, color, new Vector2(uv.z, uv.w));
                vh.AddVert(rect.center + new Vector2(half.x, -half.y), color, new Vector2(uv.z, uv.y));
                vh.AddTriangle(0, 1, 2); vh.AddTriangle(0, 2, 3);
                return;
            }
            float size = Mathf.Max(1f, Mathf.Min(rect.width, rect.height) * .43f);
            float alpha = color.a;
            Color plate = new Color(.16f, .10f, .065f, alpha);
            Color core = new Color(.62f, 1f, .93f, alpha);
            DLWArcadeShipGraphic.DrawMount(vh, rect.center - Vector2.up * size * .13f, size,
                kind, rank, plate, DLWArcadeShipGraphic.WeaponColor(kind, alpha), core);
        }
    }
}
