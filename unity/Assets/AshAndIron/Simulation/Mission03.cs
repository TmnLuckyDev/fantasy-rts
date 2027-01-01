using System;
using System.Collections.Generic;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-542: campaign mission 3, "Smoke at Ashford", the first mission with a base. Story beats are those of AI-520a.
    // Cells are map cells of ashford-original (88x40). Counts "a/b/c" are Easy/Normal/Hard.
    public static class Mission03
    {
        public const string Id = "c1-03";
        const string Aldren = "Aldren the Warden", Footman = "Footman", Pikeman = "Pikeman", Peasant = "Peasant",
            Grunt = "Grunt", Spearman = "Spearman", Cleaver = "Cleaver";
        const int Minute = 60 * Second;
        const int RoadReached = 18;

        // det-ok: built once from constants, read only.
        public static readonly MissionDef Def = Build();

        static MissionDef Build()
        {
            var place = new List<MissionPlace>
            {
                Put(0, "Town Hall", 6, 11, "home"), Put(0, Aldren, 10, 12),
                Put(0, Peasant, 7, 9), Put(0, Peasant, 8, 9), Put(0, Peasant, 9, 9).Named("Oda", 100),
                Put(0, Footman, 11, 11, "hob").Named("Hob"), Put(0, Footman, 11, 13),
                Put(1, "Great Hall", 81, 28, "hall"),
            };
            Group(place, "cart", 37, 34, Grunt, 3, 6, 10);
            Group(place, "toll", 36, 5, Grunt, 2, 4, 7);
            Group(place, "toll", 36, 5, Spearman, 1, 2, 4);
            Group(place, "gate", 66, 28, Grunt, 4, 10, 18);
            Group(place, "gate", 66, 28, Spearman, 2, 5, 9);
            Group(place, "pens", 74, 24, Grunt, 6, 14, 24);
            Group(place, "guard", 79, 27, Grunt, 6, 14, 20);
            Group(place, "guard", 79, 27, Cleaver, 1, 5, 12);

            var triggers = new List<MissionTrigger>
            {
                On(Dead("home"), Lose()),
                On(Time(0), Show(0), Talk(
                    Tell("Oda", "Ashford has one hall and a lot of smoke.", "home"),
                    Tell("Aldren", "The raiders stayed. Ashford needs its crossing.", Hero),
                    Tell("Corven", "Gold from the Crown. I counted it twice.", "home"))),
                On(Stands("Farm"), Open("Barracks"), Say("Oda", "A roof. The rain will take it personally.")),
                On(Stands("Barracks"), Spawn(0, "pikes", 12, 15, MissionOrder.Hold, null, Pikeman, Pikeman),
                    Say("Pikeman", "Ashford's old guard. They kept our pikes dry.")),
                On(Reach("cart", Hero), Show(1), Say("Bess", "Off my cart! Oh. It's you, Warden.")),
                After(4, Dead("cart"), Done(1), Give(120), SetProp("cart", MissionPropState.Open),
                    Spawn(0, "bess", 37, 34, MissionOrder.Hold, null, Peasant).Named("Bess"), Say("Bess", "They sat on half the loaves.")),
                On(Reach("toll", Hero), Show(2), Say("Aldren", "The toll shed. Hob still owes them a penny.")),
                After(6, Dead("toll"), Done(2), Give(0, 0, 120), SetProp("toll", MissionPropState.Open), Say("Oda", "Good dressed stone. I'll have that.")),
                On(Reach("gatewatch", Hero), Say("Aldren", "They meant to stay. Why here?")),
                On(Time(7 * Minute), Say("Corven", "How many men left, Warden? For my book.")),
                // Pikeman training: after the first raid is beaten, at the latest at 6:00.
                On(Dead("raid1"), Open(Pikeman)),
                On(Time(6 * Minute), Open(Pikeman)),
                On(Reach("pens", Hero), Show(3)),
                On(Dead("pens"), Done(3), Heal("pens"), SetProp("pens", MissionPropState.Open),
                    Say("Oda", "Clean linen. First thing here without teeth.")),
                On(Hit("hall"), SendAttack("guard", "fort")),
                // The talk comes before Win: nothing can be lost after the hall has fallen.
                On(Dead("hall"), Done(0), ClosingTalk(
                    Tell("Aldren", "They had time to run, Oda. They stayed.", "fort"),
                    Tell("Oda", "Folk stay put when they're looking.", Hero),
                    Tell("Aldren", "We'll see who comes looking after dark.", "fort")), Win()),
                On(Time(30 * Second), Say("Corven", "The Crown enters this under repairs.")),
                On(Time(65 * Second), Say("Oda", "The last toll keeper charged me for mud.")).Unless(RoadReached),
                On(Reach("rally", Hero), Say("Aldren", "Ashford still has boots for this road.")),
                On(Hit("pens"), SendAttack("pens", "pens")),
                On(Reach("home", "bess"),
                    Say("Bess", "Bread for the hall. The good crust, too.")),
                On(Reach("fort", "pikes"), Say("Pikeman", "Still the same crossing. Worse toll.")),
                On(Time(100 * Second), Say("Corven", "The Crown owns the road as far as the reeds.")).Unless(RoadReached),
                On(Time(135 * Second), Say("Oda", "Tell that to the road. It sank last winter.")).Unless(RoadReached),
                On(Time(170 * Second), Say("Corven", "I was told repairs were a local concern.")).Unless(RoadReached),
                On(Time(205 * Second), Say("Oda", "Locally, we call it a river.")).Unless(RoadReached),

            };
            // Hard only: one raid more, at 3:00. Then everyone at 4:00 and every second minute. The raids go on so that a
            // match nobody presses still ends.
            triggers.Add(RaidAt(3, "raid0", 0, 0, 4));
            for (int minute = 4; minute <= 120; minute += 2)
            {
                // Every raid is one stronger, up to three more. From minute 18 they grow again: a camp nobody commands falls.
                int more = Math.Min(3, (minute - 4) / 2) + Math.Max(0, Math.Min(12, (minute - 16) / 2));
                triggers.Add(RaidAt(minute, minute == 4 ? "raid1" : "raid", 2 + more, 4 + more, 6 + more));
            }

            return new MissionDef
            {
                id = Id, map = FirstMatchSettings.AshfordOriginal, revision = 3,
                bank0 = new[] { 250, 150, 60 }, heroLevel = new[] { 2, 1 }, heroLimit = new[] { 3, 0 }, heroMayReturn = true, defensiveWinTarget = "hall",
                targetTicks = 10 * Minute,
                buildings = new[] { "Town Hall", "Farm" }, units = new[] { Peasant, Footman }, research = new string[0],
                skills = new[] { "shoulder-charge", "rallying-horn" },
                place = place.ToArray(),
                areas = new[]
                {
                    Area("home", 2, 7, 12, 10), Area("rally", 18, 0, 8, 40), Area("cart", 33, 31, 9, 8).Shows("chest"), Area("toll", 31, 2, 10, 7).Shows("chest"),
                    Area("gatewatch", 60, 24, 10, 9), Area("fort", 76, 24, 11, 9),
                    Area("pens", 71, 21, 6, 6).Shows("chest"),
                },
                goals = new[] { Goal("Destroy the raiders' Great Hall"), Optional("Bring in Bess's cart"), Optional("Reopen the toll shed"), Optional("Clear the raiders' pens") },
                triggers = triggers.ToArray(),
            };
        }

        static void Group(List<MissionPlace> place, string tag, int x, int y, string kind, int easy, int normal, int hard)
        {
            for (int i = 0; i < hard; i++)
            {
                var p = Put(1, kind, x, y, tag);
                if (i >= easy) p.From(i < normal ? MatchSetup.Normal : MatchSetup.Hard);
                place.Add(p);
            }
        }

        // Grunts from the raiders' side of the south bridge, straight at the hall: easy/normal/hard of them.
        static MissionTrigger RaidAt(int minute, string tag, int easy, int normal, int hard)
        {
            var actions = new MissionAction[hard];
            for (int i = 0; i < hard; i++)
            {
                actions[i] = Spawn(1, tag, 62, 30, MissionOrder.Attack, "home", Grunt);
                if (i >= easy) actions[i].From(i < normal ? MatchSetup.Normal : MatchSetup.Hard);
            }
            return On(Time(minute * Minute), actions);
        }
    }
}
