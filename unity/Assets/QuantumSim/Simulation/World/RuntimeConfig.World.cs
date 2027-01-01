// AI-237: the match setup of a world match (the Quantum twin of the oracle's MatchSetup + MatchSettings). It lives in a second partial of RuntimeConfig inside the
// tracked simulation folder (the SDK's RuntimeConfig.User.cs is not tracked). Public fields only: the SDK serialises the config as JSON for the session.
// World = false (the default) keeps the AI-224 spike slice, so the slice scale bench and the spike client are unchanged.
using System;

namespace Quantum
{
    public partial class RuntimeConfig
    {
        public bool World;
        public string WorldMap = "first-land";
        public string WorldRace0 = "human";
        public string WorldRace1 = "orc";
        public string WorldDifficulty = "normal";
        public bool WorldComputerSeat1 = true;
        public int WorldPopulationCap = 500;
        public int[] WorldStarting = { 180, 110, 60 };
        public int[] WorldStock = { 0, 0, 0 };
        public int[] WorldWorkers = { 0, 0, 0 };
        public bool WorldProgression;
        public int[] WorldHeroes; // AI-459: starting heroes by seat (MatchSettings.heroes); null or not 2 entries = none
        public string WorldRuleset; // Optional generated ruleset for Hall progression and hero unlocks.
        public string WorldNavRuleset = "oracle"; // AI-248a: "oracle" (First Land, AI-009 and every oracle-parity script) or "skirmish" (hop fields, FF-to-SLOT); anything else plays oracle
        public int[] WorldLoadout0, WorldLoadout1; // AI-301c: per seat { hero, skill 1-4, rank 1-4, talent, relic }; null = today's hero
        public bool WorldStandardKit; // AI-301i: a seat without a loadout takes the Standard kit of its starting hero (WorldHeroes)
        public int WorldNavGroupCap = 200; // AI-248b: soft cap of units per Skirmish group order (ruleset value, copied into the checksummed global)

        public bool MatchesRoomWorld(RuntimeConfig expected, int? seed) =>
            expected != null && World && !WorldComputerSeat1 && !WorldProgression &&
            WorldMap == expected.WorldMap && WorldRace0 == expected.WorldRace0 && WorldRace1 == expected.WorldRace1 &&
            WorldRuleset == expected.WorldRuleset && WorldDifficulty == expected.WorldDifficulty &&
            WorldNavRuleset == expected.WorldNavRuleset && WorldNavGroupCap == expected.WorldNavGroupCap &&
            WorldPopulationCap == expected.WorldPopulationCap && (!seed.HasValue || Seed == seed.Value) &&
            WorldStarting.AsSpan().SequenceEqual(expected.WorldStarting) &&
            WorldStock.AsSpan().SequenceEqual(expected.WorldStock) && WorldWorkers.AsSpan().SequenceEqual(expected.WorldWorkers);
    }
}
