using System;

namespace AshAndIron.Game.Rules
{
    // AI-353b: the skirmish computer's last-seen memory, save section. AI-353c: the computer writes it from live sight and waves read it aged. Version 0 (default, old saves) = empty.
    // sectors: stride 3 per 6x6-cell sector in index order (defence, seenAt, structures). MatchHash adds the section only when version != 0.
    [Serializable]
    public sealed class MatchComputerMemory
    {
        public int version;                    // 0 = empty; 1 = written
        public int[] sectors = new int[0];     // stride 3: defence, seenAt, structures
        public int scoutId;                    // 0 = none; AI-353e: the unit now scouting
        public int scoutAt;                    // AI-353e: tick the last scout left (0 = never), for the minimum gap
    }

    public static class FirstMatchComputerMemory
    {
        const int SectorSize = 6; // private on purpose: rules-export.json stays unchanged

        // Sectors of the saved map: ceil(width / 6) * ceil(height / 6) (first-land 36x26 = 6 x 5 = 30).
        public static int SectorCount(MatchState s) => (FirstMatchTerrain.Width(s) + SectorSize - 1) / SectorSize * ((FirstMatchTerrain.Height(s) + SectorSize - 1) / SectorSize);

        // Save check: an empty section is always valid; a written one must be 3 ints per sector of the map, all >= 0.
        public static bool Valid(MatchState s)
        {
            var m = s.computerMemory;
            if (m == null) return true;
            if (m.version == 0) return true;
            if (m.sectors == null || m.scoutId < 0 || m.scoutAt < 0 || m.sectors.Length != 3 * SectorCount(s)) return false;
            foreach (int v in m.sectors) if (v < 0) return false;
            return true;
        }

        // AI-353c: what the computer sees of the player this instant, binned per sector: defence (HP x damage of seen combat units and Ready towers), a seen flag and the
        // seen non-wall structure count. A sector is seen when any player unit or building in it is seen, or when its centre is in the computer's sight (the probe as FirstMatchCorpses.Sees).
        // Sums are commutative, so list order cannot change a result; the arrays are walked in sector index order.
        static void Live(MatchState s, int team, long[] defence, int[] structures, bool[] seen)
        {
            int cols = (FirstMatchTerrain.Width(s) + SectorSize - 1) / SectorSize, n = defence.Length;
            foreach (var e in s.units)
            {
                if (e.team == team || e.hp <= 0 || !FirstMatchSimulation.TeamSees(s, team, e)) continue;
                int i = Index(cols, n, e.x, e.y); seen[i] = true;
                if (FirstMatchSimulation.IsCombat(e)) defence[i] += FirstMatchComputer.Strength(e);
            }
            foreach (var b in s.buildings)
            {
                if (b.team == team || b.hp <= 0 || !FirstMatchSimulation.TeamSees(s, team, b)) continue;
                int i = Index(cols, n, b.x, b.y); seen[i] = true;
                var role = FirstMatchRaces.RoleOf(b.kind);
                if (role == Role.Tower && b.order == "Ready") defence[i] += FirstMatchComputer.Strength(b);
                if (role != Role.Wall) structures[i]++;
            }
            for (int i = 0; i < n; i++)
            {
                if (seen[i]) continue;
                int x = Math.Min(FirstMatchTerrain.Width(s) - 1, i % cols * SectorSize + SectorSize / 2), y = Math.Min(FirstMatchTerrain.Height(s) - 1, i / cols * SectorSize + SectorSize / 2);
                seen[i] = FirstMatchSimulation.TeamSees(s, team, new MatchUnit { x = x, y = y, hp = 1, team = 1 - team });
            }
        }

        static int Index(int cols, int n, int x, int y) => Math.Max(0, Math.Min(n - 1, Math.Max(0, y) / SectorSize * cols + Math.Max(0, x) / SectorSize));

        // Ticks until a remembered defence has faded to nothing (full decay): Easy 30 s, Normal 90 s, Hard 3 min. Private numbers: rules-export.json stays unchanged.
        public static int MemoryTicks(MatchState s) { var d = s != null && s.seats != null ? s.seats.difficulty : null; return d == MatchSetup.Easy ? 600 : d == MatchSetup.Hard ? 3600 : 1800; }

