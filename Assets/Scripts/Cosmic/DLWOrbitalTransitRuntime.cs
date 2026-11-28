using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal enum DLWTransitEdge
    {
        Left,
        Right,
        Top,
        Bottom
    }

    internal readonly struct DLWOrbitalRoute
    {
        // Временно отключено во всём мире: каждый межлокационный переход
        // отображается стандартным малым кольцом до отдельного решения по воротам.
        internal const bool GrandInnerGatesEnabled = false;

        internal readonly string DestinationScene;
        internal readonly DLWTransitEdge Edge;
        internal readonly float Slot;
        internal readonly string TitleOverride;
        internal readonly string DestinationEntryNode;
        internal readonly bool IsGrandInnerGate;
        internal readonly bool IsLocalPlatform;
        internal readonly Vector2 LocalPlatformPosition;

        internal DLWOrbitalRoute(string destinationScene, DLWTransitEdge edge, float slot = 0f, string titleOverride = null, string destinationEntryNode = null, bool isGrandInnerGate = false)
        {
            DestinationScene = destinationScene;
            Edge = edge;
            Slot = Mathf.Clamp(slot, -1f, 1f);
            TitleOverride = titleOverride;
            DestinationEntryNode = destinationEntryNode;
            IsGrandInnerGate = GrandInnerGatesEnabled && isGrandInnerGate;
            IsLocalPlatform = false;
            LocalPlatformPosition = Vector2.zero;
        }

        internal DLWOrbitalRoute(string destinationScene, DLWTransitEdge edge, float slot,
            string titleOverride, string destinationEntryNode, bool isGrandInnerGate,
            bool isLocalPlatform, Vector2 localPlatformPosition)
        {
            DestinationScene = destinationScene;
            Edge = edge;
            Slot = Mathf.Clamp(slot, -1f, 1f);
            TitleOverride = titleOverride;
            DestinationEntryNode = destinationEntryNode;
            IsGrandInnerGate = GrandInnerGatesEnabled && isGrandInnerGate;
            IsLocalPlatform = isLocalPlatform;
            LocalPlatformPosition = localPlatformPosition;
        }
    }

    internal readonly struct DLWOrbitalLocationInfo
    {
        internal readonly string Title;
        internal readonly string Subtitle;
        internal readonly string Description;
        internal readonly Color Accent;

        internal DLWOrbitalLocationInfo(string title, string subtitle, string description, Color accent)
        {
            Title = title;
            Subtitle = subtitle;
            Description = description;
            Accent = accent;
        }
    }

    internal static class DLWTransitArrivalMemory
    {
        private const string DestinationSceneKey = "DynastyLegacy.TransitArrival.DestinationScene";
        private const string SourceSceneKey = "DynastyLegacy.TransitArrival.SourceScene";
        private const string SourceEntryNodeKey = "DynastyLegacy.TransitArrival.SourceEntryNode";
        private const string DestinationEntryNodeKey = "DynastyLegacy.TransitArrival.DestinationEntryNode";
        private const string SourceEdgeKey = "DynastyLegacy.TransitArrival.SourceEdge";

        internal static void RecordDeparture(string sourceScene, string sourceEntryNode, string destinationScene,
            string destinationEntryNode = null, DLWTransitEdge? sourceEdge = null)
        {
            if (string.IsNullOrWhiteSpace(sourceScene) || string.IsNullOrWhiteSpace(destinationScene))
                return;
            PlayerPrefs.SetString(DestinationSceneKey, destinationScene);
            PlayerPrefs.SetString(SourceSceneKey, sourceScene);
            PlayerPrefs.SetString(SourceEntryNodeKey, sourceEntryNode ?? string.Empty);
            PlayerPrefs.SetString(DestinationEntryNodeKey, destinationEntryNode ?? string.Empty);
            if (sourceEdge.HasValue)
                PlayerPrefs.SetInt(SourceEdgeKey, (int)sourceEdge.Value);
            else
                PlayerPrefs.DeleteKey(SourceEdgeKey);
            PlayerPrefs.Save();
        }

        internal static bool TryConsume(string destinationScene, out string sourceScene, out string sourceEntryNode,
            out DLWTransitEdge sourceEdge, out bool hasSourceEdge)
        {
            sourceScene = PlayerPrefs.GetString(SourceSceneKey, string.Empty);
            sourceEntryNode = PlayerPrefs.GetString(SourceEntryNodeKey, string.Empty);
            hasSourceEdge = PlayerPrefs.HasKey(SourceEdgeKey);
            sourceEdge = hasSourceEdge
                ? (DLWTransitEdge)Mathf.Clamp(PlayerPrefs.GetInt(SourceEdgeKey), 0, 3)
                : DLWTransitEdge.Bottom;
            if (string.IsNullOrWhiteSpace(destinationScene) ||
                !string.Equals(PlayerPrefs.GetString(DestinationSceneKey, string.Empty), destinationScene, StringComparison.Ordinal))
                return false;
            return !string.IsNullOrWhiteSpace(sourceScene);
        }

        internal static bool TryConsume(string destinationScene, out string sourceScene, out string sourceEntryNode)
        {
            return TryConsume(destinationScene, out sourceScene, out sourceEntryNode,
                out _, out _);
        }

        internal static void Clear()
        {
            PlayerPrefs.DeleteKey(DestinationSceneKey);
            PlayerPrefs.DeleteKey(SourceSceneKey);
            PlayerPrefs.DeleteKey(SourceEntryNodeKey);
            PlayerPrefs.DeleteKey(DestinationEntryNodeKey);
            PlayerPrefs.DeleteKey(SourceEdgeKey);
            PlayerPrefs.Save();
        }

        internal static string ResolveDestinationEntry(string destinationScene, string fallbackEntry)
        {
            if (!string.Equals(PlayerPrefs.GetString(DestinationSceneKey, string.Empty), destinationScene,
                StringComparison.Ordinal))
                return fallbackEntry;
            string entry = PlayerPrefs.GetString(DestinationEntryNodeKey, string.Empty);
            if (string.IsNullOrWhiteSpace(entry))
                return fallbackEntry;
            PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, entry);
            PlayerPrefs.Save();
            return entry;
        }

        internal static void LoadScene(string destinationScene)
        {
            string sourceScene = SceneManager.GetActiveScene().name;
            if (!DLWMissingChildQuest.AllowsTravel(sourceScene, destinationScene)) return;
            string sourceEntry = PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty);
            RecordDeparture(sourceScene, sourceEntry, destinationScene);
            SceneManager.LoadScene(destinationScene);
        }
    }

    internal static class DLWOrbitalRouteCatalog
    {
        internal static bool IsAutomaticTransitScene(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName)
                && sceneName != DynastyDistrictCatalog.WorldScene
                && sceneName != DynastyDistrictCatalog.CapitalCenterScene
                && sceneName != "DLW_SpyGuild";
        }

        internal static List<DLWOrbitalRoute> GetRoutes(string sceneName)
        {
            return GetRoutes(sceneName,
                PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
        }

        internal static List<DLWOrbitalRoute> GetRoutes(string sceneName, string sourceEntryNode)
        {
            if (DLWOuterSectorCatalog.TryGet(sceneName, out _) || sceneName == DynastyDistrictCatalog.AntNestScene)
                return DLWOuterSectorCatalog.GetRoutes(sceneName);
            List<DLWOrbitalRoute> routes = new List<DLWOrbitalRoute>(8);
            bool hasOrbitNode = TryResolveCurrentOrbitNode(sceneName, sourceEntryNode,
                out DynastyOrbitNodeDefinition currentNode);
            switch (sceneName)
            {
                case DynastyDistrictCatalog.SlumsScene:
                    routes.Add(new DLWOrbitalRoute("DLW_ShadowsQuarter", DLWTransitEdge.Left, 0f,
                        "ТРУЩОБЫ · №34", "34"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Top, 0f,
                        DynastyOrbitCatalog.MainGateDisplayName, DynastyOrbitCatalog.MainGateEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.PlanetarySpaceportScene,
                        DLWTransitEdge.Right, 0f, "СТОЛИЧНЫЙ КОСМОПОРТ · №20", "20"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.WastelandScene,
                        DLWTransitEdge.Bottom, 0f, "ПУСТОШЬ", DynastyDistrictCatalog.WastelandEntryId));
                    break;
                case DynastyDistrictCatalog.ImperialPalaceScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DiplomaticDistrictScene, DLWTransitEdge.Top, 0f,
                        "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ · №5", "5"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialGarrisonScene, DLWTransitEdge.Right));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MarketScene, DLWTransitEdge.Bottom, 0f,
                        "ТОРГОВЫЙ УЗЕЛ · №7", "7"));
                    break;
                case DynastyDistrictCatalog.DiplomaticDistrictScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.RecreationZoneScene, DLWTransitEdge.Top, 0f,
                        "СЕКТОР БЕЛОГО КРУГА · №13/30", "13/30"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialPalaceScene, DLWTransitEdge.Bottom, 0f,
                        "ИМПЕРСКАЯ ЦИТАДЕЛЬ · №1", "1"));
                    routes.Add(new DLWOrbitalRoute("DLW_LibraryMagicHouse", DLWTransitEdge.Left, 0f,
                        "АРХИВ «КОРНИ ПАМЯТИ» · №2", "2"));
                    routes.Add(new DLWOrbitalRoute("DLW_RichQuarter", DLWTransitEdge.Right, 0f,
                        "ОРБИТАЛИ ЗНАТИ · №6", "6"));
                    break;
                case "DLW_LibraryMagicHouse":
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialGarrisonScene, DLWTransitEdge.Left, 0f,
                        "ГАРНИЗОН ИМПЕРИИ · №23", "23"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DiplomaticDistrictScene, DLWTransitEdge.Right, 0f,
                        "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ · №5", "5"));
                    break;
                case "DLW_RichQuarter":
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DiplomaticDistrictScene, DLWTransitEdge.Left, 0f,
                        "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ · №5", "5"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MilitaryDistrictScene, DLWTransitEdge.Right, 0f,
                        "ВОЕННЫЙ КОМПЛЕКС · №4", "4"));
                    break;
                case DynastyDistrictCatalog.MilitaryDistrictScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialPalaceScene, DLWTransitEdge.Top));
                    routes.Add(new DLWOrbitalRoute("DLW_RichQuarter", DLWTransitEdge.Left, 0f,
                        "ОРБИТАЛИ ЗНАТИ · №6", "6"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.CraftsmenDistrictScene, DLWTransitEdge.Right, 0f,
                        "РЕМЕСЛЕННЫЕ ВЕРФИ · №11", "11"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialStorageScene, DLWTransitEdge.Right, -0.55f,
                        "ИМПЕРСКОЕ ХРАНИЛИЩЕ · №3", "3"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MarketScene, DLWTransitEdge.Bottom, 0f,
                        "ТОРГОВЫЙ УЗЕЛ · №7", "7"));
                    break;
                case DynastyDistrictCatalog.GateScene:
                    if (hasOrbitNode && currentNode.LocationId == DynastyOrbitCatalog.NorthGateEntryId)
                    {
                        routes.Add(new DLWOrbitalRoute("DLW_Vineyards", DLWTransitEdge.Top, 0f,
                            "БЕЛОЕ БЕЗМОЛВИЕ · №31", "31"));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.RecreationZoneScene, DLWTransitEdge.Bottom, 0f,
                            "СЕКТОР БЕЛОГО КРУГА · №13/30", "13/30", true));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateGuardScene, DLWTransitEdge.Left, 0f,
                            DynastyOrbitCatalog.LeftGuardDisplayName, DynastyOrbitCatalog.LeftGuardEntryId, true));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateGuardScene, DLWTransitEdge.Right, 0f,
                            DynastyOrbitCatalog.RightGuardDisplayName, DynastyOrbitCatalog.RightGuardEntryId, true));
                    }
                    else
                    {
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResidentialDistrictScene, DLWTransitEdge.Top, 0f, null, "12", true));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.SlumsScene, DLWTransitEdge.Bottom));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DocksScene, DLWTransitEdge.Right, 0f,
                            "ИМПЕРСКИЙ КОСМОПОРТ · №17", "17"));
                    }
                    break;
                case DynastyDistrictCatalog.GateGuardScene:
                    if (hasOrbitNode && currentNode.LocationId == DynastyOrbitCatalog.LeftGuardEntryId)
                    {
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.AcademiesScene, DLWTransitEdge.Right, 0f,
                            "АКАДЕМИИ · ВНУТРЕННИЙ ЗАПАДНЫЙ КОРИДОР", "8", true));
                        routes.Add(new DLWOrbitalRoute("DLW_Farmlands", DLWTransitEdge.Left, 0f,
                            "АГРАРНАЯ ЗОНА · №33", "33"));
                        routes.Add(new DLWOrbitalRoute("DLW_ShadowsQuarter", DLWTransitEdge.Left, -0.72f,
                            "ТРУЩОБЫ · №34", "34"));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.PrisonScene, DLWTransitEdge.Bottom, 0f,
                            "ТЮРЕМНЫЙ СПУТНИК · №29", "29"));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Top, 0f,
                            DynastyOrbitCatalog.NorthGateDisplayName, DynastyOrbitCatalog.NorthGateEntryId, true));
                    }
                    else
                    {
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.CraftsmenDistrictScene, DLWTransitEdge.Left, 0f,
                            "РЕМЕСЛЕННЫЕ ВЕРФИ · №11", "11", true));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DocksScene, DLWTransitEdge.Bottom, 0f,
                            "ИМПЕРСКИЙ ПОРТ · №17", "17"));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Top, 0f,
                            DynastyOrbitCatalog.NorthGateDisplayName, DynastyOrbitCatalog.NorthGateEntryId, true));
                        routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResourceFieldsScene, DLWTransitEdge.Right, 0f,
                            "КАМЕННОЕ СЕРДЦЕ · №16", "16", true));
                    }
                    break;
                case DynastyDistrictCatalog.ResidentialDistrictScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Bottom, 0f,
                        DynastyOrbitCatalog.MainGateDisplayName, DynastyOrbitCatalog.MainGateEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ArenaScene, DLWTransitEdge.Left, 0f,
                        "ИМПЕРСКАЯ АРЕНА · №14", "14"));
                    routes.Add(new DLWOrbitalRoute("DLW_CityHospital", DLWTransitEdge.Right, 0f,
                        "ИМПЕРСКАЯ ТЕХФОРДЖ · №26", "26"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MarketScene, DLWTransitEdge.Top, 0f,
                        "ТОРГОВЫЙ УЗЕЛ · №7", "7"));
                    break;
                case DynastyDistrictCatalog.ArenaScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResidentialDistrictScene, DLWTransitEdge.Right, 0.65f, null, "12"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.AcademiesScene, DLWTransitEdge.Top, 0f,
                        "АКАДЕМИИ · №8", "8"));
                    break;
                case DynastyDistrictCatalog.RecreationZoneScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Top, 0f,
                        DynastyOrbitCatalog.NorthGateDisplayName, DynastyOrbitCatalog.NorthGateEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DiplomaticDistrictScene, DLWTransitEdge.Bottom, 0f,
                        "ИМПЕРСКАЯ КАНЦЕЛЯРИЯ · №5", "5"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.SolarCrownScene, DLWTransitEdge.Left, 0f,
                        "СОЛНЕЧНЫЙ ВЕНЕЦ", "37"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialStorageScene, DLWTransitEdge.Right, 0f,
                        "ИМПЕРСКОЕ ХРАНИЛИЩЕ · №3", "3"));
                    break;
                case DynastyDistrictCatalog.DocksScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Left, 0f,
                        DynastyOrbitCatalog.MainGateDisplayName, DynastyOrbitCatalog.MainGateEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateGuardScene, DLWTransitEdge.Right, 0f,
                        DynastyOrbitCatalog.RightGuardDisplayName, DynastyOrbitCatalog.RightGuardEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.PlanetarySpaceportScene, DLWTransitEdge.Bottom, 0f,
                        "СТОЛИЧНЫЙ КОСМОПОРТ · №20", "20"));
                    break;
                case DynastyDistrictCatalog.PrisonScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResidentialDistrictScene, DLWTransitEdge.Left, -0.5f, null, "12"));
                    break;
                case DynastyDistrictCatalog.TreasuryMintScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResidentialDistrictScene, DLWTransitEdge.Bottom, 0f, null, "12"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialGarrisonScene, DLWTransitEdge.Top, 0f,
                        "ГАРНИЗОН ИМПЕРИИ · №23", "23"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MarketScene, DLWTransitEdge.Right, 0f,
                        "ТОРГОВЫЙ УЗЕЛ · №7", "7"));
                    break;
                case DynastyDistrictCatalog.MarketScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResidentialDistrictScene, DLWTransitEdge.Bottom, 0f, null, "12"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.TreasuryMintScene, DLWTransitEdge.Left, 0.58f,
                        "КАЗНА И МОНЕТНЫЙ ДВОР · №28", "28"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.AcademiesScene, DLWTransitEdge.Left, -0.58f));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MilitaryDistrictScene, DLWTransitEdge.Right, 0.58f,
                        "ВОЕННЫЙ КОМПЛЕКС · №4", "4"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.CraftsmenDistrictScene, DLWTransitEdge.Right, -0.58f));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialPalaceScene, DLWTransitEdge.Top, 0.25f,
                        "ИМПЕРСКАЯ ЦИТАДЕЛЬ · №1", "1"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Top, 0.95f,
                        DynastyOrbitCatalog.NorthGateDisplayName, DynastyOrbitCatalog.NorthGateEntryId, true));
                    break;
                case DynastyDistrictCatalog.AcademiesScene:
                    routes.Add(new DLWOrbitalRoute("DLW_GateGuard", DLWTransitEdge.Left, 0f,
                        DynastyOrbitCatalog.LeftGuardDisplayName, DynastyOrbitCatalog.LeftGuardEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ArenaScene, DLWTransitEdge.Bottom, 0f,
                        "ИМПЕРСКАЯ АРЕНА · №14", "14"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.SolarCrownScene, DLWTransitEdge.Top, 0f,
                        "СОЛНЕЧНЫЙ ВЕНЕЦ", "37"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialGarrisonScene, DLWTransitEdge.Right, 0f,
                        "ГАРНИЗОН ИМПЕРИИ · №23", "23"));
                    break;
                case DynastyDistrictCatalog.SolarCrownScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.RecreationZoneScene, DLWTransitEdge.Top, 0f,
                        "БЕЛЫЙ КРУГ", "13/30"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.AcademiesScene, DLWTransitEdge.Bottom, 0f,
                        "АКАДЕМИИ", "8"));
                    break;
                case DynastyDistrictCatalog.CraftsmenDistrictScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialStorageScene, DLWTransitEdge.Top, 0f,
                        "ИМПЕРСКОЕ ХРАНИЛИЩЕ · ГРУЗОВОЙ КОРИДОР №3", "3"));
                    routes.Add(new DLWOrbitalRoute("DLW_CityHospital", DLWTransitEdge.Bottom, 0f,
                        "ИМПЕРСКАЯ ТЕХФОРДЖ · №26", "26"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.MilitaryDistrictScene, DLWTransitEdge.Left, 0f,
                        "ВОЕННЫЙ КОМПЛЕКС · №4", "4"));
                    routes.Add(new DLWOrbitalRoute("DLW_GateGuard", DLWTransitEdge.Right, 0f,
                        DynastyOrbitCatalog.RightGuardDisplayName, DynastyOrbitCatalog.RightGuardEntryId, true));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.EngineeringSectorScene,
                        DLWTransitEdge.Top, 0f, "ИНЖЕНЕРНЫЙ СЕКТОР · №35", "35", false, true,
                        Vector2.zero));
                    break;
                case DynastyDistrictCatalog.EngineeringSectorScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.CraftsmenDistrictScene,
                        DLWTransitEdge.Bottom, 0f, "РЕМЕСЛЕННЫЕ ВЕРФИ · №11", "11", false, true,
                        Vector2.zero));
                    break;
                case DynastyDistrictCatalog.ResourceFieldsScene:
                    routes.Add(new DLWOrbitalRoute("DLW_OuterSector114", DLWTransitEdge.Right, 0f, "ВНЕШНИЙ СЕКТОР · №114", "114"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.InterstellarCaravanseraiScene, DLWTransitEdge.Bottom, 0f,
                        "МЕЖЗВЁЗДНЫЙ КАРАВАН-САРАЙ · №32", "32"));
                    routes.Add(new DLWOrbitalRoute("DLW_Vineyards", DLWTransitEdge.Top, 0f,
                        "БЕЛОЕ БЕЗМОЛВИЕ · №31", "31"));
                    routes.Add(new DLWOrbitalRoute("DLW_GateGuard", DLWTransitEdge.Left, 0f,
                        DynastyOrbitCatalog.RightGuardDisplayName, DynastyOrbitCatalog.RightGuardEntryId, true));
                    break;
                case DynastyDistrictCatalog.ImperialStorageScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.RecreationZoneScene, DLWTransitEdge.Left, 0f,
                        "СЕКТОР БЕЛОГО КРУГА · №13/30", "13/30"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.CraftsmenDistrictScene, DLWTransitEdge.Bottom, 0f,
                        "ГРУЗОВОЙ КОРИДОР К РЕМЕСЛЕННЫМ ВЕРФЯМ · №11", "11"));
                    break;
                case DynastyDistrictCatalog.ImperialGarrisonScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ImperialPalaceScene, DLWTransitEdge.Left));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.TreasuryMintScene, DLWTransitEdge.Bottom, -0.62f,
                        "КАЗНА И МОНЕТНЫЙ ДВОР · №28", "28"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.AcademiesScene, DLWTransitEdge.Left, 0.72f,
                        "АКАДЕМИИ · №8", "8"));
                    routes.Add(new DLWOrbitalRoute("DLW_LibraryMagicHouse", DLWTransitEdge.Right, 0f,
                        "АРХИВ «КОРНИ ПАМЯТИ» · №2", "2"));
                    break;
                case "DLW_Farmlands":
                    routes.Add(new DLWOrbitalRoute("DLW_Vineyards", DLWTransitEdge.Top, 0f,
                        "БЕЛОЕ БЕЗМОЛВИЕ · №31", "31"));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateGuardScene, DLWTransitEdge.Right, 0f,
                        DynastyOrbitCatalog.LeftGuardDisplayName, DynastyOrbitCatalog.LeftGuardEntryId, true));
                    routes.Add(new DLWOrbitalRoute("DLW_ShadowsQuarter", DLWTransitEdge.Bottom, 0f,
                        "ТРУЩОБЫ · №34", "34"));
                    break;
                case "DLW_SpyGuild":
                    break;
                case "DLW_ShadowsQuarter":
                    routes.Add(new DLWOrbitalRoute("DLW_GateGuard", DLWTransitEdge.Top, 0f,
                        DynastyOrbitCatalog.LeftGuardDisplayName, DynastyOrbitCatalog.LeftGuardEntryId));
                    break;
                case DynastyDistrictCatalog.PlanetarySpaceportScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.SlumsScene, DLWTransitEdge.Left));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.InterstellarCaravanseraiScene, DLWTransitEdge.Right));
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.DocksScene, DLWTransitEdge.Top, 0f,
                        "ИМПЕРСКИЙ ПОРТ · №17", "17"));
                    break;
                case DynastyDistrictCatalog.InterstellarCaravanseraiScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.PlanetarySpaceportScene, DLWTransitEdge.Left));
                    break;
                case DynastyDistrictCatalog.WastelandScene:
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.SlumsScene, DLWTransitEdge.Top, 0f,
                        "УГЛЕРОДНЫЙ ПОЯС · №19", "19"));
                    break;
                case "DLW_Vineyards":
                    routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.GateScene, DLWTransitEdge.Bottom, 0f,
                        DynastyOrbitCatalog.NorthGateDisplayName, DynastyOrbitCatalog.NorthGateEntryId, true));
                    break;
            }

            if (hasOrbitNode && sceneName != DynastyDistrictCatalog.GateScene &&
                !UsesFixedCardinalRoutes(sceneName, currentNode.LocationId))
                AddCircularBeltRoutes(currentNode, routes);

            if (routes.Count == 0 && DynastyDistrictCatalog.TryGet(sceneName, out DynastyDistrictConfig config))
            {
                string parentScene = ResolveParentScene(config);
                if (!string.IsNullOrWhiteSpace(parentScene) && parentScene != sceneName)
                    routes.Add(new DLWOrbitalRoute(parentScene, DLWTransitEdge.Bottom));
            }
            string sourceEntry = hasOrbitNode ? currentNode.LocationId : sourceEntryNode;
            RemoveUnsafeDepthTransitions(sceneName, sourceEntry, routes);
            return routes;
        }

        private static bool UsesFixedCardinalRoutes(string sceneName, string entryNode)
        {
            if (sceneName == DynastyDistrictCatalog.ResourceFieldsScene ||
                sceneName == DynastyDistrictCatalog.CraftsmenDistrictScene ||
                sceneName == DynastyDistrictCatalog.EngineeringSectorScene ||
                sceneName == DynastyDistrictCatalog.SolarCrownScene ||
                sceneName == DynastyDistrictCatalog.ResidentialDistrictScene ||
                sceneName == DynastyDistrictCatalog.RecreationZoneScene ||
                sceneName == DynastyDistrictCatalog.AcademiesScene ||
                sceneName == DynastyDistrictCatalog.ImperialStorageScene ||
                sceneName == "DLW_Farmlands" ||
                sceneName == DynastyDistrictCatalog.DiplomaticDistrictScene)
                return true;
            return sceneName == DynastyDistrictCatalog.GateGuardScene;
        }

        private static void RemoveUnsafeDepthTransitions(string sourceScene, string sourceEntry, List<DLWOrbitalRoute> routes)
        {
            for (int i = routes.Count - 1; i >= 0; i--)
            {
                DLWOrbitalRoute route = routes[i];
                if (!DLWImperialTransitAccess.IsTopologyTransitionAllowed(sourceScene, sourceEntry,
                    route.DestinationScene, route.DestinationEntryNode))
                {
                    Debug.LogWarning("[DynastyLegacy] Removed unguarded orbital depth route: " +
                        sourceScene + " -> " + route.DestinationScene);
                    routes.RemoveAt(i);
                }
            }
        }

        private static void AddCircularBeltRoutes(DynastyOrbitNodeDefinition currentNode, List<DLWOrbitalRoute> routes)
        {
            if (currentNode.Belt == DynastyOrbitBelt.Core || currentNode.Belt == DynastyOrbitBelt.Meta)
                return;

            List<DynastyOrbitNodeDefinition> beltNodes = new List<DynastyOrbitNodeDefinition>();
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
            {
                DynastyOrbitNodeDefinition candidate = DynastyOrbitCatalog.Nodes[i];
                if (candidate.Belt == currentNode.Belt)
                    beltNodes.Add(candidate);
            }
            if (beltNodes.Count < 2)
                return;

            beltNodes.Sort((left, right) => left.Angle.CompareTo(right.Angle));
            int currentIndex = beltNodes.FindIndex(node => node.LocationId == currentNode.LocationId && node.SceneName == currentNode.SceneName);
            if (currentIndex < 0)
                return;

            DynastyOrbitNodeDefinition previous = beltNodes[(currentIndex - 1 + beltNodes.Count) % beltNodes.Count];
            DynastyOrbitNodeDefinition next = beltNodes[(currentIndex + 1) % beltNodes.Count];
            AddCircularRoute(routes, previous, DLWTransitEdge.Left);
            AddCircularRoute(routes, next, DLWTransitEdge.Right);
        }

        private static void AddCircularRoute(List<DLWOrbitalRoute> routes, DynastyOrbitNodeDefinition destination, DLWTransitEdge edge)
        {
            for (int i = 0; i < routes.Count; i++)
            {
                if (routes[i].DestinationScene == destination.SceneName &&
                    string.Equals(routes[i].DestinationEntryNode, destination.LocationId, StringComparison.Ordinal))
                    return;
            }

            float slot = ResolveFreeSlot(routes, edge);
            string title = destination.Title + " · №" + destination.LocationId;
            routes.Add(new DLWOrbitalRoute(destination.SceneName, edge, slot, title, destination.LocationId));
        }

        private static float ResolveFreeSlot(List<DLWOrbitalRoute> routes, DLWTransitEdge edge)
        {
            float[] candidates = { 0f, -0.72f, 0.72f, -0.36f, 0.36f, -1f, 1f };
            for (int c = 0; c < candidates.Length; c++)
            {
                bool occupied = false;
                for (int i = 0; i < routes.Count; i++)
                {
                    if (routes[i].Edge == edge && Mathf.Abs(routes[i].Slot - candidates[c]) < 0.2f)
                    {
                        occupied = true;
                        break;
                    }
                }
                if (!occupied)
                    return candidates[c];
            }
            return 0f;
        }

        private static bool TryResolveCurrentOrbitNode(string sceneName, string preferredEntry,
            out DynastyOrbitNodeDefinition node)
        {
            int fallbackIndex = -1;
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
            {
                DynastyOrbitNodeDefinition candidate = DynastyOrbitCatalog.Nodes[i];
                if (!string.Equals(candidate.SceneName, sceneName, StringComparison.Ordinal))
                    continue;
                if (fallbackIndex < 0)
                    fallbackIndex = i;
                if (!string.IsNullOrWhiteSpace(preferredEntry) && candidate.LocationId == preferredEntry)
                {
                    node = candidate;
                    return true;
                }
            }

            if (sceneName == DynastyDistrictCatalog.GateScene)
            {
                for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
                {
                    if (DynastyOrbitCatalog.Nodes[i].LocationId == DynastyOrbitCatalog.MainGateEntryId)
                    {
                        node = DynastyOrbitCatalog.Nodes[i];
                        return true;
                    }
                }
            }
            if (fallbackIndex >= 0)
            {
                node = DynastyOrbitCatalog.Nodes[fallbackIndex];
                return true;
            }
            node = default;
            return false;
        }

        internal static string ResolveCurrentEntryNode(string sceneName, string preferredEntry)
        {
            if (DLWOuterSectorCatalog.TryGet(sceneName, out var outer)) return outer.Id.ToString();
            if (sceneName == DynastyDistrictCatalog.AntNestScene) return "36";
            string fallback = string.Empty;
            for (int i = 0; i < DynastyOrbitCatalog.Nodes.Length; i++)
            {
                DynastyOrbitNodeDefinition candidate = DynastyOrbitCatalog.Nodes[i];
                if (!string.Equals(candidate.SceneName, sceneName, StringComparison.Ordinal))
                    continue;
                if (string.IsNullOrWhiteSpace(fallback))
                    fallback = candidate.LocationId;
                if (!string.IsNullOrWhiteSpace(preferredEntry) && candidate.LocationId == preferredEntry)
                    return preferredEntry;
            }
            if (sceneName == DynastyDistrictCatalog.GateScene)
                return DynastyOrbitCatalog.MainGateEntryId;
            return string.IsNullOrWhiteSpace(fallback) ? preferredEntry : fallback;
        }

        private static string ResolveParentScene(DynastyDistrictConfig config)
        {
            if (!string.IsNullOrWhiteSpace(config.ParentSceneName))
                return config.ParentSceneName;
            switch (config.SceneName)
            {
                case "DLW_MercenaryGuild": return DynastyDistrictCatalog.MilitaryDistrictScene;
                case "DLW_MerchantsGuild": return DynastyDistrictCatalog.MarketScene;
                case "DLW_SacredQuarter": return DynastyDistrictCatalog.AcademiesScene;
                case "DLW_AlchemyQuarter": return DynastyDistrictCatalog.AcademiesScene;
                case "DLW_DoctorsGuild": return "DLW_AlchemyQuarter";
                case "DLW_AlchemistsGuild": return "DLW_AlchemyQuarter";
                case "DLW_CraftsmenGuild": return DynastyDistrictCatalog.CraftsmenDistrictScene;
                case "DLW_MinersGuild": return DynastyDistrictCatalog.ResourceFieldsScene;
                case "DLW_SailorsGuild": return DynastyDistrictCatalog.DocksScene;
                case "DLW_HerbalistsGuild": return "DLW_HerbFields";
                case "DLW_GateGuard": return DynastyDistrictCatalog.GateScene;
                case "DLW_CityHospital": return DynastyDistrictCatalog.CraftsmenDistrictScene;
                case "DLW_Temple": return "DLW_SacredQuarter";
                case "DLW_FarmersGuild": return "DLW_Farmlands";
                default: return DynastyDistrictCatalog.CapitalCenterScene;
            }
        }

        internal static DLWOrbitalLocationInfo GetLocationInfo(string sceneName, string entryNode = null)
        {
            DLWOrbitalLocationInfo original=GetUnlocalizedLocationInfo(sceneName,entryNode);
            return new DLWOrbitalLocationInfo(DLWSectorNavigationText.Title(sceneName,entryNode,original.Title),
                DLWTransitGateText.Localize(original.Subtitle),DLWTransitGateText.Localize(original.Description),original.Accent);
        }

        private static DLWOrbitalLocationInfo GetUnlocalizedLocationInfo(string sceneName,string entryNode)
        {
            if (sceneName == "DLW_GateGuard" && entryNode == DynastyOrbitCatalog.LeftGuardEntryId)
                return new DLWOrbitalLocationInfo(DynastyOrbitCatalog.LeftGuardDisplayName, "ЗАПАДНЫЙ АГРАРНЫЙ ЩИТ", "Защитный сектор биомассового коридора и точка быстрого реагирования на западном направлении.", new Color(0.2f, 0.88f, 1f, 1f));
            if (sceneName == "DLW_GateGuard" && entryNode == DynastyOrbitCatalog.RightGuardEntryId)
                return new DLWOrbitalLocationInfo(DynastyOrbitCatalog.RightGuardDisplayName, "ВОСТОЧНЫЙ РЕСУРСНЫЙ ЩИТ", "Защитный сектор рудного коридора, промышленных и грузовых направлений Империи.", new Color(0.2f, 0.88f, 1f, 1f));
            if (sceneName == DynastyDistrictCatalog.GateScene && entryNode == DynastyOrbitCatalog.NorthGateEntryId)
                return new DLWOrbitalLocationInfo(DynastyOrbitCatalog.NorthGateDisplayName, "СЕВЕРНЫЙ КРИОГЕННЫЙ ЩИТ", "Контролируемый проход между ледяными резервуарами и внутренними поясами столицы.", new Color(0.2f, 0.88f, 1f, 1f));
            if (sceneName == DynastyDistrictCatalog.GateScene)
                return new DLWOrbitalLocationInfo(DynastyOrbitCatalog.MainGateDisplayName, "ГЛАВНЫЙ ИМПЕРСКИЙ ЩИТ", "Главный контролируемый проход между внешними владениями и внутренними секторами Империи.", new Color(0.2f, 0.88f, 1f, 1f));
            if (DynastyDistrictCatalog.TryGet(sceneName, out DynastyDistrictConfig config))
                return new DLWOrbitalLocationInfo(config.Title, config.Subtitle, config.Description, config.Accent);
            switch (sceneName)
            {
                case DynastyDistrictCatalog.SlumsScene:
                    return new DLWOrbitalLocationInfo("УГЛЕРОДНЫЙ ПОЯС · №19", "РЕСУРСНЫЙ СЕКТОР", "Добыча углеродистой породы, сульфидной руды и фосфатной породы.", new Color(0.78f, 0.2f, 0.24f, 1f));
                case DynastyDistrictCatalog.GateScene:
                    return new DLWOrbitalLocationInfo(DynastyOrbitCatalog.MainGateDisplayName, "ГЛАВНЫЙ ИМПЕРСКИЙ ЩИТ", "Контролируемый проход к внутренним секторам Империи.", new Color(0.2f, 0.88f, 1f, 1f));
                case DynastyDistrictCatalog.ResidentialDistrictScene:
                    return new DLWOrbitalLocationInfo("ЖИЛАЯ ОРБИТАЛЬНАЯ ЗОНА · №12", "II ГРАЖДАНСКАЯ ОРБИТА · ЗАЩИЩЁННЫЙ СЕКТОР", "Обжитое внутреннее пространство Империи: автономные жилые станции, семейные орбитали, частные модули, муниципальные службы, сады и спокойные гражданские маршруты.", new Color(0.43f, 0.88f, 0.72f, 1f));
                case DynastyDistrictCatalog.MarketScene:
                    return new DLWOrbitalLocationInfo("ТОРГОВЫЙ УЗЕЛ · №7", "I ИМПЕРСКАЯ ОРБИТА", "Центральная орбитальная биржа соединяет добывающие пояса, биосферы, ледяные резервуары, верфи и внутренние караванные маршруты Империи.", new Color(1f, 0.58f, 0.2f, 1f));
                case DynastyDistrictCatalog.CraftsmenDistrictScene:
                    return new DLWOrbitalLocationInfo("РЕМЕСЛЕННЫЕ ВЕРФИ · №11", "II ГРАЖДАНСКАЯ ОРБИТА", "Сборочные платформы, ремонтные доки и техномагические производственные станции.", new Color(0.28f, 0.9f, 0.68f, 1f));
                case DynastyDistrictCatalog.ImperialStorageScene:
                    return new DLWOrbitalLocationInfo("ИМПЕРСКОЕ ХРАНИЛИЩЕ · №3", "II ГРАЖДАНСКАЯ ОРБИТА",
                        "Физические материальные резервы, личное хранение граждан и грузовой коридор к Ремесленным верфям №11.",
                        new Color(0.25f, 0.91f, 0.68f, 1f));
                case DynastyDistrictCatalog.ImperialGarrisonScene:
                    return new DLWOrbitalLocationInfo("ГАРНИЗОН ИМПЕРИИ · №23", "ГЛАВНАЯ СИЛА", "Военный резерв верхнего защитного пояса столицы.", new Color(0.92f, 0.28f, 0.22f, 1f));
                case DynastyDistrictCatalog.ImperialPalaceScene:
                    return new DLWOrbitalLocationInfo("ИМПЕРСКАЯ ЦИТАДЕЛЬ · №1", "ЦЕНТРАЛЬНОЕ ПРОСТРАНСТВО", "Свободный центральный сектор власти. Здесь будет возведён огромный космический замок — сердце управления и обороны Империи.", new Color(0.72f, 0.5f, 1f, 1f));
                case "DLW_SpyGuild":
                    return new DLWOrbitalLocationInfo("ГИЛЬДИЯ ШПИОНОВ", "ОБЪЕКТ СЕКТОРА ТЕНЕЙ", "Внутренняя разведывательная станция, скрытая внутри сектора №34.", new Color(0.78f, 0.2f, 0.72f, 1f));
                case "DLW_ShadowsQuarter":
                    return new DLWOrbitalLocationInfo(GameLocalization.Text("dlw.sector.slums"), GameLocalization.Text("dlw.sector.slums_status"), GameLocalization.Text("dlw.sector.slums_info"), new Color(0.72f, 0.18f, 0.64f, 1f));
                default:
                    return new DLWOrbitalLocationInfo(sceneName, "ОРБИТАЛЬНЫЙ МАРШРУТ", "Переход в соседний сектор Империи.", new Color(0.2f, 0.88f, 1f, 1f));
            }
        }
    }

    internal sealed class DLWLocationInfoInstaller : MonoBehaviour
    {
        private int attempts;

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
            if (!scene.name.StartsWith("DLW_", StringComparison.Ordinal) ||
                FindAnyObjectByType<DLWLocationInfoInstaller>(FindObjectsInactive.Include) != null)
                return;
            GameObject installer = new GameObject("DLWLocationInfoInstaller");
            SceneManager.MoveGameObjectToScene(installer, scene);
            installer.AddComponent<DLWLocationInfoInstaller>();
        }

        private void Update()
        {
            attempts++;
            RectTransform[] rects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include);
            Scene activeScene = SceneManager.GetActiveScene();
            for (int i = 0; i < rects.Length; i++)
            {
                RectTransform candidate = rects[i];
                if (candidate.name != "SafeArea" || candidate.gameObject.scene != activeScene)
                    continue;
                DLWLocationInfoOverlay.Create(candidate, activeScene.name);
                Destroy(gameObject);
                return;
            }
            if (attempts > 300)
                Destroy(gameObject);
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWLocationInfoOverlay : MonoBehaviour
    {
        private GameObject infoPanel;
        private Action refreshSectorInfo;
        private Action refreshSectorData;
        private float nextSectorRefresh;

        private void Update()
        {
            if (infoPanel == null || !infoPanel.activeSelf || Time.unscaledTime < nextSectorRefresh)
                return;
            nextSectorRefresh = Time.unscaledTime + 1f;
            refreshSectorData?.Invoke();
        }

        internal static void Create(RectTransform uiRoot, string sceneName)
        {
            if (uiRoot == null || uiRoot.GetComponent<DLWLocationInfoOverlay>() != null)
                return;

            DLWLocationInfoOverlay overlay = uiRoot.gameObject.AddComponent<DLWLocationInfoOverlay>();
            overlay.HideLegacyContextPanels(uiRoot);
            overlay.Build(uiRoot, DLWOrbitalRouteCatalog.GetLocationInfo(sceneName,
                PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty)));
        }

        private void HideLegacyContextPanels(RectTransform uiRoot)
        {
            string[] names = { "QuarterContext", "ResidentialContext", "AlleyContext" };
            for (int i = 0; i < names.Length; i++)
            {
                Transform legacy = uiRoot.Find(names[i]);
                if (legacy != null)
                    legacy.gameObject.SetActive(false);
            }
        }

        private void Build(RectTransform uiRoot, DLWOrbitalLocationInfo info)
        {
            RectTransform buttonParent = uiRoot;
            TMP_Text cluster = null;
            TMP_Text[] texts = uiRoot.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name == "Cluster")
                {
                    cluster = texts[i];
                    break;
                }
            }

            if (cluster != null && cluster.transform.parent is RectTransform header)
            {
                buttonParent = header;
                Vector2 clusterMax = cluster.rectTransform.anchorMax;
                clusterMax.x = Mathf.Min(clusterMax.x, 0.865f);
                cluster.rectTransform.anchorMax = clusterMax;
            }

            Button infoButton = CreateButton(buttonParent, "LocationInfoButton", "ИНФО", new Color(0.018f, 0.045f, 0.065f, 0.97f), info.Accent, ToggleInfo, 14f);
            if (buttonParent == uiRoot)
                SetAnchors(infoButton.image.rectTransform, new Vector2(0.9f, 0.928f), new Vector2(0.975f, 0.982f));
            else
                SetAnchors(infoButton.image.rectTransform, new Vector2(0.88f, 0.14f), new Vector2(0.98f, 0.86f));
            DLWCollapsibleHudColumns.Register(infoButton.image.rectTransform, DLWCollapsibleHudColumns.Side.Left);
            DLWCollapsibleHudColumns.SetLocationTitle(uiRoot, info.Title);

            RectTransform panel = DLWObjectWindowUi.Frame(uiRoot, "SectorInformation", info.Title,
                () => infoPanel.SetActive(false));
            var canvas = panel.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32740;
            panel.gameObject.AddComponent<GraphicRaycaster>();
            infoPanel = panel.gameObject;
            var population = DLWObjectWindowUi.Label(panel, "SectorPlayerCount", "", 28f,
                new Vector2(.79f, .895f), new Vector2(.89f, .98f));
            population.alignment = TextAlignmentOptions.Center;
            population.margin = new Vector4(38f, 0f, 0f, 0f);
            DLWPhoneHudStyle.Icon(population.rectTransform, "profile", new Color(.36f, .86f, .94f), 30f, 3f);

            TMP_Text reputation = null;
            bool slumsInformation = gameObject.scene.name == "DLW_ShadowsQuarter";
            if (slumsInformation)
            {
                var title = panel.Find("Title")?.GetComponent<TMP_Text>();
                if (title != null) title.rectTransform.anchorMax = new Vector2(.40f, .975f);

                reputation = DLWMissingChildQuest.AddSlumsReputationLabel(panel, 28f,
                    new Vector2(.42f,.895f), new Vector2(.77f,.98f), TextAnchor.MiddleRight);
            }
            if (slumsInformation) DLWSector34InformationStyle.ApplyFrame(panel,population,reputation);

            var quests = new List<(string key, RectTransform target, bool available)>();
            var updatedQuests = new List<(string key, RectTransform target, bool available)>();
            int selectedTab = 0;
            var sectorTabs = new List<(Button button,int tab,string key)>();
            string neighboursState = "";
            string displayedLanguage = AppSettings.I?.Language.ToString() ?? "";
            TMP_Text resources = null;

            var content = new GameObject("SectorTabContent", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(panel, false);
            SetAnchors(content, new Vector2(.035f, .045f), new Vector2(.965f, .74f));
            if (slumsInformation) SetAnchors(content,new Vector2(.235f,.08f),new Vector2(.965f,.79f));

            void ShowTab(int tab)
            {
                selectedTab = tab;
                if (slumsInformation) foreach (var entry in sectorTabs)
                    DLWSector34InformationStyle.SetTab(entry.button,entry.tab==tab);
                resources = null;
                foreach (Transform child in content)
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }

                var body = new GameObject("TabBody", typeof(RectTransform)).GetComponent<RectTransform>();
                body.SetParent(content, false);
                SetAnchors(body, Vector2.zero, Vector2.one);
                var navigation = uiRoot.GetComponent<DLWObjectNavigationRuntime>();
                if (tab == 1 || tab == 3 || (slumsInformation && tab == 4))
                {
                    var scroll = body.gameObject.AddComponent<ScrollRect>();
                    body.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, .001f);
                    body.gameObject.AddComponent<RectMask2D>();
                    var list = new GameObject("SectorList", typeof(RectTransform), typeof(VerticalLayoutGroup),
                        typeof(ContentSizeFitter)).GetComponent<RectTransform>();
                    list.SetParent(body, false);
                    SetAnchors(list, Vector2.up, Vector2.one);
                    list.pivot = new Vector2(.5f, 1f);
                    list.GetComponent<VerticalLayoutGroup>().spacing = 10f;
                    list.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                    scroll.viewport = body;
                    scroll.content = list;
                    scroll.horizontal = false;
                    scroll.movementType = ScrollRect.MovementType.Clamped;
                    if (slumsInformation) DLWSector34InformationContent.AddScrollbar(scroll);
                    if (tab == 1)
                        navigation?.PopulateSectorObjects(list, () => infoPanel.SetActive(false));
                    else if (tab == 4)
                    {
                        neighboursState=NeighbourState();
                        string sourceScene=gameObject.scene.name;
                        string sourceEntry=DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sourceScene,
                            PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey,"34"));
                        foreach (var route in DLWOrbitalRouteCatalog.GetRoutes(sourceScene,sourceEntry))
                        {
                            var destination=DLWOrbitalRouteCatalog.GetLocationInfo(route.DestinationScene,route.DestinationEntryNode);
                            string title=DLWSectorNavigationText.Title(route.DestinationScene,route.DestinationEntryNode,route.TitleOverride ?? destination.Title);
                            var decision=DLWImperialTransitAccess.Evaluate(sourceScene,sourceEntry,route.DestinationScene,route.DestinationEntryNode);
                            bool canPlan=false;
                            string routeError=GameLocalization.Text("dlw.atlas.route_missing_location");
                            if(DynastyOrbitCatalog.TryResolveOnlineNode(route.DestinationScene,route.DestinationEntryNode,out var destinationNode))
                                canPlan=DLWGlobalNavigationService.CanPlanRoute(sourceScene,sourceEntry,destinationNode,out int directHops,out routeError) && directHops==1;
                            var routeButton=DLWObjectWindowUi.Button(list,"NeighbourRoute",title+"\n"+
                                GameLocalization.Text("dlw.sector.one_hop")+" · "+(!decision.IsAllowed ? decision.Status : !canPlan ? routeError : decision.Status),()=>
                            {
                                // Recheck character access at click time; the map never grants entry.
                                var current=DLWImperialTransitAccess.Evaluate(sourceScene,sourceEntry,route.DestinationScene,route.DestinationEntryNode);
                                if(!current.IsAllowed)return;
                                if(DynastyOrbitCatalog.TryResolveOnlineNode(route.DestinationScene,route.DestinationEntryNode,out var node) &&
                                    DLWGlobalNavigationService.CanPlanRoute(sourceScene,sourceEntry,node,out int hops,out _) && hops==1 &&
                                    DLWGlobalNavigationService.BeginRoute(sourceScene,sourceEntry,node,out _,out _))
                                    infoPanel.SetActive(false);
                            },Vector2.zero,Vector2.one);
                            routeButton.interactable=decision.IsAllowed && canPlan;
                            routeButton.gameObject.AddComponent<LayoutElement>().preferredHeight=150f;
                        }
                    }
                    else
                    {
                        foreach (var quest in quests)
                        {
                            var route = DLWObjectWindowUi.Button(list, "QuestRoute",
                                GameLocalization.Text(quest.key) + "  ·  " + GameLocalization.Text("dlw.sector.route"), () =>
                                {
                                    if (quest.key == "dlw.sector.quest.geology" && !quest.available &&
                                        uiRoot.GetComponent<DLWQuestLogRuntime>()?.TryNavigateSectorQuest() == true)
                                    {
                                        infoPanel.SetActive(false);
                                        return;
                                    }
                                    if (navigation != null && navigation.NavigateToSectorQuest(quest.target))
                                        infoPanel.SetActive(false);
                                }, Vector2.zero, Vector2.one);
                            route.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
                            DLWObjectActionRuntime.BindQuestTab(route, () => quest.available, () => !quest.available,rightAligned:slumsInformation);
                        }
                    }
                    if (slumsInformation) DLWSector34InformationStyle.StyleRows(list);
                    if (list.childCount == 0)
                        DLWObjectWindowUi.Label(body, "Empty", GameLocalization.Text(tab == 1
                            ? "dlw.sector.stations_empty" : tab==4 ? "dlw.sector.no_neighbours" : "dlw.sector.quests_empty"), slumsInformation ? 40f : 28f,
                            new Vector2(.05f, .6f), new Vector2(.95f, .9f));
                    return;
                }

                if (tab == 2)
                {
                    resources = DLWObjectWindowUi.ScrollText(body, "SectorResources", slumsInformation ? 40f : 28f);
                    if (slumsInformation) DLWSector34InformationContent.AddScrollbar(body.GetComponent<ScrollRect>());
                    RefreshResources();
                    return;
                }

                if (slumsInformation)
                {
                    DLWSector34InformationContent.BuildHistory(body);
                    return;
                }

                DLWObjectWindowUi.ScrollText(body, "SectorText", slumsInformation ? 40f : 28f).text = info.Subtitle + "\n\n" + info.Description+
                    (slumsInformation ? "\n\n<b>"+GameLocalization.Text("dlw.sector.history_title")+"</b>\n\n"+
                     GameLocalization.Text("dlw.sector.slums_history") : "");
            }

            string NeighbourState()
            {
                string scene=gameObject.scene.name;
                string entry=DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(scene,
                    PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey,"34"));
                string state="";
                foreach(var route in DLWOrbitalRouteCatalog.GetRoutes(scene,entry))
                {
                    var access=DLWImperialTransitAccess.Evaluate(scene,entry,route.DestinationScene,route.DestinationEntryNode);
                    state+=route.DestinationScene+":"+route.DestinationEntryNode+":"+access.IsAllowed+":"+access.Status+";";
                }
                return state;
            }

            void RefreshResources()
            {
                if (resources == null)
                    return;
                int? scrap = uiRoot.GetComponent<DLWObjectNavigationRuntime>()?.SectorScrapCount;
                if (slumsInformation)
                {
                    resources.enableAutoSizing = false;
                    DLWCharacterSelectionMenuSkin.ApplyFont(resources);
                    resources.fontSize = 34f;
                    resources.color = new Color(.93f, .88f, .80f);
                    resources.raycastTarget = false;
                    resources.text = DLWSector34InformationContent.ResourceText(scrap);
                    return;
                }
                resources.text = scrap.HasValue ? GameLocalization.Text("dlw.sector.scrap") + " · " + scrap.Value
                    : GameLocalization.Text("dlw.sector.resources_empty");
                if(slumsInformation)resources.text+="\n\n"+GameLocalization.Text("dlw.sector.station_stock_note");
            }

            string[] labels = { "dlw.sector.overview", "dlw.sector.stations", "dlw.sector.resources", "dlw.hud.quests" };
            int[] tabOrder=slumsInformation ? new[]{1,2,4,3,0} : new[]{0,1,2,3};
            for (int i = 0; i < tabOrder.Length; i++)
            {
                int tab = tabOrder[i];
                float x = .035f + i * .235f;
                string key=tab==4 ? "dlw.sector.neighbours" : slumsInformation && tab==0 ? "dlw.sector.information" : labels[tab];
                var button = slumsInformation ? DLWSector34InformationStyle.CreateTab(panel,i,key,()=>ShowTab(tab)) :
                    DLWObjectWindowUi.Button(panel,"SectorTab"+i,GameLocalization.Text(key),()=>ShowTab(tab),
                    new Vector2(x,.77f),new Vector2(x+.225f,.875f));
                sectorTabs.Add((button,tab,key));
                if (tab == 3)
                    DLWObjectActionRuntime.BindQuestTab(button, () => quests.Exists(quest => quest.available),
                        () => quests.Exists(quest => !quest.available),rightAligned:slumsInformation);
            }
            refreshSectorData = () =>
            {
                string language=AppSettings.I?.Language.ToString()??"";
                if(slumsInformation && language!=displayedLanguage)
                {
                    displayedLanguage=language;
                    info=DLWOrbitalRouteCatalog.GetLocationInfo(gameObject.scene.name);
                    if(panel.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text heading)heading.text=info.Title;
                    foreach(var entry in sectorTabs)entry.button.GetComponentInChildren<TMP_Text>(true).text=GameLocalization.Text(entry.key);
                    ShowTab(selectedTab);
                }
                if(slumsInformation && selectedTab==4 && neighboursState!=NeighbourState())ShowTab(4);
                int online = DLWOnlineWorldRuntime.SectorOnlineCount;
                population.text = online >= 0 ? online.ToString() : "—";
                RefreshResources();
                updatedQuests.Clear();
                uiRoot.GetComponent<DLWObjectNavigationRuntime>()?.CollectSectorQuests(updatedQuests);
                bool changed = quests.Count != updatedQuests.Count;
                for (int i = 0; !changed && i < quests.Count; i++)
                    changed = !quests[i].Equals(updatedQuests[i]);
                if (!changed)
                    return;
                quests.Clear();
                quests.AddRange(updatedQuests);
                if (selectedTab == 3) ShowTab(3);
            };
            refreshSectorInfo = () =>
            {
                string location = DLWOnlineWorldRuntime.CurrentLocationId;
                if (!string.IsNullOrEmpty(DLWOnlineCharacterRosterService.ActiveCharacterId))
                {
                    if (location == "16")
                        StartCoroutine(DLWOreTrainingService.Send("state", null, null, null, null, _ => { }));
                    if (location == "31")
                        StartCoroutine(DLWIceTrainingService.Send("state", null, null, null, null, _ => { }));
                    if (location == "33")
                        StartCoroutine(DLWAgrarianTrainingService.Send("state", null, null, null, null, _ => { }));
                    if (location == "16" || location == "31")
                        StartCoroutine(DLWGeologyService.Send("state", _ => { }));
                }
                if (reputation != null)
                {
                    reputation.text = GameLocalization.Text("dlw.slums.reputation") + " · —";
                    StartCoroutine(DLWMissingChildQuest.FetchSlumsReputation(value =>
                    {
                        if (reputation != null) reputation.text = value;
                    }));
                }
                ShowTab(slumsInformation ? 1 : 0);
                refreshSectorData();
            };
            infoPanel.SetActive(false);
        }

        private void ToggleInfo()
        {
            if (infoPanel == null)
                return;
            infoPanel.SetActive(!infoPanel.activeSelf);
            if (infoPanel.activeSelf)
            {
                refreshSectorInfo?.Invoke();
                infoPanel.transform.SetAsLastSibling();
                DLWCollapsibleHudColumns.NotifyGuideSectorOpened();
            }
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            if (name == "OrbitalTransitPrompt" || name == "LocationInfoDropdown")
                DLWPhoneHudStyle.GlassPanel(panel, 34f);
            return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject value = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            value.transform.SetParent(parent, false);
            Image image = value.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground,
            UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.82f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(6f, 3f), new Vector2(-6f, -3f));
            text.color = foreground;
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            return button;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWOrbitalTransitSystem : MonoBehaviour
    {
        private const float OpenDistance = 235f;
        private const float CloseDistance = 310f;
        private const float GrandGateOpenDistance = 720f;
        private const float GrandGateCloseDistance = 840f;
        private const float SideX = 5350f;
        private const float VerticalY = 3270f;
        private const float GrandGateEdgeInset = 500f;
        private const float SideSlotRange = 2100f;
        private const float HorizontalSlotRange = 3900f;

        private readonly List<TransitNode> nodes = new List<TransitNode>(10);
        private DLWPlayerCapsuleController capsuleController;
        private RectTransform playerCapsule;
        private string currentSceneName;
        private string currentEntryNode;
        private GameObject flightScreen;
        private TMP_Text flightCountdown;
        private Button arrivalConfirm;
        private bool arrivalConfirmed;
        private AudioSource flightAudio;
        private RectTransform flightLane;
        private readonly List<Image> flightTrail = new List<Image>();
        private readonly List<RectTransform> flightMeteors = new List<RectTransform>();
        private RectTransform flightCapsule;
        private DLWSlumsFlightWindow slumsFlightWindow;
        private GameObject prompt;
        private TMP_Text promptKicker;
        private TMP_Text promptTitle;
        private TMP_Text promptDescription;
        private TMP_Text promptAccessStatus;
        private Button promptConfirm;
        private TMP_Text promptConfirmLabel;
        private TMP_Text gateName, gateDestination, gateStatus, gateDescription, gateConfirmText;
        private GameLanguage gatePresentationLanguage;
        private Button gateConfirm;
        private TransitNode activeNode;
        private bool isTransitioning;
        private TransitNode globalNavigationNode;
        private bool globalNavigationStarted;
        private bool globalTransitRequested;
        private int globalNavigationRevision = -1;

        private sealed class TransitNode
        {
            internal RectTransform Ring;
            internal DLWTransitRingVisual Visual;
            internal DLWOrbitalRoute Route;
            internal DLWOrbitalLocationInfo Info;
            internal DLWTransitAccessDecision AccessDecision;
            internal DLWGateInfrastructureDamageable Damageable;
            internal readonly DLWGatePassageStateMachine Passage = new DLWGatePassageStateMachine();
            internal bool DenialNotified;
        }

        internal static void Create(RectTransform worldRoot, RectTransform uiRoot, string sceneName)
        {
            if (worldRoot == null || uiRoot == null || !DLWOrbitalRouteCatalog.IsAutomaticTransitScene(sceneName))
                return;
            if (worldRoot.GetComponent<DLWOrbitalTransitSystem>() != null)
                return;

            List<DLWOrbitalRoute> routes = DLWOrbitalRouteCatalog.GetRoutes(sceneName);
            if (routes.Count == 0)
                return;

            DLWPlayerCapsuleController capsule = worldRoot.GetComponentInChildren<DLWPlayerCapsuleController>(true);
            if (capsule == null)
                return;

            Button[] oldWorldButtons = worldRoot.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < oldWorldButtons.Length; i++)
            {
                if (oldWorldButtons[i].GetComponent<DLWImperialTeleportApproachMarker>() == null)
                    oldWorldButtons[i].gameObject.SetActive(false);
            }

            DLWOrbitalTransitSystem system = worldRoot.gameObject.AddComponent<DLWOrbitalTransitSystem>();
            system.capsuleController = capsule;
            system.playerCapsule = capsule.transform as RectTransform;
            system.currentSceneName = sceneName;
            string rememberedEntry = DLWTransitArrivalMemory.ResolveDestinationEntry(sceneName,
                PlayerPrefs.GetString(DynastyOrbitCatalog.SelectedEntryNodeKey, string.Empty));
            system.currentEntryNode = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sceneName, rememberedEntry);
            if (!string.Equals(system.currentEntryNode, rememberedEntry, StringComparison.Ordinal))
            {
                PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, system.currentEntryNode);
                PlayerPrefs.Save();
            }
            system.Build(worldRoot, uiRoot, routes);
        }

        private void Build(RectTransform worldRoot, RectTransform uiRoot, List<DLWOrbitalRoute> routes)
        {
            for (int i = 0; i < routes.Count; i++)
                BuildRing(worldRoot, NormalizeRingScale(routes[i]), i * 0.73f);
            ApplyArrivalSpawn();
            if (playerCapsule != null)
                playerCapsule.SetAsLastSibling();
            BuildPrompt(uiRoot);
        }

        private DLWOrbitalRoute NormalizeRingScale(DLWOrbitalRoute route)
        {
            // A local teleport platform is a distinct transit object. Rebuilding it
            // through the legacy six-argument constructor would silently clear
            // IsLocalPlatform and turn the platform back into an edge transit ring.
            if (route.IsLocalPlatform)
            {
                return new DLWOrbitalRoute(route.DestinationScene, route.Edge, route.Slot,
                    route.TitleOverride, route.DestinationEntryNode, false, true,
                    route.LocalPlatformPosition);
            }

            // Большие ворота временно отменены во всех локациях, включая защитный пояс.
            // Это также защищает от старых конфигураций, где флаг был сохранён как true.
            const bool useGrandGate = false;
            return new DLWOrbitalRoute(route.DestinationScene, route.Edge, route.Slot,
                route.TitleOverride, route.DestinationEntryNode, useGrandGate);
        }

        private void ApplyArrivalSpawn()
        {
            if (capsuleController == null || !DLWTransitArrivalMemory.TryConsume(currentSceneName,
                    out string sourceScene, out string sourceEntryNode, out DLWTransitEdge sourceEdge,
                    out bool hasSourceEdge))
                return;

            TransitNode fallback = null;
            TransitNode matched = null;
            for (int i = 0; i < nodes.Count; i++)
            {
                TransitNode node = nodes[i];
                if (!string.Equals(node.Route.DestinationScene, sourceScene, StringComparison.Ordinal))
                    continue;
                if (fallback == null)
                    fallback = node;
                if (!string.IsNullOrWhiteSpace(sourceEntryNode) &&
                    string.Equals(node.Route.DestinationEntryNode, sourceEntryNode, StringComparison.Ordinal))
                {
                    matched = node;
                    break;
                }
            }

            TransitNode arrival = matched ?? fallback;
            if (arrival == null)
            {
                if (hasSourceEdge)
                    capsuleController.SetInitialSpawnPosition(ResolveOneWayArrivalPosition(sourceEdge));
                DLWTransitArrivalMemory.Clear();
                return;
            }
            // Стандартный переход теперь является сплошной профильной планкой.
            // Запас 560 гарантированно ставит любой корабль с внутренней стороны,
            // вне визуала и физической границы перехода.
            float clearance = arrival.Route.IsGrandInnerGate ? 760f :
                arrival.Route.IsLocalPlatform ? 430f : 560f;
            Vector2 offset;
            switch (arrival.Route.Edge)
            {
                case DLWTransitEdge.Left: offset = Vector2.right * clearance; break;
                case DLWTransitEdge.Right: offset = Vector2.left * clearance; break;
                case DLWTransitEdge.Top: offset = Vector2.down * clearance; break;
                default: offset = Vector2.up * clearance; break;
            }
            capsuleController.SetInitialSpawnPosition(arrival.Ring.anchoredPosition + offset);
            DLWTransitArrivalMemory.Clear();
        }

        private Vector2 ResolveOneWayArrivalPosition(DLWTransitEdge sourceEdge)
        {
            Vector2 halfSize = DLWOrbitalSceneLayout.ResolveWorldHalfSize(transform as RectTransform);
            float side = Mathf.Max(4920f, halfSize.x - 1080f);
            float vertical = Mathf.Max(2840f, halfSize.y - 560f);
            switch (sourceEdge)
            {
                case DLWTransitEdge.Left: return new Vector2(side, 0f);
                case DLWTransitEdge.Right: return new Vector2(-side, 0f);
                case DLWTransitEdge.Top: return new Vector2(0f, -vertical);
                default: return new Vector2(0f, vertical);
            }
        }

        private void BuildRing(RectTransform worldRoot, DLWOrbitalRoute route, float phase)
        {
            bool frontView = route.Edge == DLWTransitEdge.Top || route.Edge == DLWTransitEdge.Bottom;
            Sprite sprite = route.IsLocalPlatform
                ? global::DownloadedResources.Load<Sprite>(DLWOrbitalSceneLayout.EngineeringLocalTransitPlatformResourcePath)
                : null;
            if (route.IsLocalPlatform && sprite == null) return;

            DLWOrbitalLocationInfo info = DLWOrbitalRouteCatalog.GetLocationInfo(route.DestinationScene, route.DestinationEntryNode);
            string transitObjectId = route.IsLocalPlatform
                ? "LocalTeleportPlatformTo_" + route.DestinationScene
                : "TransitTo_" + route.DestinationScene;
            RectTransform ring = new GameObject(transitObjectId, typeof(RectTransform)).GetComponent<RectTransform>();
            ring.SetParent(worldRoot, false);
            ring.anchorMin = new Vector2(0.5f, 0.5f);
            ring.anchorMax = new Vector2(0.5f, 0.5f);
            ring.pivot = new Vector2(0.5f, 0.5f);
            ring.anchoredPosition = ResolvePosition(worldRoot, route);
            ring.sizeDelta = route.IsLocalPlatform
                ? new Vector2(520f, 520f)
                : route.IsGrandInnerGate
                ? new Vector2(1060f, 1060f)
                : frontView ? new Vector2(238f, 150f) : new Vector2(150f, 238f);

            Graphic aura;
            Image body;
            DLWGateInfrastructureDamageable damageable = null;
            if (route.IsLocalPlatform)
            {
                Image platformAura = CreateImage(ring, "TeleportPlatformAura",
                    new Color(info.Accent.r, info.Accent.g, info.Accent.b, .18f));
                platformAura.sprite = sprite;
                platformAura.preserveAspect = true;
                platformAura.raycastTarget = false;
                Stretch(platformAura.rectTransform, new Vector2(-28f, -28f), new Vector2(28f, 28f));
                aura = platformAura;
                body = CreateImage(ring, "TeleportPlatformBody", Color.white);
                body.sprite = sprite;
                body.preserveAspect = true;
                body.raycastTarget = false;
                Stretch(body.rectTransform, Vector2.zero, Vector2.zero);
                // Reuse the current raster art only for the existing engineering local link.
                // Keep its local-platform route, 520-unit root, aura and activation behavior.
                bool engineeringLocalLink =
                    (currentSceneName == "DLW_CraftsmenDistrict" && route.DestinationScene == "DLW_EngineeringSector") ||
                    (currentSceneName == "DLW_EngineeringSector" && route.DestinationScene == "DLW_CraftsmenDistrict");
                if (engineeringLocalLink)
                    DLWImperialTeleportV13Art.Apply(ring, body, playerCapsule);
            }
            else
            {
                bool slums34 = currentEntryNode == "34" || currentSceneName == DynastyDistrictCatalog.SlumsScene;
                DLWThreeSectionGateVisual.Build(ring, frontView, slums34,
                    route.IsGrandInnerGate ? 1060f : 460f, out aura, out body);
            }

            bool universalGate = !route.IsLocalPlatform && DLWGlobalNavigationService.IsUniversalSector(
                worldRoot.gameObject.scene.name, currentEntryNode);
            string title = universalGate ? GameLocalization.Text("dlw.gate.universal.name") :
                DLWSectorNavigationText.Title(route.DestinationScene,route.DestinationEntryNode,string.IsNullOrWhiteSpace(route.TitleOverride) ? info.Title : route.TitleOverride);
            DLWNavigationTarget.Attach(ring, title,
                route.IsGrandInnerGate ? 680f : route.IsLocalPlatform ? 520f : 190f,
                universalGate ? GameLocalization.Text("dlw.gate.universal.description") : null);
            TMP_Text label = CreateText(ring, "TransitLabel", title, 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            bool labelAbove = !route.IsLocalPlatform && route.Edge == DLWTransitEdge.Bottom;
            label.rectTransform.anchorMin = new Vector2(0.5f, labelAbove ? 1f : 0f);
            label.rectTransform.anchorMax = label.rectTransform.anchorMin;
            label.rectTransform.pivot = new Vector2(0.5f, labelAbove ? 0f : 1f);
            label.rectTransform.anchoredPosition = new Vector2(0f, labelAbove ? 14f : -14f);
            label.fontSize = route.IsGrandInnerGate ? 18f : route.IsLocalPlatform ? 15f : 13f;
            label.rectTransform.sizeDelta = route.IsGrandInnerGate ? new Vector2(820f, 44f) :
                route.IsLocalPlatform ? new Vector2(620f, 42f) : new Vector2(330f, 36f);
            label.color = new Color(info.Accent.r, info.Accent.g, info.Accent.b, 0.88f);

            DLWTransitRingVisual visual = ring.gameObject.AddComponent<DLWTransitRingVisual>();
            visual.Configure(aura, body, info.Accent, phase);
            // Gate hulls and energy are animated by the shared three-section visual.
            if (route.IsLocalPlatform)
                ring.gameObject.AddComponent<DLWFloatingObjectMotion>().Configure(2f, .2f, phase);
            if (route.IsGrandInnerGate)
            {
                string gateEntry = route.DestinationScene == DynastyDistrictCatalog.GateScene
                    ? route.DestinationEntryNode
                    : currentEntryNode;
                damageable = ring.gameObject.AddComponent<DLWGateInfrastructureDamageable>();
                damageable.Configure(
                    (gateEntry == DynastyOrbitCatalog.NorthGateEntryId ? "DLW15N" : "DLW15") + ".Ring.Stabilizers",
                    1800f, 640f, body, aura);
            }
            nodes.Add(new TransitNode { Ring = ring, Visual = visual, Route = route, Info = info, Damageable = damageable });
        }

        private static Vector2 ResolvePosition(RectTransform worldRoot, DLWOrbitalRoute route)
        {
            if (route.IsLocalPlatform)
                return route.LocalPlatformPosition;
            Vector2 halfSize = DLWOrbitalSceneLayout.ResolveWorldHalfSize(worldRoot);
            float sideX = Mathf.Max(SideX, halfSize.x - 650f);
            float verticalEdge = Mathf.Max(VerticalY, halfSize.y - 130f);
            float verticalY = route.IsGrandInnerGate ? verticalEdge - GrandGateEdgeInset : verticalEdge;
            switch (route.Edge)
            {
                case DLWTransitEdge.Left: return new Vector2(-sideX, route.Slot * SideSlotRange);
                case DLWTransitEdge.Right: return new Vector2(sideX, route.Slot * SideSlotRange);
                case DLWTransitEdge.Top: return new Vector2(route.Slot * HorizontalSlotRange, verticalY);
                default: return new Vector2(route.Slot * HorizontalSlotRange, -verticalY);
            }
        }

        private void BuildPrompt(RectTransform uiRoot)
        {
            Image panel = CreatePanel(uiRoot, "OrbitalTransitPrompt", new Color(0.012f, 0.025f, 0.034f, 0.96f), new Color(0.2f, 0.88f, 1f, 0.82f));
            SetAnchors(panel.rectTransform, new Vector2(0.15f, 0.24f), new Vector2(0.85f, 0.83f));
            prompt = panel.gameObject;
            promptKicker = CreateText(panel.rectTransform, "Kicker", string.Empty, 34f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(promptKicker.rectTransform, new Vector2(0.04f, 0.84f), new Vector2(0.96f, 0.96f));
            promptTitle = CreateText(panel.rectTransform, "Destination", string.Empty, 46f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(promptTitle.rectTransform, new Vector2(0.04f, 0.67f), new Vector2(0.96f, 0.84f));
            promptTitle.color = new Color(0.94f, 0.91f, 0.84f, 1f);
            promptDescription = CreateText(panel.rectTransform, "Description", string.Empty, 38f, FontStyles.Normal, TextAlignmentOptions.Center);
            SetAnchors(promptDescription.rectTransform, new Vector2(0.06f, 0.34f), new Vector2(0.94f, 0.67f));
            promptDescription.color = new Color(0.72f, 0.8f, 0.84f, 1f);
            promptAccessStatus = CreateText(panel.rectTransform, "AccessStatus", string.Empty, 34f, FontStyles.Bold, TextAlignmentOptions.Center);
            SetAnchors(promptAccessStatus.rectTransform, new Vector2(0.06f, 0.24f), new Vector2(0.94f, 0.34f));
            promptConfirm = CreateButton(panel.rectTransform, "ConfirmTransit", GameLocalization.Text("dlw.gate.transit.confirm"), new Color(0.04f, 0.095f, 0.11f, 1f), new Color(0.2f, 0.88f, 1f, 1f), ConfirmTransit, 32f);
            SetAnchors(promptConfirm.image.rectTransform, new Vector2(0.20f, 0.035f), new Vector2(0.80f, 0.235f));
            promptConfirmLabel = promptConfirm.GetComponentInChildren<TMP_Text>(true);
            DLWObjectActionRuntime.Bind(prompt, promptConfirm, uiRoot,
                () => activeNode != null ? activeNode.Ring : null, GameLocalization.Text("dlw.gate.transit.title"));
            DLWObjectActionRuntime.BindInformationWindow(prompt, close => BuildGateInformation(uiRoot, close), RefreshGateInformation);
            prompt.SetActive(false);
        }

        private GameObject BuildGateInformation(RectTransform root, Action close)
        {
            bool sector34=currentSceneName=="DLW_ShadowsQuarter";
            if(sector34&&root.GetComponentInParent<Canvas>() is Canvas canvas)
                root=canvas.rootCanvas.transform as RectTransform??root;
            var panel = DLWObjectWindowUi.Frame(root, "GateInformationWindow",
                GameLocalization.Text("dlw.gate.transit.title"), () => close());
            DLWObjectWindowUi.CenterStationTitle(panel);
            if(sector34)
            {
                panel.gameObject.AddComponent<DLWSector34InformationFullscreen>();
                GatePageSurface(panel.GetComponent<Image>(),true);
                var heading=panel.Find("Title")?.GetComponent<TMP_Text>();
                if(heading!=null){GatePageText(heading,48);SetAnchors(heading.rectTransform,new Vector2(.045f,.865f),new Vector2(.84f,.97f));heading.alignment=TextAlignmentOptions.MidlineLeft;}
                if(panel.Find("CloseBounds/Close")?.GetComponent<Button>() is Button exit)
                {
                    GatePageSurface(exit.image,false);
                    if(exit.transform.parent is RectTransform bounds)SetAnchors(bounds,new Vector2(.91f,.865f),new Vector2(.975f,.97f));
                    if(exit.GetComponent<AspectRatioFitter>() is AspectRatioFitter aspect)aspect.enabled=false;
                    SetAnchors(exit.image.rectTransform,Vector2.zero,Vector2.one);
                    exit.transform.Find("ActionIcon")?.gameObject.SetActive(false);
                    foreach(TMP_Text label in exit.GetComponentsInChildren<TMP_Text>(true))label.gameObject.SetActive(false);
                    var glyph=new GameObject("GateCloseGlyph",typeof(RectTransform),typeof(CanvasRenderer),typeof(DLWSector34CloseGlyph)).GetComponent<DLWSector34CloseGlyph>();
                    glyph.transform.SetParent(exit.transform,false);glyph.rectTransform.anchorMin=glyph.rectTransform.anchorMax=new Vector2(.5f,.5f);
                    glyph.rectTransform.sizeDelta=new Vector2(40,40);glyph.color=new Color(.82f,.66f,.43f);glyph.raycastTarget=false;
                }
            }

            RectTransform route = Card("GateRoute", .58f, .83f);
            var arrow = DLWPhoneHudStyle.Icon(route, "enter", new Color(.47f,.83f,.94f), 58f, 0f);
            DLWMarketUi.SetAnchors(arrow.rectTransform, new Vector2(.467f,.30f), new Vector2(.533f,.68f));
            arrow.preserveAspect = true;
            arrow.raycastTarget = false;
            if(sector34)arrow.color=new Color(.82f,.66f,.43f);
            Caption(route, "GateCaption", "dlw.gate.transit.gate", .04f, .44f);
            Caption(route, "DestinationCaption", "dlw.gate.transit.destination", .56f, .96f);
            gateName = DLWObjectWindowUi.Label(route, "GateName", "", 43f, new Vector2(.04f,.16f), new Vector2(.44f,.60f));
            gateDestination = DLWObjectWindowUi.Label(route, "Destination", "", 43f, new Vector2(.56f,.16f), new Vector2(.96f,.60f));
            gateName.alignment = gateDestination.alignment = TextAlignmentOptions.Center;
            gateName.fontStyle = gateDestination.fontStyle = FontStyles.Bold;
            gateDestination.color = new Color(1f,.79f,.38f);

            RectTransform passage = Card("GatePassage", .27f, .55f);
            gateStatus = DLWObjectWindowUi.Label(passage, "AccessStatus", "", 34f,
                new Vector2(.06f,.62f), new Vector2(.94f,.90f));
            gateStatus.alignment = TextAlignmentOptions.Center;
            gateStatus.fontStyle = FontStyles.Bold;
            gateDescription = sector34 ? GateScrollableText(passage,"PassageDetails",34,new Vector2(.08f,.10f),new Vector2(.92f,.61f)) : DLWObjectWindowUi.Label(passage, "PassageDetails", "", 32f,
                new Vector2(.08f,.10f), new Vector2(.92f,.61f));
            gateDescription.alignment = TextAlignmentOptions.Center;
            gateDescription.textWrappingMode = TextWrappingModes.Normal;

            gateConfirm = DLWObjectWindowUi.Button(panel, "ConfirmTransit", "", ConfirmTransit,
                new Vector2(.29f,.075f), new Vector2(.71f,.215f));
            DLWPhoneHudStyle.StationButton(gateConfirm);
            gateConfirmText = gateConfirm.GetComponentInChildren<TMP_Text>(true);
            gateConfirmText.fontSizeMax = 42f;
            gateConfirmText.fontStyle = FontStyles.Bold;
            gateConfirmText.color = new Color(1f,.79f,.38f);
            if(sector34)
            {
                GatePageText(gateName,44);GatePageText(gateDestination,44);GatePageText(gateStatus,36);
                GatePageSurface(gateConfirm.image,false);GatePageText(gateConfirmText,40);
            }
            return panel.gameObject;

            RectTransform Card(string name, float bottom, float top)
            {
                var surface = DLWMarketUi.CreateImage(panel, name, Color.white);
                if(sector34)GatePageSurface(surface,true);else DLWPhoneHudStyle.GlassPanel(surface, 22f);
                surface.raycastTarget = false;
                DLWMarketUi.SetAnchors(surface.rectTransform, new Vector2(.065f,bottom), new Vector2(.935f,top));
                return surface.rectTransform;
            }

            void Caption(RectTransform target, string name, string key, float left, float right)
            {
                var caption = DLWObjectWindowUi.Label(target, name, GameLocalization.Text(key), 27f,
                    new Vector2(left,.63f), new Vector2(right,.88f));
                caption.alignment = TextAlignmentOptions.Center;
                caption.color = new Color(.57f,.76f,.83f);
                if(sector34)GatePageText(caption,30);
            }
        }

        private static void GatePageSurface(Image image,bool page)
        {
            image.transform.Find("GlassSurface")?.gameObject.SetActive(false);image.overrideSprite=null;
            image.sprite=page?null:global::DownloadedResources.Load<Sprite>("DynastyLegacy/UI/Sector34InformationV01/button");
            image.type=page?Image.Type.Simple:Image.Type.Sliced;
            image.color=page?new Color(.125f,.153f,.161f,1):Color.white;image.raycastTarget=true;
            foreach(Shadow edge in image.GetComponents<Shadow>())edge.enabled=false;
        }
        private static void GatePageText(TMP_Text text,float size)
        {
            DLWCharacterSelectionMenuSkin.ApplyFont(text);text.fontSize=text.fontSizeMax=size;text.fontSizeMin=size-6;
            text.enableAutoSizing=true;text.color=new Color(.90f,.85f,.76f);text.raycastTarget=false;
        }
        private static TMP_Text GateScrollableText(RectTransform parent,string name,float size,Vector2 min,Vector2 max)
        {
            var viewport=new GameObject(name+"Viewport",typeof(RectTransform),typeof(Image),typeof(RectMask2D),typeof(ScrollRect)).GetComponent<RectTransform>();
            viewport.SetParent(parent,false);SetAnchors(viewport,min,max);viewport.GetComponent<Image>().color=new Color(0,0,0,.01f);
            var text=DLWObjectWindowUi.Label(viewport,name,"",size,new Vector2(0,1),Vector2.one);GatePageText(text,size);
            text.enableAutoSizing=false;text.overflowMode=TextOverflowModes.Overflow;text.rectTransform.pivot=new Vector2(.5f,1);
            text.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            var scroll=viewport.GetComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=text.rectTransform;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;
            return text;
        }

        private void RefreshGateInformation()
        {
            if (gateConfirm == null) return;
            if(gatePresentationLanguage!=(AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian))RefreshActivePrompt();
            if(gateConfirm.transform.parent is RectTransform frame)
            {
                if(frame.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title)title.text=GameLocalization.Text("dlw.gate.transit.title");
                if(frame.Find("GateRoute/GateCaption")?.GetComponent<TMP_Text>() is TMP_Text gateCaption)gateCaption.text=GameLocalization.Text("dlw.gate.transit.gate");
                if(frame.Find("GateRoute/DestinationCaption")?.GetComponent<TMP_Text>() is TMP_Text destinationCaption)destinationCaption.text=GameLocalization.Text("dlw.gate.transit.destination");
            }
            gateName.text = DLWTransitGateText.Localize(promptKicker.text);
            gateName.color = currentSceneName=="DLW_ShadowsQuarter"?new Color(.82f,.66f,.43f):promptKicker.color;
            gateDestination.text = promptTitle.text;
            gateStatus.text = promptAccessStatus.text;
            gateStatus.color = promptAccessStatus.color;
            gateDescription.text = promptDescription.text;
            gateConfirmText.text = promptConfirmLabel.text;
            gateConfirm.gameObject.SetActive(promptConfirm.gameObject.activeSelf && DLWSpyContracts.AllowsObjectAction(activeNode?.Ring));
            gateConfirm.interactable = promptConfirm.interactable;
        }

        private void Update()
        {
            if (playerCapsule == null || nodes.Count == 0 || isTransitioning)
                return;

            if (DLWOnlineWorldRuntime.IsObservingContract)
            {
                SetActiveNode(null);
                return;
            }

            if (activeNode != null && activeNode.Damageable != null && activeNode.Damageable.IsDestroyed &&
                activeNode.AccessDecision.IsAllowed)
            {
                activeNode.AccessDecision = CreateOfflineGateDecision();
                activeNode.Passage.ApplyDecision(in activeNode.AccessDecision);
                RefreshActivePrompt();
            }
            if (activeNode != null && activeNode.Passage.Tick(Time.unscaledTime))
                RefreshActivePrompt();

            TransitNode nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                float distance = Vector2.Distance(playerCapsule.anchoredPosition, nodes[i].Ring.anchoredPosition);
                if (distance < nearestDistance)
                {
                    nearest = nodes[i];
                    nearestDistance = distance;
                }
            }

            if (activeNode != null)
            {
                float activeDistance = Vector2.Distance(playerCapsule.anchoredPosition, activeNode.Ring.anchoredPosition);
                float activeCloseDistance = activeNode.Route.IsGrandInnerGate ? GrandGateCloseDistance : CloseDistance;
                float nearestOpenDistance = nearest != null && nearest.Route.IsGrandInnerGate
                    ? GrandGateOpenDistance
                    : OpenDistance;
                if (activeDistance <= activeCloseDistance && nearestDistance > nearestOpenDistance)
                {
                    UpdateGlobalNavigation();
                    return;
                }
            }
            float openDistance = nearest != null && nearest.Route.IsGrandInnerGate
                ? GrandGateOpenDistance
                : OpenDistance;
            SetActiveNode(nearestDistance <= openDistance ? nearest : null);
            UpdateGlobalNavigation();
        }

        private void UpdateGlobalNavigation()
        {
            if (isTransitioning || capsuleController == null)
                return;
            if (globalNavigationRevision != DLWGlobalNavigationService.Revision)
            {
                globalNavigationRevision = DLWGlobalNavigationService.Revision;
                globalNavigationNode = null;
                globalNavigationStarted = false;
                globalTransitRequested = false;
            }
            if (DLWGlobalNavigationService.IsMapOpen)
                return;
            if (!DLWGlobalNavigationService.IsActive)
            {
                globalNavigationNode = null;
                globalNavigationStarted = false;
                globalTransitRequested = false;
                return;
            }

            if (!DLWGlobalNavigationService.TryGetNextHop(currentSceneName, currentEntryNode,
                    out DLWOrbitalRoute nextHop, out _, out string routeError))
            {
                globalNavigationNode = null;
                globalNavigationStarted = false;
                globalTransitRequested = false;
                if (!string.IsNullOrWhiteSpace(routeError))
                    Debug.LogWarning("[DynastyLegacy] Global navigation stopped: " + routeError);
                return;
            }

            bool universal = DLWGlobalNavigationService.IsTimedPassage;
            if (globalNavigationNode == null || (universal ? !IsUniversalGate(globalNavigationNode) :
                !RoutesMatch(globalNavigationNode.Route, nextHop)))
            {
                globalNavigationNode = universal ? FindNearestUniversalGate() : FindTransitNode(nextHop);
                globalNavigationStarted = false;
                globalTransitRequested = false;
                if (globalNavigationNode == null)
                {
                    DLWGlobalNavigationService.Cancel("Нужный переход отсутствует в текущей локации.");
                    return;
                }
            }

            if (activeNode == globalNavigationNode)
            {
                if (activeNode.Passage.State == DLWGatePassageState.Denied ||
                    !activeNode.AccessDecision.IsAllowed)
                {
                    DLWGlobalNavigationService.Cancel(activeNode.AccessDecision.Message);
                    return;
                }
                if (activeNode.Passage.State == DLWGatePassageState.Allowed && !globalTransitRequested)
                {
                    globalTransitRequested = true;
                    ConfirmTransit();
                }
                return;
            }

            if (globalNavigationStarted && !capsuleController.IsAutoNavigating)
            {
                DLWGlobalNavigationService.Cancel("Глобальный автопилот отменён ручным управлением.");
                globalNavigationNode = null;
                globalNavigationStarted = false;
                return;
            }
            if (!capsuleController.IsAutoNavigating)
            {
                string title = string.IsNullOrWhiteSpace(globalNavigationNode.Route.TitleOverride)
                    ? globalNavigationNode.Info.Title
                    : globalNavigationNode.Route.TitleOverride;
                title=DLWSectorNavigationText.Title(globalNavigationNode.Route.DestinationScene,globalNavigationNode.Route.DestinationEntryNode,title);
                float stopDistance = globalNavigationNode.Route.IsGrandInnerGate
                    ? GrandGateOpenDistance - 45f
                    : OpenDistance - 45f;
                globalNavigationStarted = capsuleController.NavigateTo(globalNavigationNode.Ring,
                    title, stopDistance);
            }
        }

        private static bool IsUniversalGate(TransitNode node) => !node.Route.IsLocalPlatform &&
            (node.Damageable == null || !node.Damageable.IsDestroyed);

        private TransitNode FindNearestUniversalGate()
        {
            if (playerCapsule == null) return null;
            TransitNode closest = null;
            float distance = float.PositiveInfinity;
            foreach (var node in nodes)
            {
                if (!IsUniversalGate(node)) continue;
                float squared = (node.Ring.anchoredPosition - playerCapsule.anchoredPosition).sqrMagnitude;
                if (squared >= distance) continue;
                distance = squared;
                closest = node;
            }
            return closest;
        }

        private DLWTransitAccessDecision EvaluateGateAccess(TransitNode node)
        {
            if (node.Damageable != null && node.Damageable.IsDestroyed) return CreateOfflineGateDecision();
            if (node == globalNavigationNode && IsUniversalGate(node) && DLWGlobalNavigationService.IsTimedPassage &&
                DLWGlobalNavigationService.TryPlanRoute(currentSceneName, currentEntryNode,
                    DLWGlobalNavigationService.TargetScene, DLWGlobalNavigationService.TargetEntry, out var path, out _) &&
                path.Count > 0)
                return new DLWTransitAccessDecision(true, GameLocalization.Text("dlw.gate.transit.confirm"), string.Empty);
            return DLWImperialTransitAccess.Evaluate(currentSceneName, currentEntryNode,
                node.Route.DestinationScene, node.Route.DestinationEntryNode);
        }

        private TransitNode FindTransitNode(DLWOrbitalRoute route)
        {
            for (int i = 0; i < nodes.Count; i++)
                if (RoutesMatch(nodes[i].Route, route))
                    return nodes[i];
            return null;
        }

        private static bool RoutesMatch(DLWOrbitalRoute left, DLWOrbitalRoute right)
        {
            return string.Equals(left.DestinationScene, right.DestinationScene, StringComparison.Ordinal) &&
                   string.Equals(left.DestinationEntryNode ?? string.Empty,
                       right.DestinationEntryNode ?? string.Empty, StringComparison.Ordinal);
        }

        private void SetActiveNode(TransitNode node)
        {
            if (activeNode == node)
                return;
            if (activeNode != null)
            {
                activeNode.Visual.SetActivated(false);
                activeNode.Passage.Reset();
                activeNode.DenialNotified = false;
            }
            activeNode = node;
            for (int i = 0; i < nodes.Count; i++)
                nodes[i].Visual.SetSelected(nodes[i] == activeNode);

            if (activeNode == null)
            {
                prompt.SetActive(false);
                return;
            }

            string title = DLWSectorNavigationText.Title(activeNode.Route.DestinationScene,activeNode.Route.DestinationEntryNode,string.IsNullOrWhiteSpace(activeNode.Route.TitleOverride) ? activeNode.Info.Title : activeNode.Route.TitleOverride);
            promptKicker.text = DLWTransitGateText.Localize(activeNode.Info.Subtitle);
            promptKicker.color = activeNode.Info.Accent;
            promptTitle.text = title;
            activeNode.AccessDecision = EvaluateGateAccess(activeNode);
            if (activeNode.Damageable != null && activeNode.Damageable.IsDestroyed)
                activeNode.AccessDecision = CreateOfflineGateDecision();
            DLWImperialCheckpoint checkpoint = DLWImperialTransitAccess.ResolveCheckpoint(currentSceneName,
                currentEntryNode, activeNode.Route.DestinationScene, activeNode.Route.DestinationEntryNode);
            if (checkpoint != DLWImperialCheckpoint.None)
            {
                activeNode.Passage.BeginScan(in activeNode.AccessDecision, Time.unscaledTime);
                capsuleController?.HoldPosition();
            }
            else
                activeNode.Passage.ApplyDecision(in activeNode.AccessDecision);
            RefreshActivePrompt();
            ColorBlock colors = promptConfirm.colors;
            colors.normalColor = Color.white;
            promptConfirm.colors = colors;
            prompt.SetActive(true);
        }

        private void RefreshActivePrompt()
        {
            if (activeNode == null)
                return;

            // Resolve presentation by IDs again: the node may have been created in another UI language.
            gatePresentationLanguage=AppSettings.I!=null?AppSettings.I.Language:GameLanguage.Russian;
            DLWOrbitalLocationInfo displayInfo=DLWOrbitalRouteCatalog.GetLocationInfo(activeNode.Route.DestinationScene,activeNode.Route.DestinationEntryNode);
            promptTitle.text=DLWSectorNavigationText.Title(activeNode.Route.DestinationScene,activeNode.Route.DestinationEntryNode,string.IsNullOrWhiteSpace(activeNode.Route.TitleOverride)?displayInfo.Title:activeNode.Route.TitleOverride);
            promptKicker.text=displayInfo.Subtitle;

            DLWGatePassageState state = activeNode.Passage.State;
            if (state == DLWGatePassageState.Scanning)
            {
                promptDescription.text = GameLocalization.Text("dlw.gate.transit.scan_description");
                promptAccessStatus.text = GameLocalization.Text("dlw.gate.transit.scanning");
                promptAccessStatus.color = currentSceneName=="DLW_ShadowsQuarter" ? new Color(.86f,.69f,.44f) : new Color(0.35f, 0.82f, 1f, 1f);
                promptConfirm.gameObject.SetActive(false);
                return;
            }

            bool allowed = activeNode.AccessDecision.IsAllowed;
            promptDescription.text = DLWTransitGateText.Localize(allowed ? displayInfo.Description : activeNode.AccessDecision.Message);
            promptAccessStatus.text = DLWTransitGateText.Localize(activeNode.AccessDecision.Status);
            promptAccessStatus.color = allowed
                ? new Color(0.35f, 0.95f, 0.68f, 1f)
                : new Color(1f, 0.38f, 0.3f, 1f);
            promptConfirm.gameObject.SetActive(allowed && state == DLWGatePassageState.Allowed);
            if (promptConfirmLabel != null)
            {
                bool entersEmpire = DLWImperialTransitAccess.IsEnteringInnerEmpire(currentSceneName, currentEntryNode,
                    activeNode.Route.DestinationScene, activeNode.Route.DestinationEntryNode);
                promptConfirmLabel.text = GameLocalization.Text(entersEmpire ? "dlw.gate.transit.enter_empire" : "dlw.gate.transit.confirm");
            }

            if (!allowed && !activeNode.DenialNotified)
            {
                activeNode.DenialNotified = true;
                DLWImperialCheckpoint checkpoint = DLWImperialTransitAccess.ResolveCheckpoint(currentSceneName,
                    currentEntryNode, activeNode.Route.DestinationScene, activeNode.Route.DestinationEntryNode);
                DLWImperialTransitAccess.NotifyDenied(checkpoint, in activeNode.AccessDecision);
                DLWGateChronicle.RecordDenied(checkpoint, in activeNode.AccessDecision);
            }
        }

        private void ConfirmTransit()
        {
            if (activeNode == null || isTransitioning ||
                activeNode.Passage.State != DLWGatePassageState.Allowed)
                return;
            if (!DLWMissingChildQuest.EscortReady(capsuleController))
            {
                promptDescription.text = DLWTransitGateText.Localize("Подождите, пока капсула Лины подлетит к кольцу.");
                return;
            }
            activeNode.AccessDecision = EvaluateGateAccess(activeNode);
            if (activeNode.Damageable != null && activeNode.Damageable.IsDestroyed)
                activeNode.AccessDecision = CreateOfflineGateDecision();
            if (!activeNode.AccessDecision.IsAllowed)
            {
                DLWImperialCheckpoint checkpoint = DLWImperialTransitAccess.ResolveCheckpoint(currentSceneName,
                    currentEntryNode, activeNode.Route.DestinationScene, activeNode.Route.DestinationEntryNode);
                DLWImperialTransitAccess.NotifyDenied(checkpoint, in activeNode.AccessDecision);
                DLWGateChronicle.RecordDenied(checkpoint, in activeNode.AccessDecision);
                SetActiveNode(null);
                return;
            }
            StartCoroutine(CompleteTransit(activeNode));
        }

        private void ShowFlightScreen(string destinationScene, string destinationEntry)
        {
            const string slums34Scene = "DLW_ShadowsQuarter";
            bool slumsRoute = string.Equals(currentSceneName, slums34Scene, StringComparison.Ordinal) ||
                string.Equals(destinationScene, slums34Scene, StringComparison.Ordinal);
            if (!slumsRoute)
            {
                ShowGenericFlightScreen();
                return;
            }

            if (flightScreen != null) return;
            Canvas canvas = prompt.GetComponentInParent<Canvas>().rootCanvas;
            DLWOrbitalLocationInfo sourceInfo = DLWOrbitalRouteCatalog.GetLocationInfo(currentSceneName, currentEntryNode);
            DLWOrbitalLocationInfo destinationInfo = DLWOrbitalRouteCatalog.GetLocationInfo(destinationScene, destinationEntry);
            slumsFlightWindow = DLWSlumsFlightWindow.Build(canvas, sourceInfo.Title,
                destinationInfo.Title, () => arrivalConfirmed = true);
            if (slumsFlightWindow == null)
            {
                ShowGenericFlightScreen();
                return;
            }

            flightScreen = slumsFlightWindow.Root;
            flightCountdown = slumsFlightWindow.Countdown;
            arrivalConfirm = slumsFlightWindow.ArrivalButton;
            flightTrail.Clear();
            flightMeteors.Clear();
            flightLane = null;
            flightCapsule = null;
            StartFlightAudio();
        }

        private void ShowGenericFlightScreen()
        {
            if (flightScreen != null) return;
            var canvas = prompt.GetComponentInParent<Canvas>().rootCanvas;
            var backdrop = new GameObject("UniversalFlightScreen", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            backdrop.transform.SetParent(canvas.transform, false);
            DLWMarketUi.SetAnchors(backdrop.rectTransform, Vector2.zero, Vector2.one);
            backdrop.color = Color.black;
            flightScreen = backdrop.gameObject;
            var overlay = flightScreen.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = short.MaxValue;
            flightScreen.AddComponent<GraphicRaycaster>();
            DLWGameplayModalGuard.Attach(flightScreen);
            var tablet = new GameObject("FlightTablet", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            tablet.transform.SetParent(backdrop.transform, false);
            DLWMarketUi.SetAnchors(tablet.rectTransform, new Vector2(.025f,.025f), new Vector2(.975f,.975f));
            tablet.texture = global::DownloadedResources.Load<Texture2D>("DynastyLegacy/dlw_main_menu_tablet_v1");
            tablet.raycastTarget = false;
            var aspect = tablet.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = tablet.texture != null ? (float)tablet.texture.width / tablet.texture.height : 16f / 9f;
            var window = new GameObject("FlightHint", typeof(RectTransform)).GetComponent<RectTransform>();
            window.SetParent(tablet.transform, false);
            DLWMarketUi.SetAnchors(window, new Vector2(.045f,.09f), new Vector2(.955f,.91f));
            var heading = DLWObjectWindowUi.Label(window, "Title", GameLocalization.Text("dlw.flight.title"),
                36f, new Vector2(.08f,.87f), new Vector2(.92f,.99f));
            heading.alignment = TextAlignmentOptions.Center;
            var intro = DLWObjectWindowUi.Label(window, "HintTitle", GameLocalization.Text("dlw.flight.quest_icons"),
                37f, new Vector2(.06f,.76f), new Vector2(.94f,.86f));
            intro.alignment = TextAlignmentOptions.Center;
            intro.color = new Color(1f,.79f,.43f);
            AddHint("quest-available", "dlw.flight.new", "dlw.flight.new_text", 0);
            AddHint("quest-active", "dlw.flight.active", "dlw.flight.active_text", 1);
            AddHint("work-available", "dlw.flight.work", "dlw.flight.work_text", 2);
            AddHint("enter", "dlw.flight.enter", "dlw.flight.enter_text", 3);
            AddHint("info", "dlw.flight.info", "dlw.flight.info_text", 4);
            AddHint("quest", "dlw.flight.journal", "dlw.flight.journal_text", 5);
            flightCountdown = DLWObjectWindowUi.Label(window, "Countdown", "", 30f,
                new Vector2(.08f,.04f), new Vector2(.92f,.15f));
            flightCountdown.alignment = TextAlignmentOptions.Center;
            flightLane = new GameObject("FlightLane", typeof(RectTransform), typeof(Image), typeof(RectMask2D)).GetComponent<RectTransform>();
            flightLane.SetParent(window, false);
            DLWMarketUi.SetAnchors(flightLane, new Vector2(.045f,.025f), new Vector2(.79f,.205f));
            flightLane.GetComponent<Image>().color = new Color(.003f,.012f,.026f,.9f);
            flightTrail.Clear();
            flightMeteors.Clear();
            for (int i = 0; i < 22; i++)
            {
                var trail = new GameObject("Exhaust", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                trail.transform.SetParent(flightLane, false);
                trail.raycastTarget = false;
                trail.rectTransform.anchorMin = trail.rectTransform.anchorMax = new Vector2(.30f,.5f);
                flightTrail.Add(trail);
            }
            for (int i = 0; i < 4; i++)
            {
                var meteor = new GameObject("Meteor", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                meteor.transform.SetParent(flightLane, false);
                meteor.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_geology_meteorite_0" + (i % 3 + 1) + "_v1");
                meteor.preserveAspect = true;
                meteor.raycastTarget = false;
                meteor.rectTransform.anchorMin = meteor.rectTransform.anchorMax = Vector2.zero;
                meteor.rectTransform.sizeDelta = Vector2.one * (22f + i * 8f);
                flightMeteors.Add(meteor.rectTransform);
            }
            var capsule = new GameObject("FlightVessel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            capsule.transform.SetParent(flightLane, false);
            capsule.sprite = capsuleController != null ? capsuleController.CurrentVesselSprite : null;
            if (capsule.sprite == null)
                capsule.sprite = global::DownloadedResources.Load<Sprite>("DynastyLegacy/dlw_player_emergency_capsule_v2");
            capsule.preserveAspect = true;
            capsule.raycastTarget = false;
            flightCapsule = capsule.rectTransform;
            flightCapsule.anchorMin = flightCapsule.anchorMax = new Vector2(.30f,.5f);
            flightCapsule.sizeDelta = new Vector2(118f,118f);
            flightCapsule.localRotation = Quaternion.Euler(0f,0f,-90f);
            DLWMarketUi.SetAnchors(flightCountdown.rectTransform, new Vector2(.81f,.045f), new Vector2(.96f,.17f));
            StartFlightAudio();
            arrivalConfirm = DLWObjectWindowUi.Button(window, "ConfirmArrival",
                GameLocalization.Text("dlw.flight.arrive"), () => arrivalConfirmed = true,
                new Vector2(.52f,.04f), new Vector2(.94f,.17f));
            DLWPhoneHudStyle.StationButton(arrivalConfirm);
            arrivalConfirm.gameObject.SetActive(false);

            void AddHint(string iconKey, string titleKey, string textKey, int index)
            {
                int column = index % 3;
                int row = index / 3;
                float left = .045f + column * .31f;
                float bottom = .49f - row * .265f;
                var card = new GameObject("Hint_" + iconKey, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                card.transform.SetParent(window, false);
                DLWMarketUi.SetAnchors(card.rectTransform, new Vector2(left,bottom), new Vector2(left + .29f,bottom + .235f));
                DLWPhoneHudStyle.GlassPanel(card, 18f);
                var icon = DLWPhoneHudStyle.Icon(card.rectTransform, iconKey,
                    index < 3 ? new Color(1f,.79f,.43f) : new Color(.38f,.85f,.98f), 100f, 0f);
                DLWMarketUi.SetAnchors(icon.rectTransform, new Vector2(.055f,.22f), new Vector2(.25f,.80f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var title = DLWObjectWindowUi.Label(card.transform, "Heading", GameLocalization.Text(titleKey),
                    34f, new Vector2(.30f,.56f), new Vector2(.96f,.95f));
                title.color = new Color(1f,.81f,.50f);
                title.fontStyle = FontStyles.Bold;
                var copy = DLWObjectWindowUi.Label(card.transform, "Meaning", GameLocalization.Text(textKey),
                    29f, new Vector2(.30f,.08f), new Vector2(.96f,.56f));
                copy.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private void StartFlightAudio()
        {
            flightAudio = flightScreen.AddComponent<AudioSource>();
            flightAudio.playOnAwake = false;
            flightAudio.spatialBlend = 0f;
            flightAudio.loop = true;
            flightAudio.clip = global::DownloadedResources.Load<AudioClip>("DynastyLegacy/Audio/ShipEngineLoop");
            flightAudio.volume = .12f;
            flightAudio.mute = AppSettings.I != null && !AppSettings.I.SoundEnabled;
            AppSettings.OnSoundChanged += SetFlightSound;
            flightAudio.Play();
            PlayFlightCue("DynastyLegacy/Audio/StationAirlock", .40f);
        }

        private void OnDestroy() => AppSettings.OnSoundChanged -= SetFlightSound;

        private void AnimateFlightLane(float elapsed)
        {
            float width = flightLane.rect.width;
            float height = flightLane.rect.height;
            float dodge = Mathf.Sin(elapsed * 1.8f) * height * .17f;
            flightCapsule.anchoredPosition = new Vector2(0f,dodge);
            flightCapsule.localRotation = Quaternion.Euler(0f,0f,-90f + Mathf.Cos(elapsed * 1.8f) * 8f);
            for (int i = 0; i < flightTrail.Count; i++)
            {
                float age = i / (float)flightTrail.Count;
                var trail = flightTrail[i];
                trail.rectTransform.anchoredPosition = new Vector2(-43f - i * 9f,
                    Mathf.Sin((elapsed - i * .035f) * 1.8f) * height * .17f);
                trail.rectTransform.sizeDelta = new Vector2(16f, Mathf.Lerp(14f,2f,age));
                trail.color = new Color(.28f + .6f * (1f-age),.75f,.98f,(1f-age) * .65f);
            }
            for (int i = 0; i < flightMeteors.Count; i++)
            {
                float phase = Mathf.Repeat(elapsed * (.13f + i * .018f) + i * .27f,1f);
                float x = width * (1.1f - phase * 1.3f);
                // Obstacles cross outside the vessel's maneuvering corridor.
                float y = height * (i % 2 == 0 ? .10f : .90f);
                flightMeteors[i].anchoredPosition = new Vector2(x,y);
                flightMeteors[i].localRotation = Quaternion.Euler(0f,0f,elapsed * (17f + i * 11f));
            }
        }

        private void SetFlightSound(bool enabled)
        {
            if (flightAudio != null) flightAudio.mute = !enabled;
        }

        private void PlayFlightCue(string path, float volume)
        {
            if (flightAudio == null) return;
            var clip = global::DownloadedResources.Load<AudioClip>(path);
            if (clip != null) flightAudio.PlayOneShot(clip, volume);
        }

        private void HideFlightScreen()
        {
            if (flightScreen == null) return;
            AppSettings.OnSoundChanged -= SetFlightSound;
            flightScreen.SetActive(false);
            Destroy(flightScreen);
            flightScreen = null;
            slumsFlightWindow = null;
        }

        private IEnumerator CompleteTransit(TransitNode node)
        {
            isTransitioning = true;
            node.Passage.BeginActivation();
            node.Visual.SetActivated(true);
            capsuleController?.SetMovementLocked(true);
            promptAccessStatus.text = GameLocalization.Text("dlw.gate.transit.preparing");
            promptAccessStatus.color = new Color(.39f,.85f,.98f);
            promptDescription.text = GameLocalization.Text("dlw.gate.transit.preparing_description");
            promptConfirm.gameObject.SetActive(false);

            float activationEnd = Time.unscaledTime + 0.8f;
            while (Time.unscaledTime < activationEnd)
                yield return null;

            if (node.Damageable != null && node.Damageable.IsDestroyed)
            {
                node.AccessDecision = CreateOfflineGateDecision();
                node.Passage.ApplyDecision(in node.AccessDecision);
                node.Visual.SetActivated(false);
                capsuleController?.SetMovementLocked(false);
                isTransitioning = false;
                RefreshActivePrompt();
                yield break;
            }

            string passageTarget = null;
            string passageEntry = null;
            if (globalTransitRequested && DLWGlobalNavigationService.IsTimedPassage &&
                DLWGlobalNavigationService.TryPlanRoute(currentSceneName, currentEntryNode,
                    DLWGlobalNavigationService.TargetScene, DLWGlobalNavigationService.TargetEntry,
                    out var trip, out _) && trip.Count > 0 && node == globalNavigationNode && IsUniversalGate(node))
            {
                passageTarget = DLWGlobalNavigationService.TargetScene;
                passageEntry = DLWGlobalNavigationService.TargetEntry;
                ShowFlightScreen(passageTarget, passageEntry);
                float flightDuration = DLWGlobalNavigationService.PassageSeconds(trip.Count);
                float arrival = Time.unscaledTime + flightDuration;
                while (Time.unscaledTime < arrival)
                {
                    if (node.Damageable != null && node.Damageable.IsDestroyed) break;
                    int seconds = Mathf.Max(0, Mathf.CeilToInt(arrival - Time.unscaledTime));
                    flightCountdown.text = $"{seconds / 60:00}:{seconds % 60:00}";
                    float flightElapsed = flightDuration - (arrival - Time.unscaledTime);
                    if (slumsFlightWindow != null)
                        slumsFlightWindow.SetProgress(flightDuration > 0f ? flightElapsed / flightDuration : 1f);
                    else
                        AnimateFlightLane(flightElapsed);
                    yield return null;
                }

                if (slumsFlightWindow == null)
                    flightLane.gameObject.SetActive(false);
                PlayFlightCue("DynastyLegacy/forquests", .35f);
                arrivalConfirmed = false;
                arrivalConfirm.gameObject.SetActive(true);
                if (slumsFlightWindow != null)
                    slumsFlightWindow.SetArrivalMode();
                else
                    DLWMarketUi.SetAnchors(flightCountdown.rectTransform, new Vector2(.04f,.04f), new Vector2(.48f,.17f));
                float releaseAt = Time.unscaledTime + 30f;
                while (!arrivalConfirmed && Time.unscaledTime < releaseAt)
                {
                    if (!DLWGlobalNavigationService.IsTimedPassage ||
                        (node.Damageable != null && node.Damageable.IsDestroyed)) break;
                    flightCountdown.text = GameLocalization.Format("dlw.flight.arrival_timeout",
                        Mathf.CeilToInt(releaseAt - Time.unscaledTime));
                    yield return null;
                }
                arrivalConfirm.interactable = false;

                if (!DLWGlobalNavigationService.IsTimedPassage ||
                    passageTarget != DLWGlobalNavigationService.TargetScene ||
                    passageEntry != DLWGlobalNavigationService.TargetEntry ||
                    (node.Damageable != null && node.Damageable.IsDestroyed) ||
                    !DLWGlobalNavigationService.TryPlanRoute(currentSceneName, currentEntryNode,
                        passageTarget, passageEntry, out var confirmed, out _) ||
                    confirmed.Count == 0 || !IsUniversalGate(node) ||
                    confirmed.Count != trip.Count)
                {
                    HideFlightScreen();
                    DLWGlobalNavigationService.Cancel(GameLocalization.Text("dlw.atlas.route_interrupted"));
                    node.Visual.SetActivated(false);
                    capsuleController?.SetMovementLocked(false);
                    isTransitioning = false;
                    RefreshActivePrompt();
                    yield break;
                }
            }

            node.Passage.BeginTransit();
            promptAccessStatus.text = GameLocalization.Text("dlw.gate.transit.active");
            Vector2 start = playerCapsule != null ? playerCapsule.anchoredPosition : node.Ring.anchoredPosition;
            Vector2 outward;
            switch (node.Route.Edge)
            {
                case DLWTransitEdge.Left: outward = Vector2.left; break;
                case DLWTransitEdge.Right: outward = Vector2.right; break;
                case DLWTransitEdge.Top: outward = Vector2.up; break;
                default: outward = Vector2.down; break;
            }
            // Капсула подходит только к безопасной внутренней стороне кольца. Сам перенос
            // выполняет пространственный коридор во время затемнения — transform никогда
            // не протаскивается сквозь физическую металлическую раму.
            float halfExtent = (node.Route.Edge == DLWTransitEdge.Left || node.Route.Edge == DLWTransitEdge.Right)
                ? node.Ring.sizeDelta.x * 0.5f
                : node.Ring.sizeDelta.y * 0.5f;
            float inwardClearance = halfExtent + (node.Route.IsGrandInnerGate ? 120f : 70f);
            float outwardOffset = Vector2.Dot(start - node.Ring.anchoredPosition, outward);
            float collisionThickness = node.Route.IsGrandInnerGate ? 220f : 30f;
            float apertureHalfExtent = Mathf.Max(0f, halfExtent - collisionThickness);
            bool alreadyInsideAperture = Mathf.Abs(outwardOffset) < apertureHalfExtent;
            float approachSide = outwardOffset >= 0f ? 1f : -1f;
            float safeOffset = approachSide * inwardClearance;
            Vector2 retreat = node.Route.IsLocalPlatform ? start :
                alreadyInsideAperture ? start : start + outward * (safeOffset - outwardOffset);
            Vector2 staging = node.Route.IsLocalPlatform ? node.Ring.anchoredPosition :
                alreadyInsideAperture ? start : node.Ring.anchoredPosition + outward * safeOffset;
            float moveStarted = Time.unscaledTime;
            const float retreatSeconds = 0.22f;
            const float alignmentSeconds = 0.28f;
            const float fadeSeconds = 0.38f;
            const float moveSeconds = retreatSeconds + alignmentSeconds + fadeSeconds;
            CanvasGroup capsuleGroup = playerCapsule != null ? playerCapsule.GetComponent<CanvasGroup>() : null;
            if (playerCapsule != null && capsuleGroup == null)
                capsuleGroup = playerCapsule.gameObject.AddComponent<CanvasGroup>();
            while (Time.unscaledTime - moveStarted < moveSeconds)
            {
                float elapsed = Time.unscaledTime - moveStarted;
                Vector2 position;
                if (elapsed < retreatSeconds)
                    position = Vector2.Lerp(start, retreat, Smooth01(elapsed / retreatSeconds));
                else if (elapsed < retreatSeconds + alignmentSeconds)
                    position = Vector2.Lerp(retreat, staging,
                        Smooth01((elapsed - retreatSeconds) / alignmentSeconds));
                else
                {
                    position = staging;
                    if (capsuleGroup != null)
                        capsuleGroup.alpha = 1f - Smooth01((elapsed - retreatSeconds - alignmentSeconds) / fadeSeconds);
                }
                if (playerCapsule != null)
                    playerCapsule.anchoredPosition = position;
                yield return null;
            }

            LoadTransitDestination(node, passageTarget, passageEntry);
            if (!isTransitioning) HideFlightScreen();
        }

        private static float Smooth01(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        private void LoadTransitDestination(TransitNode node, string passageTarget, string passageEntry)
        {
            string sceneName = passageTarget ?? node.Route.DestinationScene;
            string destinationEntry = passageEntry ?? node.Route.DestinationEntryNode;
            if (node.Damageable != null && node.Damageable.IsDestroyed)
            {
                node.AccessDecision = CreateOfflineGateDecision();
                node.Passage.ApplyDecision(in node.AccessDecision);
                capsuleController?.SetMovementLocked(false);
                CanvasGroup interruptedCapsuleGroup = playerCapsule != null ? playerCapsule.GetComponent<CanvasGroup>() : null;
                if (interruptedCapsuleGroup != null)
                    interruptedCapsuleGroup.alpha = 1f;
                node.Visual.SetActivated(false);
                isTransitioning = false;
                RefreshActivePrompt();
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[DynastyLegacy] Transit scene is missing from Build Settings: " + sceneName);
                capsuleController?.SetMovementLocked(false);
                CanvasGroup capsuleGroup = playerCapsule != null ? playerCapsule.GetComponent<CanvasGroup>() : null;
                if (capsuleGroup != null)
                    capsuleGroup.alpha = 1f;
                node.Visual.SetActivated(false);
                isTransitioning = false;
                return;
            }
            if (!string.IsNullOrWhiteSpace(destinationEntry))
            {
                PlayerPrefs.SetString(DynastyOrbitCatalog.SelectedEntryNodeKey, destinationEntry);
                PlayerPrefs.Save();
            }
            DLWGateChronicle.RecordTransit(currentSceneName, currentEntryNode, sceneName, destinationEntry);
            DLWTransitArrivalMemory.RecordDeparture(currentSceneName, currentEntryNode, sceneName,
                destinationEntry, node.Route.Edge);
            SceneManager.LoadScene(sceneName);
        }

        private static DLWTransitAccessDecision CreateOfflineGateDecision()
        {
            return new DLWTransitAccessDecision(false, "ВРАТА ОТКЛЮЧЕНЫ",
                "Стабилизаторы орбитальных ворот разрушены. Проход невозможен до ремонта.");
        }

        private static Image CreatePanel(Transform parent, string name, Color color, Color outlineColor)
        {
            Image panel = CreateImage(parent, name, color);
            Outline outline = panel.gameObject.AddComponent<Outline>();
            outline.effectColor = outlineColor;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            if (name == "OrbitalTransitPrompt" || name == "LocationInfoDropdown")
                DLWPhoneHudStyle.GlassPanel(panel, 34f);
            outline.useGraphicAlpha = true;
            return panel;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            Image image = imageObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text CreateText(Transform parent, string name, string value, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            MainLobbyButtonStyle.ApplyFont(text);
            return text;
        }

        private static Button CreateButton(Transform parent, string name, string label, Color background, Color foreground,
            UnityEngine.Events.UnityAction action, float fontSize)
        {
            Image image = CreatePanel(parent, name, background, new Color(foreground.r, foreground.g, foreground.b, 0.75f));
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);
            TMP_Text text = CreateText(image.rectTransform, "Label", label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, new Vector2(10f, 5f), new Vector2(-10f, -5f));
            text.color = foreground;
            DLWPhoneHudStyle.ApplyGlass(image);
            image.pixelsPerUnitMultiplier /= 2.7f;
            return button;
        }

        private static void SetAnchors(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
    }

    [DisallowMultipleComponent]
    internal sealed class DLWGrandGateRotation : MonoBehaviour
    {
        private RectTransform aura;
        private RectTransform body;
        private float degreesPerSecond;
        private float angle;

        internal void Configure(RectTransform gateAura, RectTransform gateBody, float rotationSpeed)
        {
            aura = gateAura;
            body = gateBody;
            degreesPerSecond = rotationSpeed;
        }

        private void Update()
        {
            angle = Mathf.Repeat(angle + degreesPerSecond * Time.unscaledDeltaTime, 360f);
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            if (aura != null)
                aura.localRotation = rotation;
            if (body != null)
                body.localRotation = rotation;
        }
    }
}

