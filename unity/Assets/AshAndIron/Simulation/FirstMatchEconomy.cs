using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    public enum ResourceKind { Gold, Wood, Stone }
    public enum BuildingKind { Barracks, Farm }
    public enum UnitKind { Footman }

    public sealed class Bank
    {
        public int Gold { get; internal set; }
        public int Wood { get; internal set; }
        public int Stone { get; internal set; }

        internal Bank(int gold, int wood, int stone)
        {
            Gold = gold;
            Wood = wood;
            Stone = stone;
        }
    }

    public sealed class WorkerState
    {
        public int Id { get; }
        public ResourceKind? CargoKind { get; internal set; }
        public int CargoAmount { get; internal set; }
        internal WorkerState(int id) => Id = id;
    }

    public sealed class BuildingState
    {
        public int Id { get; }
        public BuildingKind Kind { get; }
        public int HitPoints { get; internal set; }
        public int WorkTicks { get; internal set; }
        public int RecruitmentWorkTicks => RecruitTicks;
        public int QueuedRecruitmentCount => Queue.Count;
        public int WorkDuration { get; }
        public int MaximumHitPoints { get; }
        public bool IsComplete => WorkTicks == WorkDuration;
        internal int? BuilderId { get; set; }
        internal Queue<UnitKind> Queue { get; } = new Queue<UnitKind>();
        internal int RecruitTicks { get; set; }

        internal BuildingState(int id, BuildingKind kind, int hitPoints, int maximumHitPoints, int workDuration, int? builderId)
        {
            Id = id;
            Kind = kind;
            HitPoints = hitPoints;
            WorkDuration = workDuration;
            MaximumHitPoints = maximumHitPoints;
            BuilderId = builderId;
        }
    }

    public sealed class FirstMatchEconomy
    {
        public const int BarracksWoodCost = 90;
        public const int BarracksStoneCost = 45;
        public const int BarracksBuildTicks = 140;
        public const int BarracksInitialHitPoints = 110;
        public const int BarracksMaxHitPoints = 550;
        public const int FootmanGoldCost = 75;
        public const int FootmanRecruitTicks = 95;
        public const int FarmWoodCost = 70;
        public const int FarmStoneCost = 20;
        public const int FarmBuildTicks = 100;

        private readonly Dictionary<int, WorkerState> workers = new Dictionary<int, WorkerState>();
        private readonly Dictionary<int, BuildingState> buildings = new Dictionary<int, BuildingState>();
        private int nextEntityId = 12;

        public Bank HumanBank { get; } = new Bank(45, 55, 20);
        public int PopulationUsed { get; private set; }
        public int PopulationReserved { get; private set; }
        public int PopulationLimit { get; private set; } = 10;
        public IReadOnlyDictionary<int, WorkerState> Workers => workers;
        public IReadOnlyDictionary<int, BuildingState> Buildings => buildings;
        public IReadOnlyList<int> SpawnedFootmen => spawnedFootmen;
        private readonly List<int> spawnedFootmen = new List<int>();

        public FirstMatchEconomy(int initialPopulationUsed = 5)
        {
            if (initialPopulationUsed < 0 || initialPopulationUsed > PopulationLimit)
                throw new ArgumentOutOfRangeException(nameof(initialPopulationUsed));
            PopulationUsed = initialPopulationUsed;
            workers.Add(2, new WorkerState(2));
            workers.Add(3, new WorkerState(3));
            workers.Add(4, new WorkerState(4));
        }

        public bool Collect(int workerId, ResourceKind kind)
        {
            if (!workers.TryGetValue(workerId, out var worker) || worker.CargoAmount != 0)
                return false;
            worker.CargoKind = kind;
            worker.CargoAmount = LoadFor(kind);
            return true;
        }

        public bool Deliver(int workerId)
        {
            if (!workers.TryGetValue(workerId, out var worker) || worker.CargoKind == null || worker.CargoAmount == 0)
                return false;
            Credit(worker.CargoKind.Value, worker.CargoAmount);
            worker.CargoKind = null;
            worker.CargoAmount = 0;
            return true;
        }

        public bool TryStartBarracks(int workerId, out BuildingState foundation)
        {
            foundation = null;
            if (!workers.ContainsKey(workerId) || HasBarracks() || HumanBank.Wood < BarracksWoodCost || HumanBank.Stone < BarracksStoneCost)
                return false;
            HumanBank.Wood -= BarracksWoodCost;
            HumanBank.Stone -= BarracksStoneCost;
            foundation = new BuildingState(nextEntityId++, BuildingKind.Barracks, BarracksInitialHitPoints, BarracksMaxHitPoints, BarracksBuildTicks, workerId);
            buildings.Add(foundation.Id, foundation);
            return true;
        }

        public bool TryStartFarm(int workerId, out BuildingState foundation)
        {
            foundation = null;
            // det-ok: An existence check returns the same boolean regardless of which Farm is seen first.
            foreach (var existing in buildings.Values)
                if (existing.Kind == BuildingKind.Farm) return false;
            if (!workers.ContainsKey(workerId) || HumanBank.Wood < FarmWoodCost || HumanBank.Stone < FarmStoneCost)
                return false;
            HumanBank.Wood -= FarmWoodCost;
            HumanBank.Stone -= FarmStoneCost;
            foundation = new BuildingState(nextEntityId++, BuildingKind.Farm, 110, 310, FarmBuildTicks, workerId);
            buildings.Add(foundation.Id, foundation);
            return true;
        }

        public bool PauseConstruction(int workerId, int buildingId)
        {
            if (!buildings.TryGetValue(buildingId, out var building) || building.IsComplete || building.BuilderId != workerId)
                return false;
            building.BuilderId = null;
            return true;
        }

        public bool ResumeConstruction(int workerId, int buildingId)
        {
            if (!workers.ContainsKey(workerId) || !buildings.TryGetValue(buildingId, out var building) || building.IsComplete || building.BuilderId != null)
                return false;
            building.BuilderId = workerId;
            return true;
        }

        public void AdvanceConstruction(int buildingId, int ticks)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (!buildings.TryGetValue(buildingId, out var building) || building.BuilderId == null || building.IsComplete)
                return;
            building.WorkTicks = Math.Min(building.WorkDuration, building.WorkTicks + ticks);
            int startHp = building.Kind == BuildingKind.Barracks ? BarracksInitialHitPoints : 110;
            building.HitPoints = startHp + (building.MaximumHitPoints - startHp) * building.WorkTicks / building.WorkDuration;
            if (building.IsComplete)
            {
                building.BuilderId = null;
                if (building.Kind == BuildingKind.Farm) PopulationLimit += 10;
            }
        }

        public bool CancelConstruction(int buildingId)
        {
            if (!buildings.TryGetValue(buildingId, out var building) || building.IsComplete)
                return false;
            var remaining = building.WorkDuration - building.WorkTicks;
            bool farm = building.Kind == BuildingKind.Farm;
            HumanBank.Wood += (farm ? FarmWoodCost : BarracksWoodCost) * remaining / building.WorkDuration;
            HumanBank.Stone += (farm ? FarmStoneCost : BarracksStoneCost) * remaining / building.WorkDuration;
            buildings.Remove(buildingId);
            return true;
        }

        public bool TryRecruitFootman(int barracksId)
        {
            if (!buildings.TryGetValue(barracksId, out var building) || building.Kind != BuildingKind.Barracks || !building.IsComplete)
                return false;
            if (HumanBank.Gold < FootmanGoldCost || PopulationUsed + PopulationReserved + 1 > PopulationLimit)
                return false;
            HumanBank.Gold -= FootmanGoldCost;
            PopulationReserved++;
            building.Queue.Enqueue(UnitKind.Footman);
            return true;
        }

        public void AdvanceRecruitment(int barracksId, int ticks)
        {
            if (ticks < 0) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (!buildings.TryGetValue(barracksId, out var building) || building.Queue.Count == 0)
                return;
            int remainingTicks = ticks;
            while (building.Queue.Count > 0 && remainingTicks > 0)
            {
                int remainingWork = FootmanRecruitTicks - building.RecruitTicks;
                int applied = Math.Min(remainingWork, remainingTicks);
                building.RecruitTicks += applied;
                remainingTicks -= applied;
                if (building.RecruitTicks < FootmanRecruitTicks) break;
                building.Queue.Dequeue();
                building.RecruitTicks = 0;
                PopulationReserved--;
                PopulationUsed++;
                spawnedFootmen.Add(nextEntityId++);
            }
        }

        public bool CancelLastRecruit(int barracksId)
        {
            if (!buildings.TryGetValue(barracksId, out var building) || building.Queue.Count == 0)
                return false;
            var retained = building.Queue.ToArray();
            for (int i = 0; i < retained.Length - 1; i++) building.Queue.Dequeue();
            building.Queue.Dequeue();
            for (int i = 0; i < retained.Length - 1; i++) building.Queue.Enqueue(retained[i]);
            if (retained.Length == 1) building.RecruitTicks = 0;
            PopulationReserved--;
            HumanBank.Gold += FootmanGoldCost;
            return true;
        }

        private bool HasBarracks()
        {
            // det-ok: An existence check returns the same boolean regardless of which Barracks is seen first.
            foreach (var building in buildings.Values)
                if (building.Kind == BuildingKind.Barracks) return true;
            return false;
        }

        private static int LoadFor(ResourceKind kind) => kind switch
        {
            ResourceKind.Gold => 30,
            ResourceKind.Wood => 35,
            ResourceKind.Stone => 25,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        private void Credit(ResourceKind kind, int amount)
        {
            if (kind == ResourceKind.Gold) HumanBank.Gold += amount;
            else if (kind == ResourceKind.Wood) HumanBank.Wood += amount;
            else HumanBank.Stone += amount;
        }
    }
}
