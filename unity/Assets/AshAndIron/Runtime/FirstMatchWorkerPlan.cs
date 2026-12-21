using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

namespace AshAndIron.Game
{
    // Plans explicit HUD actions from the local seat's view. The command sink still decides if a gather order can execute.
    internal sealed class FirstMatchWorkerPlan
    {
        const int Seat = FirstMatchRaces.PlayerTeam, ResourceCount = 3;
        public static readonly string[] ResourceNames = { "gold", "wood", "stone" };

        readonly List<ViewUnit> workers = new List<ViewUnit>();
        readonly List<ViewBuilding> dropOffs = new List<ViewBuilding>();
        readonly IReadOnlyList<ViewWorkerDeposit> deposits;
        readonly int[] need = new int[ResourceCount], load = new int[ResourceCount];
        public readonly int[] Counts = new int[ResourceCount];
        public int IdleCount { get; }

        public FirstMatchWorkerPlan(IMatchView view, MatchState state, string pendingBuild, int populationLimit)
        {
            deposits = view is IMatchWorkerView economy ? economy.KnownDeposits(Seat) : Array.Empty<ViewWorkerDeposit>();
            var queued = new HashSet<int>();
            for (int i = 0; i < view.UnitCount; i++)
            {
                var unit = view.Unit(i);
                if (unit.Seat != Seat || unit.Hp <= 0 || !FirstMatchRaces.IsWorker(unit.Kind)) continue;
                workers.Add(unit);
                if (Idle(unit)) IdleCount++;
                if (Gathering(unit)) Counts[unit.GatherResource]++;
                if (unit.BuildQueueWaiting != null)
                    foreach (var id in unit.BuildQueueWaiting) queued.Add(id);
            }

            bool barracks = false;
            for (int i = 0; i < view.BuildingCount; i++)
            {
                var building = view.Building(i);
                if (building.Seat != Seat || building.Hp <= 0) continue;
                var role = FirstMatchRaces.RoleOf(building.Kind);
                if (role == Role.Headquarters || (role == Role.Settlement && building.Order == "Ready")) dropOffs.Add(building);
                if (role == Role.Barracks) barracks = true;
                if (queued.Contains(building.Id)) BudgetBuild(building.Kind);
            }

            string race = FirstMatchRaces.RaceOf(state, Seat);
            var recruit = FirstMatchRaces.Kind(race, Role.Blade);
            need[0] += FirstMatchTroops.GoldCost(recruit);
            need[1] += FirstMatchTroops.UnitWood(recruit);
            if (!string.IsNullOrEmpty(pendingBuild)) BudgetBuild(pendingBuild);
            else if (!barracks) BudgetBuild(FirstMatchRaces.Kind(race, Role.Barracks));
            else if (populationLimit - view.Used(Seat) - view.Reserved(Seat) <= 2) BudgetBuild(FirstMatchRaces.Kind(race, Role.Farm));
            else BudgetBuild(FirstMatchRaces.Kind(race, Role.Range));

            for (int resource = 0; resource < ResourceCount; resource++)
            {
                need[resource] -= view.Bank(Seat, resource);
                load[resource] = FirstMatchRaces.LoadAmount(state, Seat, resource, FirstMatchSimulation.GatherAmount[resource]);
            }
        }

        static bool Idle(ViewUnit unit) => unit.Order == "Idle" || unit.Order == "Stop";
        static bool Gathering(ViewUnit unit) => unit.Order == "Gather" && unit.GatherResource >= 0 && unit.GatherResource < ResourceCount;

        void BudgetBuild(string kind)
        {
            need[1] += FirstMatchTroops.BuildWood(kind);
            need[2] += FirstMatchTroops.BuildStone(kind);
        }

        ViewBuilding DropOff(ViewUnit worker)
        {
            ViewBuilding best = default;
            int distance = int.MaxValue;
            foreach (var building in dropOffs)
            {
                int gap = DistanceSquared(worker.X, worker.Y, building.X, building.Y);
                if (gap > distance || (gap == distance && (!FirstMatchRaces.IsHeadquarters(building.Kind) ||
                    FirstMatchRaces.IsHeadquarters(best.Kind)))) continue;
                best = building;
                distance = gap;
            }
            return best;
        }

