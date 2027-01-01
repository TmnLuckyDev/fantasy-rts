using System;
using System.IO;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;
#if UNITY_EDITOR
using UnityEngine;
#endif

public static partial class FirstMatchFixtureVerifier
{
    const string ManyCampaignId = "fixture-orc", ManyFirst = "fixture-orc-01", ManySecond = "fixture-orc-02";

    public static void VerifyManyCampaigns(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var fixture = new CampaignDef(ManyCampaignId, "Orc fixture", "Orc fixture", MatchSetup.Orc, "fixture-orc-map-",
            new[] { new CampaignChapter(ManyCampaignOpening(), "First"), new CampaignChapter(ManyCampaignBase(), "Second") },
            new[] { new CampaignKeepsake(1, ManyFirst, 0, "Fixture keepsake", "", "", "", health: 9) },
            new[] { ("Gorak", FirstMatchRaces.GorakIronhand) },
            new[] { (ManyFirst, 0, ManySecond, CampaignChoice.LitBeacon) });
        var previous = FirstMatchCampaigns.FixtureCampaign;
        var folder = Path.Combine(Path.GetTempPath(), "ash-iron-many-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            FirstMatchCampaigns.FixtureCampaign = fixture;
            VerifyManyCampaignRecords(Path.Combine(folder, "match"));
#if UNITY_EDITOR
            VerifyManyCampaignPages(fixture, Path.Combine(folder, "menu"));
#endif
            keys.Append(" many_campaigns=1");
        }
        finally
        {
            FirstMatchCampaigns.FixtureCampaign = previous;
            Directory.Delete(folder, true);
        }
    }

    static MissionDef ManyCampaignOpening() => new MissionDef
    {
        id = ManyFirst, map = FirstMatchSettings.AshfordOriginal,
        heroLevel = new[] { 2, 1 },
        place = new[] { Put(0, FirstMatchRaces.GorakIronhand, 10, 12), Put(1, FirstMatchRaces.Footman, 20, 12, "target") },
        goals = new[] { Optional("Clear the post") },
        triggers = new[] { On(Time(0), Show(0), Say("Gorak", "Clear the post.")), On(Dead("target"), Done(0), Win()) },
    };

    static MissionDef ManyCampaignBase() => new MissionDef
    {
        id = ManySecond, map = FirstMatchSettings.IronbreakPass, race1 = MatchSetup.Human, heroMayReturn = true,
        hall0 = 1, hall1 = 2, hallLimit = 1, heroNeededUntil = 2, bank0 = new[] { 500, 300, 100 },
        buildings = new[] { "Boar Farm" }, units = new[] { FirstMatchRaces.Peon },
        place = new[] { Put(0, "Great Hall", 6, 6), Put(0, FirstMatchRaces.GorakIronhand, 17, 7) },
        goals = new[] { Goal("Hold the hall") },
        triggers = new[]
        {
            On(Time(0), Show(0)),
            On(EarlierChoice(CampaignChoice.LitBeacon), Open(HallId(2))),
            On(Time(60 * Second), Win()),
        },
    };

