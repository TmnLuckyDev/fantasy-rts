#if MISSION_FIXTURE
using System;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

sealed class EmptyCampPlayer
{
    readonly int player;
    readonly Cell[] route;
    int next, muster, leg;

    public EmptyCampPlayer(int player, int variant)
    {
        this.player = player;
        next = (player == 0 ? 15 : player == 1 ? 8 : 3) * Second + variant * 7;
        muster = (player == 0 ? 150 : player == 1 ? 120 : 105) * Second + variant * 13;
        route = player == 0
            ? new[] { new Cell(30, 14), new Cell(55, 25), new Cell(67, 32), new Cell(90, 48), new Cell(100, 57) }
            : new[] { new Cell(28, 19), new Cell(55, 25), new Cell(67, 32), new Cell(91, 49), new Cell(100, 57) };
    }

    public void Act(MatchState s)
    {
        if (s.tick < next) return;
        next = s.tick + (player == 0 ? 7 : player == 1 ? 4 : 3) * Second;
        var hero = FirstMatchHeroes.LivingHero(s, 0);
        var army = s.units.Where(u => u.team == 0 && u.hp > 0 && IsCombat(u.kind)).ToArray();
        var workers = s.units.Where(u => u.team == 0 && u.hp > 0 && IsWorker(u.kind)).ToArray();
        var hall = FirstMatchScout.Hall(s, 0);
        foreach (var worker in workers.Where(w => w.order == "Idle"))
            FirstMatchSimulation.Issue(s, 0, worker.id, "Gather", worker.id % 5 < 3 ? 0 : worker.id % 5 == 3 ? 1 : 2, 0, 0);
        if (hall != null && hall.queued == 0)
        {
            if (hero == null) FirstMatchTroops.Train(s, 0, hall.id, AldrenTheWarden, out _);
            else if (workers.Length < 7 + player) FirstMatchTroops.Train(s, 0, hall.id, Peasant, out _);
        }
        var builder = workers.LastOrDefault(u => u.order == "Gather" && u.cargo == 0);
        if (builder != null && !workers.Any(u => u.order == "Build"))
        {
            int free = FirstMatchSimulation.PopulationLimit(s, 0) - s.used[0] - s.reserved[0];
            if (free < 5) Build(s, builder, Farm);
            else if (player > 0 && !s.buildings.Any(b => b.team == 0 && b.kind == Blacksmith)) Build(s, builder, Blacksmith);
            else if (player > 0 && FirstMatchProgression.HallLevel(s, 0) >= 2 &&
                !s.buildings.Any(b => b.team == 0 && b.kind == Stables)) Build(s, builder, Stables);
        }
        if (player > 0 && FirstMatchProgression.HallLevel(s, 0) == 1 && s.bank[0] >= 240)
            FirstMatchProgression.UpgradeHall(s, 0, out _);
        if (army.Length < 14 + 5 * player)
            foreach (var b in s.buildings.Where(b => b.team == 0 && b.hp > 0 && b.order == "Ready" && b.queued == 0))
            {
                string kind = b.kind == Barracks ? Footman : b.kind == ArcheryRange ? Archer : b.kind == Stables ? Knight : null;
                if (kind != null) FirstMatchTroops.Train(s, 0, b.id, kind, out _);
            }
        var lead = hero ?? army.FirstOrDefault();
        if (lead == null) return;
        var enemy = s.units.Concat(s.buildings).Where(u => u.team == 1 && u.hp > 0 &&
            FirstMatchTerrain.Fog(s, u.x, u.y) == 2 && Gap(lead, u.x, u.y) <= 10 && !IsWorker(u.kind))
            .OrderBy(u => Of(u.kind).IsStructure).ThenBy(u => Gap(lead, u.x, u.y)).FirstOrDefault();
        if (enemy != null)
        {
            if (hero != null && player > 0)
            {
                FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
                if (player == 2)
                    foreach (var skill in FirstMatchKits.Table.Skills.Where(k => Mission05.Def.skills.Contains(k.Key)))
                    {
                        FirstMatchKits.TryLearn(s, 0, skill.Id, out _);
                        FirstMatchKits.TryCast(s, 0, hero.id, skill.Id, enemy.x, enemy.y, out _);
                    }
            }
            foreach (var fighter in army)
                if (fighter.order != "Attack" || fighter.work != enemy.id)
                    FirstMatchSimulation.Issue(s, 0, fighter.id, "Attack", enemy.x, enemy.y, enemy.id);
            return;
        }
        if (s.tick < muster) return;
        if (leg < route.Length - 1 && Gap(lead, route[leg].x, route[leg].y) <= (leg == 0 ? 1 : 3)) leg++;
        var target = route[leg];
        if (hero != null && Gap(hero, target.x, target.y) > 0 && (hero.order == "Idle" || hero.targetX != target.x || hero.targetY != target.y))
            FirstMatchSimulation.Issue(s, 0, hero.id, "Advance", target.x, target.y, 0);
        var ready = army.Where(u => u != hero && Gap(u, target.x, target.y) > 3 &&
            (u.order != "Advance" || Math.Max(Math.Abs(u.targetX - target.x), Math.Abs(u.targetY - target.y)) > 4)).Select(u => u.id).ToArray();
        if (ready.Length > 0) FirstMatchSimulation.IssueGroup(s, 0, ready, "Advance", target.x, target.y, out _);
    }

    static int Gap(MatchUnit u, int x, int y) => Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y));

    static void Build(MatchState s, MatchUnit worker, string kind)
    {
        for (int y = 3; y <= 12; y += 3)
        for (int x = 5; x <= 20; x += 3)
            if (FirstMatchSimulation.TryBuild(s, 0, worker.id, kind, x, y, out _) == "") return;
    }
}
#endif
