using System;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal enum DLWTransitObjectStatus
    {
        Citizen,
        Invited,
        TemporaryVisitor,
        TradeShip,
        Caravan,
        Military,
        Wanted,
        Hostile,
        Unknown
    }

    internal enum DLWImperialAlertState
    {
        Normal,
        Heightened,
        Lockdown
    }

    internal enum DLWImperialCheckpoint
    {
        None,
        MainGate,
        NorthGate,
        LeftGuard,
        RightGuard,
        SlumsCorridor
    }

    internal readonly struct DLWTransitAccessProfile
    {
        internal readonly bool IsCitizen;
        internal readonly bool HasImperialInvitation;
        internal readonly int Reputation;
        internal readonly bool IsWanted;
        internal readonly bool IsPatrolMember;
        internal readonly bool HasTradePermit;
        internal readonly bool HasStoryClearance;
        internal readonly bool IsImperialAffiliated;
        internal readonly bool HasTemporaryPermit;
        internal readonly bool IsResident;
        internal readonly DLWTransitObjectStatus ObjectStatus;
        internal readonly DLWImperialAlertState AlertState;

        internal DLWTransitAccessProfile(bool isCitizen, bool hasImperialInvitation, int reputation,
            bool isWanted, bool isPatrolMember, bool hasTradePermit, bool hasStoryClearance,
            bool isImperialAffiliated, bool hasTemporaryPermit, bool isResident, DLWTransitObjectStatus objectStatus,
            DLWImperialAlertState alertState)
        {
            IsCitizen = isCitizen;
            HasImperialInvitation = hasImperialInvitation;
            Reputation = reputation;
            IsWanted = isWanted;
            IsPatrolMember = isPatrolMember;
            HasTradePermit = hasTradePermit;
            HasStoryClearance = hasStoryClearance;
            IsImperialAffiliated = isImperialAffiliated;
            HasTemporaryPermit = hasTemporaryPermit;
            IsResident = isResident;
            ObjectStatus = objectStatus;
            AlertState = alertState;
        }
    }

    internal readonly struct DLWTransitAccessRequest
    {
        internal readonly string SourceScene;
        internal readonly string SourceEntryNode;
        internal readonly string DestinationScene;
        internal readonly string DestinationEntryNode;
        internal readonly DLWImperialCheckpoint Checkpoint;
        internal readonly bool EntersInnerEmpire;
        internal readonly bool EntersRestrictedBelt;

        internal DLWTransitAccessRequest(string sourceScene, string sourceEntryNode, string destinationScene,
            string destinationEntryNode, DLWImperialCheckpoint checkpoint, bool entersInnerEmpire,
            bool entersRestrictedBelt)
        {
            SourceScene = sourceScene;
            SourceEntryNode = sourceEntryNode;
            DestinationScene = destinationScene;
            DestinationEntryNode = destinationEntryNode;
            Checkpoint = checkpoint;
            EntersInnerEmpire = entersInnerEmpire;
            EntersRestrictedBelt = entersRestrictedBelt;
        }
    }

    internal readonly struct DLWTransitAccessDecision
    {
        internal readonly bool IsAllowed;
        internal readonly string Status;
        internal readonly string Message;

        internal DLWTransitAccessDecision(bool isAllowed, string status, string message)
        {
            IsAllowed = isAllowed;
            Status = status;
            Message = message;
        }
    }

    internal interface IDLWTransitAccessAuthority
    {
        DLWTransitAccessDecision Evaluate(in DLWTransitAccessRequest request, in DLWTransitAccessProfile profile);
    }

    /// <summary>
    /// Локальный тестовый источник профиля. Серверная реализация должна подменить Provider,
    /// а клиентский UI продолжит работать только с результатом Evaluate.
    /// </summary>
    internal static class DLWTransitAccessProfileProvider
    {
        internal const string CitizenKey = "DynastyLegacy.Access.IsCitizen";
        internal const string InvitationKey = "DynastyLegacy.Access.HasInvitation";
        internal const string ReputationKey = "DynastyLegacy.Access.Reputation";
        internal const string WantedKey = "DynastyLegacy.Access.IsWanted";
        internal const string PatrolKey = "DynastyLegacy.Access.IsPatrol";
        internal const string TradePermitKey = "DynastyLegacy.Access.HasTradePermit";
        internal const string StoryClearanceKey = "DynastyLegacy.Access.HasStoryClearance";
        internal const string ImperialAffiliationKey = "DynastyLegacy.Access.IsImperialAffiliated";
        internal const string TemporaryPermitKey = "DynastyLegacy.Access.HasTemporaryPermit";
        internal const string ResidentKey = "DynastyLegacy.Access.IsImperialResident";
        internal const string ObjectStatusKey = "DynastyLegacy.Access.ObjectStatus";
        internal const string AlertStateKey = "DynastyLegacy.Access.GlobalAlert";

        internal static DLWTransitAccessProfile GetLocalTestProfile()
        {
            return new DLWTransitAccessProfile(
                PlayerPrefs.GetInt(CitizenKey, 0) != 0,
                PlayerPrefs.GetInt(InvitationKey, 0) != 0,
                PlayerPrefs.GetInt(ReputationKey, 50),
                PlayerPrefs.GetInt(WantedKey, 0) != 0,
                PlayerPrefs.GetInt(PatrolKey, 0) != 0,
                PlayerPrefs.GetInt(TradePermitKey, 1) != 0,
                PlayerPrefs.GetInt(StoryClearanceKey, 0) != 0,
                PlayerPrefs.GetInt(ImperialAffiliationKey, 0) != 0,
                PlayerPrefs.GetInt(TemporaryPermitKey, 0) != 0,
                PlayerPrefs.GetInt(ResidentKey, 0) != 0,
                (DLWTransitObjectStatus)Mathf.Clamp(PlayerPrefs.GetInt(ObjectStatusKey,
                    (int)DLWTransitObjectStatus.Unknown), 0, (int)DLWTransitObjectStatus.Unknown),
                (DLWImperialAlertState)Mathf.Clamp(PlayerPrefs.GetInt(AlertStateKey,
                    (int)DLWImperialAlertState.Normal), 0, (int)DLWImperialAlertState.Lockdown));
        }
    }

    internal sealed class DLWLocalTransitAccessAuthority : IDLWTransitAccessAuthority
    {
        private const int MinimumReputation = -20;

        public DLWTransitAccessDecision Evaluate(in DLWTransitAccessRequest request, in DLWTransitAccessProfile profile)
        {
            if (profile.IsResident && request.EntersRestrictedBelt)
                return Denied("ДОСТУП ЗАПРЕЩЁН · ОРАНЖЕВЫЙ ПОЯС",
                    "Статус резидента действует только в публичных секторах. Нужен более высокий имперский статус.");

            if (!request.EntersInnerEmpire)
                return Allowed("ВЫХОД РАЗРЕШЁН", "Маршрут ведёт к внешнему поясу. Кольцо готово к переходу.");

            if (profile.ObjectStatus == DLWTransitObjectStatus.Hostile)
                return Denied("ДОСТУП ЗАПРЕЩЁН · ВРАЖДЕБНЫЙ ОБЪЕКТ", "Коридор заблокирован. Охрана перешла в режим предупреждения.");

            if (profile.IsWanted || profile.ObjectStatus == DLWTransitObjectStatus.Wanted)
                return Denied("ДОСТУП ЗАПРЕЩЁН · РОЗЫСК", "Охрана требует остановиться для проверки. Автоматический огонь не открыт.");

            if (profile.AlertState == DLWImperialAlertState.Lockdown &&
                !profile.IsPatrolMember && !profile.HasStoryClearance &&
                profile.ObjectStatus != DLWTransitObjectStatus.Military)
                return Denied("ДОСТУП ЗАПРЕЩЁН · БЛОКИРОВКА", "Во время глобальной тревоги гражданские коридоры временно закрыты.");

            if (profile.Reputation < MinimumReputation && !profile.IsPatrolMember && !profile.HasStoryClearance)
                return Denied("ДОСТУП ЗАПРЕЩЁН · РЕПУТАЦИЯ", "Имперская служба допуска не подтверждает благонадёжность корабля.");

            bool hasGeneralClearance = profile.IsResident || profile.IsCitizen || profile.HasImperialInvitation ||
                profile.HasTemporaryPermit || profile.IsPatrolMember || profile.HasStoryClearance;
            bool tradeCheckpoint = request.Checkpoint == DLWImperialCheckpoint.RightGuard ||
                request.Checkpoint == DLWImperialCheckpoint.SlumsCorridor;
            if (tradeCheckpoint || profile.ObjectStatus == DLWTransitObjectStatus.TradeShip ||
                profile.ObjectStatus == DLWTransitObjectStatus.Caravan)
                hasGeneralClearance |= profile.HasTradePermit;

            switch (profile.ObjectStatus)
            {
                case DLWTransitObjectStatus.Citizen:
                    hasGeneralClearance &= profile.IsCitizen || profile.HasStoryClearance;
                    break;
                case DLWTransitObjectStatus.Invited:
                    hasGeneralClearance &= profile.HasImperialInvitation || profile.HasStoryClearance;
                    break;
                case DLWTransitObjectStatus.TemporaryVisitor:
                    hasGeneralClearance &= profile.HasTemporaryPermit || profile.HasImperialInvitation || profile.HasStoryClearance;
                    break;
                case DLWTransitObjectStatus.TradeShip:
                case DLWTransitObjectStatus.Caravan:
                    hasGeneralClearance &= profile.HasTradePermit || profile.HasStoryClearance;
                    break;
                case DLWTransitObjectStatus.Military:
                    hasGeneralClearance &= profile.IsPatrolMember || profile.IsImperialAffiliated || profile.HasStoryClearance;
                    break;
                case DLWTransitObjectStatus.Unknown:
                    hasGeneralClearance &= profile.HasImperialInvitation || profile.HasStoryClearance;
                    break;
            }

            if (!hasGeneralClearance)
            {
                string requirement = tradeCheckpoint
                    ? "Нужны гражданство, приглашение, торговое разрешение или сюжетный допуск."
                    : "Нужны гражданство, приглашение, принадлежность к патрулю или сюжетный допуск.";
                return Denied("ДОСТУП ЗАПРЕЩЁН · НЕТ РАЗРЕШЕНИЯ", requirement);
            }

            return Allowed("ДОСТУП ПОДТВЕРЖДЁН", "Проверка завершена. Пространственное кольцо может быть активировано.");
        }

        private static DLWTransitAccessDecision Allowed(string status, string message) =>
            new DLWTransitAccessDecision(true, status, message);

        private static DLWTransitAccessDecision Denied(string status, string message) =>
            new DLWTransitAccessDecision(false, status, message);
    }

    internal static class DLWImperialTransitAccess
    {
        private static IDLWTransitAccessAuthority authority = new DLWLocalTransitAccessAuthority();

        internal static event Action<DLWImperialCheckpoint, DLWTransitAccessDecision> AccessDenied;

        internal static IDLWTransitAccessAuthority Authority
        {
            get => authority;
            set => authority = value ?? new DLWLocalTransitAccessAuthority();
        }

        internal static DLWTransitAccessDecision Evaluate(string sourceScene, string sourceEntryNode,
            string destinationScene, string destinationEntryNode)
        {
            if (sourceScene == DynastyDistrictCatalog.SlumsScene && destinationScene != sourceScene &&
                DLWPlayerShipHangarService.ActiveShipDefinition?.Id == DLWPlayerShipCatalog.HiveScrapCollectorId)
                return new DLWTransitAccessDecision(false, GameLocalization.Text("dlw.slums.asya_range.title"),
                    GameLocalization.Text("dlw.slums.asya_range.sector_locked"));
            bool courierApproach = sourceScene == DynastyDistrictCatalog.SlumsScene &&
                destinationScene == DynastyDistrictCatalog.GateScene && DLWSpyContracts.HasCourierGateAccess;
            if (sourceScene == "DLW_ShadowsQuarter" && destinationScene != sourceScene &&
                DLWMissingChildQuest.NewHomeStage < 9 && !courierApproach)
                return new DLWTransitAccessDecision(false, GameLocalization.Text("dlw.slums.transit.locked"),
                    GameLocalization.Text("dlw.slums.transit.module_required"));
            if (DLWSpyContracts.BlocksTravel(sourceScene, destinationScene))
                return new DLWTransitAccessDecision(false, "КОРИДОР ЗАКРЫТ",
                    "Завершите текущую операцию Гильдии шпионов.");
            if (!DLWMissingChildQuest.AllowsTravel(sourceScene, destinationScene))
                return new DLWTransitAccessDecision(false, "СОПРОВОЖДЕНИЕ ЛИНЫ",
                    "Сначала сопроводите Лину в Дом будущего.");
            DLWImperialCheckpoint checkpoint = ResolveCheckpoint(sourceScene, sourceEntryNode, destinationScene, destinationEntryNode);
            bool entersInnerEmpire = IsEnteringInnerEmpire(sourceScene, sourceEntryNode, destinationScene, destinationEntryNode);
            DLWTransitAccessRequest request = new DLWTransitAccessRequest(sourceScene, sourceEntryNode,
                destinationScene, destinationEntryNode, checkpoint, entersInnerEmpire,
                IsRestrictedBeltDestination(destinationScene, destinationEntryNode));
            DLWTransitAccessProfile profile = DLWTransitAccessProfileProvider.GetLocalTestProfile();
            if (courierApproach || (DLWSpyContracts.HasPermit(destinationScene) &&
                (sourceScene == DynastyDistrictCatalog.GateScene ||
                 sourceScene == DynastyDistrictCatalog.GateGuardScene)))
                return new DLWTransitAccessDecision(true, "КУРЬЕРСКИЙ ДОПУСК",
                    "Пропуск действителен для этого сектора.");
            return Authority.Evaluate(in request, in profile);
        }

        internal static void NotifyDenied(DLWImperialCheckpoint checkpoint, in DLWTransitAccessDecision decision)
        {
            AccessDenied?.Invoke(checkpoint, decision);
            Debug.LogWarning("[DynastyLegacy] Imperial checkpoint warning: " + decision.Status + " — " + decision.Message);
        }

        internal static bool CanUseImperialTeleport()
        {
            DLWTransitAccessProfile profile = DLWTransitAccessProfileProvider.GetLocalTestProfile();
            return profile.IsCitizen || profile.IsPatrolMember || profile.HasStoryClearance;
        }

        internal static string ImperialTeleportRequirement =>
            "ИМПЕРСКИЕ ТЕЛЕПОРТЫ ЗАКРЫТЫ · НУЖЕН СТАТУС ВЫШЕ РЕЗИДЕНТА";

        private static bool IsRestrictedBeltDestination(string sceneName, string entryNode)
        {
            return TryGetBelt(sceneName, entryNode, out DynastyOrbitBelt belt) &&
                (belt == DynastyOrbitBelt.Imperial || belt == DynastyOrbitBelt.Core);
        }

        internal static bool IsControlledPassage(string sceneName)
        {
            return sceneName == DynastyDistrictCatalog.GateScene ||
                sceneName == DynastyDistrictCatalog.SlumsScene ||
                sceneName == "DLW_GateGuard";
        }

        internal static bool IsTopologyTransitionAllowed(string sourceScene, string sourceEntryNode,
            string destinationScene, string destinationEntryNode)
        {
            if (!TryGetBelt(sourceScene, sourceEntryNode, out DynastyOrbitBelt sourceBelt) ||
                !TryGetBelt(destinationScene, destinationEntryNode, out DynastyOrbitBelt destinationBelt))
                return true;

            bool sourceOutside = sourceBelt == DynastyOrbitBelt.Outer;
            bool destinationInside = destinationBelt == DynastyOrbitBelt.Civic ||
                destinationBelt == DynastyOrbitBelt.Imperial || destinationBelt == DynastyOrbitBelt.Core;
            bool destinationOutside = destinationBelt == DynastyOrbitBelt.Outer;
            bool sourceInside = sourceBelt == DynastyOrbitBelt.Civic ||
                sourceBelt == DynastyOrbitBelt.Imperial || sourceBelt == DynastyOrbitBelt.Core;
            if (!(sourceOutside && destinationInside) && !(sourceInside && destinationOutside))
                return true;

            return IsControlledPassage(sourceScene) || IsControlledPassage(destinationScene);
        }

        internal static DLWImperialCheckpoint ResolveCheckpoint(string sourceScene, string sourceEntryNode,
            string destinationScene, string destinationEntryNode)
        {
            if (sourceScene == "DLW_GateGuard" || destinationScene == "DLW_GateGuard")
            {
                string node = sourceScene == "DLW_GateGuard" ? sourceEntryNode : destinationEntryNode;
                return node == DynastyOrbitCatalog.LeftGuardEntryId
                    ? DLWImperialCheckpoint.LeftGuard
                    : DLWImperialCheckpoint.RightGuard;
            }
            if (sourceScene == DynastyDistrictCatalog.GateScene || destinationScene == DynastyDistrictCatalog.GateScene)
            {
                string node = sourceScene == DynastyDistrictCatalog.GateScene ? sourceEntryNode : destinationEntryNode;
                return node == DynastyOrbitCatalog.NorthGateEntryId
                    ? DLWImperialCheckpoint.NorthGate
                    : DLWImperialCheckpoint.MainGate;
            }
            if (sourceScene == DynastyDistrictCatalog.SlumsScene || destinationScene == DynastyDistrictCatalog.SlumsScene)
                return DLWImperialCheckpoint.SlumsCorridor;
            return DLWImperialCheckpoint.None;
        }

        internal static bool IsEnteringInnerEmpire(string sourceScene, string sourceEntryNode,
            string destinationScene, string destinationEntryNode)
        {
            if (!TryGetBelt(sourceScene, sourceEntryNode, out DynastyOrbitBelt sourceBelt) ||
                !TryGetBelt(destinationScene, destinationEntryNode, out DynastyOrbitBelt destinationBelt))
                return false;
            return (sourceBelt == DynastyOrbitBelt.Outer || sourceBelt == DynastyOrbitBelt.Defense) &&
                (destinationBelt == DynastyOrbitBelt.Civic || destinationBelt == DynastyOrbitBelt.Imperial ||
                 destinationBelt == DynastyOrbitBelt.Core);
        }

        internal static bool IsLeavingInnerEmpire(string sourceScene, string sourceEntryNode,
            string destinationScene, string destinationEntryNode)
        {
            if (!TryGetBelt(sourceScene, sourceEntryNode, out DynastyOrbitBelt sourceBelt) ||
                !TryGetBelt(destinationScene, destinationEntryNode, out DynastyOrbitBelt destinationBelt))
                return false;
            bool sourceInside = sourceBelt == DynastyOrbitBelt.Civic || sourceBelt == DynastyOrbitBelt.Imperial ||
                sourceBelt == DynastyOrbitBelt.Core;
            bool destinationOutside = destinationBelt == DynastyOrbitBelt.Defense || destinationBelt == DynastyOrbitBelt.Outer;
            return sourceInside && destinationOutside;
        }

        private static bool TryGetBelt(string sceneName, string entryNode, out DynastyOrbitBelt belt)
        {
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
            {
                DynastyOrbitNodeDefinition node = DynastyOrbitCatalog.Nodes[i];
                if (!string.Equals(node.SceneName, sceneName, StringComparison.Ordinal))
                    continue;
                if (!string.IsNullOrWhiteSpace(entryNode) && !string.Equals(node.LocationId, entryNode, StringComparison.Ordinal))
                    continue;
                belt = node.Belt;
                return true;
            }
            belt = default;
            return false;
        }
    }

    internal enum DLWGatePassageState
    {
        Idle,
        Scanning,
        Allowed,
        Denied,
        Activation,
        Transit
    }

    /// <summary>
    /// Независимая от UI модель первого цикла допуска. Серверная реализация подменяет
    /// IDLWTransitAccessAuthority, не затрагивая отображение или переход между сценами.
    /// </summary>
    internal sealed class DLWGatePassageStateMachine
    {
        private const float ScanSeconds = 1.15f;
        private float stateDeadline;

        internal DLWGatePassageState State { get; private set; } = DLWGatePassageState.Idle;
        internal DLWTransitAccessDecision Decision { get; private set; }

        internal void BeginScan(in DLWTransitAccessDecision decision, float now)
        {
            Decision = decision;
            State = DLWGatePassageState.Scanning;
            stateDeadline = now + ScanSeconds;
        }

        internal void ApplyDecision(in DLWTransitAccessDecision decision)
        {
            Decision = decision;
            State = decision.IsAllowed ? DLWGatePassageState.Allowed : DLWGatePassageState.Denied;
            stateDeadline = 0f;
        }

        internal bool Tick(float now)
        {
            if (State != DLWGatePassageState.Scanning || now < stateDeadline)
                return false;
            State = Decision.IsAllowed ? DLWGatePassageState.Allowed : DLWGatePassageState.Denied;
            return true;
        }

        internal void BeginActivation()
        {
            if (State == DLWGatePassageState.Allowed)
                State = DLWGatePassageState.Activation;
        }

        internal void BeginTransit()
        {
            if (State == DLWGatePassageState.Activation)
                State = DLWGatePassageState.Transit;
        }

        internal void Reset()
        {
            State = DLWGatePassageState.Idle;
            stateDeadline = 0f;
        }
    }

    internal static class DLWGateChronicle
    {
        internal static void RecordTransit(string sourceScene, string sourceEntryNode, string destinationScene,
            string destinationEntryNode)
        {
            if (!DLWImperialTransitAccess.IsControlledPassage(sourceScene) &&
                !DLWImperialTransitAccess.IsControlledPassage(destinationScene))
                return;

            bool entering = DLWImperialTransitAccess.IsEnteringInnerEmpire(sourceScene, sourceEntryNode,
                destinationScene, destinationEntryNode);
            bool leaving = DLWImperialTransitAccess.IsLeavingInnerEmpire(sourceScene, sourceEntryNode,
                destinationScene, destinationEntryNode);
            if (!entering && !leaving)
                return;
            DLWTransitAccessProfile profile = DLWTransitAccessProfileProvider.GetLocalTestProfile();
            DLWImperialCheckpoint checkpoint = DLWImperialTransitAccess.ResolveCheckpoint(sourceScene, sourceEntryNode,
                destinationScene, destinationEntryNode);
            string gateId;
            switch (checkpoint)
            {
                case DLWImperialCheckpoint.NorthGate:
                    gateId = DynastyOrbitCatalog.NorthGateEntryId;
                    break;
                case DLWImperialCheckpoint.LeftGuard:
                    gateId = DynastyOrbitCatalog.LeftGuardEntryId;
                    break;
                case DLWImperialCheckpoint.RightGuard:
                    gateId = DynastyOrbitCatalog.RightGuardEntryId;
                    break;
                default:
                    gateId = DynastyOrbitCatalog.MainGateEntryId;
                    break;
            }
            string eventKey = entering ? "imperial_gate_entry" : "imperial_gate_exit";
            string title = entering ? "ВХОД В СОЛАРИС" : "ВЫХОД ИЗ СОЛАРИСА";
            string body = "Проход через орбитальные ворота №" + gateId +
                (entering ? " успешно подтверждён службой допуска." : " завершён во внешний орбитальный пояс.");
            CosmicPresenceService.Ensure().RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                eventKey + "." + gateId, title, body);

            if (profile.ObjectStatus == DLWTransitObjectStatus.TemporaryVisitor && profile.HasTemporaryPermit)
                CosmicPresenceService.Ensure().RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                    "temporary_gate_permit." + gateId, "ВРЕМЕННОЕ РАЗРЕШЕНИЕ",
                    "При проходе через ворота №" + gateId + " использован временный допуск.");
            else if (profile.ObjectStatus == DLWTransitObjectStatus.Caravan)
                CosmicPresenceService.Ensure().RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                    "caravan_gate_passage." + gateId, "ПРОХОД КАРАВАНА",
                    "Караван прошёл проверку разрешений у ворот №" + gateId + ".");
        }

        internal static void RecordDenied(DLWImperialCheckpoint checkpoint, in DLWTransitAccessDecision decision)
        {
            CosmicPresenceService.Ensure().RecordChronicleEvent(CosmicPresenceService.DynastyLegacyWorld,
                "imperial_gate_denied." + checkpoint, "ОТКАЗ В ДОСТУПЕ", decision.Message);
        }
    }
}
