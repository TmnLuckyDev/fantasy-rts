namespace AshAndIron.Game.Rules
{
    // AI-161b: the Elf (Sylvan Covenant) rows, docs/team/ai-161-races-spec.md section 3, recomputed from Phaser src/shared/units.ts:63-74 and
    // :100-106 (the roster override, then speed x1.1 and HP x0.85 rounded for blade, polearm, heavy, ranged, marksman, scout and support;
    // range x1.1 rounded for ranged and marksman; tower and wall HP x0.9; heroes HP x1.12 rounded and damage +2), costs economy.ts:85-99 with
    // race-rules.ts:22-26 (Heavy 255 gold, Marksman 150 gold; the Moon Sanctuary trains Heavy, Druid and Siege), names protocol.ts:63-69.
    // Pace = round(9 * 77 / Phaser speed) (Footman 9); the Thorn Ballista per D-161-02 is 9 * 47 / 57 = 7. Scout sight x1.1 (race-rules.ts:24,
    // Phaser visibility): Unity's Scout sees 9 cells, the Woodland Scout round(9.9) = 10. Foundations are ceil(20% HP) (match.ts:287) and the
    // other columns (radius, sight, build radius) copy the Human row of the same role. Settlement and Transport Ship are the shared rows.
    // Steady Aim (race-rules.ts:42, match.ts:1960-1962): the Forest Sentinel's unit ability, cooldown 300, 100 ticks of +3 on its own hits
    // (D-161-04: 1:1 ticks). AI-161d: Mend (Druid), Moonshot and Windstride (heroes).
    public static partial class FirstMatchRaces
    {
        public const string GroveTender = "Grove Tender", Bladedancer = "Bladedancer", ThornGuard = "Thorn Guard", SylvanArcher = "Sylvan Archer", WoodlandScout = "Woodland Scout",
            AncientGrove = "Ancient Grove", BladeCircle = "Blade Circle", RangerLodge = "Ranger Lodge", SacredTree = "Sacred Tree", LeafweaveAtelier = "Leafweave Atelier",
            LivingWatchtower = "Living Watchtower", BriarWall = "Briar Wall", ThornBallista = "Thorn Ballista", MoonSanctuary = "Moon Sanctuary", GroveWarden = "Grove Warden",
            FaelarSwiftwind = "Faelar Swiftwind", AelindraMoonwhisper = "Aelindra Moonwhisper", ForestSentinel = "Forest Sentinel", WillowHarbor = "Willow Harbor",
            GroveWarship = "Grove Warship", Druid = "Druid";
        public const int ElfScoutSight = 10; // round(FirstMatchScout.Sight 9 * 1.1)

        internal static bool HasElfAmbush(string kind) => kind == Bladedancer || kind == SylvanArcher || kind == ForestSentinel;

        static partial void DefineElf()
        {
            Define(Elf,
                (GroveTender, Unit(Role.Worker, FirstMatchTroops.PeasantHp, FirstMatchTroops.WorkerDamage, 0, FirstMatchTroops.WorkerRange, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (Bladedancer, Unit(Role.Blade, Role.Barracks, 82, 20, 1, 24, 9, Cd, DefaultSight, FirstMatchEconomy.FootmanGoldCost, FirstMatchSimulation.ProductionTicks, 8)),         // speed 84.7
                (ThornGuard, Unit(Role.Polearm, Role.Barracks, 102, 19, 2, 34, 10, 15, FirstMatchTroops.PikemanSight, FirstMatchTroops.PikemanGold, FirstMatchTroops.PikemanTicks, 8)), // 83.6
                (SylvanArcher, Unit(Role.Ranged, Role.Range, 56, 17, 1, 140, 9, 16, FirstMatchTroops.ArcherSight, FirstMatchTroops.ArcherGold, FirstMatchTroops.ArcherTicks, 9)),        // 80.3, range 127 x1.1
                (WoodlandScout, Unit(Role.Scout, Role.Headquarters, 41, 0, 0, 0, FirstMatchScout.Radius, Cd, ElfScoutSight, FirstMatchScout.GoldCost, FirstMatchScout.TrainTicks, 4)),   // 162.8
                (AncientGrove, HallRow()),
                (BladeCircle, BarracksRow()),
                (RangerLodge, RangeRow()),
                (SacredTree, FarmRow()),
                (LeafweaveAtelier, SmithyRow()),
                (LivingWatchtower, new Stats(Role.Tower, null, 414, 20, 3, 205, 17, 20, 7, 0, 55, 85, 145, 83, 13)),
                (BriarWall, Structure(Role.Wall, 324, 4, 16, 2, 0, 28, 55, 65, 14)),
                (ThornBallista, new Stats(Role.Siege, Role.Elite, 125, 25, 1, 205, 13, 35, FirstMatchTroops.ArcherSight, 245, 95, 0, 230, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius, 7)),
                (MoonSanctuary, EliteRow()),
                (GroveWarden, Unit(Role.Heavy, Role.Elite, 204, 29, 4, 28, 12, 18, FirstMatchTroops.ArcherSight, 255, 180, 6)),                                                        // 114.4
                (FaelarSwiftwind, new Stats(Role.Vanguard, Role.Headquarters, 330, 41, 4, 30, 15, 18, FirstMatchTroops.PikemanSight, 460, 80, 0, 480, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius, 7)),   // 295 x1.12, speed 104
                (AelindraMoonwhisper, new Stats(Role.Pathfinder, Role.Headquarters, 269, 32, 4, 165, 13, 18, FirstMatchTroops.ArcherSight, 460, 80, 0, 480, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius, 7)), // 240 x1.12, 94
                (ForestSentinel, Unit(Role.Marksman, Role.Range, 70, 27, 2, 166, 10, 21, FirstMatchTroops.ArcherSight, 150, 145, 10)),                                                // 70.4, range 151 x1.1
                (SettlementKind, SettlementRow()),
                (WillowHarbor, PortRow()), (TransportShip, TransportRow()),
                (GroveWarship, new Stats(Role.Warship, Role.Port, 645, 35, 5, 120, 19, 28, FirstMatchTroops.ArcherSight, 230, 185, 0, 270, FirstMatchEconomy.BarracksInitialHitPoints, DefaultBuildRadius, 8)), // 90.2
                (Druid, Unit(Role.Support, Role.Elite, 66, 0, 1, 0, 9, Cd, FirstMatchTroops.ArcherSight, 130, 155, 7)));                                                              // 78 x0.85, 94.6
            FirstMatchAbilities.Register(ForestSentinel, new FirstMatchAbilities.Ability("steady-aim", "Steady Aim", 300, 100, 0, 3, null, FirstMatchAbilities.LastsOwnHits));
            // AI-161d (race-rules.ts:43-45, match.ts:1843-1848, 1891-1896, economy.ts:57): Mend on the Druid; Moonshot and Windstride replace the heroes' War Cry / Arrow Storm.
            FirstMatchAbilities.Register(Druid, new FirstMatchAbilities.Ability("mend", "Mend", 280, 0, 112, 25, FirstMatchAbilities.Mend));
            FirstMatchAbilities.Register(AelindraMoonwhisper, new FirstMatchAbilities.Ability("moonshot", "Moonshot", 300, 120, 0, 5, null, FirstMatchAbilities.LastsOwnHitsReach));
            FirstMatchAbilities.Register(FaelarSwiftwind, new FirstMatchAbilities.Ability("windstride", "Windstride", 280, 100, 128, 20, null, FirstMatchAbilities.LastsSpeedAura));
        }
    }
}