    static void VerifyManyCampaignRecords(string path)
    {
        const string humanRaw = "{\"version\":1,\"missions\":[{\"id\":\"c1-01\",\"stars\":3,\"heroes\":[{\"xp\":400}]},{\"id\":\"c1-04\",\"stars\":2}]}";
        const string orcKey = FirstMatchCampaign.Key + "." + ManyCampaignId;
        const string futureKey = FirstMatchCampaign.Key + ".fixture-future";
        const string unknownId = "fixture-orc-removed";
        var store = new MemorySetupStore();
        store.Set(FirstMatchCampaign.Key, humanRaw);
        store.Set(futureKey, "{\"version\":2,\"missions\":[{\"id\":\"future-01\",\"stars\":1}]}");
        var futureRaw = store.Get(futureKey, "");
        store.Set(orcKey, "{\"version\":1,\"missions\":[{\"id\":\"" + unknownId + "\",\"stars\":2}]}");
        var human = FirstMatchCampaign.Load(store);
        var humanMatch = FirstMatchCampaign.Start(human, Mission02.Def.id);
        CampaignSave.Write(path, humanMatch);
        var oldSlot = CampaignSave.PathFor(path);
        var oldSave = File.ReadAllBytes(oldSlot);

        Equal(1, FirstMatchCampaigns.Shipped.Count, "only the Human campaign ships");
        True(FirstMatchMaps.IsCampaign("fixture-orc-map-proof"), "campaign map prefixes come from definitions");
        var orc = FirstMatchCampaign.Load(store, ManyCampaignId);
        Equal(ManyFirst, FirstMatchCampaign.Next(orc), "Orc campaign opens on its first chapter");
        True(FirstMatchCampaign.Unlocked(orc, ManyFirst) && !FirstMatchCampaign.Unlocked(orc, ManySecond), "Orc unlock order");
        True(!FirstMatchCampaign.Unlocked(orc, Mission02.Def.id) && FirstMatchCampaign.Start(human, ManyFirst) == null, "chapter cannot use another campaign's record");
        Equal(0, FirstMatchCampaign.TotalStars(orc), "unknown missions and Human stars are excluded");

        var won = FirstMatchCampaign.Start(orc, ManyFirst);
        Equal(MatchSetup.Orc, FirstMatchRaces.RaceOf(won, 0), "campaign sets the player race");
        Equal(MatchSetup.Human, FirstMatchRaces.RaceOf(won, 1), "an Orc campaign defaults to a Human opponent");
        Equal(FirstMatchRaces.GorakIronhand, FirstMatchMissions.Hero(FirstMatchMissions.Of(won)).Kind, "Orc lead hero");
        int skill = FirstMatchMissions.Kit(ManyFirst)[0];
        Equal("", FirstMatchKits.TryLearn(won, 0, skill, out _), "learn a skill on the Orc kit");
        won.units.Find(u => u.team == 1).hp = 0;
        FirstMatchSimulation.Step(won);
        Equal("Victory", won.outcome, "scripted Orc victory");
        won = ReloadManyCampaignMatch(path, won);
        Equal(0, FirstMatchCampaign.Record(human, won), "a foreign victory cannot enter the Human record");
        Equal(3, FirstMatchCampaign.Record(orc, won), "record the Orc victory and optional goal");
        True(FirstMatchCampaign.Save(store, orc), "save the Orc campaign record");
        orc = FirstMatchCampaign.Load(store, ManyCampaignId);
        Equal(2, orc.Stars(unknownId), "unknown mission retained across a known victory");
        Equal(3, FirstMatchCampaign.TotalStars(orc), "only this campaign's registered victories count");
        Equal(ManySecond, FirstMatchCampaign.Next(orc), "the saved victory advances the Orc campaign");
        True(FirstMatchCampaign.Unlocked(orc, ManySecond), "second chapter unlocks across reload");

        var lost = FirstMatchCampaign.Start(orc, ManySecond);
        Equal(won.heroes.xp[0], lost.heroes.xp[0], "hero XP carries into the next Orc chapter");
        Equal(1, FirstMatchKits.Rank(lost, 0, skill), "learned skill carries into the next Orc chapter");
        Equal(1, lost.campaignKeepsakes, "own keepsake carries despite reusing a Human bit");
        Equal(0, FirstMatchCampaign.KeepsakesFor(human, ManySecond), "Human keepsakes cannot carry into Orc");
        Equal(1, FirstMatchProgression.HallLevel(lost, 0), "Great Hall level follows seat zero");
        Equal(2, FirstMatchProgression.HallLevel(lost, 1), "enemy hall level follows seat one");
        True(FirstMatchMissions.HallOpen(lost, 0, 2) && FirstMatchMissions.OpenedNotice(lost, 0) == "New: Great Hall level 2.",
            "earlier choice unlocks the Orc hall with its race name");
        True(FirstMatchMissions.BuildOpen(lost, 0, "Boar Farm") && !FirstMatchMissions.BuildOpen(lost, 0, "Farm"), "Orc building allowlist");
        var hall = FirstMatchScout.Hall(lost, 0);
        lost.units.Find(u => u.kind == FirstMatchRaces.GorakIronhand).hp = 0;
        FirstMatchSimulation.Step(lost);
        Equal("", lost.outcome, "Orc hero can still be recovered");
        Equal("", FirstMatchTroops.TrainingBlock(lost, 0, hall.id, FirstMatchRaces.GorakIronhand), "Orc buyback at a level-one Great Hall");
        hall.hp = 0;
        FirstMatchSimulation.Step(lost);
        Equal("Defeat", lost.outcome, "no recovery after the Great Hall falls");
        True(FirstMatchMissions.DefeatExplanation(lost).Contains("Gorak Ironhand"), "defeat names the Orc hero");
        lost = ReloadManyCampaignMatch(path, lost);
        var beforeLoss = store.Get(orcKey, "");
        Equal(0, FirstMatchCampaign.Record(orc, lost), "an Orc defeat awards no progress");
        True(FirstMatchCampaign.Save(store, orc), "save after the defeat");
        Equal(beforeLoss, store.Get(orcKey, ""), "defeat leaves the Orc record intact");

        string orcSlot = CampaignSave.PathFor(path, ManyCampaignId);
        string unknownSave = File.ReadAllText(orcSlot).Replace(ManySecond, unknownId);
        True(!unknownSave.Contains(ManySecond), "unknown mission save prepared");
        File.WriteAllText(orcSlot, unknownSave);
        Equal(CampaignSave.GoneReason, CampaignSave.Read(path, ManyCampaignId).Reason, "unknown mission save is safe to inspect");
        True(CampaignSave.Clear(path, ManyCampaignId), "preserve an unknown mission before replacing its slot");
        True(Directory.GetFiles(Path.GetDirectoryName(path), Path.GetFileName(orcSlot) + ".invalid-*")
            .Any(file => File.ReadAllText(file) == unknownSave), "unknown save bytes are recoverable");
        Equal(futureRaw, store.Get(futureKey, ""), "unknown campaign record is byte-for-byte untouched");
        Equal(humanRaw, store.Get(FirstMatchCampaign.Key, ""), "Human progress is byte-for-byte untouched");
        True(oldSave.SequenceEqual(File.ReadAllBytes(oldSlot)), "Human active mission save is byte-for-byte untouched");
        True(CampaignSave.TryLoad(path, out var oldMatch, out _), "old Human slot still resumes");
        Equal(MatchHash.Compute(humanMatch), MatchHash.Compute(oldMatch), "Human mission loads unchanged");
    }

