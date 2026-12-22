using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-319: the seat colour follows the race, never the seat index. Presentation only (the rules never read it, saves never store it).
    // Palette order: 0 Cobalt, 1 Vermilion, 2 Violet, 3 Marigold, 4 Emerald, 5 Teal.
    // Race defaults: Human Cobalt, Orc Vermilion, Dwarf Marigold, Elf Teal (AI-377, was Emerald; Teal hue 194 against Cobalt hue 220 separates by value), Undead Violet.
    // AI-377: the Elf mirror spare is Emerald (a Teal+1 wrap would land on Cobalt, which is close to Teal in hue).
    // A later seat that would repeat an earlier colour takes the next palette colour not in use (Human mirror: Cobalt and Vermilion; Orc mirror: Vermilion and Violet),
    // so the two players of a PvP match always see two different colours. The player seat (team 0) is resolved first, so its colour never changes with the opponent.
    public static class FirstMatchSeatColour
    {
        public const int Count = 6;
        public static readonly string[] Names = { "Cobalt", "Vermilion", "Violet", "Marigold", "Emerald", "Teal" };
        static readonly int[] RaceDefault = { 0, 1, 3, 5, 2 }; // FirstMatchRaces.AllRaceIds order: human, orc, dwarf, elf, undead
        static readonly int[] cache = { 0, 1, 2, 3 };
        static string cacheR0 = "human", cacheR1 = "orc"; // the seat default until a match is observed

        public static int DefaultFor(string race) => RaceDefault[FirstMatchRaces.RaceIndex(race)];

        // Colours of the two seats for their races; pure, used by the fixtures.
        public static int[] Resolve(string race0, string race1)
        {
            var a = DefaultFor(race0); var b = DefaultFor(race1);
            while (b == a) b = a == 5 ? 4 : (b + 1) % Count; // AI-377: Teal mirror takes Emerald
            return new[] { a, b };
        }

        // Refresh the per-team cache from the seats; cheap enough to call every frame (it rebuilds only when the pair of races changes).
        public static void Observe(MatchState s)
        {
            var r0 = FirstMatchRaces.RaceOf(s, 0); var r1 = FirstMatchRaces.RaceOf(s, 1);
            if (r0 == cacheR0 && r1 == cacheR1) return;
            cacheR0 = r0; cacheR1 = r1; var c = Resolve(r0, r1); cache[0] = c[0]; cache[1] = c[1];
        }

        // Palette index of a team (teams past the two seats keep their own index).
        public static int Of(int team) => team == 0 || team == 1 ? cache[team] : (team & 3);
    }
}
