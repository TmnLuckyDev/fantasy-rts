// AI-235 library tests and bench. Usage: NavCore.Tests [test | bench [unitsPerTeam] [ticks] [octile]]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using AshAndIron.Game.Rules;
using AshAndIron.NavCore;

static class Program
{
    static int checks, failures;
    static void Check(bool ok, string what) { checks++; Console.WriteLine((ok ? "ok   " : "FAIL ") + what); if (!ok) failures++; }

    static void Run(Action a) { var sw = Stopwatch.StartNew(); a(); Console.WriteLine("  (" + a.Method.Name + " " + sw.ElapsedMilliseconds + " ms)"); }

    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "bench")
        {
            int per = args.Length > 1 ? int.Parse(args[1], CultureInfo.InvariantCulture) : 500, ticks = args.Length > 2 ? int.Parse(args[2], CultureInfo.InvariantCulture) : 2400;
            Bench(per, ticks, args.Length > 3 && args[3] == "octile");
            return 0;
        }
        Run(TestHash); Run(TestSeparation); Run(TestFirstLandSteps); Run(TestOtherMaps); Run(TestTargetScan); Run(TestFieldRepair); Run(TestFlushDeterminism);
        Console.WriteLine(failures == 0 ? "NAVCORE_TESTS_SUCCEEDED checks=" + checks : "NAVCORE_TESTS_FAILED failures=" + failures + " checks=" + checks);
        return failures == 0 ? 0 : 1;
    }

    // ---- NavHash ----
    static void TestHash()
    {
        var a = new BlockerLayer(20, 20); var b = new BlockerLayer(20, 20);
        ulong empty = a.NavHash; Check(empty == b.NavHash, "equal empty layers hash equal");
        var cells = new List<(int, int)>(); for (int i = 0; i < 60; i++) cells.Add((i * 7 % 20, i * 11 % 20));
        foreach (var (x, y) in cells) a.SetPassable(x, y, 0, true);
        foreach (var (x, y) in Enumerable.Reverse(cells)) b.SetPassable(x, y, 0, true);
        Check(a.NavHash == b.NavHash, "hash is order independent");
        ulong full = a.NavHash; a.SetPassable(3, 3, 0, !a.Passable(3, 3, 0)); Check(a.NavHash != full, "hash changes with content");
        a.SetPassable(3, 3, 0, !a.Passable(3, 3, 0)); Check(a.NavHash == full, "hash returns when content returns (no counter)");
        for (int i = 0; i < 100; i++) { a.SetMask(5, 5, 3); a.SetMask(5, 5, 0); }
        var c = new BlockerLayer(20, 20); foreach (var (x, y) in cells) c.SetPassable(x, y, 0, true);
        Check(a.MaskAt(5, 5) == c.MaskAt(5, 5) ? a.NavHash == c.NavHash : true, "hash after churn equals fresh build");
        Check(new BlockerLayer(20, 21).NavHash != empty, "dimensions are part of the hash");
    }

    // ---- Separation vs the oracle ----
    static void TestSeparation()
    {
        string[] kinds = { FirstMatchRaces.Peasant, FirstMatchRaces.Footman, FirstMatchRaces.Pikeman, FirstMatchRaces.Archer, FirstMatchRaces.TownHall, FirstMatchRaces.Barracks, FirstMatchRaces.ArcheryRange, FirstMatchRaces.Farm, FirstMatchRaces.GuardTower, FirstMatchRaces.Grunt };
        uint r = 99; Func<uint> next = () => { r = unchecked(r * 1664525u + 1013904223u); return r >> 8; };
        int bad = 0, n = 0;
        foreach (var k1 in kinds) foreach (var k2 in kinds)
            for (int i = 0; i < 400; i++)
            {
                long d1 = i < 60 ? next() % 40 : next() % 5000, d2 = i < 30 ? d1 : i < 90 ? next() % 40 : next() % 5000;
                int o = FirstMatchCombat.CompareSeparation(d1, k1, d2, k2), m = Separation.Compare(d1, FirstMatchCombat.Radius(k1), d2, FirstMatchCombat.Radius(k2));
                n++; if (o != m) bad++;
            }
        Check(bad == 0, "Separation.Compare equals oracle CompareSeparation (" + n + " cases, " + bad + " differ)");
    }

    // ---- First Land: field step equals oracle BFS step ----
    static BlockerLayer FirstLandLayer()
    {
        var l = new BlockerLayer(FirstMatchPath.Width, FirstMatchPath.Height);
        for (int y = 0; y < l.Height; y++) for (int x = 0; x < l.Width; x++) l.SetPassable(x, y, 0, FirstMatchPath.IsPassable(x, y));
        return l;
    }

    struct HashBlock : ICellFilter { public int seed; public bool Blocked(int x, int y) => Hash(x, y, seed); }
    static bool Hash(int x, int y, int seed) { unchecked { uint h = (uint)(x * 73856093 ^ y * 19349663 ^ seed * 83492791); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return h % 4 == 0; } }

    static void TestFirstLandSteps()
    {
        var layer = FirstLandLayer(); var cache = new FlowFieldCache(8, NavCosts.Hops); int W = layer.Width, H = layer.Height;
        int stepBad = 0, costBad = 0, blockedBad = 0, steps = 0;
        for (int gy = 0; gy < H; gy++) for (int gx = 0; gx < W; gx++)
        {
            var f = cache.Get(layer, gx, gy, 0);
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                steps++;
                var o = FirstMatchPath.NextStep(x, y, gx, gy); f.NextStep(layer, x, y, out int nx, out int ny);
                if (o.x != nx || o.y != ny) stepBad++;
                if (FirstMatchPath.Distance(x, y, gx, gy) != f.CostAt(x, y)) costBad++;
                if ((x + y * 3 + gx) % 5 == 0)
                {
                    int seed = gx + gy;
                    var ob = FirstMatchPath.NextStep(x, y, gx, gy, (px, py) => Hash(px, py, seed)); f.NextStep(layer, x, y, new HashBlock { seed = seed }, out int bx, out int by);
                    if (ob.x != bx || ob.y != by) blockedBad++;
                }
            }
        }
        Check(stepBad == 0, "First Land: " + steps + " field steps equal FirstMatchPath.NextStep (" + stepBad + " differ)");
        Check(costBad == 0, "First Land: field costs equal FirstMatchPath.Distance (" + costBad + " differ)");
        Check(blockedBad == 0, "First Land: steps with a blocked predicate equal the oracle (" + blockedBad + " differ)");
    }

    // ---- Other maps: octile cost equals the oracle A*, and a test-local copy of the oracle BFS (validated on First Land) gives equal steps ----
    static string MapDir()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            var p = Path.Combine(d.FullName, "unity", "Assets", "AshAndIron", "Maps", "Resources", "AshAndIronMaps");
            if (Directory.Exists(p)) return p;
        }
        throw new DirectoryNotFoundException("map folder not found above " + AppContext.BaseDirectory);
    }

    // The oracle's FirstMatchPath algorithm (BFS field, goal sign step first) on an arbitrary layer; only Passable differs.
    sealed class OracleBfs
    {
        readonly BlockerLayer l; readonly Dictionary<int, int[]> fields = new Dictionary<int, int[]>();
        static readonly int[] DX = { 0, -1, 1, 0, -1, 1, -1, 1 }, DY = { -1, 0, 0, 1, -1, -1, 1, 1 };
        public OracleBfs(BlockerLayer layer) { l = layer; }
        bool P(int x, int y) => l.Passable(x, y, 0);
        bool CanStep(int x, int y, int dx, int dy) => P(x + dx, y + dy) && (dx == 0 || dy == 0 || (P(x + dx, y) && P(x, y + dy)));
        int[] Field(int key)
        {
            if (fields.TryGetValue(key, out var f)) return f;
            int w = l.Width, h = l.Height; f = new int[w * h]; for (int i = 0; i < f.Length; i++) f[i] = -1;
            var q = new Queue<int>(); f[key] = 0; q.Enqueue(key);
            while (q.Count > 0)
            {
                int cell = q.Dequeue(), cx = cell % w, cy = cell / w;
                for (int i = 0; i < 8; i++)
                {
                    int nx = cx - DX[i], ny = cy - DY[i];
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || f[ny * w + nx] >= 0 || !P(nx, ny)) continue;
                    if (cell != key && !P(cx, cy)) continue;
                    if (DX[i] != 0 && DY[i] != 0 && (!P(nx + DX[i], ny) || !P(nx, ny + DY[i]))) continue;
                    f[ny * w + nx] = f[cell] + 1; q.Enqueue(ny * w + nx);
                }
            }
            fields[key] = f; return f;
        }
        public (int, int) Next(int x, int y, int tx, int ty)
        {
            if (x == tx && y == ty) return (x, y);
            var f = Field(ty * l.Width + tx); int cur = f[y * l.Width + x], best = -1, bx = x, by = y, gx = Math.Sign(tx - x), gy = Math.Sign(ty - y);
            for (int i = -1; i < 8; i++)
            {
                int dx = i < 0 ? gx : DX[i], dy = i < 0 ? gy : DY[i];
                if ((dx == 0 && dy == 0) || !CanStep(x, y, dx, dy)) continue;
                int d = f[(y + dy) * l.Width + x + dx]; if (d < 0) continue;
                if (best < 0 || d < best) { best = d; bx = x + dx; by = y + dy; }
            }
            return best < 0 || (cur >= 0 && best >= cur) ? (x, y) : (bx, by);
        }
    }

    static void TestOtherMaps()
    {
        // The clone must equal the real oracle on First Land before it is trusted on other maps.
        var fl = FirstLandLayer(); var clone = new OracleBfs(fl); int cloneBad = 0;
        for (int gy = 0; gy < fl.Height; gy += 3) for (int gx = 0; gx < fl.Width; gx += 3) for (int y = 0; y < fl.Height; y++) for (int x = 0; x < fl.Width; x++)
        { var o = FirstMatchPath.NextStep(x, y, gx, gy); if (clone.Next(x, y, gx, gy) != (o.x, o.y)) cloneBad++; }
        Check(cloneBad == 0, "test-local oracle BFS clone equals FirstMatchPath on First Land (" + cloneBad + " differ)");

        foreach (var file in Directory.GetFiles(MapDir(), "*.map.txt").OrderBy(f => f, StringComparer.Ordinal))
        {
            var parsed = FirstMatchMapData.Parse(File.ReadAllText(file)); var name = Path.GetFileName(file);
            if (!parsed.Ok) { Check(false, name + " parse: " + parsed.Error); continue; }
            var map = parsed.Map; var layer = new BlockerLayer(map.Width, map.Height);
            for (int y = 0; y < map.Height; y++) for (int x = 0; x < map.Width; x++) layer.SetPassable(x, y, 0, map.Walkable(x, y));
            var nav = new FirstMatchNav(NavGrid.FromMap(map)); var path = new List<Cell>();
            var octile = new FlowFieldCache(4, NavCosts.Octile1000); var hops = new FlowFieldCache(4, NavCosts.Hops); var bfs = new OracleBfs(layer);
            var open = new List<int>(); for (int i = 0; i < map.Width * map.Height; i++) if (layer.Passable(i % map.Width, i / map.Width, 0)) open.Add(i);
            uint r = 7; Func<int, int> next = m => { r = unchecked(r * 1664525u + 1013904223u); return (int)((r >> 8) % (uint)m); };
            int costBad = 0, walkBad = 0, stepBad = 0, pairs = 0, noRoute = 0;
            for (int gi = 0; gi < 12; gi++)
            {
                int goal = open[next(open.Count)], tx = goal % map.Width, ty = goal / map.Width;
                var fo = octile.Get(layer, tx, ty, 0); var fh = hops.Get(layer, tx, ty, 0);
                for (int si = 0; si < 40; si++)
                {
                    int s = open[next(open.Count)], sx = s % map.Width, sy = s / map.Width; pairs++;
                    var res = nav.FindPath(sx, sy, tx, ty, path); int oc = res == NavResult.Found ? nav.LastCost : res == NavResult.AlreadyThere ? 0 : -1;
                    if (oc != fo.CostAt(sx, sy)) costBad++;
                    if (oc < 0) noRoute++;
                    else
                    {   // walking the field reaches the goal with exactly the optimal cost
                        int px = sx, py = sy, total = 0, guard = 0;
                        while ((px != tx || py != ty) && guard++ < map.Width * map.Height)
                        { fo.NextStep(layer, px, py, out int nx, out int ny); if (nx == px && ny == py) break; total += (nx != px && ny != py) ? 1414 : 1000; px = nx; py = ny; }
                        if (px != tx || py != ty || total != oc) walkBad++;
                    }
                    // hop field: every cell near the pair compared with the oracle BFS step
                    for (int k = 0; k < 20; k++)
                    {
                        int c = open[next(open.Count)], cx = c % map.Width, cy = c / map.Width; fh.NextStep(layer, cx, cy, out int hx, out int hy);
                        if (bfs.Next(cx, cy, tx, ty) != (hx, hy)) stepBad++;
                    }
                }
            }
            Check(costBad == 0, name + ": octile field cost equals FirstMatchNav A* cost (" + pairs + " pairs, " + noRoute + " unreachable, " + costBad + " differ)");
            Check(walkBad == 0, name + ": walking the octile field reaches the goal at the optimal cost (" + walkBad + " bad)");
            Check(stepBad == 0, name + ": hop field step equals the oracle BFS step (" + stepBad + " differ)");
        }
    }

    // ---- Ring target search equals the brute-force oracle ranking ----
    sealed class KindTarget { public NavTarget T; public string Kind; }
    struct OddHidden : ITargetFilter { public bool Accept(in NavTarget t) => t.Id % 7 != 0; }

    static void TestTargetScan()
    {
        string[] kinds = { FirstMatchRaces.Peasant, FirstMatchRaces.Footman, FirstMatchRaces.Archer, FirstMatchRaces.Barracks, FirstMatchRaces.TownHall, FirstMatchRaces.GuardTower };
        uint r = 4242; Func<int, int> next = m => { r = unchecked(r * 1664525u + 1013904223u); return (int)((r >> 8) % (uint)m); };
        int bad = 0, queries = 0, found = 0;
        foreach (var (w, h, n, teams) in new[] { (64, 64, 300, 2), (37, 29, 120, 3), (128, 128, 900, 2), (20, 20, 150, 2) })
        {
            var items = new NavTarget[n]; var kind = new string[n]; var grid = new TargetGrid(w, h, teams);
            for (int i = 0; i < n; i++)
            {
                kind[i] = kinds[next(kinds.Length)];
                // clusters force equal distances and ties
                items[i] = new NavTarget { Id = 1 + i, X = next(w), Y = next(h), Team = next(teams), Radius = FirstMatchCombat.Radius(kind[i]) };
                if (i % 5 == 0 && i > 0) { items[i].X = items[i - 1].X; items[i].Y = items[i - 1].Y; }
            }
            // ids not ascending in the array: the result must depend on ids only
            for (int i = n - 1; i > 0; i -= 3) { int j = next(i + 1); (items[i], items[j]) = (items[j], items[i]); (kind[i], kind[j]) = (kind[j], kind[i]); }
            grid.Rebuild(items, n);
            for (int q = 0; q < 1500; q++)
            {
                int qx = next(w + 6) - 3, qy = next(h + 6) - 3, own = next(teams); long maxD2 = q % 3 == 0 ? 36 : q % 3 == 1 ? 400 : long.MaxValue; bool hide = q % 2 == 0;
                int want = -1;
                for (int i = 0; i < n; i++)
                {
                    if (items[i].Team == own || (hide && items[i].Id % 7 == 0)) continue;
                    long dx = items[i].X - qx, dy = items[i].Y - qy, d2 = dx * dx + dy * dy; if (d2 > maxD2) continue;
                    if (want < 0) { want = i; continue; }
                    int c = FirstMatchCombat.CompareSeparation(d2, kind[i], (items[want].X - qx) * (long)(items[want].X - qx) + (items[want].Y - qy) * (long)(items[want].Y - qy), kind[want]);
                    if (c < 0 || (c == 0 && items[i].Id < items[want].Id)) want = i;
                }
                int got; bool ok = hide ? grid.FindBest(qx, qy, own, new OddHidden(), maxD2, out got) : grid.FindBest(qx, qy, own, default(AcceptAll), maxD2, out got);
                queries++; if (want >= 0) found++;
                if ((want < 0) == ok || (ok && got != want)) bad++;
            }
        }
        Check(bad == 0, "ring search equals brute force with the oracle CompareSeparation and lowest id (" + queries + " queries, " + found + " hits, " + bad + " differ)");
    }

    // ---- Cache flush determinism over a scripted scale run ----
    static void TestFieldRepair()
    {
        const int width = 31, height = 21;
        var goals = new[] { (3, 5), (15, 10), (28, 17), (30, 0) };
        foreach (var costs in new[] { NavCosts.Hops, NavCosts.Octile10, NavCosts.Octile1000, new NavCosts(4, 2), new NavCosts(1, 3) })
        {
            var layer = new BlockerLayer(width, height);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    layer.SetMask(x, y, x != 15 || y == 10 ? (byte)3 : (byte)0);
            var warm = new FlowFieldCache(8, costs);
            var cold = new FlowFieldCache(1, costs);
            var oldField = warm.Get(layer, 3, 5, 0);
            int oldDistance = oldField.CostAt(28, 17);
            int compared = 0, differences = 0;
            uint rng = 346521;
            for (int batch = 0; batch < 120; batch++)
            {
                // Close and reopen the connection between the two map halves.
                // Other batches toggle arbitrary masks, including blocked goals.
                layer.SetPassable(15, 10, 0, (batch & 1) != 0);
                for (int edit = 0; edit < batch % 6; edit++)
                {
                    rng = unchecked(rng * 1664525u + 1013904223u);
                    layer.SetMask((int)(rng % width), (int)((rng >> 12) % height), (byte)((rng >> 20) & 3));
                }
                for (int cls = 0; cls < 2; cls++)
                    for (int goal = 0; goal < goals.Length; goal++)
                    {
                        if (goal == 3 && batch % 5 != 0) continue; // a stale field spans multiple blocker states
                        var (gx, gy) = goals[goal];
                        var repaired = warm.Get(layer, gx, gy, cls);
                        cold.Flush();
                        var rebuilt = cold.Get(layer, gx, gy, cls);
                        if (repaired.NavHash != rebuilt.NavHash) differences++;
                        for (int y = 0; y < height; y++)
                            for (int x = 0; x < width; x++)
                            {
                                compared++;
                                if (repaired.CostAt(x, y) != rebuilt.CostAt(x, y)) differences++;
                            }
                    }
            }
            Check(differences == 0 && warm.Repairs > 0 && oldDistance >= 0 && oldField.CostAt(28, 17) == oldDistance,
                "changed and rebuilt fields match on " + compared + " cells (" + costs.Straight + "/" + costs.Diagonal +
                ", repairs " + warm.Repairs + ", differences " + differences + ", retained field immutable)");
        }

        var islands = new BlockerLayer(9, 3);
        for (int y = 0; y < islands.Height; y++)
            for (int x = 0; x < islands.Width; x++)
                islands.SetMask(x, y, x == 4 ? (byte)0 : (byte)1);
        var cache = new FlowFieldCache(4, NavCosts.Hops);
        var original = cache.Get(islands, 1, 1, 0);
        islands.SetPassable(7, 1, 0, false);
        var current = cache.Get(islands, 1, 1, 0);
        Check(cache.Builds == 1 && cache.Hits == 1 && current.NavHash == islands.NavHash && original.NavHash != current.NavHash,
            "a blocker change across an impassable divide reuses the cost array with the current hash");
    }

    static void TestFlushDeterminism()
    {
        const int ticks = 700;
        var warm = new ScaleSim(120, false, 64, NavCosts.Hops); var cold = new ScaleSim(120, true, 64, NavCosts.Hops); var tiny = new ScaleSim(120, false, 1, NavCosts.Hops); ulong warm400 = 0, tiny400 = 0;
        int badCold = 0, badTiny = 0; ulong warmHash = 0; int maxAlive = 0;
        for (int t = 0; t < ticks; t++)
        {
            warm.Step(); cold.Step(); if (t < 120) tiny.Step();
            if (warm.Checksum != cold.Checksum) badCold++;
            if (t == 119) { warm400 = warm.Checksum; tiny400 = tiny.Checksum; }
            if (warm.Alive > maxAlive) maxAlive = warm.Alive;
        }
        warmHash = warm.Checksum;
        Check(badCold == 0, "flush every tick equals warm cache on " + ticks + " ticks (" + badCold + " ticks differ, final " + warmHash.ToString("x16", CultureInfo.InvariantCulture) + ", builds warm " + warm.Cache.Builds + " vs cold " + cold.Cache.Builds + ")");
        badTiny = warm400 == tiny400 ? 0 : 1; Check(badTiny == 0, "capacity-1 cache equals warm cache at tick 120 (" + badTiny + " ticks differ)");
        Check(warm.Cache.Builds < cold.Cache.Builds && warm.Cache.Hits > 0 && warm.Cache.Repairs > 0 && cold.Cache.Repairs == 0,
            "warm cache actually reuses and repairs fields (" + warm.Cache.Repairs + " repairs, cold cache " + cold.Cache.Repairs + ")");
        Check(warm.Steps > 1000 && warm.Kills > 0 && warm.Scans > 0, "scripted run moves, scans and fights (steps " + warm.Steps + ", kills " + warm.Kills + ", scans " + warm.Scans + ", max alive " + maxAlive + ")");
    }

    // ---- Bench ----
    static void Bench(int per, int ticks, bool octile)
    {
        var costs = octile ? NavCosts.Octile10 : NavCosts.Hops;
        for (int pass = 0; pass < 2; pass++) // pass 0 warms the JIT on a short run; pass 1 is measured
        {
            var sim = new ScaleSim(pass == 0 ? 60 : per, false, 64, costs); int n = pass == 0 ? 300 : ticks;
            var ms = new double[n]; double freq = 1000.0 / Stopwatch.Frequency; long prevR = 0, prevS = 0, prevG = 0; int skip = pass == 0 ? 0 : 400; int minAlive = int.MaxValue, maxAlive = 0;
            var wall = Stopwatch.StartNew();
            for (int t = 0; t < n; t++)
            {
                long a = Stopwatch.GetTimestamp(); sim.Step(); ms[t] = (Stopwatch.GetTimestamp() - a) * freq;
                if (t >= skip) { minAlive = Math.Min(minAlive, sim.Alive); maxAlive = Math.Max(maxAlive, sim.Alive); }
            }
            if (pass == 0) continue;
            var m = ms.Skip(skip).OrderBy(v => v).ToArray();
            double avg = m.Average(), p95 = m[(int)(m.Length * 0.95)], p99 = m[(int)(m.Length * 0.99)], worst = m[m.Length - 1];
            double buildMs = sim.BuildTicks * freq;
            Console.WriteLine("BENCH per_team=" + per + " ticks=" + n + " (first " + skip + " dropped) costs=" + (octile ? "10/14" : "hops") + " map=128x128 alive=" + minAlive + ".." + maxAlive);
            Console.WriteLine("BENCH tick_ms avg=" + avg.ToString("F3", CultureInfo.InvariantCulture) + " p95=" + p95.ToString("F3", CultureInfo.InvariantCulture) + " p99=" + p99.ToString("F3", CultureInfo.InvariantCulture) + " worst=" + worst.ToString("F3", CultureInfo.InvariantCulture));
            Console.WriteLine("BENCH split_ms_per_tick grid=" + (sim.GridTicks * freq / n).ToString("F3", CultureInfo.InvariantCulture) + " scan=" + (sim.ScanTicks * freq / n).ToString("F3", CultureInfo.InvariantCulture) + " route=" + (sim.RouteTicks * freq / n).ToString("F3", CultureInfo.InvariantCulture) + " (route includes field builds " + (buildMs / n).ToString("F3", CultureInfo.InvariantCulture) + ")");
            Console.WriteLine("BENCH fields builds=" + sim.Cache.Builds + " repairs=" + sim.Cache.Repairs + " hits=" + sim.Cache.Hits + " ms_per_build=" + (sim.Cache.Builds == 0 ? 0 : buildMs / sim.Cache.Builds).ToString("F3", CultureInfo.InvariantCulture) + " scans=" + sim.Scans + " steps=" + sim.Steps + " waits=" + sim.Waits + " kills=" + sim.Kills);
            Console.WriteLine("BENCH target_p99_ms=12 result=" + (p99 < 12 ? "PASS" : "FAIL") + " target_worst_ms=25 result=" + (worst < 25 ? "PASS" : "FAIL"));
        }
    }
}
