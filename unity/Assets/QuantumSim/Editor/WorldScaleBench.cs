// AI-239 (AI-241: with the combat core and a mixed army): scale bench of the world step with real group orders (FrameEmulator, Mono in the editor, no session): 500 units per team on Twinmere Basin walk in groups of up to
// 64 that are re-ordered every 100 ticks through the real command layer (IssueGroup Move and Advance, slots, flow fields, A* route step, passage rules). Per-tick wall time of one
// emulator step (command system + world step) after the first 20 ticks.
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldScaleBench.Run -benchTicks 1200 [-benchPerTeam 500]  -> AI239_WORLD_BENCH perTeam=... avg p95 p99 max
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldScaleBench
    {
        static string Arg(string name, string def) { var a = Environment.GetCommandLineArgs(); for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1]; return def; }

        public static void Run()
        {
            try
            {
                // AI-296: -benchCases race0:race1:computerSeat1[,...]
                for (int run = 0, runs = int.Parse(Arg("-benchRuns", "1")); run < runs; run++)
                    foreach (var c in Arg("-benchCases", "human:orc:0").Split(',')) One(int.Parse(Arg("-benchPerTeam", "500")), int.Parse(Arg("-benchTicks", "1200")), Arg("-benchRuleset", "oracle"), Arg("-benchMap", "twinmere-basin"), c.Split(':')); // AI-248a: ruleset, map, runs
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("AI239_WORLD_BENCH_FAILED " + e); EditorApplication.Exit(1); }
        }

        static double Avg(List<double> l) { double s = 0; foreach (var v in l) s += v; return l.Count == 0 ? 0 : s / l.Count; }

        // AI-296: per-tick fog cost percentiles in ms, with the average number of calls per tick.
        static string Cost(string name, List<double> ms, long calls)
        {
            var a = ms.ToArray(); Array.Sort(a);
            return $" {name}_p50={a[a.Length / 2]:F3} {name}_p95={a[(int)(a.Length * .95)]:F3} {name}_max={a[a.Length - 1]:F3} {name}_calls={calls / a.Length}";
        }

        static void One(int perTeam, int ticks, string ruleset, string map, string[] fog)
        {
            var script = SimScript.Parse("AIREPLAY 1\nsetup " + fog[0] + " " + fog[1] + " normal" + (fog[2] == "1" ? "" : " nocomputer") + "\nsettings " + map + " 500 180,110,60 0,0,0 0,0,0 0\nticks 1\nevery 1\n");
            NavWorld.Cache.Flush(); NavWorld.SkirmishCache.Flush(); NavWorld.KeysUsed = new HashSet<long>(); int b0 = NavWorld.Cache.Builds, b1 = NavWorld.SkirmishCache.Builds; WorldSim.GridQueries = 0; long mem0 = GC.GetTotalMemory(true), al0 = GC.GetAllocatedBytesForCurrentThread();
            var cfg = WorldParity.ConfigOf(script); cfg.WorldNavRuleset = ruleset; // AI-248a
            using var emulator = WorldParity.Make(script, cfg);
            var f = emulator.Frame; var nav = WorldNav.Get(f.Global->WMap); nav.Base(0, out int b0x, out int b0y); nav.Base(1, out int b1x, out int b1y);
            // fill the two bases with Blades on open cells around each Hall (ring search, nearest first), ids from NextId (seat 0 first)
            var cells = new List<int>[2];
            for (int seat = 0; seat < 2; seat++)
            {
                int bx = seat == 0 ? b0x : b1x, by = seat == 0 ? b0y : b1y; var all = new List<long>();
                for (int y = 1; y < nav.H - 1; y++) for (int x = 1; x < nav.W - 1; x++) if (nav.Passable(x, y) && (x != bx || y != by)) all.Add((long)((x - bx) * (x - bx) + (y - by) * (y - by)) << 20 | (long)(y << 10) | (long)x);
                all.Sort(); cells[seat] = new List<int>(); for (int i = 0; i < perTeam && i < all.Count; i++) cells[seat].Add((int)(all[i] & 0xFFFFF));
            }
            int first0 = f.Global->NextId; var ids = new List<int>[2] { new List<int>(), new List<int>() };
            bool mixed = Arg("-benchMixed", "1") == "1"; // AI-241: 3 Blades, 1 Polearm, 1 Ranged in five (arrows, auto targets, Defend); -benchMixed 0 = Blades only
            for (int seat = 0; seat < 2; seat++) { int k = 0; foreach (var c in cells[seat]) { int id = f.Global->NextId++, r = mixed ? k % 5 : 0; k++; WorldSim.Spawn(f, id, seat, r == 3 ? WorldRules.Polearm : r == 4 ? WorldRules.Ranged : WorldRules.Blade, c & 1023, c >> 10); ids[seat].Add(id); } }
            // a deterministic goal list: open cells spread over the map
            var goals = new List<int>(); for (int y = 3; y < nav.H - 3; y += 4) for (int x = 3; x < nav.W - 3; x += 5) if (nav.Passable(x, y) && nav.Passable(x + 1, y) && nav.Passable(x, y + 1)) goals.Add(y * 1024 + x);
            var ms = new List<double>(); var calm = new List<double>(); var sw = new Stopwatch(); int seed = 12345, phase = -1, accepted = 0, rejected = 0;
            var recompute = new List<double>(); var sees = new List<double>(); var ambush = new List<double>(); var fogSum = new List<double>(); long seesCalls = 0, ambushCalls = 0; double toMs = 1000.0 / Stopwatch.Frequency;
            for (int t = 0; t < ticks; t++)
            {
                if (t >= 10 && (t - 10) / 100 != phase)
                {
                    phase = (t - 10) / 100;
                    for (int seat = 0; seat < 2; seat++)
                        for (int at = 0; at < ids[seat].Count; at += 64)
                        {
                            seed = seed * 1103515245 + 12345; int g = goals[(int)(((uint)seed >> 8) % goals.Count)]; int n = Math.Min(64, ids[seat].Count - at); var group = new int[n];
                            for (int i = 0; i < n; i++) group[i] = ids[seat][at + i];
                            emulator.AddCommand(seat, OrderCommand.Of(new SimOrder(SimKind.IssueGroup, group, g & 1023, g >> 10, 0, phase % 2 == 0 ? "Move" : "Advance")));
                        }
                }
                WorldFog.Measure = true; WorldFog.RecomputeClock = WorldFog.SeesClock = WorldFog.AmbushClock = 0; WorldFog.SeesCalls = WorldFog.AmbushCalls = 0;
                sw.Restart(); emulator.Step(); sw.Stop(); WorldFog.Measure = false;
                if (t >= 20)
                {
                    recompute.Add(WorldFog.RecomputeClock * toMs); sees.Add(WorldFog.SeesClock * toMs); ambush.Add(WorldFog.AmbushClock * toMs);
                    // Sees includes the PassesAmbush calls it makes, so the sum is an upper bound.
                    fogSum.Add((WorldFog.RecomputeClock + WorldFog.SeesClock + WorldFog.AmbushClock) * toMs); seesCalls += WorldFog.SeesCalls; ambushCalls += WorldFog.AmbushCalls;
                }
                if (t >= 20) { ms.Add(sw.Elapsed.TotalMilliseconds); if ((t - 10) % 100 >= 12) calm.Add(sw.Elapsed.TotalMilliseconds); } // calm = 12 ticks after an order wave are excluded
            }
            accepted = f.Global->Accepted; rejected = f.Global->Rejected;
            var a = ms.ToArray(); Array.Sort(a); double sum = 0; foreach (var v in a) sum += v;
            int alive = 0, walking = 0; var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) { alive++; if (u->Order == WorldSim.Move || u->Order == WorldSim.Advance) walking++; }
            Debug.Log($"AI296_FOG_BENCH case={string.Join(":", fog)} ruleset={ruleset} perTeam={perTeam} ticks={ms.Count}" + Cost("recompute", recompute, ms.Count) + Cost("sees", sees, seesCalls) + Cost("ambush", ambush, ambushCalls) + Cost("fog_sum", fogSum, seesCalls + ambushCalls));
            Debug.Log($"AI248A_WORLD_BENCH combat=on mixed={mixed} fallen={2 * perTeam - alive} gridQueries={WorldSim.GridQueries} ruleset={ruleset} map={map} keysUsed={NavWorld.KeysUsed.Count} builds={NavWorld.Cache.Builds - b0 + NavWorld.SkirmishCache.Builds - b1} cacheEntries={(ruleset == "skirmish" ? NavWorld.SkirmishCache : NavWorld.Cache).Count} fieldBytes={(ruleset == "skirmish" ? NavWorld.SkirmishCache : NavWorld.Cache).FieldBytes} heapDeltaKB={(GC.GetTotalMemory(false) - mem0) / 1024} allocatedMB={(GC.GetAllocatedBytesForCurrentThread() - al0) / 1048576} perTeam={perTeam} alive={alive} walkingAtEnd={walking} ticks={ticks} accepted={accepted} rejected={rejected} routeCalls={WorldNav.RouteCalls} routeMsTotal={WorldNav.RouteTicks * 1000.0 / Stopwatch.Frequency:F0}  ms_avg={sum / a.Length:F3} p50={a[a.Length / 2]:F3} calm_avg={Avg(calm):F3} p95={a[(int)(a.Length * .95)]:F3} p99={a[(int)(a.Length * .99)]:F3} max={a[a.Length - 1]:F3} (editor Mono, FrameEmulator)");
        }
    }
}
