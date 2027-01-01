using System.Collections.Generic;
using System.IO;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-524: the campaign page: locked and open missions, start, leave, resume, end, and the layouts on phones.
    static void VerifyCampaignPage(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        CampaignPageLayouts();
        var folder = Path.Combine(Path.GetTempPath(), "ashiron-page-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try { CampaignPageScript(Path.Combine(folder, "first-match.json")); }
        finally { Directory.Delete(folder, true); }
        keys.Append(" campaign_page=1");
    }

    sealed class CampaignWriteTestStore : ISetupStore
    {
        readonly MemorySetupStore backing = new MemorySetupStore();
        public bool RejectProgress;
        public bool Has(string key) => backing.Has(key);
        public string Get(string key, string fallback) => backing.Get(key, fallback);
        public void Set(string key, string value) => TrySet(key, value);
        public bool TrySet(string key, string value) =>
            !(RejectProgress && key == FirstMatchCampaign.Key) && backing.TrySet(key, value);
    }

    static void CampaignPageScript(string path)
    {
        var one = FirstMatchMissions.Get("c1-01");
        var store = new CampaignWriteTestStore(); MatchState current = null; bool resumed = false; int launches = 0; float now = 0;
        var flow = MakeFlow(store, false, state: () => current);
        flow.AttachCampaign(path, (s, r) => { current = s; resumed = r; launches++; });
        flow.Show();

        True(flow.OpenCampaign(now += 1) && flow.CampaignPage == CampaignPageKind.List, "page: opens from the menu");
        Equal(0, flow.CampaignNext, "page: the first mission is chosen");
        Equal(8, FirstMatchCampaigns.Human.Chapters.Count, "page: eight Human missions");
        for (int i = 0; i < FirstMatchCampaigns.Human.Chapters.Count; i++)
        {
            True(flow.CampaignBuilt(i), "page: mission " + (i + 1) + " is registered");
            Equal(i == 0, flow.CampaignOpen(i), "page: only mission 1 opens on fresh progress");
            if (i > 0)
                True(!flow.PickMission(i, now += 1) && flow.ToastText == "Win mission " + i + " first.", "page: a locked mission does not open");
        }
        True(!flow.PickMission(FirstMatchCampaigns.Human.Chapters.Count, now += 1), "page: rejects an out-of-range mission");
        True(flow.PickMission(0, now += 1) && flow.CampaignPage == CampaignPageKind.Brief, "page: the briefing");
        Equal(2, CampaignPageText.BriefLines(one).Count, "page: two lines from the mission");
        Equal(MatchSetup.Easy, flow.CampaignDifficulty, "page: a new player starts on Easy");
        flow.SelectCampaignDifficulty(MatchSetup.Hard); Equal(MatchSetup.Hard, flow.CampaignDifficulty, "page: the last choice is kept");

        True(flow.StartMission(now += 1) && launches == 1 && !resumed && !flow.SetupVisible && FirstMatchMissions.Is(current), "page: start");
        Equal(MatchSetup.Hard, current.seats.difficulty, "page: the chosen difficulty");
        var easy = FirstMatchCampaign.Start(flow.CampaignProgress, "c1-01", difficulty: MatchSetup.Easy);
        True(current.units.FindAll(u => u.team == 1).Count > easy.units.FindAll(u => u.team == 1).Count, "page: Easy has fewer orcs than Hard");
        MissionSteps(current, 100); flow.CampaignAutosave(current);
        flow.Show();
        True(flow.CampaignPage == CampaignPageKind.List && !flow.CanReturn && flow.CampaignSaved.CanResume, "page: leaving lands on the page with the save");
        flow.PickMission(0, now += 1); True(flow.CampaignCanResume(0), "page: RESUME is offered");
        var left = current; True(flow.ResumeMission(now += 1) && resumed && current != left && current.tick == left.tick, "page: resume");

        for (int i = 0; i < current.mission.goals.Length; i++) current.mission.goals[i] = (int)MissionGoalState.Done; // the win itself is VerifyMission01's
        current.outcome = "Victory";
        store.RejectProgress = true;
        flow.CampaignAutosave(current);
        True(CampaignSave.TryLoad(path, out var savedWin, out _) && !store.Has(FirstMatchCampaign.Key) &&
            savedWin.outcome == "Victory", "page: a failed record leaves a resumable victory");
        store.RejectProgress = false;
        current = savedWin;
        flow.CampaignAutosave(current);
        FirstMatchTalkScenes.Shared.Follow(current);
        FirstMatchTalkScenes.Shared.Skip(Time.unscaledTime - 1f);
        True(flow.CampaignEndVisible && !flow.ResultVisible && flow.Blocking, "page: its own end screen, no skirmish result or medals");
        Equal(3, flow.CampaignEarned, "page: three stars");
        True(CampaignSave.TryLoad(path, out var result, out _) && result.outcome == "Victory", "page: the result remains resumable");
        var text = store.Get(FirstMatchCampaign.Key, ""); flow.CampaignFinished(current);
        Equal(text, store.Get(FirstMatchCampaign.Key, ""), "page: recorded once");
        True(flow.NextMission(now += 1) && flow.CampaignPage == CampaignPageKind.Brief && flow.CampaignPick == 1 && flow.CampaignOpen(1), "page: next mission is unlocked");

        Equal(CampaignSaveState.None, CampaignSave.Read(path).State, "page: acknowledging the result clears the slot");
        True(flow.StartMission(now += 1), "page: the second starts");
        Equal(MatchSetup.Hard, current.seats.difficulty, "page: mission 2 keeps the chosen difficulty");
        current.outcome = "Defeat"; flow.CampaignAutosave(current);
        FirstMatchTalkScenes.Shared.Follow(current);
        FirstMatchTalkScenes.Shared.Skip(Time.unscaledTime - 1f);
        True(current.outcome == "Defeat" && flow.CampaignEarned == 0 && flow.CampaignAfter(current) == -1, "page: lost gives nothing");
        True(flow.TryMissionAgain(now += 1) && current.outcome == "" && current.mission.id == "c1-02", "page: try again");
        flow.CampaignAutosave(current); flow.Show();
        Equal("Starting here ends your saved mission 2.", flow.CampaignNote(0), "page: a start elsewhere warns");
        var def = FirstMatchMissions.Get("c1-02"); def.revision++; flow.Show();
        True(!flow.CampaignSaved.CanResume && flow.CampaignNote(1) == CampaignSave.ChangedReason, "page: a changed mission says why");
        def.revision--;
        True(flow.Back(now += 1) && flow.CampaignPage == CampaignPageKind.None && flow.SetupVisible, "page: back to the menu");

        True(flow.OpenCampaign(now += 1) && flow.PickMission(1, now += 1) && flow.StartMission(now += 1), "page: play mission 2 again");
        current.outcome = "Victory"; flow.CampaignAutosave(current);
        FirstMatchTalkScenes.Shared.Follow(current);
        FirstMatchTalkScenes.Shared.Skip(Time.unscaledTime - 1f);
        True(flow.NextMission(now += 1) && flow.StartMission(now += 1), "page: mission 3 starts after mission 2");
        Equal(Mission03.Id, current.mission.id, "page: the third mission is Ashford");
        Equal(MatchSetup.Hard, current.seats.difficulty, "page: mission 3 keeps the chosen difficulty");
        FirstMatchTalkScenes.Shared.Follow(current);
        FirstMatchTalkScenes.Shared.Skip(Time.unscaledTime - 1f);
        MissionKill(current, "hall"); MissionSteps(current, 2);
        flow.CampaignAutosave(current);
        True(current.outcome == "Victory" && !flow.CampaignEndVisible, "page: the closing talk holds the end screen");
        True(FirstMatchCampaign.Load(store).Stars(Mission03.Id) > 0, "page: progress is stored during the closing talk");

        Equal(3, flow.CampaignAfter(current), "page: mission 4 follows mission 3");

        Equal(3, CampaignPageText.MaxStars(one), "page: stars with an optional goal");
        True(!CampaignPageText.BriefLines(one)[0][1].Contains("test"), "page: mission 1 speaks for itself");
        var plain = new MissionDef { goals = new[] { MissionScript.Goal("Win") } };
        True(CampaignPageText.MaxStars(plain) == 1 && CampaignPageText.StarReasons(plain).Length == 1, "page: one star without one");
    }

    static void CampaignPageLayouts()
    {
        var large = FirstMatchComfort.LargeText;
        try
        {
            foreach (var big in new[] { false, true })
            foreach (var css in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
            foreach (var ratio in new[] { 1f, 2f })
            {
                FirstMatchComfort.LargeText = big;
                var h = FirstMatchHud.Compute(css.x * ratio, css.y * ratio, new Rect(0, 0, css.x * ratio, css.y * ratio), ratio);
                float k = CampaignLayouts.Css(h), fu = CampaignLayouts.Font(h); var at = " at " + css + " x" + ratio + (big ? " large" : "");
                void Page(string name, Rect panel, List<Rect> parts, params Rect[] touch)
                {
                    True(panel.xMin >= 0 && panel.xMax <= h.Width && panel.yMin >= 0 && panel.yMax <= h.Height + .01f, name + " fits" + at + " " + panel);
                    for (int i = 0; i < parts.Count; i++)
                    {
                        True(parts[i].width > 0 && parts[i].height > 0 && parts[i].xMin >= panel.xMin && parts[i].xMax <= panel.xMax + .01f && parts[i].yMin >= panel.yMin && parts[i].yMax <= panel.yMax + .01f, name + " part " + i + " inside" + at);
                        for (int j = i + 1; j < parts.Count; j++) False(Meet(parts[i], parts[j]), name + " parts " + i + " and " + j + " apart" + at);
                    }
                    foreach (var r in touch) True(r.height * k >= 47.9f && r.width * k >= 47.9f, name + " touch" + at + " " + r.height * k);
                }
                var list = CampaignLayouts.List(h);
                var parts = new List<Rect>(list.Rows) { list.Title, list.Subtitle, list.Back, list.Go };
                True(list.Columns == 1, "list is one column" + at);
                Page("list", list.Panel, parts, new List<Rect>(list.Rows) { list.Back, list.Go }.ToArray());
                foreach (var resume in new[] { false, true })
                {
                    var b = CampaignLayouts.Brief(h, 2, 2, resume);
                    parts = new List<Rect>(b.Lines) { b.Number, b.Title, b.GoalHead, b.Note, b.Primary, b.Back }; parts.AddRange(b.Goals); parts.AddRange(b.Difficulty); if (resume) parts.Add(b.Restart);
                    Page("brief", b.Panel, parts, b.Difficulty[0], b.Difficulty[1], b.Difficulty[2], b.Primary, b.Back);
                    True(b.Lines.Length == 2 && b.Lines[0].height >= fu * 2.8f, "brief lines have room" + at);
                    for (int choices = 4; choices <= 6; choices++)
                    {
                        var c = CampaignLayouts.Brief(h, 2, 4, resume, choices);
                        parts = new List<Rect>(c.Lines) { c.Number, c.Title, c.Hero, c.GoalHead, c.Note, c.Primary, c.Back }; parts.AddRange(c.Skills); parts.AddRange(c.Goals); parts.AddRange(c.Difficulty); if (resume) parts.Add(c.Restart);
                        Page("skills " + choices, c.Panel, parts, c.Skills);
                    }
                    var four = CampaignLayouts.Brief(h, 2, 4, resume); True(four.Panel.yMin >= 0 && four.Bottom <= h.Height + .01f && four.Goals[0].height >= fu * 1.15f - .01f, "brief with four goals" + at);
                    var e = CampaignLayouts.End(h, 3, 2, resume);
                    parts = new List<Rect>(e.Lines) { e.Title, e.Verdict, e.Stars, e.Primary, e.Campaign }; parts.AddRange(e.Reasons); if (resume) parts.Add(e.Again);
                    Page("end", e.Panel, parts, e.Primary, e.Campaign);
                    var withKeepsakes = CampaignLayouts.Brief(h, 2, 2, resume, 6, keepsakes: 4);
                    parts = new List<Rect>(withKeepsakes.Lines) { withKeepsakes.Number, withKeepsakes.Title,
                        withKeepsakes.Hero, withKeepsakes.GoalHead, withKeepsakes.Note, withKeepsakes.Primary, withKeepsakes.Back };
                    parts.AddRange(withKeepsakes.Goals); parts.AddRange(withKeepsakes.Difficulty);
                    parts.AddRange(withKeepsakes.Skills); parts.AddRange(withKeepsakes.Keepsakes);
                    if (resume) parts.Add(withKeepsakes.Restart);
                    Page("brief with keepsakes", withKeepsakes.Panel, parts, withKeepsakes.Primary, withKeepsakes.Back);
                    var found = CampaignLayouts.End(h, 3, 0, true, keepsake: true);
                    parts = new List<Rect>(found.Reasons) { found.Title, found.Verdict, found.Stars, found.Keepsake,
                        found.Primary, found.Campaign, found.Again };
                    Page("victory with keepsake", found.Panel, parts, found.Primary, found.Campaign);
                }
                if (!big) // the first visit (PRACTICE row) keeps a title
                {
                    var first = FirstMatchSetupScreen.Compute(h, false, false, 5, true, true);
                    True(first.ShowTitle || first.OneLine, "lobby: title on the first visit" + at);
                }
                foreach (var save in new[] { false, true })
                {
                    var lobby = FirstMatchSetupScreen.Compute(h, save, false, 5, true);
                    True(lobby.Campaign.height * k >= 47.9f && lobby.Campaign.width * k >= 80f && !Meet(lobby.Campaign, lobby.Medals) && !Meet(lobby.Campaign, lobby.Help) && lobby.Campaign.yMax <= lobby.Cards[0].yMin + .01f && lobby.Campaign.yMax <= lobby.Play.yMin,
                        "lobby: the campaign button" + at + " " + lobby.Campaign.width * k);
                    True(LabelFits(FirstMatchFlow.CampaignButtonText, lobby.Campaign, 12f / k), "lobby: CAMPAIGN fits at 12 dp" + at);
                }
                foreach (var m in FirstMatchCampaigns.Human.Chapters) True(LabelFits(m.Name, new Rect(0, 0, list.Rows[0].width - 130f / k, list.Rows[0].height), 12f / k), "list: " + m.Name + at);
            }
        }
        finally { FirstMatchComfort.LargeText = large; }
    }
}
