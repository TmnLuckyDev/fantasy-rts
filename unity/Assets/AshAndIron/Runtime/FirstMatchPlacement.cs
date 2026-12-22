using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum PlaceTap { Move, Confirm }

    // AI-075: presentation-only placement mode (ghost, confirm, cancel) and the building controls of the HUD. Nothing
    // here is serialized. Every rule decision is delegated to FirstMatchSimulation (PlacementError, TryBuild,
    // IssueGroup, CancelFoundation); a ghost never spends or changes anything.
    public sealed class FirstMatchPlacement
    {
        // AI-087 hook: which contents the build row shows. Placement beats a selected foundation, which beats a selected
        // worker; with none of them the row is the training row. Build buttons exist only while a worker is selected.
        public enum RowMode { Train, Build, Site, Placing }
        public static RowMode Mode(bool placing, bool foundationSelected, int workerCount) => placing ? RowMode.Placing : foundationSelected ? RowMode.Site : workerCount > 0 ? RowMode.Build : RowMode.Train;
        public static readonly string[] BuildKinds = { FirstMatchRaces.Barracks, FirstMatchRaces.Farm, FirstMatchTroops.Range };
        // AI-093 step 4: the build menu of a race (Human: BuildKinds; Orc: War Barracks, Boar Farm, Hunting Grounds).
        public static string[] BuildKindsOf(string race) => new[] { FirstMatchRaces.Kind(race, Role.Barracks), FirstMatchRaces.Kind(race, Role.Farm), FirstMatchRaces.Kind(race, Role.Range) };
        public static string ButtonLabel(string kind) => kind == FirstMatchTroops.Range ? "RANGE" : Label(kind);
        // The player's worker kind ("Peasant" / "Peon") for the notices.
        public static string WorkerName(MatchState s) => FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam), Role.Worker);

        public const string ConfirmLabel = "CONFIRM", CancelLabel = "CANCEL", ResumeLabel = "RESUME", SiteCancelLabel = "CANCEL";
        public string Kind = "";
        public int X, Y;
        public bool Set;
        public bool Active => Kind.Length > 0;

        public void Begin(string kind, int x, int y) { Kind = kind; X = x; Y = y; Set = false; }
        public void Cancel() { Kind = ""; Set = false; }
        public void MoveTo(int x, int y) { X = x; Y = y; Set = true; }

        // A tap on a new cell moves the ghost there. A tap on the cell the ghost already stands on (put there by a
        // tap or by the mouse pointer) confirms. Pans, pinches and HUD touches never reach here (FirstMatchGesture).
        public PlaceTap Tap(int x, int y)
        {
            if (Set && x == X && y == Y) return PlaceTap.Confirm;
            MoveTo(x, y);
            return PlaceTap.Move;
        }

        // Ghost validity: the placement rules (terrain, explored ground, clearance, no leak of fogged entities) and then
        // the cost. "" means the site is legal now. Unexplored ground is one uniform code whatever lies on it.
        public static string Check(MatchState s, string kind, int x, int y)
        {
            var reason = FirstMatchSimulation.PlacementError(s, kind, x, y);
            if (reason.Length > 0) return reason;
            return Affordability(s, kind);
        }

        public static string Affordability(MatchState s, string kind)
        {
            if (s.bank[1] < WoodCost(kind)) return FirstMatchSimulation.BuildWood;
            return s.bank[2] < StoneCost(kind) ? FirstMatchSimulation.BuildStone : "";
        }

        // AI-370: the status line over the card, short enough for the four hint slots and never over the ghost.
        public static string PlacementHint(string kind, int placed, string funds) =>
            "Placing " + kind + " · " + placed + " placed · " + (funds.Length > 0 ? funds : "tap map to place");

        public static int WoodCost(string kind) => FirstMatchTroops.BuildWood(kind);
        public static int StoneCost(string kind) => FirstMatchTroops.BuildStone(kind);
        public static string Label(string kind) => kind.ToUpperInvariant();

        public static string GhostNotice(string kind, string reason) => GhostNotice(null, kind, reason);
        // F-093-07: the rejection text names the player's race (a null state reads Human).
        public static string GhostNotice(MatchState s, string kind, string reason) =>
            reason.Length > 0 ? FirstMatchSimulation.PlacementNotice(reason, FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam)) : Label(kind) + " site is clear. Tap to place it.";

        // AI-123 wall line: before the first CONFIRM the preview is the one cell under the ghost; after it, the line from the start cell.
        public static WallPreview WallPreviewOf(MatchState s, int workerId, bool anchored, int ax, int ay, int x, int y) => FirstMatchWalls.Preview(s, FirstMatchRaces.PlayerTeam, workerId, anchored ? ax : x, anchored ? ay : y, x, y);
        // "" when at least one segment can be placed, else the last cell's reason code.
        public static string WallReason(WallPreview p) { if (p.Valid > 0) return ""; var r = ""; foreach (var c in p.Cells) if (c.Reason.Length > 0) r = c.Reason; return r.Length > 0 ? r : FirstMatchSimulation.BuildOutside; }
        public static string WallNotice(WallPreview p, bool anchored) =>
            p.Valid == 0 ? (p.Notice.Length > 0 ? p.Notice : "No wall segment fits here.")
            : (anchored ? "Wall line: " + p.Valid + " of " + p.Cells.Length + " segments, " + p.Stone + " stone. Tap the end again or CONFIRM to build." : "Wall start is clear. Tap again or CONFIRM, then pick the end.") + (p.Notice.Length > 0 && p.Valid < p.Cells.Length ? " " + p.Notice : "");

        public static string StartNotice(string kind) => FirstMatchWalls.IsWall(kind) ? "Tap the ground to place the WALL start, then CONFIRM. Then pick the end of the line and CONFIRM (" + StoneCost(kind) + " stone each)." :
            "Tap the ground to place the " + Label(kind) + " (" + WoodCost(kind) + " wood, " + StoneCost(kind) + " stone). Each tap builds one. STOP BUILDING ends it."; // AI-370: no confirm tap

        // Living own workers in the id list, sorted.
        public static int[] Workers(MatchState s, IEnumerable<int> ids)
        {
            var list = new List<int>();
            foreach (var id in ids) { var u = FirstMatchSimulation.Find(s, id); if (u != null && u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u)) list.Add(id); }
            list.Sort();
            return list.ToArray();
        }

        // The worker that builds: nearest to the site by straight line, ties lower id. -1 when none.
        public static int PickWorker(MatchState s, int[] workerIds, int x, int y)
        {
            int best = -1; long bd = long.MaxValue;
            foreach (var id in workerIds)
            {
                var u = FirstMatchSimulation.Find(s, id); if (u == null) continue;
                long d = (long)(u.x - x) * (u.x - x) + (long)(u.y - y) * (u.y - y);
                if (d < bd || (d == bd && id < best)) { bd = d; best = id; }
            }
            return best;
        }

        // Several Barracks. Training uses the selected Ready Barracks, else the Ready Barracks with the shortest queue
        // (ties lower id).
        public static MatchUnit TrainBarracks(MatchState s, int selectedSite)
        {
            var chosen = s.buildings.Find(b => b.id == selectedSite && IsReadyBarracks(b));
            if (chosen != null) return chosen;
            foreach (var b in s.buildings)
                if (IsReadyBarracks(b) && (chosen == null || b.queued < chosen.queued || (b.queued == chosen.queued && b.id < chosen.id))) chosen = b;
            return chosen;
        }

        // Queue cancel: the selected Barracks when it has a queue, else the Ready Barracks with the longest queue (ties lower id).
        public static MatchUnit CancelBarracks(MatchState s, int selectedSite)
        {
            var chosen = s.buildings.Find(b => b.id == selectedSite && IsReadyBarracks(b) && b.queued > 0);
            if (chosen != null) return chosen;
            foreach (var b in s.buildings)
                if (IsReadyBarracks(b) && b.queued > 0 && (chosen == null || b.queued > chosen.queued)) chosen = b;
            return chosen;
        }

        static bool IsReadyBarracks(MatchUnit b) => b.team == 0 && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == Role.Barracks && b.order == "Ready"; // AI-093 step 4: War Barracks too

        // An own Barracks or Farm (finished or a foundation) under a ground point, by straight line to its cell.
        public static MatchUnit OwnBuildingAt(MatchState s, float x, float y)
        {
            MatchUnit best = null; float bd = 1.1f;
            foreach (var b in s.buildings)
            {
                if (b.team != 0 || b.hp <= 0) continue;
                float d = Vector2.Distance(new Vector2(b.x, b.y), new Vector2(x, y));
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        public static bool IsFoundation(MatchUnit b) => b != null && b.team == 0 && b.hp > 0 && b.order == "Building";
        public static int Progress(MatchUnit b) => b.work * 100 / FirstMatchTroops.BuildTicks(b.kind);

        // RESUME needs a selected worker and a foundation with nobody building it.
        public static bool CanResume(MatchState s, MatchUnit site, int workerCount) => IsFoundation(site) && workerCount > 0 && !FirstMatchSimulation.HasBuilder(s, site);

        public static string SiteNotice(MatchState s, MatchUnit site, int workerCount)
        {
            string head = Label(site.kind) + " foundation " + Progress(site) + "%. ";
            if (FirstMatchSimulation.HasBuilder(s, site)) return head + "A builder is on it. CANCEL refunds the unbuilt share.";
            int queuedBy = WaitingBuilder(s, site.id);
            if (queuedBy > 0) return head + "Queued by worker #" + queuedBy + ".";
            return head + (workerCount > 0 ? "ASSIGN WORKER adds it to the worker's queue." : "ASSIGN WORKER sends the nearest idle worker.");
        }

        // AI-170c: queue mode. Pays and founds one more site for the worker and appends it to the worker's list (cap 8). The caller keeps `sites`
        // for the placement session; a rejection changes nothing.
        public static string QueueSite(MatchState s, int wid, string kind, int x, int y, List<int> sites, out string reason)
        {
            sites.RemoveAll(id => !s.buildings.Exists(b => b.id == id && b.team == 0 && b.hp > 0 && b.order == "Building"));
            if (sites.Count >= FirstMatchBuildQueue.MaxSites) { reason = FirstMatchBuildQueue.TooMany; return "A worker can queue at most 8 buildings."; }
            var text = FirstMatchSimulation.TryBuild(s, 0, wid, kind, x, y, out reason);
            if (text.Length > 0) return text;
            var site = s.buildings.FindLast(b => b.team == 0 && b.kind == kind && b.x == x && b.y == y && b.order == "Building");
            if (site == null) return "";
            sites.Add(site.id);
            return sites.Count > 1 ? FirstMatchBuildQueue.TryQueue(s, 0, wid, new List<int>(sites), out reason) : "";
        }

        // AI-223: the same two steps through the order queue: the Build command, then (from the second site on) QueueBuild in the same drain. `done` gets the last notice.
        public static void QueueSiteVia(FirstMatchCommandQueue q, MatchState s, int wid, string kind, int x, int y, List<int> sites, System.Action<string, string> done) => QueueSiteVia(new OracleCommandSink(q), s, wid, kind, x, y, sites, done); // AI-250a

        public static void QueueSiteVia(AshAndIron.Game.View.IMatchCommandSink q, MatchState s, int wid, string kind, int x, int y, List<int> sites, System.Action<string, string> done)
        {
            sites.RemoveAll(id => !s.buildings.Exists(b => b.id == id && b.team == 0 && b.hp > 0 && b.order == "Building"));
            if (sites.Count >= FirstMatchBuildQueue.MaxSites) { done("A worker can queue at most 8 buildings.", FirstMatchBuildQueue.TooMany); return; }
            q.Submit(FirstMatchOrders.Of(MatchCommandKind.Build, new[] { wid }, x, y, 0, kind), (text, reason) =>
            {
                if (text.Length > 0) { done(text, reason); return; }
                var site = s.buildings.FindLast(b => b.team == 0 && b.kind == kind && b.x == x && b.y == y && b.order == "Building");
                if (site == null) { done("", reason); return; }
                sites.Add(site.id);
                if (sites.Count > 1) { var ids = new List<int> { wid }; ids.AddRange(sites); q.Submit(FirstMatchOrders.Of(MatchCommandKind.QueueBuild, ids.ToArray()), done); } else done("", reason);
            });
        }

        public const string QueueFullNotice = "A worker can queue at most 8 buildings.";
        static readonly MatchCommandKind? AtomicBuild = Enum.TryParse<MatchCommandKind>("BuildQueued", out var kind) ? kind : (MatchCommandKind?)null;

        public static bool SupportsStickyBuild(IMatchView view, string kind) =>
            (AtomicBuild.HasValue && view.Supports((int)AtomicBuild.Value, kind)) ||
            (view is OracleMatchView && view.Supports((int)MatchCommandKind.Build, kind) && view.Supports((int)MatchCommandKind.QueueBuild));

        // The atomic command is advertised by backends that implement it. Older oracle builds can preserve the existing
        // active and waiting sites with two orders applied in the same drain. The asynchronous driver needs the atomic form.
        public static void BuildNextVia(IMatchCommandSink sink, IMatchView view, MatchState s, int worker, string kind, int x, int y, Action<string, string> done)
        {
            if (AtomicBuild.HasValue && view.Supports((int)AtomicBuild.Value, kind))
            {
                sink.Submit(FirstMatchOrders.Of(AtomicBuild.Value, new[] { worker }, x, y, 0, kind), done);
                return;
            }
            if (!SupportsStickyBuild(view, kind)) { done(FirstMatchViewBridge.NotAvailableNotice, "not_yet"); return; }
            QueueSiteVia(sink, s, worker, kind, x, y, WorkSites(s, worker), done);
        }

        public static MatchUnit ActiveSite(MatchState s, MatchUnit worker) => worker?.order == "Build" ? OpenSite(s, worker.work) : null;

        public static MatchUnit OpenSite(MatchState s, int id) => s.buildings.Find(b => b.id == id && IsFoundation(b));

        // Only the live queue is displayed. The rules prune stale entries at the end of the tick.
        public static List<int> WorkSites(MatchState s, int workerId)
        {
            var sites = new List<int>();
            var active = ActiveSite(s, FirstMatchSimulation.Find(s, workerId));
            if (active == null) return sites;
            sites.Add(active.id);
            var entry = s.buildQueue?.entries?.Find(e => e.worker == workerId && e.active == active.id);
            if (entry?.sites != null) foreach (int id in entry.sites) if (OpenSite(s, id) != null) sites.Add(id);
            return sites;
        }

        public static int WaitingBuilder(MatchState s, int id)
        {
            var entries = s.buildQueue?.entries;
            if (entries == null) return 0;
            foreach (var e in entries)
            {
                var worker = FirstMatchSimulation.Find(s, e.worker);
                if (worker != null && worker.team == 0 && worker.hp > 0 && worker.order == "Build" && worker.work == e.active && e.sites.Contains(id)) return e.worker;
            }
            return 0;
        }

        public static string BuilderLine(MatchState s, MatchUnit worker)
        {
            if (worker == null || worker.team != 0 || worker.hp <= 0 || !FirstMatchSimulation.IsWorker(worker)) return "";
            var site = ActiveSite(s, worker);
            if (site == null) return worker.order == "Idle" ? "IDLE" : "";
            int waiting = WorkSites(s, worker.id).Count - 1;
            return "Building " + site.kind + (waiting > 0 ? " - " + waiting + " more" : "");
        }

        // The picked worker must be able to reach the new site and still have space in their queue. With no selection,
        // use the rule's path-distance idle-worker picker and preserve orders on workers already doing another job.
        public static int AssignBuilder(MatchState s, MatchUnit site, int[] selected, out string notice)
        {
            notice = "";
            if (selected.Length == 0)
            {
                var idle = FirstMatchBuildQueue.PickIdleBuilder(s, FirstMatchRaces.PlayerTeam, site.x, site.y, out _);
                if (idle != null) return idle.id;
                notice = "No idle worker can reach this foundation. Select a worker to assign it.";
                return 0;
            }
            int id = 0, distance = int.MaxValue;
            bool full = false;
            foreach (int workerId in selected)
            {
                var queue = WorkSites(s, workerId);
                if (queue.Contains(site.id)) return workerId;
                if (queue.Count >= FirstMatchBuildQueue.MaxSites) { full = true; continue; }
                var worker = FirstMatchSimulation.Find(s, workerId);
                int next = FirstMatchTerrain.Distance(s, worker.x, worker.y, site.x, site.y);
                if (next >= 0 && next < distance) { distance = next; id = workerId; }
            }
            if (id == 0) notice = full ? QueueFullNotice : "The selected worker cannot reach this foundation.";
            return id;
        }

        public static MatchCommand QueueOrder(int worker, List<int> sites)
        {
            var ids = new int[sites.Count + 1];
            ids[0] = worker;
            sites.CopyTo(ids, 1);
            return FirstMatchOrders.Of(MatchCommandKind.QueueBuild, ids);
        }

        public static string AssignedNotice(string worker, string kind, int waiting) => waiting <= 0
            ? worker + " will build " + kind + "."
            : (waiting == 1 ? worker + " will build " + kind + " next" : worker + " will build " + kind) + " (" + waiting + " in queue).";

        // HUD Gather for two or more workers: one IssueGroup call, accepted as a whole. `resource` 0 gold, 1 wood, 2 stone.
        public static string GatherGroup(MatchState s, int[] workerIds, int resource, out string reason, int target = 0) =>
            FirstMatchSimulation.IssueGroup(s, 0, workerIds, "Gather", resource, 0, out reason, target);

        // RESUME: the nearest selected worker takes the abandoned foundation. No second charge.
        public static string Resume(MatchState s, int[] workerIds, MatchUnit site, out string reason) =>
            FirstMatchSimulation.IssueGroup(s, 0, workerIds, "Build", site.x, site.y, out reason);
    }
}
