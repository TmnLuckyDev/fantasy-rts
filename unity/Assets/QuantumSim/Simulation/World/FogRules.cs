// AI-240: per-seat terrain fog and live entity detection. Only human seats keep exploration memory.
namespace Quantum
{
    using System;
    using System.Diagnostics;
    using System.Text;
    using AshAndIron.QuantumData;

    public static unsafe class WorldFog
    {
        internal const int WordsPerSeat = NavWorld.MaxCells / 64;
        const int NormalDetection = 36, ScoutDetection = 112, RevealTicks = 60;

        public static bool Human(Frame f, int team) => team == 0 || (team == 1 && f.Global->WComputerSeat1 == 0);

        public static int At(Frame f, int team, int x, int y)
        {
            var nav = WorldSim.Nav(f);
            return Human(f, team) && nav.InBounds(x, y) ? AtIndex(f, team, y * nav.W + x) : 0;
        }

        internal static int AtIndex(Frame f, int team, int cell)
        {
            int word = team * WordsPerSeat + cell / 64;
            ulong mask = 1UL << (cell % 64);
            return (f.Global->WFogVisible[word] & mask) != 0 ? 2 : (f.Global->WFogExplored[word] & mask) != 0 ? 1 : 0;
        }

        // AI-251: a seat's grid for the presentation (index y * width + x; 0 unexplored, 1 explored, 2 visible). Reads only; `cells` is reused while the map size holds.
        public static void CopyTo(Frame f, int team, ref int[] cells)
        {
            var nav = WorldSim.Nav(f); int count = nav.W * nav.H;
            if (cells == null || cells.Length != count) cells = new int[count];
            bool human = Human(f, team);
            for (int cell = 0; cell < count; cell++) cells[cell] = human ? AtIndex(f, team, cell) : 0;
        }

        public static bool Unexplored(Frame f, int team, int x, int y) => Human(f, team) && At(f, team, x, y) == 0;

        // The computer's legacy occupancy checks know all cells. Entity targeting still requires live sight.
        internal static bool SeesCell(Frame f, int team, int x, int y) => !Human(f, team) || At(f, team, x, y) == 2;

        // AI-296: a match start also forgets exploration, so a second NewMatch on one Frame cannot inherit it.
        public static void Initialize(Frame f)
        {
            for (int i = 0; i < 2 * WordsPerSeat; i++)
                f.Global->WFogVisible[i] = f.Global->WFogExplored[i] = f.Global->WRememberedWalls[i] = 0;
            Recompute(f);
        }

        // AI-296: cost probe for WorldScaleBench. Off by default, reads the clock only, never touches the simulation.
        public static bool Measure;
        public static long RecomputeClock, SeesClock, AmbushClock;
        public static int SeesCalls, AmbushCalls;

        public static void Recompute(Frame f)
        {
            if (!Measure) { RecomputeCore(f); return; }
            long t = Stopwatch.GetTimestamp(); RecomputeCore(f); RecomputeClock += Stopwatch.GetTimestamp() - t;
        }

        static void RecomputeCore(Frame f)
        {
            var nav = WorldSim.Nav(f);
            int words = (nav.W * nav.H + 63) / 64;
            int teams = Human(f, 1) ? 2 : 1;
            for (int team = 0; team < teams; team++)
                for (int word = 0; word < words; word++) f.Global->WFogVisible[team * WordsPerSeat + word] = 0;

            var it = f.Filter<WorldUnit>();
            while (it.NextUnsafe(out _, out var u))
            {
                if (u->Hp <= 0 || u->Team >= teams) continue;
                PaintCircle(f, nav, u->Team, u->X, u->Y, WorldRules.Row(f.Global->WRace[u->Team], u->Role).Sight, false);
            }
            for (int team = 0; team < teams; team++)
                if (WorldSim.FlareCenter(f, team, out int x, out int y)) PaintCircle(f, nav, team, x, y, WorldSim.FlareRadius, false);

            for (int team = 0; team < teams; team++)
                for (int word = 0; word < words; word++)
                {
                    int at = team * WordsPerSeat + word;
                    f.Global->WFogExplored[at] |= f.Global->WFogVisible[at];
                    // Refresh visible cells from enemy wall occupancy below. Keep observations under fog.
                    f.Global->WRememberedWalls[at] &= ~f.Global->WFogVisible[at];
                }

            // AI-517 (FirstMatchWalls.RememberSeen): a structure does not move, so a seat that has had it in sight keeps knowing it.
            var sites = f.Filter<WorldUnit>();
            while (sites.NextUnsafe(out _, out var site))
            {
                int other = 1 - site->Team;
                if (site->Hp <= 0 || other < 0 || other >= teams || !WorldRules.IsStructure(site->Role) || !nav.InBounds(site->X, site->Y)) continue;
                int cell = site->Y * nav.W + site->X;
                if (AtIndex(f, other, cell) != 2) continue;
                site->Seen |= 1 << other;
                if (site->Role == WorldRules.Wall)
                    f.Global->WRememberedWalls[other * WordsPerSeat + cell / 64] |= 1UL << (cell % 64);
            }
        }

        internal static void ScoutCircle(Frame f, int team, int x, int y, int radius)
        {
            if (Human(f, team)) PaintCircle(f, WorldSim.Nav(f), team, x, y, radius, true);
        }

