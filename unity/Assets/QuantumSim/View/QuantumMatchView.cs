// AI-249 (Q-23, Q-24): a Quantum Frame behind IMatchView. Update(predicted, verified, alpha) reads the PREDICTED frame for what the player sees now (units, buildings,
// bank, population, outcome) and the VERIFIED frame for FX events, so an event is never shown and then taken back by a rollback. The rules store whole cells only;
// Fx and Fy move from the cell of the previous tick to the cell of this tick by `alpha` (the view runs one tick behind the sim, a unit that jumped more than one
// cell, a new unit or a rolled-back tick is not smoothed). The frame is re-read only when its tick number or its instance changed (unless forceRead), so a render
// frame costs one lerp per unit that is read. Presentation only: nothing here writes to a frame.
namespace AshAndIron.QuantumSim.View
{
    using System.Collections.Generic;
    using AshAndIron.Game.View;
    using Quantum;

    public sealed unsafe class QuantumMatchView : IMatchView, IMatchHallView
    {
        readonly ViewSnapshot cur = new ViewSnapshot(), prev = new ViewSnapshot(), verifiedSnap = new ViewSnapshot();
        readonly MatchEventDeriver deriver = new MatchEventDeriver();
        readonly List<ViewEvent> events = new List<ViewEvent>();
        int[] prevIndex = new int[256];
        float alpha;
        int lastTick = int.MinValue, lastVerifiedTick = int.MinValue;
        Frame lastFrame;
        int trainingSeat = -1;

        // Quantum.Game with a running session: predicted and verified frames and the engine's interpolation factor.
        public void Update(QuantumGame game, int localTrainingSeat = -1)
        {
            var f = game.Frames;
            bool seatChanged = trainingSeat != localTrainingSeat;
            trainingSeat = localTrainingSeat;
            Update(f.Predicted, f.Verified, game.InterpolationFactor, seatChanged);
        }

        public void Update(Frame predicted, Frame verified, float interpolation, bool forceRead = false)
        {
            alpha = interpolation < 0f ? 0f : interpolation > 1f ? 1f : interpolation;
            events.Clear();
            if (predicted != null && (forceRead || !ReferenceEquals(predicted, lastFrame) || predicted.Number != lastNumber || predicted.Global->Tick != lastTick)) ReadPredicted(predicted);
            if (verified == null) return;
            if (ReferenceEquals(verified, predicted) && predicted != null) { Observe(cur); return; }
            if (verified.Number == lastVerifiedTick && !forceRead) return;
            Read(verified, verifiedSnap); Observe(verifiedSnap);
        }

        int lastNumber = int.MinValue;

        void Observe(ViewSnapshot snap)
        {
            if (snap.Tick == lastVerifiedTick) return;
            lastVerifiedTick = snap.Tick;
            deriver.Observe(snap, events);
            for (int i = 0; i < events.Count; i++) if (events[i].Kind == ViewEventKind.OrderRejected) { var e = events[i]; e.Label = ReasonName(snap.RejectCode); events[i] = e; }
        }

        void ReadPredicted(Frame f)
        {
            lastFrame = f; lastNumber = f.Number;
            int tick = f.Global->Tick; bool next = lastTick != int.MinValue && tick == lastTick + 1, same = tick == lastTick;
            if (next) prev.CopyFrom(cur); // the last tick becomes the smoothing baseline; the same tick again (rollback) keeps it
            lastTick = tick; Read(f, cur, trainingSeat);
            if (!next && !same) prev.CopyFrom(cur); // first read, a jump or a rollback to another tick: no smoothing
            MapPrevious();
        }

        // prevIndex[i] = index in prev of the unit cur.Units[i], or -1 (both ascending by id).
        void MapPrevious()
        {
            if (prevIndex.Length < cur.UnitCount) prevIndex = new int[cur.Units.Length];
            int j = 0;
            for (int i = 0; i < cur.UnitCount; i++)
            {
                int id = cur.Units[i].Id;
                while (j < prev.UnitCount && prev.Units[j].Id < id) j++;
                prevIndex[i] = j < prev.UnitCount && prev.Units[j].Id == id ? j : -1;
            }
        }

