using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-170a: worker construction queues. A queued worker builds its first foundation now and the rest in list order
    // (Phaser assignWorkers: the further sites a worker is sent to after the current one). Cap 8 sites per worker; a site is
    // in one queue only. The block is versioned and stays version 0 (empty) until a queue is first made, so an unqueued match
    // plays exactly as before. The computer never writes it.
    [Serializable] public sealed class BuildQueueEntry { public int worker, active; public List<int> sites = new List<int>(); }

    [Serializable]
    public sealed class MatchBuildQueue
    {
        public int version;                                              // FirstMatchBuildQueue.Version = 1; 0 = missing or unused
        public List<BuildQueueEntry> entries = new List<BuildQueueEntry>(); // ascending worker id
    }

    public static class FirstMatchBuildQueue
    {
        public const int Version = 1, MaxSites = 8;
        public const string TooMany = "queue_too_many", Queued = "queue_site_queued";

        public static MatchBuildQueue Ensure(MatchState s)
        {
            var q = s.buildQueue;
            if (q == null || q.version != Version || q.entries == null) return s.buildQueue = new MatchBuildQueue { version = Version };
            return q;
        }

        // The sites still waiting behind the worker's active one (read-only).
        public static int Waiting(MatchState s, int workerId)
        {
            var q = s.buildQueue; if (q == null || q.entries == null) return 0;
            var e = q.entries.Find(v => v.worker == workerId); return e == null ? 0 : e.sites.Count;
        }

        static bool Open(MatchState s, int team, int id)
        {
            foreach (var b in s.buildings)
                if (b.id == id && b.team == team && b.hp > 0 && b.order == "Building") return true;
            return false;
        }

        // A sticky placement pays for its new foundation and appends it before the worker can step.
        public static string TryPlace(MatchState s, int team, int workerId, string kind, int x, int y, out string reason)
        {
            var worker = s.units.Find(u => u.id == workerId && u.team == team && u.hp > 0 && FirstMatchSimulation.IsWorker(u));
            if (worker == null || !FirstMatchCombat.CanAcceptGameplay(s.outcome))
                return FirstMatchSimulation.TryBuild(s, team, workerId, kind, x, y, out reason);

            var sites = new List<int>(MaxSites);
            int current = worker.order == "Build" && Open(s, team, worker.work) ? worker.work : 0;
            if (current != 0) sites.Add(current);
            var existing = s.buildQueue?.entries?.Find(e => e.worker == workerId);
            if (existing != null && (current == existing.active || (!Open(s, team, existing.active) &&
                (worker.order == "Idle" || worker.order == "Gather" || (worker.order == "Build" && worker.work == existing.active)))))
            {
                foreach (int id in existing.sites)
                {
                    if (!Open(s, team, id)) continue;
                    if (sites.Count == 0 && s.units.Exists(u => u.id != workerId && u.team == team && u.hp > 0 && u.order == "Build" && u.work == id)) continue;
                    sites.Add(id);
                }
            }
            if (sites.Count >= MaxSites) { reason = TooMany; return "A worker can queue at most 8 buildings."; }

            string notice = FirstMatchSimulation.TryBuild(s, team, workerId, kind, x, y, out reason);
            if (notice.Length == 0)
            {
                sites.Add(worker.work);
                SetQueue(s, worker, sites);
            }
            return notice;
        }

        // Assigns `siteIds` (in order) to one worker: the first becomes the active Build order, the rest wait. A rejection changes nothing.
        public static string TryQueue(MatchState s, int team, int workerId, List<int> siteIds, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = FirstMatchSimulation.GroupEnded; return "Match ended. Tap NEW to start another match."; }
            var w = s.units.Find(u => u.id == workerId && u.team == team && u.hp > 0);
            if (w == null || !FirstMatchSimulation.IsWorker(w)) { reason = FirstMatchSimulation.GroupNotWorker; return "Only Peasants and Peons can build."; }
            if (siteIds == null || siteIds.Count == 0) { reason = FirstMatchSimulation.GroupNoSite; return "Tap an unfinished building."; }
            if (siteIds.Count > MaxSites) { reason = TooMany; return "A worker can queue at most 8 buildings."; }
            var seen = new HashSet<int>();
            foreach (int id in siteIds)
            {
                if (!seen.Add(id) || !Open(s, team, id)) { reason = FirstMatchSimulation.GroupNoSite; return "Tap an unfinished building."; }
                var site = s.buildings.Find(b => b.id == id);
                if (s.units.Exists(u => u.hp > 0 && u.team == team && u.id != workerId && u.order == "Build" && u.work == id)) { reason = FirstMatchSimulation.GroupHasBuilder; return "That building already has a builder."; }
                if (s.buildQueue != null && s.buildQueue.entries != null && s.buildQueue.entries.Exists(e => e.worker != workerId && (e.active == id || e.sites.Contains(id)))) { reason = Queued; return "That building is in another worker's queue."; }
                if (FirstMatchTerrain.Distance(s, w.x, w.y, site.x, site.y) < 0 && id == siteIds[0]) { reason = FirstMatchSimulation.GroupUnreachable; return "The builder cannot reach that site."; }
            }
            SetQueue(s, w, siteIds);
            return "";
        }

        static void SetQueue(MatchState s, MatchUnit worker, List<int> siteIds)
        {
            var q = Ensure(s);
            q.entries.RemoveAll(e => e.worker == worker.id);
            var entry = new BuildQueueEntry { worker = worker.id, active = siteIds[0] };
            for (int i = 1; i < siteIds.Count; i++) entry.sites.Add(siteIds[i]);
            q.entries.Add(entry); q.entries.Sort((a, b) => a.worker.CompareTo(b.worker));
            worker.order = "Build"; worker.work = entry.active;
            FirstMatchSimulation.ClearHold(worker);
        }

        public const string NoIdleWorker = "no_idle_worker";

        // AI-170b: the nearest Idle worker of `team` by path distance to (x, y), ties lower id; null with reason no_idle_worker.
        // A gathering, building or repairing worker is not idle. Called by the player path only, never by the computer.
        public static MatchUnit PickIdleBuilder(MatchState s, int team, int x, int y, out string reason)
        {
            reason = ""; MatchUnit best = null; int bd = int.MaxValue;
            foreach (var u in s.units)
            {
                if (u.hp <= 0 || u.team != team || u.order != "Idle" || !FirstMatchSimulation.IsWorker(u)) continue;
                int d = FirstMatchTerrain.Distance(s, u.x, u.y, x, y);
                if (d < 0) continue;
                if (d < bd || (d == bd && u.id < best.id)) { bd = d; best = u; }
            }
            if (best == null) reason = NoIdleWorker;
            return best;
        }

        // End of every step: moves each queued worker on when its active site is complete, cancelled or destroyed.
        public static void Advance(MatchState s)
        {
            var q = s.buildQueue; if (q == null || q.version != Version || q.entries == null || q.entries.Count == 0) return;
            for (int i = q.entries.Count - 1; i >= 0; i--)
            {
                var e = q.entries[i];
                var u = FirstMatchSimulation.Find(s, e.worker);
                if (u == null || u.hp <= 0) { q.entries.RemoveAt(i); continue; }
                // AI-170b: a damaged block loses dead and foreign sites.
                for (int j = e.sites.Count - 1; j >= 0; j--)
                    if (!Open(s, u.team, e.sites[j])) e.sites.RemoveAt(j);
                if (Open(s, u.team, e.active)) { if (u.order != "Build" || u.work != e.active) q.entries.RemoveAt(i); continue; } // reassigned by the player: the queue ends
                if (u.order == "Build" && u.work != e.active) { q.entries.RemoveAt(i); continue; }
                if (u.order != "Idle" && u.order != "Gather" && u.order != "Build") { q.entries.RemoveAt(i); continue; } // the site ended but the worker got a new order
                int next = 0;
                while (e.sites.Count > 0 && next == 0)
                {
                    int id = e.sites[0]; e.sites.RemoveAt(0);
                    if (Open(s, u.team, id) && !HasOtherBuilder(s, u, id)) next = id;
                }
                if (next != 0) { e.active = next; u.order = "Build"; u.work = next; FirstMatchSimulation.ClearHold(u); }
                else { u.order = "Idle"; u.work = 0; u.targetX = u.x; u.targetY = u.y; u.walking = false; q.entries.RemoveAt(i); }
            }
        }

        static bool HasOtherBuilder(MatchState s, MatchUnit worker, int site)
        {
            foreach (var v in s.units)
                if (v.hp > 0 && v.team == worker.team && v.id != worker.id && v.order == "Build" && v.work == site)
                    return true;
            return false;
        }
    }
}
