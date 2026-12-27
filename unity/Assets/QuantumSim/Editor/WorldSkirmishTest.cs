// AI-248a: gates of the Skirmish nav ruleset (AI-278 G-N3, G-N5 and the P3 invariants), headless in the editor (Mono, FrameEmulator, no session, no AppId).
//   -executeMethod AshAndIron.QuantumSpike.Editor.WorldSkirmishTest.Run [-skirmishPhase basic|golden|divergence|all] [-writeGolden 1] [-divergenceOrders 200]
//   -> AI248A_SKIRMISH_OK checks=N, plus AI248A_GOLDEN / AI248A_DIVERGENCE result lines
// basic: the flag is checksummed, groups above 81 are accepted, a 200-unit group ends legal and unshared, P3 invariants and flush-every-tick equality on the movement and combat scripts.
// golden: Quantum against Quantum under Skirmish, two runs (the second with the cache flushed every tick), per-50-tick checksums equal and equal to Parity/skirmish-*.golden.
// divergence: the same sampled orders under Oracle and Skirmish on the five file maps.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldSkirmishTest
    {
        static int checks;
        static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("check failed: " + what); }
        static string Arg(string name, string def) { var a = Environment.GetCommandLineArgs(); for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1]; return def; }
        static string ParityDir => Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity");
        static readonly string[] Scripts = { "p1-movement-first-land", "p1-movement-ashford", "p1-movement-pinewatch", "p1-combat-first-land", "p1-combat-ashford", "p1-combat-pinewatch" };

        public static void Run()
        {
            try
            {
                string phase = Arg("-skirmishPhase", "all");
                if (phase == "basic" || phase == "all") Basic();
                if (phase == "golden" || phase == "all") Golden();
                if (phase == "divergence" || phase == "all") Divergence();
                Debug.Log("AI248A_SKIRMISH_OK checks=" + checks); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("AI248A_SKIRMISH_FAILED " + e); EditorApplication.Exit(1); }
        }

        static RuntimeConfig Cfg(SimScript s, string ruleset) { var c = WorldParity.ConfigOf(s); c.WorldNavRuleset = ruleset; return c; }
        static SimScript Setup(string map, string spawns = "") => SimScript.Parse($"AIREPLAY 1\nsetup human orc normal nocomputer\nsettings {map} 500 180,110,60 0,0,0 0,0,0 0\nticks 100\nevery 10\n{spawns}");
        static string Text(string name) => File.ReadAllText(Path.Combine(ParityDir, name));

        // ---- basic -------------------------------------------------------------------------------------------------------------------
        static void Basic()
        {
            // the flag is part of the frame and its checksum; an unknown value plays Oracle
            ulong c0, c1;
            using (var e = WorldParity.Make(Setup("ashford-original"), Cfg(Setup("ashford-original"), "oracle"))) { e.Step(); Check(e.Frame.Global->WNavRuleset == 0, "oracle flag 0"); c0 = e.Frame.CalculateChecksum(); }
            using (var e = WorldParity.Make(Setup("ashford-original"), Cfg(Setup("ashford-original"), "skirmish"))) { e.Step(); Check(e.Frame.Global->WNavRuleset == 1, "skirmish flag 1"); c1 = e.Frame.CalculateChecksum(); }
            Check(c0 != c1, "the ruleset flag changes the frame checksum");
            using (var e = WorldParity.Make(Setup("ashford-original"), Cfg(Setup("ashford-original"), "bogus"))) Check(e.Frame.Global->WNavRuleset == 0, "unknown ruleset plays oracle");

            // AI-466: the walk home after a fight does not follow the goal of an older group order.
            var walk = Setup("ashford-original");
            using (var e = WorldParity.Make(walk, Cfg(walk, "skirmish")))
            {
                var f = e.Frame; var nav = WorldNav.Get(f.Global->WMap); nav.Base(0, out int bx, out int by); nav.Base(1, out int ex, out int ey);
                int sx = bx + Math.Sign(ex - bx) * 8, sy = by + Math.Sign(ey - by) * 8; for (int d = 9; d < 16 && !nav.Passable(sx, sy); d++)
                { sx = bx + Math.Sign(ex - bx) * d; sy = by + Math.Sign(ey - by) * d; }
                int gx = (bx + ex) / 2, gy = (by + ey) / 2; while (!nav.Passable(gx, gy)) gx++;
                int id = f.Global->NextId++; WorldSim.Spawn(f, id, 0, WorldRules.Blade, sx, sy);
                e.AddCommand(0, OrderCommand.Of(new SimOrder(SimKind.IssueGroup, new[] { id }, gx, gy, 0, "Move"))); e.Step();
                for (int i = 0; i < 60; i++) e.Step();
                var u = Unit(f, id); int from = Math.Max(Math.Abs(u->X - sx), Math.Abs(u->Y - sy)); Check(u->Order == WorldSim.Move && from > 2, "the group walker is on its way");
                u->Order = WorldSim.Idle; u->FightTarget = 9999; u->FightUntil = 0; u->FightHome = sy * 1024 + sx + 1; // a fight that has just ended, with the start as home
                for (int i = 0; i < 400; i++) e.Step();
                u = Unit(f, id);
                Debug.Log($"AI466_WALK_HOME from={from} end={u->X},{u->Y} home={sx},{sy} goal={gx},{gy} order={u->Order}");
                Check(u->X == sx && u->Y == sy && u->Order == WorldSim.Idle, "after a fight the soldier walks to its home, not towards the old group goal");
            }

            // a group above 81 is accepted, ends Idle, on legal cells, no two on one cell
            var big = Setup("twinmere-basin");
            using (var e = WorldParity.Make(big, Cfg(big, "skirmish")))
            {
                var f = e.Frame; var nav = WorldNav.Get(f.Global->WMap); nav.Base(0, out int bx, out int by); var ids = new List<int>(); int placed = 0;
                for (int d = 1; placed < 200 && d < 40; d++)
                    for (int y = by - d; y <= by + d && placed < 200; y++)
                        for (int x = bx - d; x <= bx + d && placed < 200; x++)
                            if (Math.Max(Math.Abs(x - bx), Math.Abs(y - by)) == d && nav.Passable(x, y)) { int id = f.Global->NextId++; WorldSim.Spawn(f, id, 0, WorldRules.Blade, x, y); ids.Add(id); placed++; }
                nav.Base(1, out int ex, out int ey); int gx = (bx + ex) / 2, gy = (by + ey) / 2; while (!nav.Passable(gx, gy)) gx++;
                int rej = f.Global->Rejected;
                e.AddCommand(0, OrderCommand.Of(new SimOrder(SimKind.IssueGroup, ids.ToArray(), gx, gy, 0, "Move"))); e.Step();
                Check(f.Global->Rejected == rej && Unit(f, ids[0])->Order == WorldSim.Move, "a 200-unit group Move is accepted under Skirmish (Oracle refuses above 81)");
                int t = 0; while (t++ < 4000 && Walking(f)) { e.Step(); NoOverlapOnBlocked(f, nav); }
                Check(!Walking(f), "the 200-unit group stops walking within 4000 ticks (took " + t + ")");
                var seen = new HashSet<int>(); int shared = 0, far = 0;
                foreach (var id in ids) { var u = Unit(f, id); Check(nav.Passable(u->X, u->Y) && u->Order == WorldSim.Idle, "unit idle on a legal cell"); if (!seen.Add(u->Y * 1024 + u->X)) shared++; if (Math.Max(Math.Abs(u->X - gx), Math.Abs(u->Y - gy)) > 40) far++; }
                Debug.Log($"AI248A_BIG_GROUP units=200 ticks={t} sharedCells={shared} farFromGoal={far}");
                Check(shared == 0, "no two settled units of the group share a cell");
                Check(far == 0, "every unit ends near the goal");
            }

            // AI-248b: soft cap 200 per order (the first 200 by (field cost, id) move, the rest keep their order and the frame counts them), and no unit ends in a passage cell
            using (var e = WorldParity.Make(big, Cfg(big, "skirmish")))
            {
                var f = e.Frame; var nav = WorldNav.Get(f.Global->WMap); nav.Base(0, out int bx, out int by); var ids = new List<int>(); int placed = 0;
                Check(f.Global->WNavGroupCap == 200, "the cap is a ruleset value, default 200");
                for (int d = 1; placed < 250 && d < 40; d++)
                    for (int y = by - d; y <= by + d && placed < 250; y++)
                        for (int x = bx - d; x <= bx + d && placed < 250; x++)
                            if (Math.Max(Math.Abs(x - bx), Math.Abs(y - by)) == d && nav.Passable(x, y)) { int id = f.Global->NextId++; WorldSim.Spawn(f, id, 0, WorldRules.Blade, x, y); ids.Add(id); placed++; }
                nav.Base(1, out int ex, out int ey); int gx = (bx + ex) / 2, gy = (by + ey) / 2; while (!nav.Passable(gx, gy)) gx++;
                e.AddCommand(0, OrderCommand.Of(new SimOrder(SimKind.IssueGroup, ids.ToArray(), gx, gy, 0, "Move"))); e.Step();
                int moving = 0; foreach (var id in ids) if (Unit(f, id)->Order == WorldSim.Move) moving++;
                Check(f.Global->WNavAccepted == 200 && f.Global->WNavDeclined == 50 && moving == 200, "250 selected: 200 accepted, 50 declined and counted, only 200 move (moving " + moving + ")");
            }
            var af = Setup("first-land"); // AI-248b: the passage cells exist on First Land only
            using (var e = WorldParity.Make(af, Cfg(af, "skirmish")))
            {
                var f = e.Frame; var nav = WorldNav.Get(f.Global->WMap); nav.Base(0, out int bx, out int by); var ids = new List<int>(); int placed = 0;
                for (int d = 1; placed < 40 && d < 20; d++)
                    for (int y = by - d; y <= by + d && placed < 40; y++)
                        for (int x = bx - d; x <= bx + d && placed < 40; x++)
                            if (Math.Max(Math.Abs(x - bx), Math.Abs(y - by)) == d && nav.Passable(x, y)) { int id = f.Global->NextId++; WorldSim.Spawn(f, id, 0, WorldRules.Blade, x, y); ids.Add(id); placed++; }
                e.AddCommand(0, OrderCommand.Of(new SimOrder(SimKind.IssueGroup, ids.ToArray(), 17, 12, 0, "Move"))); e.Step();
                int t = 0; while (t++ < 4000 && Walking(f)) e.Step();
                int inPass = 0; foreach (var id in ids) { var u = Unit(f, id); if ((u->X == 17 || u->X == 18) && u->Y >= 11 && u->Y <= 14) inPass++; }
                Debug.Log($"AI248B_PASSAGE units=40 ticks={t} endedInPassage={inPass}");
                Check(inPass == 0, "no settled unit stands in a passage cell");
            }

            // P3 invariants on the six scripts under Skirmish; two clients, the second with the cache flushed every tick, equal checksums each tick (first 700 ticks)
            foreach (var name in Scripts)
            {
                var s1 = SimScript.Parse(Text(name + ".replay")); var s2 = SimScript.Parse(Text(name + ".replay"));
                using (var A = WorldParity.Make(s1, Cfg(s1, "skirmish"))) using (var B = WorldParity.Make(s2, Cfg(s2, "skirmish")))
                {
                    var nav = WorldNav.Get(A.Frame.Global->WMap); var prev = new Dictionary<int, int>(); var dead = new HashSet<int>(); int alivePrev = int.MaxValue, moves = 0;
                    for (int t = 0; t < 700; t++)
                    {
                        s1.Feed(t, (seat, o) => A.AddCommand(seat, OrderCommand.Of(o))); s2.Feed(t, (seat, o) => B.AddCommand(seat, OrderCommand.Of(o)));
                        NavWorld.FlushEveryTick = false; A.Step(); NavWorld.FlushEveryTick = true; B.Step();
                        Check(A.Frame.CalculateChecksum() == B.Frame.CalculateChecksum(), name + ": Skirmish checksums equal at tick " + (t + 1));
                        int alive = 0; var it = A.Frame.Filter<WorldUnit>();
                        var now = new HashSet<int>();
                        while (it.NextUnsafe(out _, out var u))
                        {
                            alive++; now.Add(u->Id);
                            Check(nav.Passable(u->X, u->Y), name + ": a unit stands on a blocked cell");
                            Check(!dead.Contains(u->Id), name + ": a dead unit came back");
                            if (prev.TryGetValue(u->Id, out int p) && (p != u->Y * 1024 + u->X))
                            {
                                int px = p & 1023, py = p >> 10, dx = u->X - px, dy = u->Y - py; moves++;
                                Check(Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1 && nav.Passable(px + dx, py + dy) && (dx == 0 || dy == 0 || (nav.Passable(px + dx, py) && nav.Passable(px, py + dy))), name + ": a step failed CanStep");
                            }
                            prev[u->Id] = u->Y * 1024 + u->X;
                        }
                        foreach (var id in new List<int>(prev.Keys)) if (!now.Contains(id)) { dead.Add(id); prev.Remove(id); }
                        Check(alive <= alivePrev, name + ": the unit count never grows"); alivePrev = alive;
                    }
                    NavWorld.FlushEveryTick = false;
                    Check(A.Frame.Global->Accepted > 0 && moves > 0, name + ": orders accepted and units moved under Skirmish");
                }
            }
        }

        static WorldUnit* Unit(Frame f, int id) { var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Id == id) return u; return null; }
        static bool Walking(Frame f) { var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Order == WorldSim.Move || u->Order == WorldSim.Advance) return true; return false; }
        static void NoOverlapOnBlocked(Frame f, WorldNav nav) { var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) Check(nav.Passable(u->X, u->Y), "unit on a blocked cell"); }

        // ---- golden ------------------------------------------------------------------------------------------------------------------
        static void Golden()
        {
            bool write = Arg("-writeGolden", "0") == "1"; int equal = 0;
            foreach (var name in Scripts)
            {
                var s1 = SimScript.Parse(Text(name + ".replay")); var s2 = SimScript.Parse(Text(name + ".replay")); var sb = new StringBuilder();
                using (var A = WorldParity.Make(s1, Cfg(s1, "skirmish"))) using (var B = WorldParity.Make(s2, Cfg(s2, "skirmish")))
                {
                    for (int t = 0; t < 700; t++)
                    {
                        s1.Feed(t, (seat, o) => A.AddCommand(seat, OrderCommand.Of(o))); s2.Feed(t, (seat, o) => B.AddCommand(seat, OrderCommand.Of(o)));
                        NavWorld.FlushEveryTick = false; A.Step(); NavWorld.FlushEveryTick = true; B.Step();
                        ulong ca = A.Frame.CalculateChecksum(), cb = B.Frame.CalculateChecksum();
                        Check(ca == cb, name + ": golden run checksums equal (flushed second run) at tick " + (t + 1));
                        if ((t + 1) % 50 == 0) sb.Append(t + 1).Append(' ').Append(ca).Append('\n');
                    }
                    NavWorld.FlushEveryTick = false;
                }
                string path = Path.Combine(ParityDir, "skirmish-" + name.Substring(3) + ".golden");
                if (write || !File.Exists(path)) { File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false)); Debug.Log("AI248A_GOLDEN wrote " + path); }
                else Check(File.ReadAllText(path).Replace("\r", "") == sb.ToString(), name + ": checksums equal the committed golden file");
                equal++;
            }
            Debug.Log("AI248A_GOLDEN scripts=" + equal + " runs=2 flushed=1 checksumsEqual=1");
        }

        // ---- divergence --------------------------------------------------------------------------------------------------------------
        struct Result { public bool Accepted, Arrived; public int Ticks; public double Walked; }

        static Result RunOrder(FrameEmulator e, int size, int ax, int ay, int gx, int gy, List<int> startCells)
        {
            var f = e.Frame; var ids = new int[size]; var ents = new List<EntityRef>();
            for (int i = 0; i < size; i++) { ids[i] = f.Global->NextId++; ents.Add(WorldSim.Spawn(f, ids[i], 0, WorldRules.Worker, startCells[i] & 1023, startCells[i] >> 10)); }
            int rej = f.Global->Rejected; e.AddCommand(0, OrderCommand.Of(new SimOrder(SimKind.IssueGroup, ids, gx, gy, 0, "Move"))); e.Step();
            var r = new Result { Accepted = f.Global->Rejected == rej };
            if (r.Accepted)
            {
                var last = new int[size]; long moves = 0;
                for (int i = 0; i < size; i++) { var u0 = Unit(f, ids[i]); if (u0 == null) throw new Exception($"unit {ids[i]} missing after the order (cell {startCells[i] & 1023},{startCells[i] >> 10})"); last[i] = u0->Y * 1024 + u0->X; }
                int t = 1; for (; t < 2500 && Walking(f); t++)
                {
                    e.Step();
                    for (int i = 0; i < size; i++) { var u = Unit(f, ids[i]); if (u == null) throw new Exception($"unit {ids[i]} vanished at tick {t}"); int c = u->Y * 1024 + u->X; if (c != last[i]) { moves++; last[i] = c; } }
                }
                r.Arrived = !Walking(f); r.Ticks = t; r.Walked = moves / (double)size;
            }
            foreach (var en in ents) f.Destroy(en);
            return r;
        }

        static double Pct(List<double> v, double p) { if (v.Count == 0) return 0; var a = v.ToArray(); Array.Sort(a); return a[Math.Min(a.Length - 1, (int)(a.Length * p))]; }

        static void Divergence()
        {
            int orders = int.Parse(Arg("-divergenceOrders", "200")); var maps = new[] { "ashford-original", "ashford-expanded", "pinewatch-vale", "ironbreak-pass", "twinmere-basin" };
            var sizes = new[] { 1, 10, 60 }; bool allOk = true;
            foreach (var map in maps)
            {
                var script = Setup(map); using var eo = WorldParity.Make(script, Cfg(script, "oracle")); using var es = WorldParity.Make(script, Cfg(script, "skirmish"));
                foreach (var em in new[] { eo, es }) { var kill = new List<EntityRef>(); var kit = em.Frame.Filter<WorldUnit>(); while (kit.NextUnsafe(out var ke, out var ku)) if (ku->Team == 1 && ku->Role != WorldRules.Headquarters) kill.Add(ke); foreach (var ke in kill) em.Frame.Destroy(ke); } // seat 1 keeps only its Hall: nothing hunts the walkers
                eo.Step(); es.Step(); var nav = WorldNav.Get(eo.Frame.Global->WMap); int seed = 7919 + map.Length;
                var occupied = new HashSet<int>(); var it = eo.Frame.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) occupied.Add(u->Y * 1024 + u->X);
                var rel = new List<double>(); var relBySize = new Dictionary<int, List<double>> { { 1, new List<double>() }, { 10, new List<double>() }, { 60, new List<double>() } };
                var walk = new List<double>(); int refused = 0, oracleFail = 0, skirmishFail = 0, worse = 0, used = 0, tries = 0; var sw = System.Diagnostics.Stopwatch.StartNew();
                while (used < orders && tries++ < orders * 20)
                {
                    int size = sizes[used % 3];
                    seed = seed * 1103515245 + 12345; int ax = 2 + (int)(((uint)seed >> 8) % (uint)(nav.W - 4));
                    seed = seed * 1103515245 + 12345; int ay = 2 + (int)(((uint)seed >> 8) % (uint)(nav.H - 4));
                    seed = seed * 1103515245 + 12345; int gx = 2 + (int)(((uint)seed >> 8) % (uint)(nav.W - 4));
                    seed = seed * 1103515245 + 12345; int gy = 2 + (int)(((uint)seed >> 8) % (uint)(nav.H - 4));
                    NavWorld.Begin(eo.Frame, nav.W, nav.H);
                    if (!nav.Passable(ax, ay) || !nav.Passable(gx, gy) || occupied.Contains(gy * 1024 + gx)) continue;
                    int dist = nav.Distance(ax, ay, gx, gy); if (dist < 12) continue;
                    var cells = new List<long>();
                    for (int y = Math.Max(1, ay - 12); y <= Math.Min(nav.H - 2, ay + 12); y++) for (int x = Math.Max(1, ax - 12); x <= Math.Min(nav.W - 2, ax + 12); x++)
                        if (nav.Passable(x, y) && !occupied.Contains(y * 1024 + x) && nav.Distance(x, y, gx, gy) >= 0) cells.Add(((long)((x - ax) * (x - ax) + (y - ay) * (y - ay)) << 20) | (long)(y << 10) | (long)x);
                    if (cells.Count < size) continue;
                    cells.Sort(); var start = new List<int>(); for (int i = 0; i < size; i++) start.Add((int)(cells[i] & 0xFFFFF));
                    var ro = RunOrder(eo, size, ax, ay, gx, gy, start); var rs = RunOrder(es, size, ax, ay, gx, gy, start);
                    used++;
                    if (!ro.Accepted) { refused++; continue; }
                    if (!ro.Arrived) { oracleFail++; continue; }
                    if (!rs.Accepted || !rs.Arrived) { skirmishFail++; continue; }
                    double d = Math.Abs(rs.Ticks - ro.Ticks) / (double)ro.Ticks; rel.Add(d); relBySize[size].Add(d); walk.Add(rs.Walked / Math.Max(0.001, ro.Walked));
                    if (rs.Ticks > ro.Ticks * 1.25) worse++;
                }
                bool pass = Pct(rel, 0.5) <= 0.10 && Pct(rel, 0.95) <= 0.25 && skirmishFail == 0;
                allOk &= pass;
                Debug.Log($"AI248A_DIVERGENCE map={map} orders={used} compared={rel.Count} oracleRefused={refused} oracleTimeout={oracleFail} skirmishFailedWhereOracleArrived={skirmishFail} medianAbsDiff={Pct(rel, 0.5):P1} p95AbsDiff={Pct(rel, 0.95):P1} max={Pct(rel, 1.0):P1} slowerThan25pct={worse} " +
                    $"size1 med={Pct(relBySize[1], 0.5):P1} p95={Pct(relBySize[1], 0.95):P1} size10 med={Pct(relBySize[10], 0.5):P1} p95={Pct(relBySize[10], 0.95):P1} size60 med={Pct(relBySize[60], 0.5):P1} p95={Pct(relBySize[60], 0.95):P1} walkedRatioMedian={Pct(walk, 0.5):F2} pass={pass} seconds={sw.Elapsed.TotalSeconds:F0}");
            }
            Debug.Log("AI248A_DIVERGENCE_ALL pass=" + allOk);
        }
    }
}
