using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

namespace AshAndIron.Game
{
    // AI-249: the C# oracle (MatchState) behind IMatchView. Bank, population, outcome and tick are read straight from the state, so they are never stale. The unit and
    // building lists are a snapshot taken by Refresh (call it after each Step so the FX events see every tick) or lazily when a list is read after the tick moved.
    // Fx and Fy equal the logical cell: the oracle presentation keeps its own motion smoothing (FirstMatchMotion). Plain C# (the OracleRunner compiles this file).
    public sealed class OracleMatchView : IMatchView, IMatchWorkerView
    {
        readonly Func<MatchState> source;
        readonly ViewSnapshot cur = new ViewSnapshot();
        readonly MatchEventDeriver deriver = new MatchEventDeriver();
        readonly List<ViewEvent> events = new List<ViewEvent>();
        MatchState bound;
        bool filled;

        public OracleMatchView(Func<MatchState> source) { this.source = source; }

        MatchState S => source();
        public int Tick => S?.tick ?? 0;
        public ViewOutcome Outcome => ParseOutcome(S?.outcome);
        public string OutcomeReason => S?.outcomeReason ?? "";
        public int Bank(int seat, int resource) => S.bank[seat * 3 + resource];
        public int Used(int seat) => S.used[seat];
        public int Reserved(int seat) => S.reserved[seat];
        public int UnitCount { get { Sync(); return cur.UnitCount; } }
        public ViewUnit Unit(int index) { Sync(); return cur.Units[index]; }
        public int BuildingCount { get { Sync(); return cur.BuildingCount; } }
        public ViewBuilding Building(int index) { Sync(); return cur.Buildings[index]; }
        public IReadOnlyList<ViewEvent> Events { get { Sync(); return events; } }
        public bool Supports(int orderKind, string extra = "") => true; // AI-250a: the oracle applies every kind
        public int[] Visibility => S?.humanVisibility;
        public bool SmoothedPositions => false;

        public IReadOnlyList<ViewWorkerDeposit> KnownDeposits(int seat)
        {
            var state = S;
            var deposits = new List<ViewWorkerDeposit>();
            if (state == null || !FirstMatchTwoSeats.HumanSeat(state, seat)) return deposits;
            var terrain = FirstMatchTerrain.Of(state);
            for (int resource = 0; resource < 3 && terrain == null; resource++)
            {
                FirstMatchSimulation.DepositFor(state, seat, resource, out int x, out int y);
                if (DepositKnown(state, seat, resource, x, y))
                    deposits.Add(new ViewWorkerDeposit(resource, x, y, 0));
            }
            if (terrain == null) return deposits;
            for (int y = 0; y < terrain.Height; y++)
                for (int x = 0; x < terrain.Width; x++)
                {
                    if (FirstMatchTerrain.Fog(state, seat, x, y) == 0) continue;
                    int resource = FirstMatchDeposits.TileResource(state, x, y);
                    if (resource >= 0 && DepositKnown(state, seat, resource, x, y))
                        deposits.Add(new ViewWorkerDeposit(resource, x, y, FirstMatchDeposits.Key(x, y) + 1));
                }
            return deposits;
        }

        static bool DepositKnown(MatchState state, int seat, int resource, int x, int y)
        {
            int fog = FirstMatchTerrain.Fog(state, seat, x, y);
            return fog > 0 && (FirstMatchDeposits.Stock(state, resource) == 0 ||
                (fog == 2 && !FirstMatchDeposits.Exhausted(state, resource, x, y)));
        }

        // AI-250a: the next read takes a new snapshot even if the tick did not move (an order applied by a drain outside a Step changed the units).
        public void Invalidate() { filled = false; }

        public static ViewOutcome ParseOutcome(string o) => o == "Victory" ? ViewOutcome.Victory : o == "Defeat" ? ViewOutcome.Defeat : o == "Draw" ? ViewOutcome.Draw : ViewOutcome.None;

        void Sync() { var s = S; if (s != null && (!filled || !ReferenceEquals(s, bound) || s.tick != cur.Tick)) Refresh(); }

        // Takes the snapshot of the state's current tick and derives the events since the last Refresh.
        public void Refresh()
        {
            var s = S; if (s == null) return;
            if (!ReferenceEquals(s, bound)) { bound = s; deriver.Reset(); }
            cur.Clear(); cur.Tick = s.tick; cur.Outcome = ParseOutcome(s.outcome); cur.OutcomeReason = s.outcomeReason ?? "";
            for (int i = 0; i < 6; i++) cur.Bank[i] = s.bank[i];
            for (int i = 0; i < 2; i++) { cur.Used[i] = s.used[i]; cur.Reserved[i] = s.reserved[i]; }
            foreach (var u in s.units)
            {
                if (u.hp <= 0) continue;
                if (FirstMatchRaces.IsHeadquarters(u.kind)) { cur.Add(BuildingOf(u)); continue; }
                var queue = u.order == "Build" ? s.buildQueue?.entries?.Find(e => e.worker == u.id) : null;
                cur.Add(new ViewUnit
                {
                    Id = u.id, Seat = u.team, Kind = u.kind, X = u.x, Y = u.y, Fx = u.x, Fy = u.y, Hp = u.hp,
                    Order = u.order, Cargo = u.cargo, CargoType = u.cargoType, Cooldown = u.cooldown, Work = u.work,
                    GatherResource = u.resource, BuildQueueActive = queue?.active ?? 0, BuildQueueWaiting = queue?.sites?.ToArray()
                });
            }
            foreach (var b in s.buildings) if (b.hp > 0) cur.Add(BuildingOf(b));
            cur.Sort();
            deriver.Observe(cur, events); filled = true;
        }

        static ViewBuilding BuildingOf(MatchUnit b) => new ViewBuilding { Id = b.id, Seat = b.team, Kind = b.kind, X = b.x, Y = b.y, Hp = b.hp, Order = b.order, Work = b.work };
    }
}
