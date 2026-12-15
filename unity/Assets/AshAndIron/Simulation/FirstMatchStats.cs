using System;

namespace AshAndIron.Game.Rules
{
    // AI-080: per-team match statistics (Phaser shared/match-settings.ts MatchStats, server/match.ts:1285, 1332, 1362,
    // 1941, 2020). Arrays are indexed by team (0 Human, 1 Orc); `gathered` by team * 3 + resource (gold, wood, stone).
    // Starting units and the starting bank are never counted. Optional, versioned save field: a save without it (or with
    // a damaged one) loads with version 0, and Ensure starts counting from zero at that tick (`sinceTick`).
    [Serializable]
    public sealed class MatchStats
    {
        public int version, sinceTick;
        public int[] gathered = new int[6];
        public int[] unitsTrained = new int[2], troopsTrained = new int[2], buildingsBuilt = new int[2], buildingsRazed = new int[2],
            enemiesKilled = new int[2], unitsLost = new int[2], buildingsLost = new int[2];
    }

    // Read-only totals for one team, for the end-of-match screen. Army and Military are derived from the live units
    // (Phaser match-scoring.ts): non-worker units alive now, and their training gold cost.
    public readonly struct TeamStats
    {
        public readonly int Gold, Wood, Stone, UnitsTrained, TroopsTrained, BuildingsBuilt, BuildingsRazed, EnemiesKilled, UnitsLost, BuildingsLost, Army, Military, SinceTick;
        public TeamStats(MatchStats m, int team, int army, int military)
        {
            Gold = m.gathered[team * 3]; Wood = m.gathered[team * 3 + 1]; Stone = m.gathered[team * 3 + 2];
            UnitsTrained = m.unitsTrained[team]; TroopsTrained = m.troopsTrained[team]; BuildingsBuilt = m.buildingsBuilt[team];
            BuildingsRazed = m.buildingsRazed[team]; EnemiesKilled = m.enemiesKilled[team]; UnitsLost = m.unitsLost[team];
            BuildingsLost = m.buildingsLost[team]; Army = army; Military = military; SinceTick = m.sinceTick;
        }
    }

    public static class FirstMatchStats
    {
        public const int Version = 1;

        // Normalises the field: a missing (version 0) or damaged block restarts at zero from the current tick. A newer
        // version with well-formed arrays is kept as is. Pure: depends only on the state; never touches gameplay fields.
        public static MatchStats Ensure(MatchState s)
        {
            var m = s.stats;
            if (m != null && m.version >= Version && Valid(m)) return m;
            s.stats = new MatchStats { version = Version, sinceTick = s.tick };
            return s.stats;
        }

        static bool Valid(MatchStats m)
        {
            if (m.sinceTick < 0 || !Ok(m.gathered, 6)) return false;
            foreach (var a in new[] { m.unitsTrained, m.troopsTrained, m.buildingsBuilt, m.buildingsRazed, m.enemiesKilled, m.unitsLost, m.buildingsLost })
                if (!Ok(a, 2)) return false;
            return true;
        }

        static bool Ok(int[] a, int length)
        {
            if (a == null || a.Length != length) return false;
            foreach (var v in a) if (v < 0) return false;
            return true;
        }

        // End-of-match screen hook: call after load or at the outcome; normalises an old save first.
        public static TeamStats Read(MatchState s, int team)
        {
            var m = Ensure(s); int army = 0, military = 0;
            foreach (var u in s.units)
            {
                if (u.team != team || u.hp <= 0 || !FirstMatchCombat.UsesPopulation(u.kind) || FirstMatchSimulation.IsWorker(u) || FirstMatchCorpses.IsSummoned(s, u.id)) continue; // AI-161d: match-scoring.ts:52 skips summoned skeletons
                army++; military += TrainingGold(u.kind);
            }
            return new TeamStats(m, team, army, military);
        }

        public static int TrainingGold(string kind) => FirstMatchTroops.GoldCost(kind); // AI-081 adds: Pikeman 105, Archer 90

        // Step hooks. Each is called at the point the Phaser server counts the same event.
        internal static void Delivered(MatchState s, int team, int resource, int amount) => s.stats.gathered[team * 3 + resource] += amount;

        internal static void Trained(MatchState s, int team, string kind)
        {
            s.stats.unitsTrained[team]++;
            if (!FirstMatchRaces.IsWorker(kind)) s.stats.troopsTrained[team]++; // AI-093: by role
        }

        internal static void Built(MatchState s, int team) => s.stats.buildingsBuilt[team]++;

        internal static void Destroyed(MatchState s, int attackerTeam, MatchUnit target, bool structure)
        {
            if (structure) { s.stats.buildingsRazed[attackerTeam]++; s.stats.buildingsLost[target.team]++; }
            else { s.stats.enemiesKilled[attackerTeam]++; s.stats.unitsLost[target.team]++; }
        }
    }
}
