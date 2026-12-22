using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-350: the skirmish computer's wave leaves on strength (HP x damage) against the defence it sees, with a timer fallback,
// reinforcement of a live wave and a cap at the wave size. Prints the AI350_ pin lines and appends wave_by_strength=1.
public static partial class FirstMatchFixtureVerifier
{
    // Skirmish at tick 1500 (Normal first wave): 4 more computer Grunts (10 in the army, wave = the first 7 by id, 3 guard) and `seen` Footmen
    // of the player standing 7 to 8 cells from the computer Hall (outside home defence) in the sight of the first new Grunt. x = 73/74, y = 26..31.
    static MatchState WaveSetup(string difficulty, int seen, int footX = 73)
    {
        var s = Skirmish(MatchSetup.Human, difficulty); const int c = FirstMatchRaces.ComputerTeam; s.tick = 1500;
        for (int i = 0; i < 4; i++) FirstMatchSimulation.Add(s, s.nextId++, c, "Grunt", i == 0 ? 75 : 82 + i, i == 0 ? 28 : 31, FirstMatchRaces.SpawnHp("Grunt"));
        for (int i = 0; i < seen; i++) FirstMatchSimulation.Add(s, s.nextId++, 0, "Footman", footX + i / 6, 26 + i % 6, FirstMatchRaces.SpawnHp("Footman"));
        return s;
    }

    static int RaidCount(MatchState s) => s.units.FindAll(u => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && u.order == "Raid").Count;

    static void VerifyWaveStrength(System.Text.StringBuilder keys)
    {
        Equal("200,3600,150,2400,120,1800", FirstMatchComputer.Easy.MarginPercent + "," + FirstMatchComputer.Easy.HoldTicks + "," + FirstMatchComputer.Normal.MarginPercent + "," + FirstMatchComputer.Normal.HoldTicks + "," + FirstMatchComputer.Hard.MarginPercent + "," + FirstMatchComputer.Hard.HoldTicks, "AI-350: margins and hold timers");
        long foot = (long)FirstMatchRaces.SpawnHp("Footman") * FirstMatchRaces.Of("Footman").Damage;
        // 12 seen Footmen against the first 7 computer units: no wave, and the Hall's next-assault time is untouched.
        var big = WaveSetup(MatchSetup.Normal, 12); Equal(12 * foot, FirstMatchComputer.SeenDefence(big, 1), "AI-350: the computer sees all 12 Footmen");
        FirstMatchComputer.Think(big); int bigWave = RaidCount(big); Equal(0, bigWave, "AI-350: 12 Footmen vs 7: no wave leaves"); Equal(0, FirstMatchComputer.Hall(big).work, "AI-350: no wave, no new assault time");
        // 4 seen Footmen: the wave of 7 leaves.
        var small = WaveSetup(MatchSetup.Normal, 4); Equal(4 * foot, FirstMatchComputer.SeenDefence(small, 1), "AI-350: the computer sees 4 Footmen");
        FirstMatchComputer.Think(small); int smallWave = RaidCount(small); Equal(7, smallWave, "AI-350: 4 Footmen vs 7: the wave of 7 leaves"); Equal(1500 + FirstMatchComputer.Normal.IntervalTicks, FirstMatchComputer.Hall(small).work, "AI-350: next assault one interval on");
        // Fog-honest: the same 12 Footmen out of every computer sight are not counted, so the wave leaves.
        var hidden = WaveSetup(MatchSetup.Normal, 12, 40); Equal(0L, FirstMatchComputer.SeenDefence(hidden, 1), "AI-350: unseen Footmen are not defence");
        FirstMatchComputer.Think(hidden); int hiddenWave = RaidCount(hidden); Equal(7, hiddenWave, "AI-350: an unseen army does not hold the wave");
        // Timer fallback: still held one tick before the hold ends, leaves when it ends.
        var late = WaveSetup(MatchSetup.Normal, 12); late.tick = 1500 + FirstMatchComputer.Normal.HoldTicks - 1; FirstMatchComputer.Think(late); Equal(0, RaidCount(late), "AI-350: held one tick before the fallback");
        late.tick++; FirstMatchComputer.Think(late); int lateWave = RaidCount(late); Equal(7, lateWave, "AI-350: the timer fallback sends the wave");
        // Difficulty margin on 4 Footmen (5760): the Normal wave of 7 (9598) x 100 > 5760 x 150 goes; Easy needs 200 percent (11520) and holds; Hard's wave is its first 6 (8188).
        // 5 Footmen (7200): Normal needs 10800 and holds; 7 Footmen: Hard needs 12096 and holds.
        var e4 = WaveSetup(MatchSetup.Easy, 4); e4.tick = FirstMatchComputer.Easy.FirstWaveTick; FirstMatchComputer.Think(e4); Equal(0, RaidCount(e4), "AI-350: Easy holds against 4 Footmen");
        var n5 = WaveSetup(MatchSetup.Normal, 5); FirstMatchComputer.Think(n5); Equal(0, RaidCount(n5), "AI-350: Normal holds against 5 Footmen");
        var h4 = WaveSetup(MatchSetup.Hard, 4); h4.tick = FirstMatchComputer.Hard.FirstWaveTick; FirstMatchComputer.Think(h4); Equal(6, RaidCount(h4), "AI-350: Hard sends 6 against 4 Footmen");
        var h7 = WaveSetup(MatchSetup.Hard, 7); h7.tick = FirstMatchComputer.Hard.FirstWaveTick; FirstMatchComputer.Think(h7); Equal(0, RaidCount(h7), "AI-350: Hard holds against 7 Footmen");
        // Reinforce, capped: raiders die to 4; two idle Grunts above the guard join (cap 7 stays).
        FirstMatchComputer.Think(small);
        var raiders = small.units.FindAll(u => u.team == 1 && u.order == "Raid"); for (int i = 0; i < 3; i++) raiders[i].hp = 0;
        small.units.RemoveAll(u => u.hp <= 0); for (int i = 0; i < 2; i++) FirstMatchSimulation.Add(small, small.nextId++, 1, "Grunt", 83 + i, 31, FirstMatchRaces.SpawnHp("Grunt"));
        small.tick += 20; FirstMatchComputer.Think(small); int topped = RaidCount(small); Equal(6, topped, "AI-350: two reinforcements join the live wave (4 + 2)");
        for (int i = 0; i < 6; i++) FirstMatchSimulation.Add(small, small.nextId++, 1, "Grunt", 84 + i % 3, 32 + i / 3, FirstMatchRaces.SpawnHp("Grunt"));
        small.tick += 20; FirstMatchComputer.Think(small); int capped = RaidCount(small); Equal(7, capped, "AI-350: reinforcement stops at the wave size");
        Debug.Log("AI350_WAVE_STRENGTH foot=" + foot + " wave7=9598 seen12_wave=" + bigWave + " seen4_wave=" + smallWave + " hidden12_wave=" + hiddenWave + " fallback_wave=" + lateWave + " reinforced=" + topped + " capped=" + capped);
        keys.Append(" wave_by_strength=1");
    }
}
