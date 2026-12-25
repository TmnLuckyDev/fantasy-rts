using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-369 worker economy QOL, all integer-only and derived from saved fields (no new state, same save format):
    //  1. AI-304: a trained worker and a finished builder of a player seat stay Idle. PlanIdle is the ALL IDLE TO WORK split (rule there).
    //  2. Rally on a resource: a rally cell on a Mine, Forest or Quarry tile (or beside a Mine or Quarry; first-land: the seat deposit cell) means "gather" for a trained
    //     worker (it starts on that deposit). Every other unit just moves there; a cell that cannot be walked (the deposit itself) leaves a non-worker where it spawned.
    //  3. Split: the selected workers, ordered by id, are dealt to gold, wood, stone. Every resource gets one worker first, then each fills up to
    //     its useful count (SplitUseful = 3 / 2 / 2, or the per-deposit worker limit when that is lower) in that order; workers beyond the sum go
    //     round-robin gold, wood, stone. The lowest ids take gold, the next wood, the last stone.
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
            int best = int.MaxValue, order = int.MaxValue, bx = 0, by = 0; res = -1;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int r = FirstMatchDeposits.TileResource(s, x + dx, y + dy), d = dx * dx + dy * dy;
                if ((r != 0 && r != 2) || d > best) continue;
                int o = FirstMatchSimulation.SeatOrder(s, team, x + dx, y + dy); if (d == best && o > order) continue; // AI-408
                best = d; order = o; res = r; bx = x + dx; by = y + dy;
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

        // AI-304: workers never gather by themselves (user decision 2026-12-20). ALL IDLE TO WORK plans one ordinary Gather order per idle worker.
        public const int GoldEnough = 400; // AI-441: below this somebody is always on gold when three or more idle workers are sent out
        public const int IdleLoad = 40; // what one worker already on a resource counts for, in the same units as the bank
        // det-ok: fixed table of the stock the next build or unit is likely to need (gold, wood, stone), only read
        public static readonly int[] IdleReserve = { 160, 120, 80 };

        public struct IdleOrder { public int Worker, Resource, Target; }

        // The idle split. Own state only: the bank, the own queues and foundations, the own workers.
        //   demand[r] = IdleReserve[r] + what is in production now (queued units' gold and wood, unfinished own foundations' wood and stone;
        //               it was just paid out of the bank, so it has to be earned back)
        //   each idle worker, by ascending id, takes the resource with the highest demand[r] - bank[r] - IdleLoad * (own workers on r),
        //   ties gold, wood, stone, and then counts as a worker on r. A resource with every deposit exhausted is skipped.
        //   AI-441: with nobody on gold, less than GoldEnough in the bank and three or more idle workers, the first one takes gold.
        // The worker gathers at the deposit nearest its nearest own Hall or finished settlement (Target = tapped deposit, 0 = the seat deposit).
        // `queuedGold` / `queuedWood` carry queued training costs a view-fed state does not hold in its queues (Quantum).
        public static List<IdleOrder> PlanIdle(MatchState s, int team, int queuedGold = 0, int queuedWood = 0, int seat = -1)
        {
            var plan = new List<IdleOrder>(); var idle = new List<MatchUnit>(); var count = new int[3];
            foreach (var u in s.units)
            {
                if (u.hp <= 0 || u.team != team || !FirstMatchSimulation.IsWorker(u)) continue;
                if (u.order == "Idle" || u.order == "Stop") idle.Add(u);
                else if (u.order == "Gather" && u.resource >= 0 && u.resource < 3) count[u.resource]++;
            }
            if (idle.Count == 0) return plan;
            idle.Sort((a, b) => a.id.CompareTo(b.id));
            var demand = new[] { IdleReserve[0] + queuedGold, IdleReserve[1] + queuedWood, IdleReserve[2] };
            var bases = new List<MatchUnit>();
            foreach (var u in s.units) if (u.hp > 0 && u.team == team && FirstMatchSimulation.IsHeadquarters(u)) { bases.Add(u); AddQueued(s, u, demand); }
            foreach (var b in s.buildings)
            {
                if (b.hp <= 0 || b.team != team) continue;
                if (b.order == "Building") { demand[1] += FirstMatchTroops.BuildWood(b.kind); demand[2] += FirstMatchTroops.BuildStone(b.kind); continue; }
                AddQueued(s, b, demand);
                if (b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Settlement) bases.Add(b);
            }
            bases.Sort((a, b) => a.id.CompareTo(b.id));
            var skip = new bool[3];
            for (int r = 0; r < 3; r++) skip[r] = FirstMatchDeposits.Limited(s, r) && !Reachable(s, team, r);
            // AI-446, AI-078: a mine, quarry or forest the seat has not explored is not a choice (`seat`: the corner, for an online second seat)
            if (seat < 0) seat = team;
            for (int r = 0; r < 3; r++) if (!skip[r] && bases.Count > 0) skip[r] = !KnownLeft(s, team, seat, r, bases);
            bool needGold = idle.Count >= 3 && count[0] == 0 && !skip[0] && s.bank[team * 3] < GoldEnough;
            foreach (var u in idle)
            {
                int best = -1, bestScore = 0;
                if (needGold) { best = 0; needGold = false; }
                else for (int r = 0; r < 3; r++)
                {
                    int score = demand[r] - s.bank[team * 3 + r] - IdleLoad * count[r];
                    if (!skip[r] && (best < 0 || score > bestScore)) { best = r; bestScore = score; }
                }
                if (best < 0) break;
                count[best]++;
                plan.Add(new IdleOrder { Worker = u.id, Resource = best, Target = DepositNear(s, team, seat, best, Nearest(bases, u)) });
            }
            return plan;
        }

        // The toast of ALL IDLE TO WORK and SPLIT: "4 workers: 2 gold, 1 wood, 1 stone" (resources with no worker are left out).
        public static string SplitText(int gold, int wood, int stone)
        {
            int total = gold + wood + stone; var parts = new List<string>(3);
            if (gold > 0) parts.Add(gold + " gold");
            if (wood > 0) parts.Add(wood + " wood");
            if (stone > 0) parts.Add(stone + " stone");
            return total + (total == 1 ? " worker: " : " workers: ") + string.Join(", ", parts);
        }

        // The ordinary Gather orders of a plan, one per (resource, deposit): a group order for two or more workers, else a single order.
        public static MatchCommand[] IdleOrders(List<IdleOrder> plan, out List<(int resource, int[] ids)> groups)
        {
            var cmds = new List<MatchCommand>(); groups = new List<(int, int[])>(); var done = new bool[plan.Count];
            for (int i = 0; i < plan.Count; i++)
            {
                if (done[i]) continue;
                var ids = new List<int>(); int r = plan[i].Resource, target = plan[i].Target;
                for (int j = i; j < plan.Count; j++) if (!done[j] && plan[j].Resource == r && plan[j].Target == target) { done[j] = true; ids.Add(plan[j].Worker); }
                groups.Add((r, ids.ToArray()));
                cmds.Add(new MatchCommand(0, 0, ids.Count > 1 ? MatchCommandKind.IssueGroup : MatchCommandKind.Issue, ids.ToArray(), r, 0, target, "Gather", 0, 0));
            }
            return cmds.ToArray();
        }

        static void AddQueued(MatchState s, MatchUnit producer, int[] demand)
        {
            for (int i = 0; i < producer.queued; i++)
            {
                string kind = FirstMatchTroops.KindAt(s, producer, i);
                demand[0] += FirstMatchTroops.GoldCost(kind); demand[1] += FirstMatchTroops.UnitWood(kind);
            }
        }

        static MatchUnit Nearest(List<MatchUnit> bases, MatchUnit u)
        {
            MatchUnit best = null; int bd = int.MaxValue;
            foreach (var b in bases) { int d = (u.x - b.x) * (u.x - b.x) + (u.y - b.y) * (u.y - b.y); if (d < bd) { bd = d; best = b; } }
            return best;
        }

        // The order target (Key + 1) of the known, unexhausted deposit with a walkable neighbour nearest `from` (ties: SeatOrder, AI-408); 0 without one.
        static int DepositNear(MatchState s, int team, int seat, int resource, MatchUnit from)
        {
            var terrain = FirstMatchTerrain.Of(s); if (terrain == null || from == null) return 0;
            int best = int.MaxValue, order = int.MaxValue, target = 0;
            for (int y = 0; y < terrain.Height; y++)
            for (int x = 0; x < terrain.Width; x++)
            {
                int d = (x - from.x) * (x - from.x) + (y - from.y) * (y - from.y);
                if (d > best || FirstMatchDeposits.TileResource(s, x, y) != resource || FirstMatchDeposits.Exhausted(s, resource, x, y) || !Knows(s, team, seat, x, y) || !Open(s, x, y)) continue;
                int o = FirstMatchSimulation.SeatOrder(s, team, x, y); if (d == best && o > order) continue;
                best = d; order = o; target = FirstMatchDeposits.Key(x, y) + 1;
            }
            return target;
        }

        // A deposit of the resource with stock left that the seat has explored: its own start one, or one KnownDeposit can name.
        static bool KnownLeft(MatchState s, int team, int seat, int resource, List<MatchUnit> bases)
        {
            FirstMatchSimulation.DepositFor(s, seat, resource, out int x, out int y);
            if (Knows(s, team, seat, x, y) && !FirstMatchDeposits.Exhausted(s, resource, x, y)) return true;
            foreach (var b in bases) if (DepositNear(s, team, seat, resource, b) != 0) return true;
            return false;
        }

        // The order target of the known deposit nearest `from`, or 0.
        public static int KnownDeposit(MatchState s, int team, int seat, int resource, MatchUnit from) => DepositNear(s, team, seat, resource, from);

        // AI-446 (coordinator 2026-12-24): each seat knows its start gold mine and quarry from the first frame, explored or not: the one
        // of the map data nearest that seat's start. Derived from map and seat, so it holds for old saves and after the Hall has fallen.
        public static bool StartDeposit(MatchState s, int seat, int resource, out int x, out int y)
        {
            x = y = 0; if (resource != 0 && resource != 2) return false;
            var map = FirstMatchTerrain.Of(s)?.Map;
            if (map == null) { x = resource == 0 ? (seat == 0 ? 2 : 33) : (seat == 0 ? 9 : 26); y = resource == 0 ? 9 : 18; return true; }
            int hx = seat == 0 ? map.HumanX : map.OrcX, hy = seat == 0 ? map.HumanY : map.OrcY, best = int.MaxValue;
            var want = resource == 0 ? ResourceKind.Gold : ResourceKind.Stone;
            for (int i = 0; i < map.DepositCount; i++)
            {
                var d = map.DepositAt(i); if (d.Resource != want) continue;
                int g = (d.X - hx) * (d.X - hx) + (d.Y - hy) * (d.Y - hy);
                if (g < best) { best = g; x = d.X; y = d.Y; }
            }
            return best != int.MaxValue;
        }

        // Explored by `team`, or one of the two start deposits of the map seat `seat`.
        public static bool Knows(MatchState s, int team, int seat, int x, int y)
        {
            if (FirstMatchTerrain.Fog(s, team, x, y) > 0) return true;
            foreach (int r in new[] { 0, 2 }) if (StartDeposit(s, seat, r, out int sx, out int sy) && sx == x && sy == y) return true;
            return false;
        }

        static bool Open(MatchState s, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++) if (FirstMatchTerrain.IsPassable(s, x + dx, y + dy)) return true;
            return false;
        }

        // Group "Split": see the header. Returns "" when at least one share was accepted.
        public static string GroupSplit(MatchState s, List<MatchUnit> group, out string reason)
        {
            reason = "";
            foreach (var u in group) if (!FirstMatchSimulation.IsWorker(u)) { reason = FirstMatchSimulation.GroupNotWorker; return "Only Peasants and Peons can gather."; }
            var sorted = new List<MatchUnit>(group); sorted.Sort((a, b) => a.id.CompareTo(b.id));
            var shares = Shares(s, sorted);
            string failNotice = ""; string failReason = ""; bool any = false;
            for (int r = 0; r < 3; r++)
            {
                if (shares[r].Count == 0) continue;
                string n = FirstMatchSimulation.GroupGather(s, shares[r], r, 0, out string why);
                if (n == "") any = true; else if (failNotice == "") { failNotice = n; failReason = why; }
            }
            if (any) return ""; reason = failReason; return failNotice;
        }

        static List<MatchUnit>[] Shares(MatchState s, List<MatchUnit> sorted) => Share(sorted, r => FirstMatchDeposits.Limited(s, r) && !Reachable(s, sorted[0].team, r), r => Useful(s, r));

        // AI-304: how many of the given workers SPLIT sends to gold, wood and stone (for the toast when the applied state is not at hand).
        public static int[] SplitCounts(MatchState s, int[] ids)
        {
            var list = new List<MatchUnit>(); foreach (int id in ids) { var u = FirstMatchSimulation.Find(s, id); if (u != null) list.Add(u); }
            if (list.Count == 0) return new int[3];
            list.Sort((a, b) => a.id.CompareTo(b.id));
            var shares = Shares(s, list); return new[] { shares[0].Count, shares[1].Count, shares[2].Count };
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
            var want = new int[3]; int left = sorted.Count;
            for (int r = 0; r < 3; r++) if (!sk[r] && left > 0 && useful(r) > 0) { want[r] = 1; left--; } // AI-304: one each before any resource gets a second
            for (int r = 0; r < 3; r++) { if (sk[r]) continue; int more = System.Math.Min(left, System.Math.Max(0, useful(r) - want[r])); want[r] += more; left -= more; }
            for (int r = 0; left > 0; r = (r + 1) % 3) if (!sk[r]) { want[r]++; left--; }
            int i = 0;
            for (int r = 0; r < 3; r++) for (int k = 0; k < want[r]; k++) shares[r].Add(sorted[i++]);
            return shares;
        }
    }
}
