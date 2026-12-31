using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // AI-537: talk scenes (skipped or watched, the same match; a reload mid-talk resumes its unread line; the end page waits), named
    // people with extra health, the lowest difficulty of a unit, and find props.
    static void VerifyMissionTalk(StringBuilder keys)
    {
        var earlier = FirstMatchMissions.Extra;
        try
        {
            FirstMatchTalkDev.Install();
            var def = FirstMatchMissions.Get(FirstMatchTalkDev.Timed);
            Equal("", FirstMatchMissions.Check(def), "talk mission data");
            for (int i = 0; i < 3; i++)
            {
                var level = new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard }[i];
                Equal(i + 1, FirstMatchSimulation.NewMission(def.id, difficulty: level).units.FindAll(u => u.team == 1).Count, "camp on " + level);
            }

            var watched = FirstMatchSimulation.NewMission(def.id); var skipped = FirstMatchSimulation.NewMission(def.id);
            var oda = watched.units.Find(u => FirstMatchMissions.Person(watched, u.id)?.name == "Oda");
            int plain = FirstMatchRaces.SpawnHp(oda.kind);
            True(oda.hp == plain + plain / 2 && FirstMatchProgression.MaxHp(watched, oda) == oda.hp, "named: extra health " + oda.hp);

            var a = new FirstMatchTalkScenes(); var b = new FirstMatchTalkScenes();
            True(a.Pending(watched) && a.Current.speaker == "Oda" && b.Pending(skipped), "the opening talk is due at the start");
            a.Advance(0); True(a.Pending(watched) && a.Current.speaker == "Aldren", "the next line");
            var half = MatchSaveStore.Parse(MatchSaveStore.Text(watched));
            var again = new FirstMatchTalkScenes();
            True(MatchHash.Compute(half) == MatchHash.Compute(watched) && again.Pending(half) && again.Current.speaker == "Aldren", "reloaded mid-talk: it resumes the same line");
            while (a.Pending(watched)) a.Advance(0);
            b.Skip(0);
            True(!b.Pending(skipped) && MatchHash.Compute(watched) == MatchHash.Compute(skipped), "watched or skipped, the same match");
            var bark = new FirstMatchCampaignHud.Talk(); bark.Follow(watched);
            True(!bark.Up, "a talk scene is not also a line in the corner");

            for (int i = 0; i < 4 * Second; i++) { FirstMatchSimulation.Step(watched); FirstMatchSimulation.Step(skipped); }
            True(MatchHash.Compute(watched) == MatchHash.Compute(skipped), "and the same later");
            True(watched.mission.props[1] == (int)MissionPropState.Open && watched.mission.props[2] == (int)MissionPropState.Lit, "props change");
            var saved = MatchSaveStore.Parse(MatchSaveStore.Text(watched));
            True(MatchHash.Compute(saved) == MatchHash.Compute(watched) && saved.mission.props[1] == 1, "props and names are saved");
            True(a.Pending(watched) && a.Current.speaker == "Jory", "the middle talk");
            a.Skip(0);
            for (int i = 0; i < 6 * Second; i++) FirstMatchSimulation.Step(watched);
            True(watched.outcome == "Victory" && a.Holds(watched, 0), "won: the end page waits for the closing talk");
            var late = new FirstMatchTalkScenes();
            True(late.Holds(MatchSaveStore.Parse(MatchSaveStore.Text(watched)), 0), "reloaded in the closing talk");
            a.Skip(10);
            True(a.Holds(watched, 10) && !a.Holds(watched, 10 + FirstMatchTalkScenes.ResultHold), "then the end page");

            var wrong = new MissionDef { id = "x", map = def.map, triggers = new[] { On(Time(0), Win(), Talk(Tell("Oda", "Late."))) } };
            True(FirstMatchMissions.Check(wrong).Contains("nothing runs after"), "a talk after Win is a mistake");
        }
        finally { FirstMatchMissions.Extra = earlier; }
        keys.Append(" mission_talk=1");
    }
}
