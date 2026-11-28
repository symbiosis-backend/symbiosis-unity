using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// A native Imperial defense garrison for ARGUS. This is deliberately separate
    /// from the public patrol-contract outpost: its docks belong to the Imperial
    /// NPC defense force and cannot be assigned to player characters.
    /// </summary>
    internal static class DLWArgusDefenseGarrisonRuntime
    {
        private const string GarrisonResourcePath = "DynastyLegacy/dlw_argus_defense_garrison_v1";
        private static readonly Color Gold = new Color(1f, 0.68f, 0.2f, 1f);

        internal static RectTransform Create(RectTransform worldRoot, string displayName, string runtimePrefix,
            Vector2 position, Vector2 size, Vector2 exteriorDirection, float patrolPhase)
        {
            if (worldRoot == null)
                return null;

            Sprite sprite = LoadSprite(GarrisonResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] ARGUS defense garrison sprite is missing: " +
                               GarrisonResourcePath);
                return null;
            }

            // Keep this name free of the word "patrol": the object editor treats
            // patrol units as moving traffic, while the garrison itself is movable.
            RectTransform root = new GameObject("ArgusDefenseGarrison", typeof(RectTransform))
                .GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = position;
            root.sizeDelta = size;

            Image body = CreateImage(root, "GarrisonBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            Stretch(body.rectTransform);
            // Shared ARGUS manual SVG art, approved for all four logical ARGUS entry nodes.
            if (runtimePrefix == "DLW15" || runtimePrefix == "DLW15N" ||
                runtimePrefix == "DLW24L" || runtimePrefix == "DLW24P")
                DLWArgusGarrisonV18Art.Apply(root, body);

            TMP_Text label = CreateText(root, "GarrisonLabel", displayName);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            label.rectTransform.pivot = new Vector2(0.5f, 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, -12f);
            label.rectTransform.sizeDelta = new Vector2(Mathf.Max(720f, size.x), 38f);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(new Vector2(0f, -6f), new Vector2(size.x * 0.37f, size.y * 0.39f));
            DLWNavigationTarget.Attach(root, displayName, Mathf.Max(size.x, size.y) * 0.55f);

            Vector2 direction = exteriorDirection.sqrMagnitude > 0.001f
                ? exteriorDirection.normalized
                : Vector2.up;
            RectTransform[] launchPoints = new RectTransform[4];
            launchPoints[0] = CreateLaunchPoint(root, runtimePrefix + ".DefenseGarrison.Dock01",
                new Vector2(-size.x * 0.37f, size.y * 0.16f), direction);
            launchPoints[1] = CreateLaunchPoint(root, runtimePrefix + ".DefenseGarrison.Dock02",
                new Vector2(size.x * 0.37f, size.y * 0.16f), direction);
            launchPoints[2] = CreateLaunchPoint(root, runtimePrefix + ".DefenseGarrison.Dock03",
                new Vector2(-size.x * 0.37f, -size.y * 0.14f), direction);
            launchPoints[3] = CreateLaunchPoint(root, runtimePrefix + ".DefenseGarrison.Dock04",
                new Vector2(size.x * 0.37f, -size.y * 0.14f), direction);

            root.gameObject.AddComponent<DLWArgusDefensePatrolController>()
                .Configure(worldRoot, launchPoints, direction, patrolPhase, runtimePrefix, displayName);
            return root;
        }

        private static RectTransform CreateLaunchPoint(RectTransform parent, string spawnId, Vector2 position,
            Vector2 direction)
        {
            RectTransform point = new GameObject("DefenseDock_" + spawnId.Substring(spawnId.Length - 2),
                typeof(RectTransform)).GetComponent<RectTransform>();
            point.SetParent(parent, false);
            point.anchorMin = point.anchorMax = point.pivot = new Vector2(0.5f, 0.5f);
            point.anchoredPosition = position;
            point.sizeDelta = new Vector2(24f, 24f);
            point.gameObject.AddComponent<DLWMilitaryUnitSpawnPoint>().Configure(spawnId, direction);
            return point;
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite != null)
                return sprite;
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            item.transform.SetParent(parent, false);
            Image image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value)
        {
            GameObject item = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            item.transform.SetParent(parent, false);
            TextMeshProUGUI text = item.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = 13f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = new Color(Gold.r, Gold.g, Gold.b, 0.92f);
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    /// <summary>
    /// Deterministic local combat patrol. Its position is derived from the
    /// shared Imperial clock, so clients see the same continuous route and patrols
    /// keep advancing while a sector is not loaded. The route is evaluated relative
    /// to the garrison every frame, therefore moving/rotating the garrison also moves
    /// its docks and the whole patrol route.
    /// </summary>
    [DisallowMultipleComponent]
    internal sealed class DLWArgusDefensePatrolController : MonoBehaviour
    {
        private const string DefenderResourcePath = "DynastyLegacy/dlw_argus_defender_v1";
        private const float CycleSeconds = 96f;
        private const int WingsPerSector = 3;
        private const int ShipsPerWing = 3;
        private const int FirstArgusShipId = 500;
        private static readonly string[] WingNames = { "БАСТИОН", "НЕУСЫПНЫЙ", "РУБЕЖ" };
        private static readonly Vector2[] FormationOffsets =
        {
            new Vector2(0f, 72f),
            new Vector2(-86f, -66f),
            new Vector2(86f, -66f)
        };

        private sealed class DefenderShip
        {
            internal RectTransform Root;
            internal DLWArgusDefenseShipEntity Entity;
            internal int WingIndex;
            internal int FormationIndex;
        }

        private RectTransform worldRoot;
        private RectTransform garrisonRoot;
        private RectTransform patrolLayer;
        private RectTransform[] launchPoints;
        private Vector2 exteriorDirection;
        private float sectorPhase;
        private int sectorIndex;
        private string sectorName;
        private DefenderShip[] defenders;

        internal void Configure(RectTransform world, RectTransform[] docks, Vector2 launchDirection,
            float patrolPhase, string runtimePrefix, string displayName)
        {
            worldRoot = world;
            garrisonRoot = transform as RectTransform;
            launchPoints = docks;
            exteriorDirection = launchDirection.sqrMagnitude > 0.001f
                ? launchDirection.normalized
                : Vector2.up;
            sectorPhase = patrolPhase;
            sectorIndex = ResolveSectorIndex(runtimePrefix);
            sectorName = ResolveSectorName(displayName, sectorIndex);
            BuildPatrol();
        }

        private void BuildPatrol()
        {
            if (worldRoot == null || garrisonRoot == null || launchPoints == null || launchPoints.Length < 3)
                return;

            Sprite sprite = LoadSprite(DefenderResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] ARGUS defender sprite is missing: " + DefenderResourcePath);
                return;
            }

            patrolLayer = new GameObject("ArgusNativeDefensePatrol", typeof(RectTransform))
                .GetComponent<RectTransform>();
            patrolLayer.SetParent(worldRoot, false);
            Stretch(patrolLayer);
            patrolLayer.SetSiblingIndex(garrisonRoot.GetSiblingIndex());

            defenders = new DefenderShip[WingsPerSector * ShipsPerWing];
            for (int wing = 0; wing < WingsPerSector; wing++)
            {
                for (int slot = 0; slot < ShipsPerWing; slot++)
                {
                    int localIndex = wing * ShipsPerWing + slot;
                    int shipId = FirstArgusShipId + sectorIndex * defenders.Length + localIndex;
                    defenders[localIndex] = CreateDefender(sprite, shipId, wing, slot);
                }
            }
            UpdatePatrol();
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(resourcePath);
            if (sprite != null)
                return sprite;
            Sprite[] sprites = global::DownloadedResources.LoadAll<Sprite>(resourcePath);
            return sprites != null && sprites.Length > 0 ? sprites[0] : null;
        }

        private DefenderShip CreateDefender(Sprite sprite, int shipId, int wingIndex, int formationIndex)
        {
            string callsign = WingNames[wingIndex] + "-" + (formationIndex + 1);
            RectTransform root = new GameObject("ArgusPatrol_" + sectorIndex + "_" + callsign,
                typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(patrolLayer, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(108f, 108f);

            Image body = new GameObject("DefenderBody", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            body.transform.SetParent(root, false);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            CanvasGroup group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.blocksRaycasts = true;
            group.interactable = true;

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(34f, 46f));

            RectTransform healthRoot = CreateHealthBar(root, out RectTransform healthFill);
            DLWArgusDefenseShipEntity entity = root.gameObject.AddComponent<DLWArgusDefenseShipEntity>();
            entity.Configure(shipId, root, body, obstacle, healthRoot, healthFill, WingNames[wingIndex],
                callsign, sectorName, formationIndex == 0);

            return new DefenderShip
            {
                Root = root,
                Entity = entity,
                WingIndex = wingIndex,
                FormationIndex = formationIndex
            };
        }

        private void LateUpdate()
        {
            UpdatePatrol();
        }

        private void UpdatePatrol()
        {
            if (defenders == null || garrisonRoot == null || worldRoot == null)
                return;

            float utc = (float)(DLWImperialWorldClock.UtcNowSeconds % 100000d);
            for (int i = 0; i < defenders.Length; i++)
            {
                DefenderShip defender = defenders[i];
                if (defender == null || defender.Root == null || defender.Entity == null)
                    continue;

                float wingPhase = defender.WingIndex / (float)WingsPerSector;
                float cycle = Mathf.Repeat(utc / CycleSeconds + sectorPhase + wingPhase, 1f);
                EvaluatePerimeterPose(cycle, out Vector2 wingPosition, out Vector2 localDirection);

                Vector2 forward = localDirection.sqrMagnitude > 0.001f
                    ? localDirection.normalized
                    : exteriorDirection;
                Vector2 right = new Vector2(forward.y, -forward.x);
                Vector2 offset = FormationOffsets[defender.FormationIndex];
                Vector2 localPosition = wingPosition + right * offset.x + forward * offset.y;

                defender.Entity.SetFormationPose(localPosition, localDirection, Time.unscaledDeltaTime);
            }
        }

        private static void EvaluatePerimeterPose(float cycle, out Vector2 position, out Vector2 direction)
        {
            float theta = cycle * Mathf.PI * 2f;
            Vector2 radius = DLWOrbitalSceneLayout.WorldHalfSize - new Vector2(720f, 620f);
            position = new Vector2(Mathf.Cos(theta) * radius.x, Mathf.Sin(theta) * radius.y);
            direction = new Vector2(-Mathf.Sin(theta) * radius.x, Mathf.Cos(theta) * radius.y);
        }

        private static int ResolveSectorIndex(string runtimePrefix)
        {
            string value = (runtimePrefix ?? string.Empty).ToUpperInvariant();
            if (value.Contains("24L")) return 2;
            if (value.Contains("24P")) return 3;
            if (value.Contains("15N") || value.Contains("15C")) return 1;
            return 0;
        }

        private static string ResolveSectorName(string displayName, int index)
        {
            return index == 0 ? "ARGUS PRIME" : index == 1 ? "ARGUS CRYO" :
                index == 2 ? "ARGUS VITA" : "ARGUS FERRUM";
        }

        private static RectTransform CreateHealthBar(RectTransform parent, out RectTransform fill)
        {
            Image background = new GameObject("HealthBar", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            background.transform.SetParent(parent, false);
            background.color = new Color(0.05f, 0.01f, 0.01f, 0.92f);
            background.raycastTarget = false;
            RectTransform root = background.rectTransform;
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -7f);
            root.sizeDelta = new Vector2(92f, 9f);
            Image bar = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(Image)).GetComponent<Image>();
            bar.transform.SetParent(root, false);
            bar.color = new Color(0.22f, 0.95f, 0.42f, 1f);
            bar.raycastTarget = false;
            fill = bar.rectTransform;
            Stretch(fill);
            root.gameObject.SetActive(false);
            return root;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWArgusDefenseShipEntity : MonoBehaviour, IDLWCombatTarget
    {
        internal const float ArgusMaximumHealth = 480f;
        private int shipId;
        private RectTransform root;
        private Image body;
        private DLWOrbitalObstacle obstacle;
        private RectTransform healthBar;
        private RectTransform healthFill;
        private float heading;
        private float damageFlash;
        private bool initialized;

        public int CombatEntityId => 24000 + shipId;
        public float CurrentHealth => DLWImperialPatrolRuntimeState.GetHealth(shipId);
        public float MaximumHealth => ArgusMaximumHealth;
        public bool IsDestroyed => CurrentHealth <= 0f;

        internal void Configure(int id, RectTransform shipRoot, Image shipBody, DLWOrbitalObstacle shipObstacle,
            RectTransform bar, RectTransform fill, string wingName, string callsign, string sectorName,
            bool leader)
        {
            shipId = id;
            root = shipRoot;
            body = shipBody;
            obstacle = shipObstacle;
            healthBar = bar;
            healthFill = fill;
            string role = leader ? "ВЕДУЩИЙ ЗВЕНА" : "ВЕДОМЫЙ";
            string description = "Лёгкий имперский патрульный корвет ИПК-1 «Страж». " +
                "Серия создана после учреждения оборонительного периметра ARGUS для постоянного дозора, " +
                "сопровождения караванов и первого перехвата нарушителей. Борт " + callsign +
                " несёт службу в секторе " + sectorName + ".";
            DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                "argus-patrol-" + shipId, "ИПК-1 «СТРАЖ» · " + callsign,
                "ЗВЕНО «" + wingName + "» · " + role, new Vector2(176f, 176f), null,
                "ИПК-1 «СТРАЖ»", description);
            DLWImperialPatrolRuntimeState.GetHealth(shipId);
            DLWCombatTargetRegistry.Register(this);
        }

        internal void SetFormationPose(Vector2 targetPosition, Vector2 direction, float deltaTime)
        {
            if (root == null) return;
            if (!IsDestroyed && !root.gameObject.activeSelf) root.gameObject.SetActive(true);
            if (!initialized)
            {
                root.anchoredPosition = targetPosition;
                initialized = true;
            }
            else
            {
                float blend = 1f - Mathf.Exp(-Mathf.Max(0f, deltaTime) * 12f);
                root.anchoredPosition = Vector2.Lerp(root.anchoredPosition, targetPosition, blend);
            }
            if (direction.sqrMagnitude > 0.001f)
            {
                float desired = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
                heading = Mathf.MoveTowardsAngle(heading, desired, 210f * Mathf.Max(0f, deltaTime));
                root.localRotation = Quaternion.Euler(0f, 0f, heading);
            }
            RefreshVisual(deltaTime);
        }

        private void RefreshVisual(float deltaTime)
        {
            float health01 = Mathf.Clamp01(CurrentHealth / Mathf.Max(1f, MaximumHealth));
            if (healthBar != null)
            {
                healthBar.gameObject.SetActive(!IsDestroyed && health01 < 0.999f);
                healthBar.localRotation = Quaternion.Euler(0f, 0f, -heading);
            }
            if (healthFill != null)
            {
                healthFill.anchorMin = Vector2.zero;
                healthFill.anchorMax = new Vector2(health01, 1f);
                healthFill.offsetMin = new Vector2(2f, 2f);
                healthFill.offsetMax = new Vector2(-2f, -2f);
                Image image = healthFill.GetComponent<Image>();
                if (image != null)
                    image.color = Color.Lerp(new Color(0.95f, 0.12f, 0.1f, 1f),
                        new Color(0.2f, 0.95f, 0.4f, 1f), health01);
            }
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Mathf.Max(0f, deltaTime) * 3f);
            if (body != null)
            {
                Color damaged = Color.Lerp(Color.white, new Color(0.9f, 0.33f, 0.22f, 1f),
                    (1f - health01) * 0.65f);
                body.color = Color.Lerp(damaged, Color.white, damageFlash);
            }
            if (obstacle != null) obstacle.enabled = !IsDestroyed;
            if (IsDestroyed) root.gameObject.SetActive(false);
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed) return false;
            DLWImperialPatrolRuntimeState.ApplyDamage(shipId, amount);
            damageFlash = 1f;
            RefreshVisual(0f);
            return true;
        }

        public void Repair(float amount)
        {
            if (amount <= 0f) return;
            DLWImperialPatrolRuntimeState.Repair(shipId, amount);
            if (root != null && CurrentHealth > 0f) root.gameObject.SetActive(true);
            RefreshVisual(0f);
        }
    }
}
