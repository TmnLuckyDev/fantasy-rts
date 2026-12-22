using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-353b computer_memory_section: the optional last-seen memory save section. Old saves load as version 0 with the same hash, a written section round-trips
// with a stable hash that differs from the empty one, and a wrong sectors length is an invalid save.
public static partial class FirstMatchFixtureVerifier
{
    private const string Ai353bDefaultMemory = ",\"computerMemory\":{\"version\":0,\"sectors\":[],\"scoutId\":0}"; // AI-353b: the empty block, just before twoSeats

    static void VerifyComputerMemorySection(System.Text.StringBuilder keys)
    {
        // 1. An old save (no key) loads unchanged: version 0, empty section, identical hash.
        var s = FirstMatchSimulation.NewMatch(); for (int t = 0; t < 60; t++) FirstMatchSimulation.Step(s);
        string json = JsonUtility.ToJson(s); True(json.Contains(Ai353bDefaultMemory), "computer_memory_section: the default JSON carries the empty block");
        var old = JsonUtility.FromJson<MatchState>(json.Replace(Ai353bDefaultMemory, ""));
        True(old.computerMemory != null && old.computerMemory.version == 0 && old.computerMemory.sectors.Length == 0 && old.computerMemory.scoutId == 0, "computer_memory_section: an old save loads with an empty version-0 section");
        ulong empty = MatchHash.Compute(s);
        Equal(empty, MatchHash.Compute(old), "computer_memory_section: the old save hashes the same");
        True(MatchSaveStore.IsValid(old), "computer_memory_section: the old save is valid");
        Equal(30, FirstMatchComputerMemory.SectorCount(s), "computer_memory_section: first-land has 6 x 5 sectors");

        // 2. A hand-built version-1 section round-trips with a stable hash that differs from the empty one.
        var w = JsonUtility.FromJson<MatchState>(json); w.computerMemory.version = 1; w.computerMemory.sectors = new int[90]; w.computerMemory.scoutId = 5;
        for (int i = 0; i < 90; i++) w.computerMemory.sectors[i] = i % 3 == 1 ? 40 + i : i * 7;
        True(MatchSaveStore.IsValid(w), "computer_memory_section: the written section is valid");
        ulong hw = MatchHash.Compute(w);
        var back = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(w));
        Equal(1, back.computerMemory.version, "computer_memory_section: version survives"); Equal(90, back.computerMemory.sectors.Length, "computer_memory_section: sectors survive"); Equal(5, back.computerMemory.scoutId, "computer_memory_section: scoutId survives");
        Equal(hw, MatchHash.Compute(back), "computer_memory_section: the round trip hashes the same");
        Equal(hw, MatchHash.Compute(w), "computer_memory_section: the hash is stable");
        True(hw != empty, "computer_memory_section: the written section changes the hash");
        w.computerMemory.sectors[4]++; True(MatchHash.Compute(w) != hw, "computer_memory_section: a sector value is hashed");

        // 3. A wrong sectors length (or a negative value) is an invalid save.
        var bad = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(back)); bad.computerMemory.sectors = new int[87];
        True(!MatchSaveStore.IsValid(bad), "computer_memory_section: a wrong sectors length is invalid");
        var neg = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(back)); neg.computerMemory.sectors[0] = -1;
        True(!MatchSaveStore.IsValid(neg), "computer_memory_section: a negative value is invalid");

        Debug.Log("AI353B_COMPUTER_MEMORY empty=" + empty.ToString("x16") + " written=" + hw.ToString("x16"));
        keys.Append(" computer_memory_section=1");
    }
}
