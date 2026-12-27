using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using PracticeStep = AshAndIron.Game.FirstMatchGoal.PracticeStep;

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

    static void PracticeGoalsFollowAppliedState(StringBuilder keys)
    {
        var s = FirstMatchSetup.StartPractice();
        var goal = new FirstMatchGoal.Practice(s);
        var worker = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        var builder = s.units.Find(u => u.id != worker.id && u.team == 0 && FirstMatchSimulation.IsWorker(u));
        var hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
        var camp = FirstMatchGoal.EnemyHall(s);
        int campX = camp.x, campY = camp.y;

        void Tick(bool placing = false)
        {
            FirstMatchSimulation.Step(s);
            goal.AfterTick(placing);
        }

        True(!FirstMatchGoal.Practice.Applies(FirstMatchSimulation.NewMatch(new MatchSetup())), "normal match has no lesson");
        Equal(PracticeStep.Gather, goal.Step, "first instruction");
        True(goal.VisibleCamp == null, "unscouted camp cannot be marked");
        True(FirstMatchSimulation.Issue(s, 0, camp.id, "Gather", 0, 0, 0) != "", "enemy gather tap is rejected");
        Tick();
        True(!goal.GatheringGold && goal.Step == PracticeStep.Gather, "rejected gather leaves the worker mark");
        Equal("", FirstMatchSimulation.Issue(s, 0, worker.id, "Gather", 0, 0, 0), "worker gather applied");
        Tick();
        True(goal.GatheringGold && goal.Step == PracticeStep.Gather, "accepted gather hides the mark while delivery is pending");
        for (int i = 0; i < 500 && goal.Step == PracticeStep.Gather; i++) Tick();
        Equal(PracticeStep.Build, goal.Step, "gold delivery advances the lesson");

        True(FirstMatchSimulation.TryBuild(s, 0, builder.id, FirstMatchRaces.Barracks, -1, -1, out _) != "", "illegal foundation is rejected");
        Tick(true);
        True(!goal.HasBarracks && goal.Step == PracticeStep.Build, "rejected placement leaves the ground mark");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, builder.id, FirstMatchRaces.Barracks, 11, 14, out _), "legal foundation applied");
        Tick(true);
        True(goal.HasBarracks && goal.Step == PracticeStep.Build, "accepted foundation marks STOP BUILDING");
        var barracks = s.buildings.Find(b => b.kind == FirstMatchRaces.Barracks);
        for (int i = 0; i < 500 && barracks.order != "Ready"; i++) Tick(true);
        Equal("Ready", barracks.order, "Barracks finishes");
        Equal(PracticeStep.Build, goal.Step, "finished Barracks waits while placement is active");
        Tick();
        Equal(PracticeStep.Recruit, goal.Step, "leaving placement unlocks recruitment");

        True(FirstMatchTroops.Train(s, 0, worker.id, FirstMatchRaces.Footman, out _) != "", "bad producer cannot train");
        Tick();
        Equal(0, goal.FootmenCommitted, "rejected training never hides the row mark");
        for (int i = 0; i < 5; i++)
            Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "Footman queued");
        Tick();
        Equal(5, goal.FootmenCommitted, "five queued Footmen hide the mark");
        Equal(PracticeStep.Recruit, goal.Step, "queue does not complete recruitment");
        Equal("", FirstMatchTroops.CancelNewest(s, 0, barracks.id, out _), "cancel last Footman");
        Tick();
        Equal(4, goal.FootmenCommitted, "canceling restores the row mark");
        Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "replace the canceled Footman");
        for (int i = 0; i < 600 && goal.Step == PracticeStep.Recruit; i++) Tick();
        Equal(PracticeStep.WarCry, goal.Step, "five fielded Footmen advance the lesson");

        True(FirstMatchHeroes.TryCast(s, 0, worker.id, worker.x, worker.y, out _) != "", "non-hero tap cannot cast");
        Tick();
        Equal(PracticeStep.WarCry, goal.Step, "rejected cast leaves the War Cry lesson");
        Equal("", FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _), "War Cry applied");
        Tick();
        Equal(PracticeStep.Camp, goal.Step, "applied War Cry advances the lesson");
        True(goal.VisibleCamp == null, "camp lesson still hides an unscouted camp");
        Equal("", FirstMatchSimulation.Issue(s, 0, hero.id, "Move", campX - 4, campY, 0), "scout the approach");
        for (int i = 0; i < 400 && goal.VisibleCamp == null; i++) Tick();
        Equal(camp.id, goal.VisibleCamp?.id ?? -1, "current sight allows a camp mark");
        Equal("", FirstMatchSimulation.Issue(s, 0, hero.id, "Move", 10, 9, 0), "return from the approach");
        for (int i = 0; i < 400 && goal.VisibleCamp != null; i++) Tick();
        True(FirstMatchTerrain.Fog(s, campX, campY) == 1 && goal.VisibleCamp == null, "explored fog removes the camp mark");
        while (FirstMatchHeroes.WarCryActive(s, 0)) Tick();
        Equal(PracticeStep.Camp, goal.Step, "War Cry stays credited after expiry");

        var troops = s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.Footman);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, troops.ConvertAll(u => u.id).ToArray(),
            "Move", campX - 4, campY, out _), "army can reach the camp");
        for (int i = 0; i < 400 && goal.VisibleCamp == null; i++) Tick();
        foreach (var troop in troops)
            Equal("", FirstMatchSimulation.Issue(s, 0, troop.id, "Attack", 0, 0, camp.id), "attack the scouted camp");
        for (int i = 0; i < 1000 && !goal.Complete; i++) Tick();
        True(goal.Complete && s.outcome == "", "camp destruction completes the lesson without ending the match");

        s = FirstMatchSetup.StartPractice();
        goal = new FirstMatchGoal.Practice(s);
        worker = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        builder = s.units.Find(u => u.id != worker.id && u.team == 0 && FirstMatchSimulation.IsWorker(u));
        hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
        Equal("", FirstMatchSimulation.TryBuild(s, 0, builder.id, FirstMatchRaces.Barracks, 11, 14, out _), "build before gathering");
        Equal("", FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _), "cast before gathering");
        FirstMatchGoal.EnemyHall(s).hp = 0; // exercise an early camp death without repeating the attack route
        Tick();
        barracks = s.buildings.Find(b => b.kind == FirstMatchRaces.Barracks);
        for (int i = 0; i < 500 && barracks.order != "Ready"; i++) Tick();
        for (int i = 0; i < 5; i++)
            Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "train before gathering");
        for (int i = 0; i < 600 && barracks.queued > 0; i++) Tick();
        Equal(PracticeStep.Gather, goal.Step, "earliest unfinished milestone wins");
        True(!FirstMatchHeroes.WarCryActive(s, 0) && !FirstMatchSimulation.HeadquartersAlive(s, 1), "early cast expired and camp is gone");
        Equal("", FirstMatchSimulation.Issue(s, 0, worker.id, "Gather", 0, 0, 0), "gather last");
        for (int i = 0; i < 500 && !goal.Complete; i++) Tick();
        True(goal.Complete, "last gold delivery credits all early milestones");
        keys.Append(" PracticeGoalsFollowAppliedState=1");
    }
}
