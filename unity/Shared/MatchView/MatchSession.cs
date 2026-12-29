using System;
using System.Collections.Generic;

namespace AshAndIron.Game.View
{
    // AI-250a: how a rule set that is not compiled into the main assembly (the Quantum driver) plugs into the match scene. The Runtime stays in Assembly-CSharp and cannot
    // be referenced by an asmdef, and the driver's own asmdef references Quantum and AshAndIron.QuantumSim.View, so the two meet here, in the one package both can see:
    // the driver registers a factory under a name (at load, from its own assembly) and the Runtime asks for a session by name. An unknown name means the C# oracle.
    public enum MatchSessionMode { Local = 0, Room = 1 } // Local: one machine, the seat 1 side is idle or the computer. Room: two players, joined by room code (D-256-01)

    public struct MatchSessionRequest
    {
        public MatchSessionMode Mode;
        public string RoomCode;      // Room only; "" creates a room
        public string Map, Race;     // the setup choice as the oracle's text ("" = default)
        public int Seed, LocalSeat;
        public string Opponent, Difficulty; // AI-250b: the opponent's race text ("" = the opposite race) and "easy" | "normal" | "hard"
        public bool Progression;
        public int[] Loadout0;             // AI-301g: the local player's saved hero kit as RuntimeConfig.WorldLoadout0; null = Standard
        public int PopulationCap;           // 0 = the rule default
        public int[] Starting;              // gold, wood, stone of both seats; null = the rule default
        public int[] Heroes;                // AI-459, Local: the starting heroes by seat (0 or 1); null = none
        public Func<string, int> HeroFor;   // AI-459, Room: this player's hero (0 or 1) for the race the room gives them, asked once per room
        public string HeroKitRuleVersion;
        public Func<string, int, string> HeroKitFor;
        public RoomKitStart.Decoder DecodeHeroKit;
        public string Rejoin;               // AI-481, Room: an UnfinishedMatch record to go back to
    }

    // One running match behind the seam. Update is called once per rendered frame by the owner: it advances the session clock (Quantum: QuantumRunner), refreshes the view
    // and flushes the sink. Nothing in here may run rule code of the oracle.
    public interface IMatchSession
    {
        string Name { get; }
        IMatchView View { get; }
        IMatchCommandSink Sink { get; }
        bool Running { get; }
        bool Paused { get; set; } // AI-250b: the HUD's pause stops the session clock (Quantum: the runner's session)
        string Status { get; } // "", "connecting", "waiting for room", "running", "ended", or a failure text for the HUD
        bool Start(MatchSessionRequest request);
        void Update(float deltaSeconds);
        void Stop();
    }

    // AI-470: what a running room session can say about its own health.
    public interface IRoomHealth
    {
        int ConfirmedTick { get; } // the last tick the server's input has confirmed (not the predicted one); -1 = none yet
        bool Connected { get; }
    }

    public static class MatchBackends
    {
        static readonly Dictionary<string, Func<IMatchSession>> factories = new Dictionary<string, Func<IMatchSession>>();
        public static void Register(string name, Func<IMatchSession> factory) { if (!string.IsNullOrEmpty(name) && factory != null) factories[name] = factory; }
        public static bool Has(string name) => name != null && factories.ContainsKey(name);
        public static IMatchSession Create(string name) => name != null && factories.TryGetValue(name, out var f) ? f() : null;
        public static int Count => factories.Count;
    }
}
