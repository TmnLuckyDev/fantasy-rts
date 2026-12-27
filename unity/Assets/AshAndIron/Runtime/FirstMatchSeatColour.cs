using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using System.Runtime.CompilerServices;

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
        public const int Count = 6, ClearOwn = 6, ClearEnemy = 7, Slots = 8; // AI-473: the two clear side colours sit after the race palette
        public static readonly string[] Names = { "Cobalt", "Vermilion", "Violet", "Marigold", "Emerald", "Teal", "ClearOwn", "ClearEnemy" };
        static readonly int[] RaceDefault = { 0, 1, 3, 5, 2 }; // FirstMatchRaces.AllRaceIds order: human, orc, dwarf, elf, undead
        static readonly int[] cache = { 0, 1, 2, 3 };
        static string cacheR0 = "human", cacheR1 = "orc"; // the seat default until a match is observed

        static readonly ConditionalWeakTable<MatchState, int[]> roomColours = new ConditionalWeakTable<MatchState, int[]>();
        static bool roomCached;

        // Keep the opening palette on its two map corners. The room view projects the local corner as team 0.
        internal static void SetRoomSeats(MatchState state, RoomSetup setup, int localSeat, int round)
        {
            bool swapped = (round & 1) != 0;
            var palette = Resolve(setup.RaceFor(swapped ? 1 : 0), setup.RaceFor(swapped ? 0 : 1));
            roomColours.Add(state, localSeat == 0 ? palette : new[] { palette[1], palette[0] });
        }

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
            if (s != null && roomColours.TryGetValue(s, out var palette))
            {
                cache[0] = palette[0]; cache[1] = palette[1]; roomCached = true;
                return;
            }
            if (!roomCached && r0 == cacheR0 && r1 == cacheR1) return;
            roomCached = false;
            cacheR0 = r0; cacheR1 = r1; var c = Resolve(r0, r1); cache[0] = c[0]; cache[1] = c[1];
        }

        // Palette index of a team (teams past the two seats keep their own index).
        public static int Of(int team) => team == 0 || team == 1 ? (FirstMatchComfort.ClearColours ? ClearOwn + team : cache[team]) : (team & 3); // team 0 is the local seat
    }
}
