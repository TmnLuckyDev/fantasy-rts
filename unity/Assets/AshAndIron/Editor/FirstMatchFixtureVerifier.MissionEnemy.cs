using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    const string EnemyBaseExample = "test-enemy-base";

    static MissionEnemy EnemyPlan(int tick, int size) => new MissionEnemy
    {
        firstWaveTick = tick, waveSize = size, waveIntervalTicks = 400, rebuild = false,
        buildings = new[] { "Great Hall", "War Barracks", "Boar Farm" }, units = new[] { "Grunt" },
    };

    static MissionDef EnemyBaseMission()
    {
        var roster = new[]
        {
            Put(0, "Town Hall", 7, 11, "home"), Put(0, "Scout", 4, 3, "courier"), Put(1, "Great Hall", 28, 11, "camp"),
            Put(1, "War Barracks", 29, 15, "producer"), Put(1, "Boar Farm", 30, 7, "farm"),
            Put(1, "Hunting Grounds", 31, 15, "locked-producer"),
            Put(1, "Grunt", 23, 8, "guard"), Put(1, "Grunt", 30, 4), Put(1, "Grunt", 28, 7, "release"),
            Put(1, "Grunt", 30, 6, "advance"),
            Put(1, "Peon", 28, 5, "worker", MissionOrder.Free), Put(1, "Peon", 29, 5, null, MissionOrder.Free),
            Put(1, "Peon", 30, 5, null, MissionOrder.Free), Put(1, "Peon", 31, 5, null, MissionOrder.Free),
        };
        var company = new string[21];
        Array.Fill(company, "Footman");
        return new MissionDef
        {
            id = EnemyBaseExample, map = FirstMatchMaps.Practice, computer = true, bank1 = new[] { 1800, 900, 600 },
            enemyEasy = EnemyPlan(400, 2), enemyNormal = EnemyPlan(320, 3), enemyHard = EnemyPlan(240, 4),
            place = roster, areas = new[] { Area("rally", 8, 3, 1, 1), Area("march", 23, 6, 1, 1) },
            goals = new[] { Goal("Destroy the Great Hall") },
            triggers = new[]
            {
                On(Time(0), Show(0)), On(Lost("home"), Lose()), On(Dead("camp"), Win()),
                On(Time(200), Release("release"), SendAttack("advance", "march")),
                On(Reach("rally", "courier"), Spawn(0, "company", 7, 3, MissionOrder.Hold, null, company)),
            },
        };
    }

    static MatchUnit EnemyMissionUnit(MatchState s, string tag)
    {
        var entry = s.mission.tagged.Find(e => e.tag == tag);
        return s.units.Find(u => u.id == entry.id) ?? s.buildings.Find(b => b.id == entry.id);
    }

    static MatchState RunEnemyBase(string difficulty, bool attack, bool resume)
    {
        var s = FirstMatchSimulation.NewMission(EnemyBaseExample, difficulty: difficulty);
        int firstWave = FirstMatchComputer.Of(s).FirstWaveTick, size = FirstMatchComputer.Of(s).Wave;
        bool wave = false;
        int companySize = 0;
        for (int i = 0; i < 4200 && s.outcome == ""; i++)
        {
            if (attack && s.tick == 0)
                Equal("", FirstMatchSimulation.Issue(s, 0, EnemyMissionUnit(s, "courier").id, "Move", 8, 3, 0), "courier summons the company");
            if (attack && s.tick == 120)
                foreach (var e in s.mission.tagged)
                    if (e.tag == "company")
                    {
                        int lane = companySize++ % 5;
                        Equal("", FirstMatchSimulation.Issue(s, 0, e.id, "Advance", 27 + lane, 11, 0), "company attacks");
                    }
            if (s.tick == 200)
            {
                Equal((int)MissionOrder.Free, s.mission.tagged.Find(e => e.tag == "release").order, "released into the computer army");
                Equal("Advance", EnemyMissionUnit(s, "advance").order, "scripted attack order");
            }
            if (resume && s.tick == 260) s = RoundTripEnemyMission(s);
            FirstMatchSimulation.Step(s);
            int raiders = s.units.FindAll(u => u.team == 1 && u.order == "Raid").Count;
            if (wave || raiders == 0) continue;
            True(s.tick - 1 >= firstWave, "first wave respects its start tick");
            Equal(size, raiders, "mission wave size");
            wave = true;
        }
        if (!attack) True(wave, "passive player faced a computer wave");
        return s;
    }

    static MatchState RoundTripEnemyMission(MatchState s)
    {
        var saved = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        True(MatchSaveStore.IsValid(saved), "mission save is valid");
        Equal(MatchHash.Compute(s), MatchHash.Compute(saved), "mission hash at save");
        return saved;
    }

    static void CheckEnemyPostAndLimits(MissionDef d)
    {
        d.enemyHard.attacks = false;
        var s = FirstMatchSimulation.NewMission(d.id, difficulty: MatchSetup.Hard);
        var guard = EnemyMissionUnit(s, "guard");
        var untagged = s.units.Find(u => u.team == 1 && u.x == 30 && u.y == 4);
        int postX = guard.x, postY = guard.y, untaggedX = untagged.x, untaggedY = untagged.y;
        Equal(4, s.used[1], "held guards do not use computer population");
        var bait = EnemyMissionUnit(s, "courier");
        bait.x = postX - 3; bait.y = postY; bait.order = "Stop";
        guard.hp -= 10;
        int hurt = guard.hp;
        while (s.tick < 10 && guard.fightTarget == 0) FirstMatchSimulation.Step(s);
        Equal(bait.id, guard.fightTarget, "guard acquires a nearby enemy");
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s);
        True(guard.x != postX || guard.y != postY, "guard briefly chases");
        bait.x = 4; bait.y = 2;
        s = RoundTripEnemyMission(s);
        // A paid worker cannot replace a lost allowed building with rebuild disabled.
        EnemyMissionUnit(s, "farm").hp = 0;
        for (int i = 0; i < 850; i++)
        {
            FirstMatchSimulation.Step(s);
            True(!s.units.Exists(u => u.team == 1 && u.order == "Raid"), "attacks disabled");
            True(!s.buildings.Exists(b => b.team == 1 && b.kind == "Boar Farm"), "destroyed farm stays down");
            Equal(0, EnemyMissionUnit(s, "locked-producer").queued, "disabled producer stays idle");
        }
        guard = EnemyMissionUnit(s, "guard");
        Equal(postX, guard.x, "guard returns to post x");
        Equal(postY, guard.y, "guard returns to post y");
        Equal(hurt, guard.hp, "guard never heals on return");
        untagged = s.units.Find(u => u.id == untagged.id);
        Equal(untaggedX, untagged.x, "untagged guard holds x");
        Equal(untaggedY, untagged.y, "untagged guard holds y");
        True(s.units.Exists(u => u.team == 1 && u.kind == "Grunt" && !s.mission.tagged.Exists(e => e.id == u.id)), "allowed recruit trained");
        True(!s.units.Exists(u => u.team == 1 && u.kind != "Grunt" && u.kind != "Peon" && u.kind != "Great Hall"), "only allowed units trained");
        RoundTripEnemyMission(s);
        d.enemyHard.attacks = true;
    }

    static void VerifyMissionEnemy(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var d = EnemyBaseMission();
        Equal("", FirstMatchMissions.Check(d), "enemy mission data");
        var previous = FirstMatchMissions.Extra;
        FirstMatchMissions.Extra = id => id == d.id ? d : previous?.Invoke(id);
        try
        {
            foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            {
                var start = FirstMatchSimulation.NewMission(d.id, difficulty: difficulty);
                for (int i = 0; i < d.bank1.Length; i++) Equal(d.bank1[i], start.bank[3 + i], "same enemy start bank");
            }
            CheckEnemyPostAndLimits(d);
            foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal })
            {
                var played = RunEnemyBase(difficulty, attack: true, resume: false);
                Equal("Victory", played.outcome, "scripted player wins on " + difficulty);
                Equal(MatchHash.Compute(played), MatchHash.Compute(RunEnemyBase(difficulty, attack: true, resume: false)), "identical start and orders");
                Equal(MatchHash.Compute(played), MatchHash.Compute(RunEnemyBase(difficulty, attack: true, resume: true)), "same result after resume");
            }
            Equal("Defeat", RunEnemyBase(MatchSetup.Normal, attack: false, resume: false).outcome, "passive player loses its hall");
        }
        finally { FirstMatchMissions.Extra = previous; }
        keys.Append(" mission_enemy=1");
    }
}
