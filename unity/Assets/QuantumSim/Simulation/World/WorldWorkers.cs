namespace Quantum
{
    using System;
    using System.Collections.Generic;

    // AI-369: the Quantum mirror of FirstMatchWorkers (auto-gather at spawn, rally on a resource, Split). Same rules, same tie-breaks; see the oracle file for the prose.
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
            int best = int.MaxValue, bx = 0, by = 0; res = -1;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int r = nav.TileResource(x + dx, y + dy), d = dx * dx + dy * dy;
                    if ((r != 0 && r != 2) || d >= best) continue;
                    best = d; res = r; bx = x + dx; by = y + dy;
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

        // AI-380 builder resume (mirror of FirstMatchWorkers.MarkBuilder/FinishBuild): `Hero` is unused on units; NoJob marks a builder that was not gathering.
        public const int NoJob = 2;
        public static void MarkBuilder(WorldUnit* u) { if (u->Order != Build) u->Hero = u->Order == Gather ? 0 : NoJob; }
        public static void FinishBuild(Frame f, Actors* a, WorldUnit* u)
        {
            bool had = u->Hero != NoJob; u->Hero = 0;
            if (had) { u->Order = Gather; return; }
            u->Order = Idle; u->Work = 0; AutoGather(f, a, u);
        }

        public static void AutoGather(Frame f, Actors* a, WorldUnit* u)
        {
            var nav = Nav(f); int best = -1, bestCount = 0, bestDist = 0, bestSite = 0;
            for (int r = 0; r < 3; r++)
            {
                int count = 0;
                for (int i = 0; i < a->N; i++) { var w = a->A[i]; if (w != u && w->Team == u->Team && w->Hp > 0 && w->Order == Gather && w->Resource == r && w->Role == WorldRules.Worker) count++; }
                nav.DepositFor(u->Team, r, out int gx, out int gy);
                u->Resource = r;
                if (Limited(f, r) && !Choose(f, a, u, out gx, out gy)) continue;
                int d = (u->X - gx) * (u->X - gx) + (u->Y - gy) * (u->Y - gy), site = Key(gx, gy);
                if (best < 0 || count < bestCount || (count == bestCount && (d < bestDist || (d == bestDist && site < bestSite)))) { best = r; bestCount = count; bestDist = d; bestSite = site; }
            }
            u->Resource = 0; if (best < 0) return;
            u->Order = Gather; u->Resource = best; u->Work = 0; u->Cooldown = 0;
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
                int i = 0;
                for (int r = 0; r < 3; r++) { if (sk[r]) continue; for (int k = 0; k < useful[r] && i < sorted.Count; k++) shares[r].Add(sorted[i++]); }
                for (int r = 0; i < sorted.Count; r = (r + 1) % 3) if (!sk[r]) shares[r].Add(sorted[i++]);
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
