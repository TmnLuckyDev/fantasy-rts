using System;
using System.Text;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyMission05(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission05.Def), "mission 5 data");
        foreach (var trigger in Mission05.Def.triggers)
            foreach (var action in trigger.actions)
                if (action.act == MissionDo.Say) True(action.text.Length <= 60, "mission 5 dialogue fits");

        var stranded = StartMission05(MatchSetup.Normal);
        foreach (var u in stranded.units)
            if (u.team == PlayerTeam && (u.kind == AldrenTheWarden || u.kind == Peasant)) u.hp = 0;
        stranded.bank[0] = FirstMatchTroops.GoldCost(Peasant) - 1;
        DownMission05(stranded, "hall");
        Equal("Defeat", stranded.outcome, "the chest cannot stall the mission after the workforce and Aldren are lost");

        foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            CheckMission05Orders(difficulty, new[] { "shrine", "workers", "stables", "hall", "chest" }, 0);

            // Check skipped and late optionals, and resume before the chest and during the arrest.
            for (int mask = 0; mask < 16; mask++)
            {
                var s = StartMission05(difficulty);
                bool spare = (mask & 1) == 0;
                if (!spare && (mask & 8) == 0) DownMission05(s, "orc-workers");
                if ((mask & 2) != 0 && (mask & 8) == 0) VisitMission05(s, "shrine");
                if ((mask & 4) != 0 && (mask & 8) == 0) StandMission05Stables(s);

                VisitMission05(s, "chest");
                Equal(MissionGoalState.Hidden, (MissionGoalState)s.mission.goals[1], "the hero cannot read the chest early");
                Equal(0, Riders05(s), "no arrest before the Great Hall falls");
                VisitMission05(s, "fires");
                DownMission05(s, "hall");
                Equal("", s.outcome, "the hall falling leaves the chest to open");
                Equal(MissionGoalState.Active, (MissionGoalState)s.mission.goals[1], "the chest becomes the goal");

                if ((mask & 4) != 0 && (mask & 8) != 0) StandMission05Stables(s);
                if ((mask & 2) != 0 && (mask & 8) != 0) VisitMission05(s, "shrine");
                VisitMission05(s, "beds");
                if ((mask & 8) != 0) VisitMission05(s, "old-workers");
                var resumed = ReloadMission05(s);
                VisitMission05(s, "chest");
                VisitMission05(resumed, "chest");
                Equal(4, Riders05(s), "four arresting Knights in human colours arrive");
                if (!spare && (mask & 8) != 0)
                {
                    DownMission05(s, "orc-workers");
                    DownMission05(resumed, "orc-workers");
                }
                resumed = ReloadMission05(resumed);
                Equal(MatchHash.Compute(s), MatchHash.Compute(resumed), "same chest after a mid-arrest save");

                int arrestTicks = Mission05.ArrestArrivalTicks - (!spare && (mask & 8) != 0 ? 1 : 0);
                MissionSteps(s, arrestTicks);
                MissionSteps(resumed, arrestTicks);
                int ridersMoved = 0;
                foreach (var tag in s.mission.tagged)
                {
                    if (tag.tag?.StartsWith("rider-", StringComparison.Ordinal) != true) continue;
                    var rider = FirstMatchSimulation.Find(s, tag.id);
                    if (rider != null && rider.x > tag.ax + 2) ridersMoved++;
                }
                Equal(4, ridersMoved, "all four arresting Knights move up from behind");
                int closing = FirstMatchMissions.LineCount(s) - 1;
                Equal("Put it down, Hob. All of you.", FirstMatchMissions.SceneAt(s, closing)?.Last().text,
                    "the last arrest line precedes victory");
                True(FirstMatchMissions.SceneKeepsCamera(s, closing), "the arrest holds its framing");
                Equal("Victory", s.outcome, "Aldren reading the chest leads to victory");
                Equal(MatchHash.Compute(s), MatchHash.Compute(resumed), "loaded and uninterrupted victory match");
                Equal(spare ? MissionGoalState.Done : MissionGoalState.Failed, (MissionGoalState)s.mission.goals[2], "workers' fate");
                Equal((mask & 2) != 0 ? MissionGoalState.Done : MissionGoalState.Hidden,
                    (MissionGoalState)s.mission.goals[3], "shrine can be found before or after victory over the hall");
                Equal((mask & 4) != 0 ? 2 : 0, MissionTaggedUnits(s, "gift").Count, "the gift only comes if the Stables stand");
            }

            var together = StartMission05(difficulty);
            var chest = Mission05.Def.Area("chest");
            MoveMission05Hero(together, chest);
            MissionKill(together, "hall");
            FirstMatchSimulation.Step(together);
            Equal(4, Riders05(together), "standing at the chest when the hall falls works");
            MissionSteps(together, Mission05.ArrestArrivalTicks - 1);
            MissionKill(together, "home");
            FirstMatchSimulation.Step(together);
            Equal("Defeat", together.outcome, "Town Hall loss wins precedence on the last tick");

            var replacement = StartMission05(difficulty);
            MissionHero(replacement).hp = 0;
            FirstMatchSimulation.Step(replacement);
            Equal("", replacement.outcome, "Aldren may fall while the Town Hall stands");
            replacement.bank[0] = 460;
            replacement.bank[1] = 80;
            var townHall = MissionTaggedUnits(replacement, "home")[0];
            Equal("", FirstMatchTroops.Train(replacement, 0, townHall.id, AldrenTheWarden, out _),
                "Aldren can be bought back without hall tiers");
            MissionSteps(replacement, FirstMatchTroops.TrainTicks(AldrenTheWarden) + 10 * Second);
            True(MissionHero(replacement)?.hp > 0, "Aldren returns");
            DownMission05(replacement, "hall");
            VisitMission05(replacement, "chest");
            MissionSteps(replacement, Mission05.ArrestArrivalTicks);
            Equal("Victory", replacement.outcome, "the returned hero can finish the mission");
        }
        keys.Append(" mission05=1");
    }

    // Every order of the five events that can affect the goals or the gift.
    // A chest visit before the hall is destroyed must be repeatable.
    static void CheckMission05Orders(string difficulty, string[] events, int at)
    {
        if (at < events.Length)
        {
            for (int i = at; i < events.Length; i++)
            {
                (events[at], events[i]) = (events[i], events[at]);
                CheckMission05Orders(difficulty, events, at + 1);
                (events[at], events[i]) = (events[i], events[at]);
            }
            return;
        }

        var s = StartMission05(difficulty);
        bool hallDown = false, chestRead = false;
        foreach (string step in events)
        {
            switch (step)
            {
                case "hall":
                    MoveMission05Hero(s, Mission05.Def.Area("beds"));
                    DownMission05(s, "hall");
                    hallDown = true;
                    break;
                case "workers": DownMission05(s, "orc-workers"); break;
                case "stables": StandMission05Stables(s); break;
                default:
                    VisitMission05(s, step);
                    if (step == "chest") chestRead = hallDown;
                    break;
            }
            Equal(chestRead ? 4 : 0, Riders05(s), "arrest order: " + string.Join(", ", events));
        }
        VisitMission05(s, "chest");
        Equal(4, Riders05(s), "the chest can be visited again without duplicating Knights");
        Equal(MissionGoalState.Failed, (MissionGoalState)s.mission.goals[2], "the named worker's loss persists");
        Equal(MissionGoalState.Done, (MissionGoalState)s.mission.goals[3], "the shrine remains complete");
        Equal("", s.outcome, "the story's timed conclusion is pending");
    }

    static MatchState StartMission05(string difficulty)
    {
        var s = FirstMatchSimulation.NewMission(Mission05.Def.id, difficulty: difficulty);
        Equal(0, FirstMatchTerrain.Fog(s, 101, 57), "the Great Hall starts hidden");
        Equal(5, s.units.FindAll(u => u.team == 0 && u.kind == Peasant && u.order == "Idle").Count, "workers await orders");
        True(MatchSaveStore.IsValid(s), "mission 5 starts with a valid state");
        return s;
    }

    static void DownMission05(MatchState s, string tag)
    {
        if (tag == "orc-workers") MissionTaggedUnits(s, tag)[0].hp = 0;
        else MissionKill(s, tag);
        FirstMatchSimulation.Step(s);
    }

    static void StandMission05Stables(MatchState s)
    {
        var worker = s.units.Find(u => u.team == 0 && u.kind == Peasant);
        Equal("", FirstMatchSimulation.TryBuild(s, 0, worker.id, Stables, 12, 3, out _), "a Stables foundation can be placed");
        FirstMatchSimulation.Step(s);
        Equal(0, MissionTaggedUnits(s, "gift").Count, "a foundation cannot receive the Stables gift");
        var stables = s.buildings.Find(b => b.team == 0 && b.kind == Stables);
        stables.order = "Ready";
        stables.hp = SpawnHp(Stables);
        FirstMatchSimulation.Step(s);
        Equal(2, MissionTaggedUnits(s, "gift").Count, "completion brings two Knights");
    }

    static int Riders05(MatchState s) => s.units.FindAll(u =>
        u.team == 0 && u.kind == Knight && s.mission.tagged.Exists(t => t.id == u.id &&
            t.tag?.StartsWith("rider-", StringComparison.Ordinal) == true)).Count;

    static MatchState ReloadMission05(MatchState s)
    {
        var restored = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        True(MatchSaveStore.IsValid(restored), "mission 5 survives the save codec");
        Equal(MatchHash.Compute(s), MatchHash.Compute(restored), "mission 5 round-trip hash");
        return restored;
    }

    static void VisitMission05(MatchState s, string area)
    {
        var a = Mission05.Def.Area(area);
        var hero = MissionHero(s);
        if (area == "shrine") hero.hp = 50;
        MoveMission05Hero(s, a);
        FirstMatchSimulation.Step(s);
        if (area == "shrine") Equal(FirstMatchProgression.MaxHp(s, hero), hero.hp, "the shrine heals Aldren on discovery");
    }

    static void MoveMission05Hero(MatchState s, MissionArea area)
    {
        var hero = MissionHero(s);
        hero.x = hero.targetX = area.CentreX;
        hero.y = hero.targetY = area.CentreY;
        hero.order = "Idle";
        hero.fightTarget = hero.fightHome = 0;
    }
}
