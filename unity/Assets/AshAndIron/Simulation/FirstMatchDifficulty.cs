using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-094 (D7, D-130-06): the computer difficulty table, read from s.seats.difficulty. No economy or bank bonus at any
    // difficulty; an unknown or missing value is Normal. Normal equals the AI-009 values the script always used.
    public static class FirstMatchDifficulty
    {
        public readonly struct Knobs
        {
            public readonly int ThinkTicks, FirstWaveTick, WaveSize, BladeTarget; public readonly bool WorkerPreference;
            public Knobs(int thinkTicks, int firstWaveTick, int waveSize, int bladeTarget, bool workerPreference)
            { ThinkTicks = thinkTicks; FirstWaveTick = firstWaveTick; WaveSize = waveSize; BladeTarget = bladeTarget; WorkerPreference = workerPreference; }
        }

        public static readonly Knobs Easy = new Knobs(40, 2240, 2, 3, false), Normal = new Knobs(20, 1600, 2, 3, false), Hard = new Knobs(20, 1240, 3, 4, true);

        public static Knobs Of(string difficulty) => difficulty == MatchSetup.Easy ? Easy : difficulty == MatchSetup.Hard ? Hard : Normal;
        public static Knobs Of(MatchState s) => Of(s != null && s.seats != null ? s.seats.difficulty : null);
        public static int ThinkTicks(MatchState s) => Of(s).ThinkTicks;
        public static int FirstWaveTick(MatchState s) => Of(s).FirstWaveTick;
        public static int WaveSize(MatchState s) => Of(s).WaveSize;
        public static int BladeTarget(MatchState s) => Of(s).BladeTarget;
        public static bool WorkerPreference(MatchState s) => Of(s).WorkerPreference;
    }
}
