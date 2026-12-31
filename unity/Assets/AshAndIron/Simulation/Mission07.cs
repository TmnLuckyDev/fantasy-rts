using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    public static class Mission07
    {
        const string Oda = "Oda", Hob = "Hob", Aldren = "Aldren", Oll = "Gammer Oll";
        const string Peasant = "Peasant", Footman = "Footman", Archer = "Archer", Farm = "Farm";
        const string Ferry = "fisher-ferry", OllBoat = "oll-boat";
        const string Sheds = "ore-sheds", NormalGuard = "dock-sergeant", HardGuard = "yard-sergeant";
        const int ShowHard = 1, ShowNormal = 2, ShowEasy = 3;
        const int HardDeadline = 4, NormalDeadline = 5, EasyDeadline = 6, BeaconGoal = 3;
        const int HobDown = 7, ShedsCleared = 13;
        public const int ClosingTicks = 1;
        public const int BeaconGoalIndex = BeaconGoal;

        // det-ok: Fixed mission data, read only. Gull Narrows uses the AI-544 map markers.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-07", revision = 3, map = "c1-narrows", race1 = MatchSetup.Human,
            heroMayReturn = true, recoveryUntil = ShedsCleared, easyHealth = 25, heroLevel = new[] { 4, 1 }, heroLimit = new[] { 5, 0 },
            bank0 = new[] { 500, 500, 300 }, targetTicks = 12 * 60 * Second + ClosingTicks,
            skills = new[] { "shoulder-charge", "rallying-horn", "last-stand" },
            place = new[]
            {
                Put(0, "Town Hall", 12, 23), Put(0, "Barracks", 13, 18), Put(0, "Archery Range", 18, 18),
                Put(0, "Stables", 12, 27), Put(0, Farm, 9, 16), Put(0, Farm, 19, 24),
                Put(0, "Aldren the Warden", 14, 23), Put(0, Peasant, 16, 24).Named(Oda),
                Put(0, Peasant, 15, 24), Put(0, Peasant, 16, 25), Put(0, Peasant, 15, 25), Put(0, Peasant, 16, 26),
                Put(0, Footman, 13, 24, "hob").Named(Hob), Put(0, Footman, 15, 22), Put(0, Footman, 16, 22),
                Put(0, "Pikeman", 14, 21), Put(0, "Pikeman", 15, 21), Put(0, Archer, 16, 23),
                Put(0, Archer, 17, 24), Put(0, "Knight", 17, 23),

                Put(1, "Guard Tower", 57, 29), Put(1, "Guard Tower", 57, 24).From(MatchSetup.Normal),
                Put(1, Footman, 58, 28, NormalGuard).From(MatchSetup.Normal), Put(1, Archer, 59, 29),
                Put(1, "Pikeman", 59, 28).From(MatchSetup.Hard),
                Put(1, Footman, 66, 19), Put(1, Archer, 65, 34), Put(1, "Knight", 66, 20, HardGuard).From(MatchSetup.Hard),
                Put(1, "Pikeman", 66, 35).From(MatchSetup.Normal), Put(1, Archer, 66, 21).From(MatchSetup.Hard),
                Put(1, Footman, 65, 33), Put(1, Archer, 66, 33).From(MatchSetup.Normal),
                Put(1, "Knight", 64, 34).From(MatchSetup.Hard),
                Put(1, Farm, 68, 16, Sheds), Put(1, Farm, 69, 22, Sheds), Put(1, Farm, 65, 35, Sheds),
                Put(1, FirstMatchRaces.WarshipKind, 46, 22, "dock-warship", MissionOrder.Patrol, "dock-patrol").From(MatchSetup.Normal),
                Put(1, FirstMatchRaces.WarshipKind, 46, 15, "channel-warship", MissionOrder.Patrol, "channel-patrol").From(MatchSetup.Normal),
                Put(1, FirstMatchRaces.WarshipKind, 49, 32, "yard-warship", MissionOrder.Patrol, "yard-patrol").From(MatchSetup.Hard),
            },
            areas = new[]
            {
                Area("ferry", 24, 21, 6, 4), Area("oll-cove", 16, 36, 7, 6),
                Area("oll-berth", 23, 38, 1, 1),
                Area("dock-patrol", 49, 24, 1, 1), Area("channel-patrol", 50, 16, 1, 1), Area("yard-patrol", 47, 30, 1, 1),
                Area("beacon-island", 33, 32, 9, 7), Area("beacon", 37, 34, 4, 4).Shows("bell"), Area("far-shore", 50, 6, 7, 35),
                Area("dock-post", 55, 24, 8, 9), Area("yard-post", 63, 16, 8, 8), Area("captives", 64, 36, 6, 4),
            },
            goals = new[]
            {
                Goal("Destroy the three ore sheds", HardDeadline), Goal("Destroy the three ore sheds", NormalDeadline),
                Goal("Destroy the three ore sheds", EasyDeadline), Optional("Light the old beacon"),
            },
            triggers = new[]
            {
                /* 0 */ On(Time(0), Say(Oda, "Gull Narrows. Corven ships ore and people alike."),
                    Say(Aldren, "The people come home. He can keep the bill.")),
                // The core has no difficulty condition. Starting guards select exactly one clock at tick zero.
                /* 1 */ On(Reach("yard-post", HardGuard, 1), Show(0)),
                /* 2 */ On(Reach("dock-post", NormalGuard, 1), Show(1)).Unless(ShowHard),
                /* 3 */ On(Time(0), Show(2)).Unless(ShowHard, ShowNormal),
                /* 4 */ After(ShowHard, Time(10 * 60 * Second), Lose()).Unless(ShedsCleared),
                /* 5 */ After(ShowNormal, Time(12 * 60 * Second), Lose()).Unless(ShedsCleared),
                /* 6 */ After(ShowEasy, Time(15 * 60 * Second), Lose()).Unless(ShedsCleared),
                /* 7 */ On(Dead("hob")),
                /* 8 */ On(Reach("ferry", Hero), Say(Hob, "I barely trust dry land. Now this.")).Unless(HobDown, ShedsCleared),
                /* 9 */ On(Reach("oll-cove", Hero),
                    Spawn(0, OllBoat, 27, 39, MissionOrder.Land, "oll-berth", FirstMatchRaces.TransportShip),
                    SpawnAboard(0, OllBoat, "oll", Peasant).Named(Oll),
                    SpawnAboard(0, OllBoat, "oll-archer", Archer, Archer)).Unless(ShedsCleared),
                /* 10 */ On(Reach("beacon-island", Hero), Show(BeaconGoal)).Unless(ShedsCleared),
                /* 11 */ On(Reach("beacon", Hero), SetProp("beacon", MissionPropState.Lit), Reveal("far-shore"), Done(BeaconGoal),
                    Say(Aldren, "Still burns. That's one thing they didn't sell.")).Unless(ShedsCleared),
                /* 12 */ On(Hit(Sheds), Say("Corven", "You cannot sink a ledger, Warden.")),
                /* 13 */ On(Dead(Sheds), Reveal("captives"),
                    Spawn(0, "tam", 66, 36, MissionOrder.Hold, null, Peasant).Named("Tam"),
                    Spawn(0, "captives", 67, 37, MissionOrder.Hold, null, Peasant, Peasant)),
                /* 14 */ After(ShedsCleared, Time(0), Done(0)).Unless(ShowNormal, ShowEasy),
                /* 15 */ After(ShedsCleared, Time(0), Done(1)).Unless(ShowHard, ShowEasy),
                /* 16 */ After(ShedsCleared, Time(0), Done(2)).Unless(ShowHard, ShowNormal),
                /* 17 */ After(ShedsCleared, Time(0),
                    ClosingTalk(Tell(Aldren, "Every hold is open.", "captives"),
                        Tell("Tam", "Corven ran for the pass. With the book."),
                        Tell(Oda, "Then we ring him out of it."))),
                /* 18 */ After(17, Time(ClosingTicks), Win()),
                /* 19 */ On(Reach("yard-post", Hero), Say(Aldren, "Ore in one shed. People in the next.")).Unless(ShedsCleared),
                /* 20 */ On(Reach("ferry", Hero),
                    Spawn(0, Ferry, 28, 22, MissionOrder.Hold, null, FirstMatchRaces.TransportShip)).Unless(ShedsCleared),
                /* 21 */ After(9, Reach("oll-cove", "oll"), Say(Oll, "Two bows. The boat can keep its oars.")).Unless(ShedsCleared),
                /* 22 */ On(Reach("dock-post", Hero), Say(Aldren, "A toll in arrows. Corven keeps his books.")).Unless(ShedsCleared),
                /* 23 */ On(Reach("captives", Hero), Say("Tam", "The locks cost more than we did.")).Unless(ShedsCleared),
            },
        };
    }
}
