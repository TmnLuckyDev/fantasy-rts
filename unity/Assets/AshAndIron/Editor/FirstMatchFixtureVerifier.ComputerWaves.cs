using System.Linq;
using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyComputerWaves(StringBuilder keys)
    {
        foreach (var difficulty in new[] { MatchSetup.Normal, MatchSetup.Hard })
        {
            var s = WaveSetup(difficulty, 0);
            var hall = FirstMatchComputer.Hall(s);
            var plan = FirstMatchComputer.Of(s);
            s.tick = plan.FirstWaveTick;
            FirstMatchComputer.Think(s);
            int opening = RaidCount(s);
            Equal(1, FirstMatchComputer.WaveIndex(hall), "AI-398: count the opening departure");

            var active = s.units.FindAll(u => u.team == 1 && u.order == "Raid");
            var reserve = s.units.FindAll(u => u.team == 1 && u.order == "Idle" && FirstMatchSimulation.IsCombat(u));
            for (int i = 0; reserve.Count < (difficulty == MatchSetup.Normal ? 8 : plan.Guard + 5); i++)
                reserve.Add(FirstMatchSimulation.Add(s, s.nextId++, 1, "Grunt", hall.x + i, hall.y + 4, FirstMatchRaces.SpawnHp("Grunt")));
            active[0].hp = 0;

            s.tick = hall.work;
            FirstMatchComputer.Think(s);
            Equal(opening - 1, RaidCount(s), "AI-398: a vacancy does not pull reserves into the raid");
            Equal(1, FirstMatchComputer.WaveIndex(hall), "AI-398: waiting does not count as a departure");

            var foe = FirstMatchSimulation.Add(s, s.nextId++, 0, "Footman", hall.x - 4, hall.y, FirstMatchRaces.SpawnHp("Footman"));
            FirstMatchComputer.Think(s);
            True(reserve.Exists(u => u.order == "Advance"), "AI-398: reserves defend home during the wait");
            s.units.Remove(foe);
            s.units.RemoveAll(active.Contains);
            foreach (var u in reserve) u.order = "Idle";

            // AI-445: Normal's second wave is forced 700 ticks after it was due and takes everyone at home; Hard waits for the long hold.
            bool normal = difficulty == MatchSetup.Normal;
            s.tick = hall.work + (normal ? 700 : plan.HoldTicks) - 1;
            FirstMatchComputer.Think(s);
            Equal(0, RaidCount(s), "AI-398: the reserves wait until the second wave is forced");
            s.tick++;
            var reversed = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s));
            reversed.units.Reverse();
            FirstMatchComputer.Think(s);
            FirstMatchComputer.Think(reversed);
            var ids = s.units.Where(u => u.order == "Raid").Select(u => u.id).OrderBy(id => id).ToArray();
            True(normal ? ids.Length >= 7 : ids.Length == 4, "AI-398: the forced wave leaves together (" + ids.Length + ")");
            Equal(string.Join(",", ids), string.Join(",", reversed.units.Where(u => u.order == "Raid").Select(u => u.id).OrderBy(id => id)),
                "AI-398: the same reserves leave after save/load and reversed iteration");
            Equal(2, FirstMatchComputer.WaveIndex(hall), "AI-398: the next departure counts exactly once");
            FirstMatchComputer.Think(s);
            Equal(2, FirstMatchComputer.WaveIndex(hall), "AI-398: a repeat think leaves the count alone");
            Debug.Log("AI398_WAVE diff=" + difficulty + " opening=" + plan.FirstWaveTick + ":" + opening + " fallback=" + s.tick + ":" + ids.Length);
        }
        keys.Append(" computer_waves=1");
    }
}
