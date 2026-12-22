using System;

namespace AshAndIron.Game.Rules
{
    // AI-353b: the skirmish computer's last-seen memory, save section only (nothing writes it yet, AI-353c does). Version 0 (default, old saves) = empty.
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
    }
}
