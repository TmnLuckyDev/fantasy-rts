using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-161c (Phaser match.ts:35-38, :145, :1454-1462, :1863-1889, :2013-2019): corpses and the summoned skeletons of Raise the Fallen.
    [Serializable]
    public sealed class MatchCorpse
    {
        public int id, x, y, expiresAt; // the fallen unit's id and cell; the corpse is gone from tick expiresAt on
    }

    [Serializable]
    public sealed class MatchSummon
    {
        public int unit, until; // a raised skeleton's id; it falls (and leaves no corpse) at tick until
    }

    // Optional, versioned save block: version 0 = no corpse ever dropped, so a Human / Orc match (and every older save) keeps the default block.
    [Serializable]
    public sealed class MatchCorpses
    {
        public int version;                                         // FirstMatchCorpses.Version = 1; 0 = unused
        public List<MatchCorpse> list = new List<MatchCorpse>();    // oldest first (Phaser Map insertion order)
        public List<MatchSummon> summoned = new List<MatchSummon>(); // raised skeletons alive, in raise order
    }

    // Corpses exist only while a seat is Undead (Phaser usesCorpses), so a Human / Orc match never writes the block. A land unit that falls
    // (not a ship, not embarked, not summoned) leaves a corpse on its cell for 34 s (680 ticks at 20 Hz, D-161-04 1:1); at 240 the oldest goes.
    // Raise the Fallen (the Necromancer's FirstMatchAbilities effect): the closest corpse the team sees within 125 px (+35 with an own finished
    // Graveyard within 150 px of the caster) that has room becomes the race's Blade for 30 s, at most 10 per team, population permitting.
    public static class FirstMatchCorpses
    {
        public const int Version = 1, LifetimeTicks = 34 * 20, SummonTicks = 30 * 20, Cap = 240, SummonLimit = 10, GraveyardReach = 150, GraveyardBonus = 35;
        public const string NoCorpse = "no_corpse", Limit = "summon_limit", Population = "population";

        public static bool Uses(MatchState s) => s != null && (FirstMatchRaces.RaceOf(s, 0) == FirstMatchRaces.Undead || FirstMatchRaces.RaceOf(s, 1) == FirstMatchRaces.Undead);

        static MatchCorpses Block(MatchState s)
        {
            var b = s.corpses ?? (s.corpses = new MatchCorpses());
            if (b.list == null) b.list = new List<MatchCorpse>(); if (b.summoned == null) b.summoned = new List<MatchSummon>();
            return b;
        }

        public static int Count(MatchState s) => s.corpses?.list?.Count ?? 0;
        public static bool IsSummoned(MatchState s, int unitId) { var l = s.corpses?.summoned; if (l == null) return false; foreach (var m in l) if (m != null && m.unit == unitId) return true; return false; }
        public static int SummonedUntil(MatchState s, int unitId) { var l = s.corpses?.summoned; if (l != null) foreach (var m in l) if (m != null && m.unit == unitId) return m.until; return 0; }

        public static int Active(MatchState s, int team)
        {
            int n = 0; var l = s.corpses?.summoned; if (l == null) return 0;
            foreach (var m in l) { var u = m == null ? null : FirstMatchSimulation.Find(s, m.unit); if (u != null && u.hp > 0 && u.team == team) n++; }
            return n;
        }

        // Called by FirstMatchSimulation.Step right before the fallen are removed: raised skeletons whose time is up fall (population freed, counted
        // lost, as Phaser destroy does), expired corpses go, and every other fallen land unit leaves its corpse. Nothing at all without an Undead seat.
        public static void Step(MatchState s)
        {
            if (!Uses(s)) return;
            var b = s.corpses;
            if (b != null && b.summoned != null && b.summoned.Count > 0)
                foreach (var m in b.summoned)
                {
                    var u = m == null ? null : FirstMatchSimulation.Find(s, m.unit);
                    if (u == null || u.hp <= 0 || m.until > s.tick) continue;
                    u.hp = 0; s.stats.unitsLost[u.team]++;
                    if (FirstMatchSimulation.UsesMatchPopulation(s, u)) s.used[u.team] = Math.Max(0, s.used[u.team] - FirstMatchTroops.Pop(u.kind));
                }
            if (b?.list != null)
                for (int i = b.list.Count - 1; i >= 0; i--)
                    if (b.list[i] == null || b.list[i].expiresAt <= s.tick) b.list.RemoveAt(i);
            foreach (var u in s.units)
            {
                if (u.hp > 0) continue;
                if (IsSummoned(s, u.id)) continue;
                var row = FirstMatchRaces.Of(u.kind); if (!row.IsUnit || FirstMatchRaces.IsShip(u.kind)) continue;
                b = Block(s); b.version = Version;
                if (b.list.Count >= Cap) b.list.RemoveAt(0);
                b.list.Add(new MatchCorpse { id = u.id, x = u.x, y = u.y, expiresAt = s.tick + LifetimeTicks });
            }
            if (b?.summoned != null)
                for (int i = b.summoned.Count - 1; i >= 0; i--)
                {
                    var m = b.summoned[i];
                    if (m == null || !(FirstMatchSimulation.Find(s, m.unit)?.hp > 0)) b.summoned.RemoveAt(i);
                }
        }

        // The Raise the Fallen effect (FirstMatchAbilities.Ability.Effect). "" raises a skeleton; a reason code refuses with the state unchanged.
        public static string Raise(MatchState s, MatchUnit caster, FirstMatchAbilities.Ability a)
        {
            int team = caster.team;
            if (Active(s, team) >= SummonLimit) return Limit;
            int radius = a.Radius; long reach2 = (long)GraveyardReach * GraveyardReach;
            foreach (var g in s.buildings)
                if (g.team == team && g.hp > 0 && g.order == "Ready" && FirstMatchRaces.IsFarm(g.kind) && Px2(caster.x - g.x, caster.y - g.y) <= reach2) { radius += GraveyardBonus; break; }
            MatchCorpse corpse = null; long closest = (long)radius * radius; int cx = 0, cy = 0;
            var list = s.corpses?.list;
            if (list != null)
                foreach (var c in list)
                {
                    if (c == null) continue;
                    long gap = Px2(c.x - caster.x, c.y - caster.y);
                    if (gap > closest || c.expiresAt <= s.tick || !Sees(s, team, c.x, c.y) || !Room(s, c.x, c.y, out int rx, out int ry)) continue;
                    closest = gap; corpse = c; cx = rx; cy = ry; // a later corpse at the same distance wins, as in Phaser's loop
                }
            if (corpse == null) return NoCorpse;
            string kind = FirstMatchRaces.Trained(s, team, Role.Blade); int pop = FirstMatchTroops.Pop(kind);
            if (s.used[team] + s.reserved[team] + pop > FirstMatchSimulation.PopulationLimit(s, team)) return Population;
            var b = Block(s); b.version = Version; b.list.Remove(corpse);
            var u = FirstMatchSimulation.Add(s, s.nextId++, team, kind, cx, cy, FirstMatchTroops.MaxHp(kind) + FirstMatchProgression.VitalityBonus(s, team, kind));
            s.used[team] += pop;
            b.summoned.Add(new MatchSummon { unit = u.id, until = s.tick + SummonTicks });
            return "";
        }

        // Player text for a refused cast.
        public static string Notice(string reason) => reason == NoCorpse ? "No corpse you can see within reach." : reason == Limit ? "Ten raised skeletons already walk." :
            reason == Population ? "Free population required." : "";

        static long Px2(int dx, int dy) => ((long)dx * dx + (long)dy * dy) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell;

        static bool Sees(MatchState s, int team, int x, int y) => FirstMatchSimulation.TeamSees(s, team, new MatchUnit { x = x, y = y, hp = 1, team = 1 - team });

        // Phaser canStand checks the ground only (units overlap there); Unity cells hold one unit, so the corpse cell or its nearest free
        // passable neighbour (ties by y, then x) is used, and a corpse ringed in by units cannot be raised.
        static bool Room(MatchState s, int x, int y, out int rx, out int ry)
        {
            rx = x; ry = y; if (!FirstMatchTerrain.IsPassable(s, x, y)) return false;
            if (!Taken(s, x, y)) return true;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx == 0 && dy == 0) || !FirstMatchTerrain.IsPassable(s, x + dx, y + dy) || Taken(s, x + dx, y + dy)) continue;
                rx = x + dx; ry = y + dy; return true;
            }
            return false;
        }

        static bool Taken(MatchState s, int x, int y) => s.units.Exists(v => v.hp > 0 && v.x == x && v.y == y) || s.buildings.Exists(v => v.hp > 0 && v.x == x && v.y == y);
    }
}
