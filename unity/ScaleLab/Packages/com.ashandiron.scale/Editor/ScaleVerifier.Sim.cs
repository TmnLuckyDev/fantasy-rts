using System;
using System.Collections.Generic;
using AshAndIron.Scale.Sim;
using UnityEngine;

namespace AshAndIron.Scale.Editor
{
    public static partial class ScaleVerifier
    {
        static ScaleMap fordMap;
        static ScaleMap Ford() => fordMap ??= ScaleMap.Parse(Resources.Load<TextAsset>("scale-ford.map").text);

        static partial void RunSimKeysImpl()
        {
            Guard("det", VerifyDeterminism);
            Guard("hash", VerifyHashOrder);
            Guard("hashcap", VerifyDenseBucket);
            Guard("ffreach", VerifyBridgeReach);
            Guard("ffshared", VerifySharedKey);
            Guard("ffqueue", VerifyQueueWhenCacheFull);
            Guard("ffinval", VerifyInvalidateTouched);
            Guard("ffstale", VerifyStaleNeverBlocked);
            Guard("ffunreach", VerifyUnreachable);
            Guard("stagger", VerifyDirectOrderNextTick);
            Guard("damage", VerifyDamageOrder);
            Guard("rescan", VerifyRescanOnKill);
            Guard("swap", VerifySwapRemovePhase);
            Guard("alloc", VerifyZeroAlloc);
            RunScenarioKeys();
            fordMap?.Dispose(); fordMap = null;
        }

        static partial void RunScenarioKeysImpl();
        static void RunScenarioKeys() => RunScenarioKeysImpl();

