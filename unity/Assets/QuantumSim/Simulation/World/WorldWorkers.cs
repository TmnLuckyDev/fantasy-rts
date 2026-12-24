namespace Quantum
{
    using System;
    using System.Collections.Generic;

    // AI-369: the Quantum mirror of FirstMatchWorkers (rally on a resource, Split). Same rules, same tie-breaks; see the oracle file for the prose.
    public static unsafe partial class WorldSim
    {
        // det-ok: fixed table of useful workers per resource, only read
        static readonly int[] SplitUseful = { 3, 2, 2 };

        // The resource a rally cell means (0 gold, 1 wood, 2 stone) or -1; `target` is the tapped-deposit order target (Key + 1) or 0 for the seat deposit.
        public static int ResourceAt(Frame f, int team, int x, int y, out int target)
        {
            target = 0; var nav = Nav(f);
            if (!nav.Route)
            {
                for (int r = 0; r < 3; r++) { nav.DepositFor(team, r, out int gx, out int gy); if (gx == x && gy == y) return r; }
                return -1;
            }
            int res = nav.TileResource(x, y);
            if (res >= 0) { target = Key(x, y) + 1; return res; }
            int best = int.MaxValue, order = int.MaxValue, bx = 0, by = 0; res = -1;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int r = nav.TileResource(x + dx, y + dy), d = dx * dx + dy * dy;
                    if ((r != 0 && r != 2) || d > best) continue;
                    int o = SeatOrder(nav, team, x + dx, y + dy); if (d == best && o > order) continue; // AI-408
                    best = d; order = o; res = r; bx = x + dx; by = y + dy;
                }
            if (res >= 0) target = Key(bx, by) + 1;
            return res;
        }

        public static bool GatherRally(Frame f, WorldUnit* trained, int x, int y)
        {
            if (trained->Role != WorldRules.Worker) return false;
            int r = ResourceAt(f, trained->Team, x, y, out int target); if (r < 0) return false;
            trained->Order = Gather; trained->Resource = r; trained->Work = 0; trained->Cooldown = target; return true;
        }

        // AI-304: a player's builder stays idle. The computer seat's goes back to Gather (FirstMatchComputer.WorkerBuilt); its other worker rules come with the computer port (AI-247).
        public static void FinishBuild(Frame f, WorldUnit* u)
        {
            if (u->Team == 1 && f.Global->WComputerSeat1 != 0) { u->Order = Gather; return; }
            u->Order = Idle; u->Work = 0;
        }

        static string GroupSplit(Frame f, Actors* a, List<IntPtr> group)
        {
            foreach (var p in group) if (((WorldUnit*)p)->Role != WorldRules.Worker) return "not_worker";
            var sorted = new List<IntPtr>(group); sorted.Sort((p, q) => ((WorldUnit*)p)->Id.CompareTo(((WorldUnit*)q)->Id));
            int team = ((WorldUnit*)sorted[0])->Team;
            var sk = new bool[3]; var useful = new int[3];
            for (int r = 0; r < 3; r++)
            {
                var probe = default(WorldUnit); probe.Team = team; probe.Resource = r;
                sk[r] = Limited(f, r) && !Choose(f, a, &probe, out _, out _);
                int limit = Limit(f, r); useful[r] = limit > 0 ? Math.Min(SplitUseful[r], limit) : SplitUseful[r];
            }
            var shares = new List<IntPtr>[] { new List<IntPtr>(), new List<IntPtr>(), new List<IntPtr>() };
            if (!(sk[0] && sk[1] && sk[2]))
            {
                var want = new int[3]; int left = sorted.Count;
                for (int r = 0; r < 3; r++) if (!sk[r] && left > 0 && useful[r] > 0) { want[r] = 1; left--; } // AI-304: one each first
                for (int r = 0; r < 3; r++) { if (sk[r]) continue; int more = Math.Min(left, Math.Max(0, useful[r] - want[r])); want[r] += more; left -= more; }
                for (int r = 0; left > 0; r = (r + 1) % 3) if (!sk[r]) { want[r]++; left--; }
                int i = 0;
                for (int r = 0; r < 3; r++) for (int k = 0; k < want[r]; k++) shares[r].Add(sorted[i++]);
            }
            string fail = ""; bool any = false;
            for (int r = 0; r < 3; r++)
            {
                if (shares[r].Count == 0) continue;
                string n = GroupGather(f, a, shares[r], r, 0);
                if (n == "") any = true; else if (fail == "") fail = n;
            }
            return any ? "" : fail;
        }
    }
}
