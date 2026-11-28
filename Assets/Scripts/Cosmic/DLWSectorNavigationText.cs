using System;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Presentation-only titles for the public orbit catalogue. Route, entry and fallback
    /// ownership remain with the caller; this class deliberately has no navigation side effects.
    /// </summary>
    internal static class DLWSectorNavigationText
    {
        internal static string Title(string scene, string entry, string fallback)
        {
            if (string.IsNullOrWhiteSpace(scene))
                return fallback ?? string.Empty;

            // The two shared scenes carry multiple canonical destinations. Do not guess if a
            // caller supplies an unrecognised entry: its authored fallback is more authoritative.
            if (string.Equals(scene, DynastyDistrictCatalog.GateGuardScene, StringComparison.Ordinal))
            {
                if (string.Equals(entry, DynastyOrbitCatalog.LeftGuardEntryId, StringComparison.Ordinal))
                    return DynastyOrbitCatalog.LeftGuardDisplayName;
                if (string.Equals(entry, DynastyOrbitCatalog.RightGuardEntryId, StringComparison.Ordinal))
                    return DynastyOrbitCatalog.RightGuardDisplayName;
                return fallback ?? string.Empty;
            }

            if (string.Equals(scene, DynastyDistrictCatalog.GateScene, StringComparison.Ordinal))
            {
                if (string.Equals(entry, DynastyOrbitCatalog.NorthGateEntryId, StringComparison.Ordinal))
                    return DynastyOrbitCatalog.NorthGateDisplayName;
                if (string.IsNullOrWhiteSpace(entry) ||
                    string.Equals(entry, DynastyOrbitCatalog.MainGateEntryId, StringComparison.Ordinal))
                    return DynastyOrbitCatalog.MainGateDisplayName;
                return fallback ?? string.Empty;
            }

            switch (scene)
            {
                case DynastyDistrictCatalog.ImperialPalaceScene: return Localized("dlw.atlas.1", fallback);
                case "DLW_LibraryMagicHouse": return Localized("dlw.atlas.2", fallback);
                case DynastyDistrictCatalog.DiplomaticDistrictScene: return Localized("dlw.atlas.5", fallback);
                case "DLW_RichQuarter": return Localized("dlw.atlas.6", fallback);
                case DynastyDistrictCatalog.TreasuryMintScene: return Localized("dlw.atlas.28", fallback);
                case DynastyDistrictCatalog.MarketScene: return Localized("dlw.atlas.7", fallback);
                case DynastyDistrictCatalog.MilitaryDistrictScene: return Localized("dlw.atlas.4", fallback);
                case DynastyDistrictCatalog.ImperialGarrisonScene: return Localized("dlw.atlas.23", fallback);
                case DynastyDistrictCatalog.AcademiesScene: return Localized("dlw.atlas.8", fallback);
                case DynastyDistrictCatalog.SolarCrownScene: return Localized("dlw.atlas.37", fallback);
                case "DLW_CityHospital": return Localized("dlw.atlas.26", fallback);
                case DynastyDistrictCatalog.ArenaScene: return Localized("dlw.atlas.14", fallback);
                case DynastyDistrictCatalog.RecreationZoneScene: return Localized("dlw.atlas.13/30", fallback);
                case DynastyDistrictCatalog.ResidentialDistrictScene: return Localized("dlw.atlas.12", fallback);
                case DynastyDistrictCatalog.CraftsmenDistrictScene: return Localized("dlw.atlas.11", fallback);
                case DynastyDistrictCatalog.EngineeringSectorScene: return Localized("dlw.atlas.35", fallback);
                case DynastyDistrictCatalog.ImperialStorageScene: return Localized("dlw.atlas.3", fallback);
                case DynastyDistrictCatalog.PrisonScene: return Localized("dlw.atlas.29", fallback);
                case DynastyDistrictCatalog.DocksScene: return Localized("dlw.atlas.17", fallback);
                case DynastyDistrictCatalog.ResourceFieldsScene: return Localized("dlw.atlas.16", fallback);
                case "DLW_Vineyards": return Localized("dlw.atlas.31", fallback);
                case "DLW_Farmlands": return Localized("dlw.atlas.33", fallback);
                case "DLW_ShadowsQuarter": return Localized("dlw.atlas.34", fallback);
                case DynastyDistrictCatalog.SlumsScene: return Localized("dlw.sector.carbon_belt", fallback);
                case DynastyDistrictCatalog.PlanetarySpaceportScene: return Localized("dlw.atlas.20", fallback);
                case DynastyDistrictCatalog.InterstellarCaravanseraiScene: return Localized("dlw.atlas.32", fallback);
                case DynastyDistrictCatalog.WastelandScene: return Localized("dlw.atlas.waste", fallback);
                case DynastyDistrictCatalog.AntNestScene: return Localized("dlw.atlas.nest_name", fallback);

                // Meta destinations are canonical catalogue nodes but have no localization keys.
                case DynastyDistrictCatalog.DynastyQuarterScene: return Label("Династия", "Dynasty", "Hanedan", "Dynastie");
                case DynastyDistrictCatalog.ImperialWallScene: return Label("Имперская стена", "Imperial Wall", "İmparatorluk Duvarı", "Imperiale Mauer");
                case DynastyDistrictCatalog.CorrosionFrontScene: return Label("Фронт Коррозии", "Corrosion Front", "Korozyon Cephesi", "Korrosionsfront");
                case DynastyDistrictCatalog.ChronicleArchiveScene: return Label("Архив хроник", "Chronicle Archive", "Kronik Arşivi", "Chronikarchiv");
                default: return fallback ?? string.Empty;
            }
        }

        internal static string Label(string ru, string en, string tr, string de)
        {
            return (AppSettings.I != null ? AppSettings.I.Language : GameLanguage.Russian) switch
            {
                GameLanguage.English => en,
                GameLanguage.Turkish => tr,
                GameLanguage.German => de,
                _ => ru
            };
        }

        private static string Localized(string key, string fallback)
        {
            string localized = MahjongGame.GameLocalization.Text(key);
            return string.IsNullOrWhiteSpace(localized) || string.Equals(localized, key, StringComparison.Ordinal)
                ? fallback ?? string.Empty
                : localized;
        }
    }
}
