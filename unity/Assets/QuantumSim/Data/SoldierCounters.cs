namespace AshAndIron.QuantumData
{
    // Race and role indices are shared by FirstMatchRaces and WorldRules.
    public static class SoldierCounters
    {
        const int Blade = 1, Polearm = 2, Heavy = 14;
        // det-ok: Fixed soldier strengths, read by race index and never written.
        static readonly (byte Role, byte Percent)[] GuardStrengths =
        {
            (Polearm, 5), // Human
            (Polearm, 15), // Orc
            (Polearm, 15), // Dwarf
            (Polearm, 35), // Elf
            (Polearm, 0)  // Undead
        };

        public static int Bonus(int attackerRace, int attackerRole, int targetRole)
        {
            if ((uint)attackerRace >= GuardStrengths.Length || (targetRole != Blade && targetRole != Heavy)) return 0;
            var strength = GuardStrengths[attackerRace];
            return attackerRole == strength.Role ? strength.Percent : 0;
        }

        public static int Adjust(int attackerRace, int attackerRole, int targetRole, int damage)
        {
            int bonus = Bonus(attackerRace, attackerRole, targetRole);
            return bonus == 0 ? damage : (damage * (100 + bonus) + 50) / 100;
        }

        public static readonly string Fingerprint = HashTable();

        static string HashTable()
        {
            uint hash = 2166136261;
            foreach (var targetRole in new[] { Blade, Heavy }) hash = unchecked((hash ^ (uint)targetRole) * 16777619);
            foreach (var strength in GuardStrengths)
            {
                hash = unchecked((hash ^ strength.Role) * 16777619);
                hash = unchecked((hash ^ strength.Percent) * 16777619);
            }
            return hash.ToString("x8");
        }
    }
}
