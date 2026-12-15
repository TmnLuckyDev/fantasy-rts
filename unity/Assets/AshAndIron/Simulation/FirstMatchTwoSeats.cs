using System;

namespace AshAndIron.Game.Rules
{
    // AI-222 (Q-P5): a second human seat. `humanSeat1 = 1` means no computer plays seat 1: Step never thinks for it and seat 1 uses the
    // same rules as seat 0 (build, walls, explore, ferry, deposits) with its OWN persisted fog (`fog1`). `humanVisibility` stays the seat-0
    // fog and is not renamed, so saves and pins are unchanged. Version 0 (default, old saves) = the computer plays seat 1 and fog1 is empty.
    [Serializable]
    public sealed class MatchTwoSeats
    {
        public int version;                    // FirstMatchTwoSeats.Version = 1 once enabled; 0 = default
        public int humanSeat1;                 // 1 = seat 1 is a human
        public int[] fog1 = new int[0];        // seat-1 fog (0 unexplored, 1 explored, 2 visible), sized like humanVisibility
    }

    public static class FirstMatchTwoSeats
    {
        public const int Version = 1;

        public static bool Human1(MatchState s) => s != null && s.twoSeats != null && s.twoSeats.humanSeat1 == 1;

        // Seat 0 is always a human seat; seat 1 only in no-computer mode. The fog readers and the build path branch on this, never on the race.
        public static bool HumanSeat(MatchState s, int team) => team == FirstMatchRaces.PlayerTeam || (team == FirstMatchRaces.ComputerTeam && Human1(s));

        // The persisted fog of a human seat (the seat-0 alias humanVisibility for seat 0).
        public static int[] FogOf(MatchState s, int team) => team == FirstMatchRaces.ComputerTeam && Human1(s) ? s.twoSeats.fog1 : s.humanVisibility;

        // Starts no-computer mode on a fresh or loaded state: seat 1 gets its own fog, seeded from its own units.
        public static void Enable(MatchState s)
        {
            if (s.twoSeats == null) s.twoSeats = new MatchTwoSeats();
            s.twoSeats.version = Version; s.twoSeats.humanSeat1 = 1;
            s.humanVisibility = FirstMatchTerrain.EnsureFog(s);
            FirstMatchTerrain.RecomputeFog(s);
        }
    }
}
