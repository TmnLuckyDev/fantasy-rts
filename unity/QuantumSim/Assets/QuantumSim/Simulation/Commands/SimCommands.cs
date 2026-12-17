// AI-236 (Q-21, Q-22): the one place where a player or computer order enters the sim (the Quantum twin of FirstMatchCommands.Apply).
// Order of checks, all deterministic and identical on every client: seat, kind, id count, ownership (a live id of another seat rejects the whole command),
// then the rule. Ids that no longer exist (dead or never created) are not foreign: they are left to the rule, which skips them (group) or rejects (single),
// as the oracle does when a selection holds a unit that died before the command reached the tick.
// Rule bodies exist only for the spike slice (Move, Attack, Gather, Stop, Build Barracks); every other order is checked, then rejected with "not_yet"
// and counted. AI-237+ replace the "not_yet" branches one family at a time; the surface and the validation stay.
namespace Quantum
{
    using System;
    using Photon.Deterministic;

    public static unsafe class SimCommands
    {
        public const string Foreign = "foreign_id", NotYet = "not_yet", BadSeat = "bad_seat", BadKind = "bad_kind", NoId = "no_id", TooMany = "too_many_ids", BadCommand = "bad_command";

        // Entry for the computer system (no actor view at hand): builds its own sorted view of the frame.
        public static string Apply(Frame f, int seat, in SimOrder o)
        {
            SliceUnit** ptrs = stackalloc SliceUnit*[SliceSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[SliceSim.MaxActors];
            var a = new SliceSim.Actors { A = ptrs, E = ents };
            SliceSim.Collect(f, &a);
            return Apply(f, &a, seat, o);
        }

        // Returns "" when the rule accepted, else a stable reason code. `a` is the id-sorted actor view of the current frame (SliceSim.Collect).
        public static string Apply(Frame f, SliceSim.Actors* a, int seat, in SimOrder o)
        {
            if (seat < 0 || seat > 1) return Reject(f, seat, o, BadSeat, 0, f.Global->InvalidRejected++);
            if (o.Kind < 0 || o.Kind >= SimKind.Count) return Reject(f, seat, o, BadKind, 0, f.Global->InvalidRejected++);
            int n = o.Ids == null ? 0 : o.Ids.Length;
            if (n > OrderCommand.MaxIds) return Reject(f, seat, o, TooMany, 0, f.Global->InvalidRejected++);
            if (SimKind.NeedsIds(o.Kind) && n == 0) return Reject(f, seat, o, NoId, 0, f.Global->InvalidRejected++);
            for (int i = 0; i < n; i++)
            {
                var u = Find(a, o.Ids[i]);
                if (u != null && u->Team != seat) { f.Global->ForeignRejected++; return Reject(f, seat, o, Foreign, o.Ids[i], 0); }
            }
            string extra = o.Extra ?? "";
            switch (o.Kind)
            {
                case SimKind.Issue: { int op = Op(extra); return op < 0 ? Reject(f, seat, o, NotYet, 0, f.Global->NotYetRejected++) : SliceSim.Issue(f, a, seat, o.Ids[0], op, o.X, o.Y, o.Target); }
                case SimKind.IssueGroup:
                {
                    int op = Op(extra); if (op < 0) return Reject(f, seat, o, NotYet, 0, f.Global->NotYetRejected++);
                    string reason = "no_unit";
                    for (int i = 0; i < n; i++) if (SliceSim.Issue(f, a, seat, o.Ids[i], op, o.X, o.Y, o.Target) == "") reason = "";
                    return reason;
                }
                case SimKind.Build:
                    if (extra != "Barracks") return Reject(f, seat, o, NotYet, 0, f.Global->NotYetRejected++);
                    return SliceSim.TryBuild(f, a, seat, o.Ids[0], o.X, o.Y, out _);
                default: return Reject(f, seat, o, NotYet, 0, f.Global->NotYetRejected++);
            }
        }

        static int Op(string extra) => extra == "Move" ? SliceSim.Move : extra == "Attack" ? SliceSim.Attack : extra == "Gather" ? SliceSim.Gather : extra == "Stop" ? SliceSim.Stop : -1;

        // Binary search: the actor view is sorted by id.
        static SliceUnit* Find(SliceSim.Actors* a, int id)
        {
            int lo = 0, hi = a->N - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1, v = a->A[mid]->Id; if (v == id) return a->A[mid]; if (v < id) lo = mid + 1; else hi = mid - 1; }
            return null;
        }

        // `counted` only forces the counter increment to be evaluated by the caller expression; the event goes into the frame and the rolling hash.
        static string Reject(Frame f, int seat, in SimOrder o, string reason, int id, int counted)
        {
            var g = f.Global; int code = Code(reason);
            g->RejectTick = g->Tick; g->RejectSeat = seat; g->RejectKind = o.Kind; g->RejectReason = code; g->RejectId = id;
            unchecked
            {
                int h = g->RejectHash; h = (h ^ g->Tick) * 16777619; h = (h ^ seat) * 16777619; h = (h ^ o.Kind) * 16777619; h = (h ^ code) * 16777619; h = (h ^ id) * 16777619;
                g->RejectHash = h;
            }
            return reason;
        }

        // Stable integer for a reason text (FNV-1a over the characters).
        public static int Code(string reason)
        {
            unchecked { uint h = 2166136261; for (int i = 0; i < reason.Length; i++) h = (h ^ reason[i]) * 16777619; return (int)h; }
        }
    }
}
