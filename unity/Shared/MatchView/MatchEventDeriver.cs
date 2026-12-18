using System.Collections.Generic;

namespace AshAndIron.Game.View
{
    // AI-249: FX events from two consecutive tick snapshots. The same code serves the oracle adapter and the Quantum adapter, so the two produce the same events
    // whenever their snapshots agree. Neither the oracle nor the Quantum rules raise engine events today; deriving them keeps the rules untouched (no sim edit,
    // no rollback-cancelled events) and the Quantum adapter feeds it VERIFIED frames only, so an event is never shown and then taken back by a rollback.
    //   Shot  : a unit's cooldown went up (a strike or a launched arrow).      Hit  : a unit or structure lost hp and is still alive.
    //   Death : an id of the last snapshot is gone.                             ConstructionDone: a structure left the "Building" order.
    // A snapshot that is not exactly one tick after the previous one (first call, load, rollback, skipped ticks) only sets the baseline.
    public sealed class MatchEventDeriver
    {
        readonly ViewSnapshot prev = new ViewSnapshot();
        bool has;

        public void Reset() { has = false; }

        // Clears `into`, appends the events of prev -> cur in ascending id order (units, then buildings) and keeps cur as the new baseline.
        public void Observe(ViewSnapshot cur, List<ViewEvent> into)
        {
            into.Clear();
            if (has && cur.Tick == prev.Tick) return; // the same tick read again: nothing happened, baseline unchanged
            if (has && cur.Tick == prev.Tick + 1)
            {
                int tick = cur.Tick;
                int i = 0, j = 0;
                while (i < prev.UnitCount || j < cur.UnitCount)
                {
                    bool onlyPrev = j >= cur.UnitCount || (i < prev.UnitCount && prev.Units[i].Id < cur.Units[j].Id);
                    bool onlyCur = i >= prev.UnitCount || (j < cur.UnitCount && cur.Units[j].Id < prev.Units[i].Id);
                    if (onlyPrev) { var p = prev.Units[i++]; into.Add(new ViewEvent { Kind = ViewEventKind.Death, Tick = tick, Id = p.Id, Seat = p.Seat, X = p.X, Y = p.Y, Label = p.Kind }); continue; }
                    if (onlyCur) { j++; continue; }
                    var a = prev.Units[i++]; var b = cur.Units[j++];
                    if (b.Cooldown > a.Cooldown) into.Add(new ViewEvent { Kind = ViewEventKind.Shot, Tick = tick, Id = b.Id, Seat = b.Seat, X = b.X, Y = b.Y, Label = b.Kind });
                    if (b.Hp < a.Hp) into.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = tick, Id = b.Id, Seat = b.Seat, X = b.X, Y = b.Y, Amount = a.Hp - b.Hp, Label = b.Kind });
                }
                i = 0; j = 0;
                while (i < prev.BuildingCount || j < cur.BuildingCount)
                {
                    bool onlyPrev = j >= cur.BuildingCount || (i < prev.BuildingCount && prev.Buildings[i].Id < cur.Buildings[j].Id);
                    bool onlyCur = i >= prev.BuildingCount || (j < cur.BuildingCount && cur.Buildings[j].Id < prev.Buildings[i].Id);
                    if (onlyPrev) { var p = prev.Buildings[i++]; into.Add(new ViewEvent { Kind = ViewEventKind.Death, Tick = tick, Id = p.Id, Seat = p.Seat, X = p.X, Y = p.Y, Amount = 1, Label = p.Kind }); continue; }
                    if (onlyCur) { j++; continue; }
                    var a = prev.Buildings[i++]; var b = cur.Buildings[j++];
                    if (b.Hp < a.Hp) into.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = tick, Id = b.Id, Seat = b.Seat, X = b.X, Y = b.Y, Amount = a.Hp - b.Hp, Label = b.Kind });
                    if (a.Order == "Building" && b.Order != "Building") into.Add(new ViewEvent { Kind = ViewEventKind.ConstructionDone, Tick = tick, Id = b.Id, Seat = b.Seat, X = b.X, Y = b.Y, Label = b.Kind });
                }
                if (cur.RejectHash != prev.RejectHash)
                    into.Add(new ViewEvent { Kind = ViewEventKind.OrderRejected, Tick = tick, Id = cur.RejectId, Seat = cur.RejectSeat, Amount = cur.RejectKind, Label = "r" + cur.RejectCode.ToString("x8") });
            }
            prev.CopyFrom(cur); has = true;
        }
    }
}
