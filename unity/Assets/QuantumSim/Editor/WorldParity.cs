// AI-237: the Quantum side of the P1 area scripts, headless in the editor (batchmode, no session, no AppId). An AI-221 format script (AIREPLAY 1) is played through
// the real command layer on Quantum.Testing.FrameEmulator with CommandSystem + WorldSystem, and the version 2 summary (WorldSummary) is written, one JSON row per
// checkpoint, to be compared with the OracleRunner output by Tools/compare-summary.mjs.
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldParity.Run -parityScript <file> -parityOut <file>   -> AI237_WORLD_PARITY_DONE ticks=N ...
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldParity
    {
        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        public static void Run()
        {
            try { Execute(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI237_WORLD_PARITY_FAILED " + e); EditorApplication.Exit(1); }
        }

        public static RuntimeConfig ConfigOf(SimScript s) => new RuntimeConfig
        {
            World = true, WorldMap = s.Map, WorldRace0 = s.PlayerRace, WorldRace1 = s.OpponentRace, WorldDifficulty = s.Difficulty, WorldComputerSeat1 = !s.NoComputer,
            WorldPopulationCap = s.PopulationCap, WorldStarting = s.Starting, WorldStock = s.Stock, WorldWorkers = s.Workers, WorldProgression = s.Progression, WorldRuleset = s.Ruleset, WorldHeroes = s.Heroes, WorldLoadout0 = s.Loadout0 ?? new int[0], WorldLoadout1 = s.Loadout1 ?? new int[0] /* empty, not null: as the config arrives online */, WorldStandardKit = s.StandardKit
        };

        // AI-239: the script's `spawn` rows (extra units at tick 0, ids from NextId) are added here, so every caller sees the same start as the oracle runner.
        // For fixtures in the main editor assembly, which has no unsafe code.
        public static unsafe void SetHeroXp(Frame frame, int slot, int xp) => frame.Global->WHeroXp[slot] = xp;

        public static FrameEmulator Make(SimScript s, RuntimeConfig config = null) // AI-248a: optional config (nav ruleset)
        {
            var e = Create(s, config); var frame = e.Frame;
            foreach (var sp in s.Spawns) WorldSim.Spawn(frame, frame.Global->NextId++, sp.Seat, sp.Role, sp.X, sp.Y);
            return e;
        }

        static FrameEmulator Create(SimScript s, RuntimeConfig config = null) => new FrameEmulator(new FrameEmulator.Args
        {
            Systems = new SystemBase[] { new CommandSystem(), new SliceSystem(), new WorldSystem() }, SimulationConfig = FrameEmulator.CreateSimulationConfig(), RuntimeConfig = config ?? ConfigOf(s),
            SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = 20 }
        });

        // AI-454: the `defend` row (the oracle runner does the same). First Land cells are y * 64 + x.
        static unsafe void ExpiringDefend(Frame f, SimScript.Defend d, int tick)
        {
            var it = f.Filter<WorldUnit>();
            while (it.NextUnsafe(out _, out var u))
                if (u->Id == d.Id) { u->Order = WorldSim.Defend; u->Work = 0; u->Cargo = u->Y * 64 + u->X; u->Queued = tick; u->FightHome = d.HomeY * 64 + d.HomeX + 1; }
        }

        static void Execute()
        {
            // several scripts in one Unity start: -parityScript a,b,c -parityOut x,y,z
            var scripts = Arg("-parityScript").Split(','); var outs = Arg("-parityOut").Split(',');
            if (scripts.Length != outs.Length) throw new ArgumentException("-parityScript and -parityOut need the same number of files");
            bool stats = Arg("-parityStats") == "1";
            for (int i = 0; i < scripts.Length; i++) One(scripts[i], outs[i], stats);
        }

        static void One(string scriptPath, string outPath, bool stats)
        {
            var script = SimScript.Parse(File.ReadAllText(scriptPath)); int ticks = script.Ticks, every = script.Every;
            using var emulator = Make(script);
            var frame = emulator.Frame; var o = new StringBuilder();
            o.Append(WorldSummary.Header(frame, ticks, every, false)).Append('\n').Append(WorldSummary.Row(frame, 0, stats)).Append('\n');
            var sw = new Stopwatch(); double total = 0;
            for (int t = 0; t < ticks; t++)
            {
                script.Feed(t, (seat, order) => emulator.AddCommand(seat, OrderCommand.Of(order)));
                foreach (var d in script.Defends) if (d.Tick == t) ExpiringDefend(emulator.Frame, d, t);
                sw.Restart(); emulator.Step(); sw.Stop(); total += sw.Elapsed.TotalMilliseconds;
                if ((t + 1) % every == 0 || t + 1 == ticks) o.Append(WorldSummary.Row(frame, t + 1, stats)).Append('\n');
            }
            File.WriteAllText(outPath, o.ToString(), new UTF8Encoding(false));
            Debug.Log($"AI237_WORLD_PARITY_DONE script={Path.GetFileName(scriptPath)} ticks={ticks} map={WorldNav.MapIds[frame.Global->WMap]} accepted={frame.Global->Accepted} rejected={frame.Global->Rejected} notYet={frame.Global->NotYetRejected} ms_per_tick_avg={total / ticks:F4}");
        }
    }
}
