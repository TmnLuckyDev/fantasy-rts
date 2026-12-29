using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-093 (D3): race-neutral roles. Code only, never serialised (saves keep the kind display strings).
    public enum Role { Worker, Blade, Polearm, Ranged, Scout, Headquarters, Barracks, Range, Farm, Smithy, Tower, Wall, Siege, Elite, Heavy, Vanguard, Pathfinder, Marksman, Settlement, Port, Transport, Warship, Support } // AI-161p: Support appended (Elf Druid, Undead Necromancer; Human, Orc and Dwarf share one untrainable row); AI-163a: Port (Harbor / War Port), Transport and Warship appended (trained at the Port); AI-169a: Settlement appended (one kind id for both races, like Wall); AI-183: Marksman appended (Crossbowman / Axe Thrower, trained at the Range); AI-186: Vanguard, Pathfinder (heroes) appended; AI-141: Heavy appended (Knight / Ogre, trained at the Elite building);  Elite appended (Stables / Ogre Den); AI-172: Siege appended (one kind id for both races, like Scout and Wall); AI-130: Smithy, Tower appended; AI-123: Wall appended (one kind id for both races, like Scout)

    // AI-093 step 1: the race table. Each kind display string (the stored id) maps to one role and one stats row, and
    // every rule asks by role or reads the row. An entity's race always comes from its team (RaceOf), never from its
    // kind: "Scout" is the same id in both races. Values are AI-009 / AI-081 / AI-099 (Human) and Phaser units.ts (Orc);
    // the Orc Cleaver, Spearman and Hunting Grounds rows are new (D3). A field that does not apply to a row (a unit's
    // build cost, a building's train ticks) answers the AI-009 default the rules have always used for it.
    // The table is a registry keyed by race id: a later race (dwarf, elf, undead) is one more Define block with its nine
    // role kinds and rows; no rule changes. A kind id shared by races (Scout) must carry the same row in each of them.
    // AI-093 step 2 (D2): the race of each seat and the computer difficulty. Optional, versioned save block (the AI-080
    // pattern): a save without it loads with version 0 and FirstMatchRaces.Ensure infers it. Ids are lower-case strings
    // equal to Phaser's Race and Difficulty ids (no enum: JsonUtility writes enums as ints).
    [Serializable]
    public sealed class MatchSeats
    {
        public int version;                                           // FirstMatchRaces.SeatsVersion = 1; 0 = missing (pre-AI-093 save)
        public string[] races = { MatchSetup.Human, MatchSetup.Orc }; // by team: [0] player seat (west), [1] computer seat (east)
        public string difficulty = MatchSetup.Normal;                 // computer seat: "easy" | "normal" | "hard" (used from AI-094)
        public string computerStyle = MatchSetup.Balanced;            // AI-136: computer seat; "" (and older saves) = Balanced
    }

    // AI-161p: partial, one file per new race (FirstMatchRaces.Dwarf.cs, .Elf.cs, .Undead.cs) so the race cards touch disjoint files.
    public static partial class FirstMatchRaces
    {
        public const string Human = "human", Orc = "orc";
        // AI-161p: the Phaser race ids of the three later races (protocol.ts Race). Registered only once their Define block lands.
        public const string Dwarf = "dwarf", Elf = "elf", Undead = "undead";
        // Phaser's race order (protocol.ts races), the setup screen's order; a race is playable only when IsRace answers true.
        // det-ok: Fixed faction index order. Current callers only read the array.
        public static readonly string[] AllRaceIds = { Human, Orc, Dwarf, Elf, Undead };
        // D1 (A): the player always holds seat 0 (west), the computer seat 1 (east). Constants, not stored fields.
        public const int PlayerTeam = 0, ComputerTeam = 1;
        public const int SeatsVersion = 1;

        public const string Peasant = "Peasant", Footman = "Footman", Pikeman = "Pikeman", Archer = "Archer", Scout = "Scout",
            TownHall = "Town Hall", Barracks = "Barracks", ArcheryRange = "Archery Range", Farm = "Farm", Blacksmith = "Blacksmith", GuardTower = "Guard Tower", Wall = "Wall"; // AI-123: the Wall id is shared by both races (one row)
        public const string Peon = "Peon", Grunt = "Grunt", Cleaver = "Cleaver", Spearman = "Spearman",
            GreatHall = "Great Hall", WarBarracks = "War Barracks", HuntingGrounds = "Hunting Grounds", BoarFarm = "Boar Farm", WarForge = "War Forge", WatchTower = "Watch Tower";

        // AI-009 defaults for a field a row does not use, and for an unknown kind.
        const int DefaultUnitHp = 96, DefaultRadius = 8, DefaultSight = 5, DefaultBuildRadius = 16;

        public sealed class Stats
        {
            public readonly Role? Role, Producer;
            public readonly int Hp, Damage, Armor, BaseRange, Radius, CooldownTicks, Sight, Gold, Wood, Stone, Ticks, FoundationHp, BuildRadius;
            // AI-161p: ticks per cell step (FirstMatchSimulation.Pace; higher is slower), round(9 * 77 / Phaser speed) with the Footman 9.
            // 0 in the constructor takes the role default (DefaultPace), the values every pre-AI-161p kind had.
            public readonly int Pace;

            public Stats(Role? role, Role? producer, int hp, int damage, int armor, int baseRange, int radius, int cooldown, int sight,
                int gold, int wood, int stone, int ticks, int foundationHp, int buildRadius, int pace = 0)
            {
                Role = role; Producer = producer; Hp = hp; Damage = damage; Armor = armor; BaseRange = baseRange; Radius = radius;
                CooldownTicks = cooldown; Sight = sight; Gold = gold; Wood = wood; Stone = stone; Ticks = ticks; FoundationHp = foundationHp; BuildRadius = buildRadius;
                Pace = pace > 0 ? pace : DefaultPace(role);
            }

            // Every value equal (F-093-04: a kind id shared by races must carry one row).
            public bool SameAs(Stats o) => o != null && Role == o.Role && Producer == o.Producer && Hp == o.Hp && Damage == o.Damage && Armor == o.Armor &&
                BaseRange == o.BaseRange && Radius == o.Radius && CooldownTicks == o.CooldownTicks && Sight == o.Sight && Gold == o.Gold && Wood == o.Wood &&
                Stone == o.Stone && Ticks == o.Ticks && FoundationHp == o.FoundationHp && BuildRadius == o.BuildRadius && Pace == o.Pace;

            public bool IsUnit => Role != null && (Role <= Rules.Role.Scout || Role == Rules.Role.Siege || Role == Rules.Role.Heavy || Role == Rules.Role.Vanguard || Role == Rules.Role.Pathfinder || Role == Rules.Role.Marksman || Role == Rules.Role.Transport || Role == Rules.Role.Warship || Role == Rules.Role.Support); // AI-163a // AI-186 // AI-161p
            // AI-161p: a unit row some producer can train (the shared Human / Orc / Dwarf Support row has no producer).
            public bool IsTrainable => IsUnit && Producer != null;
            public bool IsBuilding => Role == Rules.Role.Settlement || Role == Rules.Role.Elite || Role == Rules.Role.Barracks || Role == Rules.Role.Range || Role == Rules.Role.Farm || Role == Rules.Role.Smithy || Role == Rules.Role.Tower || Role == Rules.Role.Wall || Role == Rules.Role.Port;
            public bool IsStructure => IsBuilding || Role == Rules.Role.Headquarters;
        }

        const int Cd = FirstMatchCombat.StrikeCooldownTicks;

        // Unit: hp, damage, armor, base range, radius, cooldown, sight, gold, train ticks. The producer role follows the role.
        static Stats Unit(Role role, int hp, int damage, int armor, int range, int radius, int cooldown, int sight, int gold, int ticks, int pace = 0) =>
            Unit(role, DefaultProducer(role), hp, damage, armor, range, radius, cooldown, sight, gold, ticks, pace);

        // AI-161p: the producer override (Undead Bone Archer at the Crypt = Barracks, Druid at the Elite, Necromancer at the Smithy; null = untrainable).
        static Stats Unit(Role role, Role? producer, int hp, int damage, int armor, int range, int radius, int cooldown, int sight, int gold, int ticks, int pace = 0, int wood = 0) =>
            new Stats(role, producer, hp, damage, armor, range, radius, cooldown, sight, gold, wood, 0, ticks, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius, pace);

        static Role? DefaultProducer(Role role) => role == Role.Support ? (Role?)null : role == Role.Ranged || role == Role.Marksman ? Role.Range : role == Role.Blade || role == Role.Polearm ? Role.Barracks :
            role == Role.Transport || role == Role.Warship ? Role.Port : role == Role.Siege || role == Role.Heavy ? Role.Elite : Role.Headquarters;

        // AI-161p: the Pace each role had before the per-row table (FirstMatchSimulation.Pace up to b6e53e0): Worker 8, Scout 5 (Phaser 148),
        // Transport 7 (100), Warship 8 (82), everything else 9 (Footman 77). The Knight row carries its own 7 (104).
        public static int DefaultPace(Role? role) => role == Role.Worker ? 8 : role == Role.Scout ? FirstMatchScout.Pace : role == Role.Transport ? 7 : role == Role.Warship ? 8 : 9;

        // Structure: hp, armor, radius, sight, wood, stone, build ticks, foundation hp, placement radius.
        static Stats Structure(Role role, int hp, int armor, int radius, int sight, int wood, int stone, int ticks, int foundation, int buildRadius) =>
            new Stats(role, null, hp, 0, armor, 0, radius, Cd, sight, 0, wood, stone, ticks, foundation, buildRadius);

        // det-ok: The fallback stat row has only readonly scalar fields.
        static readonly Stats Unknown = new Stats(null, null, DefaultUnitHp, 0, 0, 0, DefaultRadius, Cd, DefaultSight,
            0, 0, 0, 0, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);

        // Race id -> kind per role (indexed by (int)Role); kind id -> row. Filled once, in Define order; read only after.
        // det-ok: Race registration fills this lookup once. Kind queries use race and role keys.
        static readonly Dictionary<string, string[]> KindsByRace = new Dictionary<string, string[]>();
        // det-ok: Race registration fills the stat rows once. Rule queries use kind keys.
        static readonly Dictionary<string, Stats> Rows = new Dictionary<string, Stats>();
        // det-ok: Race registration appends entries in fixed order during static initialization.
        static readonly List<string> RaceIds = new List<string>(), AllKinds = new List<string>();

        // Registers one race: its nine kinds and rows, in Role order. Validates everything before it writes, so a rejected
        // Define leaves the registry unchanged. F-093-04: a kind id another race already uses (Scout) must bring an
        // identical row, otherwise Define throws instead of silently keeping the first row.
        static void Define(string race, params (string kind, Stats row)[] roles)
        {
            if (string.IsNullOrEmpty(race) || KindsByRace.ContainsKey(race)) throw new InvalidOperationException("Race id '" + race + "' is empty or already defined.");
            if (roles == null || roles.Length != Enum.GetValues(typeof(Role)).Length) throw new InvalidOperationException("Race '" + race + "' must define one kind per role.");
            var kinds = new string[roles.Length];
            for (int i = 0; i < roles.Length; i++)
            {
                var (kind, row) = roles[i];
                if (string.IsNullOrEmpty(kind) || row == null || row.Role != (Role)i) throw new InvalidOperationException("Race '" + race + "' role " + (Role)i + " has no matching kind row.");
                if (Rows.TryGetValue(kind, out var shared) && !shared.SameAs(row)) throw new InvalidOperationException("Kind '" + kind + "' is shared with another race but race '" + race + "' gives it a different stats row.");
                if (Array.IndexOf(kinds, kind) >= 0) throw new InvalidOperationException("Race '" + race + "' uses kind '" + kind + "' twice.");
                kinds[i] = kind;
            }
            for (int i = 0; i < roles.Length; i++)
                if (!Rows.ContainsKey(kinds[i])) { Rows[kinds[i]] = roles[i].row; AllKinds.Add(kinds[i]); }
            KindsByRace[race] = kinds; RaceIds.Add(race);
        }

        static FirstMatchRaces()
        {
            // Human: AI-009, AI-081 (Pikeman, Archer, Archery Range), AI-074 (Scout), AI-099 (Peasant).
            Define(Human,
                (Peasant, Unit(Role.Worker, FirstMatchTroops.PeasantHp, FirstMatchTroops.WorkerDamage, 0, FirstMatchTroops.WorkerRange, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (Footman, Unit(Role.Blade, 96, 15, 3, 24, 9, Cd, DefaultSight, FirstMatchEconomy.FootmanGoldCost, FirstMatchSimulation.ProductionTicks)),
                (Pikeman, Unit(Role.Polearm, FirstMatchTroops.PikemanHp, 19, 4, 34, 10, 15, FirstMatchTroops.PikemanSight, FirstMatchTroops.PikemanGold, FirstMatchTroops.PikemanTicks)),
                (Archer, Unit(Role.Ranged, FirstMatchTroops.ArcherHp, 13, 1, 127, 9, 17, FirstMatchTroops.ArcherSight, FirstMatchTroops.ArcherGold, FirstMatchTroops.ArcherTicks)),
                (Scout, ScoutRow()),
                (TownHall, HallRow()),
                (Barracks, BarracksRow()),
                (ArcheryRange, RangeRow()),
                (Farm, FarmRow()),
                (Blacksmith, SmithyRow()),
                (GuardTower, TowerRow()),
                (Wall, WallRow()),
                (SiegeEngine, SiegeRow()),
                (Stables, EliteRow()),
                (Knight, HeavyRow(12, 18, 7)),
                (AldrenTheWarden, VanguardRow()),
                (NeraThePathfinder, PathfinderRow()),
                (Crossbowman, Unit(Role.Marksman, 82, 24, 2, 151, 10, 24, FirstMatchTroops.ArcherSight, 135, 145)),
                (SettlementKind, SettlementRow()),
                (Harbor, PortRow()), (TransportShip, TransportRow()), (WarshipKind, WarshipRow()), (SupportKind, SupportRow()));
            // Orc: Phaser units.ts. Peon as Peasant (55 HP, 60 gold); Grunt 94 HP, range 23; Cleaver 118 HP, armor 3, the rest
            // as Pikeman; Spearman range 123, the rest as Archer; buildings as the Human ones.
            Define(Orc,
                (Peon, Unit(Role.Worker, FirstMatchTroops.PeasantHp, FirstMatchTroops.WorkerDamage, 0, FirstMatchTroops.WorkerRange, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (Grunt, Unit(Role.Blade, 94, 15, 3, 23, 9, Cd, DefaultSight, FirstMatchEconomy.FootmanGoldCost, FirstMatchSimulation.ProductionTicks)),
                (Cleaver, Unit(Role.Polearm, 118, 19, 3, 34, 10, 15, FirstMatchTroops.PikemanSight, FirstMatchTroops.PikemanGold, FirstMatchTroops.PikemanTicks)),
                (Spearman, Unit(Role.Ranged, FirstMatchTroops.ArcherHp, 13, 1, 123, 9, 17, FirstMatchTroops.ArcherSight, FirstMatchTroops.ArcherGold, FirstMatchTroops.ArcherTicks)),
                (Scout, ScoutRow()),
                (GreatHall, HallRow()),
                (WarBarracks, BarracksRow()),
                (HuntingGrounds, RangeRow()),
                (BoarFarm, FarmRow()),
                (WarForge, SmithyRow()),
                (WatchTower, TowerRow()),
                (Wall, WallRow()),
                (SiegeEngine, SiegeRow()),
                (OgreDen, EliteRow()),
                (Ogre, HeavyRow(13, 20, 9)),
                (GorakIronhand, VanguardRow()),
                (VeshaEmberbow, PathfinderRow()),
                (AxeThrower, Unit(Role.Marksman, 82, 24, 1, 136, 10, 23, FirstMatchTroops.ArcherSight, 135, 145)),
                (SettlementKind, SettlementRow()),
                (WarPort, PortRow()), (TransportShip, TransportRow()), (WarshipKind, WarshipRow()), (SupportKind, SupportRow()));
            // AI-161p: the later races, each in its own file and called once here after Orc. A stub defines nothing, so the race stays
            // unregistered (IsRace false) and the setup screen keeps it out of reach until its card lands the rows.
            DefineDwarf(); DefineElf(); DefineUndead();
        }

        static partial void DefineDwarf();
        static partial void DefineElf();
        static partial void DefineUndead();

        // AI-161p (Phaser units.ts:16, economy.ts:86, protocol.ts:45/51/58): the Support kind. Human, Orc and Dwarf name it "Support" and nothing
        // trains it (production tables give support only to the Elf elite and the Undead smithy, race-rules.ts:24/29), so it is one shared row
        // with no producer: 88 HP, armor 1, radius 9, 130 gold, 155 ticks, speed 75 -> Pace round(9 * 77 / 75) = 9. Define needs one kind per role.
        public const string SupportKind = "Support";
        static Stats SupportRow() => Unit(Role.Support, null, 88, 0, 1, 0, 9, Cd, FirstMatchTroops.ArcherSight, 130, 155, 9);

        // AI-172 (Phaser units.ts:17, economy.ts:87): the Siege Engine, one id and one row for Human and Orc. 165 HP, 28 damage, armor 3, range 185
        // (211 against structures, FirstMatchCombat), radius 13, cooldown 32, 245 gold 95 wood, 230 ticks. Its producer is the elite building
        // (AI-141), so Producer is null until that card; population 2 also waits for it.
        // AI-183 (Phaser units.ts:40/50, economy.ts:95, protocol.ts:45/51): the marksman, trained at the Range (economy.ts:104). Crossbowman 82 HP, 24 damage, armor 2,
        // range 151, cooldown 24; Axe Thrower armor 1, range 136, cooldown 23; both radius 10, 135 gold, 145 ticks, population 1. No tier above the Range (unitTier 1).
        public const string Crossbowman = "Crossbowman", AxeThrower = "Axe Thrower";
        public const string SiegeEngine = "Siege Engine", Stables = "Stables", OgreDen = "Ogre Den";
        // AI-141 (Phaser units.ts:28, economy.ts:24, 183): the elite building, 690 HP, armor 4, radius 27, 135 wood 100 stone, 180 ticks, tier 3
        // (Town Hall Level 3). Foundation ceil(20%) = 138, placement round(27 * 0.78) = 21. It trains the Siege Engine (the Knight is the rest of AI-141).
        // AI-186 (Phaser units.ts:18-19, 100-107; economy.ts:97-98, 186): the heroes, one row per role, named per race (protocol.ts entityNames).
        // Vanguard: 360 HP x1.12 = 403, damage 39+2 = 41, armor 7, range 30, radius 15. Pathfinder: 265 x1.12 = 297, damage 30+2 = 32, armor 4,
        // range 158, radius 13. Cooldown 18 ticks. Both train at the Hall for 460 gold 80 wood in 480 ticks, population 1, Hall Level 3.
        public const string AldrenTheWarden = "Aldren the Warden", NeraThePathfinder = "Nera the Pathfinder", GorakIronhand = "Gorak Ironhand", VeshaEmberbow = "Vesha Emberbow";
        static Stats VanguardRow() => new Stats(Role.Vanguard, Role.Headquarters, 403, 41, 7, 30, 15, 18, FirstMatchTroops.PikemanSight, 460, 80, 0, 480, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);
        static Stats PathfinderRow() => new Stats(Role.Pathfinder, Role.Headquarters, 297, 32, 4, 158, 13, 18, FirstMatchTroops.ArcherSight, 460, 80, 0, 480, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);
        public static bool IsHero(string kind) { var r = RoleOf(kind); return r == Role.Vanguard || r == Role.Pathfinder; }

        // AI-163a (Phaser units.ts:20-21, 26 economy stats; economy.ts:30, 88-89, 106, 183; protocol.ts entityNames): the Port (Harbor / War Port) 750 HP, armor 3,
        // radius 28, 145 wood 80 stone, 170 ticks, tier 3, foundation ceil(20%) = 150, placement round(28 * 0.78) = 22; it must touch water (FirstMatchSimulation.PlacementError).
        // Transport Ship 550 HP, armor 4, radius 18, 160 gold 130 wood, 220 ticks, population 1. Warship 650 HP, damage 35, armor 5, range 120, radius 19, cooldown 28,
        // 230 gold 185 wood, 270 ticks, population 2. The ship kinds are shared by both races (same row), like the Scout.
        public const string Harbor = "Harbor", WarPort = "War Port", TransportShip = "Transport Ship", WarshipKind = "Warship";
        static Stats PortRow() => Structure(Role.Port, 750, 3, 28, FirstMatchTroops.RangeSight, 145, 80, 170, 150, 22);
        static Stats TransportRow() => new Stats(Role.Transport, Role.Port, 550, 0, 4, 0, 18, 0, FirstMatchTroops.ArcherSight, 160, 130, 0, 220, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);
        static Stats WarshipRow() => new Stats(Role.Warship, Role.Port, 650, 35, 5, 120, 19, 28, FirstMatchTroops.ArcherSight, 230, 185, 0, 270, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);
        public static bool IsShip(string kind) { var r = RoleOf(kind); return r == Role.Transport || r == Role.Warship; }

        static Stats EliteRow() => Structure(Role.Elite, 690, 4, 27, FirstMatchTroops.RangeSight, 135, 100, 180, 138, 21);
        // AI-141 slice 2 (Phaser units.ts:41 human, :51 orc; economy.ts:96): the Knight (Human) and the Ogre (Orc), 240 HP, 34 damage, armor 7, range 28,
        // radius 12 / 13, cooldown 18 / 20 ticks, 220 gold no wood, 180 ticks, population 2, trained at the Elite building. Speed is Pace (104 / 81). No special rule (Shield Wall is Dwarf only).
        public const string Knight = "Knight", Ogre = "Ogre";
        static Stats HeavyRow(int radius, int cooldown, int pace) => new Stats(Role.Heavy, Role.Elite, 240, 34, 7, 28, radius, cooldown, FirstMatchTroops.ArcherSight, 220, 0, 0, 180, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius, pace); // AI-161p: Pace 7 Knight (104), 9 Ogre (81)
        // AI-169a (Phaser units.ts:22, economy.ts:29, visibility.ts:10, match.ts:1479): the Settlement, one id and one row for both races. 580 HP, armor 3,
        // radius 25, 150 wood 75 stone, 160 ticks, tier 1 (no Hall lock). Foundation ceil(20%) = 116, placement round(25 * 0.78) = 20. Sight 6 cells in
        // Phaser, 5 here (the scale of the other structures). A finished one is a gold, wood and stone drop-off; it trains nothing.
        public const string SettlementKind = "Settlement";
        static Stats SettlementRow() => Structure(Role.Settlement, 580, 3, 25, 5, 150, 75, 160, 116, 20);
        static Stats SiegeRow() => new Stats(Role.Siege, Role.Elite, 165, 28, 3, 185, 13, 32, FirstMatchTroops.ArcherSight, 245, 95, 0, 230, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius);

        static Stats ScoutRow() => Unit(Role.Scout, FirstMatchScout.Hp, 0, 0, 0, FirstMatchScout.Radius, Cd, FirstMatchScout.Sight, FirstMatchScout.GoldCost, FirstMatchScout.TrainTicks);
        public const int HallHitPoints = 2000, HallShotPower = 7, HallShotCells = 3, HallShotTicks = 20, OgreCleavePercent = 20;

        static Stats HallRow() => Structure(Role.Headquarters, HallHitPoints, 5, 30, 6, 0, 0, 0, FirstMatchEconomy.BarracksInitialHitPoints, 30);
        static Stats BarracksRow() => Structure(Role.Barracks, FirstMatchEconomy.BarracksMaxHitPoints, 3, 25, FirstMatchTroops.RangeSight, FirstMatchEconomy.BarracksWoodCost,
            FirstMatchEconomy.BarracksStoneCost, FirstMatchEconomy.BarracksBuildTicks, FirstMatchEconomy.BarracksInitialHitPoints, 20);
        static Stats RangeRow() => Structure(Role.Range, FirstMatchTroops.RangeHp, 2, 24, FirstMatchTroops.RangeSight, FirstMatchTroops.RangeWood,
            FirstMatchTroops.RangeStone, FirstMatchTroops.RangeBuildTicks, FirstMatchTroops.RangeFoundationHp, 19);
        static Stats FarmRow() => Structure(Role.Farm, 310, 1, 21, FirstMatchTroops.RangeSight, FirstMatchEconomy.FarmWoodCost,
            FirstMatchEconomy.FarmStoneCost, FirstMatchEconomy.FarmBuildTicks, FirstMatchEconomy.BarracksInitialHitPoints, 16);

        // AI-130 (Phaser units.ts:31-32, 44, 54; economy.ts:26-27; visibility.ts:10): Blacksmith / War Forge 620 HP, armor 4, radius 24,
        // 105 wood 65 stone, 150 ticks; Guard / Watch Tower 460 HP, 20 damage, armor 3, range 205, cooldown 20, radius 17, 55 wood 85 stone,
        // 145 ticks. Foundations at ceil(20% HP) (124 / 92), placement round(radius * 0.78) (19 / 13). Sight scaled as the other
        // structures (Phaser smithy 5 -> 4 cells; tower 9 -> 7 cells so its 205 reach is usable).
        static Stats SmithyRow() => Structure(Role.Smithy, 620, 4, 24, 4, 105, 65, 150, 124, 19);
        // AI-123 (Phaser units.ts:30, economy.ts:26, visibility.ts:10): Wall 360 HP, armor 4, radius 16, 28 stone, 55 ticks, sight 2; the
        // foundation starts at ceil(20% HP) = 72, placement round(16 * 0.9) = 14 (a wall may touch the next wall, 28 < 32).
        static Stats WallRow() => Structure(Role.Wall, 360, 4, 16, 2, 0, 28, 55, 72, 14);
        static Stats TowerRow() => new Stats(Role.Tower, null, 460, 20, 3, 205, 17, 20, 7, 0, 55, 85, 145, 92, 13);

        // The registered race ids, in Define order, and every kind id in the table (a shared id once).
        public static IReadOnlyList<string> Races => RaceIds;
        public static IReadOnlyList<string> Kinds => AllKinds;
        public static bool IsRace(string race) => race != null && KindsByRace.ContainsKey(race);

        // The kind a race fields in a role, e.g. Kind("orc", Role.Barracks) == "War Barracks". An unknown race id answers the
        // Human kind, so a rule never throws (step 2's Ensure repairs the seat before any rule reads it).
        public static string Kind(string race, Role role) => (race != null && KindsByRace.TryGetValue(race, out var k) ? k : KindsByRace[Human])[(int)role];

        // AI-093 step 2: the race of a seat, read from the seats block. An old or damaged block answers what Ensure would
        // make of it, so a terminal or pre-AI-093 save reads correctly; the read never writes the state (a rejected intent
        // must leave it unchanged), Ensure in NewMatch and Step stores it. A null state answers the seat default (the
        // two-argument Trains / KindAt forms), as does a team outside the two seats.
        public static string RaceOf(MatchState s, int team)
        {
            if (s == null || team < 0 || team > 1) return SeatDefault(team);
            return Read(s).races[team];
        }

        static string SeatDefault(int team) => team == ComputerTeam ? Orc : Human;

        // ---- AI-093 step 2: setup, seats and the save block (D2, section 3) ----

        public static bool IsDifficulty(string d) => d == MatchSetup.Easy || d == MatchSetup.Normal || d == MatchSetup.Hard;

        // The default opponent of a race: Human plays Orc and every other race plays Human (Phaser's default pairing).
        public static string Opposite(string race) => race == Human ? Orc : Human;

        // True when every field is a known id ("" opponent = the opposite race).
        public static bool IsValid(MatchSetup setup) =>
            setup != null && IsRace(setup.playerRace) && (setup.opponentRace == MatchSetup.DefaultOpponent || IsRace(setup.opponentRace)) && IsDifficulty(setup.difficulty);

        // What NewMatch starts: a new setup with each null or unknown field replaced on its own (player Human, opponent the
        // opposite race of the resolved player, difficulty Normal). Mirror pairs are kept. Never throws; never edits `setup`.
        public static MatchSetup Resolve(MatchSetup setup)
        {
            string player = setup != null && IsRace(setup.playerRace) ? setup.playerRace : Human;
            string opponent = setup != null && IsRace(setup.opponentRace) ? setup.opponentRace : Opposite(player);
            string difficulty = setup != null && IsDifficulty(setup.difficulty) ? setup.difficulty : MatchSetup.Normal;
            return new MatchSetup { playerRace = player, opponentRace = opponent, difficulty = difficulty, computerStyle = FirstMatchComputer.StyleId(FirstMatchComputer.StyleFrom(setup?.computerStyle)) };
        }

        // The seats block NewMatch writes for a setup.
        public static MatchSeats SeatsFor(MatchSetup setup)
        {
            var r = Resolve(setup);
            return new MatchSeats { version = SeatsVersion, races = new[] { r.playerRace, r.opponentRace }, difficulty = r.difficulty, computerStyle = setup == null || setup.computerSeat1 ? r.computerStyle : MatchSetup.Balanced };
        }

        // The started setup of a match (resolved: the opponent is explicit), for "Play again" and the Resume label.
        public static MatchSetup SetupOf(MatchState s)
        {
            if (s == null) return Resolve(null);
            var seats = Read(s);
            return new MatchSetup { playerRace = seats.races[PlayerTeam], opponentRace = seats.races[ComputerTeam], difficulty = seats.difficulty, computerStyle = seats.computerStyle ?? MatchSetup.Balanced };
        }

        // Phaser protocol.ts:42 factionNames. An unknown id answers the Human name. AI-161p: all five, registered or not.
        public static string FactionName(string race) => race == Orc ? "Bloodfang Horde" : race == Dwarf ? "Ironbound Clans" : race == Elf ? "Sylvan Covenant" : race == Undead ? "Hollow Legion" : "Valorian Crown";

        // AI-161p: the race's place in AllRaceIds (Human 0, Orc 1, Dwarf 2, Elf 3, Undead 4); an unknown id answers 0 (Human), as Kind does.
        public static int RaceIndex(string race) { int i = Array.IndexOf(AllRaceIds, race); return i < 0 ? 0 : i; }

        // Normalises the seats block (D2). Pure and never throws; touches only `s.seats`. A well-formed block of version 1 or
        // later is kept unchanged (mirror pairs included). A missing (version 0) or damaged block becomes version 1 with each
        // race inferred from that team's own entities, and an unknown difficulty becomes Normal (a known one is kept).
        public static MatchSeats Ensure(MatchState s) => WellFormed(s.seats) ? s.seats : s.seats = Repaired(s);

        // The normalised block without storing it.
        static MatchSeats Read(MatchState s) => WellFormed(s.seats) ? s.seats : Repaired(s);

        static bool WellFormed(MatchSeats m) =>
            m != null && m.version >= SeatsVersion && m.races != null && m.races.Length == 2 && IsRace(m.races[0]) && IsRace(m.races[1]) && IsDifficulty(m.difficulty);

        static MatchSeats Repaired(MatchState s)
        {
            string difficulty = s.seats != null && IsDifficulty(s.seats.difficulty) ? s.seats.difficulty : MatchSetup.Normal;
            return new MatchSeats { version = SeatsVersion, races = new[] { Infer(s, 0), Infer(s, 1) }, difficulty = difficulty, computerStyle = s.seats?.computerStyle ?? MatchSetup.Balanced };
        }

        // Team `team`'s race from its own entities: the headquarters kind first, then any kind owned by exactly one race
        // (lowest id first, units and buildings together), else the seat default (human for 0, orc for 1).
        static string Infer(MatchState s, int team)
        {
            MatchUnit hq = null, unique = null;
            foreach (var list in new[] { s.units, s.buildings })
            {
                if (list == null) continue;
                foreach (var e in list)
                {
                    if (e == null || e.team != team || OwnerRace(e.kind) == null) continue;
                    if (IsHeadquarters(e.kind) && (hq == null || e.id < hq.id)) hq = e;
                    if (unique == null || e.id < unique.id) unique = e;
                }
            }
            return hq != null ? OwnerRace(hq.kind) : unique != null ? OwnerRace(unique.kind) : SeatDefault(team);
        }

        // The one race that fields `kind`, or null for an unknown kind or one several races share (Scout).
        public static string OwnerRace(string kind)
        {
            var role = RoleOf(kind); if (role == null) return null;
            string owner = null;
            foreach (var race in RaceIds)
                if (KindsByRace[race][(int)role.Value] == kind) { if (owner != null) return null; owner = race; }
            return owner;
        }

        public static Stats Of(string kind) => kind != null && Rows.TryGetValue(kind, out var row) ? row : Unknown;
        public static Role? RoleOf(string kind) => Of(kind).Role;

        public static bool IsWorker(string kind) => RoleOf(kind) == Role.Worker;
        public static bool IsCombat(string kind) { var r = RoleOf(kind); return r == Role.Blade || r == Role.Polearm || r == Role.Ranged || r == Role.Siege || r == Role.Heavy || r == Role.Vanguard || r == Role.Pathfinder || r == Role.Marksman || r == Role.Warship; } // AI-186: heroes fight; AI-163a: the Warship fights
        public static bool IsHeadquarters(string kind) => RoleOf(kind) == Role.Headquarters;
        public static bool IsFarm(string kind) => RoleOf(kind) == Role.Farm;
        // AI-161p: role checks for the kinds that were one shared id (each later race fields its own Scout, Wall, Siege and Warship).
        public static bool IsScout(string kind) => RoleOf(kind) == Role.Scout;
        public static bool IsWall(string kind) => RoleOf(kind) == Role.Wall;
        public static bool IsSiege(string kind) => RoleOf(kind) == Role.Siege;
        // AI-161p: ticks per cell step from the row (Stats.Pace); an unknown kind answers 9, as before.
        public static int PaceOf(string kind) => Of(kind).Pace;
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
        // The starting / spawn HP of any kind: a unit's MaxHp, a structure's full HP (a full Hall).
        public static int SpawnHp(string kind) { var r = Of(kind); return r.IsUnit || r.IsStructure ? r.Hp : DefaultUnitHp; }

        // The trained kind for a producer of `team` at queue role `role` (Barracks: Blade / Polearm, Range: Ranged,
        // Headquarters: Scout / Worker), named by the team's race.
        public static string Trained(MatchState s, int team, Role role) => Kind(RaceOf(s, team), role);
    }
}
