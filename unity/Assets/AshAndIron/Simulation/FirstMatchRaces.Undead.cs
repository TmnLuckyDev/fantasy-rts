namespace AshAndIron.Game.Rules
{
    // AI-161c: the Undead (Hollow Legion) rows, docs/team/ai-161-races-spec.md section 4 (Phaser units.ts:89-97 with the hero rule :100-106,
    // economy.ts:85-99, race-rules.ts:27-31, protocol.ts entityNames). Own kind ids for Scout, Wall, Siege and Warship (D-161-01); Settlement and
    // Transport Ship stay shared. Producer overrides: the Bone Archer trains at the Crypt (Barracks), the Necromancer at the Dark Sanctum (Smithy);
    // the Bone Arsenal (Range) trains only the Grave Marksman. Skeleton Warrior 60 gold 76 ticks, Bone Archer 72 gold 96 ticks, Dread Warship
    // 207 gold 167 wood. Pace round(9 * 77 / Phaser speed); the Bone Catapult 9 * 47 / 52 = 8 (D-161-02). Radius and sight copy the Human row of
    // the same role. Gathering x0.9 on every resource. Raise the Fallen (cooldown 240, radius 125) is the Necromancer's ability (FirstMatchCorpses).
    // AI-161d: Ghoul +5 vs workers, Grave Chill (Malachar) and Grave Might (Vorrak).
    public static partial class FirstMatchRaces
    {
        public const string Thrall = "Thrall", SkeletonWarrior = "Skeleton Warrior", Ghoul = "Ghoul", BoneArcher = "Bone Archer", GraveWisp = "Grave Wisp",
            Necropolis = "Necropolis", Crypt = "Crypt", BoneArsenal = "Bone Arsenal", Graveyard = "Graveyard", DarkSanctum = "Dark Sanctum", BoneSpire = "Bone Spire",
            OssuaryWall = "Ossuary Wall", BoneCatapult = "Bone Catapult", Fleshworks = "Fleshworks", Abomination = "Abomination", Vorrak = "Vorrak the Deathlord",
            Malachar = "Malachar the Lich", GraveMarksman = "Grave Marksman", DrownedPier = "Drowned Pier", DreadWarship = "Dread Warship", Necromancer = "Necromancer";

        // Gathering x0.9 (race-rules.ts gathering, match.ts:1424-1426 Math.round): a load of an Undead team, any other team unchanged. Called by the
        // shared race load hook LoadAmount (FirstMatchRaces.Dwarf.cs) from GatherTick.
        public static int UndeadLoad(MatchState s, int team, int baseAmount) => RaceOf(s, team) == Undead ? (baseAmount * 90 + 50) / 100 : baseAmount;

        // AI-161d (match.ts:1959): a Ghoul's ordinary hit deals +5 to a worker.
        public const int GhoulWorkerBonus = 5;
        public static int GhoulBonus(string attackerKind, MatchUnit target) => attackerKind == Ghoul && target != null && IsWorker(target.kind) ? GhoulWorkerBonus : 0;

        static partial void DefineUndead()
        {
            const int B = FirstMatchEconomy.BarracksInitialHitPoints;
            Define(Undead,
                (Thrall, Unit(Role.Worker, FirstMatchTroops.PeasantHp, FirstMatchTroops.WorkerDamage, 0, FirstMatchTroops.WorkerRange, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (SkeletonWarrior, Unit(Role.Blade, 82, 14, 2, 24, 9, Cd, DefaultSight, 60, 76, 9)),
                (Ghoul, Unit(Role.Polearm, 97, 15, 2, 34, 10, 15, FirstMatchTroops.PikemanSight, 105, 120, 7)),
                (BoneArcher, Unit(Role.Ranged, Role.Barracks, 56, 13, 0, 115, 9, 17, FirstMatchTroops.ArcherSight, 72, 96, 9)),
                (GraveWisp, Unit(Role.Scout, FirstMatchScout.Hp, 0, 0, 0, FirstMatchScout.Radius, Cd, FirstMatchScout.Sight, FirstMatchScout.GoldCost, FirstMatchScout.TrainTicks)),
                (Necropolis, HallRow()),
                (Crypt, BarracksRow()),
                (BoneArsenal, RangeRow()),
                (Graveyard, FarmRow()),
                (DarkSanctum, SmithyRow()),
                (BoneSpire, new Stats(Role.Tower, null, 390, 20, 3, 205, 17, 20, 7, 0, 55, 85, 145, 78, 13)), // foundation ceil(20% of 390)
                (OssuaryWall, Structure(Role.Wall, 305, 4, 16, 2, 0, 28, 55, 61, 14)),                       // foundation ceil(20% of 305)
                (BoneCatapult, new Stats(Role.Siege, Role.Elite, 135, 31, 1, 190, 13, 34, FirstMatchTroops.ArcherSight, 245, 95, 0, 230, B, DefaultBuildRadius, 8)),
                (Fleshworks, EliteRow()),
                (Abomination, new Stats(Role.Heavy, Role.Elite, 295, 36, 6, 28, 12, 23, FirstMatchTroops.ArcherSight, 220, 0, 0, 180, B, DefaultBuildRadius, 12)),
                (Vorrak, new Stats(Role.Vanguard, Role.Headquarters, 403, 37, 5, 30, 15, 18, FirstMatchTroops.PikemanSight, 460, 80, 0, 480, B, DefaultBuildRadius, 8)),
                (Malachar, new Stats(Role.Pathfinder, Role.Headquarters, 258, 28, 4, 146, 13, 18, FirstMatchTroops.ArcherSight, 460, 80, 0, 480, B, DefaultBuildRadius, 8)),
                (GraveMarksman, Unit(Role.Marksman, 68, 24, 1, 143, 10, 24, FirstMatchTroops.ArcherSight, 135, 145, 11)),
                (SettlementKind, SettlementRow()),
                (DrownedPier, PortRow()), (TransportShip, TransportRow()),
                (DreadWarship, new Stats(Role.Warship, Role.Port, 615, 31, 5, 120, 19, 28, FirstMatchTroops.ArcherSight, 207, 167, 0, 270, B, DefaultBuildRadius)),
                (Necromancer, Unit(Role.Support, Role.Smithy, 94, 0, 1, 0, 9, Cd, FirstMatchTroops.ArcherSight, 130, 155, 9)));
            FirstMatchAbilities.Register(Necromancer, new FirstMatchAbilities.Ability("raise", "Raise the Fallen", 240, 0, 125, 1, FirstMatchCorpses.Raise));
            // AI-161d (race-rules.ts:49-50, match.ts:1849-1854, :1960-1962, :1984-1986): the heroes' skills replace War Cry / Arrow Storm.
            FirstMatchAbilities.Register(Malachar, new FirstMatchAbilities.Ability("grave-chill", "Grave Chill", 260, 0, 115, 28, FirstMatchAbilities.GraveChill));
            FirstMatchAbilities.Register(Vorrak, new FirstMatchAbilities.Ability("grave-might", "Grave Might", 280, 100, 0, 5, null, FirstMatchAbilities.LastsOwnHitsKillHeal));
        }
    }
}
