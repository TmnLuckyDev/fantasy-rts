namespace Quantum
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.NavCore;

    public static unsafe partial class WorldSim
    {
        // AI-242: the oracle routes around live hostile walls, including their foundations.
        // Cache one exact wall layout per seat and thread. The actor scan revalidates it each tick
        // and after an in-step wall death, so the cache is safe across rollbacks and matches.
        sealed class WallTerrain
        {
            public WorldNav Nav;
            public BlockerLayer Layer;
            public readonly List<int> Cells = new List<int>();
        }

        [ThreadStatic] static WallTerrain[] wallTerrain;
        [ThreadStatic] static List<int> wallCells;
        [ThreadStatic] static int checkedWallSeats;
        [ThreadStatic] static int closedWallSeats;

        static void ResetWallTerrain()
        {
            checkedWallSeats = closedWallSeats = 0;
        }

        static void WallDied(WorldUnit* site)
        {
            if (site->Role != WorldRules.Wall) return;
            int bit = 1 << (1 - site->Team);
            checkedWallSeats &= ~bit;
            closedWallSeats &= ~bit;
        }

        static WallTerrain HostileWallTerrain(Frame f, Actors* a, int team, WorldNav nav)
        {
            int bit = 1 << team;
            if ((checkedWallSeats & bit) != 0) return (closedWallSeats & bit) != 0 ? wallTerrain[team] : null;
            checkedWallSeats |= bit;
            var cells = wallCells ?? (wallCells = new List<int>());
            cells.Clear();
            for (int i = 0; i < a->N; i++)
            {
                var site = a->A[i];
                if (site->Role == WorldRules.Wall && site->Team != team && site->Hp > 0 && nav.InBounds(site->X, site->Y))
                    cells.Add(site->Y * nav.W + site->X);
            }
            if (cells.Count == 0) return null;
            closedWallSeats |= bit;
            wallTerrain ??= new WallTerrain[2];
            var terrain = wallTerrain[team] ?? (wallTerrain[team] = new WallTerrain());
            bool same = terrain.Nav != null && terrain.Nav.Index == nav.Index && terrain.Cells.Count == cells.Count;
            for (int i = 0; same && i < cells.Count; i++) same = terrain.Cells[i] == cells[i];
            if (!same)
            {
                terrain.Cells.Clear();
                terrain.Cells.AddRange(cells);
                terrain.Nav = nav.WithClosedCells(cells);
                terrain.Layer = new BlockerLayer(nav.W, nav.H);
            }

            // Preserve any blockers already in the frame and add only this seat's hostile walls.
            var source = f.Global->NavMask;
            for (int i = 0; i < nav.W * nav.H; i++) terrain.Layer.SetMask(i % nav.W, i / nav.W, source[i]);
            foreach (int cell in cells) terrain.Layer.SetPassable(cell % nav.W, cell / nav.W, NavWorld.Land, false);
            return terrain;
        }
    }
}