        // Reads a frame into a snapshot. Waiting-site IDs are copied for builders with queued work.
        public static void Read(Frame f, ViewSnapshot s, int trainingSeat = -1)
        {
            WorldUnit** ptrs = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[WorldSim.MaxActors];
            var a = new WorldSim.Actors { A = ptrs, E = ents }; WorldSim.Collect(f, &a);
            var g = f.Global; s.Clear(); s.Tick = g->Tick; s.Outcome = (ViewOutcome)g->WOutcome; s.OutcomeReason = g->WOutcome != 0 ? "headquarters" : "";
            for (int i = 0; i < 6; i++) s.Bank[i] = g->Bank[i];
            for (int i = 0; i < 2; i++)
            {
                s.Used[i] = g->WUsed[i];
                s.Reserved[i] = g->WReserved[i];
                s.Halls[i] = new ViewHall
                {
                    Enabled = g->WProgression != 0, Level = WorldProgression.HallLevel(f, i),
                    Left = g->WHallLeft[i], Total = g->WHallTotal[i]
                };
            }
            s.RejectHash = g->RejectHash; s.RejectSeat = g->RejectSeat; s.RejectKind = g->RejectKind; s.RejectId = g->RejectId; s.RejectCode = g->RejectReason;
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0) continue;
                if (WorldRules.IsStructure(u->Role))
                {
                    var building = new ViewBuilding { Id = u->Id, Seat = u->Team, Kind = WorldSim.KindOf(f, u), X = u->X, Y = u->Y, Hp = u->Hp, Order = WorldSim.OrderName(u->Order), Work = u->Work };
                    if (u->Team == trainingSeat && u->Queued > 0)
                    {
                        var queue = BuildRules.State(f, &a, u->Id);
                        if (queue != null)
                        {
                            int race = g->WRace[u->Team];
                            var previous = s.BuildingCount < s.Buildings.Length ? s.Buildings[s.BuildingCount] : default;
                            building.TrainingKinds = ReadTrainingKinds(queue, u->Queued, race,
                                previous.Id == building.Id ? previous.TrainingKinds : null);
                            building.TrainingWork = u->Cooldown;
                            building.TrainingTotal = WorldRules.Row(race, BuildRules.QueuedRole(queue, 0)).Ticks;
                        }
                    }
                    s.Add(building);
                }
                else
                {
                    var unit = new ViewUnit
                    {
                        Id = u->Id, Seat = u->Team, Kind = WorldSim.KindOf(f, u), X = u->X, Y = u->Y, Fx = u->X, Fy = u->Y,
                        Hp = u->Hp, Order = WorldSim.OrderName(u->Order), Cargo = u->Cargo, CargoType = u->CargoType,
                        Cooldown = u->Cooldown, Work = u->Work
                    };
                    var queue = u->Order == WorldSim.Build ? BuildRules.State(f, &a, u->Id) : null;
                    if (queue != null && queue->ActiveSite != 0)
                    {
                        unit.BuildQueueActive = queue->ActiveSite;
                        if (queue->WaitingSites > 0)
                        {
                            var waiting = new int[queue->WaitingSites];
                            for (int j = 0; j < waiting.Length; j++) waiting[j] = queue->Sites[j];
                            unit.BuildQueueWaiting = waiting;
                        }
                    }
                    s.Add(unit);
                }
            }
            s.Sort();
        }

        static IReadOnlyList<string> ReadTrainingKinds(WorldBuildState* queue, int count, int race, IReadOnlyList<string> previous)
        {
            if (previous != null && previous.Count == count)
            {
                int i = 0;
                for (; i < count; i++)
                    if (previous[i] != WorldRules.Kind(race, BuildRules.QueuedRole(queue, i))) break;
                if (i == count) return previous;
            }
            var kinds = new string[count];
            for (int i = 0; i < count; i++) kinds[i] = WorldRules.Kind(race, BuildRules.QueuedRole(queue, i));
            return kinds;
        }

        static readonly string[] Reasons = { SimCommands.Foreign, SimCommands.NotYet, SimCommands.BadSeat, SimCommands.BadKind, SimCommands.NoId, SimCommands.TooMany, SimCommands.BadCommand, "match_ended", "no_unit", "no_room", "blocked_destination", "no_headquarters", "actor",
            "queue_too_many", "team", "unknown_kind", "tier", "worker", "outside_map", "unexplored", "terrain", "coast", "too_close", "unit_in_way", "blocked_site", "need_wood", "need_stone", "unreachable", "world_full",
            "not_worker", "no_foundation", "complete", "has_builder", "queue_site_queued", "hall_tier", "hero_limit", "no_producer", "wrong_producer", "unfinished", "queue_full", "need_gold", "population", "empty_queue" };
        public static string ReasonName(int code) { foreach (var r in Reasons) if (SimCommands.Code(r) == code) return r; return "r" + code.ToString("x8"); }

        public int Tick => cur.Tick;
        public ViewOutcome Outcome => cur.Outcome;
        public string OutcomeReason => cur.OutcomeReason;
        public int Bank(int seat, int resource) => cur.Bank[seat * 3 + resource];
        public int Used(int seat) => cur.Used[seat];
        public int Reserved(int seat) => cur.Reserved[seat];
        public ViewHall Hall(int seat) => cur.Halls[seat];
        public int UnitCount => cur.UnitCount;
        public int BuildingCount => cur.BuildingCount;
        public ViewBuilding Building(int index) => cur.Buildings[index];
        public IReadOnlyList<ViewEvent> Events => events;
        public bool Supports(int orderKind, string extra = "") => QuantumCapabilities.Supports(orderKind, extra);
        public int[] Visibility => null; // AI-240 (fog) is not in the world yet: no grid, the presentation shows everything
        public bool SmoothedPositions => true;

        public ViewUnit Unit(int index)
        {
            var u = cur.Units[index]; int p = index < prevIndex.Length ? prevIndex[index] : -1;
            if (p < 0 || p >= prev.UnitCount) return u;
            var o = prev.Units[p]; int dx = u.X - o.X, dy = u.Y - o.Y;
            if (dx > 1 || dx < -1 || dy > 1 || dy < -1) return u;
            u.Fx = o.X + dx * alpha; u.Fy = o.Y + dy * alpha;
            return u;
        }
    }
}
