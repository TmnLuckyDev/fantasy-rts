using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-545: Eyes in the Reeds. The three camp clears stay true in any order.
    public static class Mission02
    {
        const string Nera = "Nera", Hob = "Hob", Oll = "Gammer Oll";
        const string Grunt = "Grunt", Spearman = "Spearman", Cleaver = "Cleaver", Archer = "Archer";
        const string Normal = MatchSetup.Normal, Hard = MatchSetup.Hard;
        const int HobDown = 1, RoadClear = 2, HutClear = 4, RacksClear = 6, WestCampsClear = 12, CampsClear = 14, OllDown = 16, ReedPost = 18;

        static MissionPlace Guard(string kind, int x, int y, string tag, string from = null) =>
            Put(1, kind, x, y, tag).From(from);

        public const int WatchStoneGoal = 3;

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-02", map = "c1-reedmarsh", revision = 3, targetTicks = 420 * Second, easyHealth = 30,
            heroLevel = new[] { 1, 1 }, heroLimit = new[] { 0, 2 },
            buildings = new string[0], units = new string[0], research = new string[0],
            skills = new[] { "pinning-shot", "spotters-flare" },
            place = new[]
            {
                Put(0, "Nera the Pathfinder", 8, 9),
                Put(0, "Scout", 9, 9, "scout"),
                Put(0, "Footman", 7, 9, "hob").Named(Hob), Put(0, "Footman", 10, 9),
                Put(0, Archer, 6, 8), Put(0, Archer, 7, 8), Put(0, Archer, 9, 8), Put(0, Archer, 10, 8),
                Guard(Grunt, 10, 36, "racks"), Guard(Grunt, 11, 37, "racks"),
                Guard(Grunt, 9, 37, "racks", Normal), Guard(Grunt, 12, 36, "racks", Hard),
                Guard(Grunt, 31, 24, "road"), Guard(Spearman, 33, 25, "road"),
                Guard(Grunt, 32, 24, "road", Normal), Guard(Spearman, 33, 24, "road", Normal),
                Guard(Grunt, 31, 25, "road", Hard),
                Guard(Grunt, 54, 33, "fire"), Guard(Grunt, 55, 35, "fire"), Guard(Spearman, 57, 39, "fire"),
                Guard(Grunt, 54, 35, "fire", Normal), Guard(Spearman, 56, 39, "fire", Normal),
                Guard(Cleaver, 56, 37, "fire", Normal), Guard(Grunt, 55, 34, "fire", Hard),
                Put(1, Grunt, 23, 22, "walker", MissionOrder.Patrol, "causeway"),
                Put(1, Grunt, 24, 21, "walker", MissionOrder.Patrol, "causeway").From(Normal),
                Guard(Grunt, 36, 25, "hut"), Guard(Grunt, 37, 25, "hut", Normal),
                Guard(Grunt, 34, 27, "hut", Hard),
            },
            areas = new[]
            {
                Area("start", 5, 6, 7, 6), Area("camp_nw", 8, 35, 5, 3),
                Area("camp_mid", 31, 24, 5, 3), Area("camp_east", 53, 33, 6, 7),
                Area("causeway", 25, 21, 3, 4), Area("ford", 41, 22, 3, 3),
                Area("hut", 34, 25, 5, 4), Area("watch", 32, 38, 3, 2),
                Area("reed-post", 45, 11, 3, 3), Area("back-bank", 49, 18, 5, 5),
                Area("fire-rim", 53, 29, 4, 4),
            },
            goals = new[]
            {
                Goal("Search the fish racks"), Goal("Search the sunken road"),
                Goal("Look for signs of the missing"), Optional("Climb to the watch stone"),
                Optional("Help Gammer Oll"),
            },
            triggers = new[]
            {
                /* 0 */ On(Time(0), Show(0), Show(1), Show(2), Talk(
                    Tell(Nera, "Tam vanished from Millbrook. His tracks lead here.", "start"),
                    Tell(Hob, "Reedmarsh. Even the road gets its feet wet.", "hob"),
                    Tell(Nera, "My brother knew these camps as well as I do.", Hero))),
                /* 1 */ On(Dead("hob")),
                /* 2 */ On(Dead("road"), Done(1), Say(Nera, "A child's shoe. An orc child's.")),
                /* 3 */ On(Reach("camp_mid", Hero), Say(Nera, "They're prodding the mud. They lost something.")).Unless(RoadClear),
                /* 4 */ On(Dead("hut"), Done(4), Spawn(0, "oll", 34, 26, MissionOrder.Hold, null, Archer).Named(Oll),
                    Say(Oll, "Forty years I shot eels. Men are bigger.")),
                /* 5 */ On(Reach("hut", Hero), Show(4), Say(Oll, "Two louts on my step, and me out of eels.")).Unless(HutClear),
                /* 6 */ On(Dead("racks"), Done(0), LevelUp(2), Say(Nera, "That one kept calling 'Brakka'. Who is that?")),
                /* 7 */ On(Dead("fire"), Done(2)),
                /* 8 */ On(Reach("ford", Hero),
                    Spawn(1, "ambush", 44, 23, MissionOrder.Attack, "ford", Grunt, Grunt).From(Normal),
                    Spawn(1, "ambush", 44, 22, MissionOrder.Attack, "ford", Grunt, Grunt).From(Hard)),
                /* 9 */ On(Lost("ambush"), Say(Hob, "Reeds with legs! I knew it!")).Unless(HobDown),
                /* 10 */ On(Reach("watch", Hero), Show(WatchStoneGoal), Done(WatchStoneGoal), Reveal("camp_nw"), Reveal("camp_mid"),
                    Say(Nera, "The old watch stone. Tam loved it up here.")),
                /* 11 */ On(Reach("watch", Hero), Say(Hob, "The washing is getting wetter.")).Unless(HobDown),
                /* 12 */ After(RacksClear, Dead("road")),
                /* 13 */ On(Reach("camp_mid", Hero), Say(Hob, "Keys, I'd say. Happens to us all.")).Unless(HobDown, RoadClear),
                /* 14 */ After(WestCampsClear, Dead("fire")),
                /* 15 */ After(CampsClear, Time(0), ClosingTalk(
                    Tell(Nera, "Tam's bell clapper. He tied that red cord.", Hero),
                    Tell(Nera, "They were searching, not guarding anyone.", Hero),
                    Tell(Nera, "The Warden needs to hear this.", Hero)), Win()),
                /* 16 */ On(Dead("oll")),
                /* 17 */ After(HutClear, Reach("hut", Hero),
                    Heal("hut"), Say(Nera, "Dry linen. Oll runs a better camp than we do.")),
                /* 18 */ On(Reach("reed-post", "scout"), Reveal("back-bank"),
                    Say(Nera, "Those stakes are Oll's. She kept this bank dry.")),
                /* 19 */ After(ReedPost, Reach("back-bank", "scout"), Reveal("fire-rim"),
                    Say(Nera, "Dry to the rise. Oll never did like wet feet.")),
                /* 20 */ After(WestCampsClear, Time(0), LevelUp(3)),
                /* 21 */ After(HutClear, Reach("ford", "oll"),
                    Say(Oll, "Eels duck quicker than that lot.")).Unless(OllDown, CampsClear),
            }
        };
    }
}