    static MatchState ReloadManyCampaignMatch(string path, MatchState state)
    {
        CampaignSave.Write(path, state);
        True(CampaignSave.TryLoad(path, out var loaded, out var info, state.mission.id, ManyCampaignId), "Orc mission reload: " + info.Reason);
        Equal(MatchHash.Compute(state), MatchHash.Compute(loaded), "Orc mission hash across reload");
        return loaded;
    }

#if UNITY_EDITOR
    static void VerifyManyCampaignPages(CampaignDef fixture, string path)
    {
        var store = new MemorySetupStore();
        var flow = MakeFlow(store, false);
        flow.AttachCampaign(path, (_, _) => { });
        float now = 0;
        flow.Show();
        FirstMatchCampaigns.FixtureCampaign = new CampaignDef("empty", "Empty", "", MatchSetup.Orc, "empty-",
            new[] { new CampaignChapter(new MissionDef { id = "unplayable", map = "missing-map" }, "Unplayable") });
        True(flow.OpenCampaign(now += 1) && flow.CampaignPage == CampaignPageKind.List, "an unplayable campaign adds no selection step");
        True(flow.CampaignBack(now += 1), "leave single-campaign list");
        FirstMatchCampaigns.FixtureCampaign = fixture;
        True(flow.OpenCampaign(now += 1) && flow.CampaignPage == CampaignPageKind.Choice, "two playable campaigns open the chooser");
        True(flow.ChooseCampaign(fixture.Id, now += 1) && flow.SelectedCampaignId == fixture.Id, "choose the Orc campaign");
        True(flow.CampaignOpen(0) && !flow.CampaignOpen(1), "Orc mission order on its list");
        True(flow.PickMission(0, now += 1), "open the Orc briefing");
        True(flow.CampaignArtWanted(out _, out var player, out var enemy) && player == MatchSetup.Orc && enemy == MatchSetup.Human,
            "briefing requests the corresponding faction art");
        Equal(FirstMatchRaces.GorakIronhand, CampaignPageText.SpeakerHero(fixture, "Gorak").Kind, "Orc briefing portrait");
        True(flow.CampaignBack(now += 1) && flow.CampaignBack(now += 1) && flow.CampaignPage == CampaignPageKind.Choice, "return to campaign choice");
        True(flow.ChooseCampaign(FirstMatchCampaigns.HumanId, now += 1) && flow.CampaignOpen(0) && !flow.CampaignOpen(1), "Human list is independent");

        bool large = FirstMatchComfort.LargeText;
        try
        {
            foreach (bool big in new[] { false, true })
            {
                FirstMatchComfort.LargeText = big;
                var h = FirstMatchHud.Compute(320, 568, new Rect(0, 0, 320, 568), 1);
                var l = CampaignLayouts.Choice(h, 2);
                float css = CampaignLayouts.Css(h);
                True(l.Panel.xMin >= 0 && l.Panel.xMax <= h.Width && l.Panel.yMin >= 0 && l.Panel.yMax <= h.Height,
                    "chooser fits 320x568 in both text sizes");
                True(l.Title.yMax <= l.View.yMin && l.View.yMax <= l.Back.yMin && l.View.height >= 2 * l.Row &&
                    l.View.width * css >= 48 && l.Row * css - 4 >= 48 && l.Back.height * css >= 48,
                    "chooser keeps both campaign targets and Back separate");
                True(LabelFits(fixture.Title, l.View, 12 / css) && LabelFits(FirstMatchCampaigns.Human.Title, l.View, 12 / css),
                    "both campaign titles fit the chooser");
            }
        }
        finally { FirstMatchComfort.LargeText = large; }
    }
#endif
}
