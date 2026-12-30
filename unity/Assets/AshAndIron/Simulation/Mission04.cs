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
        const int HoldUntil = 600 * Second;
        const int WreckAppears = 5, GuardsFall = 6, Dawn = 13, Hold = 15, WagonIn = 7;

        static MissionAction Raid(string tag, bool east, params string[] kinds) =>
            Spawn(1, tag, east ? 96 : 72, east ? 44 : 26, MissionOrder.Attack, Home, kinds);

        static MissionTrigger Wave(int seconds, string tag, bool east, bool split = false) =>
            On(Time(seconds * Second),
                Raid(tag, east, Grunt, Grunt, Cleaver, Spearman, Spearman),
                Raid(tag, east, Cleaver, Spearman).From(MatchSetup.Normal),
                Raid(tag, split ? !east : east, split ? new[] { Grunt, Cleaver, Spearman } : new[] { Cleaver }).From(MatchSetup.Hard));

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-04", map = "twinmere-basin",
            bank0 = new[] { 300, 250, 250 },
            heroMayReturn = true, heroLevel = new[] { 3, 1 }, heroLimit = new[] { 3, 0 },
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
                Area(Wagon, 60, 33, 6, 5).Shows("chest"),
            },
            goals = new[] { Goal("Hold the Town Hall until dawn", Hold), Optional("Bring in the stranded wagon") },
            triggers = new[]
            {
                /* 0 */ On(Lost(Home), Lose()).Unless(Hold),
                /* 1 */ On(Time(0), Show(0),
                    Say(Oda, "Stone holds what men cannot."),
                    Say("Gorak", "Where are our people, Warden?"),
                    Say("Nera", "He's asking about HIS people. Listen."),
                    Say(Aldren, "The Crown's riders will be here at dawn.")),
                /* 2 */ Wave(75, "south-1", false),
                /* 3 */ After(2, Dead("south-1"), Say(Aldren, "He came for an answer. He can have mine.")),
                /* 4 */ Wave(150, "east-1", true),
                /* 5 */ On(Time(180 * Second), Show(1), Reveal(Wagon),
                    Spawn(1, Guards, 63, 34, MissionOrder.Hold, null, Grunt, Spearman),
                    Spawn(1, Guards, 64, 34, MissionOrder.Hold, null, Cleaver).From(MatchSetup.Hard),
                    Say(Bess, "That's my wagon. It won't mend its own wheel.")),
                /* 6 */ After(WreckAppears, Dead(Guards)),
                /* 7 */ After(GuardsFall, Reach(Wagon, Hero), Done(1), Give(0, 0, 200),
                    SetProp(Wagon, MissionPropState.Open), Say(Bess, "Two hundred stone. I counted every lump.")).Unless(Hold),
                /* 8 */ Wave(255, "south-2", false),
                /* 9 */ Wave(340, "east-2", true, split: true),
                /* 10 */ Wave(430, "south-3", false, split: true),
                /* 11 */ Wave(505, "east-3", true, split: true),
                /* 12 */ After(11, Dead("east-3"), Say(Oda, "Even the stones look tired.")),
                /* 13 */ On(Time(540 * Second), Say(Oda, "Daylight. I was beginning to take it personally.")),
                /* 14 */ After(Dawn, Time(5 * Second),
                    Raid("last", false, Grunt, Grunt, Cleaver, Spearman, Spearman),
                    Raid("last", false, Cleaver, Spearman).From(MatchSetup.Normal),
                    Raid("last", true, Grunt, Cleaver, Spearman, "Siege Engine").From(MatchSetup.Hard)),
                /* 15 */ On(Time(HoldUntil), Done(0),
                    Say(Aldren, "Dawn. And no riders."),
                    Say(Oda, "Corven keeps a tidy diary. Odd, that."),
                    Say(Aldren, "Then we go to Gorak. Today.")),
                /* 16 */ After(Hold, Time(0), Fail(1)).Unless(WagonIn),
                /* 17 */ After(Hold, Time(30 * Second), Win()),
            },
        };
    }
}

