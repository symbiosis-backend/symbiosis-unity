using UnityEngine;

namespace MahjongGame.Cosmic
{
    // Presentation only: ownership and item instances come from the server inventory.
    internal static class DLWPersonalItemPresentation
    {
        internal const string GeoscannerItemId = "geoscanner_kontur_i";
        internal const string GeoscannerIconPath = "DynastyLegacy/dlw_item_geoscanner_kontur_i_v1";
        internal const string SpyManifestItemId = "spy-sealed-manifest";
        internal const string SpyPassItemId = "spy-sector-12-pass";
        private const string SpyManifestIconPath = "DynastyLegacy/dlw_quest_sealed_manifest_case_v1";
        private const string BlindBeaconLifeSupportItemId = "blind-beacon-life-support-regulator";
        private const string BlindBeaconPowerCoreItemId = "blind-beacon-power-core";
        private const string BlindBeaconDockingControllerItemId = "blind-beacon-docking-controller";

        internal static Sprite ResolveSprite(string itemId, string iconResourcePath)
        {
            if (itemId == "slums-logistics-parcel") return global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/SemLogisticsQuestV03/parcel");
            if (itemId == "orhan-last-light-meal") return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_orhan_signature_meal_container_v1");
            if (itemId == "repair_kit") return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_repair_kit_manual_v09");
            if (itemId == "asya-field-repair-kit") return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_icon_repair_kit_v1");
            if (IsGeoscanner(itemId)) return global::DownloadedResources.Load<Sprite>(GeoscannerIconPath);
            if (itemId == SpyManifestItemId) return global::DownloadedResources.Load<Sprite>(SpyManifestIconPath);
            if (itemId == SpyPassItemId) return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_quest_sector_12_pass_v1");
            if (itemId == "slums-small-ship-blueprint") return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_small_ship_blueprint_v1");
            if (itemId == "slums-medium-ship-blueprint") return global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_slums_medium_ship_blueprint_v1");
            string equipmentPath = itemId switch
            {
                "blind-beacon-magnetic-separator" => "DynastyLegacy/dlw_salvage_magnetic_separator_v1",
                "blind-beacon-dismantling-manipulator" => "DynastyLegacy/dlw_salvage_dismantling_manipulator_v1",
                "blind-beacon-diagnostic-bench" => "DynastyLegacy/dlw_salvage_diagnostic_bench_v1",
                _ => null
            };
            if (equipmentPath != null) return global::DownloadedResources.Load<Sprite>(equipmentPath);
            string hangarPartPath = BlindBeaconHangarPartSpritePath(itemId);
            if (hangarPartPath != null) return global::DownloadedResources.Load<Sprite>(hangarPartPath);
            return string.IsNullOrWhiteSpace(iconResourcePath) ? null : global::DownloadedResources.Load<Sprite>(iconResourcePath);
        }
        internal static string QuestLocalizationKey(string itemId) => itemId switch
        {
            "repair_kit" => "dlw.inventory.repair_kit",
            "orhan-last-light-meal" => "dlw.lastlight.orhan_meal",
            "asya-field-repair-kit" => "dlw.slums.asya_field_repair.kit",
            "family-pump-cartridge" => "dlw.slums.cartridge",
            "slums-logistics-parcel" => "dlw.slums.logistics.parcel",
            "sem-delivery-container" => "dlw.slums.work.container",
            "sem-return-receipt" => "dlw.slums.work.return_receipt",
            "sem-return-crate" => "dlw.slums.work.return_crate",
            "sem-urgent-parcel-asya" => "dlw.slums.work.parcel_asya",
            "sem-urgent-parcel-kerem" => "dlw.slums.work.parcel_kerem",
            SpyManifestItemId => "dlw.spy.manifest",
            SpyPassItemId => "dlw.spy.pass",
            "new-home-oxygen-parts" => "dlw.slums.oxygen_parts",
            "home-guide-ration-coupon" => "dlw.inventory.ration_coupon",
            BlindBeaconLifeSupportItemId => "dlw.slums.beacon.part.life_support",
            BlindBeaconPowerCoreItemId => "dlw.slums.beacon.part.power_core",
            BlindBeaconDockingControllerItemId => "dlw.slums.beacon.part.docking_controller",
            "blind-beacon-magnetic-separator" => "dlw.slums.beacon.salvage.magnetic_separator",
            "blind-beacon-dismantling-manipulator" => "dlw.slums.beacon.salvage.dismantling_manipulator",
            "blind-beacon-diagnostic-bench" => "dlw.slums.beacon.salvage.diagnostic_bench",
            "slums-small-ship-blueprint" => "dlw.hangar.blueprint.small",
            "slums-medium-ship-blueprint" => "dlw.hangar.blueprint.medium",
            _ => null
        };

        internal static string QuestTitle(string itemId, string fallback)
        {
            string key = QuestLocalizationKey(itemId);
            return key != null ? GameLocalization.Text(key + ".title")
                : string.IsNullOrWhiteSpace(fallback) ? GameLocalization.Text("dlw.inventory.quest_item") : fallback;
        }

        internal static bool IsGeoscanner(string itemId) => itemId == GeoscannerItemId;
        internal static bool IsBlindBeaconHangarPart(string itemId) => BlindBeaconHangarPartSpritePath(itemId) != null;
        internal static bool IsSalvageWorkshopEquipment(string itemId) => itemId is
            "blind-beacon-magnetic-separator" or "blind-beacon-dismantling-manipulator" or "blind-beacon-diagnostic-bench";
        internal static string IconKey(string itemId) => IsGeoscanner(itemId) ? "scan" : "package";
        private static string BlindBeaconHangarPartSpritePath(string itemId) => itemId switch
        {
            BlindBeaconLifeSupportItemId => "DynastyLegacy/dlw_hangar_life_support_v1",
            BlindBeaconPowerCoreItemId => "DynastyLegacy/dlw_hangar_power_core_v1",
            BlindBeaconDockingControllerItemId => "DynastyLegacy/dlw_hangar_docking_controller_v1",
            _ => null
        };
        internal static string Description(string itemId) => IsGeoscanner(itemId)
            ? "Геосканер «Контур I» · первое поколение.\n\nОбнаруживает неподвижные объекты и ресурсные сигналы текущего сектора. Позволяет исследовать состав и отметить объект для разработки. Корабли, NPC и движущиеся объекты эта модель не показывает.\n\nДля работы носите сканер в личном инвентаре управляемого персонажа и завершите обучение геологоразведке. Сканер в хранилище соты недоступен. Значок навыка можно перетащить из активных способностей в быстрые слоты."
            : string.Empty;
    }
}
