namespace Quantum
{
    using System;
    using static Quantum.WorldRules;

    public static unsafe partial class BuildRules
    {
        const int MaxSites = 8, RepairTicks = 14, RepairHealth = 20;

        public static string PlaceQueued(Frame f, WorldSim.Actors* a, int team, int workerId, string kind, int x, int y)
        {
            Span<int> sites = stackalloc int[MaxSites];
            int count = 0;
            var worker = WorldSim.Find(a, workerId);
            if (IsWorker(worker, team))
            {
                int current = worker->Order == WorldSim.Build && IsOpen(WorldSim.Find(a, worker->Work), team) ? worker->Work : 0;
                if (current != 0) sites[count++] = current;
                var existing = State(f, a, workerId);
                if (existing != null && existing->ActiveSite != 0 && (current == existing->ActiveSite ||
                    (!IsOpen(WorldSim.Find(a, existing->ActiveSite), team) && (worker->Order == WorldSim.Idle ||
                    worker->Order == WorldSim.Gather || (worker->Order == WorldSim.Build && worker->Work == existing->ActiveSite)))))
                {
                    for (int i = 0; i < existing->WaitingSites; i++)
                    {
                        int id = existing->Sites[i];
                        if (!IsOpen(WorldSim.Find(a, id), team)) continue;
                        if (count == 0 && OtherOrdersSite(a, team, id, WorldSim.Build, workerId)) continue;
                        sites[count++] = id;
                    }
                }
            }
            if (count >= MaxSites) return "queue_too_many";

            string reason = PlaceFoundation(f, a, team, workerId, kind, x, y, out worker, out int site);
            if (reason == "")
            {
                sites[count++] = site;
                SetQueue(f, a, worker, sites.Slice(0, count));
            }
            return reason;
        }

        public static string QueueBuild(Frame f, WorldSim.Actors* a, int team, int[] ids)
        {
            int workerId = ids[0];
            var worker = WorldSim.Find(a, workerId);
            if (!IsWorker(worker, team)) return "not_worker";
            if (ids.Length == 1) return "no_foundation";
            if (ids.Length > MaxSites + 1) return "queue_too_many";

            for (int i = 1; i < ids.Length; i++)
            {
                var site = WorldSim.Find(a, ids[i]);
                if (!IsOpen(site, team)) return "no_foundation";
                for (int j = 1; j < i; j++) if (ids[i] == ids[j]) return "no_foundation";
                if (OtherOrdersSite(a, team, site->Id, WorldSim.Build, workerId)) return "has_builder";
                if (InOtherQueue(f, a, workerId, site->Id)) return "queue_site_queued";
                if (i == 1 && WorldSim.Nav(f).Distance(worker->X, worker->Y, site->X, site->Y) < 0) return "unreachable";
            }

            SetQueue(f, a, worker, new ReadOnlySpan<int>(ids, 1, ids.Length - 1));
            return "";
        }

        static void SetQueue(Frame f, WorldSim.Actors* a, WorldUnit* worker, ReadOnlySpan<int> sites)
        {
            var state = State(f, a, worker->Id, true);
            state->ActiveSite = sites[0];
            state->WaitingSites = sites.Length - 1;
            for (int i = 0; i < MaxSites - 1; i++) state->Sites[i] = i < state->WaitingSites ? sites[i + 1] : 0;
            SetBuild(worker, state->ActiveSite);
            WorldSim.BuildClearHold(f, worker);
        }

        static bool InOtherQueue(Frame f, WorldSim.Actors* a, int workerId, int siteId)
        {
            for (int i = 0; i < a->N; i++)
            {
                var worker = a->A[i];
                if (worker->Role != Worker || worker->Id == workerId) continue;
                var state = State(f, a, worker->Id);
                if (state == null || state->ActiveSite == 0) continue;
                if (state->ActiveSite == siteId) return true;
                for (int j = 0; j < state->WaitingSites; j++) if (state->Sites[j] == siteId) return true;
            }
            return false;
        }

