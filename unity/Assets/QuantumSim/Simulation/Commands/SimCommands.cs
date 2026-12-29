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
            if (f.Global->WMode != 0)
            {
                WorldUnit** wp = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* we = stackalloc EntityRef[WorldSim.MaxActors];
                var w = new WorldSim.Actors { A = wp, E = we };
                WorldSim.Collect(f, &w);
                return Apply(f, null, &w, seat, o);
            }
            SliceUnit** ptrs = stackalloc SliceUnit*[SliceSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[SliceSim.MaxActors];
            var a = new SliceSim.Actors { A = ptrs, E = ents };
            SliceSim.Collect(f, &a);
            return Apply(f, &a, seat, o);
        }

        // Slice mode (AI-236 behaviour unchanged).
        public static string Apply(Frame f, SliceSim.Actors* a, int seat, in SimOrder o) => Apply(f, a, null, seat, o);

        // Returns "" when the rule accepted, else a stable reason code. Exactly one of `a` (the spike slice) and `w` (the AI-237 world) is the id-sorted actor view of the frame.
        public static string Apply(Frame f, SliceSim.Actors* a, WorldSim.Actors* w, int seat, in SimOrder o)
        {
            if (seat < 0 || seat > 1) return Reject(f, seat, o, BadSeat, 0, f.Global->InvalidRejected++);
            if (o.Kind < 0 || o.Kind >= SimKind.Count) return Reject(f, seat, o, BadKind, 0, f.Global->InvalidRejected++);
            int n = o.Ids == null ? 0 : o.Ids.Length;
            if (n > OrderCommand.MaxIds) return Reject(f, seat, o, TooMany, 0, f.Global->InvalidRejected++);
            if (SimKind.NeedsIds(o.Kind) && n == 0) return Reject(f, seat, o, NoId, 0, f.Global->InvalidRejected++);
            for (int i = 0; i < n; i++)
            {
                int owner = w != null ? OwnerOf(w, o.Ids[i]) : OwnerOf(a, o.Ids[i]);
                if (owner >= 0 && owner != seat) { f.Global->ForeignRejected++; return Reject(f, seat, o, Foreign, o.Ids[i], 0); }
            }
            string extra = o.Extra ?? "";
            if (w != null) return ApplyWorld(f, w, seat, o, extra);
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

        // AI-237: the world rules. As the oracle, a command is refused once the match has an outcome, and a group with any missing, dead, foreign or Hall id is refused as a
        // whole (the oracle's "actor" rejection; the slice's "skip a dead id" convention does not apply). Families without a rule body yet are rejected "not_yet".
        static string ApplyWorld(Frame f, WorldSim.Actors* w, int seat, in SimOrder o, string extra)
        {
            if (f.Global->WOutcome != 0) return Reject(f, seat, o, "match_ended", 0, f.Global->InvalidRejected++);
            string reason;
            switch (o.Kind)
            {
                // AI-238: player construction and production families.
                case SimKind.Issue when extra == "Repair": reason = BuildRules.Repair(f, w, seat, new[] { o.Ids[0] }, o.Target); break;
                case SimKind.IssueGroup when extra == "Repair": reason = BuildRules.Repair(f, w, seat, o.Ids, o.Target); break;
                case SimKind.Build: reason = BuildRules.Place(f, w, seat, o.Ids[0], extra, o.X, o.Y); break;
                case SimKind.BuildQueued:
                    reason = BuildRules.PlaceQueued(f, w, seat, o.Ids[0], extra, o.X, o.Y);
                    return reason == "" ? "" : Reject(f, seat, o, reason, o.Ids[0], 0);
                case SimKind.BuildWallLine: reason = BuildRules.WallLine(f, w, seat, o.Ids[0], o.X, o.Y, o.X2, o.Y2); break;
                case SimKind.QueueBuild:
                    reason = BuildRules.QueueBuild(f, w, seat, o.Ids);
                    return reason == "" ? "" : Reject(f, seat, o, reason, o.Ids[0], 0);
                case SimKind.CancelFoundation:
                    reason = BuildRules.CancelFoundation(f, w, seat, o.Ids[0]);
                    return reason == "" ? "" : Reject(f, seat, o, reason, o.Ids[0], 0);
                case SimKind.Demolish: reason = BuildRules.Demolish(f, w, seat, o.Ids[0]); break;
                case SimKind.Dismiss: reason = BuildRules.Dismiss(f, w, seat, o.Ids); break;
                case SimKind.Train: reason = BuildRules.Train(f, w, seat, o.Ids[0], extra); break;
                case SimKind.CancelNewest: reason = BuildRules.CancelNewest(f, w, seat, o.Ids[0], false); break;
                case SimKind.KeepTraining: reason = BuildRules.Keep(f, w, seat, extra, o.Target != 0); break; // AI-502
                case SimKind.ScoutTrain: reason = BuildRules.ScoutTrain(f, w, seat); break;
                case SimKind.ScoutCancel: reason = BuildRules.CancelNewest(f, w, seat, 0, true); break;
                case SimKind.RallySet: reason = BuildRules.Rally(f, w, seat, o.Ids[0], o.X, o.Y, false); break;
                case SimKind.RallyClear: reason = BuildRules.Rally(f, w, seat, o.Ids[0], 0, 0, true); break;
                // AI-242: fortification upgrades.
                case SimKind.UpgradeStructure: reason = StructureRules.Upgrade(f, w, seat, o.Ids[0]); break;
                case SimKind.UpgradeAll: reason = StructureRules.UpgradeAll(f, w, seat, o.Target); break;
                case SimKind.Issue: reason = WorldSim.Issue(f, w, seat, o.Ids[0], extra, o.X, o.Y, o.Target); break;
                case SimKind.IssueGroup: reason = WorldSim.IssueGroup(f, w, seat, o.Ids, extra, o.X, o.Y, o.Target); break;
                case SimKind.UpgradeHall: reason = WorldProgression.UpgradeHall(f, w, seat); break;
                case SimKind.Research: reason = WorldProgression.StartResearch(f, w, seat, o.Ids[0], extra); break;
                case SimKind.HeroCast:
                case SimKind.AbilityCast:
                    reason = WorldSim.CastAbility(f, w, seat, o.Ids[0], o.Kind == SimKind.HeroCast, o.X, o.Y);
                    return reason == "" ? "" : Reject(f, seat, o, reason, o.Ids[0], 0);
                // AI-301c: hero loadouts.
                case SimKind.LearnSkill:
                    reason = WorldSim.LearnSkill(f, seat, o.Target);
                    return reason == "" ? "" : Reject(f, seat, o, reason, o.Target, 0);
                case SimKind.SkillCast:
                    reason = WorldSim.CastSkill(f, w, seat, o.Ids[0], o.Target, o.X, o.Y);
                    return reason == "" ? "" : Reject(f, seat, o, reason, o.Ids[0], 0);
                // AI-270: only a bit here; the step decides, so both seats surrendering in one tick is a draw whatever the command order.
                case SimKind.Surrender: f.Global->WSurrender |= 1 << seat; return "";
                default: reason = WorldSim.NotYet; break;
            }
            return reason == WorldSim.NotYet ? Reject(f, seat, o, NotYet, 0, f.Global->NotYetRejected++) : reason;
        }

        // Team of a live entity id, or -1 when it does not exist (dead or never created).
        // AI-238: construction and dismissal commands mark removals until the world step sweeps them.
        static int OwnerOf(WorldSim.Actors* w, int id) { var u = WorldSim.Find(w, id); return u == null || u->Hp <= 0 ? -1 : u->Team; }
        static int OwnerOf(SliceSim.Actors* a, int id) { var u = Find(a, id); return u == null ? -1 : u->Team; }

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
