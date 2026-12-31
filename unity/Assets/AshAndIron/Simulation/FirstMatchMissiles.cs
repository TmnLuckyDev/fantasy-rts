using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-091 (AI-086 card, D-133-05; Phaser server/match.ts:83, 1467-1472, 1911-1914, hit 1935+): an arrow in flight.
    // `kind` and `team` are copied at launch, so the damage and the stats credit do not depend on the shooter still living.
    [Serializable]
    public sealed class MatchMissile { public int attacker, team, target, arrives; public string kind; }

    // Optional, versioned save block (the AI-080 pattern; `revision` stays 1). A save without it loads as version 0 and
    // Ensure makes it version 1 with an empty list: builds before AI-091 applied all damage on the strike tick.
    [Serializable]
    public sealed class MatchMissiles { public int version; public List<MatchMissile> list = new List<MatchMissile>(); }

    public static class FirstMatchMissiles
    {
        public const int Version = 1, MaxFlightTicks = 7, MaxResearchedFlightTicks = 12, LongReach = 127; // AI-161b: a shooter reaching past the Human Archer's 127 flies up to 12 // AI-130: a tower, or a team with Ranged Reach (tower at Reach 5: d2 <= 75), flies up to 12

        // Normalises s.missiles. Pure, never throws, touches only `s.missiles`. Missing or version 0 -> version 1, empty.
        // Damaged entries (null, unknown or non-ranged kind, team not 0/1, arrives <= 0 or > tick + 7, or a second arrow from
        // the same shooter: cooldown 17 > flight 7) are dropped in list order; the rest keep their order.
        public static MatchMissiles Ensure(MatchState s)
        {
            var m = s.missiles;
            if (m == null || m.version < Version) return s.missiles = new MatchMissiles { version = Version };
            if (m.list == null) { m.list = new List<MatchMissile>(); return m; }
            for (int i = 0; i < m.list.Count; i++)
                if (!Valid(s, m.list, i, s.tick)) { m.list = Clean(s, m.list, s.tick); break; }
            return m;
        }

        static List<MatchMissile> Clean(MatchState s, List<MatchMissile> list, int tick)
        {
            var kept = new List<MatchMissile>();
            foreach (var e in list) { kept.Add(e); if (!Valid(s, kept, kept.Count - 1, tick)) kept.RemoveAt(kept.Count - 1); }
            return kept;
        }

        static bool Valid(MatchState s, List<MatchMissile> list, int i, int tick)
        {
            var e = list[i];
            if (e == null || !(FirstMatchTroops.IsRanged(e.kind) || FirstMatchRaces.IsHeadquarters(e.kind) || FirstMatchRaces.RoleOf(e.kind) == Role.Tower) || (e.team != 0 && e.team != 1) || e.arrives <= 0 || e.arrives > tick + MaxFlight(s, e)) return false;
            for (int j = 0; j < i; j++) if (list[j] != null && list[j].attacker == e.attacker) return false;
            return true;
        }

        // AI-130: 7 for a Ranged unit of a team without Ranged Reach (unchanged); 12 for a tower or once the team has Reach.
        static int MaxFlight(MatchState s, MatchMissile e) =>
            FirstMatchRaces.RoleOf(e.kind) == Role.Tower || FirstMatchRaces.RoleOf(e.kind) == Role.Siege /* AI-172: 211 reach */ || FirstMatchRaces.RoleOf(e.kind) == Role.Pathfinder /* AI-186: 158 reach */ || FirstMatchRaces.RoleOf(e.kind) == Role.Marksman /* AI-183: 151 reach */ || FirstMatchCombat.BaseRange(e.kind) > LongReach /* AI-161b: Sylvan Archer 140 */ || FirstMatchProgression.Level(s, e.team, FirstMatchProgression.Reach) > 0 ? MaxResearchedFlightTicks : MaxFlightTicks;

        // Launch (Phaser fight): the arrow is appended; no damage now.
        internal static void Launch(MatchState s, MatchUnit a, MatchUnit b) =>
            s.missiles.list.Add(new MatchMissile { attacker = a.id, team = a.team, kind = a.kind, target = b.id, arrives = s.tick + FirstMatchCombat.FlightTicks((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y)) });

        // Called by Step right after tick++ (Phaser order): every arrow due lands, in insertion order. A target that is gone or
        // dead wastes the arrow. Landing homes: no reach or fog check.
        internal static void Land(MatchState s, Action<MatchState, MatchMissile, MatchUnit, Action<int, int>> hit, Action<int, int> strike)
        {
            var list = s.missiles.list; if (list.Count == 0) return;
            List<MatchMissile> due = null;
            s.dueMissiles?.Clear();
            for (int i = 0; i < list.Count; i++)
                if (list[i].arrives <= s.tick) { (due ??= s.dueMissiles ??= new List<MatchMissile>()).Add(list[i]); list.RemoveAt(i); i--; }
            if (due == null) return;
            foreach (var e in due)
            {
                var b = FirstMatchSimulation.AttackTarget(s, e.target);
                if (b == null || b.hp <= 0) continue; // wasted: no damage, stat or population change
                hit(s, e, b, strike);
            }
            due.Clear();
        }
    }
}
