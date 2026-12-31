using System;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static partial class Program
{
    sealed class Audit
    {
        public MatchState State { get; }

        public Audit(MatchState state)
        {
            State = state;
            CheckState();
        }

        public void Apply(MatchCommand command)
        {
            if (!TryApply(command)) throw new RejectedCommand($"Recorded {command.kind} rejected at tick {command.tick}.");
        }

        public bool TryApply(MatchCommand command)
        {
            var s = State;
            var expected = (int[])s.bank.Clone();
            int offset = command.seat * 3, previousId = s.nextId;
            int populationBefore = s.used[command.seat] + s.reserved[command.seat];
            var producer = command.ids.Length == 0 ? null : FirstMatchSimulation.AttackTarget(s, command.ids[0]);
            string newest = command.kind == MatchCommandKind.CancelNewest && producer?.queued > 0
                ? FirstMatchTroops.KindAt(s, producer, producer.queued - 1) : "";
            string result = FirstMatchCommands.Apply(s, command);
            if (result == "")
            {
                switch (command.kind)
                {
                    case MatchCommandKind.Train:
                        Require(populationBefore + FirstMatchTroops.Pop(command.extra) <=
                            FirstMatchSimulation.PopulationLimit(s, command.seat), "train_capacity", s, "training exceeded the population allowance");
                        AddRecruitmentCost(command.extra, -1);
                        break;
                    case MatchCommandKind.CancelNewest:
                        AddRecruitmentCost(newest, 1);
                        break;
                    case MatchCommandKind.Build:
                        expected[offset + 1] -= FirstMatchTroops.BuildWood(command.extra);
                        expected[offset + 2] -= FirstMatchTroops.BuildStone(command.extra);
                        break;
                    case MatchCommandKind.BuildWallLine:
                        string wall = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, command.seat), Role.Wall);
                        expected[offset + 2] -= (s.nextId - previousId) * FirstMatchTroops.BuildStone(wall);
                        break;
                    case MatchCommandKind.CancelFoundation:
                        int duration = FirstMatchTroops.BuildTicks(producer.kind);
                        int left = duration - producer.work;
                        expected[offset + 1] += FirstMatchTroops.BuildWood(producer.kind) * left / duration;
                        expected[offset + 2] += FirstMatchTroops.BuildStone(producer.kind) * left / duration;
                        break;
                }
            }

            Require(s.bank.SequenceEqual(expected), "command_bank", s, $"{command.kind} {command.extra}, seat {command.seat}; expected [{string.Join(",", expected)}], got [{string.Join(",", s.bank)}]");
            return result == "";

            void AddRecruitmentCost(string kind, int sign)
            {
                expected[offset] += sign * FirstMatchTroops.GoldCost(kind);
                expected[offset + 1] += sign * FirstMatchTroops.UnitWood(kind);
            }
        }

        public void Step()
        {
            var s = State;
            var bank = (int[])s.bank.Clone();
            var gathered = (int[])s.stats.gathered.Clone();
            var workers = s.units.Where(FirstMatchSimulation.IsWorker).ToArray();
            var cargo = new int[3];
            foreach (var u in workers) cargo[u.cargoType] += u.cargo;
            var extracted = Extracted(s);

            FirstMatchSimulation.Step(s, strike: (actor, _) =>
            {
                var attacker = FirstMatchSimulation.AttackTarget(s, actor);
                Require(attacker?.hp > 0, "dead_strike", s, $"actor {actor}");
            });

            for (int i = 0; i < bank.Length; i++)
            {
                int delivery = s.stats.gathered[i] - gathered[i];
                Require(delivery >= 0 && s.bank[i] == bank[i] + delivery, "tick_bank", s, $"seat {i / 3}, resource {i % 3}");
                cargo[i % 3] -= delivery;
            }
            // Retain references to workers killed during this tick. Any cargo they still carry is a
            // combat loss, and should reconcile the same way as cargo still carried by living workers.
            foreach (var u in workers) cargo[u.cargoType] -= u.cargo;
            var remaining = Extracted(s);
            for (int resource = 0; resource < cargo.Length; resource++)
            {
                int taken = remaining[resource] - extracted[resource];
                Require(taken >= 0 && taken == -cargo[resource],
                    "deposit_ledger", s, $"resource {resource}: extracted {taken}, accounted for {-cargo[resource]}");
            }
            CheckState();
        }

        static int[] Extracted(MatchState s)
        {
            var amounts = new int[3];
            for (int i = 0; i < s.deposits.keys.Length; i++)
            {
                int key = s.deposits.keys[i];
                FirstMatchDeposits.Decode(key + 1, out int x, out int y);
                int resource = FirstMatchDeposits.TileResource(s, x, y);
                if (resource < 0)
                {
                    for (int team = 0; team < 2 && resource < 0; team++)
                        for (int r = 0; r < amounts.Length && resource < 0; r++)
                        {
                            FirstMatchSimulation.DepositFor(s, team, r, out int dx, out int dy);
                            if (dx == x && dy == y) resource = r;
                        }
                }
                Require(resource >= 0, "deposit_cell", s, $"unknown deposit at {x},{y}");
                int taken = s.deposits.taken[i];
                Require(taken >= 0 && taken <= FirstMatchDeposits.Stock(s, resource),
                    "deposit_stock", s, $"resource {resource} at {x},{y} has {taken} extracted");
                amounts[resource] += taken;
            }
            return amounts;
        }

        void CheckState()
        {
            var s = State;
            Require(s.bank.All(amount => amount >= 0), "negative_bank", s, "negative resource balance");
            var structures = s.buildings.Concat(s.units.Where(FirstMatchSimulation.IsHeadquarters)).ToArray();
            var mobile = s.units.Where(u => !FirstMatchSimulation.IsHeadquarters(u));
            int width = FirstMatchTerrain.Width(s), height = FirstMatchTerrain.Height(s);
            foreach (var entity in s.units.Concat(s.buildings))
            {
                Require(entity.hp > 0, "dead_entity", s, $"{entity.id} {entity.kind}");
                Require(entity.x >= 0 && entity.x < width && entity.y >= 0 && entity.y < height,
                    "out_of_bounds", s, $"{entity.id} {entity.kind} at {entity.x},{entity.y}");
                Require(entity.cargo >= 0, "negative_cargo", s, $"{entity.id} {entity.kind}");
            }
            foreach (var u in mobile)
            {
                bool onTerrain = FirstMatchRaces.IsShip(u.kind) ? FirstMatchTerrain.IsWater(s, u.x, u.y) : FirstMatchTerrain.IsPassable(s, u.x, u.y);
                Require(onTerrain, "blocked_terrain", s, $"{u.id} {u.kind} at {u.x},{u.y}");
                foreach (var site in structures)
                {
                    if (site.x != u.x || site.y != u.y) continue;
                    bool wall = FirstMatchWalls.IsWall(site.kind);
                    Require(!wall && site.team == u.team && FirstMatchSimulation.IsWorker(u),
                        wall ? "inside_wall" : "inside_building", s, $"{u.id} {u.kind} at {u.x},{u.y} on {site.id} {site.kind}");
                }
            }

            for (int team = 0; team < 2; team++)
            {
                var live = mobile.Concat(s.ferry.cargo).Where(u => u.team == team).ToArray();
                int actual = live.Where(u => FirstMatchCombat.UsesPopulation(u.kind) && !FirstMatchCorpses.IsSummoned(s, u.id))
                    .Sum(u => FirstMatchTroops.Pop(u.kind));
                Require(s.used[team] == actual, "used_population", s, $"seat {team}, expected {actual}, got {s.used[team]}");
                int heroes = live.Count(u => FirstMatchRaces.IsHero(u.kind));
                int reserved = 0;
                foreach (var site in structures.Where(site => site.team == team && site.queued > 0))
                {
                    Require(site.queued <= FirstMatchTroops.QueueLimit, "queue_length", s, $"{site.id} {site.kind}");
                    for (int i = 0; i < site.queued; i++)
                    {
                        string kind = FirstMatchTroops.KindAt(s, site, i);
                        Require(FirstMatchTroops.Trains(s, site, kind), "queue_kind", s, $"{site.id} {site.kind}, slot {i}: {kind}");
                        reserved += FirstMatchTroops.Pop(kind);
                        if (FirstMatchRaces.IsHero(kind)) heroes++;
                    }
                }
                Require(s.reserved[team] == reserved, "reserved_population", s, $"seat {team}, expected {reserved}, got {s.reserved[team]}");
                Require(heroes <= 1, "duplicate_hero", s, $"seat {team} has {heroes} living or queued heroes");
            }
        }
    }
}

