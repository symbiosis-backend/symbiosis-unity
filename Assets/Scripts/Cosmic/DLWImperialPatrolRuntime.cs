using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal static class DLWImperialWorldClock
    {
        private static bool hasServerTime;
        private static double serverSeconds;
        private static double realtimeSeconds;
        private static double pendingCorrectionSeconds;
        private static double lastReturnedSeconds;

        private const double MaximumRoundTripSeconds = 2d;
        private const double MaximumPendingCorrectionSeconds = 1.5d;
        private const double CorrectionRatePerSecond = 0.12d;

        internal static double UtcNowSeconds
        {
            get
            {
                if (!hasServerTime)
                    return new DateTimeOffset(TimeService.GetUtcNow()).ToUnixTimeMilliseconds() / 1000d;

                Advance(Time.realtimeSinceStartupAsDouble);
                return lastReturnedSeconds;
            }
        }

        internal static void ApplyServerIso8601(string serverTime)
        {
            // Untimed REST responses do not provide enough information to compensate
            // network latency. Use one only for the initial seed; heartbeat samples
            // carry their request start time and keep the monotonic clock corrected.
            if (hasServerTime)
                return;
            ApplyServerIso8601(serverTime, -1d);
        }

        internal static void ApplyServerIso8601(string serverTime, double requestStartedRealtime)
        {
            if (string.IsNullOrWhiteSpace(serverTime) ||
                !DateTimeOffset.TryParse(serverTime, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
                return;

            double receivedRealtime = Time.realtimeSinceStartupAsDouble;
            double roundTripSeconds = requestStartedRealtime >= 0d
                ? Math.Max(0d, Math.Min(MaximumRoundTripSeconds, receivedRealtime - requestStartedRealtime))
                : 0d;
            // The timestamp is produced before the response reaches the device. Half of the
            // measured round trip is a stable approximation of the one-way network delay.
            double sampledServerSeconds = parsed.ToUnixTimeMilliseconds() / 1000d + roundTripSeconds * 0.5d;

            if (!hasServerTime)
            {
                hasServerTime = true;
                serverSeconds = sampledServerSeconds;
                realtimeSeconds = receivedRealtime;
                pendingCorrectionSeconds = 0d;
                lastReturnedSeconds = sampledServerSeconds;
                return;
            }

            Advance(receivedRealtime);
            double errorSeconds = sampledServerSeconds - serverSeconds;
            pendingCorrectionSeconds = Math.Max(-MaximumPendingCorrectionSeconds,
                Math.Min(MaximumPendingCorrectionSeconds, errorSeconds));
        }

        private static void Advance(double nowRealtime)
        {
            double elapsed = Math.Max(0d, Math.Min(5d, nowRealtime - realtimeSeconds));
            if (elapsed <= 0d)
                return;

            double maximumCorrection = elapsed * CorrectionRatePerSecond;
            double correction = Math.Max(-maximumCorrection,
                Math.Min(maximumCorrection, pendingCorrectionSeconds));
            // Even a negative correction only slows the clock; it can never make the world run backwards.
            serverSeconds += elapsed + correction;
            pendingCorrectionSeconds -= correction;
            realtimeSeconds = nowRealtime;
            if (serverSeconds < lastReturnedSeconds)
                serverSeconds = lastReturnedSeconds;
            lastReturnedSeconds = serverSeconds;
        }
    }

    internal static class DLWImperialPatrolSchedule
    {
        internal const float CycleSeconds = 160f;
        internal const float GateDepartureEnd = 28f;
        internal const float SlumsOutboundEnd = 58f;
        internal const float BranchPatrolEnd = 100f;
        internal const float SlumsReturnEnd = 128f;
        internal const float GateReturnEnd = 154f;

        internal static float CurrentPhase(double utcSeconds)
        {
            double cycles = Math.Floor(utcSeconds / CycleSeconds);
            return (float)(utcSeconds - cycles * CycleSeconds);
        }
    }

    internal static class DLWMilitaryPatrolCatalog
    {
        internal const int FirstEntityId = 100;
        internal const int EntityCount = 16;

        private static readonly string[] Roles =
        {
            "Сторожевой корабль Оплот-1", "Сторожевой корабль Оплот-2",
            "Дежурный корабль левого ангара", "Дежурный корабль правого ангара",
            "Левое звено ведущий", "Левое звено ведомый-1", "Левое звено ведомый-2",
            "Правое звено ведущий", "Правое звено ведомый-1", "Правое звено ведомый-2",
            "Транспорт снабжения", "Медицинский челнок", "Ремонтный дрон-1", "Ремонтный дрон-2",
            "Учебный корабль-1", "Учебный корабль-2"
        };

        internal static string GetRole(int entityId)
        {
            int index = entityId - FirstEntityId;
            return index >= 0 && index < Roles.Length ? Roles[index] : "Военный корабль";
        }

        internal static string BuildStatusText()
        {
            float leftHealth = 0f;
            float rightHealth = 0f;
            int leftAlive = 0;
            int rightAlive = 0;
            for (int i = 4; i <= 9; i++)
            {
                float health = DLWImperialPatrolRuntimeState.GetHealth(FirstEntityId + i);
                if (i <= 6)
                {
                    leftHealth += health;
                    if (health > 0f) leftAlive++;
                }
                else
                {
                    rightHealth += health;
                    if (health > 0f) rightAlive++;
                }
            }

            float phase = DLWImperialPatrolSchedule.CurrentPhase(DLWImperialWorldClock.UtcNowSeconds);
            string task = phase < 12f ? "подготовка и очередь запуска" :
                phase < 30f ? "формирование звена" :
                phase < 56f ? "движение к пространственным кольцам" :
                phase < 96f ? "патрулирование соседних секторов" :
                phase < 132f ? "возвращение в комплекс" : "последовательный вход в ангары";
            int maximum = Mathf.RoundToInt(DLWImperialPatrolRuntimeState.PatrolMaximumHealth * 3f);
            return "<b>ДОСТУПНЫЕ ПАТРУЛЬНЫЕ ЗВЕНЬЯ</b>\n\n" +
                "ЛЕВОЕ ЗВЕНО   ·   " + leftAlive + "/3 корабля   ·   здоровье " + Mathf.RoundToInt(leftHealth) + "/" + maximum +
                "\nЗадача: " + task + "   ·   направление: западное кольцо\n\n" +
                "ПРАВОЕ ЗВЕНО  ·   " + rightAlive + "/3 корабля   ·   здоровье " + Mathf.RoundToInt(rightHealth) + "/" + maximum +
                "\nЗадача: " + task + "   ·   направление: Ремесленные верфи №11 / " + DynastyOrbitCatalog.RightGuardDisplayName + "\n\n" +
                "Постоянная охрана: 4 корабля   ·   транспорт снабжения: в работе   ·   медицинский челнок: готов   ·   ремонтные дроны: активны";
        }
    }

    internal static class DLWGarrisonPatrolCatalog
    {
        internal const int FirstEntityId = 200;
        internal const int EntityCount = 12;

        private static readonly string[] Roles =
        {
            "Страж крепости Оплот-23А", "Страж крепости Оплот-23Б",
            "Западное звено ведущий", "Западное звено ведомый-1", "Западное звено ведомый-2",
            "Южное звено ведущий", "Южное звено ведомый-1", "Южное звено ведомый-2",
            "Резервный перехватчик А", "Резервный перехватчик Б",
            "Корабль быстрого реагирования А", "Корабль быстрого реагирования Б"
        };

        internal static string GetRole(int entityId)
        {
            int index = entityId - FirstEntityId;
            return index >= 0 && index < Roles.Length ? Roles[index] : "Корабль Имперского гарнизона";
        }
    }

    internal enum DLWInquisitionPatrolRole
    {
        Scanner,
        Guardian,
        Suppressor
    }

    internal static class DLWInquisitionPatrolCatalog
    {
        internal const int FirstEntityId = 300;
        internal const int EntityCount = 15;
        internal const float SectorSeconds = 68f;

        private static readonly string[] Names =
        {
            "Всевидящий Корень", "Эгида Приговора", "Оковы Безмолвия",
            "Око Последней Истины", "Бастион Белого Круга", "Печать Неподвижности",
            "Зрение Золотого Трона", "Щит Девяти Клятв", "Узы Последнего Слова",
            "Око Чистого Пути", "Щит Белого Собора", "Печать Смирения",
            "Взор Хранителя", "Бастион Золотого Корня", "Узы Имперского Закона"
        };

        private static readonly string[] SquadNames =
        {
            "ПРАВОЕ ЗВЕНО «ВЕРДИКТ»",
            "ЛЕВОЕ ЗВЕНО «ДОГМАТ»",
            "ВНУТРЕННЕЕ ЗВЕНО «КАНОН»",
            "ЛЕВОЕ ЗЕЛЁНОЕ ЗВЕНО «ЗАВЕТ»",
            "ПРАВОЕ ЗЕЛЁНОЕ ЗВЕНО «ОПЛОТ»"
        };

        internal static bool Contains(int entityId) =>
            entityId >= FirstEntityId && entityId < FirstEntityId + EntityCount;

        internal static int GetSquadIndex(int entityId) => Mathf.Clamp((entityId - FirstEntityId) / 3, 0, 4);

        internal static int GetRoleIndex(int entityId) => Mathf.Clamp((entityId - FirstEntityId) % 3, 0, 2);

        internal static DLWInquisitionPatrolRole GetRole(int entityId) =>
            (DLWInquisitionPatrolRole)GetRoleIndex(entityId);

        internal static string GetName(int entityId)
        {
            int index = entityId - FirstEntityId;
            return index >= 0 && index < Names.Length ? Names[index] : "Корабль Имперской Инквизиции";
        }

        internal static string GetSquadName(int entityId) => SquadNames[GetSquadIndex(entityId)];

        internal static string GetRoleTitle(int entityId)
        {
            switch (GetRole(entityId))
            {
                case DLWInquisitionPatrolRole.Scanner: return "СКАНЕР ИНКВИЗИЦИИ";
                case DLWInquisitionPatrolRole.Guardian: return "ЗАЩИТНИК ЗВЕНА";
                default: return "КОРАБЛЬ ПОДАВЛЕНИЯ";
            }
        }

        internal static string GetSpriteResourcePath(int entityId)
        {
            switch (GetRole(entityId))
            {
                case DLWInquisitionPatrolRole.Scanner:
                    return "DynastyLegacy/dlw_inquisition_scanner_v1";
                case DLWInquisitionPatrolRole.Guardian:
                    return "DynastyLegacy/dlw_inquisition_guardian_v1";
                default:
                    return "DynastyLegacy/dlw_inquisition_suppressor_v1";
            }
        }

        internal static float GetMaximumHealth(int entityId)
        {
            switch (GetRole(entityId))
            {
                case DLWInquisitionPatrolRole.Scanner: return 320f;
                case DLWInquisitionPatrolRole.Guardian: return 720f;
                default: return 460f;
            }
        }

        internal static Vector2 GetVisualSize(int entityId)
        {
            switch (GetRole(entityId))
            {
                case DLWInquisitionPatrolRole.Scanner: return new Vector2(104f, 156f);
                case DLWInquisitionPatrolRole.Guardian: return new Vector2(148f, 148f);
                default: return new Vector2(168f, 112f);
            }
        }

        internal static Vector2 GetCollisionHalfSize(int entityId)
        {
            Vector2 size = GetVisualSize(entityId);
            return size * 0.31f;
        }
    }

    internal static class DLWImperialPatrolBootstrap
    {
        private const string ShadowsScene = "DLW_ShadowsQuarter";
        private const string VineyardsScene = "DLW_Vineyards";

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
            if (!IsPatrolScene(scene.name))
                return;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].GetComponentInChildren<DLWImperialPatrolView>(true) != null)
                    return;
            }

            GameObject host = new GameObject("DLW_ImperialPatrolRuntime");
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<DLWImperialPatrolView>().Initialize(scene.name);
        }

        private static bool IsPatrolScene(string sceneName)
        {
            // ARGUS has its own dedicated outpost composition. The legacy decorative
            // patrol must not be layered over PRIME/CRYO/VITA/FERRUM; real online
            // characters and contract logistics are rendered by their own systems.
            return sceneName == DynastyDistrictCatalog.SlumsScene
                || sceneName == DynastyDistrictCatalog.ResidentialDistrictScene
                || sceneName == VineyardsScene
                || sceneName == ShadowsScene
                || sceneName == DynastyDistrictCatalog.InterstellarCaravanseraiScene
                || sceneName == DynastyDistrictCatalog.MilitaryDistrictScene
                || sceneName == DynastyDistrictCatalog.ImperialGarrisonScene
                || sceneName == DynastyDistrictCatalog.RecreationZoneScene
                || sceneName == DynastyDistrictCatalog.DiplomaticDistrictScene
                || sceneName == "DLW_LibraryMagicHouse"
                || sceneName == DynastyDistrictCatalog.TreasuryMintScene
                || sceneName == DynastyDistrictCatalog.MarketScene
                || sceneName == "DLW_RichQuarter"
                || sceneName == DynastyDistrictCatalog.ImperialPalaceScene
                || sceneName == DynastyDistrictCatalog.AcademiesScene
                || sceneName == DynastyDistrictCatalog.SolarCrownScene
                || sceneName == DynastyDistrictCatalog.ArenaScene
                || sceneName == DynastyDistrictCatalog.ImperialStorageScene
                || sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene
                || sceneName == "DLW_CityHospital";
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialPatrolView : MonoBehaviour
    {
        private const string PatrolShipResourcePath = "DynastyLegacy/dlw_imperial_patrol_ship_v1";
        private const string ShadowsScene = "DLW_ShadowsQuarter";
        private const string VineyardsScene = "DLW_Vineyards";
        private static readonly Color EngineCyan = new Color(0.16f, 0.86f, 1f, 1f);

        private sealed class ShipVisual
        {
            internal int Id;
            internal RectTransform Root;
            internal DLWImperialPatrolShipEntity Entity;
        }

        private ShipVisual[] ships = new ShipVisual[0];
        private DLWImperialPatrolShipEntity[] shipEntities = new DLWImperialPatrolShipEntity[0];
        private readonly List<DLWOrbitalObstacle> navigationObstacles = new List<DLWOrbitalObstacle>(32);
        private string sceneName;
        private string currentEntryNode;
        private RectTransform worldRoot;
        private RectTransform patrolLayer;
        private bool built;
        private float nextObstacleRefreshTime;

        internal void Initialize(string activeSceneName)
        {
            sceneName = activeSceneName;
            currentEntryNode = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
        }

        private IEnumerator Start()
        {
            for (int attempt = 0; attempt < 180 && worldRoot == null; attempt++)
            {
                worldRoot = FindWorldRoot(gameObject.scene);
                if (worldRoot == null)
                    yield return null;
            }

            if (worldRoot == null)
            {
                Debug.LogWarning("[DynastyLegacy] Patrol view could not find WorldObjects in " + sceneName);
                yield break;
            }

            BuildPatrolLayer();
        }

        private void BuildPatrolLayer()
        {
            Sprite sprite = global::DownloadedResources.Load<Sprite>(PatrolShipResourcePath);
            if (sprite == null)
            {
                Debug.LogError("[DynastyLegacy] Imperial patrol ship sprite is missing: " + PatrolShipResourcePath);
                return;
            }

            patrolLayer = new GameObject("ImperialPatrolTraffic", typeof(RectTransform)).GetComponent<RectTransform>();
            patrolLayer.SetParent(worldRoot, false);
            Stretch(patrolLayer);

            int[] shipIds = ResolveShipIds(sceneName, currentEntryNode);
            ships = new ShipVisual[shipIds.Length];
            shipEntities = new DLWImperialPatrolShipEntity[shipIds.Length];
            for (int i = 0; i < shipIds.Length; i++)
            {
                Sprite shipSprite = DLWInquisitionPatrolCatalog.Contains(shipIds[i])
                    ? global::DownloadedResources.Load<Sprite>(DLWInquisitionPatrolCatalog.GetSpriteResourcePath(shipIds[i]))
                    : sprite;
                if (shipSprite == null)
                {
                    Debug.LogError("[DynastyLegacy] Patrol ship sprite is missing for entity " + shipIds[i]);
                    continue;
                }
                ships[i] = CreateShipVisual(patrolLayer, shipSprite, shipIds[i]);
                shipEntities[i] = ships[i].Entity;
            }

            navigationObstacles.Clear();
            navigationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
            nextObstacleRefreshTime = Time.unscaledTime + 0.8f;

            patrolLayer.SetAsLastSibling();
            DLWPlayerCapsuleController player = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (player != null)
            {
                player.transform.SetAsLastSibling();
                player.RefreshObstacles();
            }
            built = true;
            UpdatePatrols();
        }

        private static int[] ResolveShipIds(string activeScene, string entryNode)
        {
            int[] standardIds = ResolveStandardShipIds(activeScene, entryNode);
            if (!IsInquisitionRouteScene(activeScene))
                return standardIds;

            int[] combined = new int[standardIds.Length + DLWInquisitionPatrolCatalog.EntityCount];
            Array.Copy(standardIds, combined, standardIds.Length);
            for (int i = 0; i < DLWInquisitionPatrolCatalog.EntityCount; i++)
                combined[standardIds.Length + i] = DLWInquisitionPatrolCatalog.FirstEntityId + i;
            return combined;
        }

        private static int[] ResolveStandardShipIds(string activeScene, string entryNode)
        {
            if (activeScene == DynastyDistrictCatalog.GateScene)
                return entryNode == DynastyOrbitCatalog.NorthGateEntryId
                    ? new[] { 20, 21, 22, 23, 24, 25, 26, 27, 28, 29 }
                    : new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
            if (activeScene == "DLW_GateGuard")
                return entryNode == DynastyOrbitCatalog.LeftGuardEntryId
                    ? new[] { 10, 11, 12, 13, 14 }
                    : new[] { 15, 16, 17, 18, 19 };
            if (activeScene == ShadowsScene)
                return new[] { 0, 1, 2, 12, 13, 14 };
            if (activeScene == DynastyDistrictCatalog.PlanetarySpaceportScene)
                return new[] { 3, 4, 5, 17, 18, 19 };
            if (activeScene == DynastyDistrictCatalog.InterstellarCaravanseraiScene)
                return new[] { 3, 4, 5 };
            if (activeScene == VineyardsScene)
                return new[] { 20, 21, 22, 23, 24, 25 };
            if (activeScene == DynastyDistrictCatalog.MilitaryDistrictScene)
            {
                // The old local fleet orbited stations removed for the shipyard rebuild.
                // Through-route Inquisition traffic is still added by ResolveShipIds.
                return Array.Empty<int>();
            }
            if (activeScene == DynastyDistrictCatalog.ImperialGarrisonScene)
            {
                int[] garrisonIds = new int[DLWGarrisonPatrolCatalog.EntityCount];
                for (int i = 0; i < garrisonIds.Length; i++)
                    garrisonIds[i] = DLWGarrisonPatrolCatalog.FirstEntityId + i;
                return garrisonIds;
            }
            if (activeScene == DynastyDistrictCatalog.ResidentialDistrictScene)
                return new[] { 41, 42, 43 };
            if (activeScene == DynastyDistrictCatalog.SlumsScene)
                return new[] { 0, 1, 2, 3, 4, 5 };
            return new int[0];
        }

        private static bool IsInquisitionRouteScene(string activeScene)
        {
            return activeScene == DynastyDistrictCatalog.RecreationZoneScene
                || activeScene == DynastyDistrictCatalog.DiplomaticDistrictScene
                || activeScene == "DLW_LibraryMagicHouse"
                || activeScene == DynastyDistrictCatalog.ImperialGarrisonScene
                || activeScene == DynastyDistrictCatalog.TreasuryMintScene
                || activeScene == DynastyDistrictCatalog.MarketScene
                || activeScene == DynastyDistrictCatalog.MilitaryDistrictScene
                || activeScene == "DLW_RichQuarter"
                || activeScene == DynastyDistrictCatalog.ImperialPalaceScene
                || activeScene == DynastyDistrictCatalog.ResidentialDistrictScene
                || activeScene == DynastyDistrictCatalog.AcademiesScene
                || activeScene == DynastyDistrictCatalog.SolarCrownScene
                || activeScene == DynastyDistrictCatalog.ArenaScene
                || activeScene == DynastyDistrictCatalog.ImperialStorageScene
                || activeScene == DynastyDistrictCatalog.CraftsmenDistrictScene
                || activeScene == "DLW_CityHospital";
        }

        private static ShipVisual CreateShipVisual(RectTransform parent, Sprite sprite, int id)
        {
            string objectName = DLWInquisitionPatrolCatalog.Contains(id)
                ? DLWInquisitionPatrolCatalog.GetName(id).Replace(' ', '_')
                : id >= DLWGarrisonPatrolCatalog.FirstEntityId
                ? DLWGarrisonPatrolCatalog.GetRole(id).Replace(' ', '_')
                : id >= DLWMilitaryPatrolCatalog.FirstEntityId
                ? DLWMilitaryPatrolCatalog.GetRole(id).Replace(' ', '_')
                : "ImperialPatrolShip_" + (id + 1).ToString("00");
            RectTransform root = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = new Vector2(0.5f, 0.5f);
            root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = DLWInquisitionPatrolCatalog.Contains(id)
                ? DLWInquisitionPatrolCatalog.GetVisualSize(id)
                : new Vector2(88f, 132f);

            GameObject trailObject = new GameObject("EngineTrail", typeof(RectTransform), typeof(CanvasRenderer), typeof(DLWPatrolEngineTrailGraphic));
            RectTransform trailRect = trailObject.GetComponent<RectTransform>();
            trailRect.SetParent(root, false);
            trailRect.anchorMin = new Vector2(0.5f, 0f);
            trailRect.anchorMax = new Vector2(0.5f, 0f);
            trailRect.pivot = new Vector2(0.5f, 1f);
            trailRect.anchoredPosition = new Vector2(0f, 8f);
            trailRect.sizeDelta = new Vector2(24f, 92f);
            DLWPatrolEngineTrailGraphic trail = trailObject.GetComponent<DLWPatrolEngineTrailGraphic>();
            trail.raycastTarget = false;
            trail.color = new Color(EngineCyan.r, EngineCyan.g, EngineCyan.b, 0f);

            Color auraColor = EngineCyan;
            if (DLWInquisitionPatrolCatalog.Contains(id))
            {
                switch (DLWInquisitionPatrolCatalog.GetRole(id))
                {
                    case DLWInquisitionPatrolRole.Guardian:
                        auraColor = new Color(1f, 0.68f, 0.16f, 1f);
                        break;
                    case DLWInquisitionPatrolRole.Suppressor:
                        auraColor = new Color(1f, 0.12f, 0.3f, 1f);
                        break;
                }
            }
            Image aura = CreateImage(root, "ReactorAura", new Color(auraColor.r, auraColor.g, auraColor.b, 0.12f));
            aura.sprite = sprite;
            aura.preserveAspect = true;
            aura.raycastTarget = false;
            aura.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            aura.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            aura.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            aura.rectTransform.anchoredPosition = Vector2.zero;
            aura.rectTransform.sizeDelta = root.sizeDelta * 1.16f;

            Image body = CreateImage(root, "PatrolShipBody", Color.white);
            body.sprite = sprite;
            body.preserveAspect = true;
            body.raycastTarget = false;
            Stretch(body.rectTransform);
            if (id >= DLWMilitaryPatrolCatalog.FirstEntityId)
            {
                int roleIndex = id >= DLWGarrisonPatrolCatalog.FirstEntityId
                    ? id - DLWGarrisonPatrolCatalog.FirstEntityId
                    : id - DLWMilitaryPatrolCatalog.FirstEntityId;
                if (roleIndex == 10)
                {
                    root.sizeDelta = new Vector2(112f, 154f);
                    body.color = new Color(1f, 0.72f, 0.42f, 1f);
                }
                else if (roleIndex == 11)
                    body.color = new Color(0.64f, 1f, 0.86f, 1f);
                else if (roleIndex == 12 || roleIndex == 13)
                {
                    root.sizeDelta = new Vector2(64f, 92f);
                    body.color = new Color(0.55f, 0.9f, 1f, 1f);
                }
                else if (roleIndex >= 14)
                    body.color = new Color(1f, 0.54f, 0.24f, 1f);
            }
            if (!DLWInquisitionPatrolCatalog.Contains(id))
            {
                root.sizeDelta *= 1.2f;
                aura.rectTransform.sizeDelta = root.sizeDelta * 1.16f;
            }

            CanvasGroup canvasGroup = root.gameObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            RectTransform healthBar = null;
            RectTransform healthFill = null;
            if (DLWInquisitionPatrolCatalog.Contains(id))
                CreateShipHealthBar(root, out healthBar, out healthFill);
            Vector2 collisionHalfSize = DLWInquisitionPatrolCatalog.Contains(id)
                ? DLWInquisitionPatrolCatalog.GetCollisionHalfSize(id)
                : new Vector2(30f, 48f);
            DLWOrbitalObstacle obstacle = root.gameObject.AddComponent<DLWOrbitalObstacle>();
            obstacle.Configure(Vector2.zero, collisionHalfSize);
            DLWImperialPatrolShipEntity entity = root.gameObject.AddComponent<DLWImperialPatrolShipEntity>();
            entity.Configure(id, root, body, aura, trail, canvasGroup, obstacle,
                collisionHalfSize, healthBar, healthFill);
            return new ShipVisual { Id = id, Root = root, Entity = entity };
        }

        private static void CreateShipHealthBar(RectTransform parent, out RectTransform barRoot,
            out RectTransform fillRoot)
        {
            Image frame = CreateImage(parent, "NpcHealthBar", new Color(0.05f, 0.01f, 0.012f, 0.94f));
            barRoot = frame.rectTransform;
            barRoot.anchorMin = barRoot.anchorMax = barRoot.pivot = new Vector2(0.5f, 0.5f);
            barRoot.anchoredPosition = new Vector2(0f, -parent.sizeDelta.y * 0.5f - 13f);
            barRoot.sizeDelta = new Vector2(Mathf.Max(76f, parent.sizeDelta.x * 0.72f), 9f);
            frame.raycastTarget = false;

            Image fill = CreateImage(barRoot, "Fill", new Color(0.22f, 0.96f, 0.36f, 1f));
            fillRoot = fill.rectTransform;
            fillRoot.anchorMin = Vector2.zero;
            fillRoot.anchorMax = Vector2.one;
            fillRoot.offsetMin = new Vector2(2f, 2f);
            fillRoot.offsetMax = new Vector2(-2f, -2f);
            fill.raycastTarget = false;
            barRoot.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (built)
                UpdatePatrols();
        }

        private void UpdatePatrols()
        {
            if (Time.unscaledTime >= nextObstacleRefreshTime)
            {
                navigationObstacles.Clear();
                navigationObstacles.AddRange(worldRoot.GetComponentsInChildren<DLWOrbitalObstacle>(true));
                nextObstacleRefreshTime = Time.unscaledTime + 1.25f;
            }
            double utcSeconds = DLWImperialWorldClock.UtcNowSeconds;
            float animationTime = (float)(utcSeconds % 10000d);
            float phase = DLWImperialPatrolSchedule.CurrentPhase(utcSeconds);
            float deltaTime = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            int empireReadinessOrdinal = 0;
            int inquisitionReadinessOrdinal = 0;
            for (int i = 0; i < ships.Length; i++)
            {
                ShipVisual visual = ships[i];
                if (visual == null)
                    continue;

                string authorityScope = ResolveAuthorityScope(visual.Id);
                int readinessOrdinal = authorityScope == DLWFactionArmedForcesRuntime.ImperialInquisitionScope
                    ? inquisitionReadinessOrdinal++
                    : empireReadinessOrdinal++;
                bool authoritativeCombatReady =
                    DLWFactionArmedForcesRuntime.IsCombatEntityVisualActive(authorityScope,
                        ResolveCanonicalEntityId(visual.Id), readinessOrdinal);
                Vector2 position = Vector2.zero;
                Vector2 direction = Vector2.up;
                bool visible = authoritativeCombatReady &&
                    TryGetPose(sceneName, currentEntryNode, phase, utcSeconds, visual.Id,
                        out position, out direction);
                visual.Entity.SetRouteTarget(visible, position, direction, deltaTime);
            }

            for (int i = 0; i < ships.Length; i++)
            {
                ShipVisual visual = ships[i];
                if (visual != null)
                    visual.Entity.Simulate(deltaTime, animationTime, navigationObstacles, shipEntities);
            }
        }

        private static string ResolveAuthorityScope(int entityId)
        {
            // Keep organization fleets separate even when they share imperial routes.
            // Further faction visual runtimes can use the same six-scope heartbeat API.
            return DLWInquisitionPatrolCatalog.Contains(entityId)
                ? DLWFactionArmedForcesRuntime.ImperialInquisitionScope
                : DLWFactionArmedForcesRuntime.EmpireSolarisScope;
        }

        private static string ResolveCanonicalEntityId(int entityId)
        {
            // Inquisition visuals intentionally share the persisted server identity.
            // Legacy imperial patrol IDs have no proven canonical mapping yet, so they
            // use the bounded aggregate fallback instead of a fabricated identity.
            return DLWInquisitionPatrolCatalog.Contains(entityId)
                ? "inquisition-patrol-" + entityId
                : string.Empty;
        }

        private static bool TryGetPose(string activeScene, string entryNode, float phase, double utcSeconds, int id,
            out Vector2 position, out Vector2 direction)
        {
            if (DLWInquisitionPatrolCatalog.Contains(id))
                return TryGetInquisitionPose(activeScene, utcSeconds, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.GateScene)
                return TryGetGatePose(entryNode, phase, utcSeconds, id, out position, out direction);
            if (activeScene == "DLW_GateGuard")
                return TryGetGuardPose(entryNode, phase, utcSeconds, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.SlumsScene)
                return TryGetSlumsPose(phase, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.ResidentialDistrictScene)
                return TryGetResidentialPose(phase, id, out position, out direction);
            if (activeScene == VineyardsScene)
                return TryGetVineyardsPose(phase, id, out position, out direction);
            if (activeScene == ShadowsScene)
                return TryGetShadowsPose(phase, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.PlanetarySpaceportScene)
                return TryGetSpaceportPose(phase, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.InterstellarCaravanseraiScene)
                return TryGetCaravanseraiPose(phase, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.MilitaryDistrictScene)
                return TryGetMilitaryComplexPose(phase, utcSeconds, id, out position, out direction);
            if (activeScene == DynastyDistrictCatalog.ImperialGarrisonScene)
                return TryGetGarrisonPose(phase, utcSeconds, id, out position, out direction);

            position = Vector2.zero;
            direction = Vector2.up;
            return false;
        }

        private static readonly string[][] InquisitionRoutes =
        {
            new[]
            {
                DynastyDistrictCatalog.RecreationZoneScene,
                DynastyDistrictCatalog.DiplomaticDistrictScene,
                "DLW_RichQuarter",
                DynastyDistrictCatalog.MilitaryDistrictScene,
                DynastyDistrictCatalog.MarketScene,
                DynastyDistrictCatalog.TreasuryMintScene,
                DynastyDistrictCatalog.ImperialGarrisonScene,
                "DLW_LibraryMagicHouse",
                DynastyDistrictCatalog.DiplomaticDistrictScene
            },
            new[]
            {
                DynastyDistrictCatalog.RecreationZoneScene,
                DynastyDistrictCatalog.DiplomaticDistrictScene,
                "DLW_LibraryMagicHouse",
                DynastyDistrictCatalog.ImperialGarrisonScene,
                DynastyDistrictCatalog.TreasuryMintScene,
                DynastyDistrictCatalog.MarketScene,
                DynastyDistrictCatalog.MilitaryDistrictScene,
                "DLW_RichQuarter",
                DynastyDistrictCatalog.DiplomaticDistrictScene
            },
            new[]
            {
                DynastyDistrictCatalog.RecreationZoneScene,
                DynastyDistrictCatalog.DiplomaticDistrictScene,
                DynastyDistrictCatalog.ImperialPalaceScene,
                DynastyDistrictCatalog.MarketScene,
                DynastyDistrictCatalog.ResidentialDistrictScene,
                DynastyDistrictCatalog.MarketScene,
                DynastyDistrictCatalog.ImperialPalaceScene,
                DynastyDistrictCatalog.DiplomaticDistrictScene
            },
            new[]
            {
                DynastyDistrictCatalog.RecreationZoneScene,
                DynastyDistrictCatalog.SolarCrownScene,
                DynastyDistrictCatalog.AcademiesScene,
                DynastyDistrictCatalog.ArenaScene,
                DynastyDistrictCatalog.ResidentialDistrictScene,
                DynastyDistrictCatalog.ArenaScene,
                DynastyDistrictCatalog.AcademiesScene,
                DynastyDistrictCatalog.SolarCrownScene
            },
            new[]
            {
                DynastyDistrictCatalog.RecreationZoneScene,
                DynastyDistrictCatalog.ImperialStorageScene,
                DynastyDistrictCatalog.CraftsmenDistrictScene,
                "DLW_CityHospital",
                DynastyDistrictCatalog.ResidentialDistrictScene,
                "DLW_CityHospital",
                DynastyDistrictCatalog.CraftsmenDistrictScene,
                DynastyDistrictCatalog.ImperialStorageScene
            }
        };

        private static readonly Vector2[][] InquisitionSweepPatterns =
        {
            new[]
            {
                new Vector2(-3000f, -1180f), new Vector2(-980f, 1320f),
                new Vector2(1120f, -1280f), new Vector2(3020f, 1080f)
            },
            new[]
            {
                new Vector2(3020f, 1180f), new Vector2(980f, -1320f),
                new Vector2(-1120f, 1280f), new Vector2(-3000f, -1080f)
            },
            new[]
            {
                new Vector2(-2700f, 180f), new Vector2(-420f, 1500f),
                new Vector2(2580f, 120f), new Vector2(260f, -1450f)
            },
            new[]
            {
                new Vector2(-2860f, 980f), new Vector2(-620f, -1360f),
                new Vector2(1360f, 1180f), new Vector2(2860f, -720f)
            },
            new[]
            {
                new Vector2(2860f, 980f), new Vector2(620f, -1360f),
                new Vector2(-1360f, 1180f), new Vector2(-2860f, -720f)
            }
        };

        private static bool TryGetInquisitionPose(string activeScene, double utcSeconds, int entityId,
            out Vector2 position, out Vector2 direction)
        {
            int squadIndex = DLWInquisitionPatrolCatalog.GetSquadIndex(entityId);
            string[] route = InquisitionRoutes[squadIndex];
            double cycleSeconds = route.Length * DLWInquisitionPatrolCatalog.SectorSeconds;
            double cycleTime = utcSeconds - Math.Floor(utcSeconds / cycleSeconds) * cycleSeconds;
            int step = Mathf.Clamp(Mathf.FloorToInt((float)(cycleTime / DLWInquisitionPatrolCatalog.SectorSeconds)),
                0, route.Length - 1);
            if (!string.Equals(activeScene, route[step], StringComparison.Ordinal))
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            float localTime = (float)(cycleTime - step * DLWInquisitionPatrolCatalog.SectorSeconds);
            string previousScene = route[(step - 1 + route.Length) % route.Length];
            string nextScene = route[(step + 1) % route.Length];
            if (activeScene == DynastyDistrictCatalog.RecreationZoneScene)
            {
                GetInquisitionOriginPose(localTime, squadIndex, previousScene, nextScene,
                    out position, out direction);
                ApplyInquisitionFormation(ref position, direction, squadIndex, entityId);
                return true;
            }

            Vector2 entry = ResolveInquisitionPortal(activeScene, previousScene);
            Vector2 exit = ResolveInquisitionPortal(activeScene, nextScene);
            const float ingressEnd = 8f;
            const float patrolEnd = 58f;
            Vector2 patrolStart = ResolveInquisitionSweepWaypoint(activeScene, squadIndex, 0, entry, exit);
            Vector2 patrolFinish = ResolveInquisitionSweepWaypoint(activeScene, squadIndex, 5, entry, exit);

            if (localTime < ingressEnd)
            {
                float t = Smooth01(localTime / ingressEnd);
                Vector2 control = Vector2.Lerp(entry, patrolStart, 0.52f) +
                    PerpendicularTowardCenter(entry, patrolStart) * 260f;
                position = Quadratic(entry, control, patrolStart, t);
                direction = QuadraticDirection(entry, control, patrolStart, t);
            }
            else if (localTime < patrolEnd)
            {
                float t = (localTime - ingressEnd) / (patrolEnd - ingressEnd);
                position = EvaluateInquisitionSweep(activeScene, squadIndex, entry, exit, t);
                Vector2 before = EvaluateInquisitionSweep(activeScene, squadIndex, entry, exit,
                    Mathf.Max(0f, t - 0.004f));
                Vector2 after = EvaluateInquisitionSweep(activeScene, squadIndex, entry, exit,
                    Mathf.Min(1f, t + 0.004f));
                direction = after - before;
            }
            else
            {
                float t = Smooth01((localTime - patrolEnd) /
                    (DLWInquisitionPatrolCatalog.SectorSeconds - patrolEnd));
                Vector2 control = Vector2.Lerp(patrolFinish, exit, 0.52f) +
                    PerpendicularTowardCenter(patrolFinish, exit) * 260f;
                position = Quadratic(patrolFinish, control, exit, t);
                direction = QuadraticDirection(patrolFinish, control, exit, t);
            }

            ApplyInquisitionFormation(ref position, direction, squadIndex, entityId);
            return true;
        }

        private static void GetInquisitionOriginPose(float localTime, int squadIndex,
            string previousScene, string nextScene,
            out Vector2 position, out Vector2 direction)
        {
            Vector2 entry = ResolveInquisitionPortal(DynastyDistrictCatalog.RecreationZoneScene, previousScene);
            Vector2 exit = ResolveInquisitionPortal(DynastyDistrictCatalog.RecreationZoneScene, nextScene);
            Vector2 dock = new Vector2(1500f, -930f);
            Vector2 assembly = new Vector2(680f + squadIndex * 360f, -1480f - squadIndex * 85f);
            if (localTime < 8f)
            {
                float t = Smooth01(localTime / 8f);
                position = Quadratic(entry, assembly, dock, t);
                direction = QuadraticDirection(entry, assembly, dock, t);
                return;
            }
            if (localTime < 15f)
            {
                float t = Smooth01((localTime - 8f) / 7f);
                Vector2 holding = dock + new Vector2((squadIndex - 1) * 120f, -170f);
                position = Vector2.Lerp(dock, holding, t);
                direction = dock - entry;
                return;
            }

            float launchT = Mathf.Clamp01((localTime - 15f) /
                (DLWInquisitionPatrolCatalog.SectorSeconds - 15f));
            Vector2 patrolA = new Vector2(3000f - squadIndex * 240f, -1550f + squadIndex * 180f);
            Vector2 patrolB = new Vector2(-2250f + squadIndex * 180f, -1180f - squadIndex * 150f);
            Vector2 holdingPoint = dock + new Vector2((squadIndex - 1) * 120f, -170f);
            position = Cubic(holdingPoint, patrolA, patrolB, exit, Smooth01(launchT));
            direction = CubicDirection(holdingPoint, patrolA, patrolB, exit, Smooth01(launchT));
        }

        private static Vector2 EvaluateInquisitionSweep(string scene, int squadIndex,
            Vector2 entry, Vector2 exit, float normalizedTime)
        {
            float scaled = Mathf.Clamp01(normalizedTime) * 5f;
            int segment = Mathf.Min(4, Mathf.FloorToInt(scaled));
            float local = Smooth01(scaled - segment);
            Vector2 p0 = ResolveInquisitionSweepWaypoint(scene, squadIndex, Mathf.Max(0, segment - 1), entry, exit);
            Vector2 p1 = ResolveInquisitionSweepWaypoint(scene, squadIndex, segment, entry, exit);
            Vector2 p2 = ResolveInquisitionSweepWaypoint(scene, squadIndex, segment + 1, entry, exit);
            Vector2 p3 = ResolveInquisitionSweepWaypoint(scene, squadIndex, Mathf.Min(5, segment + 2), entry, exit);
            return CatmullRom(p0, p1, p2, p3, local);
        }

        private static Vector2 ResolveInquisitionSweepWaypoint(string scene, int squadIndex, int index,
            Vector2 entry, Vector2 exit)
        {
            if (index <= 0)
                return Vector2.Lerp(entry, Vector2.zero, 0.25f);
            if (index >= 5)
                return Vector2.Lerp(exit, Vector2.zero, 0.25f);

            int sceneSeed = 0;
            for (int i = 0; i < scene.Length; i++)
                sceneSeed = (sceneSeed * 31 + scene[i]) & 0x7fffffff;
            float shiftX = (sceneSeed % 5 - 2) * 115f;
            float shiftY = ((sceneSeed / 5) % 5 - 2) * 85f;
            Vector2 point = InquisitionSweepPatterns[Mathf.Clamp(squadIndex, 0, 4)][index - 1];

            if (scene == DynastyDistrictCatalog.ImperialPalaceScene)
                point.y += 460f;
            else if (scene == DynastyDistrictCatalog.ResidentialDistrictScene)
                point *= 1.12f;
            return point + new Vector2(shiftX, shiftY);
        }

        private static Vector2 PerpendicularTowardCenter(Vector2 start, Vector2 end)
        {
            Vector2 forward = (end - start).normalized;
            Vector2 side = new Vector2(-forward.y, forward.x);
            return Vector2.Dot(side, -Vector2.Lerp(start, end, 0.5f)) >= 0f ? side : -side;
        }

        private static Vector2 ResolveInquisitionPortal(string scene, string adjacentScene)
        {
            if (scene == DynastyDistrictCatalog.RecreationZoneScene)
            {
                if (adjacentScene == DynastyDistrictCatalog.GateScene) return new Vector2(0f, 3070f);
                if (adjacentScene == DynastyDistrictCatalog.SolarCrownScene) return new Vector2(-5600f, 0f);
                if (adjacentScene == DynastyDistrictCatalog.ImperialStorageScene) return new Vector2(5600f, 0f);
                return new Vector2(0f, -3070f);
            }
            if (scene == DynastyDistrictCatalog.DiplomaticDistrictScene)
            {
                if (adjacentScene == DynastyDistrictCatalog.RecreationZoneScene) return new Vector2(0f, 3070f);
                if (adjacentScene == DynastyDistrictCatalog.ImperialPalaceScene) return new Vector2(0f, -3070f);
                if (adjacentScene == "DLW_LibraryMagicHouse") return new Vector2(-5600f, 0f);
                if (adjacentScene == "DLW_RichQuarter") return new Vector2(5600f, 0f);
            }
            if (scene == "DLW_LibraryMagicHouse")
                return adjacentScene == DynastyDistrictCatalog.ImperialGarrisonScene
                    ? new Vector2(-5600f, 0f) : new Vector2(5600f, 0f);
            if (scene == DynastyDistrictCatalog.ImperialGarrisonScene)
                return adjacentScene == "DLW_LibraryMagicHouse"
                    ? new Vector2(5600f, 0f) : new Vector2(0f, -3070f);
            if (scene == DynastyDistrictCatalog.TreasuryMintScene)
                return adjacentScene == DynastyDistrictCatalog.ImperialGarrisonScene
                    ? new Vector2(0f, 3070f) : new Vector2(5600f, 0f);
            if (scene == DynastyDistrictCatalog.MarketScene)
            {
                if (adjacentScene == DynastyDistrictCatalog.TreasuryMintScene) return new Vector2(-5600f, 0f);
                if (adjacentScene == DynastyDistrictCatalog.MilitaryDistrictScene) return new Vector2(5600f, 0f);
                if (adjacentScene == DynastyDistrictCatalog.ImperialPalaceScene) return new Vector2(0f, 3070f);
                if (adjacentScene == DynastyDistrictCatalog.ResidentialDistrictScene) return new Vector2(0f, -3070f);
            }
            if (scene == DynastyDistrictCatalog.MilitaryDistrictScene)
                return adjacentScene == "DLW_RichQuarter"
                    ? new Vector2(-5600f, 0f) : new Vector2(0f, -3070f);
            if (scene == "DLW_RichQuarter")
                return adjacentScene == DynastyDistrictCatalog.DiplomaticDistrictScene
                    ? new Vector2(-5600f, 0f) : new Vector2(5600f, 0f);
            if (scene == DynastyDistrictCatalog.ImperialPalaceScene)
                return adjacentScene == DynastyDistrictCatalog.DiplomaticDistrictScene
                    ? new Vector2(0f, 3070f) : new Vector2(0f, -3070f);
            if (scene == DynastyDistrictCatalog.ResidentialDistrictScene)
            {
                if (adjacentScene == DynastyDistrictCatalog.ArenaScene) return new Vector2(-5600f, 0f);
                if (adjacentScene == "DLW_CityHospital") return new Vector2(5600f, 0f);
                if (adjacentScene == DynastyDistrictCatalog.GateScene) return new Vector2(0f, -3070f);
                return new Vector2(0f, 3070f);
            }
            if (scene == DynastyDistrictCatalog.AcademiesScene)
                return adjacentScene == DynastyDistrictCatalog.SolarCrownScene
                    ? new Vector2(0f, 3070f) : new Vector2(0f, -3070f);
            if (scene == DynastyDistrictCatalog.SolarCrownScene)
                return adjacentScene == DynastyDistrictCatalog.RecreationZoneScene
                    ? new Vector2(0f, 3070f) : new Vector2(0f, -3070f);
            if (scene == DynastyDistrictCatalog.ArenaScene)
                return adjacentScene == DynastyDistrictCatalog.AcademiesScene
                    ? new Vector2(0f, 3070f) : new Vector2(5600f, 0f);
            if (scene == DynastyDistrictCatalog.ImperialStorageScene)
            {
                if (adjacentScene == DynastyDistrictCatalog.RecreationZoneScene) return new Vector2(-5600f, 0f);
                if (adjacentScene == DynastyDistrictCatalog.CraftsmenDistrictScene) return new Vector2(0f, -3070f);
                return new Vector2(0f, 3070f);
            }
            if (scene == DynastyDistrictCatalog.CraftsmenDistrictScene)
                return adjacentScene == DynastyDistrictCatalog.ImperialStorageScene
                    ? new Vector2(0f, 3070f) : new Vector2(0f, -3070f);
            if (scene == "DLW_CityHospital")
                return adjacentScene == DynastyDistrictCatalog.CraftsmenDistrictScene
                    ? new Vector2(5600f, 0f) : new Vector2(-5600f, 0f);
            return Vector2.zero;
        }

        private static void ApplyInquisitionFormation(ref Vector2 position, Vector2 direction,
            int squadIndex, int entityId)
        {
            Vector2 forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            Vector2 right = new Vector2(forward.y, -forward.x);
            position += right * (squadIndex - 1) * 52f;
            switch (DLWInquisitionPatrolCatalog.GetRole(entityId))
            {
                case DLWInquisitionPatrolRole.Scanner:
                    break;
                case DLWInquisitionPatrolRole.Guardian:
                    position -= forward * 165f + right * 82f;
                    break;
                default:
                    position += right * 82f - forward * 165f;
                    break;
            }
        }

        private static bool TryGetGarrisonPose(float phase, double utcSeconds, int entityId,
            out Vector2 position, out Vector2 direction)
        {
            int id = entityId - DLWGarrisonPatrolCatalog.FirstEntityId;
            float time = (float)(utcSeconds % 10000d);
            if (id < 0 || id >= DLWGarrisonPatrolCatalog.EntityCount)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            if (id <= 1)
            {
                float theta = time * 0.12f + id * Mathf.PI;
                position = new Vector2(Mathf.Cos(theta) * 1420f, Mathf.Sin(theta) * 1040f);
                direction = new Vector2(-Mathf.Sin(theta) * 1420f, Mathf.Cos(theta) * 1040f);
                return true;
            }

            if (id >= 2 && id <= 4)
                return TryGetGarrisonWingPose(phase, entityId, DLWGarrisonPatrolCatalog.FirstEntityId + 2,
                    true, out position, out direction);
            if (id >= 5 && id <= 7)
            {
                float shiftedPhase = Mathf.Repeat(phase + DLWImperialPatrolSchedule.CycleSeconds * 0.5f,
                    DLWImperialPatrolSchedule.CycleSeconds);
                return TryGetGarrisonWingPose(shiftedPhase, entityId, DLWGarrisonPatrolCatalog.FirstEntityId + 5,
                    false, out position, out direction);
            }

            // Reserve and rapid-response ships remain real health-bearing entities while docked.
            int parkedIndex = id - 8;
            bool left = parkedIndex % 2 == 0;
            int row = parkedIndex / 2;
            position = new Vector2((left ? -1f : 1f) * (2050f + row * 150f), 800f - row * 630f);
            direction = Vector2.up;
            return true;
        }

        private static bool TryGetGarrisonWingPose(float phase, int entityId, int squadStartId, bool westernRoute,
            out Vector2 position, out Vector2 direction)
        {
            int slot = entityId - squadStartId;
            float side = westernRoute ? -1f : 1f;
            Vector2 dock = new Vector2(side * 2050f, 560f);
            Vector2 launch = new Vector2(side * 3150f, 50f);
            Vector2 assembly = westernRoute ? new Vector2(-3150f, -900f) : new Vector2(3150f, -1050f);
            Vector2 ring = westernRoute ? new Vector2(-5580f, 0f) : new Vector2(0f, -3120f);
            Vector2 control = westernRoute ? new Vector2(-4400f, -1450f) : new Vector2(2350f, -2700f);
            float launchAt = 15f + slot * 1.8f;

            if (phase < launchAt || phase >= 145f)
            {
                position = dock;
                direction = Vector2.up;
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
                return true;
            }
            if (phase <= 30f)
            {
                float t = Smooth01((phase - launchAt) / Mathf.Max(1f, 30f - launchAt));
                position = Vector2.Lerp(dock, launch, t);
                direction = launch - dock;
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
                return true;
            }
            if (phase <= 40f)
            {
                float t = Smooth01((phase - 30f) / 10f);
                position = Vector2.Lerp(launch, assembly, t);
                direction = assembly - launch;
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
                return true;
            }
            if (phase <= 55f)
            {
                float t = Smooth01((phase - 40f) / 15f);
                position = Quadratic(assembly, control, ring, t);
                direction = QuadraticDirection(assembly, control, ring, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
                return true;
            }
            if (phase < 100f)
            {
                position = ring;
                direction = westernRoute ? Vector2.left : Vector2.down;
                return false;
            }
            if (phase <= 120f)
            {
                float t = Smooth01((phase - 100f) / 20f);
                position = Quadratic(ring, control, assembly, t);
                direction = QuadraticDirection(ring, control, assembly, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
                return true;
            }
            if (phase <= 132f)
            {
                float t = Smooth01((phase - 120f) / 12f);
                position = Vector2.Lerp(assembly, launch, t);
                direction = launch - assembly;
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
                return true;
            }

            float dockT = Smooth01((phase - 132f) / 13f);
            position = Vector2.Lerp(launch, dock, dockT);
            direction = dock - launch;
            ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, entityId);
            return true;
        }

        private static bool TryGetResidentialPose(float phase, int id, out Vector2 position, out Vector2 direction)
        {
            int formationSlot = id - 41;
            if (formationSlot < 0 || formationSlot > 2 || phase < 46f || phase > 98f)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            float t = Smooth01((phase - 46f) / 52f);
            Vector2 entry = new Vector2(-5600f, -650f);
            Vector2 control = new Vector2(-250f, 2550f);
            Vector2 exit = new Vector2(5600f, 350f);
            position = Quadratic(entry, control, exit, t);
            direction = QuadraticDirection(entry, control, exit, t);
            ApplyThreeShipFormation(ref position, direction, formationSlot);
            return true;
        }

        private static bool TryGetMilitaryComplexPose(float phase, double utcSeconds, int entityId,
            out Vector2 position, out Vector2 direction)
        {
            int id = entityId - DLWMilitaryPatrolCatalog.FirstEntityId;
            float time = (float)(utcSeconds % 10000d);
            if (id < 0 || id >= DLWMilitaryPatrolCatalog.EntityCount)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            if (id <= 1)
            {
                float side = id == 0 ? -1f : 1f;
                float theta = time * 0.055f + id * Mathf.PI;
                position = new Vector2(side * 680f + Mathf.Cos(theta) * 18f, 180f + Mathf.Sin(theta) * 12f);
                direction = Vector2.up;
                return true;
            }
            if (id <= 3)
            {
                float side = id == 2 ? -1f : 1f;
                float theta = time * 0.045f + id;
                position = new Vector2(side * 2260f + Mathf.Cos(theta) * 14f, 220f + Mathf.Sin(theta) * 10f);
                direction = Vector2.up;
                return true;
            }
            if (id >= 4 && id <= 9)
                return TryGetMilitaryWingPose(phase, id, out position, out direction);
            if (id == 10)
            {
                float t = Mathf.Repeat(time / 48f, 1f);
                Vector2 a = new Vector2(-3200f, -1550f);
                Vector2 b = new Vector2(-650f, -1650f);
                float ping = t <= 0.5f ? Smooth01(t * 2f) : Smooth01((1f - t) * 2f);
                position = Vector2.Lerp(a, b, ping) + Vector2.up * Mathf.Sin(t * Mathf.PI) * 420f;
                direction = t <= 0.5f ? b - a : a - b;
                return true;
            }
            if (id == 11)
            {
                float t = Mathf.Repeat(time / 38f, 1f);
                Vector2 a = DLWMilitaryComplexConfig.InfirmaryPosition + new Vector2(0f, -420f);
                Vector2 b = new Vector2(0f, -620f);
                float ping = t <= 0.5f ? Smooth01(t * 2f) : Smooth01((1f - t) * 2f);
                position = Vector2.Lerp(a, b, ping) + Vector2.right * Mathf.Sin(t * Mathf.PI * 2f) * 260f;
                direction = t <= 0.5f ? b - a : a - b;
                return true;
            }
            if (id <= 13)
            {
                float theta = time * (0.32f + (id - 12) * 0.04f) + id * 1.7f;
                position = new Vector2(-650f + Mathf.Cos(theta) * 440f, -1300f + Mathf.Sin(theta) * 230f);
                direction = new Vector2(-Mathf.Sin(theta) * 440f, Mathf.Cos(theta) * 230f);
                return true;
            }

            float trainingTheta = time * 0.18f + (id - 14) * Mathf.PI;
            position = new Vector2(-1900f + Mathf.Cos(trainingTheta) * 560f, -1000f + Mathf.Sin(trainingTheta) * 320f);
            direction = new Vector2(-Mathf.Sin(trainingTheta) * 560f, Mathf.Cos(trainingTheta) * 320f);
            return true;
        }

        private static bool TryGetMilitaryWingPose(float phase, int roleId, out Vector2 position, out Vector2 direction)
        {
            bool left = roleId <= 6;
            int slot = left ? roleId - 4 : roleId - 7;
            float side = left ? -1f : 1f;
            float launchAt = 8f + slot * 2.4f;
            float returnAt = 132f + (2 - slot) * 2.4f;
            Vector2 storage = new Vector2(side * 2250f, 780f);
            Vector2 exit = new Vector2(side * 2920f, 780f);
            Vector2 formation = new Vector2(side * 3550f, 520f);
            Vector2 ring = new Vector2(side * 5520f, 0f);

            if (phase < launchAt || phase > returnAt + 6f || (phase > 56f && phase < 96f))
            {
                position = storage;
                direction = new Vector2(side, 0f);
                return false;
            }
            if (phase <= 24f)
            {
                float t = Smooth01((phase - launchAt) / Mathf.Max(1f, 24f - launchAt));
                position = Vector2.Lerp(storage, exit, t);
                direction = exit - storage;
                return true;
            }
            if (phase <= 36f)
            {
                float t = Smooth01((phase - 24f) / 12f);
                position = Vector2.Lerp(exit, formation, t);
                direction = formation - exit;
                ApplyAdaptiveThreeShipFormation(ref position, direction,
                    DLWMilitaryPatrolCatalog.FirstEntityId + (left ? 4 : 7),
                    DLWMilitaryPatrolCatalog.FirstEntityId + roleId);
                return true;
            }
            if (phase <= 56f)
            {
                float t = Smooth01((phase - 36f) / 20f);
                position = Vector2.Lerp(formation, ring, t);
                direction = ring - formation;
                ApplyAdaptiveThreeShipFormation(ref position, direction,
                    DLWMilitaryPatrolCatalog.FirstEntityId + (left ? 4 : 7),
                    DLWMilitaryPatrolCatalog.FirstEntityId + roleId);
                return true;
            }
            if (phase <= 116f)
            {
                float t = Smooth01((phase - 96f) / 20f);
                position = Vector2.Lerp(ring, formation, t);
                direction = formation - ring;
                ApplyAdaptiveThreeShipFormation(ref position, direction,
                    DLWMilitaryPatrolCatalog.FirstEntityId + (left ? 4 : 7),
                    DLWMilitaryPatrolCatalog.FirstEntityId + roleId);
                return true;
            }
            if (phase <= returnAt)
            {
                float t = Smooth01((phase - 116f) / Mathf.Max(1f, returnAt - 116f));
                position = Vector2.Lerp(formation, exit, t);
                direction = exit - formation;
                ApplyAdaptiveThreeShipFormation(ref position, direction,
                    DLWMilitaryPatrolCatalog.FirstEntityId + (left ? 4 : 7),
                    DLWMilitaryPatrolCatalog.FirstEntityId + roleId);
                return true;
            }

            float dockT = Smooth01((phase - returnAt) / 6f);
            position = Vector2.Lerp(exit, storage, dockT);
            direction = storage - exit;
            return true;
        }

        private static bool TryGetGatePose(string entryNode, float phase, double utcSeconds, int id,
            out Vector2 position, out Vector2 direction)
        {
            int localId = id >= 20 ? id - 20 : id;
            float innerSign = entryNode == DynastyOrbitCatalog.NorthGateEntryId ? -1f : 1f;
            if (localId >= 6)
            {
                bool left = localId < 8;
                int pairSlot = localId & 1;
                float side = left ? -1f : 1f;
                Vector2 outpost = new Vector2(side * 1080f, 2440f * innerSign);
                Vector2 station = new Vector2(side * (pairSlot == 0 ? 330f : 520f),
                    (-390f + pairSlot * 165f) * innerSign);
                float theta = (float)(utcSeconds % 10000d) * 0.055f + pairSlot * Mathf.PI;
                position = outpost + station + new Vector2(Mathf.Cos(theta) * 18f, Mathf.Sin(theta) * 12f);
                direction = Vector2.up * innerSign;
                return true;
            }

            float wingSide = localId < 3 ? -1f : 1f;
            int formationSlot = localId % 3;
            GetGateFormation(wingSide, innerSign, out Vector2 launch, out Vector2 gateEdge, out Vector2 control);
            if (phase <= DLWImperialPatrolSchedule.GateDepartureEnd)
            {
                float t = Smooth01(phase / DLWImperialPatrolSchedule.GateDepartureEnd);
                position = Quadratic(launch, control, gateEdge, t);
                direction = QuadraticDirection(launch, control, gateEdge, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction,
                    id - localId + (localId < 3 ? 0 : 3), id);
                return true;
            }

            if (phase >= DLWImperialPatrolSchedule.SlumsReturnEnd)
            {
                if (phase < DLWImperialPatrolSchedule.GateReturnEnd)
                {
                    float t = Smooth01((phase - DLWImperialPatrolSchedule.SlumsReturnEnd) /
                        (DLWImperialPatrolSchedule.GateReturnEnd - DLWImperialPatrolSchedule.SlumsReturnEnd));
                    position = Quadratic(gateEdge, control, launch, t);
                    direction = QuadraticDirection(gateEdge, control, launch, t);
                    ApplyAdaptiveThreeShipFormation(ref position, direction,
                        id - localId + (localId < 3 ? 0 : 3), id);
                    return true;
                }

                position = launch;
                direction = Vector2.down;
                ApplyAdaptiveThreeShipFormation(ref position, direction,
                    id - localId + (localId < 3 ? 0 : 3), id);
                return true;
            }

            position = Vector2.zero;
            direction = Vector2.up;
            return false;
        }

        private static bool TryGetGuardPose(string entryNode, float phase, double utcSeconds, int id,
            out Vector2 position, out Vector2 direction)
        {
            bool leftGuard = entryNode == DynastyOrbitCatalog.LeftGuardEntryId;
            int baseId = leftGuard ? 10 : 15;
            int localId = id - baseId;
            if (localId < 0 || localId > 4)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            if (localId < 2)
            {
                float theta = (float)(utcSeconds % 10000d) * 0.32f + localId * Mathf.PI;
                position = new Vector2(Mathf.Cos(theta) * 1320f, 520f + Mathf.Sin(theta) * 860f);
                direction = new Vector2(-Mathf.Sin(theta) * 1320f, Mathf.Cos(theta) * 860f);
                return true;
            }

            int formationSlot = localId - 2;
            float exteriorSide = leftGuard ? -1f : 1f;
            Vector2 hangar = new Vector2(0f, -1280f);
            Vector2 assembly = new Vector2(exteriorSide * 720f, -700f);
            Vector2 edge = new Vector2(exteriorSide * 5600f, 0f);
            if (phase < 18f || phase >= 140f)
            {
                position = hangar;
                direction = Vector2.up;
                ApplyAdaptiveThreeShipFormation(ref position, direction, baseId + 2, id);
                return true;
            }
            if (phase <= 45f)
            {
                float t = Smooth01((phase - 18f) / 27f);
                position = Quadratic(hangar, assembly, edge, t);
                direction = QuadraticDirection(hangar, assembly, edge, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, baseId + 2, id);
                return true;
            }
            if (phase < 110f)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            float returnT = Smooth01((phase - 110f) / 30f);
            position = Quadratic(edge, assembly, hangar, returnT);
            direction = QuadraticDirection(edge, assembly, hangar, returnT);
            ApplyAdaptiveThreeShipFormation(ref position, direction, baseId + 2, id);
            return true;
        }

        private static void GetGateFormation(float side, float innerSign, out Vector2 launch,
            out Vector2 gateEdge, out Vector2 control)
        {
            launch = new Vector2(side * 1080f, 1845f * innerSign);
            gateEdge = new Vector2(side * 120f, -3070f * innerSign);
            control = new Vector2(side * 800f, -460f * innerSign);
        }

        private static bool TryGetSlumsPose(float phase, int id, out Vector2 position, out Vector2 direction)
        {
            if (id > 5 || phase < DLWImperialPatrolSchedule.GateDepartureEnd || phase > DLWImperialPatrolSchedule.SlumsReturnEnd)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            bool leftWing = IsLeftWing(id);
            float side = leftWing ? -1f : 1f;
            int formationSlot = id % 3;
            Vector2 entry = new Vector2(side * 180f, 3070f);
            Vector2 branchTarget = new Vector2(side * 5480f, 820f);
            if (phase <= DLWImperialPatrolSchedule.SlumsOutboundEnd)
            {
                float t = Smooth01((phase - DLWImperialPatrolSchedule.GateDepartureEnd) /
                    (DLWImperialPatrolSchedule.SlumsOutboundEnd - DLWImperialPatrolSchedule.GateDepartureEnd));
                Vector2 control = new Vector2(side * 2450f, 2250f);
                position = Quadratic(entry, control, branchTarget, t);
                direction = QuadraticDirection(entry, control, branchTarget, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, id < 3 ? 0 : 3, id);
                return true;
            }

            if (phase < DLWImperialPatrolSchedule.BranchPatrolEnd)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            float returnT = Smooth01((phase - DLWImperialPatrolSchedule.BranchPatrolEnd) /
                (DLWImperialPatrolSchedule.SlumsReturnEnd - DLWImperialPatrolSchedule.BranchPatrolEnd));
            Vector2 returnControl = new Vector2(side * 2600f, 2300f);
            position = Quadratic(branchTarget, returnControl, entry, returnT);
            direction = QuadraticDirection(branchTarget, returnControl, entry, returnT);
            ApplyAdaptiveThreeShipFormation(ref position, direction, id < 3 ? 0 : 3, id);
            return true;
        }

        private static bool TryGetVineyardsPose(float phase, int id, out Vector2 position, out Vector2 direction)
        {
            int localId = id - 20;
            if (localId < 0 || localId > 5 || phase < DLWImperialPatrolSchedule.GateDepartureEnd ||
                phase > DLWImperialPatrolSchedule.SlumsReturnEnd)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            bool leftWing = localId < 3;
            float side = leftWing ? -1f : 1f;
            int squadStart = leftWing ? 20 : 23;
            Vector2 entry = new Vector2(side * 180f, -3070f);
            Vector2 patrolCenter = new Vector2(side * 2450f, 980f);
            if (phase <= DLWImperialPatrolSchedule.SlumsOutboundEnd)
            {
                float t = Smooth01((phase - DLWImperialPatrolSchedule.GateDepartureEnd) /
                    (DLWImperialPatrolSchedule.SlumsOutboundEnd - DLWImperialPatrolSchedule.GateDepartureEnd));
                Vector2 control = new Vector2(side * 900f, -650f);
                position = Quadratic(entry, control, patrolCenter, t);
                direction = QuadraticDirection(entry, control, patrolCenter, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStart, id);
                return true;
            }

            if (phase < DLWImperialPatrolSchedule.BranchPatrolEnd)
            {
                float t = (phase - DLWImperialPatrolSchedule.SlumsOutboundEnd) /
                    (DLWImperialPatrolSchedule.BranchPatrolEnd - DLWImperialPatrolSchedule.SlumsOutboundEnd);
                float theta = t * Mathf.PI * 2f + (leftWing ? 0f : Mathf.PI);
                position = patrolCenter + new Vector2(Mathf.Cos(theta) * 1180f, Mathf.Sin(theta) * 720f);
                direction = new Vector2(-Mathf.Sin(theta) * 1180f, Mathf.Cos(theta) * 720f);
                ApplyAdaptiveThreeShipFormation(ref position, direction, squadStart, id);
                return true;
            }

            float returnT = Smooth01((phase - DLWImperialPatrolSchedule.BranchPatrolEnd) /
                (DLWImperialPatrolSchedule.SlumsReturnEnd - DLWImperialPatrolSchedule.BranchPatrolEnd));
            Vector2 returnControl = new Vector2(side * 980f, -520f);
            position = Quadratic(patrolCenter, returnControl, entry, returnT);
            direction = QuadraticDirection(patrolCenter, returnControl, entry, returnT);
            ApplyAdaptiveThreeShipFormation(ref position, direction, squadStart, id);
            return true;
        }

        private static bool TryGetShadowsPose(float phase, int id, out Vector2 position, out Vector2 direction)
        {
            if (id >= 12 && id <= 14)
                return TryGetGuardExternalPose(phase, id, 12, -1f, out position, out direction);
            if (!IsLeftWing(id) || phase < DLWImperialPatrolSchedule.SlumsOutboundEnd || phase > DLWImperialPatrolSchedule.BranchPatrolEnd)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            int formationSlot = id % 3;
            float t = (phase - DLWImperialPatrolSchedule.SlumsOutboundEnd) /
                (DLWImperialPatrolSchedule.BranchPatrolEnd - DLWImperialPatrolSchedule.SlumsOutboundEnd);
            Vector2 entry = new Vector2(5600f, 0f);
            Vector2 inner = new Vector2(1300f, 0f);
            if (t < 0.25f)
            {
                float segment = Smooth01(t / 0.25f);
                position = Quadratic(entry, new Vector2(3300f, 1450f), inner, segment);
                direction = QuadraticDirection(entry, new Vector2(3300f, 1450f), inner, segment);
                ApplyAdaptiveThreeShipFormation(ref position, direction, 0, id);
                return true;
            }
            if (t <= 0.75f)
            {
                float segment = (t - 0.25f) / 0.5f;
                float theta = segment * Mathf.PI * 2f;
                position = new Vector2(-800f + Mathf.Cos(theta) * 2100f, Mathf.Sin(theta) * 1020f);
                direction = new Vector2(-Mathf.Sin(theta) * 2100f, Mathf.Cos(theta) * 1020f);
                ApplyAdaptiveThreeShipFormation(ref position, direction, 0, id);
                return true;
            }

            float returnSegment = Smooth01((t - 0.75f) / 0.25f);
            position = Quadratic(inner, new Vector2(3300f, 1450f), entry, returnSegment);
            direction = QuadraticDirection(inner, new Vector2(3300f, 1450f), entry, returnSegment);
            ApplyAdaptiveThreeShipFormation(ref position, direction, 0, id);
            return true;
        }

        private static bool TryGetSpaceportPose(float phase, int id, out Vector2 position, out Vector2 direction)
        {
            if (id >= 17 && id <= 19)
                return TryGetGuardExternalPose(phase, id, 17, 1f, out position, out direction);
            if (!IsRightWing(id))
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            int formationSlot = id % 3;
            Vector2 left = new Vector2(-5600f, 0f);
            Vector2 right = new Vector2(5600f, 0f);
            Vector2 control = new Vector2(0f, 1650f);
            if (phase >= DLWImperialPatrolSchedule.SlumsOutboundEnd && phase < 72f)
            {
                float t = Smooth01((phase - DLWImperialPatrolSchedule.SlumsOutboundEnd) / (72f - DLWImperialPatrolSchedule.SlumsOutboundEnd));
                position = Quadratic(left, control, right, t);
                direction = QuadraticDirection(left, control, right, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, 3, id);
                return true;
            }
            if (phase >= 86f && phase <= DLWImperialPatrolSchedule.BranchPatrolEnd)
            {
                float t = Smooth01((phase - 86f) / (DLWImperialPatrolSchedule.BranchPatrolEnd - 86f));
                position = Quadratic(right, control, left, t);
                direction = QuadraticDirection(right, control, left, t);
                ApplyAdaptiveThreeShipFormation(ref position, direction, 3, id);
                return true;
            }

            position = Vector2.zero;
            direction = Vector2.up;
            return false;
        }

        private static bool TryGetGuardExternalPose(float phase, int shipId, int squadStartId, float exteriorSide,
            out Vector2 position, out Vector2 direction)
        {
            if (phase < 45f || phase > 110f)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }
            float t = (phase - 45f) / 65f;
            Vector2 entry = new Vector2(-exteriorSide * 5600f, 0f);
            Vector2 patrolCenter = new Vector2(exteriorSide * 700f, 240f);
            Vector2 control = new Vector2(-exteriorSide * 2900f, 1450f);
            if (t < 0.24f)
            {
                float segment = Smooth01(t / 0.24f);
                position = Quadratic(entry, control, patrolCenter, segment);
                direction = QuadraticDirection(entry, control, patrolCenter, segment);
            }
            else if (t < 0.76f)
            {
                float theta = (t - 0.24f) / 0.52f * Mathf.PI * 2f;
                position = patrolCenter + new Vector2(Mathf.Cos(theta) * 1900f, Mathf.Sin(theta) * 1050f);
                direction = new Vector2(-Mathf.Sin(theta) * 1900f, Mathf.Cos(theta) * 1050f);
            }
            else
            {
                float segment = Smooth01((t - 0.76f) / 0.24f);
                position = Quadratic(patrolCenter, control, entry, segment);
                direction = QuadraticDirection(patrolCenter, control, entry, segment);
            }
            ApplyAdaptiveThreeShipFormation(ref position, direction, squadStartId, shipId);
            return true;
        }

        private static bool TryGetCaravanseraiPose(float phase, int id, out Vector2 position, out Vector2 direction)
        {
            if (!IsRightWing(id) || phase < 72f || phase > 86f)
            {
                position = Vector2.zero;
                direction = Vector2.up;
                return false;
            }

            int formationSlot = id % 3;
            float t = (phase - 72f) / 14f;
            Vector2 entry = new Vector2(-5600f, 0f);
            Vector2 inner = new Vector2(1800f, 900f);
            Vector2 control = new Vector2(-1200f, 1850f);
            if (t <= 0.5f)
            {
                float segment = Smooth01(t * 2f);
                position = Quadratic(entry, control, inner, segment);
                direction = QuadraticDirection(entry, control, inner, segment);
            }
            else
            {
                float segment = Smooth01((t - 0.5f) * 2f);
                position = Quadratic(inner, control, entry, segment);
                direction = QuadraticDirection(inner, control, entry, segment);
            }
            ApplyAdaptiveThreeShipFormation(ref position, direction, 3, id);
            return true;
        }

        private static bool IsLeftWing(int id) => id >= 0 && id < 3;
        private static bool IsRightWing(int id) => id >= 3 && id < 6;

        private static void ApplyThreeShipFormation(ref Vector2 position, Vector2 direction, int slot)
        {
            Vector2 forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            Vector2 right = new Vector2(forward.y, -forward.x);
            float lateral = (slot - 1) * 118f;
            float trailing = slot == 1 ? 0f : 112f;
            position += right * lateral - forward * trailing;
        }

        private static void ApplyAdaptiveThreeShipFormation(ref Vector2 position, Vector2 direction,
            int squadStartId, int shipId)
        {
            int aliveCount = 0;
            int aliveRank = 0;
            for (int candidate = squadStartId; candidate < squadStartId + 3; candidate++)
            {
                if (DLWImperialPatrolRuntimeState.GetHealth(candidate) <= 0f)
                    continue;
                if (candidate < shipId)
                    aliveRank++;
                aliveCount++;
            }

            if (aliveCount >= 3)
            {
                ApplyThreeShipFormation(ref position, direction, shipId - squadStartId);
                return;
            }
            if (aliveCount <= 1)
                return;

            Vector2 forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            Vector2 right = new Vector2(forward.y, -forward.x);
            position += right * (aliveRank == 0 ? -68f : 68f) - forward * 76f;
        }

        private static void ApplyPairFormation(ref Vector2 position, Vector2 direction, int slot, float side)
        {
            if (slot == 0)
                return;
            Vector2 forward = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            Vector2 right = new Vector2(forward.y, -forward.x);
            position += -forward * 145f + right * side * 68f;
        }

        private static Vector2 Quadratic(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float oneMinus = 1f - t;
            return oneMinus * oneMinus * a + 2f * oneMinus * t * b + t * t * c;
        }

        private static Vector2 QuadraticDirection(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            return 2f * (1f - t) * (b - a) + 2f * t * (c - b);
        }

        private static Vector2 Cubic(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float oneMinus = 1f - t;
            return oneMinus * oneMinus * oneMinus * a +
                3f * oneMinus * oneMinus * t * b +
                3f * oneMinus * t * t * c +
                t * t * t * d;
        }

        private static Vector2 CubicDirection(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
        {
            float oneMinus = 1f - t;
            return 3f * oneMinus * oneMinus * (b - a) +
                6f * oneMinus * t * (c - b) +
                3f * t * t * (d - c);
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * ((2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static float Smooth01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        private static float DirectionToAngle(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return 0f;
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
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

    internal interface IDLWCombatTarget
    {
        int CombatEntityId { get; }
        float CurrentHealth { get; }
        float MaximumHealth { get; }
        bool IsDestroyed { get; }
        bool ApplyDamage(float amount);
        void Repair(float amount);
    }

    internal static class DLWImperialPatrolRuntimeState
    {
        internal const float PatrolMaximumHealth = 360f;
        private static readonly Dictionary<int, float> HealthByShipId = new Dictionary<int, float>();

        internal static float GetHealth(int shipId)
        {
            if (!HealthByShipId.TryGetValue(shipId, out float health))
            {
                health = GetMaximumHealth(shipId);
                HealthByShipId[shipId] = health;
            }
            return health;
        }

        internal static float GetMaximumHealth(int shipId)
        {
            if (shipId >= 500 && shipId <= 535)
                return DLWArgusDefenseShipEntity.ArgusMaximumHealth;
            return DLWInquisitionPatrolCatalog.Contains(shipId)
                ? DLWInquisitionPatrolCatalog.GetMaximumHealth(shipId)
                : PatrolMaximumHealth;
        }

        internal static float ApplyDamage(int shipId, float amount)
        {
            float health = Mathf.Max(0f, GetHealth(shipId) - Mathf.Max(0f, amount));
            HealthByShipId[shipId] = health;
            return health;
        }

        internal static float Repair(int shipId, float amount)
        {
            float health = Mathf.Min(GetMaximumHealth(shipId), GetHealth(shipId) + Mathf.Max(0f, amount));
            HealthByShipId[shipId] = health;
            return health;
        }

        internal static void ApplyServerHealth(int shipId, float health)
        {
            HealthByShipId[shipId] = Mathf.Clamp(health, 0f, GetMaximumHealth(shipId));
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWImperialPatrolShipEntity : MonoBehaviour, IDLWCombatTarget
    {
        private const float MaximumSpeed = 620f;
        private const float MaximumAcceleration = 410f;
        private const float InquisitionMaximumSpeed = 470f;
        private const float InquisitionAcceleration = 305f;
        private const float BrakingAcceleration = 520f;
        private const float PositionCorrection = 1.45f;
        private const float TurnDegreesPerSecond = 185f;
        private const float InquisitionTurnDegreesPerSecond = 128f;
        private const float VisibilityFadeSeconds = 0.55f;
        private const float AvoidanceLookAhead = 920f;
        private const float AvoidanceStrength = 1380f;
        private const float SeparationRadius = 108f;
        private static readonly Vector2 CollisionHalfSize = new Vector2(30f, 48f);

        private int shipId;
        private RectTransform shipRoot;
        private Image body;
        private Image aura;
        private DLWPatrolEngineTrailGraphic trail;
        private DLWImperialPatrolV27Visual entityVisual;
        private CanvasGroup canvasGroup;
        private DLWOrbitalObstacle collisionObstacle;
        private Vector2 collisionHalfSize = new Vector2(30f, 48f);
        private RectTransform healthBarRoot;
        private RectTransform healthFill;
        private Vector2 targetPosition;
        private Vector2 targetDirection = Vector2.up;
        private Vector2 previousTargetPosition;
        private Vector2 targetVelocity;
        private Vector2 velocity;
        private bool routeVisible;
        private bool wasRouteVisible;
        private bool initialized;
        private float visibility;
        private float heading;
        private float damageFlash;
        private float engineThrust;
        private float collisionRecoverySeconds;

        internal RectTransform Root => shipRoot;
        internal int ShipId => shipId;
        internal Vector2 Velocity => velocity;
        internal float Visibility => visibility;
        public int CombatEntityId => 24000 + shipId;
        public string PersistentId => "imperial-patrol-" + shipId;
        public string FactionId => "empire";
        public float CurrentSpeed => velocity.magnitude;
        public float Acceleration => MaximumAcceleration;
        public float Braking => BrakingAcceleration;
        public float TurnRate => TurnDegreesPerSecond;
        public Vector2 CurrentTarget => targetPosition;
        public string PatrolState => IsDestroyed ? "destroyed" : !routeVisible ? "outside_sector" :
            velocity.sqrMagnitude < 25f ? "docked" : "en_route";
        public float CurrentHealth => DLWImperialPatrolRuntimeState.GetHealth(shipId);
        public float MaximumHealth => DLWImperialPatrolRuntimeState.GetMaximumHealth(shipId);
        public bool IsDestroyed => CurrentHealth <= 0f;

        internal void Configure(int id, RectTransform root, Image shipBody, Image reactorAura,
            DLWPatrolEngineTrailGraphic engineTrail, CanvasGroup group, DLWOrbitalObstacle obstacle,
            Vector2 shipCollisionHalfSize, RectTransform npcHealthBar, RectTransform npcHealthFill)
        {
            shipId = id;
            shipRoot = root;
            body = shipBody;
            aura = reactorAura;
            trail = engineTrail;
            canvasGroup = group;
            collisionObstacle = obstacle;
            collisionHalfSize = shipCollisionHalfSize;
            healthBarRoot = npcHealthBar;
            healthFill = npcHealthFill;
            if (!DLWInquisitionPatrolCatalog.Contains(id))
            {
                entityVisual = DLWImperialPatrolV27Visual.TryCreate(root, shipBody);
                if (entityVisual != null)
                {
                    if (aura != null)
                        aura.enabled = false;
                    if (trail != null)
                        trail.enabled = false;
                }
            }
            string role = DLWInquisitionPatrolCatalog.Contains(id)
                ? DLWInquisitionPatrolCatalog.GetName(id)
                : id >= DLWGarrisonPatrolCatalog.FirstEntityId
                ? DLWGarrisonPatrolCatalog.GetRole(id)
                : id >= DLWMilitaryPatrolCatalog.FirstEntityId
                    ? DLWMilitaryPatrolCatalog.GetRole(id)
                    : "ИМПЕРСКИЙ ПАТРУЛЬ №" + (id + 1).ToString("00");
            string subtitle = DLWInquisitionPatrolCatalog.Contains(id)
                ? DLWInquisitionPatrolCatalog.GetSquadName(id) + " · " + DLWInquisitionPatrolCatalog.GetRoleTitle(id)
                : "ИМПЕРСКИЙ ФЛОТ СОЛАРИСА";
            Vector2 interactionSize = DLWInquisitionPatrolCatalog.Contains(id)
                ? DLWInquisitionPatrolCatalog.GetVisualSize(id) * 1.75f
                : new Vector2(230f, 270f);
            DLWWorldInteractionTarget.Attach(root, DLWInteractionTargetKind.Npc,
                "patrol-" + id, role, subtitle, interactionSize);
            heading = 0f;
            visibility = 0f;
            DLWImperialPatrolRuntimeState.GetHealth(shipId);
            DLWCombatTargetRegistry.Register(this);
        }

        internal void SetRouteTarget(bool visible, Vector2 position, Vector2 direction, float deltaTime)
        {
            routeVisible = visible && !IsDestroyed;
            if (!routeVisible)
            {
                wasRouteVisible = false;
                return;
            }

            targetPosition = position;
            targetDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : Vector2.up;
            bool enteringRoute = !wasRouteVisible || !initialized || visibility <= 0.02f;
            if (enteringRoute)
            {
                shipRoot.anchoredPosition = targetPosition;
                velocity = targetDirection * 75f;
                targetVelocity = velocity;
                heading = DirectionToAngle(targetDirection);
                shipRoot.localRotation = Quaternion.Euler(0f, 0f, heading);
                initialized = true;
            }
            else
            {
                float safeDelta = Mathf.Max(0.001f, deltaTime);
                float routeSpeed = DLWInquisitionPatrolCatalog.Contains(shipId)
                    ? InquisitionMaximumSpeed * 0.9f
                    : MaximumSpeed * 0.92f;
                targetVelocity = Vector2.ClampMagnitude((targetPosition - previousTargetPosition) / safeDelta, routeSpeed);
            }

            previousTargetPosition = targetPosition;
            wasRouteVisible = true;
        }

        internal void Simulate(float deltaTime, float animationTime, List<DLWOrbitalObstacle> obstacles,
            DLWImperialPatrolShipEntity[] neighbours)
        {
            if (shipRoot == null || deltaTime <= 0f)
                return;

            float desiredVisibility = routeVisible && !IsDestroyed ? 1f : 0f;
            float fadeSpeed = 1f / VisibilityFadeSeconds;
            visibility = Mathf.MoveTowards(visibility, desiredVisibility, fadeSpeed * deltaTime);
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visibility;
                canvasGroup.blocksRaycasts = visibility > 0.45f && !IsDestroyed;
            }

            Vector2 currentPosition = shipRoot.anchoredPosition;
            if (routeVisible && !IsDestroyed)
            {
                bool inquisitionShip = DLWInquisitionPatrolCatalog.Contains(shipId);
                Vector2 positionError = targetPosition - currentPosition;
                float followerCatchUp = 0f;
                Vector2 correction = inquisitionShip
                    ? Vector2.ClampMagnitude(positionError * 0.38f, 165f)
                    : positionError * PositionCorrection;
                Vector2 desiredVelocity = targetVelocity + correction;
                if (inquisitionShip && DLWInquisitionPatrolCatalog.GetRole(shipId) != DLWInquisitionPatrolRole.Scanner)
                {
                    DLWImperialPatrolShipEntity leader = FindInquisitionLeader(neighbours);
                    if (leader != null && !leader.IsDestroyed && leader.Visibility > 0.25f)
                    {
                        Vector2 leaderForward = leader.Velocity.sqrMagnitude > 64f
                            ? leader.Velocity.normalized
                            : targetDirection;
                        Vector2 leaderRight = new Vector2(leaderForward.y, -leaderForward.x);
                        float side = DLWInquisitionPatrolCatalog.GetRole(shipId) == DLWInquisitionPatrolRole.Guardian
                            ? -1f : 1f;
                        Vector2 formationAnchor = leader.Root.anchoredPosition - leaderForward * 165f +
                            leaderRight * side * 82f;
                        positionError = formationAnchor - currentPosition;
                        followerCatchUp = Mathf.InverseLerp(230f, 620f, positionError.magnitude);
                        Vector2 leaderGuidance = leader.Velocity +
                            Vector2.ClampMagnitude(positionError * 1.08f, 285f);
                        desiredVelocity = Vector2.Lerp(desiredVelocity, leaderGuidance, 0.9f);
                    }
                }
                else if (inquisitionShip)
                {
                    float spread = GetFarthestSquadMateDistance(neighbours);
                    float cohesionBrake = Mathf.InverseLerp(300f, 720f, spread);
                    desiredVelocity *= Mathf.Lerp(1f, 0.62f, cohesionBrake);
                }
                if (targetVelocity.sqrMagnitude < 16f && positionError.sqrMagnitude < 144f)
                    desiredVelocity = Vector2.zero;

                Vector2 avoidance = CalculateObstacleAvoidance(currentPosition, desiredVelocity, obstacles,
                    out float obstacleThreat);
                Vector2 separation = CalculateSeparation(currentPosition, neighbours);
                if (inquisitionShip && obstacleThreat > 0.01f)
                {
                    desiredVelocity *= Mathf.Lerp(1f, 0.38f, obstacleThreat);
                    desiredVelocity += avoidance * AvoidanceStrength;
                }
                else
                    desiredVelocity += avoidance * 760f;
                desiredVelocity += separation * 250f;

                if (inquisitionShip && collisionRecoverySeconds > 0f)
                {
                    collisionRecoverySeconds = Mathf.Max(0f, collisionRecoverySeconds - deltaTime);
                    Vector2 forward = targetDirection.sqrMagnitude > 0.001f ? targetDirection : Vector2.up;
                    float sideSign = (ResolveSquadSteeringSeed(shipId) & 1) == 0 ? 1f : -1f;
                    desiredVelocity += new Vector2(-forward.y, forward.x) * sideSign * 310f;
                }

                float maximumSpeed = inquisitionShip
                    ? InquisitionMaximumSpeed + followerCatchUp * 95f
                    : MaximumSpeed;
                float acceleration = inquisitionShip
                    ? InquisitionAcceleration + followerCatchUp * 90f
                    : MaximumAcceleration;
                desiredVelocity = Vector2.ClampMagnitude(desiredVelocity, maximumSpeed);
                Vector2 previousVelocity = velocity;
                velocity = Vector2.MoveTowards(velocity, desiredVelocity, acceleration * deltaTime);
                float positiveAcceleration = velocity.sqrMagnitude > 1f
                    ? Mathf.Max(0f, Vector2.Dot((velocity - previousVelocity) / deltaTime, velocity.normalized))
                    : 0f;
                engineThrust = Mathf.MoveTowards(engineThrust,
                    Mathf.Clamp01(positiveAcceleration / acceleration), deltaTime * 3.5f);
            }
            else
            {
                velocity = Vector2.MoveTowards(velocity, Vector2.zero, BrakingAcceleration * deltaTime);
                engineThrust = Mathf.MoveTowards(engineThrust, 0f, deltaTime * 4.5f);
            }

            currentPosition += velocity * deltaTime;
            if (ResolveObstacleCollisions(ref currentPosition, obstacles) &&
                DLWInquisitionPatrolCatalog.Contains(shipId))
                collisionRecoverySeconds = Mathf.Max(collisionRecoverySeconds, 1.35f);
            shipRoot.anchoredPosition = currentPosition;
            if (entityVisual != null)
                entityVisual.SetSpeed(velocity.magnitude);

            if (velocity.sqrMagnitude > 100f)
            {
                float desiredAngle = DirectionToAngle(velocity);
                float turnRate = DLWInquisitionPatrolCatalog.Contains(shipId)
                    ? InquisitionTurnDegreesPerSecond
                    : TurnDegreesPerSecond;
                heading = Mathf.MoveTowardsAngle(heading, desiredAngle, turnRate * deltaTime);
                shipRoot.localRotation = Quaternion.Euler(0f, 0f, heading);
            }

            if (healthBarRoot != null)
            {
                float health01 = Mathf.Clamp01(CurrentHealth / Mathf.Max(1f, MaximumHealth));
                healthBarRoot.gameObject.SetActive(visibility > 0.45f && health01 < 0.999f && !IsDestroyed);
                healthBarRoot.localRotation = Quaternion.Euler(0f, 0f, -heading);
                if (healthFill != null)
                {
                    healthFill.anchorMin = Vector2.zero;
                    healthFill.anchorMax = new Vector2(health01, 1f);
                    healthFill.offsetMin = new Vector2(2f, 2f);
                    healthFill.offsetMax = new Vector2(-2f, -2f);
                    Image fillImage = healthFill.GetComponent<Image>();
                    if (fillImage != null)
                        fillImage.color = Color.Lerp(new Color(0.96f, 0.14f, 0.12f, 1f),
                            new Color(0.22f, 0.96f, 0.36f, 1f), health01);
                }
            }

            float thrust = !IsDestroyed ? engineThrust * visibility : 0f;
            if (trail != null)
                trail.SetThrust(thrust);

            if (aura != null)
            {
                float pulse = 0.5f + Mathf.Sin(animationTime * 4.2f + shipId) * 0.5f;
                Color color = aura.color;
                color.a = visibility * (0.045f + thrust * 0.12f + pulse * 0.035f);
                aura.color = color;
            }

            damageFlash = Mathf.MoveTowards(damageFlash, 0f, deltaTime * 2.8f);
            if (body != null)
            {
                float damageRatio = 1f - Mathf.Clamp01(CurrentHealth / MaximumHealth);
                Color damaged = Color.Lerp(Color.white, new Color(1f, 0.48f, 0.34f, 1f), damageRatio * 0.58f);
                body.color = Color.Lerp(damaged, Color.white, damageFlash);
                entityVisual?.SetTint(body.color);
            }

            if (collisionObstacle != null)
                collisionObstacle.enabled = visibility >= 0.45f && !IsDestroyed;
        }

        private bool ResolveObstacleCollisions(ref Vector2 position, List<DLWOrbitalObstacle> obstacles)
        {
            if (obstacles == null)
                return false;
            bool collided = false;
            for (int pass = 0; pass < 2; pass++)
            {
                bool resolved = false;
                for (int i = 0; i < obstacles.Count; i++)
                {
                    DLWOrbitalObstacle obstacle = obstacles[i];
                    if (obstacle == null || obstacle == collisionObstacle)
                        continue;
                    DLWImperialPatrolShipEntity otherShip = obstacle.GetComponent<DLWImperialPatrolShipEntity>();
                    if (otherShip != null && IsSameSquad(shipId, otherShip.ShipId))
                        continue;
                    if (obstacle.ResolveCollision(ref position, collisionHalfSize, ref velocity))
                    {
                        resolved = true;
                        collided = true;
                    }
                }
                if (!resolved)
                    break;
            }
            return collided;
        }

        private Vector2 CalculateObstacleAvoidance(Vector2 position, Vector2 intendedVelocity,
            List<DLWOrbitalObstacle> obstacles, out float strongestThreat)
        {
            strongestThreat = 0f;
            if (obstacles == null || intendedVelocity.sqrMagnitude < 25f)
                return Vector2.zero;

            Vector2 steering = Vector2.zero;
            bool inquisitionShip = DLWInquisitionPatrolCatalog.Contains(shipId);
            for (int i = 0; i < obstacles.Count; i++)
            {
                DLWOrbitalObstacle obstacle = obstacles[i];
                if (obstacle == null || obstacle == collisionObstacle || !obstacle.IsActive)
                    continue;
                DLWImperialPatrolShipEntity otherShip = obstacle.GetComponent<DLWImperialPatrolShipEntity>();
                if (otherShip != null && IsSameSquad(shipId, otherShip.ShipId))
                    continue;
                if (inquisitionShip)
                {
                    if (obstacle.TryGetSweptAvoidance(position, intendedVelocity, collisionHalfSize,
                        AvoidanceLookAhead, 225f, ResolveSquadSteeringSeed(shipId),
                        out Vector2 candidate, out float threat))
                    {
                        steering += candidate;
                        strongestThreat = Mathf.Max(strongestThreat, threat);
                    }
                }
                else if (obstacle.TryGetAvoidance(position, intendedVelocity, collisionHalfSize, 310f,
                    ResolveSquadSteeringSeed(shipId), out Vector2 candidate))
                {
                    steering += candidate;
                    strongestThreat = Mathf.Max(strongestThreat, candidate.magnitude);
                }
            }
            return Vector2.ClampMagnitude(steering, 1f);
        }

        private static bool IsSameSquad(int leftId, int rightId)
        {
            return ResolveSquadId(leftId) == ResolveSquadId(rightId);
        }

        private static int ResolveSquadId(int id)
        {
            if (id >= 41 && id <= 43)
                return 410;
            if (id >= 100)
                return 1000 + (id - 100) / 3;
            if (id >= 28 && id <= 29)
                return 280;
            if (id >= 26 && id <= 27)
                return 260;
            if (id >= 23 && id <= 25)
                return 230;
            if (id >= 20 && id <= 22)
                return 200;
            if (id >= 17 && id <= 19)
                return 170;
            if (id >= 15 && id <= 16)
                return 150;
            if (id >= 12 && id <= 14)
                return 120;
            if (id >= 10 && id <= 11)
                return 100;
            return id / 3;
        }

        private static int ResolveSquadSteeringSeed(int id)
        {
            if (id >= 41 && id <= 43)
                return 41;
            if (id >= 10 && id <= 14)
                return 12;
            if (id >= 15 && id <= 19)
                return 18;
            if (id >= 20)
                return 20 + (id - 20) / 3;
            return id / 3;
        }

        private DLWImperialPatrolShipEntity FindInquisitionLeader(DLWImperialPatrolShipEntity[] neighbours)
        {
            if (neighbours == null || !DLWInquisitionPatrolCatalog.Contains(shipId))
                return null;
            int leaderId = DLWInquisitionPatrolCatalog.FirstEntityId +
                DLWInquisitionPatrolCatalog.GetSquadIndex(shipId) * 3;
            for (int i = 0; i < neighbours.Length; i++)
            {
                DLWImperialPatrolShipEntity candidate = neighbours[i];
                if (candidate != null && candidate.ShipId == leaderId)
                    return candidate;
            }
            return null;
        }

        private float GetFarthestSquadMateDistance(DLWImperialPatrolShipEntity[] neighbours)
        {
            if (neighbours == null || shipRoot == null)
                return 0f;
            float farthest = 0f;
            for (int i = 0; i < neighbours.Length; i++)
            {
                DLWImperialPatrolShipEntity candidate = neighbours[i];
                if (candidate == null || candidate == this || candidate.Root == null ||
                    candidate.Visibility < 0.25f || !IsSameSquad(shipId, candidate.ShipId))
                    continue;
                farthest = Mathf.Max(farthest,
                    Vector2.Distance(shipRoot.anchoredPosition, candidate.Root.anchoredPosition));
            }
            return farthest;
        }

        private Vector2 CalculateSeparation(Vector2 position, DLWImperialPatrolShipEntity[] neighbours)
        {
            if (neighbours == null)
                return Vector2.zero;

            Vector2 separation = Vector2.zero;
            for (int i = 0; i < neighbours.Length; i++)
            {
                DLWImperialPatrolShipEntity neighbour = neighbours[i];
                if (neighbour == null || neighbour == this || neighbour.Visibility < 0.25f || neighbour.Root == null)
                    continue;
                Vector2 delta = position - neighbour.Root.anchoredPosition;
                float distance = delta.magnitude;
                if (distance < 0.01f || distance >= SeparationRadius)
                    continue;
                separation += delta / distance * (1f - distance / SeparationRadius);
            }
            return Vector2.ClampMagnitude(separation, 1f);
        }

        public bool ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDestroyed)
                return false;
            DLWImperialPatrolRuntimeState.ApplyDamage(shipId, amount);
            damageFlash = 1f;
            if (shipId >= DLWGarrisonPatrolCatalog.FirstEntityId)
            {
                if (DLWInquisitionPatrolCatalog.Contains(shipId))
                {
                    CosmicPresenceService.Ensure().RecordChronicleEvent(
                        CosmicPresenceService.DynastyLegacyWorld,
                        IsDestroyed ? "inquisition_patrol_destroyed" : "inquisition_patrol_damaged",
                        IsDestroyed ? "КОРАБЛЬ ИНКВИЗИЦИИ УНИЧТОЖЕН" : "ЗВЕНО ИНКВИЗИЦИИ АТАКОВАНО",
                        DLWInquisitionPatrolCatalog.GetName(shipId) + (IsDestroyed
                            ? " потерян. Палата Инквизиции объявила нарушителя вне закона."
                            : " получил повреждения. Остаток здоровья: " + Mathf.RoundToInt(CurrentHealth) + "/" +
                              Mathf.RoundToInt(MaximumHealth) + "."));
                }
                else
                {
                CosmicPresenceService.Ensure().RecordChronicleEvent(
                    CosmicPresenceService.DynastyLegacyWorld,
                    IsDestroyed ? "garrison_patrol_destroyed" : "garrison_patrol_damaged",
                    IsDestroyed ? "КОРАБЛЬ ГАРНИЗОНА УНИЧТОЖЕН" : "КОРАБЛЬ ГАРНИЗОНА ПОВРЕЖДЁН",
                    DLWGarrisonPatrolCatalog.GetRole(shipId) + (IsDestroyed
                        ? " потерян. Командный центр запрашивает пополнение резерва."
                        : " получил повреждения. Остаток здоровья: " + Mathf.RoundToInt(CurrentHealth) + "/" + Mathf.RoundToInt(MaximumHealth) + "."));
                }
            }
            else if (shipId >= DLWMilitaryPatrolCatalog.FirstEntityId)
            {
                CosmicPresenceService.Ensure().RecordChronicleEvent(
                    CosmicPresenceService.DynastyLegacyWorld,
                    IsDestroyed ? "military_patrol_destroyed" : "military_patrol_damaged",
                    IsDestroyed ? "КОРАБЛЬ ВОЕННОГО КОМПЛЕКСА УНИЧТОЖЕН" : "ПАТРУЛЬ ПОЛУЧИЛ ПОВРЕЖДЕНИЯ",
                    DLWMilitaryPatrolCatalog.GetRole(shipId) + (IsDestroyed
                        ? " потерян. Звено продолжает выполнение задачи и запрашивает ремонтное пополнение."
                        : " получил повреждения. Остаток здоровья: " + Mathf.RoundToInt(CurrentHealth) + "/" + Mathf.RoundToInt(MaximumHealth) + "."));
            }
            if (IsDestroyed)
            {
                routeVisible = false;
                if (collisionObstacle != null)
                    collisionObstacle.enabled = false;
                return true;
            }
            return false;
        }

        public void Repair(float amount)
        {
            if (amount <= 0f)
                return;
            DLWImperialPatrolRuntimeState.Repair(shipId, amount);
        }

        private static float DirectionToAngle(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.0001f)
                return 0f;
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
        }
    }

    internal sealed class DLWPatrolEngineTrailGraphic : MaskableGraphic
    {
        private float thrust;
        private bool visualInitialized;

        internal void SetThrust(float value)
        {
            float next = Mathf.Clamp01(value);
            if (Application.isMobilePlatform)
                next = Mathf.Round(next * 12f) / 12f;
            if (Mathf.Abs(next - thrust) < 0.002f)
                return;
            thrust = next;
            if (!visualInitialized)
            {
                visualInitialized = true;
                Color current = color;
                current.a = 1f;
                color = current;
            }
            canvasRenderer.SetAlpha(0.52f * thrust);
            rectTransform.localScale = new Vector3(
                Mathf.Lerp(0.42f, 1f, thrust),
                Mathf.Lerp(0.2f, 1f, thrust), 1f);
        }

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            Rect rect = GetPixelAdjustedRect();
            Color32 topColor = color;
            Color32 bottomColor = new Color(color.r, color.g, color.b, 0f);
            float topHalfWidth = rect.width * 0.5f;
            float bottomHalfWidth = rect.width * 0.08f;

            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = new Vector3(-topHalfWidth, rect.yMax);
            vertex.color = topColor;
            vertexHelper.AddVert(vertex);
            vertex.position = new Vector3(topHalfWidth, rect.yMax);
            vertexHelper.AddVert(vertex);
            vertex.position = new Vector3(-bottomHalfWidth, rect.yMin);
            vertex.color = bottomColor;
            vertexHelper.AddVert(vertex);
            vertex.position = new Vector3(bottomHalfWidth, rect.yMin);
            vertexHelper.AddVert(vertex);
            vertexHelper.AddTriangle(0, 1, 2);
            vertexHelper.AddTriangle(1, 3, 2);
        }
    }
}
