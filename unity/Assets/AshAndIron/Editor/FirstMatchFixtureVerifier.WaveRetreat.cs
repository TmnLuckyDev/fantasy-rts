using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-352: a computer wave under 33 percent of its departure strength falls back to the rally cell as one; a member under 25 percent HP falls back alone.
// Prints the AI352_ pin line and appends wave_retreat=1.
public static partial class FirstMatchFixtureVerifier
{
    static List<MatchUnit> ComputerWave(MatchState s, string order) => s.units.FindAll(u => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && u.order == order);

    static void VerifyWaveRetreat(System.Text.StringBuilder keys)
    {
        const int c = FirstMatchRaces.ComputerTeam;
        // Normal Orc wave of 8 Grunts leaves against 4 Footmen; the departure strength is the wave's HP x damage.
        var s = WaveSetup(MatchSetup.Normal, 4); FirstMatchComputer.Think(s); var hall = FirstMatchComputer.Hall(s);
        Equal(8, RaidCount(s), "AI-352: the wave of 8 leaves"); Equal(11008, hall.movement, "AI-352: the departure strength is stored on the Hall");
        // 3 of 8 left (37.5 percent): still on the raid. 2 of 8 (25 percent by head count; AI-363 limit 33 percent): the whole wave turns back in the same think.
        var wave = ComputerWave(s, "Raid"); wave.Sort((a, b) => FirstMatchComputer.Strength(b).CompareTo(FirstMatchComputer.Strength(a))); for (int i = 3; i < 8; i++) wave[i].hp = 0; s.units.RemoveAll(u => u.hp <= 0);
        s.tick += 20; FirstMatchComputer.Think(s); Equal(3, RaidCount(s), "AI-352: 3 of 8 (above 33 percent) keep raiding"); // AI-363: limit 40 -> 33; the 5 weakest die, then the strongest of the 3 left; the 2 left stay under 33 percent of the departure strength
        var two = ComputerWave(s, "Raid"); two.Sort((a, b) => FirstMatchComputer.Strength(b).CompareTo(FirstMatchComputer.Strength(a))); two[0].hp = 0; s.units.RemoveAll(u => u.hp <= 0);
        s.tick += 20; FirstMatchComputer.Think(s); int stay = RaidCount(s); var back = ComputerWave(s, "Move");
        Equal(0, stay, "AI-352: 2 of 8 (under 33 percent) no longer raid"); Equal(2, back.Count, "AI-352: both fall back on a plain Move");
        Equal(back[0].targetX + "," + back[0].targetY, back[1].targetX + "," + back[1].targetY, "AI-352: the same rally cell"); Equal(0, hall.movement, "AI-352: the retreat clears the wave strength");
        Equal(true, back[0].fightTarget == 0 && back[1].fightTarget == 0, "AI-352: no fight overlay on a retreating unit");
        // Enemy Footmen beside the retreating units: auto-acquire stays off while the order is Move (until the rally cell), and they walk.
        var foe = FirstMatchSimulation.Add(s, s.nextId++, 0, "Footman", back[0].x - 1, back[0].y, FirstMatchRaces.SpawnHp("Footman"));
        int sx = back[0].x, sy = back[0].y, hid = back[0].id; for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s);
        var walker = s.units.Find(u => u.id == hid); Equal(true, walker != null && walker.hp > 0 && walker.fightTarget == 0 && (walker.order == "Move" || (walker.x == walker.targetX && walker.y == walker.targetY)) && (walker.x != sx || walker.y != sy), "AI-352: a retreating unit does not stop to fight");
        // A wounded member alone: under 25 percent HP turns that unit back, the other 7 raid on; at 25 percent it stays.
        var w = WaveSetup(MatchSetup.Normal, 4); FirstMatchComputer.Think(w); var raiders = ComputerWave(w, "Raid"); int max = FirstMatchProgression.MaxHp(w, raiders[0]);
        raiders[0].hp = max * 25 / 100; raiders[1].hp = (max * 25 - 1) / 100; if ((max * 25) % 100 == 0) { } else raiders[0].hp = max; w.tick += 20; FirstMatchComputer.Think(w);
        Equal(7, RaidCount(w), "AI-352: only the wounded unit falls back"); Equal(1, ComputerWave(w, "Move").Count, "AI-352: one unit is on Move");
        Equal(true, w.units.Find(u => u.id == raiders[1].id).order == "Move" && w.units.Find(u => u.id == raiders[0].id).order == "Raid", "AI-352: the unit under 25 percent HP is the one that retreats");
        Equal(true, FirstMatchComputer.Hall(w).movement == 11008, "AI-352: a wounded retreat keeps the departure strength");
        // Every race: a wave of 8 of the seat's own Blade kind, 6 dead, retreats the same way; so does a wounded member.
        string[] races = { FirstMatchRaces.Human, FirstMatchRaces.Orc, FirstMatchRaces.Dwarf, FirstMatchRaces.Elf, FirstMatchRaces.Undead }; int raceRetreats = 0;
        foreach (var race in races)
        {
            var r = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, opponentRace = race, difficulty = MatchSetup.Normal }, FirstMatchSettings.SkirmishDefaults());
            r.tick = 1500; r.units.RemoveAll(u => u.team == c && FirstMatchSimulation.IsCombat(u)); string kind = FirstMatchRaces.Kind(race, Role.Blade); var hr = FirstMatchComputer.Hall(r);
            for (int i = 0; i < 8; i++) { var u = FirstMatchSimulation.Add(r, r.nextId++, c, kind, 80 + i % 4, 24 + i / 4, FirstMatchRaces.SpawnHp(kind)); u.order = "Raid"; u.targetX = 10; u.targetY = 10; hr.movement += (int)FirstMatchComputer.Strength(u); }
            var all = ComputerWave(r, "Raid"); for (int i = 0; i < 3; i++) all[i].hp = 0; r.units.RemoveAll(u => u.hp <= 0); r.tick += 20; FirstMatchComputer.Think(r); int keep = RaidCount(r);   // 5 of 8 = 62 percent
            all = ComputerWave(r, "Raid"); for (int i = 0; i < 3; i++) all[i].hp = 0; r.units.RemoveAll(u => u.hp <= 0); r.tick += 20; FirstMatchComputer.Think(r); // 2 of 8 = 25 percent
            if (keep == 5 && RaidCount(r) == 0 && ComputerWave(r, "Move").Count == 2) raceRetreats++;
        }
        Equal(5, raceRetreats, "AI-352: every race retreats a broken wave");
        Debug.Log("AI352_WAVE_RETREAT departure=" + 11008 + " three_of_eight_raid=3 two_of_eight_raid=" + stay + " wounded_only_raid=" + RaidCount(w) + " races=" + raceRetreats);
        keys.Append(" wave_retreat=1");
    }
}
