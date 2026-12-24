using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyWorkersPass(StringBuilder keys)
    {
        foreach (string race in new[] { "human", "orc", "dwarf", "elf", "undead" })
        for (int seat = 0; seat < 2; seat++)
        {
            var s = WorkerPassArena();
            var center = WorkerPassCell(seat, 12, 12);
            var goal = race == "orc" ? WorkerPassCell(seat, 12, 15) : WorkerPassCell(seat, 15, 12);
            WorkerPassRing(s, seat, seat);
            var worker = WorkerPassUnit(s, seat, race, Role.Worker, center);
            var soldier = WorkerPassUnit(s, seat, "human", Role.Blade, center);
            var enemy = WorkerPassUnit(s, 1 - seat, race, Role.Worker, center);
            foreach (var u in new[] { worker, soldier, enemy })
                Equal("", FirstMatchSimulation.Issue(s, u.team, u.id, "Move", goal.x, goal.y, 0), "workers_pass: issue enclosure move");

            bool crossed = false;
            MatchState resumed = null;
            while (s.tick < 65)
            {
                FirstMatchSimulation.Step(s, NoThink);
                if (resumed != null)
                {
                    FirstMatchSimulation.Step(resumed, NoThink);
                    Equal(MatchHash.Compute(s), MatchHash.Compute(resumed), "workers_pass: save while crossing");
                }
                else if (WorkerPassCovered(s, worker))
                {
                    crossed = true;
                    resumed = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s));
                }
            }

            True(crossed && worker.x == goal.x && worker.y == goal.y && worker.order == "Idle", "workers_pass: worker traverses foundation and settles outside");
            True(soldier.x == center.x && soldier.y == center.y, "workers_pass: soldier stays enclosed");
            True(enemy.x == center.x && enemy.y == center.y, "workers_pass: enemy worker stays enclosed");
        }

        for (int seat = 0; seat < 2; seat++)
        {
            var s = WorkerPassArena();
            WorkerPassRing(s, seat, seat);
            var center = WorkerPassCell(seat, 12, 12);
            var goal = WorkerPassCell(seat, 22, 12);
            var group = Enumerable.Range(0, 10).Select(_ => WorkerPassUnit(s, seat, "human", Role.Worker, center)).ToArray();
            Equal("", FirstMatchSimulation.IssueGroup(s, seat, group.Select(u => u.id).ToArray(), "Move", goal.x, goal.y, out _),
                "workers_pass: order ten workers");
            var idleInside = new int[group.Length];
            while (s.tick < 180)
            {
                FirstMatchSimulation.Step(s, NoThink);
                for (int i = 0; i < group.Length; i++)
                {
                    idleInside[i] = group[i].order == "Idle" && WorkerPassCovered(s, group[i]) ? idleInside[i] + 1 : 0;
                    True(idleInside[i] <= FirstMatchSimulation.Pace(group[i]), "workers_pass: no lingering inside");
                }
            }
            True(group.All(u => u.order == "Idle" && !WorkerPassCovered(s, u) && (u.x != center.x || u.y != center.y)) &&
                group.Select(u => new Cell(u.x, u.y)).Distinct().Count() == 10, "workers_pass: ten distinct free arrivals");

            s = WorkerPassArena();
            var worker = WorkerPassUnit(s, seat, "human", Role.Worker, center);
            var bystander = WorkerPassUnit(s, seat, "human", Role.Worker, center);
            var attacker = WorkerPassUnit(s, 1 - seat, "human", Role.Blade, WorkerPassCell(seat, 13, 12));
            FirstMatchTerrain.RecomputeFog(s);
            s.bank[seat * 3 + 1] = 1000;
            string farm = FirstMatchRaces.Kind("human", Role.Farm);
            Equal("", FirstMatchSimulation.TryBuild(s, seat, worker.id, farm, center.x, center.y, out _), "workers_pass: place foundation on workers");
            Equal("", FirstMatchSimulation.Issue(s, attacker.team, attacker.id, "Attack", 0, 0, bystander.id), "workers_pass: target worker inside foundation");
            int hp = bystander.hp;
            FirstMatchSimulation.Step(s, NoThink);
            True(bystander.hp < hp && WorkerPassCovered(s, bystander), "workers_pass: melee hits worker inside foundation");
            attacker.hp = 0;
            while (s.tick < 2 * FirstMatchSimulation.Pace(bystander)) FirstMatchSimulation.Step(s, NoThink);
            True(!WorkerPassCovered(s, bystander) && bystander.order == "Idle", "workers_pass: idle worker walks off new foundation without gathering");
            True(!WorkerPassCovered(s, worker) && s.buildings.Single().work > 0, "workers_pass: builder works outside the foundation");
            var blocked = WorkerPassCell(seat, 12, 12);
            Equal("", FirstMatchSimulation.Issue(s, seat, bystander.id, "Move", blocked.x, blocked.y, 0), "workers_pass: move onto footprint resolves");
            while (s.tick < 90) FirstMatchSimulation.Step(s, NoThink);
            True(!WorkerPassCovered(s, bystander) && bystander.order == "Idle", "workers_pass: move settles on free land");
        }
        keys.Append(" workers_pass=1");
    }

    static MatchState WorkerPassArena()
    {
        var settings = FirstMatchSettings.Defaults();
        settings.map = FirstMatchSettings.FirstLand;
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = "human", opponentRace = "human", computerSeat1 = false }, settings);
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u));
        return s;
    }

    static Cell WorkerPassCell(int seat, int x, int y) => seat == 0 ? new Cell(x, y) :
        new Cell(FirstMatchPath.Width - 1 - x, y);

    static MatchUnit WorkerPassUnit(MatchState s, int seat, string race, Role role, Cell c)
    {
        string kind = FirstMatchRaces.Kind(race, role);
        return FirstMatchSimulation.Add(s, s.nextId++, seat, kind, c.x, c.y, FirstMatchRaces.MaxHp(kind));
    }

    static bool WorkerPassCovered(MatchState s, MatchUnit u) =>
        s.buildings.Any(b => b.hp > 0 && b.x == u.x && b.y == u.y);

    static void WorkerPassRing(MatchState s, int seat, int owner)
    {
        for (int dy = -1; dy <= 1; dy++)
        for (int dx = -1; dx <= 1; dx++)
        {
            if (dx == 0 && dy == 0) continue;
            var c = WorkerPassCell(seat, 12 + dx, 12 + dy);
            s.buildings.Add(new MatchUnit
            {
                id = s.nextId++, team = owner, kind = dy == 0 ? "Farm" : "Wall", x = c.x, y = c.y,
                hp = 5000, order = dx == 1 ? "Building" : "Ready"
            });
        }
    }
}
