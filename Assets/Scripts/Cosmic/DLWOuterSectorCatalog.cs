using System;
using System.Collections.Generic;
using UnityEngine;

namespace MahjongGame.Cosmic
{
    internal readonly struct DLWOuterSectorDefinition
    {
        internal readonly int Id, Column, Row;
        internal string SceneName => "DLW_OuterSector" + Id;
        internal string Title => "ВНЕШНИЙ СЕКТОР · №" + Id;
        internal DLWOuterSectorDefinition(int id, int column, int row)
        { Id = id; Column = column; Row = row; }
    }

    // Atlas coordinates describe connections, never subdivisions inside a sector.
    internal static class DLWOuterSectorCatalog
    {
        internal static readonly Vector2 WorldHalfSize = new Vector2(18000f, 10200f);
        internal static readonly DLWOuterSectorDefinition[] Sectors = Build();
        private static DLWOuterSectorDefinition[] Build()
        {
            var result = new DLWOuterSectorDefinition[43];
            int i = 0;
            for (int row = -1; row <= 1; row++)
                for (int col = 1; col <= 13; col++)
                { result[i] = new DLWOuterSectorDefinition(101 + i, col, row); i++; }
            result[39] = new DLWOuterSectorDefinition(140, 7, -2);
            result[40] = new DLWOuterSectorDefinition(141, 7, 2);
            result[41] = new DLWOuterSectorDefinition(142, 14, -1);
            result[42] = new DLWOuterSectorDefinition(143, 14, 1);
            return result;
        }
        internal static bool TryGetById(int id, out DLWOuterSectorDefinition sector)
        {
            if (id >= 101 && id <= 143) { sector = Sectors[id - 101]; return true; }
            sector = default; return false;
        }
        internal static bool TryGet(string sceneName, out DLWOuterSectorDefinition sector)
        {
            for (int i = 0; i < Sectors.Length; i++)
                if (string.Equals(Sectors[i].SceneName, sceneName, StringComparison.Ordinal))
                { sector = Sectors[i]; return true; }
            sector = default; return false;
        }
        internal static List<DLWOrbitalRoute> GetRoutes(string sceneName)
        {
            var routes = new List<DLWOrbitalRoute>(4);
            bool ant = sceneName == DynastyDistrictCatalog.AntNestScene;
            if (!TryGet(sceneName, out var source) && !ant) return routes;
            int col = ant ? 14 : source.Column, row = ant ? 0 : source.Row;
            foreach (var target in Sectors)
            {
                int dx = target.Column - col, dy = target.Row - row;
                if (Math.Abs(dx) + Math.Abs(dy) != 1) continue;
                routes.Add(new DLWOrbitalRoute(target.SceneName, Edge(dx, dy), 0f,
                    target.Title, target.Id.ToString()));
            }
            if (!ant && Math.Abs(14 - col) + Math.Abs(row) == 1)
                routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.AntNestScene,
                    Edge(14 - col, -row), 0f, "МУРАВЕЙНИК · №36", "36"));
            if (!ant && source.Id == 114)
                routes.Add(new DLWOrbitalRoute(DynastyDistrictCatalog.ResourceFieldsScene,
                    DLWTransitEdge.Left, 0f, "КАМЕННОЕ СЕРДЦЕ · №16", "16"));
            return routes;
        }
        private static DLWTransitEdge Edge(int dx, int dy) => dx < 0 ? DLWTransitEdge.Left :
            dx > 0 ? DLWTransitEdge.Right : dy < 0 ? DLWTransitEdge.Top : DLWTransitEdge.Bottom;
    }
}
