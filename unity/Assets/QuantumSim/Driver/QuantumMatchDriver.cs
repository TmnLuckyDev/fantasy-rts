// AI-250b: the Quantum match behind IMatchSession. GameMode.Local: one machine, no Photon connection and no AppId; seat 1 is the in-sim computer (WorldComputerSeat1).
// The Runtime owns the frame loop and calls Update(dt) once per rendered frame; the QuantumRunner behaves as the SDK's own Update drives the session clock.
// Registered as "quantum" from this assembly at load, so the Runtime never references Quantum. A room-code match (AI-253) is the same driver with Mode Room.
namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using AshAndIron.Game.View;
    using AshAndIron.QuantumSim.View;
    using Photon.Deterministic;
    using Quantum;
    using UnityEngine;

    public sealed class QuantumMatchDriver : IMatchSession
    {
        public const string BackendName = "quantum";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => MatchBackends.Register(BackendName, () => new QuantumMatchDriver());

        readonly QuantumMatchView view = new QuantumMatchView();
        readonly QuantumCommandSink sink;
        QuantumRunner runner;
        string status = "";
        bool paused, stopped;
        int slot;
        GameObject host;

        public QuantumMatchDriver() { sink = new QuantumCommandSink(0, Send); }

        public string Name => BackendName;
        public IMatchView View => view;
        public IMatchCommandSink Sink => sink;
        public bool Running => runner != null && runner.Game != null && runner.Game.Frames.Predicted != null && !stopped;
        public string Status => status;

        public bool Paused
        {
            get => paused;
            set { if (paused == value) return; paused = value; if (runner != null) runner.IsSessionUpdateDisabled = value; }
        }

        DeterministicCommandSendResult Send(DeterministicCommand c)
        {
            var g = runner?.Game;
            return g == null || stopped ? DeterministicCommandSendResult.FailedTooBig : g.AddCommand(slot, c);
        }

        public bool Start(MatchSessionRequest r)
        {
            if (r.Mode != MatchSessionMode.Local) { status = "Room matches arrive with AI-253"; return false; }
            status = "starting"; stopped = false;
            var cfg = new RuntimeConfig
            {
                World = true,
                WorldMap = string.IsNullOrEmpty(r.Map) ? "first-land" : r.Map,
                WorldRace0 = string.IsNullOrEmpty(r.Race) ? "human" : r.Race,
                WorldRace1 = string.IsNullOrEmpty(r.Opponent) ? ((string.IsNullOrEmpty(r.Race) || r.Race == "human") ? "orc" : "human") : r.Opponent,
                WorldDifficulty = string.IsNullOrEmpty(r.Difficulty) ? "normal" : r.Difficulty,
                WorldComputerSeat1 = true
            };
            if (r.PopulationCap > 0) cfg.WorldPopulationCap = r.PopulationCap;
            if (r.Starting != null && r.Starting.Length >= 3) cfg.WorldStarting = new[] { r.Starting[0], r.Starting[1], r.Starting[2] };
            Run(cfg);
            return true;
        }

        async void Run(RuntimeConfig cfg)
        {
            try
            {
                host = new GameObject("AshAndIron Quantum match"); host.hideFlags = HideFlags.HideAndDontSave;
                QuantumCallback.Subscribe(host, (CallbackPollInput c) => { }); // the game takes commands only (the listener must be a UnityEngine.Object)
                var args = new SessionRunner.Arguments();
                args.InitForLocal(cfg);
                var started = (QuantumRunner)await SessionRunner.StartAsync(args);
                if (stopped) { started.Shutdown(); return; }
                runner = started;
                runner.Game.AddPlayer(new RuntimePlayer());
                if (paused) runner.IsSessionUpdateDisabled = true;
                status = "running";
            }
            catch (Exception e) { status = "Quantum match failed: " + e.Message; Debug.LogError("AI250B_SESSION_FAILED " + e); }
        }

        public void Update(float dt)
        {
            if (stopped || runner == null || runner.Game == null || runner.Game.Frames.Predicted == null) return;
            sink.Flush(); // orders reach the next sim step, in push order, each once
            view.Update(runner.Game);
            if (view.Outcome != ViewOutcome.None && status == "running") status = "ended";
        }

        public void Stop()
        {
            if (stopped) return; stopped = true; status = "";
            try { if (host != null) QuantumCallback.UnsubscribeListener(host); } catch { }
            if (host != null) UnityEngine.Object.Destroy(host);
            sink.Clear();
            if (runner != null) { try { runner.Shutdown(); } catch (Exception e) { Debug.LogWarning("AI250B_SHUTDOWN " + e.Message); } runner = null; }
        }
    }
}
