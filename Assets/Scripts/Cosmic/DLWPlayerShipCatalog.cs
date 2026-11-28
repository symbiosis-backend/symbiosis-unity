using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal enum DLWPlayerShipModuleMount
    {
        InternalNose,
        ExternalSides
    }

    [Serializable]
    internal sealed class DLWPlayerShipDefinition
    {
        internal string Id { get; }
        internal string DisplayName => displayNameKey == null ? displayName : GameLocalization.Text(displayNameKey);
        private readonly string displayName;
        private readonly string displayNameKey;
        internal string ClassLabel { get; }
        internal string Description { get; }
        internal string SpriteResourcePath { get; }
        internal long PriceSolars { get; }
        internal int CargoSlots { get; }
        internal int CargoUnitsPerSlot { get; }
        internal int MaximumCargoWeight { get; }
        internal float MaximumHealth { get; }
        internal float MaximumSpeed { get; }
        internal int ModuleSlots { get; }
        internal DLWPlayerShipModuleMount ModuleMount { get; }
        internal bool ModuleVisibleExternally { get; }
        internal Vector2 WorldSize { get; }
        internal Vector2 CollisionHalfSize { get; }

        internal DLWPlayerShipDefinition(string id, string displayName, string classLabel, string description,
            string spriteResourcePath, long priceSolars, int cargoSlots, int cargoUnitsPerSlot,
            int maximumCargoWeight, float maximumHealth, float maximumSpeed,
            int moduleSlots, DLWPlayerShipModuleMount moduleMount,
            bool moduleVisibleExternally, Vector2 worldSize, Vector2 collisionHalfSize, string displayNameKey = null)
        {
            Id = id;
            this.displayName = displayName;
            this.displayNameKey = displayNameKey;
            ClassLabel = classLabel;
            Description = description;
            SpriteResourcePath = spriteResourcePath;
            PriceSolars = Math.Max(0L, priceSolars);
            CargoSlots = Mathf.Max(0, cargoSlots);
            CargoUnitsPerSlot = Mathf.Max(1, cargoUnitsPerSlot);
            MaximumCargoWeight = Mathf.Max(0, maximumCargoWeight);
            MaximumHealth = Mathf.Max(1f, maximumHealth);
            MaximumSpeed = Mathf.Max(1f, maximumSpeed);
            ModuleSlots = Mathf.Max(0, moduleSlots);
            ModuleMount = moduleMount;
            ModuleVisibleExternally = moduleVisibleExternally;
            WorldSize = worldSize;
            CollisionHalfSize = collisionHalfSize;
        }
    }

    internal static class DLWPlayerShipCatalog
    {
        internal const string CivilianCargoTransitId = "civilian-cargo-transit-01";
        internal const string CombatCorvetteSentinelId = "combat-corvette-sentinel-01";

        internal const string HiveScrapCollectorId = "slums-hive-scrap-collector-01";
        internal const string PersonalSmallShipId = "slums-personal-small-ship-01";
        internal const string PersonalMediumShipId = "slums-personal-medium-ship-01";

        private static readonly DLWPlayerShipDefinition PersonalSmallShip = new DLWPlayerShipDefinition(
            PersonalSmallShipId, "Резак", "Малый рабочий корабль", "",
            "DynastyLegacy/dlw_slums_personal_small_ship_v1", 0L, 4, 25, 240, 320f, 520f, 0,
            DLWPlayerShipModuleMount.InternalNose, false, new Vector2(143f, 114f), new Vector2(62f, 43f),
            "dlw.hangar.ship.small");

        private static readonly DLWPlayerShipDefinition PersonalMediumShip = new DLWPlayerShipDefinition(
            PersonalMediumShipId, "Пресс", "Средний грузовой корабль", "",
            "DynastyLegacy/dlw_slums_personal_medium_ship_v1", 0L, 8, 25, 600, 460f, 580f, 1,
            DLWPlayerShipModuleMount.InternalNose, false, new Vector2(184f, 208f), new Vector2(72f, 88f),
            "dlw.hangar.ship.medium");

        private static readonly DLWPlayerShipDefinition HiveScrapCollector = new DLWPlayerShipDefinition(
            HiveScrapCollectorId, "Скарабей", "Сборщик металлолома",
            "Рабочее судно из списанных панелей ульев, с двумя захватами и закрытым грузовым отсеком.",
            "DynastyLegacy/dlw_slums_hive_scrap_collector_v1", 0L, 4, 25,
            200, 280f, 460f, 0, DLWPlayerShipModuleMount.InternalNose, false,
            new Vector2(132f, 158f), new Vector2(52f, 65f),
            "dlw.slums.workshop.ship");

        private static readonly DLWPlayerShipDefinition[] Ships =
        {
            new DLWPlayerShipDefinition(
                CivilianCargoTransitId,
                "ГК-8 «ТРАНЗИТ»",
                "ГРАЖДАНСКИЙ ГРУЗОВОЙ КОРАБЛЬ",
                "Базовый бронированный грузовик для регулярных гражданских перевозок.",
                "DynastyLegacy/dlw_player_civilian_cargo_transit_v1",
                0L,
                8,
                25,
                600,
                400f,
                620f,
                1,
                DLWPlayerShipModuleMount.InternalNose,
                false,
                new Vector2(144f, 216f),
                new Vector2(58f, 84f)),
            new DLWPlayerShipDefinition(
                CombatCorvetteSentinelId,
                "БК-2 «ДОЗОР»",
                "ЛЁГКИЙ БОЕВОЙ КОРВЕТ",
                "Первое гражданское боевое судно: быстрый бронированный корвет с двумя боковыми модульными узлами.",
                "DynastyLegacy/dlw_player_combat_corvette_v1",
                0L,
                2,
                25,
                100,
                700f,
                760f,
                2,
                DLWPlayerShipModuleMount.ExternalSides,
                true,
                new Vector2(154f, 231f),
                new Vector2(62f, 91f))
        };

        internal static IReadOnlyList<DLWPlayerShipDefinition> All => Ships;

        internal static DLWPlayerShipDefinition Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;
            if (string.Equals(id, HiveScrapCollectorId, StringComparison.OrdinalIgnoreCase))
                return HiveScrapCollector;
            if (string.Equals(id, PersonalSmallShipId, StringComparison.OrdinalIgnoreCase))
                return PersonalSmallShip;
            if (string.Equals(id, PersonalMediumShipId, StringComparison.OrdinalIgnoreCase))
                return PersonalMediumShip;
            for (int i = 0; i < Ships.Length; i++)
            {
                if (string.Equals(Ships[i].Id, id, StringComparison.OrdinalIgnoreCase))
                    return Ships[i];
            }
            return null;
        }
    }
}
