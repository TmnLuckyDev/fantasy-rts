// AI-301d: a session replay with hero kits. A loadout script is played while its commands are recorded, the recording is parsed and played again, and both
// runs must give the same frame checksum on every tick (learned skills, cooldowns and kit effects live in the frame). The recording is also written out, so
// the oracle runner can play it.
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldKitReplayTest.Run [-kitRecording <file>]   -> AI301D_KIT_REPLAY_OK ticks=N or AI301D_KIT_REPLAY_FAILED <what>
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Quantum;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldKitReplayTest
    {
        public static void Run()
        {
            try { Execute(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI301D_KIT_REPLAY_FAILED " + e); EditorApplication.Exit(1); }
        }

        static void Execute()
        {
            var args = Environment.GetCommandLineArgs();
            int commands = 0, ticks = 0;
            foreach (var name in new[] { "p1-loadout-banner.replay", "p1-loadout-warchief-b.replay" })
            {
                var path = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", name);
                var script = SimScript.Parse(File.ReadAllText(path));
                var live = Play(script, out string recording, out int count);
                if (!recording.Contains("\nloadout 0 ") || !recording.Contains(" LearnSkill ") || !recording.Contains(" SkillCast ")) throw new Exception(name + ": the recording has no kit");
                var again = Play(SimScript.Parse(recording), out _, out _);
                for (int t = 0; t < live.Count; t++)
                    if (live[t] != again[t]) throw new Exception(name + ": replay differs at tick " + (t + 1));
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-kitRecording") File.WriteAllText(args[i + 1] + "-" + name, recording, new UTF8Encoding(false));
                commands += count; ticks += live.Count;
            }
            Debug.Log("AI301D_KIT_REPLAY_OK ticks=" + ticks + " commands=" + commands);
            VerifyHeroBuyback();
        }

        static void VerifyHeroBuyback()
        {
            var path = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", "ai-586-hero-buy-back.replay");
            using var emulator = WorldParity.Make(SimScript.Parse(File.ReadAllText(path)));
            var frame = emulator.Frame;
            WorldUnit** units = stackalloc WorldUnit*[WorldSim.MaxActors];
            EntityRef* entities = stackalloc EntityRef[WorldSim.MaxActors];
            var actors = new WorldSim.Actors { A = units, E = entities };
            const int seat = 0, hall = 1, skill = 20;
            const string heroKind = "Aldren the Warden", otherKind = "Nera the Pathfinder";
            void Check(bool ok, string description)
            {
                if (!ok) throw new Exception("AI-586 Quantum buyback: " + description);
            }

            WorldSim.Collect(frame, &actors);
            int heroId = frame.Global->WLiveHeroId[seat];
            var hero = WorldSim.Find(&actors, heroId);
            Check(hero != null && WorldProgression.HallLevel(frame, seat) == 1, "starting hero and Hall 1");
            frame.Global->WHeroXp[0] = 240;
            Check(WorldSim.LearnSkill(frame, seat, skill) == "" && WorldSim.LearnSkill(frame, seat, skill + 100) == "", "learned rank 2");
            hero->Hp = 0;
            frame.Global->WUsed[seat]--;
            emulator.Step();

            WorldSim.Collect(frame, &actors);
            Check(BuildRules.Train(frame, &actors, seat, hall, otherKind) == "hall_tier", "the other hero still needs Hall 3");
            Check(!WorldSim.FallenHero(frame, 1, WorldRules.Vanguard), "the other seat has no fall");
            Check(WorldSim.LearnSkill(frame, seat, 21) == "hero_dead", "learning waits until return");
            int gold = frame.Global->Bank[0], wood = frame.Global->Bank[1];
            Check(BuildRules.Train(frame, &actors, seat, hall, heroKind) == "", "Hall 1 accepts buyback");
            Check(frame.Global->Bank[0] == gold - 460 && frame.Global->Bank[1] == wood - 80, "full price");
            Check(BuildRules.Train(frame, &actors, seat, hall, heroKind) == "hero_limit", "one hero queued");

            int trainingTicks = WorldRules.Row(frame.Global->WRace[seat], WorldRules.Vanguard).Ticks;
            for (int i = 1; i < trainingTicks; i++) emulator.Step();
            Check(frame.Global->WLiveHeroId[seat] == heroId, "full training time");
            emulator.Step();
            int returnedId = frame.Global->WLiveHeroId[seat];
            WorldSim.Collect(frame, &actors);
            var returned = WorldSim.Find(&actors, returnedId);
            Check(returnedId != heroId && returned != null && returned->Role == WorldRules.Vanguard, "same hero kind returns");
            Check(WorldSim.HeroXpAt(frame, 0) == 240 && WorldSim.LearnSkill(frame, seat, skill + 100) == "already_learned", "XP and rank 2 preserved");
            Debug.Log("AI586_QUANTUM_HERO_BUYBACK_OK");
        }

        static List<ulong> Play(SimScript script, out string recording, out int commands)
        {
            using var emulator = WorldParity.Make(script);
            var frame = emulator.Frame;
            var recorder = new QuantumCommandRecorder(script, frame.Number);
            var checksums = new List<ulong>(script.Ticks);
            for (int tick = 0; tick < script.Ticks; tick++)
            {
                script.Feed(tick, (seat, order) => emulator.AddCommand(seat, OrderCommand.Of(order)));
                emulator.Step();
                recorder.RecordFrame(frame);
                checksums.Add((ulong)frame.CalculateChecksum());
            }
            recording = recorder.Complete();
            commands = recorder.CommandCount;
            return checksums;
        }
    }
}
