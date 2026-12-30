using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-547: the two outposts lead through Pinewatch Vale to the Crown's real business.
    public static class Mission05
    {
        const string Aldren = "Aldren", Corven = "Corven", Nera = "Nera", Hob = "Hob";
        const string Home = "home", Hall = "hall", Workers = "orc-workers", Chest = "chest", Shrine = "shrine";
        const int WorkersLost = 2, HallFell = 7, ChestRead = 8, Arrest = 9;

        static MissionEnemy Enemy(int firstWave, int interval, int size) => new MissionEnemy
        {
            buildings = new[] { GreatHall, WarBarracks, BoarFarm, HuntingGrounds },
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
            heroLevel = new[] { 3, 1 }, heroLimit = new[] { 4, 0 }, targetTicks = 14 * 60 * Second,
            enemyEasy = Enemy(420, 160, 4), enemyNormal = Enemy(300, 120, 6), enemyHard = Enemy(240, 100, 8),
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

                Put(1, BoarFarm, 31, 16),
                Guard(Grunt, 32, 13, "beds"), Guard(Grunt, 33, 14, "beds"),
                Guard(Spearman, 33, 16, "beds", MatchSetup.Normal), Guard(Grunt, 34, 15, "beds", MatchSetup.Hard),

                Put(1, HuntingGrounds, 69, 33),
                Guard(Grunt, 66, 31, "fires"), Guard(Spearman, 67, 32, "fires"), Guard(Grunt, 67, 34, "fires"),
                Guard(Cleaver, 68, 34, "fires", MatchSetup.Normal), Guard(Spearman, 69, 35, "fires", MatchSetup.Hard),

                Put(1, GreatHall, 105, 57, Hall), Put(1, WarBarracks, 100, 59),
                Put(1, HuntingGrounds, 100, 55), Put(1, BoarFarm, 105, 61), Put(1, BoarFarm, 106, 52),
                Put(1, Peon, 107, 54, Workers, MissionOrder.Free),
                Put(1, Peon, 108, 57, Workers, MissionOrder.Free),
                Put(1, Peon, 107, 59, Workers, MissionOrder.Free),
                Put(1, Peon, 109, 57, Workers, MissionOrder.Free),
                Put(1, Peon, 108, 53, Workers, MissionOrder.Free),
                Put(1, Peon, 108, 61, Workers).Named("Old Varr"),
                Put(1, Peon, 109, 61, Workers).Named("Old Hesh"),
                Guard(Grunt, 101, 57, "hall-guard"), Guard(Grunt, 104, 55, "hall-guard"),
                Guard(Spearman, 103, 56, "hall-guard", MatchSetup.Normal),
                Guard(Cleaver, 104, 58, "hall-guard", MatchSetup.Hard),
            },
            areas = new[]
            {
                Area("march", 15, 5, 6, 7), Area("beds", 26, 11, 12, 11),
                Area(Shrine, 25, 16, 7, 7).Shows("shrine"), Area("fires", 62, 28, 12, 10),
                Area(Chest, 102, 55, 5, 5).Shows("chest"),
                Area("rider-nw", 102, 59, 1, 1), Area("rider-sw", 102, 55, 1, 1),
                Area("rider-ne", 106, 59, 1, 1), Area("rider-se", 106, 55, 1, 1),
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
                /*10 */ After(Arrest, Time(28 * Second), Done(2)).Unless(WorkersLost),
                /*11 */ After(Arrest, Time(28 * Second), Win()),
            }
        };
    }
}
