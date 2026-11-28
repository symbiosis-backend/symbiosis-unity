using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWMilitaryStationKind
    {
        CommandBastion,
        Hangar,
        Training,
        Tactical,
        Equipment,
        Infirmary,
        RepairDock,
        PatrolBerth,
        DefenseBattery,
        Supply
    }

    internal readonly struct DLWMilitaryStationDefinition
    {
        internal readonly string Name;
        internal readonly DLWMilitaryStationKind Kind;
        internal readonly Vector2 Position;
        internal readonly Vector2 Size;

        internal DLWMilitaryStationDefinition(string name, DLWMilitaryStationKind kind, Vector2 position, Vector2 size)
        {
            Name = name;
            Kind = kind;
            Position = position;
            Size = size;
        }
    }

    internal static class DLWMilitaryComplexConfig
    {
        internal const string LocationId = "4";
        internal const string InfirmaryObjectId = "25";
        internal const string SupplyTaskId = "military.patrol_supply.v1";
        internal const int SupplyGloryReward = 2;
        internal const int SupplyReputationReward = 3;
        internal static readonly Vector2 CommandPosition = new Vector2(0f, 260f);
        internal static readonly Vector2 InfirmaryPosition = new Vector2(850f, -1120f);

        internal static readonly DLWMilitaryStationDefinition[] Stations =
        {
            new DLWMilitaryStationDefinition("ЦЕНТРАЛЬНЫЙ КОМАНДНЫЙ БАСТИОН", DLWMilitaryStationKind.CommandBastion, CommandPosition, new Vector2(1040f, 720f)),
            new DLWMilitaryStationDefinition("ЛЕВЫЙ ВОЕННЫЙ АНГАР", DLWMilitaryStationKind.Hangar, new Vector2(-2250f, 780f), new Vector2(760f, 540f)),
            new DLWMilitaryStationDefinition("ПРАВЫЙ ВОЕННЫЙ АНГАР", DLWMilitaryStationKind.Hangar, new Vector2(2250f, 780f), new Vector2(760f, 540f)),
            new DLWMilitaryStationDefinition("ТРЕНИРОВОЧНАЯ СТАНЦИЯ", DLWMilitaryStationKind.Training, new Vector2(-1900f, -1000f), new Vector2(720f, 480f)),
            new DLWMilitaryStationDefinition("ТАКТИЧЕСКИЙ ЦЕНТР", DLWMilitaryStationKind.Tactical, new Vector2(0f, 1500f), new Vector2(680f, 460f)),
            new DLWMilitaryStationDefinition("ПЛАТФОРМА ОСНАЩЕНИЯ", DLWMilitaryStationKind.Equipment, new Vector2(2050f, -970f), new Vector2(760f, 500f)),
            new DLWMilitaryStationDefinition("ВОЕННЫЙ ЛАЗАРЕТ · ОБЪЕКТ 25", DLWMilitaryStationKind.Infirmary, InfirmaryPosition, new Vector2(700f, 470f)),
            new DLWMilitaryStationDefinition("РЕМОНТНЫЙ ДОК", DLWMilitaryStationKind.RepairDock, new Vector2(-650f, -1300f), new Vector2(780f, 500f)),
            new DLWMilitaryStationDefinition("ЛЕВАЯ ПАТРУЛЬНАЯ СТОЯНКА", DLWMilitaryStationKind.PatrolBerth, new Vector2(-3350f, 1550f), new Vector2(500f, 340f)),
            new DLWMilitaryStationDefinition("ПРАВАЯ ПАТРУЛЬНАЯ СТОЯНКА", DLWMilitaryStationKind.PatrolBerth, new Vector2(3350f, 1550f), new Vector2(500f, 340f))
        };
    }

    internal readonly struct DLWMilitaryAccessDecision
    {
        internal readonly bool IsAllowed;
        internal readonly string Status;
        internal readonly string Message;

        internal DLWMilitaryAccessDecision(bool allowed, string status, string message)
        {
            IsAllowed = allowed;
            Status = status;
            Message = message;
        }
    }

    internal interface IDLWMilitaryAccessAuthority
    {
        DLWMilitaryAccessDecision Evaluate(in DLWTransitAccessProfile profile);
    }

    internal sealed class DLWLocalMilitaryAccessAuthority : IDLWMilitaryAccessAuthority
    {
        public DLWMilitaryAccessDecision Evaluate(in DLWTransitAccessProfile profile)
        {
            if (profile.IsWanted)
                return new DLWMilitaryAccessDecision(false, "ДОСТУП ЗАПРЕЩЁН · РОЗЫСК", "Военная служба требует пройти проверку у караула.");
            if (profile.Reputation < -20 && !profile.IsPatrolMember && !profile.HasStoryClearance)
                return new DLWMilitaryAccessDecision(false, "ДОСТУП ЗАПРЕЩЁН · РЕПУТАЦИЯ", "Уровень доверия Империи недостаточен.");
            if (!profile.IsCitizen && !profile.IsImperialAffiliated && !profile.IsPatrolMember && !profile.HasStoryClearance)
                return new DLWMilitaryAccessDecision(false, "НЕТ ИМПЕРСКОГО ДОПУСКА", "Нужны гражданство, принадлежность к Империи или сюжетный допуск.");
            return new DLWMilitaryAccessDecision(true, "ДОСТУП ПОДТВЕРЖДЁН", "Гражданский коридор Военного комплекса открыт.");
        }
    }

    internal static class DLWMilitaryAccess
    {
        internal static IDLWMilitaryAccessAuthority Authority { get; set; } = new DLWLocalMilitaryAccessAuthority();

        internal static DLWMilitaryAccessDecision Evaluate()
        {
            DLWTransitAccessProfile profile = DLWTransitAccessProfileProvider.GetLocalTestProfile();
            return Authority.Evaluate(in profile);
        }
    }

    [Serializable]
    internal sealed class DLWMilitaryTaskState
    {
        public int schemaVersion = 1;
        public bool patrolSupplyCompleted;
        public string completedAt;
    }

    internal interface IDLWMilitaryTaskAuthority
    {
        bool TryCompletePatrolSupply(out string result);
        bool IsPatrolSupplyCompleted { get; }
    }

    internal sealed class DLWLocalMilitaryTaskAuthority : IDLWMilitaryTaskAuthority
    {
        private const string StoragePrefix = "DynastyLegacy.MilitaryComplex.v1.";
        private readonly string storageKey;
        private readonly DLWMilitaryTaskState state;

        internal DLWLocalMilitaryTaskAuthority()
        {
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            string owner = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id.Trim() : "device";
            storageKey = StoragePrefix + owner;
            string json = PlayerPrefs.GetString(storageKey, string.Empty);
            state = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<DLWMilitaryTaskState>(json);
            state ??= new DLWMilitaryTaskState();
        }

        public bool IsPatrolSupplyCompleted => state.patrolSupplyCompleted;

        public bool TryCompletePatrolSupply(out string result)
        {
            if (state.patrolSupplyCompleted)
            {
                result = "Звено уже снабжено. Состояние задания сохранено.";
                return false;
            }

            DLWMilitaryAccessDecision access = DLWMilitaryAccess.Evaluate();
            if (!access.IsAllowed)
            {
                result = access.Message;
                return false;
            }

            DLWCraftsmenProductionService production = DLWCraftsmenProductionService.Ensure();
            if (!production.TryConsumeRepairKits(1, out result))
                return false;

            DynastyLegacySession session = DynastyLegacySession.Load();
            if (!session.CompleteMilitarySupplyOrder(DLWMilitaryComplexConfig.SupplyGloryReward,
                    DLWMilitaryComplexConfig.SupplyReputationReward, out DynastyChronicleRecord record))
            {
                result = "Награда не подтверждена. Повторите запрос позднее.";
                return false;
            }

            state.patrolSupplyCompleted = true;
            state.completedAt = DateTime.UtcNow.ToString("O");
            PlayerPrefs.SetString(storageKey, JsonUtility.ToJson(state));
            PlayerPrefs.Save();

            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "military_patrol_supply",
                record.title,
                record.body);
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "military_resource_transfer",
                "РЕСУРС ПЕРЕДАН ВОЕННОМУ КОМПЛЕКСУ",
                "Один ремонтный комплект принят службой снабжения и закреплён за патрульным звеном.");
            result = "Поставка принята. +2 славы, +3 военной репутации.";
            return true;
        }
    }

    internal static class DLWMilitaryTaskService
    {
        internal static IDLWMilitaryTaskAuthority Authority { get; set; }

        internal static IDLWMilitaryTaskAuthority Resolve()
        {
            return Authority ??= new DLWLocalMilitaryTaskAuthority();
        }
    }

    internal sealed class DLWMilitaryTreatmentRequest
    {
        internal string PatientProfileId;
        internal string TreatmentKind;
        internal string SourceLocationId;
    }

    internal interface IDLWMilitaryTreatmentAuthority
    {
        bool TryStabilize(DLWMilitaryTreatmentRequest request, out string result);
    }

    internal sealed class DLWLocalMilitaryTreatmentAuthority : IDLWMilitaryTreatmentAuthority
    {
        public bool TryStabilize(DLWMilitaryTreatmentRequest request, out string result)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.PatientProfileId))
            {
                result = "Профиль пациента не найден.";
                return false;
            }
            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "military_infirmary_treatment",
                "СТАБИЛИЗАЦИЯ В ВОЕННОМ ЛАЗАРЕТЕ",
                "Лазарет №25 провёл диагностику, стабилизацию и проверку техномагических имплантов профиля.");
            result = "Стабилизация завершена. Контракт готов к передаче серверной системе здоровья.";
            return true;
        }
    }

    internal static class DLWMilitaryTreatmentService
    {
        internal static IDLWMilitaryTreatmentAuthority Authority { get; set; } = new DLWLocalMilitaryTreatmentAuthority();
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMilitaryComplexController : MonoBehaviour
    {
        private const string BastionSpritePath = "DynastyLegacy/dlw_env_military_bastion_v1";
        private const string HangarSpritePath = "DynastyLegacy/dlw_env_military_interceptor_hangar_v3";
        private const string PatrolDockSpritePath = "DynastyLegacy/dlw_env_military_patrol_dock_v2";
        private const string TrainingSpritePath = "DynastyLegacy/dlw_military_training_station_v1";
        private const string TacticalSpritePath = "DynastyLegacy/dlw_military_tactical_center_v1";
        private const string EquipmentSpritePath = "DynastyLegacy/dlw_military_equipment_platform_v1";
        private const string InfirmarySpritePath = "DynastyLegacy/dlw_military_infirmary_v1";
        private const string RepairDockSpritePath = "DynastyLegacy/dlw_military_repair_dock_v1";
        private const string DefenseBatterySpritePath = "DynastyLegacy/dlw_military_defense_battery_v1";
        private const string SupplyContainersSpritePath = "DynastyLegacy/dlw_military_supply_containers_v1";
        private const string NavigationBeaconSpritePath = "DynastyLegacy/dlw_military_navigation_beacon_v1";
        private static readonly Color Gold = new Color(1f, 0.67f, 0.18f, 1f);
        private static readonly Color Red = new Color(0.92f, 0.2f, 0.16f, 1f);
        private static readonly Color Orange = new Color(1f, 0.42f, 0.12f, 1f);
        private static readonly Color Cyan = new Color(0.2f, 0.84f, 1f, 1f);

        private RectTransform worldRoot;
        private RectTransform uiRoot;
        private RectTransform commandRoot;
        private RectTransform infirmaryRoot;
        private RectTransform proximityTarget;
        private DLWPlayerCapsuleController capsule;
        private GameObject proximityPanel;
        private TMP_Text proximityTitle;
        private TMP_Text proximityBody;
        private Button proximityAction;
        private GameObject commandWindow;
        private TMP_Text commandContent;
        private TMP_Text commandStatus;
        private Button supplyButton;
        private readonly List<Button> tabs = new List<Button>(5);
        private string activeTab = "ПАТРУЛИ";
        private IDLWMilitaryTaskAuthority taskAuthority;

        internal static DLWMilitaryComplexController Create(RectTransform worldObjectsRoot, RectTransform safeAreaRoot, RectTransform header)
        {
            if (worldObjectsRoot == null || safeAreaRoot == null)
                return null;
            DLWMilitaryComplexController existing = worldObjectsRoot.GetComponent<DLWMilitaryComplexController>();
            if (existing != null)
                return existing;
            DLWMilitaryComplexController controller = worldObjectsRoot.gameObject.AddComponent<DLWMilitaryComplexController>();
            controller.worldRoot = worldObjectsRoot;
            controller.uiRoot = safeAreaRoot;
            controller.Build(header);
            return controller;
        }

        private void Build(RectTransform header)
        {
            taskAuthority = DLWMilitaryTaskService.Resolve();
            TMP_Text title = CreateText(header, "MilitaryLocationTitle", "ВОЕННЫЙ КОМПЛЕКС · 4", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.28f, 0.14f), new Vector2(0.64f, 0.86f));
            title.color = Gold;

            for (int i = 0; i < DLWMilitaryComplexConfig.Stations.Length; i++)
            {
                DLWMilitaryStationDefinition station = DLWMilitaryComplexConfig.Stations[i];
                Sprite sprite = LoadStationSprite(station.Kind);
                RectTransform root = CreateStation(station, sprite, i);
                if (station.Kind == DLWMilitaryStationKind.CommandBastion)
                    commandRoot = root;
                if (station.Kind == DLWMilitaryStationKind.Infirmary)
                    infirmaryRoot = root;
            }

            CreateDefenseBattery(new Vector2(-3600f, -450f), -18f, 0);
            CreateDefenseBattery(new Vector2(3600f, -450f), 18f, 1);
            CreateDefenseBattery(new Vector2(-1150f, 2300f), -8f, 2);
            CreateDefenseBattery(new Vector2(1150f, 2300f), 8f, 3);
            CreateSupplyContainers(new Vector2(-3200f, -1550f));
            CreateNavigationBeacon(new Vector2(-5200f, 0f), "МАРШРУТ К ЛЕВОМУ КОЛЬЦУ", 0f);
            CreateNavigationBeacon(new Vector2(5200f, 0f), "МАРШРУТ К ПРАВОМУ КОЛЬЦУ", Mathf.PI);
            BuildProximityPanel();
            BuildCommandWindow();

            CosmicPresenceService.Ensure().RecordChronicleEvent(
                CosmicPresenceService.DynastyLegacyWorld,
                "military_complex_entered",
                "ВХОД В ВОЕННЫЙ КОМПЛЕКС",
                "Капсула вошла в гражданский транспортный коридор внутреннего военного узла №4.");
        }

        private static Sprite LoadStationSprite(DLWMilitaryStationKind kind)
        {
            string path;
            switch (kind)
            {
                case DLWMilitaryStationKind.CommandBastion: path = BastionSpritePath; break;
                case DLWMilitaryStationKind.Hangar: path = HangarSpritePath; break;
                case DLWMilitaryStationKind.Training: path = TrainingSpritePath; break;
                case DLWMilitaryStationKind.Tactical: path = TacticalSpritePath; break;
                case DLWMilitaryStationKind.Equipment: path = EquipmentSpritePath; break;
                case DLWMilitaryStationKind.Infirmary: path = InfirmarySpritePath; break;
                case DLWMilitaryStationKind.RepairDock: path = RepairDockSpritePath; break;
                case DLWMilitaryStationKind.PatrolBerth: path = PatrolDockSpritePath; break;
                default: return null;
            }

            Sprite sprite = global::DownloadedResources.Load<Sprite>(path);
            if (sprite == null)
                Debug.LogError("Military Complex sprite is missing: " + path);
            return sprite;
        }

        private RectTransform CreateStation(DLWMilitaryStationDefinition station, Sprite sprite, int index)
        {
            RectTransform root = new GameObject(station.Name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            SetAnchored(root, station.Size, station.Position);

            if (sprite != null)
            {
                Image image = CreateImage(root, "StationArt", Color.white);
                image.sprite = sprite;
                image.preserveAspect = true;
                image.raycastTarget = false;
                Stretch(image.rectTransform);
                if (station.Position.x > 0f && station.Kind == DLWMilitaryStationKind.Hangar)
                    image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            }
            else
                Debug.LogError("Military Complex station has no art: " + station.Name);

            TMP_Text label = CreateText(root, "StationLabel", station.Name, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(station.Size.x, 42f), new Vector2(0f, -station.Size.y * 0.5f - 22f));
            label.color = station.Kind == DLWMilitaryStationKind.Infirmary ? new Color(0.55f, 0.95f, 0.8f, 0.95f) : new Color(1f, 0.72f, 0.34f, 0.9f);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, station.Size * 0.36f);

            if (station.Kind == DLWMilitaryStationKind.Hangar)
                CreateHangarSafeZones(root, station.Position.x < 0f, index);
            else if (station.Kind != DLWMilitaryStationKind.CommandBastion)
                root.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(3f + index % 3, 0.035f, index * 0.73f);
            return root;
        }

        private void CreateHangarSafeZones(RectTransform hangar, bool left, int seed)
        {
            float direction = left ? 1f : -1f;
            CreateMarker(hangar, "HangarExit", new Vector2(direction * 470f, 0f));
            CreateMarker(hangar, "FormationZone", new Vector2(direction * 760f, 0f));
            CreateMarker(hangar, "ReturnZone", new Vector2(direction * 610f, -220f));
            CreateMarker(hangar, "StoragePoint", new Vector2(-direction * 210f, 0f));
        }

        private RectTransform CreateMarker(RectTransform parent, string name, Vector2 position)
        {
            RectTransform marker = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            marker.SetParent(parent, false);
            SetAnchored(marker, Vector2.zero, position);
            return marker;
        }

        private void CreateDefenseBattery(Vector2 position, float angle, int seed)
        {
            RectTransform root = new GameObject("DefenseBattery_" + (seed + 1), typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            SetAnchored(root, new Vector2(300f, 270f), position);
            root.localRotation = Quaternion.Euler(0f, 0f, angle);
            Image art = CreateImage(root, "DefenseBatteryArt", Color.white);
            art.sprite = global::DownloadedResources.Load<Sprite>(DefenseBatterySpritePath);
            art.enabled = art.sprite != null;
            if (art.sprite == null)
                Debug.LogError("Military Complex sprite is missing: " + DefenseBatterySpritePath);
            art.preserveAspect = true;
            art.raycastTarget = false;
            Stretch(art.rectTransform);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(112f, 105f));
        }

        private void CreateSupplyContainers(Vector2 position)
        {
            RectTransform root = new GameObject("MilitarySupplyContainers", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            SetAnchored(root, new Vector2(620f, 400f), position);
            Image art = CreateImage(root, "SupplyContainersArt", Color.white);
            art.sprite = global::DownloadedResources.Load<Sprite>(SupplyContainersSpritePath);
            art.enabled = art.sprite != null;
            if (art.sprite == null)
                Debug.LogError("Military Complex sprite is missing: " + SupplyContainersSpritePath);
            art.preserveAspect = true;
            art.raycastTarget = false;
            Stretch(art.rectTransform);
            root.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(250f, 135f));
            TMP_Text label = CreateText(root, "SupplyLabel", "ВОЕННОЕ СНАБЖЕНИЕ", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(label.rectTransform, new Vector2(600f, 38f), new Vector2(0f, -220f));
            label.color = Gold;
        }

        private void CreateNavigationBeacon(Vector2 position, string label, float phase)
        {
            RectTransform root = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(worldRoot, false);
            SetAnchored(root, new Vector2(220f, 260f), position);
            Image art = CreateImage(root, "NavigationBeaconArt", Color.white);
            art.sprite = global::DownloadedResources.Load<Sprite>(NavigationBeaconSpritePath);
            art.enabled = art.sprite != null;
            if (art.sprite == null)
                Debug.LogError("Military Complex sprite is missing: " + NavigationBeaconSpritePath);
            art.preserveAspect = true;
            art.raycastTarget = false;
            Stretch(art.rectTransform);
            TMP_Text text = CreateText(root, "Label", label, 12f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(text.rectTransform, new Vector2(380f, 36f), new Vector2(0f, -150f));
            text.color = new Color(0.52f, 0.85f, 1f, 0.82f);
        }

        private void BuildProximityPanel()
        {
            Image panel = CreatePanel(uiRoot, "MilitaryInteraction", new Color(0.015f, 0.025f, 0.038f, 0.985f), Gold);
            SetAnchors(panel.rectTransform, new Vector2(0.32f, 0.2f), new Vector2(0.68f, 0.46f));
            proximityTitle = CreateText(panel.rectTransform, "Title", string.Empty, 21f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(proximityTitle.rectTransform, new Vector2(0.06f, 0.69f), new Vector2(0.94f, 0.91f));
            proximityBody = CreateText(panel.rectTransform, "Body", string.Empty, 15f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(proximityBody.rectTransform, new Vector2(0.08f, 0.35f), new Vector2(0.92f, 0.67f));
            proximityBody.color = new Color(0.82f, 0.88f, 0.94f, 1f);
            proximityAction = CreateButton(panel.rectTransform, "Action", "ИНФО", new Color(0.12f, 0.06f, 0.035f, 1f), Gold, OpenCommandWindow, 16f);
            SetAnchors(proximityAction.image.rectTransform, new Vector2(0.25f, 0.075f), new Vector2(0.75f, 0.3f));
            proximityPanel = panel.gameObject;
            DLWObjectActionRuntime.Bind(proximityPanel, proximityAction, uiRoot, () => proximityTarget,
                "Военный комплекс");
            proximityPanel.SetActive(false);
        }

        private void BuildCommandWindow()
        {
            Image overlay = CreateImage(uiRoot, "MilitaryCommandWindow", new Color(0.004f, 0.008f, 0.015f, 0.975f));
            SetAnchors(overlay.rectTransform, new Vector2(0.045f, 0.055f), new Vector2(0.955f, 0.94f));
            Image frame = CreatePanel(overlay.rectTransform, "Frame", new Color(0.02f, 0.025f, 0.036f, 1f), Gold);
            SetAnchors(frame.rectTransform, new Vector2(0.018f, 0.025f), new Vector2(0.982f, 0.975f));
            TMP_Text title = CreateText(frame.rectTransform, "Title", "ЦЕНТРАЛЬНЫЙ КОМАНДНЫЙ БАСТИОН", 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.965f));
            title.color = Gold;

            string[] labels = { "КОМАНДОВАНИЕ", "ПАТРУЛИ", "СНАБЖЕНИЕ", "ЛАЗАРЕТ", "ВОЕННЫЙ СТАТУС" };
            for (int i = 0; i < labels.Length; i++)
            {
                string captured = labels[i];
                Button tab = CreateButton(frame.rectTransform, "Tab" + i, captured, new Color(0.055f, 0.045f, 0.045f, 1f), i == 1 || i == 2 ? Orange : new Color(0.55f, 0.42f, 0.25f, 1f), () => SelectTab(captured), 13f);
                SetAnchors(tab.image.rectTransform, new Vector2(0.035f + i * 0.19f, 0.725f), new Vector2(0.205f + i * 0.19f, 0.855f));
                tabs.Add(tab);
            }

            commandContent = CreateText(frame.rectTransform, "Content", string.Empty, 18f, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            SetAnchors(commandContent.rectTransform, new Vector2(0.07f, 0.23f), new Vector2(0.93f, 0.70f));
            commandContent.color = new Color(0.84f, 0.89f, 0.94f, 1f);
            commandStatus = CreateText(frame.rectTransform, "Status", string.Empty, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(commandStatus.rectTransform, new Vector2(0.08f, 0.14f), new Vector2(0.72f, 0.21f));
            commandStatus.color = Cyan;
            supplyButton = CreateButton(frame.rectTransform, "SupplyAction", "ПЕРЕДАТЬ РЕМОНТНЫЙ КОМПЛЕКТ", new Color(0.16f, 0.07f, 0.035f, 1f), Orange, CompleteSupplyTask, 15f);
            SetAnchors(supplyButton.image.rectTransform, new Vector2(0.20f, 0.035f), new Vector2(0.7f, 0.16f));
            Button close = CreateButton(frame.rectTransform, "Close", "ЗАКРЫТЬ", new Color(0.06f, 0.07f, 0.085f, 1f), new Color(0.68f, 0.74f, 0.82f, 1f), CloseCommandWindow, 15f);
            SetAnchors(close.image.rectTransform, new Vector2(0.75f, 0.035f), new Vector2(0.95f, 0.16f));
            commandWindow = overlay.gameObject;
            commandWindow.SetActive(false);
        }

        private void Update()
        {
            if (capsule == null && worldRoot != null)
            {
                capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
                if (capsule != null)
                {
                    capsule.RefreshObstacles();
                    bool hasTransitArrival = DLWTransitArrivalMemory.TryConsume(
                        DynastyDistrictCatalog.MilitaryDistrictScene, out string source, out _);
                    if (hasTransitArrival && source == DynastyDistrictCatalog.MilitaryInfirmaryScene)
                    {
                        capsule.SetInitialSpawnPosition(DLWMilitaryComplexConfig.InfirmaryPosition + new Vector2(0f, -470f));
                        DLWTransitArrivalMemory.Clear();
                    }
                    else if (!hasTransitArrival)
                    {
                        capsule.SetInitialSpawnPosition(new Vector2(0f, -520f));
                    }
                }
            }
            if (capsule == null || commandWindow == null || commandWindow.activeSelf)
                return;

            Vector2 position = ((RectTransform)capsule.transform).anchoredPosition;
            float commandDistance = Vector2.Distance(position, commandRoot.anchoredPosition);
            float infirmaryDistance = Vector2.Distance(position, infirmaryRoot.anchoredPosition);
            if (commandDistance <= 520f)
            {
                proximityTarget = commandRoot;
                ShowProximity("ЦЕНТРАЛЬНЫЙ КОМАНДНЫЙ БАСТИОН", "Тактическое управление, формирование патрулей и снабжение боевых звеньев.", "ИНФО", OpenCommandWindow, Gold);
            }
            else if (infirmaryDistance <= 460f)
            {
                proximityTarget = infirmaryRoot;
                ShowProximity("ВОЕННЫЙ ЛАЗАРЕТ · ОБЪЕКТ 25", "Лечение раненых, стабилизация и ремонт техномагических имплантов.", "ВОЙТИ В ЛАЗАРЕТ", EnterInfirmary, new Color(0.55f, 0.95f, 0.8f, 1f));
            }
            else if (proximityPanel.activeSelf)
            {
                proximityTarget = null;
                proximityPanel.SetActive(false);
            }
        }

        private void ShowProximity(string title, string body, string actionLabel, UnityEngine.Events.UnityAction action, Color color)
        {
            proximityTitle.text = title;
            proximityTitle.color = color;
            proximityBody.text = body;
            proximityAction.GetComponentInChildren<TMP_Text>().text = actionLabel;
            proximityAction.onClick.RemoveAllListeners();
            proximityAction.onClick.AddListener(action);
            if (!proximityPanel.activeSelf)
                proximityPanel.SetActive(true);
        }

        private void OpenCommandWindow()
        {
            DLWMilitaryAccessDecision access = DLWMilitaryAccess.Evaluate();
            if (!access.IsAllowed)
            {
                proximityTitle.text = access.Status;
                proximityTitle.color = new Color(1f, 0.45f, 0.3f, 1f);
                proximityBody.text = access.Message;
                return;
            }
            capsule?.HoldPosition();
            if (capsule != null)
                capsule.enabled = false;
            proximityPanel.SetActive(false);
            commandWindow.SetActive(true);
            SelectTab(activeTab);
        }

        private void CloseCommandWindow()
        {
            commandWindow.SetActive(false);
            if (capsule != null)
                capsule.enabled = true;
        }

        private void SelectTab(string tab)
        {
            activeTab = tab;
            commandStatus.text = string.Empty;
            supplyButton.gameObject.SetActive(tab == "СНАБЖЕНИЕ");
            if (tab == "ПАТРУЛИ")
            {
                commandContent.text = DLWMilitaryPatrolCatalog.BuildStatusText();
            }
            else if (tab == "СНАБЖЕНИЕ")
            {
                DLWCraftsmenProductionService production = DLWCraftsmenProductionService.Ensure();
                string state = taskAuthority.IsPatrolSupplyCompleted ? "ВЫПОЛНЕНО" : "ДОСТУПНО";
                commandContent.text = "<b>СНАБЖЕНИЕ ПАТРУЛЬНОГО ЗВЕНА</b>\n\n" +
                    "Требуется: 1 × Ремонтный комплект\n" +
                    "В наличии: " + production.RepairKitCount + "\n" +
                    "Награда: +2 славы, +3 военной репутации\n" +
                    "Состояние: " + state + "\n\n" +
                    "Ремонтные комплекты производятся на Ремесленных верфях №11. Контракт совместим с будущим серверным подтверждением списания и награды.";
                supplyButton.interactable = !taskAuthority.IsPatrolSupplyCompleted && production.RepairKitCount > 0;
            }
            else
            {
                commandContent.text = "Раздел «" + tab + "» подключён к структуре командного бастиона. Полная функция будет активирована после появления серверного военного контура.";
            }
        }

        private void CompleteSupplyTask()
        {
            bool completed = taskAuthority.TryCompletePatrolSupply(out string result);
            commandStatus.text = result;
            commandStatus.color = completed ? new Color(0.5f, 1f, 0.68f, 1f) : new Color(1f, 0.55f, 0.34f, 1f);
            SelectTab("СНАБЖЕНИЕ");
            commandStatus.text = result;
        }

        private void EnterInfirmary()
        {
            DLWMilitaryAccessDecision access = DLWMilitaryAccess.Evaluate();
            if (!access.IsAllowed)
                return;
            if (!Application.CanStreamedLevelBeLoaded(DynastyDistrictCatalog.MilitaryInfirmaryScene))
            {
                Debug.LogError("[DynastyLegacy] Military infirmary scene is missing from Build Settings.");
                return;
            }
            DLWTransitArrivalMemory.LoadScene(DynastyDistrictCatalog.MilitaryInfirmaryScene);
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            DLWPhoneHudStyle.LegacyPanel(panel); return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            DLWPhoneHudStyle.LegacyImage(image); return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TMP_Text text = textObject.GetComponent<TMP_Text>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color color, Color accent, UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, color, accent);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            text.color = new Color(0.94f, 0.96f, 1f, 1f);
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void SetAnchored(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect)
        {
            SetAnchors(rect, Vector2.zero, Vector2.one);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWMilitaryInfirmaryController : MonoBehaviour
    {
        private RectTransform worldRoot;
        private RectTransform uiRoot;
        private TMP_Text status;
        private bool treated;

        internal static DLWMilitaryInfirmaryController Create(RectTransform worldObjectsRoot, RectTransform safeAreaRoot, RectTransform header)
        {
            DLWMilitaryInfirmaryController controller = worldObjectsRoot.gameObject.AddComponent<DLWMilitaryInfirmaryController>();
            controller.worldRoot = worldObjectsRoot;
            controller.uiRoot = safeAreaRoot;
            controller.Build(header);
            return controller;
        }

        private void Build(RectTransform header)
        {
            TMP_Text location = MakeText(header, "InfirmaryTitle", "ВОЕННЫЙ ЛАЗАРЕТ · ОБЪЕКТ 25", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(location.rectTransform, new Vector2(0.27f, 0.14f), new Vector2(0.68f, 0.86f));
            location.color = new Color(0.55f, 0.95f, 0.8f, 1f);

            RectTransform station = new GameObject("InfirmaryInteriorStation", typeof(RectTransform)).GetComponent<RectTransform>();
            station.SetParent(worldRoot, false);
            SetAnchored(station, new Vector2(2100f, 1200f), Vector2.zero);
            Image spine = MakePanel(station, "MedicalSpine", new Color(0.035f, 0.1f, 0.11f, 1f), new Color(0.45f, 0.94f, 0.75f, 1f));
            SetAnchored(spine.rectTransform, new Vector2(1540f, 240f), Vector2.zero);
            for (int side = -1; side <= 1; side += 2)
            {
                Image ward = MakePanel(station, side < 0 ? "TraumaWard" : "ImplantWard", new Color(0.055f, 0.16f, 0.17f, 1f), new Color(0.38f, 0.8f, 0.7f, 1f));
                SetAnchored(ward.rectTransform, new Vector2(540f, 720f), new Vector2(side * 610f, 0f));
                TMP_Text label = MakeText(ward.rectTransform, "Label", side < 0 ? "СТАБИЛИЗАЦИЯ РАНЕНИЙ" : "ТЕХНОМАГИЧЕСКИЕ ИМПЛАНТЫ", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
                SetAnchors(label.rectTransform, new Vector2(0.08f, 0.1f), new Vector2(0.92f, 0.9f));
                label.color = new Color(0.66f, 1f, 0.86f, 1f);
            }
            TMP_Text cross = MakeText(station, "MedicalCross", "+", 184f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchored(cross.rectTransform, new Vector2(250f, 250f), Vector2.zero);
            cross.color = new Color(0.68f, 1f, 0.88f, 1f);
            station.gameObject.AddComponent<DLWOrbitalObstacle>().Configure(Vector2.zero, new Vector2(920f, 500f));

            Image contract = MakePanel(uiRoot, "TreatmentContract", new Color(0.012f, 0.04f, 0.045f, 0.985f), new Color(0.48f, 0.94f, 0.76f, 1f));
            SetAnchors(contract.rectTransform, new Vector2(0.18f, 0.13f), new Vector2(0.82f, 0.46f));
            TMP_Text title = MakeText(contract.rectTransform, "Title", "КОНТРАКТ ЛЕЧЕНИЯ · ПЕРВИЧНАЯ СТАБИЛИЗАЦИЯ", 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(title.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.91f));
            title.color = new Color(0.62f, 1f, 0.84f, 1f);
            TMP_Text body = MakeText(contract.rectTransform, "Body", "Диагностика ранения · стабилизация тяжёлого состояния · проверка техномагических имплантов · подготовка к восстановлению. Существующая система здоровья остаётся источником состояния; этот экран является точкой будущего серверного подтверждения.", 16f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(body.rectTransform, new Vector2(0.07f, 0.36f), new Vector2(0.93f, 0.69f));
            body.color = new Color(0.82f, 0.91f, 0.9f, 1f);
            status = MakeText(contract.rectTransform, "Status", "МЕДИЦИНСКИЙ ПОСТ ГОТОВ", 14f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(status.rectTransform, new Vector2(0.08f, 0.2f), new Vector2(0.92f, 0.34f));
            status.color = new Color(0.55f, 0.95f, 0.8f, 1f);
            Button treat = MakeButton(contract.rectTransform, "Stabilize", "ПРОЙТИ СТАБИЛИЗАЦИЮ", Stabilize);
            SetAnchors(treat.image.rectTransform, new Vector2(0.3f, 0.055f), new Vector2(0.7f, 0.18f));
        }

        private void Stabilize()
        {
            if (treated)
            {
                status.text = "СТАБИЛИЗАЦИЯ УЖЕ ПРОВЕДЕНА";
                return;
            }
            PlayerProfile profile = ProfileRuntimeBootstrap.TryGetProfile();
            DLWMilitaryTreatmentRequest request = new DLWMilitaryTreatmentRequest
            {
                PatientProfileId = profile != null && !string.IsNullOrWhiteSpace(profile.Id) ? profile.Id : "device",
                TreatmentKind = "stabilization",
                SourceLocationId = DLWMilitaryComplexConfig.InfirmaryObjectId
            };
            treated = DLWMilitaryTreatmentService.Authority.TryStabilize(request, out string result);
            status.text = result;
            status.color = treated ? new Color(0.55f, 1f, 0.72f, 1f) : new Color(1f, 0.52f, 0.34f, 1f);
        }

        private static Image MakePanel(Transform parent, string name, Color color, Color outline)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            Outline border = value.AddComponent<Outline>();
            border.effectColor = outline;
            border.effectDistance = new Vector2(1.5f, -1.5f);
            DLWPhoneHudStyle.LegacyPanel(image); return image;
        }

        private static TMP_Text MakeText(Transform parent, string name, string textValue, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            value.transform.SetParent(parent, false);
            TMP_Text text = value.GetComponent<TMP_Text>();
            text.text = textValue;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            DLWPhoneHudStyle.LegacyText(text); return text;
        }

        private static Button MakeButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction action)
        {
            Image image = MakePanel(parent, name, new Color(0.035f, 0.12f, 0.105f, 1f), new Color(0.52f, 0.96f, 0.78f, 1f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = MakeText(image.rectTransform, "Label", label, 15f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(text.rectTransform, Vector2.zero, Vector2.one);
            text.color = Color.white;
            DLWPhoneHudStyle.LegacyButton(button); return button;
        }

        private static void SetAnchored(RectTransform rect, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    internal sealed class DLWLocalSignalPulse : MonoBehaviour
    {
        private Graphic graphic;
        private float minimum;
        private float maximum;
        private float speed;
        private float phase;

        internal void Configure(float minAlpha, float maxAlpha, float pulseSpeed)
        {
            minimum = minAlpha;
            maximum = maxAlpha;
            speed = pulseSpeed;
            phase = transform.GetSiblingIndex() * 0.71f;
        }

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
        }

        private void Update()
        {
            if (graphic == null)
                return;
            Color color = graphic.color;
            color.a = Mathf.Lerp(minimum, maximum, 0.5f + Mathf.Sin(Time.unscaledTime * speed + phase) * 0.5f);
            graphic.color = color;
        }
    }

    internal sealed class DLWHangarLaunchSignal : MonoBehaviour
    {
        private Graphic graphic;
        private float phase;

        internal void Configure(float offset)
        {
            phase = offset;
        }

        private void Awake()
        {
            graphic = GetComponent<Graphic>();
        }

        private void Update()
        {
            if (graphic == null)
                return;
            float cycle = Mathf.Repeat((float)DLWImperialWorldClock.UtcNowSeconds + phase, 160f);
            bool launchWindow = cycle < 18f || cycle > 136f;
            Color color = graphic.color;
            color.a = launchWindow ? 0.25f + Mathf.PingPong(Time.unscaledTime * 2.4f, 0.62f) : 0.08f;
            graphic.color = color;
        }
    }
}
