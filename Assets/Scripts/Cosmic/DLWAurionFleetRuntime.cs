using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    [Serializable]
    internal sealed class DLWAurionFleetShipRecord
    {
        public string orderId;
        public int shipId;
        public bool heavyCargo;
        public bool active;
        public float health;
        public long commissionedUtcTicks;
    }

    [Serializable]
    internal sealed class DLWAurionFleetState
    {
        public int version = 1;
        public int nextShipId = 1800;
        public long revision;
        public List<DLWAurionFleetShipRecord> ships = new List<DLWAurionFleetShipRecord>();

        internal void EnsureValid()
        {
            version = Mathf.Max(1, version);
            nextShipId = Mathf.Max(1800, nextShipId);
            revision = Math.Max(0L, revision);
            ships ??= new List<DLWAurionFleetShipRecord>();
            ships.RemoveAll(ship => ship == null || string.IsNullOrWhiteSpace(ship.orderId) || ship.shipId <= 0);
        }
    }

    /// <summary>
    /// Профильный реестр гражданского флота. Отдельный реестр позволяет позднее заменить
    /// локальное сохранение серверным ответом, не связывая производство с визуальными объектами.
    /// </summary>
    internal static class DLWAurionFleetRegistry
    {
        private const string StorageKey = "DynastyLegacy.AurionFleet.v1";
        internal const int MaximumMiningShips = 6;
        internal const int MaximumCargoShips = 3;
        internal static event Action Changed;

        internal static bool CanReserve(bool heavyCargo, out string reason)
        {
            DLWAurionFleetState state = Load();
            int count = 0;
            for (int i = 0; i < state.ships.Count; i++)
                if (state.ships[i].heavyCargo == heavyCargo) count++;
            int maximum = heavyCargo ? MaximumCargoShips : MaximumMiningShips;
            if (count >= maximum)
            {
                reason = heavyCargo
                    ? "Штат грузовой эскадры сектора 16 уже заполнен."
                    : "Штат добывающей эскадры сектора 16 уже заполнен.";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        internal static int ReserveShip(string orderId, bool heavyCargo)
        {
            if (string.IsNullOrWhiteSpace(orderId))
                return 0;
            DLWAurionFleetState state = Load();
            DLWAurionFleetShipRecord existing = state.ships.Find(ship =>
                string.Equals(ship.orderId, orderId, StringComparison.Ordinal));
            if (existing != null)
                return existing.shipId;
            if (!CanReserve(heavyCargo, out _))
                return 0;
            DLWAurionFleetShipRecord record = new DLWAurionFleetShipRecord
            {
                orderId = orderId.Trim(),
                shipId = state.nextShipId++,
                heavyCargo = heavyCargo,
                active = false,
                health = heavyCargo ? 520f : 260f
            };
            state.ships.Add(record);
            Commit(state);
            return record.shipId;
        }

        internal static void ActivateShip(string orderId, bool heavyCargo, int shipId)
        {
            if (string.IsNullOrWhiteSpace(orderId) || shipId <= 0)
                return;
            DLWAurionFleetState state = Load();
            DLWAurionFleetShipRecord record = state.ships.Find(ship =>
                string.Equals(ship.orderId, orderId, StringComparison.Ordinal));
            if (record == null)
            {
                record = new DLWAurionFleetShipRecord
                {
                    orderId = orderId.Trim(), shipId = shipId, heavyCargo = heavyCargo,
                    health = heavyCargo ? 520f : 260f
                };
                state.ships.Add(record);
            }
            if (record.active)
                return;
            record.active = true;
            record.commissionedUtcTicks = TimeService.GetUtcNowTicks();
            Commit(state);
        }

        internal static List<DLWAurionFleetShipRecord> GetActiveShips()
        {
            DLWAurionFleetState state = Load();
            return state.ships.FindAll(ship => ship.active);
        }

        internal static long Revision => Load().revision;

        private static DLWAurionFleetState Load()
        {
            string json = PlayerPrefs.GetString(ClientProfileScope.AppendToKey(StorageKey), string.Empty);
            DLWAurionFleetState state = string.IsNullOrWhiteSpace(json)
                ? null
                : JsonUtility.FromJson<DLWAurionFleetState>(json);
            state ??= new DLWAurionFleetState();
            state.EnsureValid();
            return state;
        }

        private static void Commit(DLWAurionFleetState state)
        {
            state.EnsureValid();
            state.revision++;
            PlayerPrefs.SetString(ClientProfileScope.AppendToKey(StorageKey), JsonUtility.ToJson(state));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWAurionDeploymentSceneBootstrap : MonoBehaviour
    {
        private const string MinerSpritePath = "DynastyLegacy/dlw_resource_mining_ship_v1";
        private const string CargoSpritePath = "DynastyLegacy/dlw_resource_cargo_ship_v1";
        private readonly List<DLWOrbitalObstacle> obstacles = new List<DLWOrbitalObstacle>(32);
        private DLWCraftsmenProductionService production;
        private DLWResourceLogisticsShipModel model;
        private DLWResourceLogisticsShipEntity entity;
        private RectTransform worldRoot;
        private RectTransform visualLayer;
        private TMP_Text routeLabel;
        private string visualOrderId = string.Empty;
        private int visualStage = -1;
        private string sceneName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureForScene(scene);

        private static void EnsureForScene(Scene scene)
        {
            if (!IsDeploymentScene(scene.name) ||
                FindAnyObjectByType<DLWAurionDeploymentSceneBootstrap>(FindObjectsInactive.Include) != null)
                return;
            GameObject root = new GameObject("DLWAurionDeploymentRuntime");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<DLWAurionDeploymentSceneBootstrap>();
        }

        private static bool IsDeploymentScene(string candidate)
        {
            return candidate == DynastyDistrictCatalog.CraftsmenDistrictScene ||
                candidate == DynastyDistrictCatalog.ResourceFieldsScene || candidate == "DLW_GateGuard";
        }

        private void Start()
        {
            sceneName = gameObject.scene.name;
            production = DLWCraftsmenProductionService.Ensure();
            StartCoroutine(FindWorldRoot());
        }

        private System.Collections.IEnumerator FindWorldRoot()
        {
            for (int attempt = 0; attempt < 180; attempt++)
            {
                RectTransform[] candidates = Resources.FindObjectsOfTypeAll<RectTransform>();
                for (int i = 0; i < candidates.Length; i++)
                {
                    RectTransform candidate = candidates[i];
                    if (candidate != null && candidate.name == "WorldObjects" && candidate.gameObject.scene == gameObject.scene)
                    {
                        worldRoot = candidate;
                        yield break;
                    }
                }
                yield return null;
            }
        }

        private void Update()
        {
            if (production == null || worldRoot == null)
                return;
            DLWProductionOrder order = production.GetActiveOrder();
            if (order == null || order.State != DLWProductionOrderState.InTransit || !BelongsToCurrentScene(order.deploymentStage))
            {
                ClearVisual();
                return;
            }
            if (visualLayer == null || visualStage != order.deploymentStage || visualOrderId != order.orderId)
                BuildVisual(order);
            if (model == null || entity == null)
                return;
            GetRoute(order.deploymentStage, order.deployedShipId, out _, out Vector2 target);
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            model.Tick(deltaTime, true, target, obstacles, new[] { model });
            entity.RefreshVisual(deltaTime);
            if (routeLabel != null)
                routeLabel.text = RouteLabel(order.deploymentStage) + "  ·  " +
                    Mathf.RoundToInt(production.GetDeploymentProgress01(order) * 100f) + "%";
        }

        private bool BelongsToCurrentScene(int stage)
        {
            if (stage == 0) return sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene;
            if (stage == 1)
            {
                if (sceneName != "DLW_GateGuard") return false;
                string entry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sceneName,
                    PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
                return entry == DynastyOrbitCatalog.RightGuardEntryId;
            }
            return stage == 2 && sceneName == DynastyDistrictCatalog.ResourceFieldsScene;
        }

        private void BuildVisual(DLWProductionOrder order)
        {
            ClearVisual();
            bool heavy = string.Equals(order.recipeId, DLWCraftsmenProductionCatalog.CargoShipRecipeId, StringComparison.Ordinal);
            Sprite sprite = global::DownloadedResources.Load<Sprite>(heavy ? CargoSpritePath : MinerSpritePath);
            if (sprite == null) return;
            obstacles.Clear();
            DLWOrbitalObstacle[] values = worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true);
            for (int i = 0; i < values.Length; i++) obstacles.Add(values[i]);
            GetRoute(order.deploymentStage, order.deployedShipId, out Vector2 start, out Vector2 end);
            float t = production.GetDeploymentProgress01(order);
            t = t * t * (3f - 2f * t);
            Vector2 initial = Vector2.Lerp(start, end, t);
            model = new DLWResourceLogisticsShipModel(order.deployedShipId, heavy, string.Empty, initial);

            visualLayer = new GameObject("AurionNewShipTransitLayer", typeof(RectTransform)).GetComponent<RectTransform>();
            visualLayer.SetParent(worldRoot, false);
            Stretch(visualLayer);
            RectTransform shipRoot = new GameObject("AurionCommissionedShip_" + order.deployedShipId, typeof(RectTransform)).GetComponent<RectTransform>();
            shipRoot.SetParent(visualLayer, false);
            shipRoot.anchorMin = shipRoot.anchorMax = shipRoot.pivot = new Vector2(0.5f, 0.5f);
            shipRoot.anchoredPosition = initial;
            shipRoot.sizeDelta = heavy ? new Vector2(128f, 190f) : new Vector2(98f, 148f);

            RectTransform trailRect = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic)).GetComponent<RectTransform>();
            trailRect.SetParent(shipRoot, false);
            trailRect.anchorMin = trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 11f);
            trailRect.sizeDelta = heavy ? new Vector2(30f, 105f) : new Vector2(24f, 90f);
            DLWPatrolEngineTrailGraphic trail = trailRect.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(heavy ? 0.16f : 1f, heavy ? 0.88f : 0.62f, heavy ? 1f : 0.18f, 0f);
            Image body = CreateImage(shipRoot, "ShipBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            if (heavy)
            {
                DLWImperialCargoV12Visual cargoVisual = DLWImperialCargoV12Visual.TryCreate(shipRoot, body);
                if (cargoVisual != null)
                    trail.enabled = false;
            }
            DLWOrbitalObstacle collision = shipRoot.gameObject.AddComponent<DLWOrbitalObstacle>();
            collision.Configure(Vector2.zero, heavy ? new Vector2(46f, 66f) : new Vector2(34f, 52f));
            TMP_Text status = CreateText(visualLayer, "AurionShipStatus", string.Empty, 11f);
            status.rectTransform.anchorMin = status.rectTransform.anchorMax = status.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            status.rectTransform.sizeDelta = new Vector2(430f, 38f);
            status.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, heavy ? -125f : -105f));
            routeLabel = CreateText(visualLayer, "AurionShipRoute", RouteLabel(order.deploymentStage), 13f);
            routeLabel.rectTransform.anchorMin = routeLabel.rectTransform.anchorMax = routeLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            routeLabel.rectTransform.sizeDelta = new Vector2(580f, 42f);
            routeLabel.color = new Color(0.28f, 0.92f, 0.66f, 1f);
            routeLabel.gameObject.AddComponent<DLWHiveLabelFollower>().Configure(shipRoot, new Vector2(0f, heavy ? -160f : -140f));
            entity = shipRoot.gameObject.AddComponent<DLWResourceLogisticsShipEntity>();
            entity.Configure(model, shipRoot, body, status, trail, collision);
            visualOrderId = order.orderId;
            visualStage = order.deploymentStage;
            visualLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
        }

        private void GetRoute(int stage, int shipId, out Vector2 start, out Vector2 end)
        {
            if (stage == 0)
            {
                DLWCraftsmenIndustrialShipyard shipyard = FindAnyObjectByType<DLWCraftsmenIndustrialShipyard>(FindObjectsInactive.Include);
                start = shipyard != null ? shipyard.GetLaunchPoint(shipId) : new Vector2(980f, 880f);
                end = new Vector2(5200f, 0f);
                return;
            }
            if (stage == 1)
            {
                start = new Vector2(-5200f, 0f);
                end = new Vector2(5200f, 0f);
                return;
            }
            start = new Vector2(-5200f, 0f);
            Transform refinery = worldRoot != null ? worldRoot.Find("LocationStructures/ResourceStation_02_ArkOfAlloy") : null;
            end = refinery is RectTransform rect ? rect.anchoredPosition + new Vector2(-650f, 220f) : new Vector2(-300f, -1700f);
        }

        private static string RouteLabel(int stage)
        {
            if (stage == 0) return "НОВЫЙ БОРТ · «АУРИОН» → " + DynastyOrbitCatalog.RightGuardDisplayName;
            if (stage == 1) return "ПЕРЕГОН · 11 → " + DynastyOrbitCatalog.RightGuardDisplayName + " → 16";
            return "ПРИБЫТИЕ · " + DynastyOrbitCatalog.RightGuardDisplayName + " → «КОВЧЕГ СПЛАВА»";
        }

        private void ClearVisual()
        {
            if (visualLayer != null) Destroy(visualLayer.gameObject);
            visualLayer = null;
            routeLabel = null;
            entity = null;
            model = null;
            visualOrderId = string.Empty;
            visualStage = -1;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            root.transform.SetParent(parent, false);
            TextMeshProUGUI text = root.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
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
}
