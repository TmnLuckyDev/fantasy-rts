// AI-249: the gates of the view seam, headless in the editor (FrameEmulator, no session, no AppId).
//   Run   : -executeMethod AshAndIron.QuantumSpike.Editor.ViewSeamGate.Run -viewScript a,b -viewOut x,y
//           plays each AI-221 script through two QuantumCommandSinks and writes the MatchViewText line of QuantumMatchView at tick 0 and after every tick, for the A/B compare
//           with the OracleRunner view output (Tools/view-ab.ps1). Also checks the sink (every order exactly once, nothing pending, callbacks once, a refused send is not retried)
//           and the interpolation (a unit that moved one cell is at the half way point at alpha 0.5, others stand on their cell).  -> AI249_VIEW_SEAM_OK ...
//   Bench : -executeMethod AshAndIron.QuantumSpike.Editor.ViewSeamGate.Bench [-viewTicks 200]  -> AI249_VIEW_FRAME_TIME units=200 / 1000 ...
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.View;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class ViewSeamGate
    {
        static string Arg(string name, string def = null) { var a = Environment.GetCommandLineArgs(); for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1]; return def; }
        static int checks;
        static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("check failed: " + what); }

        public static void Run()
        {
            try
            {
                var scripts = Arg("-viewScript").Split(','); var outs = Arg("-viewOut").Split(',');
                if (scripts.Length != outs.Length) throw new ArgumentException("-viewScript and -viewOut need the same number of files");
                for (int i = 0; i < scripts.Length; i++) Ab(scripts[i], outs[i]);
                SinkOnce(); Debug.Log("AI249_VIEW_SEAM_OK checks=" + checks); EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("AI249_VIEW_SEAM_FAILED " + e); EditorApplication.Exit(1); }
        }

        static MatchOrder Of(SimOrder o) => new MatchOrder(o.Kind, o.Ids, o.X, o.Y, o.Target, o.Extra, o.X2, o.Y2);

        static void Ab(string scriptPath, string outPath)
        {
            var script = SimScript.Parse(File.ReadAllText(scriptPath)); int ticks = script.Ticks;
            using var emulator = WorldParity.Make(script); var f = emulator.Frame;
            var sinks = new QuantumCommandSink[2];
            for (int seat = 0; seat < 2; seat++) { int s = seat; sinks[s] = new QuantumCommandSink(s, c => { emulator.AddCommand(s, c); return DeterministicCommandSendResult.Success; }); }
            var view = new QuantumMatchView(); var text = new StringBuilder(); var o = new StringBuilder();
            view.Update(f, f, 0f, true); o.Append(MatchViewText.Line(view, text)).Append('\n');
            var last = new Dictionary<int, (int x, int y)>(); int smoothed = 0, events = 0;
            for (int t = 0; t < ticks; t++)
            {
                script.Feed(t, (seat, order) => sinks[seat].Submit(Of(order)));
                for (int s = 0; s < 2; s++) sinks[s].Flush();
                emulator.Step(); f = emulator.Frame;
                view.Update(f, f, 0f); o.Append(MatchViewText.Line(view, text)).Append('\n'); events += view.Events.Count;
                view.Update(f, f, 0.5f); // same tick again: only the smoothing changes
                for (int i = 0; i < view.UnitCount; i++)
                {
                    var u = view.Unit(i);
                    if (last.TryGetValue(u.Id, out var p) && Math.Abs(u.X - p.x) <= 1 && Math.Abs(u.Y - p.y) <= 1)
                    {
                        Check(u.Fx == p.x + (u.X - p.x) * 0.5f && u.Fy == p.y + (u.Y - p.y) * 0.5f, "smoothing at alpha 0.5, unit " + u.Id + " tick " + (t + 1));
                        if (u.X != p.x || u.Y != p.y) smoothed++;
                    }
                    else Check(u.Fx == u.X && u.Fy == u.Y, "a new or jumped unit is not smoothed, unit " + u.Id);
                }
                last.Clear(); for (int i = 0; i < view.UnitCount; i++) { var u = view.Unit(i); last[u.Id] = (u.X, u.Y); }
            }
            File.WriteAllText(outPath, o.ToString(), new UTF8Encoding(false));
            Check(sinks[0].Pending == 0 && sinks[1].Pending == 0 && sinks[0].Failed + sinks[1].Failed == 0, "nothing pending, nothing failed: " + scriptPath);
            Check(sinks[0].Sent + sinks[1].Sent == script.Rows.Count && sinks[0].Submitted + sinks[1].Submitted == script.Rows.Count, "every scripted order sent exactly once: " + script.Rows.Count);
            Check(smoothed > 0, "the script moves units (smoothed " + smoothed + ")");
            Debug.Log($"AI249_VIEW_AB_QUANTUM script={Path.GetFileName(scriptPath)} lines={ticks + 1} orders={script.Rows.Count} smoothed={smoothed} events={events}");
        }

        static void SinkOnce()
        {
            var script = SimScript.Parse("AIREPLAY 1\nsetup human orc normal nocomputer\nsettings first-land 500 180,110,60 0,0,0 0,0,0 0\nticks 5\nevery 1\n");
            using var emulator = WorldParity.Make(script); int sent = 0; bool refuse = false;
            var sink = new QuantumCommandSink(0, c => { if (refuse) return DeterministicCommandSendResult.FailedTooBig; emulator.AddCommand(0, c); sent++; return DeterministicCommandSendResult.Success; }, 64);
            int done = 0, follow = 0; OrderResult[] got = null;
            sink.SubmitBatch(new[] { new MatchOrder(SimKind.Issue, new[] { 2 }, 6, 10, 0, "Move"), new MatchOrder(SimKind.Issue, new[] { 3 }, 6, 16, 0, "Move"), new MatchOrder(SimKind.Issue, new[] { 4 }, 8, 15, 0, "Move") },
                rs => { done++; got = rs; sink.Submit(new MatchOrder(SimKind.Issue, new[] { 5 }, 9, 12, 0, "Move"), (a, b) => follow++); });
            Check(sink.Pending == 1 && sent == 0, "Submit only queues");
            Check(sink.Flush() == 4 && sent == 4 && done == 1 && follow == 1 && sink.Pending == 0, "the batch and the follow-up of its callback go out in one Flush, callbacks once");
            Check(sink.Flush() == 0 && sent == 4 && done == 1, "a second Flush sends nothing (no double orders)");
            Check(got.Length == 3 && got[0].Text == "" && got[0].Reason == "sent", "result of a sent order");
            refuse = true; int failed = 0; sink.Submit(new MatchOrder(SimKind.Issue, new[] { 2 }, 5, 10, 0, "Move"), (t, r) => { if (t == "send_failed") failed++; });
            sink.Flush(); refuse = false; sink.Flush();
            Check(failed == 1 && sent == 4 && sink.Failed == 1 && sink.Pending == 0, "a refused send is reported once and never retried");
            emulator.Step(); var f = emulator.Frame; var view = new QuantumMatchView(); view.Update(f, f, 0f, true);
            Check(f.Global->Accepted == 4, "the four orders reached the rules once each (accepted " + f.Global->Accepted + ")");
            // a forged order of the other seat is rejected by the layer and shows up as an OrderRejected event from the verified frame
            var forged = new QuantumCommandSink(1, c => { emulator.AddCommand(1, c); return DeterministicCommandSendResult.Success; });
            forged.Submit(new MatchOrder(SimKind.Issue, new[] { 2 }, 1, 1, 0, "Move")); forged.Flush(); emulator.Step(); f = emulator.Frame;
            view.Update(f, f, 0f); bool rej = false; foreach (var e in view.Events) if (e.Kind == ViewEventKind.OrderRejected && e.Seat == 1 && e.Label == SimCommands.Foreign) rej = true;
            Check(rej, "a foreign-id order comes back as an OrderRejected event (foreign_id)");
        }

        public static void Bench()
        {
            try
            {
                int ticks = int.Parse(Arg("-viewTicks", "200"));
                foreach (int units in new[] { 200, 1000 }) One(units / 2, ticks);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("AI249_VIEW_FRAME_TIME_FAILED " + e); EditorApplication.Exit(1); }
        }

        static double Pct(List<double> l, double p) { var a = l.ToArray(); Array.Sort(a); return a[Math.Min(a.Length - 1, (int)(a.Length * p))]; }
        static double Avg(List<double> l) { double s = 0; foreach (var v in l) s += v; return s / l.Count; }

        static void One(int perTeam, int ticks)
        {
            var script = SimScript.Parse("AIREPLAY 1\nsetup human orc normal nocomputer\nsettings twinmere-basin 500 180,110,60 0,0,0 0,0,0 0\nticks 1\nevery 1\n");
            using var emulator = WorldParity.Make(script);
            var f = emulator.Frame; var nav = WorldNav.Get(f.Global->WMap); nav.Base(0, out int b0x, out int b0y); nav.Base(1, out int b1x, out int b1y);
            var ids = new List<int>[2] { new List<int>(), new List<int>() };
            for (int seat = 0; seat < 2; seat++)
            {
                int bx = seat == 0 ? b0x : b1x, by = seat == 0 ? b0y : b1y; var all = new List<long>();
                for (int y = 1; y < nav.H - 1; y++) for (int x = 1; x < nav.W - 1; x++) if (nav.Passable(x, y) && (x != bx || y != by)) all.Add((long)((x - bx) * (x - bx) + (y - by) * (y - by)) << 20 | (long)(y << 10) | (long)x);
                all.Sort();
                for (int i = 0; i < perTeam && i < all.Count; i++) { int c = (int)(all[i] & 0xFFFFF); int id = f.Global->NextId++; WorldSim.Spawn(f, id, seat, i % 5 == 3 ? WorldRules.Polearm : i % 5 == 4 ? WorldRules.Ranged : WorldRules.Blade, c & 1023, c >> 10); ids[seat].Add(id); }
            }
            var goals = new List<int>(); for (int y = 3; y < nav.H - 3; y += 4) for (int x = 3; x < nav.W - 3; x += 5) if (nav.Passable(x, y) && nav.Passable(x + 1, y) && nav.Passable(x, y + 1)) goals.Add(y * 1024 + x);
            var view = new QuantumMatchView(); var tickMs = new List<double>(); var frameMs = new List<double>(); var sw = new Stopwatch(); int seed = 777, phase = -1; float sink = 0; int alive = 0;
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
                emulator.Step(); f = emulator.Frame;
                sw.Restart(); view.Update(f, f, 0f); sw.Stop(); if (t >= 20) tickMs.Add(sw.Elapsed.TotalMilliseconds); // a new tick: read the frame, derive events
                for (int k = 1; k <= 3; k++) // three render frames per tick at 60 Hz on a 20 Hz sim: smoothing and one pass over every unit
                {
                    sw.Restart(); view.Update(f, f, k / 3f); for (int i = 0; i < view.UnitCount; i++) { var u = view.Unit(i); sink += u.Fx + u.Fy; } sw.Stop(); if (t >= 20) frameMs.Add(sw.Elapsed.TotalMilliseconds);
                }
                alive = view.UnitCount + view.BuildingCount;
            }
            Debug.Log($"AI249_VIEW_FRAME_TIME units={2 * perTeam} alive={alive} ticks={ticks} tick_update_ms avg={Avg(tickMs):F3} p95={Pct(tickMs, .95):F3} max={Pct(tickMs, 1):F3} render_frame_ms avg={Avg(frameMs):F4} p95={Pct(frameMs, .95):F4} max={Pct(frameMs, 1):F4} (editor Mono, FrameEmulator, sim step excluded) {sink > -1}");
        }
    }
}