        // Decay on read, never written back: stored x (MemoryTicks - age) / MemoryTicks in long maths, 0 once the age reaches MemoryTicks.
        public static long Aged(long stored, long age, int memoryTicks) => stored <= 0 || age >= memoryTicks ? 0 : stored * (memoryTicks - Math.Max(0, age)) / memoryTicks;

        // Record from live sight: every sector the computer sees now is overwritten (0 defence too, so it learns the player left); unseen sectors keep their value.
        // The section becomes version 1 lazily, on the first write that is not zero. Skirmish only (the caller is the skirmish Think).
        public static void Record(MatchState s, int team)
        {
            int n = SectorCount(s); if (n <= 0) return;
            var defence = new long[n]; var structures = new int[n]; var seen = new bool[n]; Live(s, team, defence, structures, seen);
            var m = s.computerMemory; if (m == null) m = s.computerMemory = new MatchComputerMemory();
            if (m.version == 0)
            {
                bool any = false; for (int i = 0; i < n; i++) if (defence[i] > 0 || structures[i] > 0) any = true;
                if (!any) return;
                m.version = 1; m.sectors = new int[3 * n];
            }
            else if (m.sectors == null || m.sectors.Length != 3 * n) return;
            for (int i = 0; i < n; i++)
            {
                if (!seen[i]) continue;
                m.sectors[3 * i] = (int)Math.Min(defence[i], 1L << 30); m.sectors[3 * i + 1] = s.tick; m.sectors[3 * i + 2] = structures[i];
            }
        }

        // The defence the computer works with: what it sees now plus the aged memory of the sectors it does not see (the sum of per-sector values).
        public static long RememberedDefence(MatchState s, int team)
        {
            int n = SectorCount(s); if (n <= 0) return 0;
            var defence = new long[n]; var structures = new int[n]; var seen = new bool[n]; Live(s, team, defence, structures, seen);
            var m = s.computerMemory; bool stored = m != null && m.version != 0 && m.sectors != null && m.sectors.Length == 3 * n; int ticks = MemoryTicks(s); long sum = 0;
            for (int i = 0; i < n; i++) sum += seen[i] ? defence[i] : stored ? Aged(m.sectors[3 * i], s.tick - m.sectors[3 * i + 1], ticks) : 0;
            return sum;
        }

        // AI-353d/e knobs, per difficulty (private numbers: rules-export.json stays unchanged). Easy never picks a soft target and never scouts (0 = off).
        static int Pick(MatchState s, int easy, int normal, int hard) { var d = s != null && s.seats != null ? s.seats.difficulty : null; return d == MatchSetup.Easy ? easy : d == MatchSetup.Hard ? hard : normal; }
        public static int SoftPercent(MatchState s) => Pick(s, 0, 60, 75);
        public static int ScoutGap(MatchState s) => Pick(s, 0, 2400, 1200);
        public static int StaleTicks(MatchState s) => Pick(s, 0, 1200, 800);

        // The nearest passable cell to the centre of a sector (row-major scan, strict < keeps the lower cell); false when the sector has none (all water or rock).
        public static bool SectorCell(MatchState s, int sector, out int x, out int y)
        {
            int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s), cols = (w + SectorSize - 1) / SectorSize, sx = sector % cols, sy = sector / cols;
            int cx = Math.Min(w - 1, sx * SectorSize + SectorSize / 2), cy = Math.Min(h - 1, sy * SectorSize + SectorSize / 2), best = int.MaxValue; x = y = 0;
            for (int yy = sy * SectorSize; yy < Math.Min(h, sy * SectorSize + SectorSize); yy++)
            for (int xx = sx * SectorSize; xx < Math.Min(w, sx * SectorSize + SectorSize); xx++)
            {
                if (!FirstMatchTerrain.IsPassable(s, xx, yy)) continue;
                int d = (xx - cx) * (xx - cx) + (yy - cy) * (yy - cy);
                if (d < best) { best = d; x = xx; y = yy; }
            }
            return best != int.MaxValue;
        }

