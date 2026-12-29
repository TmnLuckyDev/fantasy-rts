using System;

namespace AshAndIron.Game.Rules
{
    // AI-093A: the pre-match choice, from the player's point of view. Pure data, safe to store with JsonUtility
    // (PlayerPrefs). The Simulation resolves it into seats: the player always holds seat 0 (west), the computer seat 1.
    [Serializable]
    public sealed class MatchSetup
    {
        public const string Human = "human", Orc = "orc", DefaultOpponent = "";
        public const string Easy = "easy", Normal = "normal", Hard = "hard";
        public string playerRace = Human;          // "human" | "orc"
        public string opponentRace = DefaultOpponent; // "" = the opposite race; "human" | "orc"
        public string difficulty = Normal;         // "easy" | "normal" | "hard"
        // AI-136: the computer's play style; "" = Balanced, the computer as it was before styles.
        public const string Balanced = "", Rush = "rush", Defensive = "defensive", Counter = "counter", Expansion = "expansion";
        public string computerStyle = Balanced;
        public bool computerSeat1 = true;          // AI-222 (Q-P5): false = seat 1 is a second human; Step then never thinks for it
        [NonSerialized] public HeroLoadout loadout0, loadout1; // AI-301c: the chosen hero kit by seat, null = none. Not stored here (HeroProfileStore keeps it)
        [NonSerialized] public bool standardKit;                // AI-301i: a seat without a loadout takes its starting hero's Standard kit (every normal match)
    }
}
