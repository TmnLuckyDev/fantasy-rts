using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-093 (D3): race-neutral roles. Code only, never serialised (saves keep the kind display strings).
    public enum Role { Worker, Blade, Polearm, Ranged, Scout, Headquarters, Barracks, Range, Farm }

    // AI-093 step 1: the race table. Each kind display string (the stored id) maps to one role and one stats row, and
    // every rule asks by role or reads the row. An entity's race always comes from its team (RaceOf), never from its
    // kind: "Scout" is the same id in both races. Values are AI-009 / AI-081 / AI-099 (Human) and Phaser units.ts (Orc);
    // the Orc Cleaver, Spearman and Hunting Grounds rows are new (D3). A field that does not apply to a row (a unit's
    // build cost, a building's train ticks) answers the AI-009 default the rules have always used for it.
    // The table is a registry keyed by race id: a later race (dwarf, elf, undead) is one more Define block with its nine
    // role kinds and rows; no rule changes. A kind id shared by races (Scout) must carry the same row in each of them.
    public static class FirstMatchRaces
    {
        public const string Human = "human", Orc = "orc";
        // D1 (A): the player always holds seat 0 (west), the computer seat 1 (east). Constants, not stored fields.
        public const int PlayerTeam = 0, ComputerTeam = 1;

        public const string Peasant = "Peasant", Footman = "Footman", Pikeman = "Pikeman", Archer = "Archer", Scout = "Scout",
            TownHall = "Town Hall", Barracks = "Barracks", ArcheryRange = "Archery Range", Farm = "Farm";
        public const string Peon = "Peon", Grunt = "Grunt", Cleaver = "Cleaver", Spearman = "Spearman",
            GreatHall = "Great Hall", WarBarracks = "War Barracks", HuntingGrounds = "Hunting Grounds", BoarFarm = "Boar Farm";

        // AI-009 defaults for a field a row does not use, and for an unknown kind.
        const int DefaultUnitHp = 96, DefaultRadius = 8, DefaultSight = 5, DefaultBuildRadius = 16;

        public sealed class Stats
        {
            public readonly Role? Role, Producer;
            public readonly int Hp, Damage, Armor, BaseRange, Radius, CooldownTicks, Sight, Gold, Wood, Stone, Ticks, FoundationHp, BuildRadius;

            public Stats(Role? role, Role? producer, int hp, int damage, int armor, int baseRange, int radius, int cooldown, int sight,
                int gold, int wood, int stone, int ticks, int foundationHp, int buildRadius)
            {
                Role = role; Producer = producer; Hp = hp; Damage = damage; Armor = armor; BaseRange = baseRange; Radius = radius;
                CooldownTicks = cooldown; Sight = sight; Gold = gold; Wood = wood; Stone = stone; Ticks = ticks; FoundationHp = foundationHp; BuildRadius = buildRadius;
            }

            public bool IsUnit => Role != null && Role <= Rules.Role.Scout;
            public bool IsBuilding => Role == Rules.Role.Barracks || Role == Rules.Role.Range || Role == Rules.Role.Farm;
            public bool IsStructure => IsBuilding || Role == Rules.Role.Headquarters;
        }

        const int Cd = FirstMatchCombat.StrikeCooldownTicks;

        // Unit: hp, damage, armor, base range, radius, cooldown, sight, gold, train ticks. The producer role follows the role.
        static Stats Unit(Role role, int hp, int damage, int armor, int range, int radius, int cooldown, int sight, int gold, int ticks) =>
            new Stats(role, role == Role.Ranged ? Role.Range : role == Role.Blade || role == Role.Polearm ? Role.Barracks : Role.Headquarters,
                hp, damage, armor, range, radius, cooldown, sight, gold, 0, 0, ticks, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);

        // Structure: hp, armor, radius, sight, wood, stone, build ticks, foundation hp, placement radius.
        static Stats Structure(Role role, int hp, int armor, int radius, int sight, int wood, int stone, int ticks, int foundation, int buildRadius) =>
            new Stats(role, null, hp, 0, armor, 0, radius, Cd, sight, 0, wood, stone, ticks, foundation, buildRadius);

        static readonly Stats Unknown = new Stats(null, null, DefaultUnitHp, 0, 0, 0, DefaultRadius, Cd, DefaultSight,
            0, 0, 0, 0, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);

        // Race id -> kind per role (indexed by (int)Role); kind id -> row. Filled once, in Define order; read only after.
        static readonly Dictionary<string, string[]> KindsByRace = new Dictionary<string, string[]>();
        static readonly Dictionary<string, Stats> Rows = new Dictionary<string, Stats>();
        static readonly List<string> RaceIds = new List<string>(), AllKinds = new List<string>();

        // Registers one race: its nine kinds and rows, in Role order.
        static void Define(string race, params (string kind, Stats row)[] roles)
        {
            var kinds = new string[roles.Length];
            for (int i = 0; i < roles.Length; i++)
            {
                kinds[i] = roles[i].kind;
                if (Rows.ContainsKey(roles[i].kind)) continue; // a shared id (Scout) keeps its first row
                Rows[roles[i].kind] = roles[i].row; AllKinds.Add(roles[i].kind);
            }
            KindsByRace[race] = kinds; RaceIds.Add(race);
        }

        static FirstMatchRaces()
        {
            // Human: AI-009, AI-081 (Pikeman, Archer, Archery Range), AI-074 (Scout), AI-099 (Peasant).
            Define(Human,
                (Peasant, Unit(Role.Worker, FirstMatchTroops.PeasantHp, 0, 0, 0, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (Footman, Unit(Role.Blade, 96, 15, 3, 24, 9, Cd, DefaultSight, FirstMatchEconomy.FootmanGoldCost, FirstMatchSimulation.ProductionTicks)),
                (Pikeman, Unit(Role.Polearm, FirstMatchTroops.PikemanHp, 19, 4, 34, 10, 15, FirstMatchTroops.PikemanSight, FirstMatchTroops.PikemanGold, FirstMatchTroops.PikemanTicks)),
                (Archer, Unit(Role.Ranged, FirstMatchTroops.ArcherHp, 13, 1, 127, 9, 17, FirstMatchTroops.ArcherSight, FirstMatchTroops.ArcherGold, FirstMatchTroops.ArcherTicks)),
                (Scout, ScoutRow()),
                (TownHall, HallRow()),
                (Barracks, BarracksRow()),
                (ArcheryRange, RangeRow()),
                (Farm, FarmRow()));
            // Orc: Phaser units.ts. Peon as Peasant (55 HP, 60 gold); Grunt 94 HP, range 23; Cleaver 118 HP, armor 3, the rest
            // as Pikeman; Spearman range 123, the rest as Archer; buildings as the Human ones.
            Define(Orc,
                (Peon, Unit(Role.Worker, FirstMatchTroops.PeasantHp, 0, 0, 0, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (Grunt, Unit(Role.Blade, 94, 15, 3, 23, 9, Cd, DefaultSight, FirstMatchEconomy.FootmanGoldCost, FirstMatchSimulation.ProductionTicks)),
                (Cleaver, Unit(Role.Polearm, 118, 19, 3, 34, 10, 15, FirstMatchTroops.PikemanSight, FirstMatchTroops.PikemanGold, FirstMatchTroops.PikemanTicks)),
                (Spearman, Unit(Role.Ranged, FirstMatchTroops.ArcherHp, 13, 1, 123, 9, 17, FirstMatchTroops.ArcherSight, FirstMatchTroops.ArcherGold, FirstMatchTroops.ArcherTicks)),
                (Scout, ScoutRow()),
                (GreatHall, HallRow()),
                (WarBarracks, BarracksRow()),
                (HuntingGrounds, RangeRow()),
                (BoarFarm, FarmRow()));
        }

        static Stats ScoutRow() => Unit(Role.Scout, FirstMatchScout.Hp, 0, 0, 0, DefaultRadius, Cd, FirstMatchScout.Sight, FirstMatchScout.GoldCost, FirstMatchScout.TrainTicks);
        static Stats HallRow() => Structure(Role.Headquarters, 1500, 5, 30, 6, 0, 0, 0, FirstMatchEconomy.BarracksInitialHitPoints, 30);
        static Stats BarracksRow() => Structure(Role.Barracks, FirstMatchEconomy.BarracksMaxHitPoints, 3, 25, FirstMatchTroops.RangeSight, FirstMatchEconomy.BarracksWoodCost,
            FirstMatchEconomy.BarracksStoneCost, FirstMatchEconomy.BarracksBuildTicks, FirstMatchEconomy.BarracksInitialHitPoints, 20);
        static Stats RangeRow() => Structure(Role.Range, FirstMatchTroops.RangeHp, 2, 24, FirstMatchTroops.RangeSight, FirstMatchTroops.RangeWood,
            FirstMatchTroops.RangeStone, FirstMatchTroops.RangeBuildTicks, FirstMatchTroops.RangeFoundationHp, 19);
        static Stats FarmRow() => Structure(Role.Farm, 310, 1, 21, FirstMatchTroops.RangeSight, FirstMatchEconomy.FarmWoodCost,
            FirstMatchEconomy.FarmStoneCost, FirstMatchEconomy.FarmBuildTicks, FirstMatchEconomy.BarracksInitialHitPoints, 16);

        // The registered race ids, in Define order, and every kind id in the table (a shared id once).
        public static IReadOnlyList<string> Races => RaceIds;
        public static IReadOnlyList<string> Kinds => AllKinds;
        public static bool IsRace(string race) => race != null && KindsByRace.ContainsKey(race);

        // The kind a race fields in a role, e.g. Kind("orc", Role.Barracks) == "War Barracks". An unknown race id answers the
        // Human kind, so a rule never throws (step 2's Ensure repairs the seat before any rule reads it).
        public static string Kind(string race, Role role) => (race != null && KindsByRace.TryGetValue(race, out var k) ? k : KindsByRace[Human])[(int)role];

        // Step 1: the races are still implicitly {human, orc} by seat. Step 2 reads the saved seats block here.
        public static string RaceOf(MatchState s, int team) => team == ComputerTeam ? Orc : Human;

        public static Stats Of(string kind) => kind != null && Rows.TryGetValue(kind, out var row) ? row : Unknown;
        public static Role? RoleOf(string kind) => Of(kind).Role;

        public static bool IsWorker(string kind) => RoleOf(kind) == Role.Worker;
        public static bool IsCombat(string kind) { var r = RoleOf(kind); return r == Role.Blade || r == Role.Polearm || r == Role.Ranged; }
        public static bool IsHeadquarters(string kind) => RoleOf(kind) == Role.Headquarters;
        public static bool IsFarm(string kind) => RoleOf(kind) == Role.Farm;
        public static bool UsesPopulation(string kind) => Of(kind).IsUnit;

        // Per-kind rule values, with the AI-009 answer for a field that does not apply to the row.
        public static int MaxHp(string kind) { var r = Of(kind); return r.IsUnit ? r.Hp : DefaultUnitHp; }
        public static int GoldCost(string kind) => Of(kind).Gold;
        public static int TrainTicks(string kind) { var r = Of(kind); return r.IsUnit ? r.Ticks : FirstMatchSimulation.ProductionTicks; }
        public static int BuildMaxHp(string kind) { var r = Of(kind); return r.IsBuilding ? r.Hp : FirstMatchEconomy.BarracksMaxHitPoints; }
        public static int BuildTicks(string kind) { var r = Of(kind); return r.IsBuilding ? r.Ticks : FirstMatchEconomy.BarracksBuildTicks; }
        public static int BuildWood(string kind) { var r = Of(kind); return r.IsBuilding ? r.Wood : FirstMatchEconomy.BarracksWoodCost; }
        public static int BuildStone(string kind) { var r = Of(kind); return r.IsBuilding ? r.Stone : FirstMatchEconomy.BarracksStoneCost; }
        public static int FoundationHp(string kind) => Of(kind).FoundationHp;
        public static int RepairMaxHp(string kind) { var r = Of(kind); return r.IsStructure ? r.Hp : FirstMatchEconomy.BarracksMaxHitPoints; }
        // The starting / spawn HP of any kind: a unit's MaxHp, a structure's full HP (a Hall 1500).
        public static int SpawnHp(string kind) { var r = Of(kind); return r.IsUnit || r.IsStructure ? r.Hp : DefaultUnitHp; }

        // The trained kind for a producer of `team` at queue role `role` (Barracks: Blade / Polearm, Range: Ranged,
        // Headquarters: Scout / Worker), named by the team's race.
        public static string Trained(MatchState s, int team, Role role) => Kind(RaceOf(s, team), role);
    }
}