        public static void AdvanceQueues(Frame f, WorldSim.Actors* a)
        {
            // The Oracle visits queue owners from newest id to oldest.
            for (int i = a->N - 1; i >= 0; i--)
            {
                var worker = a->A[i];
                if (worker->Hp <= 0 || worker->Role != Worker) continue;
                var state = State(f, a, worker->Id);
                if (state == null || state->ActiveSite == 0) continue;
                int active = state->ActiveSite;
                bool stillOpen = IsOpen(WorldSim.Find(a, active), worker->Team);
                bool stillAssigned = worker->Order == WorldSim.Build && worker->Work == active;
                if (stillOpen)
                {
                    if (stillAssigned) RemoveClosedSites(a, worker->Team, state);
                    else ClearSites(state);
                    continue;
                }
                if (!stillAssigned && worker->Order != WorldSim.Idle && worker->Order != WorldSim.Gather)
                {
                    ClearSites(state);
                    continue;
                }

                int next = 0, read = 0;
                while (read < state->WaitingSites && next == 0)
                {
                    int candidate = state->Sites[read++];
                    if (IsOpen(WorldSim.Find(a, candidate), worker->Team) &&
                        !OtherOrdersSite(a, worker->Team, candidate, WorldSim.Build, worker->Id)) next = candidate;
                }
                if (next == 0)
                {
                    SetIdle(worker);
                    ClearSites(state);
                    continue;
                }
                state->ActiveSite = next;
                for (int j = read; j < state->WaitingSites; j++) state->Sites[j - read] = state->Sites[j];
                state->WaitingSites -= read;
                RemoveClosedSites(a, worker->Team, state);
                int keepHero = worker->Hero; SetBuild(worker, next); worker->Hero = keepHero; // AI-380: the queue follow-up keeps the builder flag, like FirstMatchBuildQueue
                WorldSim.BuildClearHold(f, worker);
            }
        }

        static void ClearSites(WorldBuildState* state)
        {
            state->ActiveSite = 0;
            state->WaitingSites = 0;
            for (int i = 0; i < MaxSites - 1; i++) state->Sites[i] = 0;
        }

        static void RemoveClosedSites(WorldSim.Actors* a, int team, WorldBuildState* state)
        {
            int count = 0;
            for (int i = 0; i < state->WaitingSites; i++)
            {
                int id = state->Sites[i];
                if (IsOpen(WorldSim.Find(a, id), team)) state->Sites[count++] = id;
            }
            state->WaitingSites = count;
            for (int i = count; i < MaxSites - 1; i++) state->Sites[i] = 0;
        }

        public static string Repair(Frame f, WorldSim.Actors* a, int team, int[] ids, int target)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                for (int j = 0; j < i; j++) if (ids[j] == ids[i]) return "duplicate";
                if (!IsWorker(WorldSim.Find(a, ids[i]), team)) return "actor";
            }
            var site = WorldSim.Find(a, target);
            if (!Owned(site, team)) return "not_friendly";
            if (!IsStructure(site->Role)) return "not_building";
            if (site->Order == WorldSim.Building) return "foundation";
            if (site->Hp >= StructureRules.MaxHp(f, site)) return "full_hp"; // AI-242
            var shortage = RepairStockError(f, team, site->Role);
            if (shortage != "") return shortage;
            for (int i = 0; i < a->N; i++)
            {
                var worker = a->A[i];
                if (Owned(worker, team) && worker->Order == WorldSim.Repair && worker->Work == target &&
                    Array.IndexOf(ids, worker->Id) < 0) return "already_repairing";
            }
            var nearest = Nearest(f, a, ids, site);
            if (nearest == null) return "unreachable";
            nearest->Order = WorldSim.Repair;
            nearest->Work = target;
            nearest->Cooldown = 0;
            nearest->TargetX = site->X;
            nearest->TargetY = site->Y;
            WorldSim.BuildClearHold(f, nearest);
            return "";
        }

        static string RepairStockError(Frame f, int team, int role)
        {
            if (role != Wall && f.Global->Bank[team * 3 + Wood] < 1) return "need_wood";
            if (f.Global->Bank[team * 3 + Stone] < 1) return "need_stone";
            return "";
        }

        public static void RepairTick(Frame f, WorldSim.Actors* a, WorldUnit* worker)
        {
            var site = WorldSim.Find(a, worker->Work);
            if (!Owned(site, worker->Team) || site->Order == WorldSim.Building) { StopRepair(worker); return; }
            int maxHp = StructureRules.MaxHp(f, site); // AI-242
            if (site->Hp >= maxHp || RepairStockError(f, worker->Team, site->Role) != "")
            { StopRepair(worker); return; }

            int reach = site->Role == Headquarters ? 4 : 2;
            if (Distance2(worker, site) > reach)
            {
                worker->TargetX = site->X;
                worker->TargetY = site->Y;
                WorldSim.BuildWalk(f, a, worker);
                return;
            }
            if (++worker->Cooldown < RepairTicks) return;
            worker->Cooldown = 0;
            int bank = worker->Team * 3;
            if (site->Role != Wall) f.Global->Bank[bank + Wood]--;
            f.Global->Bank[bank + Stone]--;
            site->Hp = Math.Min(maxHp, site->Hp + StructureRules.RepairPulse(f, site, RepairHealth)); // AI-242
            if (site->Hp == maxHp) StopRepair(worker);
        }

        static void StopRepair(WorldUnit* worker)
        {
            worker->Order = WorldSim.Idle;
            worker->Work = 0;
            worker->Cooldown = 0;
        }
    }
}
