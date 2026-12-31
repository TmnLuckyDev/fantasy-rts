using AshAndIron.Game;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-546: six raids and a last assault on Twinmere's middle crossing.
    public static class Mission04
    {
        const string Home = "home", Wagon = "wagon", Guards = "wagon-guard";
        const string Aldren = "Aldren", Oda = "Oda", Bess = "Bess", Wat = "Wat";
        const string Grunt = "Grunt", Spearman = "Spearman", Cleaver = "Cleaver";
        const int HoldUntil = 600 * Second, Opening = 1;
        const int WreckAppears = 5, GuardsFall = 6, WagonIn = 7;
        public const int DawnTick = 540 * Second;
        const int WatDown = 23;
        public static bool WagonArrived(MatchState s) => s.mission.fired[WreckAppears] >= 0;

        const int EastTwo = 9, HardFlank = 10, SouthThree = 12, EastThree = 14, Dawn = 17, FinalWave = 18, Hold = 20;

        static MissionAction Raid(string tag, bool east, params string[] kinds) =>
            Spawn(1, tag, east ? 96 : 72, east ? 44 : 26, MissionOrder.Attack, Home, kinds);

        static MissionAction MainForce(string tag, bool east) =>
            Raid(tag, east, Grunt, Grunt, Grunt, Cleaver, Spearman);

        static MissionAction Reinforcements(string tag, bool east) =>
            Raid(tag, east, Cleaver, Spearman).From(MatchSetup.Normal);

        static MissionTrigger Wave(int seconds, string tag, bool east) =>
            On(Time(seconds * Second), MainForce(tag, east), Reinforcements(tag, east),
                Raid(tag, east, Cleaver).From(MatchSetup.Hard));

        // The first Hard flank is a real squad. Its arrival latches the branch for
        // later raids, so those raids can replace the Normal reserve with a flank.
        static MissionTrigger Reserve(int wave, string tag, bool east) =>
            After(wave, Time(0), Reinforcements(tag, east)).Unless(HardFlank);

        public const int StrandedWagonGoal = 1;

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-04", revision = 2, map = "twinmere-basin",
            bank0 = new[] { 300, 250, 250 },
            // Holding the Hall can win with defences alone, and its timer always supplies an outcome.
            heroMayReturn = true, recoveryUntil = Opening, heroLevel = new[] { 3, 1 }, heroLimit = new[] { 3, 0 },
            targetTicks = 660 * Second,
            buildings = new[] { "Farm", "Barracks", "Archery Range", "Guard Tower", "Wall" },
            units = new[] { "Peasant", "Footman", "Pikeman", "Archer", "Aldren the Warden" },
            research = new string[0], skills = new[] { "shoulder-charge", "rallying-horn", "brace" },
            place = new[]
            {
                Put(0, "Town Hall", 70, 43, Home), Put(0, "Barracks", 67, 45),
                Put(0, "Farm", 68, 47), Put(0, "Archery Range", 71, 46),
                Put(0, "Guard Tower", 75, 43),
                Put(0, "Wall", 75, 41), Put(0, "Wall", 75, 42),
                Put(0, "Wall", 68, 36), Put(0, "Wall", 69, 36),
                Put(0, "Aldren the Warden", 71, 40),
                Put(0, "Peasant", 69, 44, "oda").Named(Oda), Put(0, "Peasant", 68, 43, "bess").Named(Bess),
                Put(0, "Peasant", 68, 42), Put(0, "Peasant", 69, 42),
                Put(0, "Footman", 70, 39, "wat").Named(Wat), Put(0, "Footman", 72, 39),
                Put(0, "Footman", 73, 42), Put(0, "Footman", 73, 44),
                Put(0, "Pikeman", 71, 38), Put(0, "Pikeman", 74, 44),
                Put(0, "Archer", 74, 41), Put(0, "Archer", 74, 43),
            },
            areas = new[]
            {
                Area(Home, 67, 40, 6, 6),
                Area(Wagon, 60, 33, 6, 5).Shows("cart"), Area("workings", 64, 19, 7, 7),
                Area("south-bank", 60, 14, 18, 24),
            },
            goals = new[] { Goal("Hold the Town Hall for ten minutes", Hold), Optional("Bring in the stranded wagon") },
            triggers = new[]
            {
                /* 0 */ On(Lost(Home), Lose()).Unless(Hold),
                /* 1 */ On(Time(0), Show(0), Reveal("workings"),
                    Talk(Tell(Oda, "Stone holds what men cannot.", Home),
                         Tell(Aldren, "We hold the crossing till the riders come.", Hero),
                         Tell("Gorak", "Where are our people, Warden?"),
                         Tell("Nera", "His own people, Aldren. Listen."))),
                /* 2 */ Wave(75, "south-1", false),
                /* 3 */ After(2, Dead("south-1"), Say(Aldren, "He came for an answer. He can have mine.")),
                /* 4 */ Wave(150, "east-1", true),
                /* 5 */ On(Time(180 * Second), Show(StrandedWagonGoal), Reveal(Wagon),
                    Spawn(1, Guards, 63, 34, MissionOrder.Hold, null, Grunt, Spearman),
                    Spawn(1, Guards, 64, 34, MissionOrder.Hold, null, Cleaver).From(MatchSetup.Hard),
                    Say(Bess, "That's my wagon. It won't mend its own wheel.", livingSpeakerTag: "bess")),
                /* 6 */ After(WreckAppears, Dead(Guards)),
                /* 7 */ After(GuardsFall, Reach(Wagon, Hero), Done(StrandedWagonGoal), Give(0, 0, 200),
                    SetProp(Wagon, MissionPropState.Open), Say(Bess, "Two hundred stone. I counted every lump.", livingSpeakerTag: "bess")).Unless(Hold),
                /* 8 */ Wave(255, "south-2", false),
                /* 9 */ On(Time(340 * Second), MainForce("east-2", true),
                    Raid("flank", false, Cleaver, Cleaver, Spearman).From(MatchSetup.Hard)),
                /* 10 */ After(EastTwo, Reach("south-bank", "flank", 1)),
                /* 11 */ Reserve(EastTwo, "east-2", true),
                /* 12 */ On(Time(430 * Second), MainForce("south-3", false),
                    Raid("south-3", true, Cleaver, Cleaver, Spearman).From(MatchSetup.Hard)),
                /* 13 */ Reserve(SouthThree, "south-3", false),
                /* 14 */ On(Time(524 * Second), MainForce("east-3", true),
                    Raid("east-3", false, "Ogre", Cleaver, Spearman).From(MatchSetup.Hard)),
                /* 15 */ Reserve(EastThree, "east-3", true),
                /* 16 */ After(EastThree, Dead("east-3"), Say(Oda, "Even the stones look tired.")),
                /* 17 */ On(Time(DawnTick), Say(Oda, "Daylight. I was beginning to take it personally.")),
                /* 18 */ After(Dawn, Time(5 * Second), Spawn(1, "last", 72, 32, MissionOrder.Attack, Home, Grunt, Cleaver, Cleaver, Spearman, Spearman),
                    Spawn(1, "last", 84, 44, MissionOrder.Attack, Home, "Ogre", Cleaver, "Siege Engine").From(MatchSetup.Hard)),
                /* 19 */ Reserve(FinalWave, "last", false),
                /* 20 */ On(Time(HoldUntil), Done(0),
                    ClosingTalk(Tell(Aldren, "Dawn. And no riders.", Home),
                        Tell(Oda, "Corven keeps a tidy diary. Odd, that."),
                        Tell(Aldren, "Then we go to Gorak. Today.", Hero))),
                /* 21 */ After(Hold, Time(0), Fail(1)).Unless(WagonIn),
                /* 22 */ After(Hold, Time(30 * Second), Win()),
                // Nera reports from the watch. The timing follows the lulls,
                // independent of deployments or the men lost at the crossing.
                On(Lost("wat")),
                After(WagonIn, Reach(Home, "wat"), Say(Wat, "Bess got her wagon. I got the wheel.")).Unless(WatDown, Hold),
                On(Time(37 * Second), Say("Nera", "Two lakes. Still nowhere dry to sit.")),
                On(Time(74 * Second), Say("Nera", "The mortar's set. More than I can say for us.")),
                On(Time(110 * Second), Say("Nera", "The hall's dry. The bread's made its own choice.")),
                On(Time(146 * Second), Say("Nera", "The east bridge has a fine echo. Just the one.")),
                On(Time(217 * Second), Say("Nera", "Bess used to call the wagon the quiet job.")),
                On(Time(253 * Second), Say("Nera", "Someone marked the dry bench. In chalk.")),
                On(Time(289 * Second), Say("Nera", "A wall has two sides. Accounts show one.")),
                On(Time(325 * Second), Say("Nera", "The lake's quiet. It never did take a side.")),
                On(Time(361 * Second), Say("Nera", "The bridge is still ours. It has no opinion.")),
                On(Time(397 * Second), Say("Nera", "The second loaf is harder than the first wall.")),
                On(Time(433 * Second), Say("Nera", "So much for the dry bench.")),
                On(Time(469 * Second), Say("Nera", "Oda could name every stone by its bad side.")),
                On(Time(505 * Second), Say("Nera", "The Crown must have better roads than this.")),
                On(Time(575 * Second), Say("Nera", "No riders on the Crown road.")),
            },
        };
    }
}