        static int DistanceSquared(int ax, int ay, int bx, int by)
        {
            int dx = ax - bx, dy = ay - by;
            return dx * dx + dy * dy;
        }

        bool NearestDeposit(ViewUnit worker, int resource, out ViewWorkerDeposit best)
        {
            best = default;
            var drop = DropOff(worker);
            if (drop.Id == 0) return false;
            int distance = int.MaxValue, workerDistance = int.MaxValue;
            foreach (var deposit in deposits)
            {
                if (deposit.Resource != resource) continue;
                int gap = DistanceSquared(drop.X, drop.Y, deposit.X, deposit.Y);
                int workerGap = DistanceSquared(worker.X, worker.Y, deposit.X, deposit.Y);
                if (gap > distance || (gap == distance && workerGap >= workerDistance)) continue;
                best = deposit;
                distance = gap;
                workerDistance = workerGap;
            }
            return distance != int.MaxValue;
        }

        int Score(int resource, int[] split) => need[resource] - load[resource] * split[resource];

        bool Choose(ViewUnit worker, int[] split, int excluded, out ViewWorkerDeposit best)
        {
            best = default;
            int bestScore = int.MinValue;
            for (int resource = 0; resource < ResourceCount; resource++)
            {
                if (resource == excluded || Score(resource, split) <= bestScore || !NearestDeposit(worker, resource, out var deposit)) continue;
                best = deposit;
                bestScore = Score(resource, split);
            }
            return bestScore != int.MinValue;
        }

        static MatchOrder Gather(ViewUnit worker, ViewWorkerDeposit deposit) =>
            new MatchOrder((int)MatchCommandKind.IssueGroup, new[] { worker.Id }, deposit.Resource, target: deposit.Target, extra: "Gather");

        public MatchOrder[] AllIdle()
        {
            var split = (int[])Counts.Clone();
            var orders = new List<MatchOrder>(IdleCount);
            foreach (var worker in workers)
            {
                if (!Idle(worker) || !Choose(worker, split, -1, out var deposit)) continue;
                orders.Add(Gather(worker, deposit));
                split[deposit.Resource]++;
            }
            return orders.ToArray();
        }

        public MatchOrder[] Change(int resource, bool add)
        {
            if (add)
            {
                foreach (var worker in workers)
                    if (Idle(worker) && NearestDeposit(worker, resource, out var deposit)) return new[] { Gather(worker, deposit) };
                // With no available idle worker, draw from the most staffed other resource.
                ViewUnit donor = default;
                ViewWorkerDeposit destination = default;
                int most = 0;
                foreach (var worker in workers)
                {
                    if (!Gathering(worker) || worker.GatherResource == resource || Counts[worker.GatherResource] <= most ||
                        !NearestDeposit(worker, resource, out var deposit)) continue;
                    donor = worker;
                    destination = deposit;
                    most = Counts[worker.GatherResource];
                }
                if (donor.Id != 0) return new[] { Gather(donor, destination) };
            }
            else
            {
                foreach (var worker in workers)
                    if (Gathering(worker) && worker.GatherResource == resource && Choose(worker, Counts, resource, out var deposit))
                        return new[] { Gather(worker, deposit) };
            }
            return Array.Empty<MatchOrder>();
        }

        public int[] IncomePerMinute()
        {
            var income = new int[ResourceCount];
            foreach (var worker in workers)
            {
                if (!Gathering(worker)) continue;
                int resource = worker.GatherResource;
                if (!NearestDeposit(worker, resource, out var deposit)) continue;
                foreach (var known in deposits)
                {
                    if (worker.Cooldown == 0 || known.Target != worker.Cooldown) continue;
                    deposit = known;
                    break;
                }
                var drop = DropOff(worker);
                int cells = Math.Max(Math.Abs(drop.X - deposit.X), Math.Abs(drop.Y - deposit.Y));
                int travel = 2 * Math.Max(0, cells - 2) * FirstMatchRaces.PaceOf(worker.Kind);
                income[resource] += 1200 * load[resource] / (FirstMatchSimulation.GatherWorkTicks[resource] + travel);
            }
            return income;
        }
    }
}
