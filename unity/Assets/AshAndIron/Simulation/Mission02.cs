using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-545: Eyes in the Reeds. The three camp clears stay true in any order.
    public static class Mission02
    {
        const string Nera = "Nera", Hob = "Hob", Oll = "Gammer Oll";
        const string Grunt = "Grunt", Spearman = "Spearman", Cleaver = "Cleaver", Archer = "Archer";
        const string Normal = MatchSetup.Normal, Hard = MatchSetup.Hard;
        const int HobDown = 1, RoadClear = 2, HutClear = 4, RacksClear = 6, WestCampsClear = 12, CampsClear = 14;

        static MissionPlace Guard(string kind, int x, int y, string tag, string from = null) =>
            Put(1, kind, x, y, tag).From(from);

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-02", map = "c1-reedmarsh", revision = 2, targetTicks = 420 * Second, easyHealth = 30,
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
                Guard(Grunt, 54, 35, "fire"), Guard(Grunt, 56, 35, "fire"), Guard(Spearman, 55, 37, "fire"),
                Guard(Grunt, 54, 36, "fire", Normal), Guard(Spearman, 56, 37, "fire", Normal),
                Guard(Cleaver, 55, 36, "fire", Normal), Guard(Grunt, 57, 35, "fire", Hard),
                Put(1, Grunt, 23, 22, "walker", MissionOrder.Patrol, "causeway"),
                Put(1, Grunt, 24, 21, "walker", MissionOrder.Patrol, "causeway").From(Normal),
                Guard(Grunt, 36, 25, "hut"), Guard(Grunt, 37, 25, "hut", Normal),
                Guard(Grunt, 34, 27, "hut", Hard),
            },
            areas = new[]
            {
                Area("start", 5, 6, 7, 6), Area("camp_nw", 8, 35, 5, 3),
                Area("camp_mid", 31, 24, 5, 3), Area("camp_east", 53, 34, 5, 4),
                Area("causeway", 25, 21, 3, 4), Area("ford", 41, 22, 3, 3),
                Area("hut", 34, 25, 5, 4), Area("watch", 32, 38, 3, 2),
                Area("reed-post", 45, 11, 3, 3), Area("back-bank", 49, 18, 5, 5),
            },
            goals = new[]
            {
                Goal("Search the fish racks"), Goal("Search the sunken road"),
                Goal("Search the chief's fire"), Optional("Climb to the watch stone"),
                Optional("Help Gammer Oll"),
            },
            triggers = new[]
            {
                /* 0 */ On(Time(0), Show(0), Show(1), Show(2), Talk(
                    Tell(Nera, "My brother rang the bell at Millbrook.", "start"),
                    Tell(Hob, "And now I'm wading to his bell. Lovely.", "hob"),
                    Tell(Nera, "I hid in these reeds as a child.", Hero),
                    Tell(Hob, "Did you ever find the way out?", "hob"))),
                /* 1 */ On(Dead("hob")),
                /* 2 */ On(Dead("road"), Done(1), Say(Nera, "A child's shoe. An orc child's.")),
                /* 3 */ On(Reach("camp_mid", Hero), Say(Nera, "They're prodding the mud. They lost something.")).Unless(RoadClear),
                /* 4 */ On(Dead("hut"), Done(4), Spawn(0, "oll", 34, 26, MissionOrder.Hold, null, Archer).Named(Oll),
                    Say(Oll, "Forty years I shot eels. Men are bigger.")),
                /* 5 */ On(Reach("hut", Hero), Show(4), Say(Oll, "Two louts on my step, and me out of eels.")).Unless(HutClear),
                /* 6 */ On(Dead("racks"), Done(0), Say(Nera, "That one kept calling 'Brakka'. Who is that?")),
                /* 7 */ On(Dead("fire"), Done(2)),
                /* 8 */ On(Reach("ford", Hero),
                    Spawn(1, "ambush", 44, 23, MissionOrder.Attack, "ford", Grunt, Grunt).From(Normal),
                    Spawn(1, "ambush", 44, 22, MissionOrder.Attack, "ford", Grunt, Grunt).From(Hard)),
                /* 9 */ On(Lost("ambush"), Say(Hob, "Reeds with legs! I knew it!")).Unless(HobDown),
                /* 10 */ On(Reach("watch", Hero), Show(3), Done(3), Reveal("camp_nw"), Reveal("camp_mid"), Reveal("camp_east"),
                    Say(Nera, "The old watch stone. Tam loved it up here.")),
                /* 11 */ On(Reach("watch", Hero), Say(Hob, "You can see their washing from here.")).Unless(HobDown),
                /* 12 */ After(RacksClear, Dead("road")),
                /* 13 */ On(Reach("camp_mid", Hero), Say(Hob, "Keys, I'd say. Happens to us all.")).Unless(HobDown, RoadClear),
                /* 14 */ After(WestCampsClear, Dead("fire")),
                /* 15 */ After(CampsClear, Time(0), Talk(
                    Tell(Nera, "Tam's bell clapper. He tied that red cord.", Hero),
                    Tell(Hob, "Then he's alive, miss. Or he was.", "hob"),
                    Tell(Nera, "They weren't guarding anyone. They searched.", Hero),
                    Tell(Hob, "Orcs, missing folk? Who'd take an orc?", "hob"),
                    Tell(Nera, "The Warden needs to hear this.", Hero)), Win()).Unless(HobDown),
                /* 16 */ After(CampsClear, Time(0), Talk(
                    Tell(Nera, "Tam's bell clapper. He tied that red cord.", Hero),
                    Tell(Nera, "They weren't guarding anyone. They searched.", Hero),
                    Tell(Nera, "The Warden needs to hear this.", Hero)), Win()),
                /* 17 */ On(Lost("fire"), SendAttack("fire", "camp_east")),
                /* 18 */ After(HutClear, Reach("hut", Hero),
                    Heal("hut"), Say(Nera, "Oll kept dry rags. Bind up what you can.")),
                /* 19 */ On(Reach("reed-post", "scout"), Reveal("back-bank"),
                    Say(Nera, "Stakes in the mud. The back bank will hold.")),
            }
        };
    }
}
