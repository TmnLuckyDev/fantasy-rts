using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-369 worker economy QOL. Three rules, all integer-only and derived from saved fields (no new state, same save format):
    //  1. Auto-gather: a worker trained with no rally takes the Gather order of the resource (gold, wood, stone) that has the fewest
    //     workers on Gather. Ties: the lower squared distance from the spawn cell to that resource's deposit, then the lower deposit site id (y * 1024 + x).
    //     A resource whose deposits are all exhausted is skipped.
    //  2. Rally on a resource: a rally cell on a Mine, Forest or Quarry tile (or beside a Mine or Quarry; first-land: the seat deposit cell) means "gather" for a trained
    //     worker (it starts on that deposit). Every other unit just moves there; a cell that cannot be walked (the deposit itself) leaves a non-worker where it spawned.
    //  3. Split: the selected workers, ordered by id, are dealt to gold, wood, stone in that order up to the useful worker count of each
    //     (SplitUseful = 3 / 2 / 2, or the per-deposit worker limit when that is lower); workers beyond the sum go round-robin gold, wood, stone.
    //     A resource with every deposit exhausted is skipped. Each share is then a normal group Gather (standing cells, nearest worker first).
    public static class FirstMatchWorkers
    {
        public const string Split = "Split";
        // det-ok: fixed table of useful workers per resource, only read
        public static readonly int[] SplitUseful = { 3, 2, 2 };

        // The resource a rally cell means (0 gold, 1 wood, 2 stone) or -1; `target` is the tapped-deposit order target (Key + 1) or 0 for the seat deposit.
        public static int ResourceAt(MatchState s, int team, int x, int y, out int target)
        {
            target = 0;
            if (FirstMatchTerrain.Of(s) == null)
            {
                for (int r = 0; r < 3; r++) { FirstMatchSimulation.DepositFor(s, team, r, out int gx, out int gy); if (gx == x && gy == y) return r; }
                return -1;
            }
            int res = FirstMatchDeposits.TileResource(s, x, y);
            if (res >= 0) { target = FirstMatchDeposits.Key(x, y) + 1; return res; }
            int best = int.MaxValue, bx = 0, by = 0; res = -1;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int r = FirstMatchDeposits.TileResource(s, x + dx, y + dy), d = dx * dx + dy * dy;
                if ((r != 0 && r != 2) || d >= best) continue;
                best = d; res = r; bx = x + dx; by = y + dy;
            }
            if (res >= 0) target = FirstMatchDeposits.Key(bx, by) + 1;
            return res;
        }

        // Rally on a resource: the trained worker gathers it. Returns false for any other rally or unit.
        public static bool GatherRally(MatchState s, MatchUnit trained, int x, int y)
        {
            if (!FirstMatchSimulation.IsWorker(trained)) return false;
            int r = ResourceAt(s, trained.team, x, y, out int target); if (r < 0) return false;
            trained.order = "Gather"; trained.resource = r; trained.work = 0; trained.cooldown = target; return true;
        }

        // AI-380 builder resume: a worker that finishes a building goes back to the gather job it had; with none it takes AutoGather.
        // `hero` is unused on units (it is a Hall queue field), so a player-side Build order stores NoJob in it when the worker was not gathering.
        // Other Build assignments (the computer) leave it 0 and keep the old rule: the worker goes back to Gather with its resource.
        public const int NoJob = 2;
        public static void MarkBuilder(MatchUnit u) { if (u.order != "Build") u.hero = u.order == "Gather" ? 0 : NoJob; }
        public static void FinishBuild(MatchState s, MatchUnit u)
        {
            bool had = u.hero != NoJob; u.hero = 0;
            if (had) { u.order = "Gather"; return; }
            u.order = "Idle"; u.work = 0; AutoGather(s, u);
        }

        public static void AutoGather(MatchState s, MatchUnit u)
        {
            int best = -1, bestCount = 0, bestDist = 0, bestSite = 0;
            for (int r = 0; r < 3; r++)
            {
                int count = 0; foreach (var w in s.units) if (w != u && w.team == u.team && w.hp > 0 && w.order == "Gather" && w.resource == r && FirstMatchSimulation.IsWorker(w)) count++;
                FirstMatchSimulation.DepositFor(s, u.team, r, out int gx, out int gy);
                u.resource = r;
                if (FirstMatchDeposits.Limited(s, r) && !FirstMatchDeposits.Choose(s, u, out gx, out gy)) continue;
                int d = (u.x - gx) * (u.x - gx) + (u.y - gy) * (u.y - gy), site = FirstMatchDeposits.Key(gx, gy);
                if (best < 0 || count < bestCount || (count == bestCount && (d < bestDist || (d == bestDist && site < bestSite)))) { best = r; bestCount = count; bestDist = d; bestSite = site; }
            }
            u.resource = 0; if (best < 0) return;
            u.order = "Gather"; u.resource = best; u.work = 0; u.cooldown = 0;
        }

        // Group "Split": see the header. Returns "" when at least one share was accepted.
        public static string GroupSplit(MatchState s, List<MatchUnit> group, out string reason)
        {
            reason = "";
            foreach (var u in group) if (!FirstMatchSimulation.IsWorker(u)) { reason = FirstMatchSimulation.GroupNotWorker; return "Only Peasants and Peons can gather."; }
            var sorted = new List<MatchUnit>(group); sorted.Sort((a, b) => a.id.CompareTo(b.id));
            var shares = Share(sorted, r => FirstMatchDeposits.Limited(s, r) && !Reachable(s, sorted[0].team, r), r => Useful(s, r));
            string failNotice = ""; string failReason = ""; bool any = false;
            for (int r = 0; r < 3; r++)
            {
                if (shares[r].Count == 0) continue;
                string n = FirstMatchSimulation.GroupGather(s, shares[r], r, 0, out string why);
                if (n == "") any = true; else if (failNotice == "") { failNotice = n; failReason = why; }
            }
            if (any) return ""; reason = failReason; return failNotice;
        }

        static int Useful(MatchState s, int r) { int cap = SplitUseful[r], limit = FirstMatchDeposits.Limit(s, r); return limit > 0 ? System.Math.Min(cap, limit) : cap; }

        static bool Reachable(MatchState s, int team, int r)
        {
            var probe = new MatchUnit { team = team, resource = r }; return FirstMatchDeposits.Choose(s, probe, out _, out _);
        }

        // Pure dealing rule (also the fixture's reference): shares[r] are the workers for resource r.
        public static List<MatchUnit>[] Share(List<MatchUnit> sorted, System.Func<int, bool> skip, System.Func<int, int> useful)
        {
            var shares = new List<MatchUnit>[] { new List<MatchUnit>(), new List<MatchUnit>(), new List<MatchUnit>() };
            var sk = new[] { skip(0), skip(1), skip(2) }; if (sk[0] && sk[1] && sk[2]) return shares;
            int i = 0;
            for (int r = 0; r < 3; r++) { if (sk[r]) continue; for (int k = 0; k < useful(r) && i < sorted.Count; k++) shares[r].Add(sorted[i++]); }
            for (int r = 0; i < sorted.Count; r = (r + 1) % 3) if (!sk[r]) shares[r].Add(sorted[i++]);
            return shares;
        }
    }
}
