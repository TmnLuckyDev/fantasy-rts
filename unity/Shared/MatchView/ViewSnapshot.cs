using System;
using System.Collections.Generic;

namespace AshAndIron.Game.View
{
    // AI-249: one tick of a match as arrays, filled by an adapter (reused every tick, no per-tick allocation after the first growth) and read by
    // MatchEventDeriver. Units and buildings ascend by id (Sort).
    public sealed class ViewSnapshot
    {
        public int Tick;
        public ViewOutcome Outcome;
        public string OutcomeReason = "";
        public readonly int[] Bank = new int[6], Used = new int[2], Reserved = new int[2];
        public readonly ViewHall[] Halls = new ViewHall[2];
        public ViewUnit[] Units = new ViewUnit[256];
        public int UnitCount;
        public ViewBuilding[] Buildings = new ViewBuilding[64];
        public int BuildingCount;
        public readonly ViewBlocks Blocks = new ViewBlocks(); // AI-424: the current tick's only; CopyFrom (the smoothing baseline) does not need it
        // The rejection record of the command layer (Quantum only; zero on the oracle): a change of Hash means one more rejected order.
        public int RejectHash, RejectSeat, RejectKind, RejectId, RejectCode;

        static readonly Comparer<ViewUnit> ByUnitId = Comparer<ViewUnit>.Create((a, b) => a.Id.CompareTo(b.Id));
        static readonly Comparer<ViewBuilding> ByBuildingId = Comparer<ViewBuilding>.Create((a, b) => a.Id.CompareTo(b.Id));

        public void Clear() { UnitCount = 0; BuildingCount = 0; Blocks.Clear(); }

        public void Add(in ViewUnit u)
        {
            if (UnitCount == Units.Length) Array.Resize(ref Units, UnitCount * 2);
            Units[UnitCount++] = u;
        }

        public void Add(in ViewBuilding b)
        {
            if (BuildingCount == Buildings.Length) Array.Resize(ref Buildings, BuildingCount * 2);
            Buildings[BuildingCount++] = b;
        }

        public void Sort()
        {
            bool ok = true;
            for (int i = 1; i < UnitCount && ok; i++) ok = Units[i - 1].Id < Units[i].Id;
            if (!ok) Array.Sort(Units, 0, UnitCount, ByUnitId);
            ok = true;
            for (int i = 1; i < BuildingCount && ok; i++) ok = Buildings[i - 1].Id < Buildings[i].Id;
            if (!ok) Array.Sort(Buildings, 0, BuildingCount, ByBuildingId);
        }

        public void CopyFrom(ViewSnapshot o)
        {
            Tick = o.Tick; Outcome = o.Outcome; OutcomeReason = o.OutcomeReason;
            Array.Copy(o.Bank, Bank, 6); Array.Copy(o.Used, Used, 2); Array.Copy(o.Reserved, Reserved, 2);
            Array.Copy(o.Halls, Halls, 2);
            RejectHash = o.RejectHash; RejectSeat = o.RejectSeat; RejectKind = o.RejectKind; RejectId = o.RejectId; RejectCode = o.RejectCode;
            if (Units.Length < o.UnitCount) Array.Resize(ref Units, o.Units.Length);
            Array.Copy(o.Units, Units, o.UnitCount); UnitCount = o.UnitCount;
            if (Buildings.Length < o.BuildingCount) Array.Resize(ref Buildings, o.Buildings.Length);
            Array.Copy(o.Buildings, Buildings, o.BuildingCount); BuildingCount = o.BuildingCount;
        }
    }
}
