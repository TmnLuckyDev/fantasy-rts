using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyPracticeScenario(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        True(Array.IndexOf(FirstMatchMaps.Selectable, FirstMatchMaps.Practice) < 0, "practice is outside the lobby maps");
        var settings = FirstMatchSettings.Defaults();
        settings.map = FirstMatchMaps.Practice;
        True(FirstMatchSettings.Validate(settings, out _) != "", "ordinary settings reject the practice map");
        var normal = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }, settings);
        Equal(FirstMatchSettings.FirstLand, normal.settings.map, "a two-seat match cannot opt in via the normal start");
        True(FirstMatchSimulation.HeadquartersAlive(normal, 0), "the normal player has a headquarters");
        normal.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)).hp = 0;
        FirstMatchSimulation.Step(normal);
        True(normal.outcome.Length > 0 && normal.outcomeReason == "headquarters", "normal HQ loss is terminal");

        var s = FirstMatchSetup.StartPractice();
        True(s != null && FirstMatchTerrain.Of(s) != null, "practice map loads " + FirstMatchMaps.LastError);
        var workers = s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        Equal(3, workers.Count, "practice starts with three workers");
        var hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
        True(hero != null && FirstMatchRaces.RaceOf(s, 0) == MatchSetup.Human, "practice starts with a Human Vanguard");
        Equal(5, s.units.FindAll(u => u.team == 0).Count, "the hall, workers and hero are the entire player roster");
        var camp = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsHeadquarters(u));
        Equal(int.MaxValue, camp.fightUntil, "the practice camp never shoots (AI-480)");
        True(camp != null && FirstMatchRaces.RaceOf(s, 1) == MatchSetup.Orc, "the opponent is an Orc headquarters");
        int campHp = camp.hp;
        Equal(0, FirstMatchTerrain.Fog(s, camp.x, camp.y), "the camp is unexplored");
        True(FirstMatchSimulation.PopulationLimit(s, 0) - s.used[0] >= 5, "five Footmen fit without a Farm");
        True(s.bank[0] >= 5 * FirstMatchEconomy.FootmanGoldCost, "the starting bank alone pays for five Footmen");

        const int fiveMinutes = 5 * 60 * 20;
        for (int tick = 0; tick < fiveMinutes; tick++) FirstMatchSimulation.Step(s);
        Equal(fiveMinutes, s.tick, "practice advances for five minutes");
        Equal("", s.outcome, "practice stays open through five minutes");
        True(workers.TrueForAll(w => w.order == "Idle" && w.cargo == 0) && s.stats.gathered[0] == 0,
            "workers wait for an order");
        True(FirstMatchTwoSeats.Human1(s) && s.units.FindAll(u => u.team == 1).Count == 1 &&
            !s.buildings.Exists(b => b.team == 1) && camp.hp == campHp && camp.order == "Idle" &&
            s.stats.unitsTrained[1] == 0 && s.stats.unitsLost[0] == 0 && s.stats.buildingsLost[0] == 0,
            "seat 1 stays passive without a wave or player losses");

        FirstMatchSimulation.DepositFor(s, 0, 0, out int mineX, out int mineY);
        int mine = FirstMatchDeposits.Key(mineX, mineY) + 1;
        True(FirstMatchDeposits.Valid(s, 0, mine) && FirstMatchTerrain.Fog(s, mineX, mineY) == 2, "the mine is visible and usable");
        Equal("", FirstMatchSimulation.Issue(s, 0, workers[0].id, "Gather", 0, 0, mine), "a gather order is accepted");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, workers[1].id, FirstMatchRaces.Barracks, 11, 14, out _),
            "a worker can place a Barracks on the clear site");
        var barracks = s.buildings.Find(b => b.team == 0 && b.kind == FirstMatchRaces.Barracks);
        for (int i = 0; i < 500 && (s.stats.gathered[0] == 0 || barracks.order != "Ready"); i++) FirstMatchSimulation.Step(s);
        True(s.stats.gathered[0] > 0 && barracks.order == "Ready", "workers deliver gold and finish the Barracks");

        for (int i = 0; i < 5; i++)
            Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "a Footman can be queued");
        for (int i = 0; i < 600 && barracks.queued > 0; i++) FirstMatchSimulation.Step(s);
        var troops = s.units.FindAll(u => u.team == 0 && u.kind == FirstMatchRaces.Footman);
        Equal(5, troops.Count, "five Footmen arrive");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, troops.ConvertAll(u => u.id).ToArray(),
            "Move", camp.x - 4, camp.y, out _), "troops can move to the camp approach");
        for (int i = 0; i < 400 && troops.Exists(u => u.x < camp.x - 7); i++) FirstMatchSimulation.Step(s);
        True(troops.TrueForAll(u => u.x >= camp.x - 7) && FirstMatchTerrain.Fog(s, camp.x, camp.y) == 2,
            "troops reach the approach and scout the camp");
        foreach (var troop in troops)
            Equal("", FirstMatchSimulation.Issue(s, 0, troop.id, "Attack", 0, 0, camp.id), "attack the scouted camp");
        for (int i = 0; i < 1000 && FirstMatchSimulation.HeadquartersAlive(s, 1); i++) FirstMatchSimulation.Step(s);
        True(!FirstMatchSimulation.HeadquartersAlive(s, 1) && s.outcome == "", "destroying the camp before using War Cry keeps practice open");

        var loss = FirstMatchSetup.StartPractice();
        int thinks = 0;
        loss.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)).hp = 0;
        FirstMatchSimulation.Step(loss, _ => thinks++);
        FirstMatchSimulation.Step(loss);
        True(thinks == 0 && loss.tick == 2 && loss.outcome == "" && !FirstMatchSimulation.HeadquartersAlive(loss, 0),
            "there is no thinking, and an early player HQ loss does not end practice");
        keys.Append(" PracticeScenarioHasNoWavesOrLoss=1");
    }
}
