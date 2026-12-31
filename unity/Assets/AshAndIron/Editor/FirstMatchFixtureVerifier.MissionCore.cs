using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // AI-522: test missions on the practice map (36x22). They are only installed while this fixture runs. Also the examples for authors.
    static List<MissionDef> TestMissions()
    {
        const string Aldren = "Aldren the Warden", Footman = "Footman", Grunt = "Grunt", Peasant = "Peasant", Hall = "Town Hall", OrcHall = "Great Hall";
        var all = new MissionDef // every condition and action once
        {
            id = "test-all", map = FirstMatchMaps.Practice, bank0 = new[] { 100, 50, 20 }, buildings = new[] { "Farm" },
            place = new[] { Put(0, Hall, 7, 11, "keep"), Put(0, Aldren, 12, 9), Put(0, Footman, 9, 13, "guard"), Put(0, Footman, 9, 15, "guard"),
                Put(0, "Wall", 12, 5, "stake"), Put(1, Grunt, 30, 17, "camp"), Put(1, Grunt, 30, 4, "patrol", MissionOrder.Patrol, "north") },
            areas = new[] { Area("bridge", 15, 8, 3, 3), Area("home", 6, 10, 3, 3), Area("north", 22, 3, 3, 3), Area("far", 30, 18, 3, 2) },
            goals = new[] { Goal("Reach the crossing"), Goal("Raise a Barracks"), Goal("Beat the raiders"), Optional("Lose no guard") },
            triggers = new[]
            {
                On(Time(0), Say("Oda", "Take the crossing."), Show(0), Show(3), Reveal("far")),
                On(Reach("bridge", Hero), Done(0), Show(2), Give(50, 20, 10), Open("Archery Range"), Spawn(1, "raid", 24, 14, MissionOrder.Attack, "home", Grunt, Grunt)),
                After(1, Time(5 * Second), Spawn(0, null, 8, 17, MissionOrder.Hold, null, "Barracks")),
                On(Stands("Barracks"), Show(1), Done(1)),
                On(Lost("guard"), Fail(3)),
                On(Lost("stake"), Say("Oda", "The wall is down.")), // a building that is lost
                On(Lost("keep"), Lose()),                           // lose before win
                On(Dead("camp"), Say("Nera", "The camp is quiet.")),
                After(1, Dead("raid"), Done(2), Win()),
            }
        };
        var party = new MissionDef // hero party without a base; a fallen hero loses it by itself
        {
            id = "test-party", map = FirstMatchMaps.Practice, heroLevel = new[] { 2, 1 }, heroLimit = new[] { 2, 0 }, skills = new[] { "rallying-horn" },
            place = new[] { Put(0, Aldren, 6, 11), Put(0, Footman, 6, 9), Put(0, Footman, 6, 13), Put(1, Grunt, 24, 11, "last") },
            goals = new[] { Goal("Clear the fire") },
            triggers = new[] { On(Time(0), Show(0)), On(Dead("last"), Win()) }
        };
        var hold = new MissionDef // hold for a time
        {
            id = "test-hold", map = FirstMatchMaps.Practice,
            place = new[] { Put(0, Hall, 7, 11, "keep") },
            areas = new[] { Area("keep", 6, 10, 3, 3) },
            goals = new[] { Goal("Hold the crossing", clock: 3) },
            triggers = new[]
            {
                On(Time(0), Show(0), Spawn(1, "wave", 20, 8, MissionOrder.Attack, "keep", Grunt, Grunt, Grunt, Grunt, Grunt, Grunt)),
                On(Time(10 * Second), Spawn(1, "wave", 20, 14, MissionOrder.Attack, "keep", Grunt, Grunt, Grunt, Grunt, Grunt, Grunt)),
                On(Lost("keep"), Lose()),
                On(Time(600 * Second), Win()),
            }
        };
        var escort = new MissionDef // escort: the cart is one Peasant the player moves
        {
            id = "test-escort", map = FirstMatchMaps.Practice,
            place = new[] { Put(0, Peasant, 6, 11, "cart"), Put(0, Footman, 6, 9) },
            areas = new[] { Area("exit", 24, 9, 4, 5) },
            goals = new[] { Goal("Bring the cart out") },
            triggers = new[] { On(Time(0), Show(0)), On(Lost("cart"), Lose()), On(Reach("exit", "cart"), Win()) }
        };
        var destroy = new MissionDef // destroy a base
        {
            id = "test-destroy", map = FirstMatchMaps.Practice,
            place = new[]
            {
                Put(0, Hall, 7, 11, "keep"), Put(1, OrcHall, 28, 11, "target"),
                Put(0, Footman, 20, 8, null, MissionOrder.Attack, "enemy"), Put(0, Footman, 20, 9, null, MissionOrder.Attack, "enemy"),
                Put(0, Footman, 20, 10, null, MissionOrder.Attack, "enemy"), Put(0, Footman, 20, 11, null, MissionOrder.Attack, "enemy"),
                Put(0, Footman, 20, 12, null, MissionOrder.Attack, "enemy"), Put(0, Footman, 20, 13, null, MissionOrder.Attack, "enemy"),
                Put(0, Footman, 21, 9, null, MissionOrder.Attack, "enemy"), Put(0, Footman, 21, 13, null, MissionOrder.Attack, "enemy"),
            },
            areas = new[] { Area("enemy", 27, 10, 3, 3) },
            goals = new[] { Goal("Destroy the Great Hall") },
            triggers = new[] { On(Time(0), Show(0)), On(Lost("keep"), Lose()), On(Dead("target"), Win()) }
        };
        return new List<MissionDef> { all, party, hold, escort, destroy };
    }

    static MatchState MissionSteps(MatchState s, int ticks, Action<MatchState> each = null)
    {
        for (int i = 0; i < ticks && s.outcome.Length == 0; i++) { each?.Invoke(s); FirstMatchSimulation.Step(s); }
        return s;
    }

    static List<MatchUnit> MissionTaggedUnits(MatchState s, string tag)
    {
        var list = new List<MatchUnit>();
        foreach (var e in s.mission.tagged)
        {
            if (e.tag != tag) continue;
            var u = FirstMatchSimulation.Find(s, e.id) ?? s.buildings.Find(b => b.id == e.id);
            if (u != null) list.Add(u);
        }
        return list;
    }

    static MatchUnit MissionHero(MatchState s) => s.units.Find(u => u.team == 0 && FirstMatchRaces.IsHero(u.kind));
    static void MissionKill(MatchState s, string tag) { foreach (var u in MissionTaggedUnits(s, tag)) u.hp = 0; }

    static void VerifyMissionCore(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var list = TestMissions();
        var before = FirstMatchMissions.Extra;
        FirstMatchMissions.Extra = id => list.Find(d => d.id == id);
        try { MissionCoreScript(list); }
        finally { FirstMatchMissions.Extra = before; }
        VerifyMissionRecovery();
        keys.Append(" mission_core=1 mission_recovery=1");
    }

    static void VerifyMissionRecovery()
    {
        foreach (var mission in FirstMatchMissions.All)
        {
            if (!mission.heroMayReturn) continue;
            var s = FirstMatchSimulation.NewMission(mission.id);
            foreach (var u in s.units)
                if (u.team == 0 && FirstMatchRaces.Of(u.kind).IsUnit) u.hp = 0;
            s.bank[0] = 0;
            FirstMatchSimulation.Step(s);
            if (mission == Mission04.Def)
            {
                Equal("", s.outcome, "a standing Hall can still win the timed hold");
                continue;
            }
            Equal("Defeat", s.outcome, mission.id + " no way to recover");
            True(FirstMatchMissions.DefeatExplanation(s).Length > 0, mission.id + " explains defeat");
        }

        var queued = FirstMatchSimulation.NewMission(Mission03.Def.id);
        var hall = FirstMatchScout.Hall(queued, 0);
        Equal("", FirstMatchTroops.Train(queued, 0, hall.id, FirstMatchRaces.Peasant, out _), "pay for last Peasant");
        foreach (var u in queued.units)
            if (u.team == 0 && FirstMatchRaces.Of(u.kind).IsUnit) u.hp = 0;
        queued.bank[0] = 0;
        MissionSteps(queued, FirstMatchTroops.PeasantTicks + 1);
        Equal("", queued.outcome, "paid worker keeps recovery open");
        True(queued.units.Exists(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsWorker(u.kind)), "paid worker spawns");

        var chest = FirstMatchSimulation.NewMission(Mission05.Def.id);
        var enemyHall = FirstMatchScout.Hall(chest, 1);
        enemyHall.hp = 0;
        FirstMatchSimulation.Step(chest);
        Equal("Open the chest", FirstMatchMissions.CurrentGoal(chest), "chest unlocked before losing Aldren");
        MissionHero(chest).hp = 0;
        foreach (var u in chest.units)
            if (u.team == 0 && FirstMatchRaces.IsWorker(u.kind)) u.hp = 0;
        chest.bank[0] = FirstMatchTroops.PeasantGold - 1;
        FirstMatchSimulation.Step(chest);
        Equal(FirstMatchMissions.NoRequiredHero, chest.outcomeReason, "surviving soldiers cannot read the chest");
        True(chest.units.Exists(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsCombat(u.kind)), "surviving soldiers remain");

        var closing = FirstMatchSimulation.NewMission(Mission05.Def.id);
        FirstMatchScout.Hall(closing, 1).hp = 0;
        var hero = MissionHero(closing);
        var area = Mission05.Def.Area("chest");
        hero.x = area.CentreX;
        hero.y = area.CentreY;
        FirstMatchSimulation.Step(closing);
        Equal((int)MissionGoalState.Done, closing.mission.goals[1], "Aldren opened the chest");
        foreach (var u in closing.units)
            if (u.team == 0 && FirstMatchRaces.Of(u.kind).IsUnit) u.hp = 0;
        closing.bank[0] = 0;
        MissionSteps(closing, 38 * Second);
        Equal("Victory", closing.outcome, "the chest starts the scripted ending");
    }

    static void MissionCoreScript(List<MissionDef> list)
    {
        foreach (var d in list) Equal("", FirstMatchMissions.Check(d), "mission data " + d.id);
        True(FirstMatchSimulation.NewMission("no-such-mission") == null, "an unknown mission does not start");
        var plain = FirstMatchSimulation.NewMatch();
        True(!FirstMatchMissions.Is(plain) && !MatchSaveStore.Text(plain).Contains("\"mission\""), "a normal match has no mission block");

        var s = FirstMatchSimulation.NewMission("test-all");
        True(s != null && MatchSaveStore.IsValid(s), "the mission starts as a valid match");
        Equal(1, FirstMatchMissions.LineCount(s), "the opening line is ready at tick 0");
        Equal("Oda", FirstMatchMissions.Line(s, 0).Speaker, "speaker");
        Equal("Reach the crossing", FirstMatchMissions.CurrentGoal(s), "goal text");
        Equal(2, FirstMatchMissions.Goals(s).Count, "only shown goals are listed");
        True(FirstMatchTerrain.Fog(s, 31, 19) == 1, "the revealed area is explored");
        True(s.buildings.Exists(b => b.kind == "Wall" && b.order == "Ready" && b.x == 12 && b.y == 5), "a wall stands at the start");
        True(FirstMatchMissions.Allows(s, m => m.buildings, "Farm") && !FirstMatchMissions.Allows(s, m => m.buildings, "Archery Range") && FirstMatchMissions.Allows(s, m => m.units, "Archer"), "allowed lists");
        True(MissionTaggedUnits(s, "patrol")[0].order == "Advance", "the patrol walks");
        var seen = new HashSet<int>();
        MissionSteps(s, 600, x => seen.Add(MissionTaggedUnits(x, "patrol")[0].targetX));
        True(seen.Count == 2, "the patrol turns back at its end");
        True(s.outcome.Length == 0 && s.mission.fired[1] < 0, "nothing happens before the hero moves");

        var hero = MissionHero(s);
        Equal("", FirstMatchSimulation.Issue(s, 0, hero.id, "Move", 16, 9, 0), "the hero walks to the crossing");
        for (int i = 0; i < 400 && s.mission.fired[1] < 0; i++) FirstMatchSimulation.Step(s);
        True(s.mission.fired[1] > 0, "reach fires");
        True(s.bank[0] == 150 && s.bank[1] == 70 && s.bank[2] == 30, "resources given");
        True(FirstMatchMissions.Allows(s, m => m.buildings, "Archery Range"), "opened");
        Equal(2, MissionTaggedUnits(s, "raid").Count, "raiders spawned");
        Equal(MissionGoalState.Done, FirstMatchMissions.Goals(s)[0].State, "goal done");
        MissionSteps(s, 5 * Second, x => { foreach (var u in MissionTaggedUnits(x, "raid")) u.hp = 999; });
        True(s.buildings.Exists(b => b.kind == "Barracks" && b.order == "Ready") && s.mission.fired[3] > 0, "a timed spawn after a trigger; the building stands");
        MissionTaggedUnits(s, "guard")[0].hp = 0; MissionKill(s, "stake"); MissionKill(s, "camp");
        MissionSteps(s, 1, x => { });
        Equal(MissionGoalState.Failed, FirstMatchMissions.Goals(s).Find(g => g.Optional).State, "one lost guard fails the optional goal");
        True(s.mission.fired[5] > 0 && s.mission.fired[7] > 0, "a lost wall and a dead group");
        Equal(3, FirstMatchMissions.LineCount(s), "the dialogue queue grows");
        MissionKill(s, "raid"); MissionSteps(s, 2);
        Equal("Victory", FirstMatchMissions.Result(s), "win");
        Equal("mission", s.outcomeReason, "outcome reason");
        Equal(MissionGoalState.Done, FirstMatchMissions.Goals(s).Find(g => g.Text == "Beat the raiders").State, "main goal at the win");
        var lose = FirstMatchSimulation.NewMission("test-all"); MissionKill(lose, "keep"); MissionSteps(lose, 2);
        Equal("Defeat", FirstMatchMissions.Result(lose), "lose action");
        Equal(MissionGoalState.Failed, FirstMatchMissions.Goals(lose)[0].State, "an active main goal fails with the mission");

        // Hero party, no base: level floor and limit, a fallen hero.
        var party = FirstMatchSimulation.NewMission("test-party", new[] { 300, 0 });
        var aldren = MissionHero(party);
        True(!FirstMatchSimulation.HeadquartersAlive(party, 0) && FirstMatchHeroes.LevelOf(party, 0, aldren.kind) == 2 && aldren.hp == FirstMatchRaces.SpawnHp(aldren.kind) + FirstMatchHeroes.HpPerLevel, "start level, carried XP held at the limit");
        var victim = MissionTaggedUnits(party, "last")[0]; victim.x = aldren.x; victim.y = aldren.y;
        FirstMatchHeroes.OnKill(party, 0, victim);
        Equal(FirstMatchHeroes.XpFor(2), FirstMatchHeroes.Xp(party, 0, aldren.kind), "no XP past the limit");
        Equal(FirstMatchHeroes.XpFor(2), FirstMatchHeroes.Xp(FirstMatchSimulation.NewMission("test-party"), 0, aldren.kind), "without carried XP the floor holds");
        party = FirstMatchSimulation.NewMission("test-party");
        MissionSteps(party, 2); MissionKill(party, "last"); MissionSteps(party, 2);
        Equal("Victory", party.outcome, "party wins without a headquarters");
        party = FirstMatchSimulation.NewMission("test-party"); MissionHero(party).hp = 0; MissionSteps(party, 2);
        Equal("Defeat", party.outcome, "a fallen hero loses the mission");
        list.Find(d => d.id == "test-party").heroMayReturn = true;
        party = FirstMatchSimulation.NewMission("test-party"); MissionHero(party).hp = 0; MissionSteps(party, 2);
        Equal("", party.outcome, "a mission may let the hero be bought back");
        list.Find(d => d.id == "test-party").heroMayReturn = false;

        // Hold: the waves really bring the keep down; a kept keep wins on time.
        var hold = FirstMatchSimulation.NewMission("test-hold");
        Equal(600 * Second, FirstMatchMissions.Goals(hold)[0].TicksLeft, "clock");
        MissionSteps(hold, 590 * Second);
        Equal("Defeat", hold.outcome, "attack waves destroy the keep");
        hold = FirstMatchSimulation.NewMission("test-hold");
        MissionSteps(hold, 601 * Second, x => MissionKill(x, "wave"));
        Equal("Victory", hold.outcome, "holding to the clock wins");

        var escort = FirstMatchSimulation.NewMission("test-escort");
        Equal("", FirstMatchSimulation.Issue(escort, 0, MissionTaggedUnits(escort, "cart")[0].id, "Move", 25, 11, 0), "the cart obeys");
        MissionSteps(escort, 60 * Second);
        Equal("Victory", escort.outcome, "the cart arrives");
        escort = FirstMatchSimulation.NewMission("test-escort"); MissionKill(escort, "cart"); MissionSteps(escort, 2);
        Equal("Defeat", escort.outcome, "the cart is lost");

        var destroy = FirstMatchSimulation.NewMission("test-destroy");
        MissionSteps(destroy, 600 * Second);
        Equal("Victory", destroy.outcome, "the attack destroys the hall");
        destroy = FirstMatchSimulation.NewMission("test-destroy"); MissionKill(destroy, "keep"); MissionSteps(destroy, 2);
        Equal("Defeat", destroy.outcome, "own hall lost");

        // Twice the same; save and load in the middle gives the same end; a changed mission is not resumed.
        var a = FirstMatchSimulation.NewMission("test-hold"); var b = FirstMatchSimulation.NewMission("test-hold");
        MissionSteps(a, 8 * Second); MissionSteps(b, 8 * Second);
        Equal(MatchHash.Compute(a), MatchHash.Compute(b), "the same mission twice");
        var text = MatchSaveStore.Text(a);
        var loaded = MatchSaveStore.Parse(text);
        True(MatchSaveStore.IsValid(loaded), "a mission save is valid");
        Equal(MatchHash.Compute(a), MatchHash.Compute(loaded), "the loaded state is the saved one");
        MissionSteps(a, 600 * Second); MissionSteps(loaded, 600 * Second);
        True(a.outcome.Length > 0, "the run ends");
        Equal(MatchHash.Compute(a), MatchHash.Compute(loaded), "save and load gives the same end");
        var changed = list.Find(d => d.id == "test-hold"); changed.revision++;
        True(!MatchSaveStore.IsValid(MatchSaveStore.Parse(text)), "a changed mission is not resumed");
        changed.revision--;
    }
}
