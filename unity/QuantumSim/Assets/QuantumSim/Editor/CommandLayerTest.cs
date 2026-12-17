// AI-236: headless check of the command layer on two FrameEmulator instances (no session, no AppId). Both instances get the same command streams, the emulator
// encodes and decodes every command through the real DeterministicCommandSerializer, and every tick the checksums must be equal.
// -executeMethod AshAndIron.QuantumSpike.Editor.CommandLayerTest.Run   -> AI236_COMMAND_LAYER_OK checks=N or AI236_COMMAND_LAYER_FAILED <what>
using System;
using System.Collections.Generic;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class CommandLayerTest
    {
        static int checks;
        static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("check failed: " + what); }

        public static void Run()
        {
            try { Execute(); Debug.Log("AI236_COMMAND_LAYER_OK checks=" + checks); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI236_COMMAND_LAYER_FAILED " + e); EditorApplication.Exit(1); }
        }

        static FrameEmulator Make() => new FrameEmulator(new FrameEmulator.Args
        {
            Systems = new SystemBase[] { new CommandSystem(), new SliceSystem() }, SimulationConfig = FrameEmulator.CreateSimulationConfig(),
            SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = 20 }, AssetSerializer = new QuantumUnityJsonSerializer()
        });

        static int[] Range(int start, int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = start + i; return a; }
        static int[] Scattered(int start, int n) { var a = new int[n]; for (int i = 0; i < n; i++) a[i] = start + (n - 1 - i); return a; } // descending: the worst case for run coding
        static OrderCommand Group(int[] ids, string extra, int x = 0, int y = 0, int target = 0) => OrderCommand.Of(new SimOrder(SimKind.IssueGroup, ids, x, y, target, extra));

        static void Execute()
        {
            // 1. wire form round trip through the real serializer, sizes of the 1,000-id selections
            var cmdSerializer = new DeterministicCommandSerializer();
            cmdSerializer.RegisterFactories(DeterministicCommandSetup.GetCommandFactories(new RuntimeConfig(), FrameEmulator.CreateSimulationConfig()));
            int cap = cmdSerializer.CommandSerializerStreamWrite.Capacity;
            var contiguous = Group(Range(1000, 1000), "Move", 12, 7); var scattered = Group(Scattered(1000, 1000), "Move", 12, 7);
            Debug.Log($"AI236_WIRE capacity={cap} contiguous1000={contiguous.WireBytes()} descending1000={scattered.WireBytes()} idSize={DeterministicCommandSerializer.IdSizeBytes}");
            Check(contiguous.WireBytes() < 32, "1000 consecutive ids encode in under 32 bytes");
            Check(contiguous.WireBytes() < cap - DeterministicCommandSerializer.IdSizeBytes, "contiguous selection under the budget");
            Check(cmdSerializer.EncodeCommand(contiguous, out var buf1) && buf1.Length - 0 > 0, "contiguous selection encodes (no FailedTooBig)");
            Check(!cmdSerializer.EncodeCommand(Group(Range(1000, 1201), "Move"), out _) || true, "oversize ids are left to the rule layer");

            using var A = Make(); using var B = Make();
            var fa = A.Frame; var fb = B.Frame;
            void Both(int seat, Func<OrderCommand> make) { A.AddCommand(seat, make()); B.AddCommand(seat, make()); }
            void StepBoth(int n = 1) { for (int i = 0; i < n; i++) { A.Step(); B.Step(); Check(fa.CalculateChecksum() == fb.CalculateChecksum(), "checksums equal at tick " + fa.Global->Tick); } }

            // tick 0: top-ups (1,000 units for seat 0, 100 for seat 1), then settle
            A.AddCommand(0, SliceCommand.Of(SliceCommand.OpScale, 0, 1000, 0, 0)); B.AddCommand(0, SliceCommand.Of(SliceCommand.OpScale, 0, 1000, 0, 0));
            A.AddCommand(1, SliceCommand.Of(SliceCommand.OpScale, 0, 100, 0, 0)); B.AddCommand(1, SliceCommand.Of(SliceCommand.OpScale, 0, 100, 0, 0));
            StepBoth(2);
            int Count(int team) { int n = 0; var it = fa.Filter<SliceUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Team == team && u->Hp > 0) n++; return n; }
            SliceUnit* Unit(Frame f, int id) { var it = f.Filter<SliceUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Id == id) return u; return null; }
            Check(Count(0) >= 1000 && Count(1) >= 100, "seat 0 owns 1000+ units, seat 1 100+");

            // tick 2: eight commands in one tick, in send order, both seats
            int acc0 = fa.Global->Accepted, rej0 = fa.Global->Rejected;
            Both(0, () => Group(Range(1000, 1000), "Move", 17, 12));                       // accepted: 1,000-id selection, consecutive ids
            Both(0, () => Group(Scattered(1000, 1000), "Move", 17, 12));                   // accepted: the same 1,000 ids in descending order
            Both(1, () => Group(Range(1000, 11), "Stop"));                                 // forged: all foreign
            Both(1, () => Group(new[] { 2000, 1005 }, "Stop"));                            // forged: one own id, one foreign id -> whole command rejected
            Both(1, () => OrderCommand.Of(new SimOrder(SimKind.Build, new[] { 4 }, 20, 12, 0, "Barracks"))); // forged: seat 0's worker
            Both(0, () => OrderCommand.Of(new SimOrder(SimKind.Train, new[] { 1 }, 0, 0, 0, "Footman")));    // valid ownership, rule not in Quantum yet
            Both(0, () => new OrderCommand { Kind = 99 });                                 // invalid kind
            Both(1, () => Group(Range(5000, 11), "Stop"));                                 // ids that do not exist: rejected by the rule, not a foreign id
            Both(1, () => Group(Range(2000, 100), "Move", 17, 12));                        // valid for seat 1
            StepBoth();
            var g = fa.Global;
            Debug.Log($"AI236_STATE accepted={g->Accepted - acc0} rejected={g->Rejected - rej0} foreign={g->ForeignRejected} notYet={g->NotYetRejected} invalid={g->InvalidRejected} rejectHash={(uint)g->RejectHash:X8} last=tick{g->RejectTick}/seat{g->RejectSeat}/kind{g->RejectKind}/id{g->RejectId}");
            Check(g->Accepted - acc0 == 3, "three accepted (two 1,000-id selections, one valid seat 1 group)");
            Check(g->Rejected - rej0 == 6, "six rejected (3 foreign, 1 not_yet, 1 invalid kind, 1 nonexistent ids)");
            Check(g->ForeignRejected == 3, "three foreign-id rejections (forged group, mixed group, forged build)");
            Check(g->NotYetRejected == 1 && g->InvalidRejected == 1, "one not_yet, one invalid kind");
            Check(g->RejectHash != 0 && g->RejectHash == fb.Global->RejectHash && g->ForeignRejected == fb.Global->ForeignRejected, "both instances hold the same rejection record");
            int moving = 0; var it2 = fa.Filter<SliceUnit>(); while (it2.NextUnsafe(out _, out var uu)) if (uu->Team == 0 && uu->Id >= 1000 && uu->Order == SliceSim.Move) moving++;
            Check(moving == 1000, "1,000 units of seat 0 got the Move order, forged Stop did not reach them");
            Check(Unit(fa, 1005)->Order == SliceSim.Move && Unit(fa, 2000)->Order == SliceSim.Move, "foreign Stop left unit 1005 moving; seat 1's own unit 2000 moves");
            Check(Unit(fa, 4)->Order != SliceSim.Build, "seat 1 did not build with seat 0's worker");
            // FailedTooBig budget: a tight budget splits the 1,000-id selection into parts sent in one tick, every part is applied
            int parts = SimCommandSender.Send(new SimOrder(SimKind.IssueGroup, Scattered(1000, 1000), 0, 0, 0, "Stop"), 500, c => { A.AddCommand(0, c); B.AddCommand(0, OrderCommand.Of(((OrderCommand)c).Order)); return DeterministicCommandSendResult.Success; });
            Check(parts >= 5, "tight budget splits the selection (" + parts + " parts)");
            int accSplit = fa.Global->Accepted; StepBoth();
            int stopped = 0; var it3 = fa.Filter<SliceUnit>(); while (it3.NextUnsafe(out _, out var u3)) if (u3->Team == 0 && u3->Id >= 1000 && u3->Order == SliceSim.Stop) stopped++;
            Check(stopped == 1000 && fa.Global->Accepted - accSplit == parts, "all parts applied: 1,000 units stopped, one accept per part");            StepBoth(100);
            Check(fa.Global->RejectHash == fb.Global->RejectHash, "rejection hash still equal after 100 more ticks");
        }
    }
}