using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWFarmlandsBootstrap
    {
        private const string SceneName = "DLW_Farmlands";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene(scene);
        }

        private static void EnsureForScene(Scene scene)
        {
            if (scene.name != SceneName)
                return;

            DLWFarmlandsTrafficController trafficController = null;
            DLWFarmlandsHarvestController harvestController = null;
            DLWFarmlandsProcessorController processorController = null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (trafficController == null)
                    trafficController = roots[i].GetComponentInChildren<DLWFarmlandsTrafficController>(true);
                if (harvestController == null)
                    harvestController = roots[i].GetComponentInChildren<DLWFarmlandsHarvestController>(true);
                if (processorController == null)
                    processorController = roots[i].GetComponentInChildren<DLWFarmlandsProcessorController>(true);
            }
            if (trafficController != null && harvestController != null && processorController != null)
                return;

            GameObject host = trafficController != null
                ? trafficController.gameObject
                : harvestController != null ? harvestController.gameObject : new GameObject("DLW_FarmlandsRuntime");
            if (host.scene != scene)
                SceneManager.MoveGameObjectToScene(host, scene);
            if (trafficController == null)
                host.AddComponent<DLWFarmlandsTrafficController>();
            if (harvestController == null)
                host.AddComponent<DLWFarmlandsHarvestController>();
            if (processorController == null)
                host.AddComponent<DLWFarmlandsProcessorController>();
        }
    }

    internal static class DLWAgrarianCargoRuntimeState
    {
        internal const float MaximumHealth = 240f;
        private static readonly Dictionary<int, float> HealthByShipId = new Dictionary<int, float>();

        internal static float GetHealth(int shipId)
        {
            if (!HealthByShipId.TryGetValue(shipId, out float health))
            {
                health = MaximumHealth;
                HealthByShipId[shipId] = health;
            }
            return health;
        }

        internal static float ApplyDamage(int shipId, float amount)
        {
            float health = Mathf.Max(0f, GetHealth(shipId) - Mathf.Max(0f, amount));
            HealthByShipId[shipId] = health;
            return health;
        }

        internal static float Repair(int shipId, float amount)
        {
            float health = Mathf.Min(MaximumHealth, GetHealth(shipId) + Mathf.Max(0f, amount));
            HealthByShipId[shipId] = health;
            return health;
        }

        internal static void ApplyServerHealth(int shipId, float health)
        {
            if (shipId <= 0) return;
            HealthByShipId[shipId] = Mathf.Clamp(health, 0f, MaximumHealth);
        }
    }

    internal sealed class DLWAgrarianCargoAgentModel
    {
        private const float MaximumSpeed = 330f;
        private const float MaximumAcceleration = 175f;
        private const float BrakingAcceleration = 235f;
        private const float TurnDegreesPerSecond = 105f;
        private const float DockRadius = 62f;
        private const float AvoidanceLookAhead = 300f;
        private const float AvoidanceStrength = 430f;
        private const float SeparationRadius = 150f;
        private static readonly Vector2 DefaultCollisionHalfSize = new Vector2(34f, 52f);

        private float dockingTime;
        private int targetStationIndex;
        private int sourceStationIndex = -1;
        private int processorStationIndex = -1;
        private int onlineTargetStationIndex = -1;
        private Vector2 collisionHalfSize = DefaultCollisionHalfSize;

        internal int ShipId { get; private set; }
        internal Vector2 Position { get; private set; }
        internal Vector2 Velocity { get; private set; }
        internal float Heading { get; private set; }
        internal float Speed01 => Mathf.Clamp01(Velocity.magnitude / MaximumSpeed);
        internal bool IsMoving => !IsDestroyed && dockingTime <= 0f && Velocity.sqrMagnitude > 196f;
        internal bool IsDestroyed => DLWAgrarianCargoRuntimeState.GetHealth(ShipId) <= 0f;
        internal int LastDockedStationIndex { get; private set; } = -1;
        internal int DockingArrivalSequence { get; private set; }

        internal void Configure(int shipId, Vector2 startPosition, int initialTargetStation)
        {
            Configure(shipId, startPosition, initialTargetStation, DefaultCollisionHalfSize);
        }

        internal void Configure(int shipId, Vector2 startPosition, int initialTargetStation, Vector2 actorCollisionHalfSize)
        {
            ShipId = shipId;
            Position = startPosition;
            targetStationIndex = initialTargetStation;
            collisionHalfSize = new Vector2(
                Mathf.Max(1f, actorCollisionHalfSize.x),
                Mathf.Max(1f, actorCollisionHalfSize.y));
            Velocity = Vector2.zero;
            Heading = 0f;
            dockingTime = 0f;
            LastDockedStationIndex = -1;
            DockingArrivalSequence = 0;
            DLWAgrarianCargoRuntimeState.GetHealth(shipId);
        }

        internal void ConfigureProcessorRoute(int sourceStation, int processorStation)
        {
            sourceStationIndex = sourceStation;
            processorStationIndex = processorStation;
        }

        internal void ApplyOnlineRouteStage(string routeStage)
        {
            if (sourceStationIndex < 0 || processorStationIndex < 0)
                return;
            int nextTarget;
            switch (routeStage)
            {
                case "loading_source":
                case "returning_source":
                case "waiting_source":
                    nextTarget = sourceStationIndex;
                    break;
                case "departing_source":
                case "delivering_processor":
                case "unloading_processor":
                    nextTarget = processorStationIndex;
                    break;
                default:
                    onlineTargetStationIndex = -1;
                    return;
            }
            if (onlineTargetStationIndex != nextTarget)
                dockingTime = 0f;
            onlineTargetStationIndex = nextTarget;
            targetStationIndex = nextTarget;
        }

        internal void ClearOnlineRoute() => onlineTargetStationIndex = -1;

        internal void Tick(float deltaTime, Vector2[] dockingPoints, List<DLWOrbitalObstacle> obstacles,
            DLWAgrarianCargoAgentModel[] neighbours, bool hasDynamicActor = false,
            Vector2 dynamicActorPosition = default, Vector2 dynamicActorHalfSize = default)
        {
            if (deltaTime <= 0f || dockingPoints == null || dockingPoints.Length < 2)
                return;

            Vector2 desiredVelocity = Vector2.zero;
            if (!IsDestroyed)
            {
                if (dockingTime > 0f)
                {
                    dockingTime -= deltaTime;
                    if (dockingTime <= 0f)
                        targetStationIndex = ResolveNextStation(targetStationIndex, dockingPoints.Length);
                }
                else
                {
                    Vector2 toDock = dockingPoints[targetStationIndex] - Position;
                    float distance = toDock.magnitude;
                    if (distance <= DockRadius && Velocity.sqrMagnitude <= 900f)
                    {
                        LastDockedStationIndex = targetStationIndex;
                        DockingArrivalSequence++;
                        dockingTime = 2.4f + (ShipId % 4) * 0.45f;
                    }
                    else if (distance > 0.001f)
                    {
                        Vector2 direction = toDock / distance;
                        float brakingDistance = Mathf.Max(0f, distance - DockRadius);
                        float arrivalSpeed = Mathf.Sqrt(2f * BrakingAcceleration * brakingDistance);
                        desiredVelocity = direction * Mathf.Min(MaximumSpeed, arrivalSpeed);
                        desiredVelocity += CalculateObstacleAvoidance(direction, obstacles) * AvoidanceStrength;
                        desiredVelocity += CalculateSeparation(neighbours) * 190f;
                        if (hasDynamicActor)
                            desiredVelocity += CalculateActorAvoidance(dynamicActorPosition, dynamicActorHalfSize) * 360f;
                        desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, MaximumSpeed);
                    }
                }
            }

            float acceleration = desiredVelocity.sqrMagnitude < Velocity.sqrMagnitude
                ? BrakingAcceleration
                : MaximumAcceleration;
            Velocity = Vector2.MoveTowards(Velocity, desiredVelocity, acceleration * deltaTime);
            Vector2 nextPosition = Position + Velocity * deltaTime;
            ResolveObstacleCollisions(ref nextPosition, obstacles);

            Vector2 travelHalfSize = DLWOrbitalSceneLayout.PlayerTravelHalfSize - new Vector2(90f, 90f);
            nextPosition.x = Mathf.Clamp(nextPosition.x, -travelHalfSize.x, travelHalfSize.x);
            nextPosition.y = Mathf.Clamp(nextPosition.y, -travelHalfSize.y, travelHalfSize.y);
            Position = nextPosition;

            if (Velocity.sqrMagnitude > 100f)
            {
                float desiredHeading = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg - 90f;
                Heading = Mathf.MoveTowardsAngle(Heading, desiredHeading, TurnDegreesPerSecond * deltaTime);
            }
        }

        private int ResolveNextStation(int currentStation, int stationCount)
        {
            if (onlineTargetStationIndex >= 0 && onlineTargetStationIndex < stationCount)
                return onlineTargetStationIndex;
            if (sourceStationIndex >= 0 && sourceStationIndex < stationCount &&
                processorStationIndex >= 0 && processorStationIndex < stationCount)
                return currentStation == processorStationIndex ? sourceStationIndex : processorStationIndex;

            int step = (ShipId & 1) == 0 ? 1 : stationCount - 1;
            return (currentStation + step) % stationCount;
        }

        private Vector2 CalculateObstacleAvoidance(Vector2 desiredDirection, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null)
                return Vector2.zero;

            Vector2 probeVelocity = Velocity.sqrMagnitude > 100f ? Velocity : desiredDirection * MaximumSpeed * 0.55f;
            Vector2 result = Vector2.zero;
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle != null && obstacle.TryGetAvoidance(
                        Position, probeVelocity, collisionHalfSize, AvoidanceLookAhead, ShipId, out Vector2 avoidance))
                    result += avoidance;
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private Vector2 CalculateSeparation(DLWAgrarianCargoAgentModel[] neighbours)
        {
            if (neighbours == null)
                return Vector2.zero;

            Vector2 result = Vector2.zero;
            for (int i = 0; i < neighbours.Length; i++)
            {
                DLWAgrarianCargoAgentModel other = neighbours[i];
                if (other == null || other == this || other.IsDestroyed)
                    continue;

                Vector2 delta = Position - other.Position;
                float distance = delta.magnitude;
                if (distance > 0.001f && distance < SeparationRadius)
                    result += delta / distance * (1f - distance / SeparationRadius);
            }
            return Vector2.ClampMagnitude(result, 1f);
        }

        private Vector2 CalculateActorAvoidance(Vector2 actorPosition, Vector2 actorHalfSize)
        {
            Vector2 delta = Position - actorPosition;
            float safeRadius = Mathf.Max(collisionHalfSize.x + actorHalfSize.x,
                collisionHalfSize.y + actorHalfSize.y) + 135f;
            float distance = delta.magnitude;
            if (distance <= 0.001f)
                return (ShipId & 1) == 0 ? Vector2.right : Vector2.left;
            if (distance >= safeRadius)
                return Vector2.zero;
            return delta / distance * (1f - distance / safeRadius);
        }

        private void ResolveObstacleCollisions(ref Vector2 position, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null)
                return;

            Vector2 velocity = Velocity;
            for (int pass = 0; pass < 2; pass++)
            {
                bool resolved = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle != null && obstacle.ResolveCollision(ref position, collisionHalfSize, ref velocity))
                        resolved = true;
                }
                if (!resolved)
                    break;
            }
            Velocity = velocity;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWAgrarianCargoShipEntity : MonoBehaviour, IDLWCombatTarget
    {
        private DLWAgrarianCargoAgentModel model;
        private RectTransform shipRoot;
        private Image body;
        private DLWPatrolEngineTrailGraphic engineTrail;
        private DLWImperialBiocargoV09Visual biocargoVisual;
        private DLWOrbitalObstacle collisionObstacle;
        private float damageFlash;

        public int CombatEntityId => model != null ? model.ShipId : 33000;
        public float CurrentHealth => model != null ? DLWAgrarianCargoRuntimeState.GetHealth(model.ShipId) : 0f;
        public float MaximumHealth => DLWAgrarianCargoRuntimeState.MaximumHealth;
        public bool IsDestroyed => CurrentHealth <= 0f;

        internal void Configure(DLWAgrarianCargoAgentModel agentModel, RectTransform root, Image shipBody,
            DLWPatrolEngineTrailGraphic trail, DLWOrbitalObstacle obstacle)
        {
            model = agentModel;
            shipRoot = root;
            body = shipBody;
            engineTrail = trail;
            biocargoVisual = DLWImperialBiocargoV09Visual.TryCreate(root, shipBody);
            if (biocargoVisual != null && engineTrail != null)
                engineTrail.enabled = false;
            collisionObstacle = obstacle;
            string role = root != null && root.name.IndexOf("Mining", StringComparison.OrdinalIgnoreCase) >= 0
                ? "ДОБЫВАЮЩИЙ КОРАБЛЬ №" + (agentModel != null ? agentModel.ShipId : 0)
                : "ТРАНСПОРТНЫЙ NPC-КОРАБЛЬ №" + (agentModel != null ? agentModel.ShipId : 0);
            DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                "npc-ship-" + (agentModel != null ? agentModel.ShipId : 0), role,
                "ПРОИЗВОДСТВЕННАЯ И РЕСУРСНАЯ СЛУЖБА", new Vector2(260f, 310f));
            if (model != null)
                DLWCombatTargetRegistry.Register(this);
        }

        internal void RefreshVisual(float deltaTime)
        {
            if (model == null || shipRoot == null)
                return;

            shipRoot.anchoredPosition = model.Position;
            shipRoot.localRotation = Quaternion.Euler(0f, 0f, model.Heading);
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, deltaTime * 2.8f);

            if (engineTrail != null)
                engineTrail.SetThrust(model.IsMoving ? model.Speed01 : 0f);
            biocargoVisual?.SetSpeed(model.IsMoving ? model.Velocity.magnitude : 0f);
            if (collisionObstacle != null)
                collisionObstacle.enabled = !IsDestroyed;
            if (body != null)
            {
                Color healthy = IsDestroyed ? new Color(0.34f, 0.36f, 0.34f, 0.58f) : Color.white;
                body.color = Color.Lerp(healthy, new Color(1f, 0.3f, 0.12f, 1f), damageFlash);
                biocargoVisual?.SetTint(body.color);
            }
        }

        public bool ApplyDamage(float amount)
        {
            if (model == null || amount <= 0f)
                return IsDestroyed;
            DLWAgrarianCargoRuntimeState.ApplyDamage(model.ShipId, amount);
            damageFlash = 1f;
            return IsDestroyed;
        }

        public void Repair(float amount)
        {
            if (model == null || amount <= 0f)
                return;
            DLWAgrarianCargoRuntimeState.Repair(model.ShipId, amount);
            if (collisionObstacle != null)
                collisionObstacle.enabled = !IsDestroyed;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWFarmlandsTrafficController : MonoBehaviour
    {
        private const string CargoSpriteResourcePath = "DynastyLegacy/dlw_agrarian_cargo_transport_v1";
        private const int ShipCount = 3;
        private static readonly Color EngineCyan = new Color(0.16f, 0.88f, 1f, 1f);

        private readonly List<DLWOrbitalObstacle> stationObstacles = new List<DLWOrbitalObstacle>(8);
        private readonly DLWAgrarianCargoAgentModel[] models = new DLWAgrarianCargoAgentModel[ShipCount];
        private readonly DLWAgrarianCargoShipEntity[] entities = new DLWAgrarianCargoShipEntity[ShipCount];
        private RectTransform[] stations;
        private Vector2[] dockingPoints;
        private RectTransform worldRoot;
        private bool built;

        private IEnumerator Start()
        {
            for (int attempt = 0; attempt < 240; attempt++)
            {
                worldRoot = FindWorldRoot(gameObject.scene);
                stations = FindStations(worldRoot);
                if (worldRoot != null && stations.Length >= 4)
                    break;
                yield return null;
            }

            if (worldRoot == null || stations == null || stations.Length < 4)
            {
                Debug.LogWarning("[DynastyLegacy] Farmlands traffic could not find the three production stations and processor.");
                yield break;
            }

            DLWBoboTavernLogisticsRuntime.Create(worldRoot,"33");
DLWThievesWaterRuntime.Create(worldRoot,"33");
            BuildTraffic();
        }

        private void BuildTraffic()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(CargoSpriteResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Agrarian cargo transport sprite is missing: " + CargoSpriteResourcePath);
                return;
            }

            stationObstacles.Clear();
            for (int i = 0; i < stations.Length; i++)
            {
                DLWOrbitalObstacle obstacle = stations[i].GetComponent<DLWOrbitalObstacle>();
                if (obstacle != null)
                    stationObstacles.Add(obstacle);
            }

            dockingPoints = new Vector2[stations.Length];
            UpdateDockingPoints();
            RectTransform trafficLayer = new GameObject("AgrarianCargoTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            trafficLayer.SetParent(worldRoot, false);
            Stretch(trafficLayer);

            for (int i = 0; i < ShipCount; i++)
            {
                int processorStation = stations.Length - 1;
                int sourceStation = i;
                int startStation = sourceStation;
                int targetStation = processorStation;
                Vector2 routeDirection = dockingPoints[targetStation] - dockingPoints[startStation];
                Vector2 side = routeDirection.sqrMagnitude > 0.001f
                    ? new Vector2(-routeDirection.y, routeDirection.x).normalized
                    : Vector2.right;
                Vector2 startPosition = dockingPoints[startStation] + side * (70f + i * 22f);

                DLWAgrarianCargoAgentModel model = new DLWAgrarianCargoAgentModel();
                model.Configure(3301 + i, startPosition, targetStation);
                model.ConfigureProcessorRoute(sourceStation, processorStation);
                models[i] = model;
                entities[i] = CreateShip(trafficLayer, sprite, model, i);
            }

            trafficLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
            built = true;
        }

        private void Update()
        {
            if (!built)
                return;

            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            UpdateDockingPoints();
            for (int i = 0; i < models.Length; i++)
            {
                if (DLWOnlineWorldRuntime.CanUseServerWorld &&
                    DLWOnlineAgriculturalFeederRuntime.TryGet(3301 + i,
                        out DLWOnlineAgriculturalFeederSnapshot onlineState))
                    models[i].ApplyOnlineRouteStage(onlineState.RouteStage);
                else
                    models[i].ClearOnlineRoute();
                models[i].Tick(deltaTime, dockingPoints, stationObstacles, models);
            }
            for (int i = 0; i < entities.Length; i++)
                entities[i].RefreshVisual(deltaTime);
        }

        private void UpdateDockingPoints()
        {
            for (int i = 0; i < stations.Length; i++)
            {
                RectTransform station = stations[i];
                Vector2 center = station.anchoredPosition;
                Vector2 towardMapCenter = center.sqrMagnitude > 0.001f ? -center.normalized : Vector2.up;
                float clearance = Mathf.Max(station.sizeDelta.x, station.sizeDelta.y) * 0.37f + 250f;
                dockingPoints[i] = center + towardMapCenter * clearance;
            }
        }

        private static DLWAgrarianCargoShipEntity CreateShip(RectTransform parent, Sprite sprite,
            DLWAgrarianCargoAgentModel model, int index)
        {
            RectTransform root = new GameObject("AgrarianCargoShip_" + (index + 1).ToString("00"), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = model.Position;
            root.sizeDelta = new Vector2(112f, 168f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = new Vector2(0.5f, 0f);
            trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 11f);
            trailRect.sizeDelta = new Vector2(24f, 92f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(EngineCyan.r, EngineCyan.g, EngineCyan.b, 0f);

            Image body = CreateImage(root, "CargoTransportBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);

            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, new Vector2(34f, 52f));
            DLWAgrarianCargoShipEntity entity = root.gameObject.AddComponent<DLWAgrarianCargoShipEntity>();
            entity.Configure(model, root, body, trail, obstacle);
            return entity;
        }

        private static RectTransform FindWorldRoot(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                RectTransform[] rects = roots[i].GetComponentsInChildren<RectTransform>(true);
                for (int j = 0; j < rects.Length; j++)
                {
                    if (rects[j].name == "WorldObjects")
                        return rects[j];
                }
            }
            return null;
        }

        private static RectTransform[] FindStations(RectTransform root)
        {
            if (root == null)
                return Array.Empty<RectTransform>();
            Transform structures = root.Find("LocationStructures");
            if (structures == null)
                return Array.Empty<RectTransform>();

            List<RectTransform> result = new List<RectTransform>(4);
            for (int i = 0; i < structures.childCount; i++)
            {
                if (structures.GetChild(i) is RectTransform station && station.GetComponent<DLWOrbitalObstacle>() != null)
                    result.Add(station);
            }
            result.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
            return result.ToArray();
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
