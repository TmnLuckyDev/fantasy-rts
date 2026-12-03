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
            kind == "Peasant" || kind == "Peon" || kind == "Footman" || kind == "Grunt";

        public static string ResolveOutcome(bool humanHeadquartersAlive, bool orcHeadquartersAlive)
        {
            if (!humanHeadquartersAlive && !orcHeadquartersAlive) return "Draw";
            if (!orcHeadquartersAlive) return "Victory";
            if (!humanHeadquartersAlive) return "Defeat";
            return "";
        }

        public static bool CanAcceptGameplay(string outcome) => string.IsNullOrEmpty(outcome);

        static int Damage(string kind) => kind == "Footman" || kind == "Grunt" ? 15 : 0;

        static int Armor(string kind)
        {
            if (kind == "Town Hall" || kind == "Great Hall") return 5;
            if (kind == "Footman" || kind == "Grunt" || kind == "Barracks" || kind == "War Barracks") return 3;
            return 0;
        }
    }
}