        // AI-353d: the raid goal when a remembered structure sector is soft: the weakest aged defence among sectors (other than the base sector) with remembered structures, ties by lower
        // sector index, taken only when it is at most SoftPercent of the base sector's aged defence (a base with no remembered defence keeps the raid on the base).
        public static bool SoftTarget(MatchState s, int team, out int gx, out int gy)
        {
            gx = gy = 0; int pct = SoftPercent(s), n = SectorCount(s); var terrain = FirstMatchTerrain.Of(s); var m = s.computerMemory;
            if (pct <= 0 || n <= 0 || terrain == null || m == null || m.version == 0 || m.sectors == null || m.sectors.Length != 3 * n) return false;
            terrain.Base(1 - team, out int bx, out int by); int cols = (FirstMatchTerrain.Width(s) + SectorSize - 1) / SectorSize, bs = Index(cols, n, bx, by), ticks = MemoryTicks(s);
            long baseDef = Aged(m.sectors[3 * bs], s.tick - m.sectors[3 * bs + 1], ticks); if (baseDef <= 0) return false;
            int best = -1; long bestDef = long.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (i == bs || m.sectors[3 * i + 2] <= 0) continue;
                long d = Aged(m.sectors[3 * i], s.tick - m.sectors[3 * i + 1], ticks);
                if (d < bestDef && SectorCell(s, i, out _, out _)) { bestDef = d; best = i; }
            }
            return best >= 0 && bestDef * 100 <= baseDef * pct && SectorCell(s, best, out gx, out gy);
        }

        // AI-301j: the nearest cell of a sector where an enemy was seen (soldiers or buildings), farther than `beyond` and at most `within` cells away.
        public static bool NearestSeen(MatchState s, int x, int y, int beyond, int within, out int gx, out int gy)
        {
            gx = gy = 0; int n = SectorCount(s), best = int.MaxValue; var m = s.computerMemory;
            if (m == null || m.version == 0 || m.sectors == null || m.sectors.Length != 3 * n) return false;
            for (int i = 0; i < n; i++)
            {
                if (m.sectors[3 * i] <= 0 && m.sectors[3 * i + 2] <= 0 || !SectorCell(s, i, out int cx, out int cy)) continue;
                int d = (cx - x) * (cx - x) + (cy - y) * (cy - y);
                if (d > beyond * beyond && d <= within * within && d < best) { best = d; gx = cx; gy = cy; }
            }
            return best != int.MaxValue;
        }

        // AI-353e: the stalest sector of the base approach (the base sector and its neighbours, rows then columns ascending; ties by lower index; sectors without a passable cell skipped).
        // Age = ticks since it was last seen (never seen = the whole match). True when that age is over StaleTicks.
        public static bool StalestApproach(MatchState s, int team, out int sector, out int age)
        {
            sector = -1; age = 0; int n = SectorCount(s), stale = StaleTicks(s); var terrain = FirstMatchTerrain.Of(s); if (stale <= 0 || n <= 0 || terrain == null) return false;
            terrain.Base(1 - team, out int bx, out int by); int cols = (FirstMatchTerrain.Width(s) + SectorSize - 1) / SectorSize, rows = n / cols, bs = Index(cols, n, bx, by), br = bs / cols, bc = bs % cols;
            var m = s.computerMemory; bool stored = m != null && m.version != 0 && m.sectors != null && m.sectors.Length == 3 * n;
            for (int r = Math.Max(0, br - 1); r <= Math.Min(rows - 1, br + 1); r++)
            for (int c = Math.Max(0, bc - 1); c <= Math.Min(cols - 1, bc + 1); c++)
            {
                int i = r * cols + c, a = s.tick - (stored ? m.sectors[3 * i + 1] : 0);
                if (a > age && SectorCell(s, i, out _, out _)) { age = a; sector = i; }
            }
            return sector >= 0 && age > stale;
        }

        // The section ready to write (version 1, zeroed sectors on the first write), or null when the saved length does not fit the map.
        public static MatchComputerMemory Writable(MatchState s)
        {
            int n = SectorCount(s); var m = s.computerMemory; if (m == null) m = s.computerMemory = new MatchComputerMemory();
            if (m.version == 0) { m.version = 1; m.sectors = new int[3 * n]; }
            return m.sectors != null && m.sectors.Length == 3 * n ? m : null;
        }
    }
}
