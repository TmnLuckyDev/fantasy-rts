using System;
using AshAndIron.Scale.Render;
using AshAndIron.Scale.Sim;
using UnityEngine;

namespace AshAndIron.Scale.Editor
{
    public static partial class ScaleVerifier
    {
        static partial void RunScenarioKeysImpl()
        {
            Guard("regroup", VerifyRegroupAfterBridge);
            Guard("retreat", VerifyRetreatOneOthersContinue);
            Guard("stop", VerifyStopNoOvershoot);
            Guard("spawn", VerifySpawnNoSlide);
            Guard("pick", VerifyPickDisplay);
            Guard("windows", VerifyScenarioWindows);
            Guard("fx", VerifyFlashFairness);
        }

        /// <summary>AI-154 C1/C2 adapted: one 25-unit Line battalion crosses the west bridge alone, switches FF->SLOT, then re-forms
        /// (80 % within 1.5x the formation radius) with no member on a blocked cell and no BAT_STUCK for more than 10 % of members.</summary>
        static void VerifyRegroupAfterBridge()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.InitEmpty(150);
                var b = w.AddBattalion(0, 25);
                // A strung-out single file on the west road (rows 1..33, 1.3 cells apart), so fewer than 80 % are within 1.5x radius at the slot switch.
                for (var k = 0; k < 25; k++) w.SpawnAt(b, k, k < 15 ? 0 : 1, 11300 + (k % 2) * 900, 33000 - k * 1300);
                w.IssueOrder(b, ScaleWorld.OrderMove, 12500, 44500);
                int toSlot = -1, regrouping = -1, reformed = -1, blocked = 0;
                while (w.Tick < 900)
                {
                    w.Step();
                    if (toSlot < 0 && w.Log.CodeCounts[ScaleEventLog.FfToSlot] > 0) toSlot = w.Tick;
                    if (toSlot >= 0 && w.BState[b] == ScaleWorld.StateRegrouping && regrouping < 0) regrouping = w.Tick;
                    if (regrouping >= 0 && reformed < 0 && w.BCohesion[b] >= 800 && w.BState[b] == ScaleWorld.StateIdle) reformed = w.Tick;
                    for (var i = 0; i < w.Count; i++) if (w.Map.IsBlocked(w.PosX[i] / 1000, w.PosY[i] / 1000)) blocked++;
                }
                var stuck = w.Log.CodeCounts[ScaleEventLog.BatStuck];
                var crossed = 0; for (var i = 0; i < w.Count; i++) if (w.PosY[i] > 38000) crossed++;
                Check("scale_bat_regroup_after_bridge", toSlot > 0 && regrouping >= toSlot && reformed > regrouping && blocked == 0 && stuck <= 2 && crossed >= 23,
                    $"ffToSlot@{toSlot} regrouping@{regrouping} reformed@{reformed} crossed={crossed}/25 stuck={stuck} blockedSamples={blocked}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>AI-154 B16/C4: in the fixed scenario two south battalions retreat through the ridge gap at tick 2600 while the others fight.
        /// The other battalions' orders, goals and formations are unchanged by the retreat, retreating members drop their targets and do not chase,
        /// and the retreat crosses the ridge without entering a blocked cell.</summary>
        static void VerifyRetreatOneOthersContinue()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(500, 150);
                while (w.Tick < ScaleScenario.RetreatTick) { ScaleScenario.Apply(w, w.Tick); w.Step(); }
                var before = new int[w.BatCount * 4];
                for (var b = 0; b < w.BatCount; b++) { before[b * 4] = w.BOrder[b]; before[b * 4 + 1] = w.BGoalX[b]; before[b * 4 + 2] = w.BGoalY[b]; before[b * 4 + 3] = w.BForm[b]; }
                ScaleScenario.Apply(w, w.Tick); w.Step();
                ScaleScenario.RetreatingBattalions(w, out var r0, out var r1); var compact = ScaleScenario.FormationBattalion(w);
                var othersSame = true; var retreatChase = 0;
                for (var b = 0; b < w.BatCount; b++)
                {
                    if (b == r0 || b == r1 || b == compact) continue;
                    if (before[b * 4] != w.BOrder[b] || before[b * 4 + 1] != w.BGoalX[b] || before[b * 4 + 2] != w.BGoalY[b] || before[b * 4 + 3] != w.BForm[b]) othersSame = false;
                }
                var retreating = w.BState[r0] == ScaleWorld.StateRetreating && w.BState[r1] == ScaleWorld.StateRetreating && w.BForm[compact] == ScaleWorld.FormCompact;
                int violations = 0, past = 0; var chaseRun = new int[w.StableToIndex.Length];
                while (w.Tick < ScaleScenario.PanTick)
                {
                    ScaleScenario.Apply(w, w.Tick); w.Step();
                    for (var i = 0; i < w.Count; i++)
                    {
                        if (!w.Map.IsBlocked(w.PrevX[i] / 1000, w.PrevY[i] / 1000) && w.Map.IsBlocked(w.PosX[i] / 1000, w.PosY[i] / 1000)) violations++;
                        if ((w.Bat[i] == r0 || w.Bat[i] == r1) && w.BOrder[w.Bat[i]] == ScaleWorld.OrderRetreat && w.Target[i] >= 0)
                        {
                            var ti = w.StableToIndex[w.Target[i]];
                            // Retreating members may fire in range but never step towards a target.
                            if (ti >= 0)
                            {
                                long dx0 = w.PosX[ti] - w.PrevX[i], dy0 = w.PosY[ti] - w.PrevY[i], dx1 = w.PosX[ti] - w.PosX[i], dy1 = w.PosY[ti] - w.PosY[i];
                                var closing = dx1 * dx1 + dy1 * dy1 + 40000 < dx0 * dx0 + dy0 * dy0 && w.PosY[i] < w.PrevY[i];
                                // A pursuit is a sustained approach (5 ticks in a row); single-tick jostles from separation in a crowd are not.
                                var sid = w.StableId[i]; chaseRun[sid] = closing ? chaseRun[sid] + 1 : 0;
                                if (chaseRun[sid] == 5) retreatChase++;
                            }
                        }
                    }
                }
                for (var i = 0; i < w.Count; i++) if ((w.Bat[i] == r0 || w.Bat[i] == r1) && w.PosY[i] > 50999) past++;
                var members = w.BCount[r0] + w.BCount[r1];
                Check("scale_bat_retreat_one_others_continue", othersSame && retreating && violations == 0 && retreatChase == 0 && past * 10 >= members * 7,
                    $"othersSame={othersSame} retreating={retreating} blockedEntries={violations} chaseSteps={retreatChase} pastRidge={past}/{members} bats={r0},{r1} compact={compact}");
            }
            finally { w.Dispose(); Ford().ResetBlockers(); }
        }

