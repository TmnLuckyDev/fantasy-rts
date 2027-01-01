using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static partial class Program
{
    static void Play(Audit audit, int seat, int tick, Random random, List<MatchCommand> script)
    {
        var s = audit.State;
        var hall = FirstMatchScout.Hall(s, seat);
        if (hall == null) return;
        string race = FirstMatchRaces.RaceOf(s, seat);
        string Kind(Role role) => FirstMatchRaces.Kind(race, role);
        var own = s.units.Where(u => u.team == seat).ToArray();
        var workers = own.Where(FirstMatchSimulation.IsWorker).ToArray();
        var army = own.Where(FirstMatchSimulation.IsCombat).ToArray();

        bool Send(MatchCommandKind kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0)
        {
            var command = new MatchCommand(seat, tick, kind, ids, x, y, target, extra, x2, y2);
            script.Add(command);
            if (!audit.TryApply(command)) { script.RemoveAt(script.Count - 1); return false; }
            string order = kind == MatchCommandKind.Issue || kind == MatchCommandKind.IssueGroup ? extra : kind.ToString();
            accepted[(seat, order)] = accepted.GetValueOrDefault((seat, order)) + 1;
            return true;
        }

        if (tick == 0)
        {
            var resources = Enumerable.Range(0, 3).OrderBy(_ => random.Next()).ToArray();
            for (int i = 0; i < workers.Length; i++)
                Send(MatchCommandKind.Issue, new[] { workers[i].id }, resources[i], extra: "Gather");
            Send(MatchCommandKind.Train, new[] { hall.id }, extra: Kind(Role.Scout));
            if (random.Next(2) == 0) Send(MatchCommandKind.Train, new[] { hall.id }, extra: Kind(Role.Worker));
            return;
        }

        // Stagger the decisions so workers often finish a load and queues can finish between new orders.
        if (tick % 12 == 1 + seat)
        {
            foreach (var scout in own.Where(FirstMatchScout.IsScout))
                if (scout.order != FirstMatchScout.ExploreOrder)
                    Send(MatchCommandKind.Issue, new[] { scout.id }, extra: FirstMatchScout.ExploreOrder);
        }
        if (tick % 24 != 5 + seat * 3) return;
        string startingHero = Kind(s.settings.heroes[seat] == 0 ? Role.Vanguard : Role.Pathfinder);
        if (FirstMatchHeroes.Fallen(s, seat, startingHero) &&
            Send(MatchCommandKind.Train, new[] { hall.id }, extra: startingHero))
        {
            accepted[(seat, "HeroBuyBack")] = accepted.GetValueOrDefault((seat, "HeroBuyBack")) + 1;
            return;
        }
        var worker = workers.Length == 0 ? null : workers[random.Next(workers.Length)];
        var producers = s.buildings.Where(b => b.team == seat && b.order == "Ready").Prepend(hall).ToArray();
        var producer = producers[random.Next(producers.Length)];
        switch (random.Next(12))
        {
            case 0:
            case 1:
            case 2:
                if (army.Length == 0) break;
                var fighter = army[random.Next(army.Length)];
                var targets = s.units.Concat(s.buildings).Where(u => u.team != seat && FirstMatchSimulation.TeamSees(s, seat, u, fighter)).ToArray();
                if (targets.Length > 0 && random.Next(2) == 0)
                {
                    if (Send(MatchCommandKind.Issue, new[] { fighter.id }, target: targets[random.Next(targets.Length)].id, extra: "Attack")) break;
                }
                var movers = army.Where(_ => random.Next(3) != 0).Select(u => u.id).ToArray();
                if (movers.Length == 0) break;
                for (int i = 0; i < 10; i++)
                {
                    int x = FirstMatchTerrain.Width(s) / 2 + random.Next(-7, 8);
                    int y = hall.y + random.Next(-9, 10);
                    if (FirstMatchTerrain.IsPassable(s, x, y) && Send(MatchCommandKind.IssueGroup, movers, x, y, extra: "Advance")) break;
                }
                break;
            case 3:
            case 4:
                if (worker == null) break;
                var role = new[] { Role.Farm, Role.Barracks, Role.Range, Role.Tower }[random.Next(4)];
                for (int i = 0; i < 12; i++)
                {
                    int x = hall.x + random.Next(-6, 7), y = hall.y + random.Next(-6, 7);
                    if (FirstMatchSimulation.PlacementError(s, seat, Kind(role), x, y) == "" &&
                        Send(MatchCommandKind.Build, new[] { worker.id }, x, y, extra: Kind(role))) break;
                }
                break;
            case 5:
                if (worker == null) break;
                for (int i = 0; i < 8; i++)
                {
                    int x = hall.x + random.Next(-6, 7), y = hall.y + random.Next(-6, 7);
                    int endX = x + random.Next(-1, 2), endY = y + random.Next(-1, 2);
                    if (FirstMatchWalls.Preview(s, seat, worker.id, x, y, endX, endY).Valid > 0 &&
                        Send(MatchCommandKind.BuildWallLine, new[] { worker.id }, x, y, x2: endX, y2: endY)) break;
                }
                break;
            case 6:
                var foundation = s.buildings.Where(b => b.team == seat && b.order == "Building").OrderBy(_ => random.Next()).FirstOrDefault();
                if (foundation != null) Send(MatchCommandKind.CancelFoundation, new[] { foundation.id });
                break;
            case 7:
            case 8:
                var choices = new[] { Role.Worker, Role.Scout, Role.Vanguard, Role.Pathfinder, Role.Blade, Role.Polearm, Role.Ranged };
                foreach (var recruit in choices.OrderBy(_ => random.Next()).Select(Kind))
                    if (FirstMatchTroops.TrainingBlock(s, seat, producer.id, recruit) == "" &&
                        Send(MatchCommandKind.Train, new[] { producer.id }, extra: recruit)) break;
                break;
            case 9:
                if (producer.queued > 0) Send(MatchCommandKind.CancelNewest, new[] { producer.id });
                break;
            case 10:
                if (worker != null) Send(MatchCommandKind.Issue, new[] { worker.id }, random.Next(3), extra: "Gather");
                break;
            case 11:
                var hero = FirstMatchHeroes.LivingHero(s, seat);
                if (hero == null) break;
                var heroIds = new[] { hero.id };
                if (Send(MatchCommandKind.HeroCast, heroIds, hero.x, hero.y))
                    castHeroes.Add((seat, hero.kind));
                if (FirstMatchKits.HeroOfSeat(s, seat) == null) break;
                var aim = s.units.FirstOrDefault(u => u.team != seat && FirstMatchSimulation.TeamSees(s, seat, u, hero));
                for (int slot = 0; slot < FirstMatchKits.Slots; slot++)
                {
                    int skill = s.kits.skill[seat * FirstMatchKits.Slots + slot];
                    if (skill == 0) continue;
                    if (!FirstMatchKits.Learned(s, seat, skill) && FirstMatchKits.Points(s, seat) > 0)
                        Send(MatchCommandKind.LearnSkill, target: skill);
                    if (FirstMatchKits.Learned(s, seat, skill))
                        Send(MatchCommandKind.SkillCast, heroIds, aim?.x ?? hero.x, aim?.y ?? hero.y, skill);
                }
                break;
        }
    }
}