        static void PaintCircle(Frame f, WorldNav nav, int team, int cx, int cy, int radius, bool explore)
        {
            int rr = radius * radius, offset = team * WordsPerSeat;
            for (int y = Math.Max(0, cy - radius); y <= Math.Min(nav.H - 1, cy + radius); y++)
                for (int x = Math.Max(0, cx - radius); x <= Math.Min(nav.W - 1, cx + radius); x++)
                {
                    if (Dist2(cx, cy, x, y) > rr) continue;
                    int cell = y * nav.W + x, word = offset + cell / 64;
                    ulong mask = 1UL << (cell % 64);
                    f.Global->WFogVisible[word] |= mask;
                    if (explore) f.Global->WFogExplored[word] |= mask;
                }
        }

        static int Dist2(int ax, int ay, int bx, int by)
        {
            int dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy;
        }

        public static bool Sees(Frame f, int team, WorldUnit* target)
        {
            if (!Measure) return SeesCore(f, team, target);
            long t = Stopwatch.GetTimestamp(); bool seen = SeesCore(f, team, target); SeesClock += Stopwatch.GetTimestamp() - t; SeesCalls++;
            return seen;
        }

        static bool SeesCore(Frame f, int team, WorldUnit* target)
        {
            if (Human(f, team)) return SeesCell(f, team, target->X, target->Y) && PassesAmbush(f, team, target);
            if (WorldSim.FlareCell(f, team, target->X, target->Y)) return PassesAmbush(f, team, target);
            var it = f.Filter<WorldUnit>();
            while (it.NextUnsafe(out _, out var u))
            {
                if (u->Team != team || u->Hp <= 0) continue;
                int radius = WorldRules.Row(f.Global->WRace[team], u->Role).Sight;
                if (Dist2(u->X, u->Y, target->X, target->Y) <= radius * radius) return PassesAmbush(f, team, target);
            }
            return false;
        }

        static bool Ambusher(Frame f, WorldUnit* u) =>
            f.Global->WRace[u->Team] == WorldRules.Elf &&
            (u->Role == WorldRules.Blade || u->Role == WorldRules.Ranged || u->Role == WorldRules.Marksman);

        internal static void Reveal(Frame f, WorldUnit* u)
        {
            if (Ambusher(f, u)) u->AmbushRevealedUntil = f.Global->Tick + RevealTicks;
        }

        internal static void ResetWalk(Frame f, WorldUnit* u)
        {
            if (Ambusher(f, u)) u->AmbushWalking = 0;
        }

        internal static void NoteWalk(Frame f, WorldUnit* u)
        {
            if ((u->Order == WorldSim.Advance || u->Order == WorldSim.Raid) && Ambusher(f, u)) u->AmbushWalking = 1;
        }

        public static bool Concealed(Frame f, WorldUnit* u)
        {
            if (!Ambusher(f, u) || f.Global->Tick < u->AmbushRevealedUntil) return false;
            int order = u->Order;
            if (order == WorldSim.Attack || order == WorldSim.Defend || order == WorldSim.Board) return false;
            if ((order == WorldSim.Move || order == WorldSim.Advance) && (u->X != u->TargetX || u->Y != u->TargetY)) return false;
            if (u->AmbushWalking != 0 && (order == WorldSim.Raid || order == WorldSim.Advance)) return false;
            var nav = WorldSim.Nav(f);
            return Forest(nav, u->X - 1, u->Y) || Forest(nav, u->X + 1, u->Y) ||
                   Forest(nav, u->X, u->Y - 1) || Forest(nav, u->X, u->Y + 1);
        }

        static bool Forest(WorldNav nav, int x, int y) => nav.Route
            ? nav.InBounds(x, y) && nav.Map.TileAt(x, y) == TerrainTile.Forest
            : y == 17 && (x == 2 || x == 33);

        public static bool PassesAmbush(Frame f, int team, WorldUnit* target)
        {
            if (!Measure) return PassesAmbushCore(f, team, target);
            long t = Stopwatch.GetTimestamp(); bool passes = PassesAmbushCore(f, team, target); AmbushClock += Stopwatch.GetTimestamp() - t; AmbushCalls++;
            return passes;
        }

        static bool PassesAmbushCore(Frame f, int team, WorldUnit* target)
        {
            if (target->Team == team || !Concealed(f, target)) return true;
            var it = f.Filter<WorldUnit>();
            while (it.NextUnsafe(out _, out var u))
            {
                if (u->Team != team || u->Hp <= 0 || u->Order == WorldSim.Building) continue;
                int range = u->Role == WorldRules.Scout ? ScoutDetection : NormalDetection;
                const int scale = WorldSim.UnitsPerCell;
                if ((long)Dist2(u->X, u->Y, target->X, target->Y) * scale * scale <= range * range) return true;
            }
            return false;
        }

        internal static void AppendCounts(Frame f, StringBuilder b)
        {
            var nav = WorldSim.Nav(f);
            b.Append('[');
            int* counts = stackalloc int[3];
            for (int team = 0; team < 2; team++)
            {
                if (team != 0) b.Append(',');
                counts[0] = counts[1] = counts[2] = 0;
                if (Human(f, team))
                    for (int cell = 0; cell < nav.W * nav.H; cell++) counts[AtIndex(f, team, cell)]++;
                b.Append('[').Append(counts[0]).Append(',').Append(counts[1]).Append(',').Append(counts[2]).Append(']');
            }
            b.Append(']');
        }
    }
}
