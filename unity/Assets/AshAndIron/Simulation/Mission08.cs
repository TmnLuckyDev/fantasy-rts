using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    [System.Flags]
    public enum CampaignChoice { None = 0, SparedWorkers = 1, LitBeacon = 2 }

    // AI-550: the final assault across the unchanged Ironbreak Pass.
    public static class Mission08
    {
        const string Oda = "Oda", Corven = "Corven", Gorak = "Gorak", Aldren = "Aldren", Tam = "Tam";
        const int BeaconUnlit = 17;
        const int SparedWorkers = 15, LitBeacon = 16;
        public const int FortFallen = 1, ShrineFound = 7, GateKnown = 9, FriendsArrive = 10, Closing = 12;

        static MissionEnemy Defence(int firstWave, int size, int interval) => new MissionEnemy
        {
            buildings = new[] { "Town Hall", "Barracks", "Blacksmith", "Guard Tower" },
            units = new[] { "Footman", "Pikeman" },
            firstWaveTick = firstWave * Second, waveSize = size, waveIntervalTicks = interval * Second,
            rebuild = false,
        };

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-08", revision = 3, map = "ironbreak-pass", race1 = MatchSetup.Human, computer = true,
            hall0 = 1, hall1 = 2, heroMayReturn = true, easyHealth = 40,
            heroLevel = new[] { 4, 1 }, heroLimit = new[] { 5, 0 },
            targetTicks = 15 * 60 * Second,
            bank0 = new[] { 500, 350, 200 }, bank1 = new[] { 240, 200, 125 },
            enemyEasy = Defence(790, 5, 155), enemyNormal = Defence(390, 6, 235), enemyHard = Defence(340, 8, 205),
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
                Put(1, "Peasant", 140, 64), Put(1, "Peasant", 141, 65),
                Put(1, "Peasant", 138, 66, order: MissionOrder.Free).From(MatchSetup.Hard), Put(1, "Peasant", 138, 65, order: MissionOrder.Free),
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
                /*  3 */ On(Time(0), Show(0), Show(1), Say(Oda, "Ironbreak Pass. Corven took the book inside.")),
                /*  4 */ On(Time(8 * Second), Say(Aldren, "A ledger is a thin reason for thick walls.")).Unless(FortFallen),
                /*  5 */ On(Reach("toll", Hero), Say("Hob", "A toll. Shall I tell him what I've got on me?")).Unless(FortFallen),
                /*  6 */ On(Dead("shrine")),
                /*  7 */ After(6, Reach("shrine", Hero), SetProp("shrine", MissionPropState.Lit), Heal("shrine"),
                    Reveal("side-gate"), Say("Nera", "Bootprints. Same man. Same bad heel.")).Unless(GateKnown, FortFallen),
                /*  8 */ After(6, Reach("shrine", Hero), SetProp("shrine", MissionPropState.Lit), Heal("shrine")).Unless(ShrineFound, FortFallen),
                /*  9 */ On(Time(360 * Second), Reveal("side-gate"),
                    Say(Gorak, "I knew his work by the crooked hinges.")).Unless(ShrineFound, FortFallen),
                /* 10 */ On(HallLevel(2),
                    Spawn(0, "wat", 9, 4, MissionOrder.Hold, null, "Pikeman").Named("Wat"),
                    Spawn(0, "bess", 10, 4, MissionOrder.Hold, null, "Peasant").Named("Bess"),
                    Spawn(0, "oll", 11, 4, MissionOrder.Hold, null, "Archer").Named("Gammer Oll"),
                    Spawn(0, "tam", 12, 4, MissionOrder.Hold, null, "Peasant").Named(Tam),
                    Say("Bess", "I brought bread. The hard kind.")).Unless(FortFallen),
                /* 11 */ After(FortFallen, Time(0), Done(1)).Unless(2),
                /* 12 */ After(FortFallen, Time(0), Reveal("bell"), SetProp("bell", MissionPropState.Lit),
                    ClosingTalk(Tell(Tam, "Millbrook's bell. New rope. May I?", "bell"),
                        Tell(Gorak, "The buyer of the iron is my own high chief.", lightProp: "bell"),
                        Tell(Aldren, "Go home, Gorak. You won't go unarmed."))),
                /* 13 */ After(Closing, Time(1), Win()),
                /* 14 */ On(NoRecovery(), Lose()).Unless(FortFallen),
                /* 15 */ On(EarlierChoice(CampaignChoice.SparedWorkers)),
                /* 16 */ On(EarlierChoice(CampaignChoice.LitBeacon)),
                /* 17 */ On(Time(0)).Unless(LitBeacon),
                /* 18 */ After(SparedWorkers, Reach("toll", Hero),
                    Give(0, wood: 60), Say(Gorak, "Wood from Varr and Hesh. Two men of few words.")).Unless(FortFallen),
                /* 19 */ On(Stands("Barracks"), Say("Hob", "Room for boots. Pity about the feet.")).Unless(FortFallen),
                /* 20 */ On(Stands("Blacksmith"), Say(Oda, "That hammer has a better seat than I do.")).Unless(FortFallen),
                /* 21 */ On(Hit("road-post"), Say("Nera", "Same livery. Better masonry.")).Unless(FortFallen),
                /* 22 */ On(Hit("side-watch"), Say("Hob", "One sentry. Someone saved on wages.")).Unless(FortFallen),
                /* 23 */ On(Hit("fort"), Say(Corven, "The book is in order. The shelves are not.")).Unless(FortFallen),
                /* 24 */ After(FriendsArrive, Time(8 * Second),
                    Give(0, wood: 40), Say("Gammer Oll", "Saw your beacon. Brought some dry wood.")).Unless(FortFallen, BeaconUnlit),
            },
        };

        // A surviving worker can rebuild by order and even a single soldier can still attack.
        // Count paid orders and their refunds before deciding that a player with neither is out.
        internal static bool CanRecover(MatchState s)
        {
            const int player = FirstMatchRaces.PlayerTeam;
            int dismissible = 0;
            foreach (var u in s.units)
            {
                if (u.team != player || u.hp <= 0) continue;
                if (CanRecoverWith(u.kind)) return true;
                if (FirstMatchScout.IsScout(u)) dismissible += FirstMatchTroops.Pop(u.kind);
            }
            if (s.ferry?.cargo != null)
                foreach (var u in s.ferry.cargo)
                    if (u.team == player && u.hp > 0 && CanRecoverWith(u.kind)) return true;

            var fort = FirstMatchScout.Hall(s, FirstMatchRaces.ComputerTeam);
            if (fort != null)
            {
                if (s.missiles.list.Exists(shot => shot.team == player && shot.target == fort.id)) return true;
                foreach (var b in s.buildings)
                    if (b.team == player && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Tower &&
                        FirstMatchCombat.InReach(b.kind, b.x, b.y, fort.kind, fort.x, fort.y,
                            FirstMatchProgression.RangeBonus(s, player, b.kind)) && FirstMatchSimulation.CanSee(s, b, fort))
                        return true;
            }

            var hall = FirstMatchScout.Hall(s, player);
            int room = FirstMatchSimulation.PopulationLimit(s, player) - s.used[player] + dismissible;
            if (hall == null || room <= 0) return false;

            int gold = s.bank[0], wood = s.bank[1];
            AddRefunds(s, hall, ref gold, ref wood);
            foreach (var b in s.buildings)
                if (b.team == player && b.hp > 0 && b.order == "Ready") AddRefunds(s, b, ref gold, ref wood);

            if (CanRecruit(s, hall, room, gold, wood)) return true;
            foreach (var b in s.buildings)
                if (b.team == player && b.hp > 0 && b.order == "Ready" && CanRecruit(s, b, room, gold, wood))
                    return true;
            return false;
        }

        static bool CanRecoverWith(string kind) => FirstMatchRaces.IsWorker(kind) || FirstMatchRaces.IsCombat(kind);

        static void AddRefunds(MatchState s, MatchUnit producer, ref int gold, ref int wood)
        {
            for (int i = 0; i < producer.queued; i++)
            {
                string kind = FirstMatchTroops.KindAt(s, producer, i);
                gold += FirstMatchTroops.GoldCost(kind);
                wood += FirstMatchTroops.UnitWood(kind);
            }
        }

        static bool CanRecruit(MatchState s, MatchUnit producer, int room, int gold, int wood)
        {
            foreach (string kind in FirstMatchRaces.Kinds)
                if (CanRecoverWith(kind) && FirstMatchTroops.Trains(s, producer, kind) &&
                    FirstMatchMissions.TrainOpen(s, producer.team, kind) && room >= FirstMatchTroops.Pop(kind) &&
                    gold >= FirstMatchTroops.GoldCost(kind) && wood >= FirstMatchTroops.UnitWood(kind))
                    return true;
            return false;
        }
    }
}
