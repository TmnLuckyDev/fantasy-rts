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

        public static int ApplyHit(string attackerKind, string targetKind, ref int targetHitPoints)
        {
            int damage = Math.Max(1, Damage(attackerKind) - Armor(targetKind));
            targetHitPoints -= damage;
            return damage;
        }

        public static bool UsesPopulation(string kind) =>
            kind == "Peasant" || kind == "Peon" || kind == "Footman" || kind == "Grunt" || kind == "Scout";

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

        public static int BaseRange(string kind) => kind == "Footman" ? 24 : kind == "Grunt" ? 23 : 0;

        public static int Radius(string kind)
        {
            if (kind == "Town Hall" || kind == "Great Hall") return 30;
            if (kind == "Barracks" || kind == "War Barracks") return 25;
            if (kind == "Farm" || kind == "Boar Farm") return 21;
            if (kind == "Footman" || kind == "Grunt") return 9;
            return 8;
        }

        public static bool InReach(string attackerKind, int ax, int ay, string targetKind, int tx, int ty)
        {
            int range = BaseRange(attackerKind);
            if (range <= 0) return false;
            long dx = tx - ax, dy = ty - ay, reach = range + Radius(targetKind);
            return (dx * dx + dy * dy) * UnitsPerCell * UnitsPerCell <= reach * reach;
        }

        // Edge separation used to rank automatic targets (Phaser `separation`); IEEE sqrt is exactly rounded.
        public static double Separation(int ax, int ay, string targetKind, int tx, int ty)
        {
            long dx = tx - ax, dy = ty - ay;
            return Math.Sqrt(dx * dx + dy * dy) * UnitsPerCell - Radius(targetKind);
        }

        // R17-U03: cooldown elapses every tick for every live combat unit (Phaser absolute `nextStrike`).
        public static void ElapseCooldown(ref int cooldown) { if (cooldown > 0) cooldown--; }

        static int Damage(string kind) => kind == "Footman" || kind == "Grunt" ? 15 : 0;

        static int Armor(string kind)
        {
            if (kind == "Town Hall" || kind == "Great Hall") return 5;
            if (kind == "Footman" || kind == "Grunt" || kind == "Barracks" || kind == "War Barracks") return 3;
            if (kind == "Farm" || kind == "Boar Farm") return 1; // R17-A36-05: AI-009 and units.ts
            return 0;
        }
    }
}