        /// <summary>Run the fixed scenario and record hash@tick every 100 ticks. kills: (tick, dense index) removals mid-fight (the unit at that index dies).</summary>
        public static List<uint> RunScenario(int size, int seed, int ticks, (int tick, int sid)[] kills = null, int scanInterval = 4)
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(size, seed); w.ScanInterval = scanInterval;
                var hashes = new List<uint>();
                while (w.Tick < ticks)
                {
                    ScaleScenario.Apply(w, w.Tick);
                    if (kills != null) foreach (var k in kills) if (k.tick == w.Tick && w.Count > 0) w.Kill(w.StableId[k.sid % w.Count]);
                    w.Step();
                    if (w.Tick % 100 == 0) hashes.Add(w.LastHash);
                }
                return hashes;
            }
            finally { w.Dispose(); Ford().ResetBlockers(); }
        }

        static string Join(List<uint> h) { var s = ""; for (var i = 0; i < h.Count; i++) s += (i > 0 ? "," : "") + h[i].ToString("x8"); return s; }

        static void VerifyDeterminism()
        {
            var a = RunScenario(1000, 150, 1400);
            var b = RunScenario(1000, 150, 1400);
            var c = RunScenario(1000, 151, 1400);
            Check("scale_det_same_seed_same_hash", Join(a) == Join(b) && Join(a) != Join(c), "L1000 seed150 @1400 last=" + a[a.Count - 1].ToString("x8"));
            // Order script replay: the W2 attack-move plus the bridge wall and reopen, replayed from tick 0 at L200.
            var d = RunScenario(200, 150, 1500);
            var e = RunScenario(200, 150, 1500);
            Check("scale_det_order_script_replay", Join(d) == Join(e) && d.Count == 15, "L200 hashes=" + d.Count);
        }

        static void VerifyHashOrder()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(1000, 150);
                w.Hash.Rebuild(w.PosX, w.PosY, w.Count);
                var ok = w.Hash.Start[w.Hash.BucketCount] == w.Count;
                var seen = new bool[w.Count];
                for (var b = 0; b < w.Hash.BucketCount && ok; b++)
                    for (var p = w.Hash.Start[b]; p < w.Hash.Start[b + 1]; p++)
                    {
                        var i = w.Hash.Items[p];
                        if (seen[i] || w.Hash.BucketAt(w.PosX[i], w.PosY[i]) != b || (p > w.Hash.Start[b] && w.Hash.Items[p - 1] >= i)) { ok = false; break; }
                        seen[i] = true;
                    }
                Check("scale_hash_stable_order", ok, $"n={w.Count} maxBucket={w.Hash.MaxBucket}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>AI-154 S6: 100 enemies packed in a neighbour bucket and one enemy at melee reach in the own bucket: the own bucket is visited fully first,
        /// the reachable enemy is chosen, and the cap hit is counted.</summary>
        static void VerifyDenseBucket()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.InitEmpty(150);
                var us = w.AddBattalion(0, 1); var them = w.AddBattalion(1, 50); var them2 = w.AddBattalion(1, 50); var them3 = w.AddBattalion(1, 1);
                var me = w.SpawnAt(us, 0, 0, 20500, 20500);
                for (var k = 0; k < 100; k++) w.SpawnAt(k < 50 ? them : them2, k % 50, 0, 22100 + (k % 10) * 150, 20100 + (k / 10) * 150);
                var near = w.SpawnAt(them3, 0, 0, 21400, 20500);  // own bucket (20..22 cells), within melee reach
                w.Hash.Rebuild(w.PosX, w.PosY, w.Count);
                var caps = w.Hash.CapHits;
                var t = w.FindTarget(w.StableToIndex[me]);
                Check("scale_hash_dense_bucket_capped", t == near && w.Hash.CapHits > caps, $"target={t} near={near} capHits={w.Hash.CapHits - caps}");
            }
            finally { w.Dispose(); }
        }

        static void VerifyBridgeReach()
        {
            var map = Ford(); var log = new ScaleEventLog();
            var ff = new ScaleFlowFields(map, log);
            try
            {
                var goal = map.Index(24, 46);
                var slot = ff.Request(goal, 0, new bool[ScaleFlowFields.Slots]);
                ff.Service(0);
                int x = 24, y = 14, steps = 0; var bridge = false;
                while (steps < 400)
                {
                    var c = map.Index(x, y);
                    if (map.Tiles[c] == ScaleMap.Bridge) bridge = true;
                    var d = ff.DirAt(slot, c);
                    if (d == ScaleFlowFields.NoDir) break;
                    x += ScaleFlowFields.Dx[d]; y += ScaleFlowFields.Dy[d]; steps++;
                    if (map.IsBlocked(x, y)) { bridge = false; break; }
                }
                var arrived = ff.CostAt(slot, map.Index(x, y)) == 0;
                Check("scale_ff_bridge_reach", arrived && bridge && ff.CostAt(slot, map.Index(24, 14)) < ScaleFlowFields.Unreached, $"steps={steps} cost={ff.CostAt(slot, map.Index(24, 14))}");
            }
            finally { ff.Dispose(); }
        }

        /// <summary>ai-150 2.7: 18 distinct goal keys against the 16-slot cache. The two requests without a slot wait (hold, FF_QUEUE_LONG at 10 ticks)
        /// instead of being dropped, and get a field as soon as two battalions go to Hold and release theirs.</summary>
        static void VerifyQueueWhenCacheFull()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(1000, 150);
                for (var k = 0; k < 18; k++) w.IssueOrder(k, ScaleWorld.OrderMove, 12500 + (k % 6) * 4000, 40500 + (k / 6) * 4000);
                w.Step();
                var waited = w.BField[16] < 0 && w.BField[17] < 0;
                for (var t = 0; t < 12; t++) w.Step();
                var stillWaiting = !w.Fields.IsUsable(w.BField[16]) && !w.Fields.IsUsable(w.BField[17]);
                var queueLong = w.Fields.QueueLong;
                w.IssueOrder(0, ScaleWorld.OrderHold, 0, 0); w.IssueOrder(1, ScaleWorld.OrderHold, 0, 0);
                var served = -1;
                for (var t = 0; t < 4 && served < 0; t++) { w.Step(); if (w.Fields.IsUsable(w.BField[16]) && w.Fields.IsUsable(w.BField[17])) served = t + 1; }
                var prevClear = true; for (var b = 0; b < 18; b++) if (w.BPrevField[b] >= 0) prevClear = false;
                Check("scale_ff_queue_when_cache_full", waited && stillWaiting && queueLong >= 2 && served > 0 && served <= 3 && prevClear && w.BField[0] < 0,
                    $"waited={waited} stillWaiting@13={stillWaiting} queueLong={queueLong} servedAfterHold={served} prevClear={prevClear} evictions={w.Fields.Evictions}");
            }
            finally { w.Dispose(); }
        }

        static void VerifySharedKey()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(200, 150);
                // Two battalions with goals in the same 4x4 block share one field; a third elsewhere gets its own.
                w.IssueOrder(0, ScaleWorld.OrderMove, 24200, 45300);
                w.IssueOrder(1, ScaleWorld.OrderMove, 25800, 46700);
                w.IssueOrder(2, ScaleWorld.OrderMove, 12500, 60500);
                w.Step();
                var shared = w.BField[0] == w.BField[1] && w.BField[0] != w.BField[2] && w.BField[0] >= 0;
                Check("scale_ff_shared_key", shared && w.Fields.Builds == 2, $"fields={w.BField[0]},{w.BField[1]},{w.BField[2]} builds={w.Fields.Builds}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>Two separate basins split by a rock column; a wall in the west basin marks only the west field stale and rebuilds only it.</summary>
        static void VerifyInvalidateTouched()
        {
            var rows = new List<string> { "ashiron-map 1", "id fixture-basins", "size 16 8" };
            for (var y = 0; y < 8; y++) rows.Add($"row {y} " + "ggggggg" + "kk" + "ggggggg");
            var map = ScaleMap.Parse(string.Join("\n", rows) + "\n");
            var log = new ScaleEventLog(); var ff = new ScaleFlowFields(map, log);
            try
            {
                var inUse = new bool[ScaleFlowFields.Slots];
                var west = ff.Request(map.Index(2, 4), 0, inUse); var east = ff.Request(map.Index(13, 4), 0, inUse);
                ff.Service(0);
                var builds = ff.Builds;
                map.SetBlocker(new CellRect(4, 1, 4, 6), true);
                ff.Service(1);
                var ok = ff.Builds - builds == 1 && ff.Invalidations == 1 && ff.Revision[east] == map.Revision && ff.State[west] == ScaleFlowFields.StateReady;
                // The rebuilt west field routes around the wall.
                ok &= ff.CostAt(west, map.Index(6, 4)) > 400 && ff.CostAt(west, map.Index(6, 4)) < ScaleFlowFields.Unreached;
                Check("scale_ff_invalidate_wall_rebuilds_only_touched", ok, $"rebuilds={ff.Builds - builds} invalidations={ff.Invalidations} eastRev={ff.Revision[east]} mapRev={map.Revision}");
            }
            finally { ff.Dispose(); map.Dispose(); }
        }

        static void VerifyStaleNeverBlocked()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(1000, 150);
                var violations = 0; var stale = 0;
                while (w.Tick < 1300)
                {
                    ScaleScenario.Apply(w, w.Tick);
                    w.Step();
                    for (var s = 0; s < ScaleFlowFields.Slots; s++) if (w.Fields.State[s] == ScaleFlowFields.StateStale) stale++;
                    for (var i = 0; i < w.Count; i++)
                    {
                        if (w.PrevX[i] == w.PosX[i] && w.PrevY[i] == w.PosY[i]) continue;
                        if (!w.Map.IsBlocked(w.PrevX[i] / 1000, w.PrevY[i] / 1000) && w.Map.IsBlocked(w.PosX[i] / 1000, w.PosY[i] / 1000)) violations++;
                    }
                }
                Check("scale_ff_stale_never_enters_blocked", violations == 0 && w.Fields.Invalidations > 0, $"violations={violations} invalidations={w.Fields.Invalidations} staleTicks={stale}");
            }
            finally { w.Dispose(); Ford().ResetBlockers(); }
        }

        static void VerifyUnreachable()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(64, 150);
                w.IssueOrder(0, ScaleWorld.OrderMove, 24500, 35500);   // river
                w.Step();
                var ok = w.BGoalX[0] == 22500 && w.BGoalY[0] == 33500 && w.Log.CodeCounts[ScaleEventLog.BlockedDestination] == 1;
                Check("scale_ff_unreachable_nearest_cell", ok, $"goal=({w.BGoalX[0]},{w.BGoalY[0]}) blocked={w.Log.CodeCounts[ScaleEventLog.BlockedDestination]}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>AI-154 S5: with the stagger on, a direct order makes every ordered member acquire on the next tick regardless of phase.</summary>
        static void VerifyDirectOrderNextTick()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.InitEmpty(150);
                var a = w.AddBattalion(0, 16); var e = w.AddBattalion(1, 16);
                for (var k = 0; k < 16; k++) { w.SpawnAt(a, k, 1, 20000 + k * 300, 20000); w.SpawnAt(e, k, 1, 20000 + k * 300, 40000); }
                w.Step(); // spawn scans: nothing in range
                // Bring the enemies into acquire range without an order: only the phase-matching quarter scans next tick.
                for (var i = 0; i < w.Count; i++) if (w.Team[i] == 1) w.PosY[i] = 23500;
                w.Step();
                int phased = 0; for (var i = 0; i < w.Count; i++) if (w.Team[i] == 0 && w.Target[i] >= 0) phased++;
                // Without an order the stagger still reaches every member within ScanInterval ticks.
                var probe = new ScaleWorld(Ford(), 64);
                probe.InitEmpty(150);
                var pa = probe.AddBattalion(0, 16); var pe = probe.AddBattalion(1, 16);
                for (var k = 0; k < 16; k++) { probe.SpawnAt(pa, k, 1, 20000 + k * 300, 20000); probe.SpawnAt(pe, k, 1, 20000 + k * 300, 40000); }
                probe.Step();
                for (var i = 0; i < probe.Count; i++) if (probe.Team[i] == 1) probe.PosY[i] = 23500;
                for (var t = 0; t < 4; t++) probe.Step();
                int within4 = 0; for (var i = 0; i < probe.Count; i++) if (probe.Team[i] == 0 && probe.Target[i] >= 0) within4++;
                probe.Dispose();
                // Reset targets, then a direct order: all members acquire on the next tick.
                for (var i = 0; i < w.Count; i++) if (w.Team[i] == 0) w.Target[i] = -1;
                w.IssueOrder(a, ScaleWorld.OrderAttackMove, 24000, 24000);
                w.Step();
                int ordered = 0; for (var i = 0; i < w.Count; i++) if (w.Team[i] == 0 && w.Target[i] >= 0) ordered++;
                Check("scale_target_stagger_direct_order_next_tick", phased < 16 && within4 == 16 && ordered == 16, $"phasedFirstTick={phased}/16 within4Ticks={within4}/16 orderedNextTick={ordered}/16");
            }
            finally { w.Dispose(); }
        }

        /// <summary>AI-154 S7 and ai-150 keys: damage applies in attacker-index order, deaths only after all damage; two killers, one death.</summary>
        static void VerifyDamageOrder()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.InitEmpty(150);
                var a = w.AddBattalion(0, 2); var e = w.AddBattalion(1, 2);
                w.SpawnAt(a, 0, 0, 20000, 20000); w.SpawnAt(a, 1, 0, 21400, 20000);
                var target = w.SpawnAt(e, 0, 0, 20700, 20600);
                w.Step(); // acquire and strike on the first tick (cooldown 0)
                var ti = w.StableToIndex[target];
                var hpAfter = ti >= 0 ? w.Hp[ti] : -999;
                var each = ScaleWorld.Stats[0].Damage - ScaleWorld.Stats[0].Armor;
                var s0 = w.StrikeTick[w.StableToIndex[0]]; var s1 = w.StrikeTick[w.StableToIndex[1]];
                var ok1 = hpAfter == ScaleWorld.Stats[0].Hp - 2 * each && s0 == 0 && s1 == 0;
                Check("scale_damage_attacker_index_order", ok1, $"hp={hpAfter} expected={ScaleWorld.Stats[0].Hp - 2 * each} strikeTicks={s0},{s1}");
                // Now set the target so that the first hit alone kills it: both strikes count, one death, removed once.
                w.Hp[w.StableToIndex[target]] = each;
                for (var i = 0; i < w.Count; i++) w.Cooldown[i] = 0;
                var deaths = w.Deaths; var tick = w.Tick;
                w.Sustain = false;
                w.Step();
                var both = w.StrikeTick[w.StableToIndex[0]] == tick && w.StrikeTick[w.StableToIndex[1]] == tick;
                var ok2 = w.Deaths - deaths == 1 && both && w.StableToIndex[target] < 0 && w.Count == 2;
                Check("scale_death_after_all_damage", ok2, $"deaths={w.Deaths - deaths} bothStruck={both} count={w.Count}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>AI-154 S4: when the target dies the attacker has a new target on the next tick (immediate rescan, not phased).</summary>
        static void VerifyRescanOnKill()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.InitEmpty(150); w.Sustain = false;
                var a = w.AddBattalion(0, 1); var e = w.AddBattalion(1, 4);
                var me = w.SpawnAt(a, 0, 1, 20000, 20000);
                var first = w.SpawnAt(e, 0, 0, 20000, 21000);
                for (var k = 1; k < 4; k++) w.SpawnAt(e, k, 0, 22000 + k * 400, 22000);
                w.Step();
                var hadFirst = w.Target[w.StableToIndex[me]] == first;
                w.Kill(first);
                w.Step();  // death resolved at the end of this tick
                var killTick = w.Tick;
                w.Step();
                var t = w.Target[w.StableToIndex[me]];
                Check("bat_scan_rescan_on_kill", hadFirst && t >= 0 && t != first, $"tick={w.Tick} killTick={killTick} newTarget={t}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>AI-154 S8 / AI-150a key: same seed, 10 mid-fight removals (swap-remove), two runs: identical hash@tick sequence.</summary>
        static void VerifySwapRemovePhase()
        {
            var kills = new (int, int)[10];
            for (var k = 0; k < 10; k++) kills[k] = (1450 + k * 3, 7 + k * 13);
            var a = RunScenario(200, 150, 1700, kills);
            var b = RunScenario(200, 150, 1700, kills);
            var c = RunScenario(200, 150, 1700);
            Check("bat_scan_phase_stable_after_swap_remove", Join(a) == Join(b) && Join(a) != Join(c), $"L200 kills=10 hashes={a.Count} replayEqual={Join(a) == Join(b)} differsFromNoKill={Join(a) != Join(c)}");
        }

        /// <summary>Zero GC allocation over 200 ticks at L1000 (after warm-up), editor Mono.</summary>
        static void VerifyZeroAlloc()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(1000, 150);
                while (w.Tick < 1500) { ScaleScenario.Apply(w, w.Tick); w.Step(); }
                var before = GC.GetAllocatedBytesForCurrentThread();
                while (w.Tick < 1700) { ScaleScenario.Apply(w, w.Tick); w.Step(); }
                var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                Check("scale_zero_alloc_tick", bytes == 0, $"bytes={bytes} ticks=200 count={w.Count} engaged={w.Engaged}");
            }
            finally { w.Dispose(); Ford().ResetBlockers(); }
        }
    }
}
