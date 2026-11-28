using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWStorageNpcKind
    {
        HeavyCargoShip,
        ContainerTug,
        AutomaticLoader,
        SupplyShip,
        SecurityPatrol
    }

    internal enum DLWStorageNpcState
    {
        SpawnApproach,
        ApproachInspection,
        WaitingInspection,
        ApproachDock,
        WaitingForDock,
        Loading,
        Unloading,
        ApproachExit,
        TransitLoop,
        Patrol,
        SecurityIdle
    }

    internal static class DLWImperialStorageWorldCatalog
    {
        internal static readonly Vector2 ReceivingPlatformPosition = new Vector2(-1550f, -900f);
        internal static readonly Vector2 IssuingPlatformPosition = new Vector2(1550f, -900f);
        internal static readonly Vector2 InspectionPosition = new Vector2(-4450f, -800f);
        internal static readonly Vector2 ReceivingDockPosition = new Vector2(-2180f, -900f);
        internal static readonly Vector2 IssuingDockPosition = new Vector2(2180f, -900f);
        internal static readonly Vector2 ReceivingHoldPosition = new Vector2(-2950f, -1040f);
        internal static readonly Vector2 IssuingHoldPosition = new Vector2(2950f, -1040f);
        internal static readonly Vector2 WaterReserveDockPosition = new Vector2(2450f, -1650f);
        internal static readonly Vector2 MaterialReserveDockPosition = new Vector2(-2350f, -1550f);
        internal static readonly Vector2 AgriculturalReserveDockPosition = new Vector2(0f, 1500f);
        internal static readonly Vector2 FuelReserveDockPosition = new Vector2(3850f, -650f);
        internal static readonly Vector2 EntryPosition = new Vector2(-620f, -3060f);
        internal static readonly Vector2 ExitPosition = new Vector2(620f, -3060f);
    }

    internal sealed class DLWStorageTrafficAgentModel
    {
        private const float AvoidanceLookAhead = 330f;
        private const float AvoidanceStrength = 470f;
        private const float SeparationRadius = 210f;
        private const float DockRadius = 72f;

        private int transitLoopIndex;
        private float waitSeconds;
        private Vector2 collisionHalfSize;
        private float maximumSpeed;
        private float acceleration;
        private float braking;
        private float turnSpeed;

        internal int ShipId { get; private set; }
        internal DLWStorageNpcKind Kind { get; private set; }
        internal DLWStorageNpcState State { get; private set; }
        internal Vector2 Position { get; private set; }
        internal Vector2 Velocity { get; private set; }
        internal float Heading { get; private set; }
        internal float Health { get; private set; }
        internal float MaximumHealth { get; private set; }
        internal float Thrust01 { get; private set; }
        internal bool IsDestroyed => Health <= 0f;

        internal void Configure(int shipId, DLWStorageNpcKind kind, Vector2 startPosition, Vector2 halfSize)
        {
            ShipId = shipId;
            Kind = kind;
            Position = startPosition;
            collisionHalfSize = halfSize;
            Heading = 0f;
            Velocity = Vector2.zero;
            MaximumHealth = kind == DLWStorageNpcKind.HeavyCargoShip ? 360f :
                kind == DLWStorageNpcKind.SecurityPatrol ? 320f : 230f;
            Health = MaximumHealth;
            maximumSpeed = kind == DLWStorageNpcKind.HeavyCargoShip ? 260f :
                kind == DLWStorageNpcKind.AutomaticLoader ? 235f : 330f;
            acceleration = kind == DLWStorageNpcKind.HeavyCargoShip ? 125f : 185f;
            braking = kind == DLWStorageNpcKind.HeavyCargoShip ? 185f : 245f;
            turnSpeed = kind == DLWStorageNpcKind.HeavyCargoShip ? 72f : 112f;
            State = kind == DLWStorageNpcKind.SecurityPatrol ? DLWStorageNpcState.Patrol : DLWStorageNpcState.SpawnApproach;
        }

        internal void Tick(float deltaTime, List<DLWOrbitalObstacle> obstacles,
            DLWStorageTrafficAgentModel[] neighbours, ref int receivingDockOwner, ref int issuingDockOwner)
        {
            if (deltaTime <= 0f)
                return;
            if (IsDestroyed)
            {
                if (receivingDockOwner == ShipId)
                    receivingDockOwner = -1;
                if (issuingDockOwner == ShipId)
                    issuingDockOwner = -1;
                Brake(deltaTime);
                MoveAndResolve(deltaTime, obstacles);
                return;
            }

            Vector2 target = Position;
            bool hasTarget = ResolveTarget(ref receivingDockOwner, ref issuingDockOwner, out target);
            Vector2 desiredVelocity = Vector2.zero;
            if (hasTarget)
            {
                Vector2 toTarget = target - Position;
                float distance = toTarget.magnitude;
                if (distance <= DockRadius && Velocity.sqrMagnitude <= 900f)
                    Arrive(ref receivingDockOwner, ref issuingDockOwner);
                else if (distance > 0.001f)
                {
                    Vector2 direction = toTarget / distance;
                    float arrivalSpeed = Mathf.Sqrt(2f * braking * Mathf.Max(0f, distance - DockRadius));
                    desiredVelocity = direction * Mathf.Min(maximumSpeed, arrivalSpeed);
                    desiredVelocity += CalculateObstacleAvoidance(direction, obstacles) * AvoidanceStrength;
                    desiredVelocity += CalculateSeparation(neighbours) * 240f;
                    desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, maximumSpeed);
                }
            }
            else
            {
                waitSeconds = Mathf.Max(0f, waitSeconds - deltaTime);
                if (waitSeconds <= 0f)
                    FinishWait(ref receivingDockOwner, ref issuingDockOwner);
            }

            Vector2 before = Velocity;
            float appliedAcceleration = desiredVelocity.sqrMagnitude < Velocity.sqrMagnitude ? braking : acceleration;
            Velocity = Vector2.MoveTowards(Velocity, desiredVelocity, appliedAcceleration * deltaTime);
            float velocityGain = Mathf.Max(0f, Velocity.magnitude - before.magnitude);
            Thrust01 = desiredVelocity.sqrMagnitude > 100f && velocityGain > 0.01f
                ? Mathf.Clamp01(velocityGain / Mathf.Max(0.01f, acceleration * deltaTime))
                : 0f;
            MoveAndResolve(deltaTime, obstacles);
        }

        internal void ResolveDynamicOverlap(DLWStorageTrafficAgentModel other)
        {
            if (other == null || other == this || IsDestroyed || other.IsDestroyed)
                return;
            float minimumDistance = Mathf.Max(collisionHalfSize.x, collisionHalfSize.y) +
                Mathf.Max(other.collisionHalfSize.x, other.collisionHalfSize.y) + 18f;
            Vector2 delta = Position - other.Position;
            float distance = delta.magnitude;
            if (distance >= minimumDistance)
                return;
            Vector2 normal = distance > 0.001f ? delta / distance :
                (ShipId < other.ShipId ? Vector2.left : Vector2.right);
            Vector2 correction = normal * ((minimumDistance - distance) * 0.5f + 0.5f);
            Position += correction;
            other.Position -= correction;

            float closingSpeed = Vector2.Dot(Velocity - other.Velocity, normal);
            if (closingSpeed < 0f)
            {
                Vector2 impulse = normal * (-closingSpeed * 0.5f);
                Velocity += impulse;
                other.Velocity -= impulse;
            }
        }

        internal bool ApplyDamage(float amount)
        {
            Health = Mathf.Max(0f, Health - Mathf.Max(0f, amount));
            return IsDestroyed;
        }

        internal void Repair(float amount)
        {
            Health = Mathf.Min(MaximumHealth, Health + Mathf.Max(0f, amount));
        }

        private bool ResolveTarget(ref int receivingDockOwner, ref int issuingDockOwner, out Vector2 target)
        {
            target = Position;
            switch (State)
            {
                case DLWStorageNpcState.SpawnApproach:
                    target = DLWImperialStorageWorldCatalog.EntryPosition + new Vector2(ShipId * 85f, 0f);
                    return true;
                case DLWStorageNpcState.ApproachInspection:
                    target = DLWImperialStorageWorldCatalog.InspectionPosition + new Vector2(-520f, (ShipId - 2) * 105f);
                    return true;
                case DLWStorageNpcState.ApproachDock:
                    bool issuing = UsesIssuingDock();
                    int owner = issuing ? issuingDockOwner : receivingDockOwner;
                    if (owner >= 0 && owner != ShipId)
                    {
                        target = (issuing ? DLWImperialStorageWorldCatalog.IssuingHoldPosition :
                            DLWImperialStorageWorldCatalog.ReceivingHoldPosition) + new Vector2(0f, ShipId * 120f);
                        if (Vector2.Distance(Position, target) <= DockRadius)
                            State = DLWStorageNpcState.WaitingForDock;
                        return true;
                    }
                    if (issuing)
                        issuingDockOwner = ShipId;
                    else
                        receivingDockOwner = ShipId;
                    target = issuing ? DLWImperialStorageWorldCatalog.IssuingDockPosition :
                        DLWImperialStorageWorldCatalog.ReceivingDockPosition;
                    return true;
                case DLWStorageNpcState.WaitingForDock:
                    bool waitsForIssuing = UsesIssuingDock();
                    int dockOwner = waitsForIssuing ? issuingDockOwner : receivingDockOwner;
                    if (dockOwner < 0 || dockOwner == ShipId)
                        State = DLWStorageNpcState.ApproachDock;
                    return false;
                case DLWStorageNpcState.ApproachExit:
                    target = DLWImperialStorageWorldCatalog.ExitPosition + new Vector2(ShipId * 80f, 0f);
                    return true;
                case DLWStorageNpcState.TransitLoop:
                    target = TransitLoopPoint(transitLoopIndex, ShipId);
                    return true;
                case DLWStorageNpcState.Patrol:
                    target = PatrolPoint(transitLoopIndex, ShipId);
                    return true;
                default:
                    return false;
            }
        }

        private void Arrive(ref int receivingDockOwner, ref int issuingDockOwner)
        {
            switch (State)
            {
                case DLWStorageNpcState.SpawnApproach:
                    State = DLWStorageNpcState.ApproachInspection;
                    break;
                case DLWStorageNpcState.ApproachInspection:
                    State = DLWStorageNpcState.WaitingInspection;
                    waitSeconds = 1.8f + (ShipId % 3) * 0.55f;
                    break;
                case DLWStorageNpcState.ApproachDock:
                    State = UsesIssuingDock() ? DLWStorageNpcState.Loading : DLWStorageNpcState.Unloading;
                    waitSeconds = Kind == DLWStorageNpcKind.HeavyCargoShip ? 5.5f : 3.2f + ShipId * 0.25f;
                    break;
                case DLWStorageNpcState.ApproachExit:
                    State = DLWStorageNpcState.TransitLoop;
                    transitLoopIndex = 0;
                    break;
                case DLWStorageNpcState.TransitLoop:
                    transitLoopIndex++;
                    if (transitLoopIndex >= 4)
                    {
                        transitLoopIndex = 0;
                        State = DLWStorageNpcState.SpawnApproach;
                    }
                    break;
                case DLWStorageNpcState.Patrol:
                    transitLoopIndex = (transitLoopIndex + 1) % 4;
                    break;
            }
        }

        private void FinishWait(ref int receivingDockOwner, ref int issuingDockOwner)
        {
            switch (State)
            {
                case DLWStorageNpcState.WaitingInspection:
                    State = DLWStorageNpcState.ApproachDock;
                    break;
                case DLWStorageNpcState.Loading:
                case DLWStorageNpcState.Unloading:
                    if (receivingDockOwner == ShipId)
                        receivingDockOwner = -1;
                    if (issuingDockOwner == ShipId)
                        issuingDockOwner = -1;
                    State = DLWStorageNpcState.ApproachExit;
                    break;
            }
        }

        private bool UsesIssuingDock()
        {
            return Kind == DLWStorageNpcKind.SupplyShip || Kind == DLWStorageNpcKind.AutomaticLoader;
        }

        private static Vector2 TransitLoopPoint(int index, int seed)
        {
            float lane = (seed % 3 - 1) * 120f;
            switch (index)
            {
                case 0: return new Vector2(5050f, -2750f + lane);
                case 1: return new Vector2(5050f, 2700f + lane);
                case 2: return new Vector2(-5050f, 2700f - lane);
                default: return new Vector2(-850f + seed * 90f, -3000f);
            }
        }

        private static Vector2 PatrolPoint(int index, int seed)
        {
            float inset = 4200f - seed * 30f;
            switch (index)
            {
                case 0: return new Vector2(-inset, -2250f);
                case 1: return new Vector2(inset, -2250f);
                case 2: return new Vector2(inset, 2450f);
                default: return new Vector2(-inset, 2450f);
            }
        }

        private Vector2 CalculateObstacleAvoidance(Vector2 desiredDirection, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null)
                return Vector2.zero;
            Vector2 probeVelocity = Velocity.sqrMagnitude > 100f ? Velocity : desiredDirection * maximumSpeed * 0.55f;
            Vector2 result = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle != null && obstacle.TryGetAvoidance(Position, probeVelocity, collisionHalfSize,
                        AvoidanceLookAhead, ShipId, out Vector2 avoidance))
                    result += avoidance;
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private Vector2 CalculateSeparation(DLWStorageTrafficAgentModel[] neighbours)
        {
            Vector2 result = Vector2.zero;
            for (int i = 0; i < neighbours.Length; i++)
            {
                DLWStorageTrafficAgentModel other = neighbours[i];
                if (other == null || other == this || other.IsDestroyed)
                    continue;
                Vector2 delta = Position - other.Position;
                float distance = delta.magnitude;
                if (distance > 0.001f && distance < SeparationRadius)
                    result += delta / distance * (1f - distance / SeparationRadius);
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private void Brake(float deltaTime)
        {
            Velocity = Vector2.MoveTowards(Velocity, Vector2.zero, braking * deltaTime);
            Thrust01 = 0f;
        }

        private void MoveAndResolve(float deltaTime, List<DLWOrbitalObstacle> obstacles)
        {
            Vector2 next = Position + Velocity * deltaTime;
            Vector2 resolvedVelocity = Velocity;
            for (int pass = 0; pass < 2; pass++)
            {
                bool resolved = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle != null && obstacle.ResolveCollision(ref next, collisionHalfSize, ref resolvedVelocity))
                        resolved = true;
                }
                if (!resolved)
                    break;
            }
            Velocity = resolvedVelocity;
            Vector2 bounds = DLWOrbitalSceneLayout.PlayerTravelHalfSize - collisionHalfSize - new Vector2(30f, 30f);
            next.x = Mathf.Clamp(next.x, -bounds.x, bounds.x);
            next.y = Mathf.Clamp(next.y, -bounds.y, bounds.y);
            Position = next;
            if (Velocity.sqrMagnitude > 100f)
            {
                float targetHeading = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg - 90f;
                Heading = Mathf.MoveTowardsAngle(Heading, targetHeading, turnSpeed * deltaTime);
            }
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWStorageTrafficEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const int CombatIdOffset = 37000;
        private DLWStorageTrafficAgentModel model;
        private RectTransform root;
        private Image body;
        private DLWPatrolEngineTrailGraphic trail;
        private DLWImperialPatrolV27Visual patrolVisual;
        private DLWOrbitalObstacle collision;
        private float damageFlash;

        public int CombatEntityId => CombatIdOffset + (model != null ? model.ShipId : 0);
        public float CurrentHealth => model != null ? model.Health : 0f;
        public float MaximumHealth => model != null ? model.MaximumHealth : 0f;
        public bool IsDestroyed => model == null || model.IsDestroyed;

        internal void Configure(DLWStorageTrafficAgentModel agent, RectTransform shipRoot, Image shipBody,
            DLWPatrolEngineTrailGraphic engineTrail, DLWOrbitalObstacle obstacle)
        {
            model = agent;
            root = shipRoot;
            body = shipBody;
            trail = engineTrail;
            collision = obstacle;
            if (model != null && model.Kind == DLWStorageNpcKind.SecurityPatrol)
            {
                patrolVisual = DLWImperialPatrolV27Visual.TryCreate(shipRoot, shipBody);
                if (patrolVisual != null && trail != null)
                    trail.enabled = false;
            }
            else if (model != null && (model.Kind == DLWStorageNpcKind.HeavyCargoShip ||
                model.Kind == DLWStorageNpcKind.ContainerTug))
            {
                DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(shipRoot, shipBody);
                if (cargoVisual != null && trail != null)
                    trail.enabled = false;
            }
            if (model != null)
                DLWCombatTargetRegistry.Register(this);
        }

        internal void RefreshVisual(float deltaTime)
        {
            if (model == null || root == null)
                return;
            root.anchoredPosition = model.Position;
            root.localRotation = Quaternion.Euler(0f, 0f, model.Heading);
            if (patrolVisual != null)
                patrolVisual.SetSpeed(model.Velocity.magnitude);
            trail?.SetThrust(model.Thrust01);
            if (collision != null)
                collision.enabled = !model.IsDestroyed;
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, deltaTime * 3f);
            if (body != null)
            {
                Color normal = model.IsDestroyed ? new Color(0.35f, 0.36f, 0.35f, 0.55f) : Color.white;
                body.color = Color.Lerp(normal, new Color(1f, 0.25f, 0.12f, 1f), damageFlash);
                patrolVisual?.SetTint(body.color);
            }
        }

        public bool ApplyDamage(float amount)
        {
            damageFlash = 1f;
            return model != null && model.ApplyDamage(amount);
        }

        public void Repair(float amount) => model?.Repair(amount);
    }

    [DisallowMultipleComponent]
    internal sealed class DLWStorageStationaryGuardEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const float GuardMaximumHealth = 420f;
        private int guardId;
        private float health;
        private Image body;
        private DLWImperialPatrolV27Visual patrolVisual;
        private DLWOrbitalObstacle collision;
        private float damageFlash;

        internal DLWStorageNpcState State => DLWStorageNpcState.SecurityIdle;
        public int CombatEntityId => 37200 + guardId;
        public float CurrentHealth => health;
        public float MaximumHealth => GuardMaximumHealth;
        public bool IsDestroyed => health <= 0f;

        internal void Configure(int id, Image guardBody, DLWOrbitalObstacle obstacle)
        {
            guardId = id;
            health = GuardMaximumHealth;
            body = guardBody;
            collision = obstacle;
            patrolVisual = guardBody != null
                ? DLWImperialPatrolV27Visual.TryCreate(guardBody.rectTransform, guardBody)
                : null;
            DLWCombatTargetRegistry.Register(this);
        }

        private void Update()
        {
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.unscaledDeltaTime * 3f);
            patrolVisual?.SetSpeed(0f);
            if (collision != null)
                collision.enabled = !IsDestroyed;
            if (body != null)
            {
                Color normal = IsDestroyed ? new Color(0.35f, 0.36f, 0.35f, 0.55f) : Color.white;
                body.color = Color.Lerp(normal, new Color(1f, 0.25f, 0.12f, 1f), damageFlash);
                patrolVisual?.SetTint(body.color);
            }
        }

        public bool ApplyDamage(float amount)
        {
            health = Mathf.Max(0f, health - Mathf.Max(0f, amount));
            damageFlash = 1f;
            return IsDestroyed;
        }

        public void Repair(float amount)
        {
            health = Mathf.Min(GuardMaximumHealth, health + Mathf.Max(0f, amount));
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialStorageTrafficController : MonoBehaviour
    {
        private const string CargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private const string ShuttleSpritePath = "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
        private const string PatrolSpritePath = "DynastyLegacy/dlw_imperial_patrol_ship_v1";
        private const int ShipCount = 5;

        private readonly List<DLWOrbitalObstacle> stationObstacles = new List<DLWOrbitalObstacle>(40);
        private readonly DLWStorageTrafficAgentModel[] models = new DLWStorageTrafficAgentModel[ShipCount];
        private readonly DLWStorageTrafficEntity[] entities = new DLWStorageTrafficEntity[ShipCount];
        private RectTransform worldRoot;
        private int receivingDockOwner = -1;
        private int issuingDockOwner = -1;

        internal static void Create(RectTransform parent)
        {
            if (parent == null || parent.GetComponent<DLWImperialStorageTrafficController>() != null)
                return;
            DLWImperialStorageTrafficController traffic = parent.gameObject.AddComponent<DLWImperialStorageTrafficController>();
            traffic.worldRoot = parent;
            traffic.BuildTraffic();
        }

        private void BuildTraffic()
        {
            Sprite cargo = global::DownloadedResources.Load<Sprite>(CargoSpritePath);
            Sprite shuttle = global::DownloadedResources.Load<Sprite>(ShuttleSpritePath);
            Sprite patrol = global::DownloadedResources.Load<Sprite>(PatrolSpritePath);
            if (cargo == null || shuttle == null || patrol == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial Storage traffic sprites are missing.");
                enabled = false;
                return;
            }
            stationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            RectTransform layer = new GameObject("ImperialStorageLogisticsTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(worldRoot, false);
            DLWMarketUi.Stretch(layer, Vector2.zero, Vector2.zero);

            DLWStorageNpcKind[] kinds =
            {
                DLWStorageNpcKind.HeavyCargoShip,
                DLWStorageNpcKind.ContainerTug,
                DLWStorageNpcKind.AutomaticLoader,
                DLWStorageNpcKind.SupplyShip,
                DLWStorageNpcKind.SecurityPatrol
            };
            for (int i = 0; i < ShipCount; i++)
            {
                Vector2 start = kinds[i] == DLWStorageNpcKind.SecurityPatrol
                    ? new Vector2(-4300f, 2350f)
                    : DLWImperialStorageWorldCatalog.EntryPosition + new Vector2(-1050f - i * 260f, i * 120f);
                Vector2 halfSize = i == 0 ? new Vector2(55f, 88f) : new Vector2(40f, 65f);
                DLWStorageTrafficAgentModel model = new DLWStorageTrafficAgentModel();
                model.Configure(i, kinds[i], start, halfSize);
                models[i] = model;
                Sprite sprite = kinds[i] == DLWStorageNpcKind.SecurityPatrol ? patrol :
                    kinds[i] == DLWStorageNpcKind.HeavyCargoShip || kinds[i] == DLWStorageNpcKind.ContainerTug ? cargo : shuttle;
                entities[i] = CreateShip(layer, sprite, model, i, halfSize);
            }

            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule != null)
            {
                capsule.transform.SetAsLastSibling();
                capsule.RefreshObstacles();
            }
        }

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < models.Length; i++)
                models[i]?.Tick(deltaTime, stationObstacles, models, ref receivingDockOwner, ref issuingDockOwner);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < models.Length; i++)
                {
                    for (int j = i + 1; j < models.Length; j++)
                        models[i]?.ResolveDynamicOverlap(models[j]);
                }
            }
            for (int i = 0; i < entities.Length; i++)
                entities[i]?.RefreshVisual(deltaTime);
        }

        private static DLWStorageTrafficEntity CreateShip(RectTransform parent, Sprite sprite,
            DLWStorageTrafficAgentModel model, int index, Vector2 halfSize)
        {
            RectTransform root = new GameObject(model.Kind + "_" + (index + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            root.sizeDelta = index == 0 ? new Vector2(160f, 240f) : new Vector2(116f, 174f);
            if (model.Kind == DLWStorageNpcKind.SecurityPatrol)
                root.sizeDelta *= 1.2f;

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer),
                typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 10f);
            trailRect.sizeDelta = new Vector2(28f, 94f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.SetThrust(0f);

            Image body = DLWMarketUi.CreateImage(root, "ShipBody", Color.white);
            DLWMarketUi.Stretch(body.rectTransform, Vector2.zero, Vector2.zero);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, halfSize);
            DLWStorageTrafficEntity entity = root.gameObject.AddComponent<DLWStorageTrafficEntity>();
            entity.Configure(model, root, body, trail, obstacle);
            return entity;
        }
    }

    internal sealed class DLWStorageAnchoredDrift : MonoBehaviour
    {
        // Infrastructure is stationary in every sector. Keep the existing setup API
        // and canonical origin for saved transforms and multi-step editor undo.
        private RectTransform rect;
        private Vector2 origin;

        private void Awake() => CaptureOrigin();

        private void CaptureOrigin()
        {
            rect = transform as RectTransform;
            origin = rect != null ? rect.anchoredPosition : Vector2.zero;
            enabled = false;
        }

        internal void Configure(Vector2 driftAmplitude, float driftSpeed, float driftPhase) => CaptureOrigin();

        internal Vector2 MovementOrigin => origin;

        internal void Rebase(Vector2 newOrigin)
        {
            if (rect == null) rect = transform as RectTransform;
            origin = newOrigin;
            if (rect != null) rect.anchoredPosition = newOrigin;
            enabled = false;
        }
    }

    internal sealed class DLWStorageSlowRotation : MonoBehaviour
    {
        private float degreesPerSecond;
        internal void Configure(float speed) => degreesPerSecond = speed;
        private void Update() => transform.Rotate(0f, 0f, degreesPerSecond * Time.unscaledDeltaTime);
    }

    internal sealed class DLWStorageSignalPulse : MonoBehaviour
    {
        private Graphic graphic;
        private float phase;
        private Color baseColor;

        internal void Configure(float pulsePhase)
        {
            graphic = GetComponent<Graphic>();
            phase = pulsePhase;
            if (graphic != null)
                baseColor = graphic.color;
        }

        private void Update()
        {
            if (graphic == null)
                return;
            Color color = baseColor;
            color.a = baseColor.a * Mathf.Lerp(0.45f, 1f, 0.5f + Mathf.Sin(Time.unscaledTime * 2.6f + phase) * 0.5f);
            graphic.color = color;
        }
    }
}
