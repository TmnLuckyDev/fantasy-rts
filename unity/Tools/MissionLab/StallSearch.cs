#if MISSION_FIXTURE
using System;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static partial class Program
{
    static void RunStallSearch(int seeds)
    {
        foreach (var mission in FirstMatchMissions.All)
        foreach (var difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        for (int seed = 1; seed <= seeds; seed++)
        {
            var random = new Random(seed);
            var s = FirstMatchSimulation.NewMission(mission.id, difficulty: difficulty);
            string scenario = new[] { "attrition", "queued", "hero", "ordinary", "exhausted" }[(seed - 1) % 5];
            int shock = random.Next(35, 90);
            int next = 1;
            for (int turn = 0; turn < 1100 && s.outcome == ""; turn++)
            {
                if (turn == shock && scenario != "ordinary")
                {
                    foreach (var u in s.units.Where(u => u.team == 0 && FirstMatchRaces.Of(u.kind).IsUnit))
                        if ((scenario != "hero" && scenario != "exhausted") || FirstMatchRaces.IsHero(u.kind) ||
                            (scenario == "hero" && mission.id == "c1-05" && FirstMatchRaces.IsWorker(u.kind)))
                            u.hp = 0;
                    if (scenario == "queued" && FirstMatchScout.Hall(s, 0) is MatchUnit hall)
                    {
                        FirstMatchTroops.Train(s, 0, hall.id, FirstMatchRaces.Peasant, out _);
                    }
                    if (scenario == "exhausted")
                    {
                        s.settings.stock[0] = 1;
                        for (int y = 0; y < FirstMatchTerrain.Height(s); y++)
                        for (int x = 0; x < FirstMatchTerrain.Width(s); x++)
                            if (FirstMatchDeposits.TileResource(s, x, y) == 0)
                                FirstMatchDeposits.Take(s, 0, x, y, 1);
                    }
                    s.bank[0] = 0;
                }
                if (turn == next)
                {
                    next += random.Next(22, 61);
                    var owned = s.units.Where(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.Of(u.kind).IsUnit).ToArray();
                    var front = owned.FirstOrDefault(u => FirstMatchRaces.IsHero(u.kind)) ?? owned.FirstOrDefault();
                    if (front != null)
                    {
                        var destination = s.units.Concat(s.buildings)
                            .Where(u => u.team == 1 && u.hp > 0 && FirstMatchTerrain.Fog(s, u.x, u.y) == 2)
                            .OrderBy(u => Math.Abs(front.x - u.x) + Math.Abs(front.y - u.y)).FirstOrDefault();
                        int x = destination?.x ?? Math.Clamp(front.x + random.Next(-16, 17), 0, FirstMatchTerrain.Width(s) - 1);
                        int y = destination?.y ?? Math.Clamp(front.y + random.Next(-16, 17), 0, FirstMatchTerrain.Height(s) - 1);
                        foreach (var u in owned)
                        {
                            if (FirstMatchRaces.IsWorker(u.kind))
                            {
                                if (u.order == "Idle") FirstMatchSimulation.Issue(s, 0, u.id, "Gather", random.Next(3), 0, 0);
                                continue;
                            }
                            FirstMatchSimulation.Issue(s, 0, u.id, "Advance", x, y, 0);
                        }
                        var hall = FirstMatchScout.Hall(s, 0);
                        var hero = FirstMatchMissions.Hero(mission);
                        if (hall != null && hero != null && (scenario == "ordinary" || turn > shock))
                            FirstMatchTroops.Train(s, 0, hall.id, hero.Kind, out _);
                    }
                }
                FirstMatchSimulation.Step(s);
            }
            Console.WriteLine($"{mission.id} {difficulty} {seed} {scenario} {(s.outcome == "" ? "Running" : s.outcome)} {s.outcomeReason} {s.tick} {MatchHash.Compute(s):x16}");
        }
    }
}
#endif
