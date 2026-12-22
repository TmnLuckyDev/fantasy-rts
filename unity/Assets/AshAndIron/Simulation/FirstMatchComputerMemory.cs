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
        public int scoutId;                    // 0 = none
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
            if (m.sectors == null || m.scoutId < 0 || m.sectors.Length != 3 * SectorCount(s)) return false;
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
        }    }
}
