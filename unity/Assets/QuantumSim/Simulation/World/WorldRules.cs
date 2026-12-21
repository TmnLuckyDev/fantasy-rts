// AI-237: the rule tables the world reads, resolved once from the generated RulesTables (AI-233). Roles are the oracle's FirstMatchRaces Role order.
// A unit's kind text is a function of its seat's race and its role (the oracle's rule: "an entity's race always comes from its team").
// Static readonly data only: nothing here changes after the type initialiser, so it is safe on every client and thread.
namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;

    public static class WorldRules
    {
        public const int Worker = 0, Blade = 1, Polearm = 2, Ranged = 3, Scout = 4, Headquarters = 5, Barracks = 6, Range = 7, Farm = 8, Smithy = 9, Tower = 10, Wall = 11,
            Siege = 12, Elite = 13, Heavy = 14, Vanguard = 15, Pathfinder = 16, Marksman = 17, Settlement = 18, Port = 19, Transport = 20, Warship = 21, Support = 22, RoleCount = 23;
        public const int Human = 0, Orc = 1, Dwarf = 2, Elf = 3, Undead = 4;
        public const int Gold = 0, Wood = 1, Stone = 2;

        public static readonly string[] RaceIds = { "human", "orc", "dwarf", "elf", "undead" };
        static readonly string[][] kinds = new string[RaceIds.Length][];
        static readonly RulesTables.KindRow[][] rows = new RulesTables.KindRow[RaceIds.Length][];

        static WorldRules()
        {
            if (RulesTables.Roles.Count != RoleCount) throw new InvalidOperationException("Role table out of step with WorldRules.");
            for (int r = 0; r < RaceIds.Length; r++)
            {
                var race = RulesTables.Races[RaceIds[r]];
                if (race.Index != r) throw new InvalidOperationException("Race index out of step with WorldRules.");
                kinds[r] = new string[RoleCount]; rows[r] = new RulesTables.KindRow[RoleCount];
                for (int role = 0; role < RoleCount; role++) { kinds[r][role] = race.KindByRole[role]; rows[r][role] = RulesTables.Kinds[kinds[r][role]]; }
            }
        }

        // -1 for an unknown id (the oracle then falls back field by field, see WorldSim.ResolveSetup).
        public static int RaceIndex(string id) { for (int i = 0; i < RaceIds.Length; i++) if (RaceIds[i] == id) return i; return -1; }

        public static string Kind(int race, int role) => kinds[race][role];
        public static RulesTables.KindRow Row(int race, int role) => rows[race][role];
        public static int Pace(int race, int role) => rows[race][role].Pace;
        public static int SpawnHp(int race, int role) => rows[race][role].Hp;

        public static bool IsBuilding(int role) => role == Barracks || role == Range || role == Farm || role == Smithy || role == Tower || role == Wall || role == Settlement || role == Port || role == Elite;
        public static bool IsStructure(int role) => role == Headquarters || IsBuilding(role);
        public static bool IsHero(int role) => role == Vanguard || role == Pathfinder;
        public static bool IsCombat(int role) => role == Blade || role == Polearm || role == Ranged || role == Siege || role == Heavy || role == Vanguard || role == Pathfinder || role == Marksman || role == Warship;

        // FirstMatchRaces.LoadAmount: a Dwarf stone load is round(base * 1.15), an Undead load round(base * 0.9) (halves up), every other load is the base. Integer form of the oracle's
        // Math.Round(.., AwayFromZero) and (base * 90 + 50) / 100.
        public static int LoadAmount(int race, int resource, int baseAmount) =>
            resource == Stone && race == Dwarf ? (baseAmount * 115 + 50) / 100 : race == Undead ? (baseAmount * 90 + 50) / 100 : baseAmount;
    }
}
