using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-525: the match screen in a mission: what is left out without a base and comes back with it, the goal line, the dialogue
    // queue, and that a skirmish is untouched.
    static void VerifyMissionHud(StringBuilder keys)
    {
        var earlier = FirstMatchMissions.Extra;
        try
        {
            FirstMatchMissionDev.Install();
            var party = FirstMatchSimulation.NewMission(FirstMatchMissionDev.Party);
            var have = FirstMatchCampaignHud.Read(party, false);
            if (have.Hall || have.Economy || have.Producer || !have.Army || !have.Workers) throw new Exception("MissionHud: a party without a base " + have.Hall + have.Economy + have.Producer + have.Army + have.Workers);
            foreach (var id in new[] { FirstMatchCommandCard.Recruit, FirstMatchCommandCard.RallyHere, FirstMatchCommandCard.Retreat, FirstMatchCommandCard.Build, FirstMatchCommandCard.Gold, FirstMatchCommandCard.Split })
                if (!FirstMatchCampaignHud.Hidden(id, have)) throw new Exception("MissionHud: shown without use " + id);
            foreach (var id in new[] { FirstMatchCommandCard.Army, FirstMatchCommandCard.Workers, FirstMatchCommandCard.Move, FirstMatchCommandCard.Stop, FirstMatchCommandCard.AttackMove })
                if (FirstMatchCampaignHud.Hidden(id, have)) throw new Exception("MissionHud: hidden " + id);

            var full = FirstMatchHud.Shrunk(FirstMatchHud.Compute(720, 1280, new Rect(0, 0, 720, 1280), 2f), false);
            var bare = FirstMatchCampaignHud.Strip(full, have);
            if (bare.Base != FirstMatchCampaignHud.Off || bare.Resources[0] != FirstMatchCampaignHud.Off || bare.Idle.width != 0 || full.Resources[0] == FirstMatchCampaignHud.Off || bare.Menu != full.Menu)
                throw new Exception("MissionHud: the layout without a base");
            if (FirstMatchKnownDeposits.StartSites(party).Count != 0 || FirstMatchGoal.EnemyStart(party, FirstMatchTerrain.Width(party), out _, out _) || FirstMatchGoal.Practice.Applies(party))
                throw new Exception("MissionHud: something points at a base that is not there");

            var talk = new FirstMatchCampaignHud.Talk(); talk.Follow(party);
            if (!talk.Up || talk.At != 0 || talk.Waiting != 1) throw new Exception("MissionHud: two opening lines must queue");
            var first = talk.Line.Text;
            var narrow = FirstMatchCampaignHud.Pages(first, t => t.Length <= 12);
            talk.Next(narrow[0]);
            if (talk.At != 0 || talk.Offset <= 0) throw new Exception("MissionHud: a long line takes a second tap");
            var midLine = new FirstMatchCampaignHud.Talk();
            midLine.Follow(MatchSaveStore.Parse(MatchSaveStore.Text(party)));
            var unread = FirstMatchCampaignHud.UnreadText(midLine.Line.Text, midLine.Offset);
            Equal(string.Join(" ", narrow.GetRange(1, narrow.Count - 1)), unread, "MissionHud: reflow starts at the same unread words");
            talk.Next(unread);
            if (!talk.Up || talk.Line.Text == first) throw new Exception("MissionHud: the second line");
            var savedParty = MatchSaveStore.Parse(MatchSaveStore.Text(party));
            var resumedTalk = new FirstMatchCampaignHud.Talk(); resumedTalk.Follow(savedParty);
            if (!resumedTalk.Up || resumedTalk.At != 1 || resumedTalk.Line.Text != talk.Line.Text)
                throw new Exception("MissionHud: resume preserves unread dialogue");
            talk.Next(talk.Line.Text);
            if (talk.Up) throw new Exception("MissionHud: the queue must empty");
            var pages = FirstMatchCampaignHud.Pages("one two three four five", t => t.Length <= 9);
            if (pages.Count != 3 || string.Join(" ", pages) != "one two three four five") throw new Exception("MissionHud: pages lose words");
            var lonely = FirstMatchCampaignHud.Pages("one two three four five", t => t.Length <= 18);
            Equal(2, lonely.Count, "MissionHud: balancing adds no page");
            Equal("three four five", lonely[1], "MissionHud: a lone final word gains company");
            const string splitLine = "  We go,  then we wait here.";
            var balanced = FirstMatchCampaignHud.Pages(splitLine, t => t.Length <= 18);
            Equal(2, balanced.Count, "MissionHud: balancing adds no page");
            Equal("We go,", balanced[0], "MissionHud: a fitting pause is preferred");
            Equal("then we wait here.", balanced[1], "MissionHud: the last page keeps the phrase");
            int offset = FirstMatchCampaignHud.AfterPage(splitLine, 0, balanced[0]);
            Equal(balanced[1], FirstMatchCampaignHud.UnreadText(splitLine, offset), "MissionHud: reflow skips only the spaces at a balanced break");
            Equal(splitLine.Length, FirstMatchCampaignHud.AfterPage(splitLine, offset, balanced[1]), "MissionHud: the last page advances to the end");

            var watch = new FirstMatchCampaignHud.Watch(); watch.Look(party);
            if (watch.News.Count != 2) throw new Exception("MissionHud: the opening goals are news");
            var goals = FirstMatchMissions.Goals(party);
            if (FirstMatchCampaignHud.Line(goals) != "Reach the old crossing" || FirstMatchCampaignHud.Row(goals[1]) != "Optional: Free the villagers") throw new Exception("MissionHud: goal words");

            var home = FirstMatchSimulation.NewMission(FirstMatchMissionDev.Base);
            var before = FirstMatchCampaignHud.Read(home, false);
            if (before.Hall || before.Economy) throw new Exception("MissionHud: the base mission starts without one");
            for (int i = 0; i < 9 * MissionScript.Second; i++) FirstMatchSimulation.Step(home);
            var after = FirstMatchCampaignHud.Read(home, before.Economy);
            if (!after.Hall || !after.Economy || !after.Producer || FirstMatchCampaignHud.Hidden(FirstMatchCommandCard.Recruit, after) || FirstMatchCampaignHud.Strip(full, after).Base != full.Base)
                throw new Exception("MissionHud: a base that appears brings the buttons");
            home.units.RemoveAll(u => FirstMatchSimulation.IsHeadquarters(u));
            if (!FirstMatchCampaignHud.Read(home, true).Economy) throw new Exception("MissionHud: the resource bar stays once shown");
            var clock = FirstMatchCampaignHud.Line(FirstMatchMissions.Goals(home));
            if (clock != "Hold the crossing  9:51") throw new Exception("MissionHud: the clock reads '" + clock + "'");
            var late = new FirstMatchCampaignHud.Watch(); late.Look(home);
            if (late.News.Count != 0) throw new Exception("MissionHud: a loaded match reports no old news");
            var again = new FirstMatchCampaignHud.Talk(); again.Follow(home);
            if (!again.Up || again.At != 0) throw new Exception("MissionHud: an older save starts with its earliest line");

            if (FirstMatchPortraits.Face(party, "Aldren") == null || FirstMatchPortraits.Face(party, "Gorak").team != 1 || FirstMatchPortraits.Face(party, "Nobody") != null)
                throw new Exception("MissionHud: faces");
            var skirmish = FirstMatchSetup.Start(new MatchSetup(), null, out _);
            if (FirstMatchKnownDeposits.StartSites(skirmish).Count != 2) throw new Exception("MissionHud: a skirmish keeps its start mine and quarry");
        }
        finally { FirstMatchMissions.Extra = earlier; }
        keys.Append(" mission_hud=1 campaign_balanced_pages=1");
    }
}
