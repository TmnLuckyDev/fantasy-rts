namespace AshAndIron.QuantumData
{
    // Role indices are shared by FirstMatchRaces.Role and WorldRules.
    public static class SoldierCounters
    {
        public const int Close = 1, Guard = 2, Shooter = 3, Rear = 4;
        static readonly byte[] Groups = { 0, Close, Guard, Shooter, 0, 0, 0, 0, 0, 0, 0, 0, Rear, 0, Close, 0, 0, Shooter, 0, 0, 0, 0, Rear };
        static readonly byte[,] ExtraPercent =
        {
            { 0,  0,  0,  0,  0 },
            { 0,  0,  0, 15, 15 },
            { 0, 15,  0,  0,  0 },
            { 0,  0, 15,  0,  0 },
            { 0,  0,  0,  0,  0 }
        };

        public static int Group(int role) => (uint)role < Groups.Length ? Groups[role] : 0;
        public static int Bonus(int attackerRole, int targetRole) => ExtraPercent[Group(attackerRole), Group(targetRole)];

        public static int Adjust(int attackerRole, int targetRole, int damage)
        {
            int bonus = Bonus(attackerRole, targetRole);
            return bonus == 0 ? damage : (damage * (100 + bonus) + 50) / 100;
        }

        public static readonly string Fingerprint = HashTable();

        static string HashTable()
        {
            uint hash = 2166136261;
            foreach (byte value in Groups) hash = unchecked((hash ^ value) * 16777619);
            foreach (byte value in ExtraPercent) hash = unchecked((hash ^ value) * 16777619);
            return hash.ToString("x8");
        }
    }
}
