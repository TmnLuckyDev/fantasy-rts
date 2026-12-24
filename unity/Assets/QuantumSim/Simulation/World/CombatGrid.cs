// AI-241 (Q-11, Q-12): the per-step scratch of the combat rules, all of it a pure function of the frame content (rebuilt at the start of every Step, never stored in the frame,
// so a rollback or a second client needs nothing): the two NavCore TargetGrids (4 x 4 buckets, section 3.3 of the AI-230 plan) and a cell occupancy count.
//  - `All` holds every actor (units and structures) with its table radius: automatic targets (StrikeInReach, the oracle's AutoTarget) rank by edge separation, ties by lower id.
//  - `Fight` holds the combat units with radius 0: Advance and Raid acquisition rank by plain squared cell distance, ties by lower id; CallDefenders gathers its responders here.
//  - Item.Id is the actor index (the actors are sorted by id, so "lower index" is "lower id" in every tie-break) and Item.X/Y are kept live when a unit steps (NoteMoved); the
//    bucket of an item is the one of the tick start, which is why every query passes slack 1 (a unit moves at most one cell per axis per tick). Dead units stay in the grids and are
//    filtered by the live Hp in the query filter.
//  - `Ent` / `Str` count live entities (all / structures) per cell and team, so "hostile unit at", "hostile structure at" and "taken" are O(1) (the oracle scans every unit).
// Anything that moves or kills an actor inside a step must call NoteMoved / NoteDead (Walk and Damage do).
namespace Quantum
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.NavCore;

    public static unsafe partial class WorldSim
    {
        sealed class CombatScratch
        {
            public int W, H;
            public bool WalkCalled;
            public readonly List<MeleeHit> Strikes = new List<MeleeHit>(); // AI-425: cleared every step
            public readonly List<CombatMove> Moves = new List<CombatMove>();
            public readonly Dictionary<int, CombatMove> Claims = new Dictionary<int, CombatMove>();
            public TargetGrid All, Fight;
            public NavTarget[] AllItems = new NavTarget[256], FightItems = new NavTarget[256];
            public int[] FightPos = new int[256], Results = new int[256], Rank = new int[256]; // AI-331: Rank = candidate scratch of the target queries
            public ushort[] Ent, Str;
            public int[] Stamp, Queue; public int Gen;
        }

        [ThreadStatic] static CombatScratch cs;

        public static long GridQueries, GridCandidates; // bench diagnostics only, never read by a rule

        static void CombatBegin(Frame f, Actors* a)
        {
            ResetWallTerrain(); // AI-242
            var nav = Nav(f); int w = nav.W, h = nav.H, n = a->N;
            if (cs == null || cs.W != w || cs.H != h)
            {
                cs = new CombatScratch { W = w, H = h, All = new TargetGrid(w, h, 2), Fight = new TargetGrid(w, h, 2), Ent = new ushort[2 * w * h], Str = new ushort[2 * w * h], Stamp = new int[w * h], Queue = new int[w * h] };
            }
            var c = cs;
            c.Strikes.Clear(); c.Moves.Clear(); c.Claims.Clear();
            if (c.AllItems.Length < n) { int len = Math.Max(n, c.AllItems.Length * 2); c.AllItems = new NavTarget[len]; c.FightItems = new NavTarget[len]; c.FightPos = new int[len]; c.Results = new int[len]; c.Rank = new int[len]; }
            Array.Clear(c.Ent, 0, c.Ent.Length); Array.Clear(c.Str, 0, c.Str.Length);
            int m = 0;
            for (int i = 0; i < n; i++)
            {
                var u = a->A[i]; int team = u->Team, race = f.Global->WRace[team];
                c.AllItems[i] = new NavTarget { Id = i, X = u->X, Y = u->Y, Team = team, Radius = WorldRules.Row(race, u->Role).Radius };
                c.FightPos[i] = -1;
                if (u->Hp <= 0 || u->X < 0 || u->Y < 0 || u->X >= w || u->Y >= h) continue;
                int cell = (u->Y * w + u->X) * 2 + team;
                c.Ent[cell]++; if (WorldRules.IsStructure(u->Role)) c.Str[cell]++;
                if (WorldRules.IsCombat(u->Role)) { c.FightItems[m] = new NavTarget { Id = i, X = u->X, Y = u->Y, Team = team, Radius = 0 }; c.FightPos[i] = m++; }
            }
            c.All.Rebuild(c.AllItems, n); c.Fight.Rebuild(c.FightItems, m);
        }

        // A unit stepped from (ox, oy) to its current cell.
        static void NoteMoved(Actors* a, WorldUnit* u, int ox, int oy)
        {
            var c = cs; int w = c.W, idx = IndexOf(a, u->Id);
            if (idx >= 0) { c.AllItems[idx].X = u->X; c.AllItems[idx].Y = u->Y; int p = c.FightPos[idx]; if (p >= 0) { c.FightItems[p].X = u->X; c.FightItems[p].Y = u->Y; } }
            int from = (oy * w + ox) * 2 + u->Team, to = (u->Y * w + u->X) * 2 + u->Team;
            c.Ent[from]--; c.Ent[to]++;
            if (WorldRules.IsStructure(u->Role)) { c.Str[from]--; c.Str[to]++; }
        }

        // A live actor just reached Hp <= 0.
        static void NoteDead(WorldUnit* u)
        {
            WallDied(u); // AI-242: another actor can route through the cell this tick.
            var c = cs; if (u->X < 0 || u->Y < 0 || u->X >= c.W || u->Y >= c.H) return;
            int cell = (u->Y * c.W + u->X) * 2 + u->Team;
            if (c.Ent[cell] > 0) c.Ent[cell]--; if (WorldRules.IsStructure(u->Role) && c.Str[cell] > 0) c.Str[cell]--;
        }

        // A live hostile entity (unit or structure) of the other seat on the cell: the oracle's HostileUnitAt (the seat sees the cell: AI-240 hook) or HostileStructureAt.
        static bool FoeAt(int team, int x, int y, bool structuresOnly)
        {
            var c = cs; if (x < 0 || y < 0 || x >= c.W || y >= c.H) return false;
            int cell = (y * c.W + x) * 2 + (1 - team);
            return (structuresOnly ? c.Str[cell] : c.Ent[cell]) > 0;
        }

        static bool StructureAt(int x, int y, int team = -1)
        {
            if (x < 0 || y < 0 || x >= cs.W || y >= cs.H) return false;
            int cell = (y * cs.W + x) * 2;
            return team < 0 ? cs.Str[cell] + cs.Str[cell + 1] > 0 : cs.Str[cell + team] > 0;
        }

        // Physical occupancy for spawn rules. Pursuit uses the seat's information below.
        static bool TakenCell(WorldUnit* u, int x, int y)
        {
            var c = cs; if (x < 0 || y < 0 || x >= c.W || y >= c.H) return false;
            int cell = (y * c.W + x) * 2, n = c.Ent[cell] + c.Ent[cell + 1];
            if (u->X == x && u->Y == y) n--;
            return n > 0;
        }

        // AI-240: validate the hostile occupant when the terrain is visible and the opposing race can conceal its units.
        static bool SeesHostileAt(Frame f, Actors* a, int team, int x, int y)
        {
            if (!FoeAt(team, x, y, false) || !SeatSeesCell(f, team, x, y)) return false;
            if (f.Global->WRace[1 - team] != WorldRules.Elf || FoeAt(team, x, y, true)) return true;
            for (int i = 0; i < a->N; i++)
            {
                var other = a->A[i];
                if (other->Team != team && other->Hp > 0 && other->X == x && other->Y == y &&
                    WorldFog.PassesAmbush(f, team, other)) return true;
            }
            return false;
        }

        // AI-240: an approach slot sees own actors and detectable hostiles.
        static bool ApproachCellTaken(Frame f, Actors* a, WorldUnit* u, int x, int y)
        {
            var c = cs; if (x < 0 || y < 0 || x >= c.W || y >= c.H) return false;
            int cell = (y * c.W + x) * 2, n = c.Ent[cell + u->Team];
            if (u->X == x && u->Y == y) n--;
            return n > 0 || SeesHostileAt(f, a, u->Team, x, y);
        }
    }
}
