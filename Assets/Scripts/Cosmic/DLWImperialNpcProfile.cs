using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>Read-only, reproducible identity for a native Imperial fleet pilot.</summary>
    internal sealed class DLWImperialNpcProfile
    {
        internal string FullName { get; private set; }
        internal PlayerGender Gender { get; private set; }
        internal int Age { get; private set; }
        internal string Role { get; private set; }
        internal string Biography { get; private set; }
        internal string IdentityKey { get; private set; }
        internal string ShipClass { get; private set; }

        private sealed class TransportBinding
        {
            internal int ShipId;
            internal string ShipClass;
        }

        private static readonly Dictionary<string, DLWImperialNpcProfile> Profiles =
            new Dictionary<string, DLWImperialNpcProfile>(StringComparer.Ordinal);
        private static readonly ConditionalWeakTable<DLWWorldInteractionTarget, TransportBinding> Transports =
            new ConditionalWeakTable<DLWWorldInteractionTarget, TransportBinding>();

        // Only authoritative Empire transport builders may opt their non-combat ships in.
        // Keeping the binding on the target prevents a textual ID prefix from granting membership.
        internal static void RegisterTransport(DLWWorldInteractionTarget target, int shipId, string shipClass)
        {
            if (target == null || shipId <= 0) return;
            Transports.Remove(target);
            Transports.Add(target, new TransportBinding { ShipId = shipId, ShipClass = shipClass });
        }

        internal static int TransportShipId(DLWWorldInteractionTarget target)
        {
            return target != null && Transports.TryGetValue(target, out TransportBinding transport)
                ? transport.ShipId : 0;
        }

        internal static bool TryGet(DLWWorldInteractionTarget target, out DLWImperialNpcProfile profile)
        {
            profile = null;
            if (target == null || target.Kind != DLWInteractionTargetKind.Npc ||
                target.PositionRoot == null || !string.IsNullOrEmpty(target.SocialCharacterId) ||
                (target.TargetId ?? string.Empty).StartsWith("contract-patrol-", StringComparison.Ordinal))
                return false;

            if (!TryResolve(target, out string family, out int shipId, out string shipClass,
                    out string role, out string biography)) return false;
            string key = "imperial-pilot-v1/" + family + "/" + shipId;
            if (Profiles.TryGetValue(key, out profile)) return true;

            uint seed = StableHash(key);
            PlayerGender gender = (seed & 1u) == 0 ? PlayerGender.Male : PlayerGender.Female;
            UnityEngine.Random.State previous = UnityEngine.Random.state;
            ImperialGeneratedIdentity identity;
            try
            {
                UnityEngine.Random.InitState(unchecked((int)seed));
                identity = ImperialIdentityGenerator.Generate(gender, 1, 1, 1, 1);
            }
            finally { UnityEngine.Random.state = previous; }

            profile = new DLWImperialNpcProfile
            {
                IdentityKey = key, FullName = identity.FullName, Gender = gender, Age = identity.Age,
                Role = role, ShipClass = shipClass, Biography = biography
            };
            // A bounded presentation cache; eviction never changes the deterministic identity.
            if (Profiles.Count >= 512) Profiles.Clear();
            Profiles.Add(key, profile);
            return true;
        }

        private static bool TryResolve(DLWWorldInteractionTarget target, out string family, out int id,
            out string shipClass, out string role, out string biography)
        {
            family = null; id = 0; shipClass = null; role = null; biography = null;
            RectTransform root = target.PositionRoot;
            if (Transports.TryGetValue(target, out TransportBinding transport))
            {
                if (!DLWOnlineFuelTransportRuntime.TryGet(transport.ShipId, out DLWOnlineFuelTransportSnapshot state) ||
                    state == null || !string.Equals(state.FactionId, "empire", StringComparison.Ordinal))
                    return false;
                family = "logistics"; id = transport.ShipId;
                shipClass = string.IsNullOrWhiteSpace(transport.ShipClass) ? "Грузовой транспорт" : transport.ShipClass;
                role = "Пилот имперского снабжения";
                biography = "Служит в транспортной службе Империи. Ведёт грузовые рейсы между производственными комплексами и резервами, отвечает за безопасную доставку и стыковку.";
                return true;
            }

            DLWImperialPatrolShipEntity patrol = root.GetComponent<DLWImperialPatrolShipEntity>();
            DLWArgusDefenseShipEntity argus = root.GetComponent<DLWArgusDefenseShipEntity>();
            if (patrol != null || argus != null)
            {
                family = "patrol"; id = patrol != null ? patrol.ShipId : argus.CombatEntityId - 24000;
                shipClass = argus != null ? "ИПК-1 «СТРАЖ»" :
                    !string.IsNullOrWhiteSpace(target.ModelName) ? target.ModelName : "Имперский патрульный корабль";
                role = "Пилот имперского патруля";
                biography = "Служит в имперском патруле. Контролирует подступы к охраняемым объектам, поддерживает связь со звеном и обеспечивает безопасность транспортных маршрутов.";
                return true;
            }

            DLWResourceLogisticsShipEntity resource = root.GetComponent<DLWResourceLogisticsShipEntity>();
            DLWIceWaterCarrierEntity water = root.GetComponent<DLWIceWaterCarrierEntity>();
            if (resource != null || water != null)
            {
                // Water carrier 3107 uses a different combat adapter in home and transit sectors.
                family = "logistics"; id = resource != null ? resource.CombatEntityId - 38000 : water.CombatEntityId - 33000;
                shipClass = water != null || id == 3107 ? "Водный грузовой транспорт" : "Ресурсный корабль";
                role = "Пилот ресурсной службы";
                biography = "Работает в ресурсной службе Империи. Обслуживает производственные рейсы, следит за сохранностью груза и согласует подход к станциям с диспетчерами.";
                return true;
            }

            DLWAgrarianCargoShipEntity agrarian = root.GetComponent<DLWAgrarianCargoShipEntity>();
            DLWFarmlandsConvoyCombatEntity convoy = root.GetComponent<DLWFarmlandsConvoyCombatEntity>();
            if (agrarian != null || convoy != null)
            {
                family = agrarian != null ? "agrarian" : "agrarian-convoy";
                id = agrarian != null ? agrarian.CombatEntityId : convoy.CombatEntityId;
                shipClass = "Производственный транспорт"; role = "Пилот производственной службы";
                biography = "Служит в производственной логистике Империи. Доставляет сырьё и готовую продукцию, поддерживает связь с приёмными доками и соблюдает порядок движения грузовых судов.";
                return true;
            }

            DLWStorageTrafficEntity storage = root.GetComponent<DLWStorageTrafficEntity>();
            DLWStorageStationaryGuardEntity guard = root.GetComponent<DLWStorageStationaryGuardEntity>();
            if (storage != null || guard != null)
            {
                // This explicit runtime name is assigned from DLWStorageNpcKind.AutomaticLoader.
                if (root.name.StartsWith("AutomaticLoader_", StringComparison.Ordinal)) return false;
                family = "storage"; id = storage != null ? storage.CombatEntityId : guard.CombatEntityId;
                shipClass = guard != null ? "Корабль складской охраны" : "Складской служебный корабль";
                role = guard != null ? "Пилот складской охраны" : "Пилот складской логистики";
                biography = "Приписан к Имперскому хранилищу. Обеспечивает работу защищённых грузовых коридоров, взаимодействует с досмотровой службой и диспетчерами складских доков.";
                return true;
            }

            DLWCraftsmenTrafficEntity craftsmen = root.GetComponent<DLWCraftsmenTrafficEntity>();
            if (craftsmen != null)
            {
                if (root.name.IndexOf("RepairDrone", StringComparison.Ordinal) >= 0) return false;
                family = "craftsmen"; id = craftsmen.CombatEntityId;
                shipClass = "Промышленный корабль"; role = "Пилот промышленной службы";
                biography = "Работает на маршрутах Ремесленных верфей. Поддерживает связь с Аурионом, перевозит производственные грузы и выполняет манёвры в тесных доковых коридорах.";
                return true;
            }
            // Merchant league, Shadows, Corrosion, character contracts and future unknown
            // factions intentionally keep their existing identity and presentation.
            return false;
        }

        private static uint StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < value.Length; i++) hash = (hash ^ value[i]) * 16777619;
                return hash;
            }
        }
    }
}
