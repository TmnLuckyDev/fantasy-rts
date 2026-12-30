using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-550: the final assault across the unchanged Ironbreak Pass.
    public static class Mission08
    {
        const string Oda = "Oda", Corven = "Corven", Gorak = "Gorak", Aldren = "Aldren", Tam = "Tam";
        public const int FortFallen = 1, ShrineFound = 7, GateKnown = 9, FriendsArrive = 10, BellsRing = 13;
        const int End = 15;

        static MissionEnemy Defence(int firstWave, int size, int interval) => new MissionEnemy
        {
            buildings = new[] { "Town Hall", "Barracks", "Farm", "Archery Range", "Blacksmith", "Guard Tower" },
            units = new[] { "Peasant", "Footman", "Pikeman", "Archer" },
            firstWaveTick = firstWave * Second, waveSize = size, waveIntervalTicks = interval * Second,
            rebuild = false,
        };

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-08", map = "ironbreak-pass", race1 = MatchSetup.Human, computer = true,
            hall0 = 1, hall1 = 2, heroMayReturn = true, easyHealth = 30,
            heroLevel = new[] { 4, 1 }, heroLimit = new[] { 5, 0 },
            targetTicks = 15 * 60 * Second,
            bank0 = new[] { 500, 350, 200 }, bank1 = new[] { 420, 290, 200 },
            enemyEasy = Defence(510, 5, 155), enemyNormal = Defence(370, 7, 130), enemyHard = Defence(315, 9, 100),
            place = new[]
            {
                Put(0, "Town Hall", 6, 6, "home"), Put(0, "Guard Tower", 21, 12, "bell"),
                Put(0, "Aldren the Warden", 17, 7),
                Put(0, "Peasant", 4, 7), Put(0, "Peasant", 5, 7), Put(0, "Peasant", 6, 7),
                Put(0, "Peasant", 7, 7), Put(0, "Peasant", 8, 7).Named(Oda),
                Put(0, "Footman", 15, 6).Named("Hob"), Put(0, "Footman", 16, 8), Put(0, "Footman", 17, 9),
                Put(0, "Pikeman", 16, 6), Put(0, "Pikeman", 18, 8),
                Put(0, "Archer", 15, 8, "nera").Named("Nera", health: 50),

                // Three distinct posts along the trail and a thin watch at the side gate.
                Put(1, "Footman", 58, 15, "toll"), Put(1, "Footman", 59, 15, "toll"),
                Put(1, "Pikeman", 60, 16, "toll").From(MatchSetup.Normal),
                Put(1, "Archer", 60, 14, "toll").From(MatchSetup.Hard),
                Put(1, "Pikeman", 85, 48, "shrine"), Put(1, "Archer", 86, 50, "shrine"),
                Put(1, "Footman", 86, 49, "shrine").From(MatchSetup.Normal),
                Put(1, "Archer", 87, 51, "shrine").From(MatchSetup.Hard),
                Put(1, "Guard Tower", 110, 53, "road-post").From(MatchSetup.Normal),
                Put(1, "Footman", 106, 52, "road-post"), Put(1, "Archer", 107, 53, "road-post"),
                Put(1, "Pikeman", 108, 52, "road-post").From(MatchSetup.Hard),
                Put(1, "Archer", 118, 68, "side-watch"),

                // East ridge, with a second line facing the road on Hard.
                Put(1, "Wall", 125, 68), Put(1, "Wall", 125, 69), Put(1, "Wall", 125, 70),
                Put(1, "Wall", 133, 56), Put(1, "Wall", 133, 57), Put(1, "Wall", 133, 58),
                Put(1, "Wall", 137, 58), Put(1, "Wall", 138, 58), Put(1, "Wall", 139, 58),
                Put(1, "Wall", 134, 61).From(MatchSetup.Hard),
                Put(1, "Wall", 135, 61).From(MatchSetup.Hard),
                Put(1, "Wall", 136, 61).From(MatchSetup.Hard),
                Put(1, "Wall", 137, 61).From(MatchSetup.Hard),
                Put(1, "Guard Tower", 134, 60), Put(1, "Guard Tower", 139, 61).From(MatchSetup.Normal),
                Put(1, "Guard Tower", 131, 65).From(MatchSetup.Hard),
                Put(1, "Town Hall", 137, 65, "fort"),
                Put(1, "Barracks", 139, 66), Put(1, "Archery Range", 135, 67), Put(1, "Blacksmith", 137, 68),
                Put(1, "Farm", 133, 65), Put(1, "Farm", 140, 65), Put(1, "Farm", 139, 69),
                Put(1, "Peasant", 140, 64, order: MissionOrder.Free), Put(1, "Peasant", 141, 65, order: MissionOrder.Free),
                Put(1, "Peasant", 138, 66, order: MissionOrder.Free), Put(1, "Peasant", 138, 65, order: MissionOrder.Free),
                Put(1, "Footman", 135, 63, order: MissionOrder.Free),
                Put(1, "Archer", 136, 63, order: MissionOrder.Free),
                Put(1, "Pikeman", 137, 63, order: MissionOrder.Free).From(MatchSetup.Normal),
                Put(1, "Archer", 138, 63, order: MissionOrder.Free).From(MatchSetup.Hard),
            },
            areas = new[]
            {
                Area("bell", 19, 10, 5, 5).Shows("bell"), Area("shrine", 82, 46, 7, 8).Shows("shrine"),
                Area("side-gate", 116, 65, 16, 6), Area("toll", 55, 12, 9, 8),
            },
            goals = new[] { Goal("Destroy Corven's Town Hall"), Optional("Keep Oda's bell tower standing") },
            triggers = new[]
            {
                /*  0 */ On(Dead("home"), Lose()).Unless(FortFallen),
                /*  1 */ On(Dead("fort"), Done(0)),
                /*  2 */ On(Dead("bell"), Fail(1)).Unless(11),
                /*  3 */ On(Time(0), Show(0), Show(1), Say(Oda, "His walls. Our bells.")),
                /*  4 */ On(Time(8 * Second), Say(Corven, "I count your dead, Warden. Do you?")).Unless(FortFallen),
                /*  5 */ On(Reach("toll", Hero), Say("Hob", "A toll. Shall I tell him what I've got on me?")).Unless(FortFallen),
                /*  6 */ On(Dead("shrine")),
                /*  7 */ After(6, Reach("shrine", Hero), SetProp("shrine", MissionPropState.Lit), Heal("shrine"),
                    Reveal("side-gate"), Say("Nera", "Bootprints. Same man. Same bad heel.")).Unless(GateKnown, FortFallen),
                /*  8 */ After(6, Reach("shrine", Hero), SetProp("shrine", MissionPropState.Lit), Heal("shrine")).Unless(ShrineFound, FortFallen),
                /*  9 */ On(Time(360 * Second), Reveal("side-gate"),
                    Say(Gorak, "There is a side gate. I watched him build it.")).Unless(ShrineFound, FortFallen),
                // The completed Range is the data trigger available for the level-two milestone.
                /* 10 */ On(Stands("Archery Range"),
                    Spawn(0, "wat", 9, 4, MissionOrder.Hold, null, "Pikeman").Named("Wat"),
                    Spawn(0, "bess", 10, 4, MissionOrder.Hold, null, "Peasant").Named("Bess"),
                    Spawn(0, "oll", 11, 4, MissionOrder.Hold, null, "Archer").Named("Gammer Oll"),
                    Spawn(0, "tam", 12, 4, MissionOrder.Hold, null, "Peasant").Named(Tam),
                    Say("Bess", "I brought bread. The hard kind.")).Unless(FortFallen),
                /* 11 */ After(FortFallen, Time(0), Done(1)).Unless(2),
                /* 12 */ After(FortFallen, Time(0), Say(Oda, "Millbrook's bell. New rope.")),
                /* 13 */ After(FortFallen, Time(8 * Second), Say(Tam, "May I?"), SetProp("bell", MissionPropState.Lit)),
                /* 14 */ After(BellsRing, Time(6 * Second), Say(Gorak, "The buyer of the iron is my own high chief.")),
                /* 15 */ After(BellsRing, Time(14 * Second), Say(Aldren, "Go home, Gorak. You won't go unarmed.")),
                /* 16 */ After(End, Time(8 * Second), Win()),
            },
        };
    }
}
