using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWCraftsmenNpcKind
    {
        CargoShip,
        MiningHarvester,
        OreTransport,
        SalvageTug,
        RepairDrone,
        PartsTransport,
        InspectionShuttle
    }

    internal readonly struct DLWTrafficWaypoint
    {
        internal readonly Vector2 Position;
        internal readonly float StopSeconds;

        internal DLWTrafficWaypoint(Vector2 position, float stopSeconds = 0f)
        {
            Position = position;
            StopSeconds = Mathf.Max(0f, stopSeconds);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenTrafficController : MonoBehaviour
    {
        private const string CargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const string UtilitySpritePath = "DynastyLegacy/dlw_imperial_patrol_ship_v1";

        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(40);
        private readonly List<DLWCraftsmenTrafficEntity> entities = new List<DLWCraftsmenTrafficEntity>(4);
        private RectTransform worldRoot;

        internal static void Create(RectTransform parent)
        {
            if (parent == null || parent.GetComponentInChildren<DLWCraftsmenTrafficController>(true) != null)
                return;
            RectTransform layer = new GameObject("CraftsmenLiveTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false);
            layer.anchorMin = layer.anchorMax = layer.pivot = new Vector2(0.5f, 0.5f);
            layer.sizeDelta = DLWOrbitalSceneLayout.WorldHalfSize * 2f;
            DLWCraftsmenTrafficController controller = layer.gameObject.AddComponent<DLWCraftsmenTrafficController>();
            controller.worldRoot = parent;
        }

        private IEnumerator Start()
        {
            for (int i = 0; i < 4; i++)
                yield return null;

            Sprite cargo = global::DownloadedResources.Load<Sprite>(CargoSpritePath);
            Sprite utility = global::DownloadedResources.Load<Sprite>(UtilitySpritePath);
            if (cargo == null || utility == null)
            {
                Debug.LogError("[DynastyLegacy] Craftsmen traffic sprites are missing.");
                yield break;
            }

            RefreshObstacles();
            DLWCraftsmenIndustrialShipyard shipyard = worldRoot.GetComponentInChildren<DLWCraftsmenIndustrialShipyard>(true);
            if (shipyard == null)
            {
                Debug.LogError("[DynastyLegacy] Aurion industrial shipyard launch node is missing.");
                yield break;
            }

            entities.Add(CreateEntity(0, DLWCraftsmenNpcKind.CargoShip, "ГРУЗОВОЕ СУДНО · СЕКТОР 16", cargo,
                new Vector2(126f, 188f), new Color(0.72f, 0.94f, 0.84f, 1f), CargoRoute(shipyard.GetLaunchPoint(0), -260f)));
            yield return new WaitForSecondsRealtime(0.55f);
            entities.Add(CreateEntity(1, DLWCraftsmenNpcKind.MiningHarvester, "ДОБЫТЧИК · СЕКТОР 16", utility,
                new Vector2(78f, 116f), new Color(0.32f, 0.94f, 1f, 1f), MiningRoute(shipyard.GetLaunchPoint(1), 300f)));
            yield return new WaitForSecondsRealtime(0.55f);
            entities.Add(CreateEntity(2, DLWCraftsmenNpcKind.CargoShip, "ГРУЗОВОЕ СУДНО · СЕКТОР 16", cargo,
                new Vector2(104f, 156f), new Color(1f, 0.62f, 0.24f, 1f), CargoRoute(shipyard.GetLaunchPoint(2), 120f)));
            yield return new WaitForSecondsRealtime(0.55f);
            entities.Add(CreateEntity(3, DLWCraftsmenNpcKind.MiningHarvester, "ДОБЫТЧИК · СЕКТОР 16", utility,
                new Vector2(70f, 104f), new Color(0.92f, 0.78f, 0.34f, 1f), MiningRoute(shipyard.GetLaunchPoint(3), -420f)));

            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule != null)
            {
                capsule.transform.SetAsLastSibling();
                capsule.RefreshObstacles();
            }
        }

        private void Update()
        {
            if (entities.Count == 0)
                return;
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < entities.Count; i++)
                entities[i].Simulate(deltaTime, obstacles, entities);
        }

        private DLWCraftsmenTrafficEntity CreateEntity(int id, DLWCraftsmenNpcKind kind, string displayName,
            Sprite sprite, Vector2 size, Color tint, DLWTrafficWaypoint[] route)
        {
            RectTransform root = new GameObject(kind + "_" + (id + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = size;
            root.anchoredPosition = route[0].Position;

            Image engine = CreateImage(root, "EngineLight", sprite, size * 1.08f, new Color(tint.r, tint.g, tint.b, 0f));
            Image body = CreateImage(root, "Body", sprite, size, Color.Lerp(Color.white, tint, 0.2f));
            if (kind == DLWCraftsmenNpcKind.CargoShip)
            {
                DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(root, body);
                if (cargoVisual != null)
                    engine.enabled = false;
            }
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, size * 0.28f);
            DLWCraftsmenTrafficEntity entity = root.gameObject.AddComponent<DLWCraftsmenTrafficEntity>();
            entity.Configure(1100 + id, kind, displayName, root, body, engine, obstacle, route);
            return entity;
        }

        private void RefreshObstacles()
        {
            obstacles.Clear();
            obstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
        }

        private static Image CreateImage(RectTransform parent, string name, Sprite sprite, Vector2 size, Color color)
        {
            RectTransform rect = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            Image image = rect.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = color;
            return image;
        }

        private static DLWTrafficWaypoint[] CargoRoute(Vector2 launchPoint, float laneOffset) => new[]
        {
            new DLWTrafficWaypoint(launchPoint, 4.5f),
            new DLWTrafficWaypoint(new Vector2(1750f, 520f + laneOffset)),
            new DLWTrafficWaypoint(new Vector2(3200f, -1650f), 4.5f),
            new DLWTrafficWaypoint(new Vector2(4500f, 300f + laneOffset)),
            new DLWTrafficWaypoint(new Vector2(5700f, 300f + laneOffset), 2f),
            new DLWTrafficWaypoint(new Vector2(4250f, 850f + laneOffset)),
            new DLWTrafficWaypoint(launchPoint, 4.5f)
        };

        private static DLWTrafficWaypoint[] MiningRoute(Vector2 launchPoint, float laneOffset) => new[]
        {
            new DLWTrafficWaypoint(launchPoint, 3f),
            new DLWTrafficWaypoint(new Vector2(1800f, 720f + laneOffset)),
            new DLWTrafficWaypoint(new Vector2(3500f, 1350f + laneOffset)),
            new DLWTrafficWaypoint(new Vector2(5700f, 1650f + laneOffset), 2.5f),
            new DLWTrafficWaypoint(new Vector2(4200f, 900f + laneOffset)),
            new DLWTrafficWaypoint(launchPoint, 3f)
        };
    }

    [DisallowMultipleComponent]
    internal sealed class DLWCraftsmenTrafficEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const float MaximumSpeed = 430f;
        private const float Acceleration = 230f;
        private const float BrakingAcceleration = 340f;
        private const float TurnSpeed = 150f;
        private const float AvoidanceStrength = 520f;
        private const float SeparationRadius = 150f;
        private static readonly Vector2 CollisionHalfSize = new Vector2(42f, 58f);

        private int entityId;
        private DLWCraftsmenNpcKind kind;
        private string displayName;
        private RectTransform root;
        private Image body;
        private Image engine;
        private DLWOrbitalObstacle ownObstacle;
        private DLWTrafficWaypoint[] route;
        private int waypointIndex = 1;
        private Vector2 velocity;
        private float heading;
        private float waitRemaining;
        private float currentHealth;
        private float maximumHealth;

        public int CombatEntityId => entityId;
        public float CurrentHealth => currentHealth;
        public float MaximumHealth => maximumHealth;
        public bool IsDestroyed => currentHealth <= 0f;
        internal RectTransform Root => root;
        internal Vector2 Velocity => velocity;

        internal void Configure(int id, DLWCraftsmenNpcKind npcKind, string npcDisplayName, RectTransform npcRoot,
            Image bodyImage, Image engineImage, DLWOrbitalObstacle obstacle, DLWTrafficWaypoint[] waypoints)
        {
            entityId = id;
            kind = npcKind;
            displayName = npcDisplayName;
            root = npcRoot;
            body = bodyImage;
            engine = engineImage;
            ownObstacle = obstacle;
            route = waypoints;
            maximumHealth = kind == DLWCraftsmenNpcKind.CargoShip ? 260f : 140f;
            currentHealth = maximumHealth;
            DLWCombatTargetRegistry.Register(this);
        }

        internal void Simulate(float deltaTime, List<DLWOrbitalObstacle> obstacles, List<DLWCraftsmenTrafficEntity> neighbours)
        {
            if (root == null || route == null || route.Length < 2 || IsDestroyed)
                return;

            if (waitRemaining > 0f)
            {
                waitRemaining = Mathf.Max(0f, waitRemaining - deltaTime);
                velocity = Vector2.MoveTowards(velocity, Vector2.zero, BrakingAcceleration * deltaTime);
            }
            else
            {
                DLWTrafficWaypoint waypoint = route[waypointIndex];
                Vector2 delta = waypoint.Position - root.anchoredPosition;
                float distance = delta.magnitude;
                float stoppingDistance = velocity.sqrMagnitude / (2f * BrakingAcceleration) + 45f;
                float desiredSpeed = distance <= stoppingDistance
                    ? Mathf.Lerp(35f, MaximumSpeed, Mathf.Clamp01(distance / Mathf.Max(1f, stoppingDistance)))
                    : MaximumSpeed;
                Vector2 desiredVelocity = delta.sqrMagnitude > 1f ? delta.normalized * desiredSpeed : Vector2.zero;
                desiredVelocity += CalculateAvoidance(obstacles) * AvoidanceStrength;
                desiredVelocity += CalculateSeparation(neighbours) * 210f;
                desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, MaximumSpeed);
                float acceleration = desiredVelocity.sqrMagnitude < velocity.sqrMagnitude ? BrakingAcceleration : Acceleration;
                velocity = Vector2.MoveTowards(velocity, desiredVelocity, acceleration * deltaTime);

                if (distance <= 55f && velocity.magnitude <= 85f)
                {
                    waitRemaining = waypoint.StopSeconds;
                    waypointIndex = (waypointIndex + 1) % route.Length;
                }
            }

            Vector2 next = root.anchoredPosition + velocity * deltaTime;
            ResolveStaticCollisions(ref next, obstacles);
            root.anchoredPosition = next;
            if (velocity.sqrMagnitude > 16f)
            {
                float targetAngle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg - 90f;
                heading = Mathf.MoveTowardsAngle(heading, targetAngle, TurnSpeed * deltaTime);
                root.localRotation = Quaternion.Euler(0f, 0f, heading);
            }

            if (engine != null)
            {
                Color color = engine.color;
                color.a = Mathf.InverseLerp(25f, MaximumSpeed, velocity.magnitude) * 0.18f;
                engine.color = color;
            }
        }

        private Vector2 CalculateAvoidance(List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null || velocity.sqrMagnitude < 16f)
                return Vector2.zero;
            Vector2 steering = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle == null || obstacle == ownObstacle || !obstacle.IsActive ||
                    obstacle.transform.parent == transform.parent)
                    continue;
                if (obstacle.TryGetAvoidance(root.anchoredPosition, velocity, CollisionHalfSize, 300f, entityId, out Vector2 candidate))
                    steering += candidate;
            }
            return Vector2.ClampMagnitude(steering, 1f);
        }

        private Vector2 CalculateSeparation(List<DLWCraftsmenTrafficEntity> neighbours)
        {
            Vector2 steering = Vector2.zero;
            for (int i = 0; i < neighbours.Count; i++)
            {
                DLWCraftsmenTrafficEntity other = neighbours[i];
                if (other == null || other == this || other.Root == null || other.IsDestroyed)
                    continue;
                Vector2 delta = root.anchoredPosition - other.Root.anchoredPosition;
                float distance = delta.magnitude;
                if (distance <= 0.01f || distance >= SeparationRadius)
                    continue;
                steering += delta / distance * (1f - distance / SeparationRadius);
            }
            return Vector2.ClampMagnitude(steering, 1f);
        }

        private void ResolveStaticCollisions(ref Vector2 position, List<DLWOrbitalObstacle> obstacles)
        {
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle == null || obstacle == ownObstacle || !obstacle.IsActive ||
                    obstacle.transform.parent == transform.parent)
                    continue;
                obstacle.ResolveCollision(ref position, CollisionHalfSize, ref velocity);
            }
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed)
                return false;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            if (body != null)
                body.color = Color.Lerp(body.color, new Color(1f, 0.36f, 0.24f, 1f), 0.5f);
            if (IsDestroyed && ownObstacle != null)
                ownObstacle.enabled = false;
            return IsDestroyed;
        }

        public void Repair(float amount)
        {
            currentHealth = Mathf.Min(maximumHealth, currentHealth + Mathf.Max(0f, amount));
        }

        public override string ToString() => displayName;
    }
}
