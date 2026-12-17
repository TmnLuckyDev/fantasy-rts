using System;

namespace AshAndIron.Game.Rules
{
    public static class FirstMatchCombat
    {
        public const int StrikeCooldownTicks = 12;

        public static bool AdvanceCooldown(ref int cooldown)
        {
            if (cooldown > 0) cooldown--;
            return cooldown == 0;
        }

        public static int ApplyHit(string attackerKind, string targetKind, ref int targetHitPoints) => ApplyHit(attackerKind, targetKind, ref targetHitPoints, 0);

        // AI-130: `bonus` is attack research minus armor research (FirstMatchProgression); the floor stays 1 (match.ts:1925).
        public static int ApplyHit(string attackerKind, string targetKind, ref int targetHitPoints, int bonus) => ApplyHit(attackerKind, targetKind, ref targetHitPoints, bonus, 100);

        // AI-161d (match.ts:1922-1926 incomingDamage): `percent` scales the damage before the floor (Shield Wall 70), rounded as Math.round.
        public static int ApplyHit(string attackerKind, string targetKind, ref int targetHitPoints, int bonus, int percent)
        {
            int damage = Scaled(Damage(attackerKind) - Armor(targetKind) + bonus + SiegeAdjust(attackerKind, targetKind), percent);
            targetHitPoints -= damage;
            return damage;
        }

        public static int Scaled(int raw, int percent) => Math.Max(1, percent == 100 || raw <= 0 ? raw : (raw * percent + 50) / 100);

        // AI-093: every unit role uses population (FirstMatchRaces).
        public static bool UsesPopulation(string kind) => FirstMatchRaces.UsesPopulation(kind);

        public static string ResolveOutcome(bool humanHeadquartersAlive, bool orcHeadquartersAlive)
        {
            if (!humanHeadquartersAlive && !orcHeadquartersAlive) return "Draw";
            if (!orcHeadquartersAlive) return "Victory";
            if (!humanHeadquartersAlive) return "Defeat";
            return "";
        }

        public static bool CanAcceptGameplay(string outcome) => string.IsNullOrEmpty(outcome);

        // AI-036 (R17-U02): one reach predicate for every strike. AI-009 melee reach is base range + target radius in
        // simulation units (32 per cell), compared on squared integers so no float enters the rule.
        public const int UnitsPerCell = 32;

        internal const int ElfAmbushRevealTicks = 60;

        internal static void RevealAmbusher(MatchState s, MatchUnit unit)
        {
            if (FirstMatchRaces.HasElfAmbush(unit.kind)) unit.ambushRevealedUntil = s.tick + ElfAmbushRevealTicks;
        }

        // AI-172 (Phaser siegeBalance, units.ts:13): a Siege Engine reaches 211 against a structure, hits it for +16 and a unit for -4.
        public const int SiegeStructureRange = 211, SiegeStructureBonus = 16, SiegeUnitPenalty = 4;
        static bool IsSiege(string kind) => FirstMatchRaces.RoleOf(kind) == Role.Siege;
        public static int SiegeAdjust(string attackerKind, string targetKind) => !IsSiege(attackerKind) ? 0 : FirstMatchRaces.Of(targetKind).IsStructure ? SiegeStructureBonus : -SiegeUnitPenalty;

        // AI-093: per-kind combat values come from the FirstMatchRaces row.
        public static int BaseRange(string kind) => FirstMatchRaces.Of(kind).BaseRange;

        // AI-081: strike cooldown per kind (Phaser units.ts): Footman and Grunt 12, Pikeman 15, Archer 17.
        public static int CooldownTicks(string kind) => FirstMatchRaces.Of(kind).CooldownTicks;

        // AI-081: the square window, in cells, in which a pursuer looks for a free in-reach approach cell (2 for melee).
        public static int ReachCells(string kind) => ReachCells(kind, 0);
        public static int ReachCells(string kind, int rangeBonus) => Math.Max(2, (Math.Max(BaseRange(kind), FirstMatchRaces.RoleOf(kind) == Role.Siege ? SiegeStructureRange : 0) + rangeBonus + 30) / UnitsPerCell); // AI-130: + Ranged Reach

