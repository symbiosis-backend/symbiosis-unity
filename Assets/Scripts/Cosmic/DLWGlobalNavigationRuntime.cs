using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    /// <summary>
    /// Persistent world-map route planner. It stores only the final destination and
    /// rebuilds the next safe hop after every scene load, so routes survive sector
    /// transitions and automatically adapt to the current orbital topology.
    /// </summary>
    internal static class DLWGlobalNavigationService
    {
        private const string ActiveKey = "DynastyLegacy.GlobalNavigation.Active";
        private const string TargetSceneKey = "DynastyLegacy.GlobalNavigation.TargetScene";
        private const string TargetEntryKey = "DynastyLegacy.GlobalNavigation.TargetEntry";
        private const string TargetTitleKey = "DynastyLegacy.GlobalNavigation.TargetTitle";
        private const int MaximumVisitedNodes = 256;
        private const string TimedPassageKey = "DynastyLegacy.GlobalNavigation.TimedPassage";
        internal static bool IsTimedPassage => IsActive && PlayerPrefs.GetInt(TimedPassageKey, 0) != 0;
        internal static bool IsUniversalSector(string scene, string entry)
        {
            string resolved = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(scene, entry);
            bool IsSector(DynastyOrbitNodeDefinition node) => node.SceneName == scene &&
                DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(node.SceneName, node.LocationId) == resolved;
            return IsSector(DynastyOrbitCatalog.Capital) || Array.Exists(DynastyOrbitCatalog.Nodes, IsSector);
        }
        internal static int PassageSeconds(int hops) => Mathf.Max(1, hops) * 10;

        private sealed class SearchNode
        {
            internal string Scene;
            internal string Entry;
            internal List<DLWOrbitalRoute> Path;
        }

        internal static bool IsActive => PlayerPrefs.GetInt(ActiveKey, 0) != 0;
        internal static string TargetScene => PlayerPrefs.GetString(TargetSceneKey, string.Empty);
        internal static string TargetEntry => PlayerPrefs.GetString(TargetEntryKey, string.Empty);
        internal static string TargetTitle => PlayerPrefs.GetString(TargetTitleKey, string.Empty);
        internal static string LastMessage { get; private set; } = string.Empty;
        internal static bool IsMapOpen { get; private set; }
        internal static int Revision { get; private set; }
        private static int routeSerial;
        internal static int ActiveRouteSerial { get; private set; }
        internal static int CompletedRouteSerial { get; private set; }

        internal static void SetMapOpen(bool open)
        {
            if (IsMapOpen == open)
                return;
            IsMapOpen = open;
            Revision++;
        }

        internal static bool BeginRoute(string sourceScene, string sourceEntry,
            DynastyOrbitNodeDefinition destination, out int hopCount, out string error, bool timedPassage = false)
        {
            hopCount = 0;
            if (string.IsNullOrWhiteSpace(destination.SceneName))
            {
                error = GameLocalization.Text("dlw.atlas.route_missing_location");
                return false;
            }
            if (!Application.CanStreamedLevelBeLoaded(destination.SceneName))
            {
                error = GameLocalization.Text("dlw.atlas.route_missing_scene");
                return false;
            }
            if (!TryPlanRoute(sourceScene, sourceEntry, destination.SceneName,
                    destination.LocationId, out List<DLWOrbitalRoute> path, out error))
                return false;
            if (path.Count == 0)
            {
                error = GameLocalization.Text("dlw.atlas.route_already_here");
                return false;
            }

            PlayerPrefs.SetInt(ActiveKey, 1);
            PlayerPrefs.SetInt(TimedPassageKey, timedPassage && IsUniversalSector(sourceScene, sourceEntry) &&
                IsUniversalSector(destination.SceneName, destination.LocationId) ? 1 : 0);
            PlayerPrefs.SetString(TargetSceneKey, destination.SceneName);
            PlayerPrefs.SetString(TargetEntryKey, destination.LocationId ?? string.Empty);
            PlayerPrefs.SetString(TargetTitleKey, destination.Title ?? destination.SceneName);
            PlayerPrefs.Save();
            Revision++;
            hopCount = path.Count;
            LastMessage = GameLocalization.Format("dlw.atlas.route_planned", TargetTitle);
            ActiveRouteSerial=++routeSerial;CompletedRouteSerial=0;
            error = string.Empty;
            return true;
        }

        internal static bool CanPlanRoute(string sourceScene, string sourceEntry,
            DynastyOrbitNodeDefinition destination, out int hopCount, out string error)
        {
            hopCount = 0;
            if (string.IsNullOrWhiteSpace(destination.SceneName) ||
                !Application.CanStreamedLevelBeLoaded(destination.SceneName))
            {
                error = GameLocalization.Text("dlw.atlas.route_missing_scene");
                return false;
            }
            if (!TryPlanRoute(sourceScene, sourceEntry, destination.SceneName,
                    destination.LocationId, out List<DLWOrbitalRoute> path, out error))
                return false;
            hopCount = path.Count;
            if (hopCount == 0)
            {
                error = GameLocalization.Text("dlw.atlas.route_already_here");
                return false;
            }
            return true;
        }

        internal static bool TryGetNextHop(string currentScene, string currentEntry,
            out DLWOrbitalRoute nextHop, out int remainingHops, out string error)
        {
            nextHop = default;
            remainingHops = 0;
            if (!IsActive)
            {
                error = GameLocalization.Text("dlw.atlas.route_inactive");
                return false;
            }
            if (IsDestination(currentScene, currentEntry, TargetScene, TargetEntry))
            {
                Complete();
                error = string.Empty;
                return false;
            }
            if (!TryPlanRoute(currentScene, currentEntry, TargetScene, TargetEntry,
                    out List<DLWOrbitalRoute> path, out error) || path.Count == 0)
            {
                Cancel(string.IsNullOrWhiteSpace(error) ? GameLocalization.Text("dlw.atlas.route_interrupted") : error);
                return false;
            }
            nextHop = path[0];
            remainingHops = path.Count;
            error = string.Empty;
            return true;
        }

        internal static bool TryPlanRoute(string sourceScene, string sourceEntry,
            string targetScene, string targetEntry, out List<DLWOrbitalRoute> result,
            out string error)
        {
            result = new List<DLWOrbitalRoute>();
            if (string.IsNullOrWhiteSpace(sourceScene) || string.IsNullOrWhiteSpace(targetScene))
            {
                error = GameLocalization.Text("dlw.atlas.route_missing_endpoints");
                return false;
            }

            string normalizedStartEntry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(sourceScene, sourceEntry);
            string normalizedTargetEntry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(targetScene, targetEntry);
            if (IsDestination(sourceScene, normalizedStartEntry, targetScene, normalizedTargetEntry))
            {
                error = string.Empty;
                return true;
            }

            Queue<SearchNode> queue = new Queue<SearchNode>();
            HashSet<string> visited = new HashSet<string>(StringComparer.Ordinal);
            queue.Enqueue(new SearchNode
            {
                Scene = sourceScene,
                Entry = normalizedStartEntry,
                Path = new List<DLWOrbitalRoute>()
            });
            visited.Add(StateKey(sourceScene, normalizedStartEntry));

            while (queue.Count > 0 && visited.Count <= MaximumVisitedNodes)
            {
                SearchNode current = queue.Dequeue();
                List<DLWOrbitalRoute> routes = DLWOrbitalRouteCatalog.GetRoutes(current.Scene, current.Entry);
                for (int i = 0; i < routes.Count; i++)
                {
                    DLWOrbitalRoute route = routes[i];
                    if (string.IsNullOrWhiteSpace(route.DestinationScene) ||
                        !Application.CanStreamedLevelBeLoaded(route.DestinationScene))
                        continue;
                    DLWTransitAccessDecision access = DLWImperialTransitAccess.Evaluate(current.Scene,
                        current.Entry, route.DestinationScene, route.DestinationEntryNode);
                    if (!access.IsAllowed)
                        continue;

                    string nextEntry = DLWOrbitalRouteCatalog.ResolveCurrentEntryNode(
                        route.DestinationScene, route.DestinationEntryNode);
                    string key = StateKey(route.DestinationScene, nextEntry);
                    if (!visited.Add(key))
                        continue;

                    List<DLWOrbitalRoute> nextPath = new List<DLWOrbitalRoute>(current.Path)
                    {
                        route
                    };
                    if (IsDestination(route.DestinationScene, nextEntry,
                            targetScene, normalizedTargetEntry))
                    {
                        result = nextPath;
                        error = string.Empty;
                        return true;
                    }
                    queue.Enqueue(new SearchNode
                    {
                        Scene = route.DestinationScene,
                        Entry = nextEntry,
                        Path = nextPath
                    });
                }
            }

            error = GameLocalization.Text("dlw.atlas.route_blocked");
            return false;
        }

        internal static void Cancel(string reason = null)
        {
            ActiveRouteSerial=0;CompletedRouteSerial=0;
            PlayerPrefs.DeleteKey(ActiveKey);
            PlayerPrefs.DeleteKey(TimedPassageKey);
            PlayerPrefs.DeleteKey(TargetSceneKey);
            PlayerPrefs.DeleteKey(TargetEntryKey);
            PlayerPrefs.DeleteKey(TargetTitleKey);
            PlayerPrefs.Save();
            Revision++;
            LastMessage = string.IsNullOrWhiteSpace(reason) ? GameLocalization.Text("dlw.atlas.route_cancelled") : reason.Trim();
        }

        private static void Complete()
        {
            int completed=ActiveRouteSerial;
            string title = TargetTitle;
            Cancel(GameLocalization.Format("dlw.atlas.route_finished", string.IsNullOrWhiteSpace(title) ? GameLocalization.Text("dlw.atlas.destination_reached") : title));
            CompletedRouteSerial=completed;
        }

        private static bool IsDestination(string scene, string entry, string targetScene, string targetEntry)
        {
            if (!string.Equals(scene, targetScene, StringComparison.Ordinal))
                return false;
            if (string.IsNullOrWhiteSpace(targetEntry))
                return true;
            return string.Equals(entry, targetEntry, StringComparison.Ordinal);
        }

        private static string StateKey(string scene, string entry) =>
            (scene ?? string.Empty) + "|" + (entry ?? string.Empty);
    }
}
