namespace Quantum
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.NavCore;

    public static unsafe partial class WorldSim
    {
        // AI-435: workers share a view of walls and enemy structures per seat; other land roles share an all-structure view.
        // AI-517: a fogged seat's views hold only the structures it knows; its other walkers use the all-structure view while that is all of them.
        // Revalidate the exact layout after rollback or a structure death. Wall observations are owned by the frame.
        sealed class WallTerrain
        {
            public WorldNav Nav;
            public BlockerLayer Layer;
            public ulong BaseHash;
            public readonly List<int> Cells = new List<int>();
        }

        [ThreadStatic] static WallTerrain[] wallTerrain;
        [ThreadStatic] static List<int> wallCells;
        [ThreadStatic] static HashSet<int> occupiedRouteCells;
        [ThreadStatic] static int checkedWallSeats;
        [ThreadStatic] static int closedWallSeats;
        [ThreadStatic] static int sharedWallSeats; // AI-517: team slots that use the all-structure view
        const int WallSlots = 5, AllWallSlot = 2;

        static void ResetWallTerrain()
        {
            checkedWallSeats = closedWallSeats = sharedWallSeats = 0;
        }

        static void WallDied(WorldUnit* site)
        {
            if (!WorldRules.IsStructure(site->Role)) return;
            int bit = (1 << (1 - site->Team)) | (1 << AllWallSlot) | (1 << 3) | (1 << 4);
            if (site->Role == WorldRules.Wall) bit |= 1 << site->Team;
            checkedWallSeats &= ~bit;
            closedWallSeats &= ~bit;
            sharedWallSeats &= ~bit;
        }

        // AI-517: FirstMatchWalls.Known. The computer seat is not fogged and knows every structure.
        static bool Known(Frame f, int team, WorldUnit* site) =>
            site->Team == team || !WorldFog.Human(f, team) || (site->Seen & (1 << team)) != 0 || WorldFog.At(f, team, site->X, site->Y) == 2;

        internal static int WorkerDistance(Frame f, Actors* a, WorldUnit* worker, int x, int y, bool refresh = true)
        {
            if (refresh) ResetWallTerrain();
            var nav = Nav(f);
            var view = StructureTerrain(f, a, worker->Team, true, nav);
            if (view == null) return nav.Distance(worker->X, worker->Y, x, y);
            var original = NavWorld.SwapLayer(view.Layer);
            try { return view.Nav.Distance(worker->X, worker->Y, x, y); }
            finally { NavWorld.SwapLayer(original); }
        }

        static WallTerrain StructureTerrain(Frame f, Actors* a, int team, bool worker, WorldNav nav) =>
            StructureTerrain(f, a, team, worker ? team : WorldFog.Human(f, team) ? 3 + team : AllWallSlot, worker, nav);

        static WallTerrain StructureTerrain(Frame f, Actors* a, int team, int slot, bool worker, WorldNav nav)
        {
            int bit = 1 << slot;
            if ((checkedWallSeats & bit) != 0)
                return (sharedWallSeats & bit) != 0 ? StructureTerrain(f, a, team, AllWallSlot, false, nav) : (closedWallSeats & bit) != 0 ? wallTerrain[slot] : null;
            checkedWallSeats |= bit;
            var cells = wallCells ?? (wallCells = new List<int>());
            cells.Clear();
            bool unknown = false, known = slot != AllWallSlot; // the all view asks nothing about sight
            for (int i = 0; i < a->N; i++)
            {
                var site = a->A[i];
                if (!WorldRules.IsStructure(site->Role) || (worker && site->Team == team && site->Role != WorldRules.Wall) || site->Hp <= 0 || !nav.InBounds(site->X, site->Y)) continue;
                if (known && !Known(f, team, site)) unknown = true;
                else cells.Add(site->Y * nav.W + site->X);
            }
            bool addedMemory = known && WorldFog.Human(f, team) && AddRememberedWalls(f, team, nav.W * nav.H, cells);
            if (!worker && known && !unknown && !addedMemory) { sharedWallSeats |= bit; return StructureTerrain(f, a, team, AllWallSlot, false, nav); }
            if (cells.Count == 0) return null;
            closedWallSeats |= bit;
            wallTerrain ??= new WallTerrain[WallSlots];
            var terrain = wallTerrain[slot] ?? (wallTerrain[slot] = new WallTerrain());
            bool same = terrain.Nav != null && terrain.Nav.Index == nav.Index && terrain.Cells.Count == cells.Count;
            for (int i = 0; same && i < cells.Count; i++) same = terrain.Cells[i] == cells[i];
            if (!same)
            {
                terrain.Cells.Clear();
                terrain.Cells.AddRange(cells);
                terrain.Nav = nav.WithClosedCells(cells);
            }

            // Reuse the layer while both the frame mask and this structure layout match.
            ulong baseHash = NavWorld.Layer.NavHash;
            if (!same || terrain.BaseHash != baseHash)
            {
                terrain.BaseHash = baseHash;
                terrain.Layer = new BlockerLayer(nav.W, nav.H);
                var source = f.Global->NavMask;
                for (int i = 0; i < nav.W * nav.H; i++) terrain.Layer.SetMask(i % nav.W, i / nav.W, source[i]);
                foreach (int cell in cells) terrain.Layer.SetPassable(cell % nav.W, cell / nav.W, NavWorld.Land, false);
            }
            return terrain;
        }

        static bool AddRememberedWalls(Frame f, int team, int cellCount, List<int> cells)
        {
            HashSet<int> occupied = null;
            int before = cells.Count;
            for (int word = 0; word < (cellCount + 63) / 64; word++)
            {
                ulong bits = f.Global->WRememberedWalls[team * WorldFog.WordsPerSeat + word];
                if (bits == 0) continue;
                if (occupied == null)
                {
                    occupied = occupiedRouteCells ??= new HashSet<int>();
                    occupied.Clear();
                    foreach (int cell in cells) occupied.Add(cell);
                }
                for (int cell = word * 64; bits != 0; bits >>= 1, cell++)
                    if ((bits & 1) != 0 && occupied.Add(cell)) cells.Add(cell);
            }
            return cells.Count != before;
        }
    }
}
