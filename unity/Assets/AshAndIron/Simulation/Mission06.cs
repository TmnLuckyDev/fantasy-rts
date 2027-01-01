using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    public static class Mission06
    {
        public const string Id = "c1-06";
        const string Aldren = "aldren", Villagers = "villagers", Tam = "tam", Exit = "exit";
        // det-ok: Fixed condition shared by the goal count and all four endings.
        static readonly MissionCondition TunnelParty = AllReach(Exit, Aldren, Villagers, Tam);
        const int HobFreed = 19;
        public const int OrcCagesGoal = 2;
        const int NormalWatch = 1, HardWatch = 2, TamLost = 3, HardLoss = 7, NormalLoss = 8, EasyLoss = 9,
            CellsClear = 17, AldrenFreed = 18, StrongroomClear = 20, RockClear = 22, VillagersFreed = 23,
            CagesClear = 27, CagesOpened = 29, AldrenOut = 30, Escaped = 31, CaptainClear = 32,
            ReadyAtTunnel = 33, ReadyWithCages = 34;

        static MissionPlace Guard(string kind, int x, int y, string post, string from = null, int health = 0) =>
            Put(1, kind, x, y, post).From(from).Named(null, health);

        static MissionAction Chase(string tag, int x, int y, string toward, params string[] kinds) =>
            Spawn(1, tag, x, y, MissionOrder.Attack, toward, kinds);

        static MissionAction Farewell(string witness) => ClosingTalk(
            Tell("Gorak", "We are not friends, Warden.", Exit),
            Tell("Aldren", "No. But we want the same man.", Aldren),
            Tell(witness, "The ore goes to sea tonight. Folk with it.", Exit));

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = Id, revision = 2, map = "c1-delve", race1 = MatchSetup.Human,
            heroLevel = new[] { 1, 3 }, heroLimit = new[] { 0, 4 },
            targetTicks = 9 * 60 * Second, easyHealth = 45,
            skills = new[] { "caltrop-line", "quickdraw", "marked-quarry" },
            defaultKit = new[] { "caltrop-line", "quickdraw", "marked-quarry" },
            buildings = new string[0], units = new string[0], research = new string[0],
            place = new[]
            {
                Put(0, NeraThePathfinder, 50, 42).Named(null, 35),
                Put(0, Scout, 47, 42), Put(0, Archer, 51, 41), Put(0, Archer, 51, 43),
                Put(0, Archer, 52, 42), Put(0, Crossbowman, 53, 41), Put(0, Crossbowman, 53, 43),

                Guard(Footman, 39, 40, "road", health: 80), Guard(Archer, 37, 40, "normal-watch", MatchSetup.Normal),
                Guard(Footman, 29, 39, "mouth"), Guard(Archer, 29, 41, "hard-watch", MatchSetup.Hard),
                Guard(Footman, 19, 34, "haul", health: 90), Guard(Archer, 18, 35, "haul"),
                Guard(Pikeman, 18, 33, "haul", MatchSetup.Hard),
                Guard(Footman, 10, 25, "prison", health: 100), Guard(Archer, 11, 24, "prison", MatchSetup.Normal),
                Guard(Footman, 37, 27, "strongroom", health: 80), Guard(Archer, 40, 28, "strongroom"),
                Guard(Footman, 24, 14, "rock", health: 100), Guard(Pikeman, 27, 15, "rock", MatchSetup.Normal),
                Guard(Archer, 29, 14, "rock", MatchSetup.Hard),
                Guard(Footman, 18, 5, "exit-watch", health: 110), Guard(Archer, 17, 4, "exit-watch", MatchSetup.Normal),
                Guard(Pikeman, 16, 5, "exit-watch", MatchSetup.Hard),
                Guard(Footman, 12, 4, "exit-watch", health: 90), Guard(Archer, 15, 4, "exit-watch"),
                Guard(Crossbowman, 13, 5, "exit-watch", MatchSetup.Hard, health: 100),
                Guard(Footman, 47, 16, "cages", health: 90), Guard(Archer, 50, 16, "cages"),
                Guard(Pikeman, 48, 17, "cages", MatchSetup.Hard),
            },
            areas = new[]
            {
                Area("normal-post", 35, 38, 5, 5), Area("hard-post", 27, 38, 6, 6),
                Area("aldren-door", 7, 25, 3, 3).Shows("cage"),
                Area("hob-door", 7, 21, 3, 3).Shows("cage"),
                Area("cells", 3, 20, 12, 10),
                Area("strongroom", 38, 24, 6, 7).Shows("chest"),
                Area("rock", 22, 10, 13, 8),
                Area("fork", 35, 6, 6, 7),
                Area("cages", 48, 17, 6, 5),
                Area("orc-door", 50, 18, 2, 1).Shows("cage"),
                Area("drain", 19, 2, 7, 5),
                // Include the outer formation slots while keeping the tunnel centre at (4, 5).
                Area(Exit, 0, 3, 9, 5),
            },
            goals = new[]
            {
                Goal("Free Aldren"), Goal("Lead Aldren and the villagers to the tunnel").CountMissing(TunnelParty),
                Optional("Open the orc cages"), Optional("Search the strongroom"),
            },
            triggers = new[]
            {
                On(Time(0), Show(0), Talk(
                    Tell("Nera", "Corven's cart came to this mine.", Hero),
                    Tell("Nera", "Aldren's down there. So is Tam."))),
                // The initial posts mark difficulty before either guard can move.
                On(Reach("normal-post", "normal-watch", team: 1)),
                On(Reach("hard-post", "hard-watch", team: 1)),
                On(Lost(Tam)),
                After(HardWatch, Lost(Villagers, 2), Lose()),
                After(NormalWatch, Lost(Villagers, 3), Lose()),
                On(Lost(Villagers, 5), Lose()),
                After(HardWatch, Lost(Villagers)),
                After(NormalWatch, Lost(Villagers, 2)),
                On(Lost(Villagers, 4)),
                After(HardLoss, Lost(Tam), Lose()),
                After(NormalLoss, Lost(Tam), Lose()),
                After(EasyLoss, Lost(Tam), Lose()),
                On(Lost(Aldren), ClosingTalk(Tell("Nera", "Aldren. We came all this way.")), Lose()),
                On(Dead("mouth"), Say("Nera", "Corven kept this off the maps for a reason.")),
                On(Dead("road"), Say("Nera", "A mine with a toll. Of course.")),
                On(Dead("haul"), Say("Nera", "Even the rats have a shift down here.")),
                On(Dead("prison")),
                After(CellsClear, Reach("aldren-door", Hero), SetProp("aldren-door", MissionPropState.Open),
                    Spawn(0, Aldren, 5, 26, MissionOrder.Hold, null, Peasant).Named("Aldren", health: 220, portrait: AldrenTheWarden),
                    Done(0), Show(1), Reveal("rock"), Heal("cells"), LevelUp(3),
                    Talk(Tell("Aldren", "You broke the law to get me out.", Aldren),
                         Tell("Nera", "Your law. I never liked it.", Hero))),
                After(CellsClear, Reach("hob-door", Hero), SetProp("hob-door", MissionPropState.Open),
                    Spawn(0, "hob", 5, 21, MissionOrder.Hold, null, Footman).Named("Hob"),
                    Say("Hob", "Room was cheap. Service was dreadful.")),
                On(Dead("strongroom")),
                After(StrongroomClear, Reach("strongroom", Hero), Show(3), Done(3),
                    SetProp("strongroom", MissionPropState.Open), Heal("strongroom"),
                    Spawn(0, "arms", 41, 28, MissionOrder.Hold, null, Footman, Footman),
                    Say("Nera", "Two swords. Two men. Even the books agree.")),
                On(Dead("rock")),
                After(RockClear, Reach("rock", Hero), Reveal(Exit), Heal("rock"), LevelUp(4),
                    Spawn(0, Tam, 29, 16, MissionOrder.Hold, null, Peasant).Named("Tam"),
                    Spawn(0, Villagers, 27, 12, MissionOrder.Hold, null, Peasant, Peasant, Peasant, Peasant, Peasant, Peasant, Peasant),
                    Say("Tam", "Nera? I knew you'd hear the bell.")),
                After(VillagersFreed, Time(5 * Second),
                    Chase("gaolers", 12, 23, "rock", Footman, Footman),
                    Chase("gaolers", 12, 24, "rock", Pikeman).From(MatchSetup.Hard)),
                After(VillagersFreed, Time(13 * Second),
                    Chase("shift", 17, 17, "fork", Footman),
                    Chase("shift", 18, 16, "fork", Archer).From(MatchSetup.Normal)),
                After(VillagersFreed, Time(20 * Second),
                    Chase("drain-watch", 23, 4, Exit, Footman, Archer).From(MatchSetup.Hard)),
                On(Dead("cages")),
                On(Reach("cages", Hero), Show(2), Say("Gorak", "Open it, and I will remember.")),
                After(CagesClear, Reach("orc-door", Hero), Done(OrcCagesGoal), SetProp("orc-door", MissionPropState.Open),
                    Chase("captain", 46, 11, "fork", Footman).Named("Captain Venn", 210),
                    Chase("captain", 47, 12, "fork", Archer),
                    Chase("captain", 46, 12, "fork", Pikeman).From(MatchSetup.Normal)),
                // Keep the arrival milestones and dialogue indices for revision 2 saves.
                After(AldrenFreed, Reach(Exit, Aldren)),
                After(AldrenOut, Reach(Exit, Villagers)),
                After(Escaped, Dead("captain")),
                After(Escaped, Dead("exit-watch")),
                After(CaptainClear, Dead("exit-watch")),
                After(ReadyAtTunnel, Reach(Exit, Hero), Done(1),
                    ClosingTalk(Tell("Aldren", "The mine's behind us. The work isn't.", Aldren),
                        Tell("Tam", "The ore goes to sea tonight. Folk with it.", Exit)), Win())
                    .Unless(CagesOpened, TamLost).While(TunnelParty),
                After(ReadyAtTunnel, Reach(Exit, Hero), Done(1),
                    ClosingTalk(Tell("Aldren", "The mine's behind us. The work isn't.", Aldren),
                        Tell("Nera", "The ore goes to sea tonight. Folk with it.", Exit)), Win())
                    .Unless(CagesOpened).While(TunnelParty),
                After(ReadyWithCages, Reach(Exit, Hero), Done(1),
                    Farewell("Tam"), Win()).Unless(TamLost).While(TunnelParty),
                After(ReadyWithCages, Reach(Exit, Hero), Done(1),
                    Farewell("Nera"), Win()).While(TunnelParty),
                After(HobFreed, Reach("drain", "hob"), Say("Hob", "First a cell. Now a drain. Fine posting.")),
            }
        };
    }
}
