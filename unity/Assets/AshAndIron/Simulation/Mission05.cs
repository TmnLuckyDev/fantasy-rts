using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-547: The Empty Camp, campaign mission 5 on Pinewatch Vale.
    public static class Mission05
    {
        const string Aldren = "Aldren", Corven = "Corven", Nera = "Nera", Hob = "Hob";
        const string Home = "home", Hall = "hall", Workers = "orc-workers", Chest = "chest", Shrine = "shrine";
        const int WorkersLost = 2, HallFell = 7, ChestRead = 8, Arrest = 9;

        internal static bool ChestUnreachable(MatchState s)
        {
            if (s.mission.fired[HallFell] < 0 || s.mission.fired[ChestRead] >= 0 ||
                FirstMatchTroops.HasHero(s, PlayerTeam)) return false;

            // Idle workers can still gather on command, and unused orders can be refunded.
            int gold = s.bank[0];
            foreach (var u in s.units)
                if (u.team == PlayerTeam && u.hp > 0)
                {
                    if (FirstMatchSimulation.IsWorker(u)) return false;
                    if (FirstMatchSimulation.IsHeadquarters(u))
                        for (int i = 0; i < u.queued; i++)
                        {
                            var kind = FirstMatchTroops.KindAt(s, u, i);
                            if (kind == Peasant) return false;
                            gold += FirstMatchTroops.GoldCost(kind);
                        }
                }
            foreach (var b in s.buildings)
                if (b.team == PlayerTeam && b.hp > 0)
                    for (int i = 0; i < b.queued; i++)
                        gold += FirstMatchTroops.GoldCost(FirstMatchTroops.KindAt(s, b, i));
            return gold < FirstMatchTroops.GoldCost(Peasant);
        }

        static MissionEnemy Enemy(int firstWave, int interval, int size) => new MissionEnemy
        {
            buildings = new[] { WarBarracks, BoarFarm, HuntingGrounds, WatchTower },
            units = new[] { Grunt, Spearman, Cleaver },
            firstWaveTick = firstWave * Second, waveIntervalTicks = interval * Second, waveSize = size,
            rebuild = false,
        };

        static MissionPlace Guard(string kind, int x, int y, string post, string difficulty = null) =>
            Put(1, kind, x, y, post).From(difficulty);

        static MissionAction Rider(string tag, int x, int y) =>
            Spawn(0, tag, x, y, MissionOrder.Attack, tag, Knight);

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-05", map = FirstMatchSettings.PinewatchVale, computer = true, heroMayReturn = true,
            bank0 = new[] { 400, 300, 200 }, bank1 = new[] { 400, 200, 80 },
            easyHealth = 30, heroLevel = new[] { 3, 1 }, heroLimit = new[] { 4, 0 }, targetTicks = 14 * 60 * Second,
            enemyEasy = Enemy(220, 150, 4), enemyNormal = Enemy(105, 110, 6), enemyHard = Enemy(80, 95, 8),
            buildings = new[] { TownHall, Barracks, ArcheryRange, Farm, GuardTower, Wall, Blacksmith, Stables, SettlementKind },
            units = new[] { Peasant, Footman, Pikeman, Archer, Scout, Knight, Crossbowman },
            skills = new[] { "shoulder-charge", "rallying-horn", "brace", "banner-plant" },
            defaultKit = new[] { "shoulder-charge", "rallying-horn", "banner-plant" },
            place = new[]
            {
                Put(0, TownHall, 6, 6, Home), Put(0, Farm, 8, 3), Put(0, Barracks, 12, 6), Put(0, ArcheryRange, 15, 8),
                Put(0, Peasant, 3, 6), Put(0, Peasant, 4, 4), Put(0, Peasant, 5, 3),
                Put(0, Peasant, 9, 6), Put(0, Peasant, 8, 8),
                Put(0, AldrenTheWarden, 19, 9),
                Put(0, Footman, 18, 8).Named(Hob), Put(0, Footman, 19, 7), Put(0, Footman, 17, 7),
                Put(0, Pikeman, 18, 6), Put(0, Archer, 16, 5).Named(Nera), Put(0, Archer, 18, 4),

                Put(1, BoarFarm, 31, 16), Put(1, WatchTower, 35, 18).From(MatchSetup.Hard),
                Guard(Grunt, 32, 13, "beds"), Guard(Grunt, 33, 14, "beds"),
                Guard(Spearman, 33, 16, "beds", MatchSetup.Normal), Guard(Grunt, 34, 15, "beds", MatchSetup.Hard),

                Put(1, HuntingGrounds, 69, 33), Put(1, WatchTower, 70, 30).From(MatchSetup.Normal),
                Guard(Grunt, 66, 31, "fires"), Guard(Spearman, 67, 32, "fires"), Guard(Grunt, 67, 34, "fires"),
                Guard(Cleaver, 68, 34, "fires", MatchSetup.Normal), Guard(Spearman, 69, 35, "fires", MatchSetup.Hard),

                Put(1, GreatHall, 101, 57, Hall), Put(1, WarBarracks, 103, 61),
                Put(1, HuntingGrounds, 104, 55), Put(1, BoarFarm, 105, 61), Put(1, BoarFarm, 106, 52),
                Put(1, WatchTower, 97, 55).From(MatchSetup.Normal), Put(1, WatchTower, 99, 60).From(MatchSetup.Normal),
                Put(1, WatchTower, 102, 54).From(MatchSetup.Hard),
                Put(1, Peon, 107, 54, null, MissionOrder.Free),
                Put(1, Peon, 108, 57, null, MissionOrder.Free),
                Put(1, Peon, 107, 59, null, MissionOrder.Free),
                Put(1, Peon, 109, 57, null, MissionOrder.Free),
                Put(1, Peon, 108, 53, null, MissionOrder.Free),
                Put(1, Peon, 79, 45, Workers).Named("Old Varr"),
                Put(1, Peon, 80, 46, Workers).Named("Old Hesh"),
                Guard(Grunt, 99, 57, "hall-guard"), Guard(Grunt, 100, 56, "hall-guard"), Guard(Grunt, 100, 58, "hall-guard"),
                Guard(Spearman, 101, 59, "hall-guard", MatchSetup.Normal), Guard(Grunt, 101, 55, "hall-guard", MatchSetup.Normal),
                Guard(Cleaver, 103, 58, "hall-guard", MatchSetup.Hard), Guard(Spearman, 101, 60, "hall-guard", MatchSetup.Hard),
            },
            areas = new[]
            {
                Area("beds", 26, 11, 12, 11),
                Area(Shrine, 25, 16, 7, 7).Shows("shrine"), Area("fires", 62, 28, 12, 10), Area("old-workers", 75, 43, 9, 6),
                Area(Chest, 99, 55, 5, 5).Shows("chest"),
                Area("rider-nw", 99, 59, 1, 1), Area("rider-sw", 99, 55, 1, 1),
                Area("rider-ne", 103, 59, 1, 1), Area("rider-se", 103, 55, 1, 1),
            },
            goals = new[]
            {
                Goal("Destroy the Great Hall"), Goal("Open the chest"),
                Optional("Spare the orc workers"), Optional("Find the shrine"),
            },
            triggers = new[]
            {
                /* 0 */ On(Dead(Home), Lose()),
                /* 1 */ On(Time(0), Show(0), Show(2),
                    Say(Corven, "End it, Warden. The Crown is patient, not slow.")),
                /* 2 */ On(Lost(Workers), Fail(2)),
                /* 3 */ On(Stands(Stables), Spawn(0, "gift", 14, 4, MissionOrder.Hold, null, Knight, Knight),
                    Say(Hob, "The Steward's gift. Fine horses. No receipt.")),
                /* 4 */ On(Reach("beds", Hero), Say(Nera, "These beds are cold. Weeks cold.")),
                /* 5 */ On(Reach(Shrine, Hero), Done(3), SetProp(Shrine, MissionPropState.Lit), Heal(Shrine),
                    Say(Aldren, "They left the lamp. The oil's still good.")),
                /* 6 */ On(Reach("fires", Hero), Say(Aldren, "One pot for a whole camp. Still half full.")),
                /* 7 */ On(Dead(Hall), Done(0), Show(1), Reveal(Chest), SetProp(Chest, MissionPropState.Lit),
                    Say(Aldren, "A locked chest. The rest they left to the rain.")),
                /* 8 */ After(HallFell, Reach(Chest, Hero), Done(1), SetProp(Chest, MissionPropState.Open),
                    Say(Aldren, "Names. Weights. A price for hands."),
                    Rider("rider-nw", 94, 58), Rider("rider-sw", 94, 56),
                    Rider("rider-ne", 95, 60), Rider("rider-se", 95, 55)),
                /* 9 */ After(ChestRead, Time(9 * Second),
                    Say(Aldren, "This is Corven's writing. All of it."),
                    Say(Corven, "Treason, Warden. Your sword, please."),
                    Say(Hob, "Sir? Do we... sir?"),
                    Say(Aldren, "Put it down, Hob. All of you.")),
                /*10 */ On(Reach("old-workers", Hero), Say(Nera, "Two old hands. They have put their tools down.")).Unless(WorkersLost),
                /*11 */ After(Arrest, Time(28 * Second), Done(2)).Unless(WorkersLost),
                /*12 */ After(Arrest, Time(28 * Second), Win()),
            }
        };
    }
}
