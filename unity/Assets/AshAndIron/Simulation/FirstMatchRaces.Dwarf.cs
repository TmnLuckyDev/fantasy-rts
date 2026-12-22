namespace AshAndIron.Game.Rules
{
    // AI-161a: the Dwarf (Ironbound Clans) Define block, called once from the FirstMatchRaces static constructor after Orc.
    // Values are Phaser units.ts:78-88 (roster over Human), the hero rule :100-106 (HP x1.12 rounded, damage +2), economy.ts:21-31, 85-99 and
    // race-rules.ts:17-21 (Heavy 253 gold), protocol.ts:57-61 names. Pace = round(9 * 77 / Phaser speed); the Scout keeps 6 (spec table: slower than the
    // Human 5 although 693 / 128 rounds to 5) and the Siege Cannon uses D-161-02 (9 * 47 / 36 = 12). Own kind ids for Scout, Wall, Siege and Warship
    // (D-161-01); the Settlement, the Transport Ship and the untrainable Support row are the shared ones.
    // Race rules that are rows: Hall 1725 HP armor 6, Stone Bastion 552 / armor 4, Runestone Wall 432 / armor 5 (before Fortress Engineering, AI-161d).
    // Race rule that is a modifier: stone loads x1.15 (LoadAmount). AI-161d: Shield Wall, Stoneheart Aura, Siege Command (below) and Fortress Engineering (FirstMatchProgression).
    public static partial class FirstMatchRaces
    {
        public const string Delver = "Delver", Ironbreaker = "Ironbreaker", Hammerguard = "Hammerguard", Thunderer = "Thunderer", RuneboltGunner = "Runebolt Gunner",
            Stoneguard = "Stoneguard", SiegeCannon = "Siege Cannon", TunnelPathfinder = "Tunnel Pathfinder", ThorinStoneheart = "Durgan Stoneheart", BrommThunderforge = "Bromm Thunderforge",
            MountainHall = "Mountain Hall", IronBarracks = "Iron Barracks", PowderHall = "Powder Hall", DeepMine = "Deep Mine", RuneForge = "Rune Forge", StoneBastion = "Stone Bastion",
            RunestoneWall = "Runestone Wall", Foundry = "Foundry", IronDock = "Iron Dock", IronWarship = "Iron Warship";

        static partial void DefineDwarf()
        {
            const int Sight = FirstMatchTroops.ArcherSight, Init = FirstMatchEconomy.BarracksInitialHitPoints;
            Define(Dwarf,
                (Delver, Unit(Role.Worker, FirstMatchTroops.PeasantHp, FirstMatchTroops.WorkerDamage, 0, FirstMatchTroops.WorkerRange, DefaultRadius, Cd, DefaultSight, FirstMatchTroops.PeasantGold, FirstMatchTroops.PeasantTicks)),
                (Ironbreaker, Unit(Role.Blade, 101, 14, 3, 24, 9, Cd, DefaultSight, FirstMatchEconomy.FootmanGoldCost, FirstMatchSimulation.ProductionTicks, 11)),
                (Hammerguard, Unit(Role.Polearm, 124, 19, 5, 34, 10, 17, FirstMatchTroops.PikemanSight, FirstMatchTroops.PikemanGold, FirstMatchTroops.PikemanTicks, 11)),
                (Thunderer, Unit(Role.Ranged, 74, 17, 1, 112, 9, 25, FirstMatchTroops.ArcherSight, FirstMatchTroops.ArcherGold, FirstMatchTroops.ArcherTicks, 11)),
                (TunnelPathfinder, Unit(Role.Scout, FirstMatchScout.Hp, 0, 0, 0, FirstMatchScout.Radius, Cd, FirstMatchScout.Sight, FirstMatchScout.GoldCost, FirstMatchScout.TrainTicks, 6)),
                (MountainHall, Structure(Role.Headquarters, 1725, 6, 30, 6, 0, 0, 0, Init, 30)),
                (IronBarracks, BarracksRow()),
                (PowderHall, RangeRow()),
                (DeepMine, FarmRow()),
                (RuneForge, SmithyRow()),
                (StoneBastion, new Stats(Role.Tower, null, 552, 20, 4, 205, 17, 20, 7, 0, 55, 85, 145, 111, 13)),
                (RunestoneWall, Structure(Role.Wall, 432, 5, 16, 2, 0, 28, 55, 87, 14)),
                (SiegeCannon, new Stats(Role.Siege, Role.Elite, 205, 38, 5, 180, 13, 39, Sight, 245, 95, 0, 230, Init, DefaultBuildRadius, 12)),
                (Foundry, EliteRow()),
                (Stoneguard, new Stats(Role.Heavy, Role.Elite, 248, 34, 8, 28, 12, 21, Sight, 253, 0, 0, 180, Init, DefaultBuildRadius, 9)),
                (ThorinStoneheart, new Stats(Role.Vanguard, Role.Headquarters, 431, 34, 7, 30, 15, 18, FirstMatchTroops.PikemanSight, 460, 80, 0, 480, Init, DefaultBuildRadius, 10)),
                (BrommThunderforge, new Stats(Role.Pathfinder, Role.Headquarters, 297, 28, 4, 149, 13, 18, Sight, 460, 80, 0, 480, Init, DefaultBuildRadius, 10)),
                (RuneboltGunner, Unit(Role.Marksman, 92, 24, 2, 145, 10, 25, Sight, 135, 145, 13)),
                (SettlementKind, SettlementRow()),
                (IronDock, PortRow()), (TransportShip, TransportRow()),
                (IronWarship, new Stats(Role.Warship, Role.Port, 665, 35, 5, 120, 19, 29, Sight, 230, 185, 0, 270, Init, DefaultBuildRadius, 9)),
                (SupportKind, SupportRow()));
            // AI-161d (race-rules.ts:37-39, match.ts:1922-1926, 1955-1958): Shield Wall on the Stoneguard; Stoneheart Aura and Siege Command replace War Cry / Arrow Storm.
            FirstMatchAbilities.Register(Stoneguard, new FirstMatchAbilities.Ability("shield-wall", "Shield Wall", 300, 100, 0, 30, null, FirstMatchAbilities.LastsShield));
            FirstMatchAbilities.Register(ThorinStoneheart, new FirstMatchAbilities.Ability("stoneheart-aura", "Stoneheart Aura", 300, 120, 128, 3, null, FirstMatchAbilities.LastsArmorAura));
            FirstMatchAbilities.Register(BrommThunderforge, new FirstMatchAbilities.Ability("siege-command", "Siege Command", 320, 140, 152, 12, null, FirstMatchAbilities.LastsSiegeAura));
        }

        // AI-161a (race-rules.ts:19, match.ts:1425): the load a worker takes from a deposit. A Dwarf stone load is round(25 * 1.15) = 29; every other
        // seat and resource takes the base load unchanged (Human and Orc pins). The Undead x0.9 and any later modifier extend this one place.
        public static int LoadAmount(MatchState s, int team, int resource, int baseAmount) =>
            // det-ok: The Dwarf stone branch receives the pinned base load of 25, which rounds to 29 well away from a midpoint.
            resource == 2 && RaceOf(s, team) == Dwarf ? (int)System.Math.Round(baseAmount * 1.15, System.MidpointRounding.AwayFromZero) : UndeadLoad(s, team, baseAmount); // AI-161c: Undead x0.9
    }
}