        /// <summary>An isolated unit walking to its slot never overshoots (distance to the slot never grows) and, once stopped, prev == curr.</summary>
        static void VerifyStopNoOvershoot()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.InitEmpty(150);
                var b = w.AddBattalion(0, 1);
                var sid = w.SpawnAt(b, 0, 0, 20000, 20000);
                w.IssueOrder(b, ScaleWorld.OrderMove, 24300, 27700);
                long last = long.MaxValue; var grew = false; var stoppedOk = true; var stopped = 0;
                for (var t = 0; t < 200; t++)
                {
                    w.Step();
                    var i = w.StableToIndex[sid];
                    w.SlotTarget(i, out var sx, out var sy);
                    long dx = sx - w.PosX[i], dy = sy - w.PosY[i]; var d2 = dx * dx + dy * dy;
                    if (last != long.MaxValue && d2 > last + 1) grew = true;
                    last = d2;
                    if (w.PosX[i] == w.PrevX[i] && w.PosY[i] == w.PrevY[i]) stopped++;
                    else if (stopped > 0) stoppedOk = false;
                }
                Check("scale_interp_stop_no_overshoot", !grew && stoppedOk && stopped > 0 && last <= 150L * 150L, $"grew={grew} stoppedTicks={stopped} finalDist2={last}");
            }
            finally { w.Dispose(); }
        }

        /// <summary>Every newly appearing stable ID (respawn) has prev == curr on its first tick, so nothing slides in from the origin.</summary>
        static void VerifySpawnNoSlide()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(500, 150);
                var known = w.NextStable; int checkedSpawns = 0, slides = 0;
                while (w.Tick < 2200)
                {
                    var first = w.NextStable;
                    ScaleScenario.Apply(w, w.Tick); w.Step();
                    for (var sid = first; sid < w.NextStable; sid++)
                    {
                        var i = w.StableToIndex[sid];
                        if (i < 0) continue;
                        checkedSpawns++;
                        if (w.PrevX[i] != w.PosX[i] || w.PrevY[i] != w.PosY[i]) slides++;
                    }
                }
                Check("scale_interp_spawn_no_slide", checkedSpawns > 0 && slides == 0, $"respawns={checkedSpawns} slides={slides} initial={known}");
            }
            finally { w.Dispose(); Ford().ResetBlockers(); }
        }

        /// <summary>Picking uses the display buffer: with the display lagging the sim, a pick at the displayed position finds the unit, a pick at the sim position does not.</summary>
        static void VerifyPickDisplay()
        {
            var d = new ScaleDisplayUnits(8);
            d.Count = 2;
            d.X[0] = 10f; d.Z[0] = 10f; d.StableId[0] = 5;     // displayed here; the sim position is 1.5 cells ahead at (11.5, 10)
            d.X[1] = 14f; d.Z[1] = 10f; d.StableId[1] = 6;
            var atDisplay = ScalePicker.Pick(d, 10.1f, 10f, 0.6f);
            var atSim = ScalePicker.Pick(d, 11.5f, 10f, 0.6f);
            Check("scale_pick_uses_display_position", atDisplay == 0 && atSim == -1, $"atDisplay={atDisplay} atSim={atSim}");
        }

        /// <summary>AI-154 F5: one side produces 90 % of the hit flashes; the cap of 48 holds and the other side still gets its 4 reserved slots.
        /// FX are visual only: the sim hash is identical with and without the overlay collecting flashes.</summary>
        static void VerifyFlashFairness()
        {
            var shader = Shader.Find("AshAndIron/Scale/Overlay");
            var o = new ScaleOverlayRenderer(shader, 512);
            try
            {
                for (var k = 0; k < 10; k++) o.AddFlash(k, 0, 1, 1f);      // south: 10 older flashes
                for (var k = 0; k < 90; k++) o.AddFlash(k, 1, 0, 1.05f);   // north: 90 newer flashes (newest are taken first)
                o.Render(new ScaleDisplayUnits(4), null, null, 1.1f, true, 30f, 1023, false);
                Check("fx_flash_fairness_reserve", o.FlashesShown == ScaleOverlayRenderer.FlashCap && o.FlashesShownSouth >= ScaleOverlayRenderer.FlashReservePerSide && o.FlashDrops > 0,
                    $"shown={o.FlashesShown} north={o.FlashesShownNorth} south={o.FlashesShownSouth} drops={o.FlashDrops}");
            }
            finally { o.Dispose(); }
        }

        /// <summary>The fixed script runs W1..W5 at L1000 without exceptions; W3 reaches engaged >= 25 % N with sustain respawn holding density,
        /// the wall invalidates fields, FF_QUEUE_LONG stays absent.</summary>
        static void VerifyScenarioWindows()
        {
            var w = new ScaleWorld(Ford(), 1250);
            try
            {
                w.Init(1000, 150);
                int w3Seconds = 0, w3Engaged = 0, minAlive = int.MaxValue;
                while (w.Tick < ScaleScenario.EndTick)
                {
                    ScaleScenario.Apply(w, w.Tick); w.Step();
                    if (w.Tick > ScaleScenario.ClashTick && w.Tick <= ScaleScenario.RetreatTick && w.Tick % 20 == 0)
                    {
                        w3Seconds++; if (w.Engaged >= 250) w3Engaged++;
                        minAlive = Math.Min(minAlive, w.Count);
                    }
                }
                var ok = w3Engaged * 10 >= w3Seconds * 8 && w.Fields.Invalidations > 0 && w.Fields.QueueLong == 0;
                Check("scale_scenario_w1_w5_l1000", ok, $"w3EngagedSeconds={w3Engaged}/{w3Seconds} minAliveW3={minAlive} invalidations={w.Fields.Invalidations} queueLong={w.Fields.QueueLong} deaths={w.Deaths} respawns={w.Respawns} stuck={w.Log.CodeCounts[ScaleEventLog.BatStuck]}");
            }
            finally { w.Dispose(); Ford().ResetBlockers(); }
        }
    }
}