        // Halls 30, Barracks 25, Range 24 (F-081-01), Farm 21, Polearm 10, Blade and Ranged 9, others 8 (FirstMatchRaces).
        public static int Radius(string kind) => FirstMatchRaces.Of(kind).Radius;

        public static bool InReach(string attackerKind, int ax, int ay, string targetKind, int tx, int ty) => InReach(attackerKind, ax, ay, targetKind, tx, ty, 0);

        // AI-130: `rangeBonus` is the attacker team's Ranged Reach research in simulation units (FirstMatchProgression.RangeBonus).
        public static bool InReach(string attackerKind, int ax, int ay, string targetKind, int tx, int ty, int rangeBonus)
        {
            int range = BaseRange(attackerKind);
            if (IsSiege(attackerKind) && FirstMatchRaces.Of(targetKind).IsStructure) range = Math.Max(range, SiegeStructureRange); // AI-172: attackRange(structureTarget)
            if (range > 0) range += rangeBonus;
            if (range <= 0) return false;
            // D-094-01: an orthogonal neighbour is always in reach (cell quantization; Phaser closes to reach - 4 px). Diagonals (45.25) are not.
            long dx = tx - ax, dy = ty - ay, reach = Math.Max(range + Radius(targetKind), UnitsPerCell);
            return (dx * dx + dy * dy) * UnitsPerCell * UnitsPerCell <= reach * reach;
        }

        public static long Dist2(int ax, int ay, int tx, int ty) { long dx = tx - ax, dy = ty - ay; return dx * dx + dy * dy; }

        // Edge separation ranks automatic targets (Phaser `separation` = 32 * sqrt(d2) - radius). AI-219: compared exactly on integers (no sqrt, no float).
        // Returns the sign of sep(d1, kind1) - sep(d2, kind2). With c = r1 - r2 that is sign(32 sqrt(d1) - (32 sqrt(d2) + c)); both sides are
        // squared once their signs are known, so every term stays a long (d2 up to ~5e5 on a 512-cell map).
        public static int CompareSeparation(long d1, string kind1, long d2, string kind2)
        {
            long c = Radius(kind1) - Radius(kind2), b2 = 1024 * d2;
            if (c < 0 && b2 < c * c) return 1; // 32 sqrt(d2) + c < 0 <= 32 sqrt(d1)
            long m = 1024 * d1 - b2 - c * c, t = 64 * c; // sign(A^2 - B^2) = sign(m - t sqrt(d2))
            if (t == 0 || d2 == 0) return Math.Sign(m);
            long mm = m * m, tt = t * t * d2;
            if (t > 0) return m <= 0 ? -1 : Math.Sign(mm - tt);
            return m >= 0 ? 1 : Math.Sign(tt - mm);
        }

        // True when candidate (d2, kind) ranks before the best so far: smaller separation, ties by the caller's id rule.
        public static int CompareSeparation(MatchUnit a, MatchUnit ea, MatchUnit b, MatchUnit eb) => CompareSeparation(Dist2(a.x, a.y, ea.x, ea.y), ea.kind, Dist2(b.x, b.y, eb.x, eb.y), eb.kind);

        // AI-091: arrow flight in ticks, exact for Phaser max(2, ceil(distance_px / 24)) with 32-px cells: the smallest
        // n >= 2 with 9 n^2 >= 16 d2, d2 the squared cell distance at launch. d2 0-2: 2, 3-5: 3, 6-9: 4, 10-14: 5, 15-20: 6, 21-27: 7.
        public static int FlightTicks(int d2)
        {
            int n = 2; while (9L * n * n < 16L * d2) n++;
            return n;
        }

        // R17-U03: cooldown elapses every tick for every live combat unit (Phaser absolute `nextStrike`).
        public static void ElapseCooldown(ref int cooldown) { if (cooldown > 0) cooldown--; }

        static int Damage(string kind) => FirstMatchRaces.Of(kind).Damage;

        // R17-A36-05 (AI-009 and units.ts) and AI-081 armor, per FirstMatchRaces row.
        public static int Armor(string kind) => FirstMatchRaces.Of(kind).Armor;
    }
}
