using System;
using System.IO;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // AI-523: the mission's own save slot, the progress record and the stars, on the AI-522 test missions.
    static void VerifyCampaignSave(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var list = TestMissions();
        var before = FirstMatchMissions.Extra;
        var folder = Path.Combine(Path.GetTempPath(), "ashiron-campaign-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        FirstMatchMissions.Extra = id => list.Find(d => d.id == id);
        try
        {
            CampaignSlotScript(list, Path.Combine(folder, "first-match.json"));
            CampaignRecordScript(list);
            VerifyOrcCageMemory();
            VerifyKeepsakes(keys, Path.Combine(folder, "keepsakes.json"));
        }
        finally { FirstMatchMissions.Extra = before; Directory.Delete(folder, true); }
        CampaignFinaleProgress();
        keys.Append(" campaign_save=1");
    }

    public static void VerifyKeepsakes(StringBuilder keys, string path)
    {
        bool enabled = CampaignKeepsakes.Enabled;
        int expected = 0;
        var store = new MemorySetupStore();
        var record = FirstMatchCampaign.Load(store);
        var wins = new System.Collections.Generic.List<MatchState>();
        foreach (var mission in FirstMatchMissions.All)
        {
            var match = FirstMatchCampaign.Start(record, mission.id, difficulty: MatchSetup.Normal);
            Equal(enabled ? expected : 0, match.campaignKeepsakes, "only earlier finds carry to " + mission.id);
            ConsoleTrace(mission.id, match);
            foreach (var item in CampaignKeepsakes.All)
            {
                if (item.MissionId != mission.id) continue;
                True(mission.goals[item.Goal].optional, item.Name + " is attached to an optional goal");
                match.mission.goals[item.Goal] = (int)MissionGoalState.Done;
                match.outcome = "Defeat";
                Equal(null, FirstMatchCampaign.KeepsakeFound(match), "a loss gives no keepsake");
                Equal(0, FirstMatchCampaign.Record(record, match), "a loss adds no campaign progress");
                match.outcome = "Victory";
                Equal(enabled ? item : null, FirstMatchCampaign.KeepsakeFound(match), "victory end card");
                FirstMatchCampaign.Record(record, match);
                True(FirstMatchCampaign.Save(store, record), "write the campaign record");
                record = FirstMatchCampaign.Load(store);
                wins.Add(match);
                expected |= item.Bit;
            }
        }
        foreach (var win in wins)
        {
            win.mission.goals = new int[win.mission.goals.Length];
            Equal(null, FirstMatchCampaign.KeepsakeFound(win), "a win without the find gives no keepsake");
            FirstMatchCampaign.Record(record, win);
        }

        string finaleId = Mission08.Def.id;
        var earlier = CampaignChoice.LitBeacon;
        var finale = FirstMatchCampaign.Start(record, finaleId, difficulty: MatchSetup.Normal);
        var plainFinale = FirstMatchSimulation.NewMission(finaleId, earlierChoices: earlier, difficulty: MatchSetup.Normal);
        var hero = MissionHero(finale);
        var plainHero = MissionHero(plainFinale);
        Equal(enabled ? 15 : 0, finale.campaignKeepsakes, "all four campaign finds survive replay and reload");
        int health = enabled ? 30 : 0;
        Equal(health, hero.hp - plainHero.hp, "Marsh Cloak starting health");
        Equal(health, FirstMatchProgression.MaxHp(finale, hero) - FirstMatchProgression.MaxHp(plainFinale, plainHero), "Marsh Cloak maximum health");
        var enemy = new MatchUnit { kind = FirstMatchRaces.Trained(finale, 1, Role.Blade), team = 1, hp = 100 };
        var incoming = new MatchMissile { team = 1, kind = enemy.kind };
        var outgoing = new MatchMissile { team = 0, kind = hero.kind };
        Equal(enabled ? 1 : 0, FirstMatchSimulation.ArrowDamage(plainFinale, incoming, plainHero) - FirstMatchSimulation.ArrowDamage(finale, incoming, hero), "Reeve's Buckler ordinary armour");
        Equal(enabled ? 3 : 0, FirstMatchSimulation.ArrowDamage(finale, outgoing, enemy) - FirstMatchSimulation.ArrowDamage(plainFinale, outgoing, enemy), "Fenwick's Whetstone ordinary damage");
        int[] fog = finale.humanVisibility, plainFog = plainFinale.humanVisibility;
        True(enabled ? Array.FindAll(fog, cell => cell > 0).Length > Array.FindAll(plainFog, cell => cell > 0).Length
            : Array.FindAll(fog, cell => cell > 0).Length == Array.FindAll(plainFog, cell => cell > 0).Length, "Beacon Lamp expands starting fog only when enabled");
        Equal(0, finale.campaignKeepsakes & ~CampaignKeepsakes.Allowed(finaleId), "the saved mask is valid for this chapter");

        var text = MatchSaveStore.Text(finale);
        Equal(enabled, text.Contains("\"campaignKeepsakes\""), "keep the old save format while disabled");
        CampaignSave.Write(path, finale);
        True(CampaignSave.TryLoad(path, out var resumed, out var info), "reload the expedition");
        Equal(finale.campaignKeepsakes, info.Keepsakes, "resume briefing displays the saved expedition");
        Equal(MatchHash.Compute(finale), MatchHash.Compute(resumed), "the expedition hash survives resume");
        if (!enabled)
        {
            File.WriteAllText(CampaignSave.PathFor(path), text.Insert(1, "\"campaignKeepsakes\":15,"));
            Equal(CampaignSaveState.Changed, CampaignSave.Read(path).State, "a powered expedition must restart when switched off");
        }

        int ReturnHp(MatchState state)
        {
            MissionHero(state).hp = 0;
            FirstMatchSimulation.Step(state);
            var hall = FirstMatchScout.Hall(state, 0);
            state.bank[0] = 1000; state.bank[1] = 1000;
            BuildIronbreakFarm(state, state.units.Find(u => u.team == 0 && u.kind == "Peasant"));
            Equal("", FirstMatchTroops.Train(state, 0, hall.id, FirstMatchRaces.AldrenTheWarden, out _), "buy back Aldren");
            for (int i = 0; i < FirstMatchTroops.TrainTicks(FirstMatchRaces.AldrenTheWarden); i++)
                FirstMatchScout.ProductionTick(state);
            return MissionHero(state).hp;
        }
        Equal(health, ReturnHp(resumed) - ReturnHp(plainFinale), "replacement hero keeps the health bonus after reload");
        var old = new CampaignRecord();
        old.missions.Add(new CampaignMissionRecord { id = Mission01.Def.id, stars = 2 });
        Equal(enabled ? 1 : 0, FirstMatchCampaign.KeepsakesFor(old, Mission02.Def.id), "old two-star records keep their finds");
        var skirmish = FirstMatchSimulation.NewMatch();
        var ordinary = MatchSaveStore.Text(skirmish);
        Equal(0, skirmish.campaignKeepsakes, "ordinary matches begin without keepsakes");
        True(!ordinary.Contains("\"campaignKeepsakes\""), "ordinary matches never save keepsakes");
        ConsoleTrace("skirmish", skirmish);
        keys.Append(" campaign_keepsakes=1");
    }

    static void ConsoleTrace(string id, MatchState state)
    {
#if MISSION_FIXTURE
        Console.WriteLine($"AI588 {id} hash={MatchHash.Compute(state):x16} mask={state.campaignKeepsakes}");
#endif
    }

    static void CampaignFinaleProgress()
    {
        var store = new MemorySetupStore();
        var progress = FirstMatchCampaign.Load(store);
        var camp = FirstMatchCampaign.Start(progress, Mission05.Def.id);
        camp.outcome = "Victory";
        camp.mission.goals[Mission05.SpareWorkersGoalIndex] = (int)MissionGoalState.Done;
        Equal(1, FirstMatchCampaign.Record(progress, camp), "campaign: only one of the camp's optional goals was met");
        Equal(1 << Mission05.SpareWorkersGoalIndex, progress.Of(Mission05.Def.id).optionalGoals, "campaign: the choice is stored");
        progress.missions.Add(new CampaignMissionRecord { id = Mission07.Def.id, stars = 2 });
        FirstMatchCampaign.Save(store, progress);

        progress = FirstMatchCampaign.Load(store);
#if UNITY_EDITOR
        Equal(FirstMatchCampaigns.Human.Subtitle, CampaignPageText.ListSubtitle(progress), "campaign: the finale is still unwon");
#else
        Equal(0, progress.Stars(Mission08.Def.id), "campaign: the finale is still unwon");
#endif
        var finale = FirstMatchCampaign.Start(progress, Mission08.Def.id);
        var aldren = finale.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
        aldren.x = 57;
        aldren.y = 15;
        finale.progression.hall[0] = 2;
        int wood = finale.bank[1];
        FirstMatchSimulation.Step(finale);
        finale.tick += 8 * Second;
        FirstMatchSimulation.Step(finale);
        Equal(wood + 100, finale.bank[1], "campaign: both callbacks survive the progress reload");
        MissionKill(finale, "fort");
        MissionSteps(finale, 2);
        Equal("Victory", finale.outcome, "campaign: the fort completes the story");
        Equal(3, FirstMatchCampaign.Record(progress, finale), "campaign: the intact bell grants the optional stars");
        FirstMatchCampaign.Save(store, progress);
#if UNITY_EDITOR
        Equal("Campaign won. 6 stars.", CampaignPageText.ListSubtitle(FirstMatchCampaign.Load(store)), "campaign: the ending and total survive reload");
#else
        Equal(6, FirstMatchCampaign.TotalStars(FirstMatchCampaign.Load(store)), "campaign: the total survives reload");
#endif
    }

    static void VerifyOrcCageMemory()
    {
        var store = new MemorySetupStore();
        store.Set(FirstMatchCampaign.Key, "{\"version\":1,\"missions\":[{\"id\":\"c1-06\",\"stars\":1}]}");
        var record = FirstMatchCampaign.Load(store);
        Equal<string[]>(null, FirstMatchCampaign.BriefMemory(record, Mission07.Def.id), "old records did not choose");
        var delve = FirstMatchSimulation.NewMission(Mission06.Id);
        delve.outcome = "Victory";
        delve.mission.goals[3] = (int)MissionGoalState.Done;
        foreach (bool opened in new[] { true, false })
        {
            delve.mission.goals[Mission06.OrcCagesGoal] = (int)(opened ? MissionGoalState.Done : MissionGoalState.Failed);
            FirstMatchCampaign.Record(record, delve);
            True(FirstMatchCampaign.Save(store, record), "cage choice saves");
            record = FirstMatchCampaign.Load(store);
            Equal(opened ? "Gorak" : "Aldren", FirstMatchCampaign.BriefMemory(record, Mission07.Def.id)?[0],
                "the latest victory changes who remembers in the next briefing");
            Equal(3, record.Stars(Mission06.Id), "the route cannot erase earned optional credit");
        }
    }

    static bool Refused(Action write)
    {
        try { write(); return false; }
        catch (InvalidDataException) { return true; }
    }

    static void CampaignSlotScript(System.Collections.Generic.List<MissionDef> list, string path)
    {
        var slot = CampaignSave.PathFor(path);
        var skirmish = FirstMatchSimulation.NewMatch();
        var whole = FirstMatchSimulation.NewMission("test-hold");
        var half = FirstMatchSimulation.NewMission("test-hold");
        Equal(CampaignSaveState.None, CampaignSave.Read(path).State, "nothing saved yet");
        True(Refused(() => MatchSaveStore.Save(path, half)), "the skirmish slot refuses a mission");
        True(Refused(() => CampaignSave.Write(path, skirmish)), "the mission slot refuses a skirmish");
        MatchSaveStore.Save(path, skirmish);
        var skirmishText = File.ReadAllText(path);
        MissionSteps(whole, 8 * Second); MissionSteps(half, 8 * Second);
        CampaignSave.Write(path, half); CampaignSave.Write(path, half);
        Equal(skirmishText, File.ReadAllText(path), "a mission leaves the skirmish save alone");

        True(CampaignSave.TryLoad(path, out var resumed, out var info) && info.CanResume && info.MissionId == "test-hold" && info.Reason == "", "resume");
        MissionSteps(whole, 600 * Second); MissionSteps(resumed, 600 * Second);
        True(whole.outcome.Length > 0, "the mission ends");
        Equal(MatchHash.Compute(whole), MatchHash.Compute(resumed), "a break does not change the end");

        var missionText = File.ReadAllText(slot);
        MatchSaveStore.Save(path, skirmish);
        Equal(missionText, File.ReadAllText(slot), "a skirmish leaves the mission save alone");

        var def = list.Find(d => d.id == "test-hold");
        def.revision++;
        info = CampaignSave.Read(path);
        True(info.State == CampaignSaveState.Changed && info.Reason == CampaignSave.ChangedReason && !CampaignSave.TryLoad(path, out _, out _), "a changed mission is refused with a reason");
        def.revision--;
        list.Remove(def);
        Equal(CampaignSave.GoneReason, CampaignSave.Read(path).Reason, "an unknown mission");
        list.Add(def);

        File.WriteAllText(slot, "{broken");
        True(CampaignSave.TryLoad(path, out _, out _), "a damaged save falls back to the generation before");
        File.WriteAllText(slot, "{broken"); File.WriteAllText(slot + ".previous", "{broken");
        info = CampaignSave.Read(path);
        True(info.State == CampaignSaveState.Damaged && info.Reason == CampaignSave.DamagedReason, "damaged");
        CampaignSave.Clear(path);
        True(CampaignSave.Read(path).State == CampaignSaveState.None && !File.Exists(slot) && MatchSaveStore.TryLoad(path, out _, out _), "cleared, the skirmish stays");
        File.WriteAllText(path, missionText); File.Delete(path + ".previous");
        True(!MatchSaveStore.TryLoad(path, out var wrong, out _) && wrong == null, "the skirmish slot does not load a mission");
    }

    static void CampaignRecordScript(System.Collections.Generic.List<MissionDef> list)
    {
        var store = new MemorySetupStore();
        var order = new[] { list.Find(d => d.id == "test-party"), list.Find(d => d.id == "test-all"), list.Find(d => d.id == "test-hold") };
        var r = FirstMatchCampaign.Load(store);
        True(r.missions.Count == 0 && FirstMatchCampaign.Next(r, order) == "test-party", "an empty record starts at the first mission");
        True(FirstMatchCampaign.Unlocked(r, "test-party", order) && !FirstMatchCampaign.Unlocked(r, "test-all", order), "only the first is open");

        MatchState Won(string id, int xp, int tick = 100, bool optional = false)
        {
            var s = FirstMatchCampaign.Start(r, id, order);
            s.heroes.version = FirstMatchHeroes.Version; s.heroes.xp[0] = xp; s.outcome = "Victory"; s.tick = tick;
            var d = FirstMatchMissions.Of(s);
            for (int i = 0; i < d.goals.Length; i++) if (d.goals[i].optional) s.mission.goals[i] = (int)(optional ? MissionGoalState.Done : MissionGoalState.Failed);
            return s;
        }

        var all = order[1]; all.targetTicks = 1000;
        Equal(1, FirstMatchCampaign.StarsFor(Won("test-all", 0)), "a win");
        Equal(2, FirstMatchCampaign.StarsFor(Won("test-all", 0, 1001, true)), "the optional goal, too late");
        Equal(3, FirstMatchCampaign.StarsFor(Won("test-all", 0, 1000, true)), "both within the time");
        Equal(0, FirstMatchCampaign.Record(r, FirstMatchCampaign.Start(r, "test-party", order), order), "a running mission is not recorded");

        var first = Won("test-party", 60);
        first.kits.version = FirstMatchKits.Version; first.kits.hero[0] = FirstMatchKits.Table.Hero(MatchSetup.Human, (int)Role.Vanguard).Id;
        first.kits.skill[0] = FirstMatchKits.RallyingHorn; first.kits.learned[0] = 1;
        Equal(1, FirstMatchCampaign.Record(r, first, order), "record");
        True(FirstMatchCampaign.Next(r, order) == "test-all" && FirstMatchCampaign.Unlocked(r, "test-all", order), "the next opens");
        var brought = FirstMatchCampaign.StartHeroes(r, "test-all", order);
        True(brought[0].xp == 60 && brought[0].skills.Length == 1 && brought[0].skills[0] == FirstMatchKits.RallyingHorn && brought[1].xp == 0, "experience and skills carry");
        Equal(0, FirstMatchCampaign.StartHeroes(r, "test-all", order, false)[0].xp, "the carry switch");
        var second = FirstMatchCampaign.Start(r, "test-all", order);
        Equal(60, second.heroes.xp[0], "the next mission starts with it");

        Equal(3, FirstMatchCampaign.Record(r, Won("test-all", 140, 500, true), order), "three stars");
        Equal(1, FirstMatchCampaign.Record(r, Won("test-all", 90), order), "a weaker replay");
        True(r.Stars("test-all") == 3 && r.Of("test-all").heroes[0].xp == 140, "the best is kept");
        FirstMatchCampaign.Record(r, Won("test-party", 60), order); FirstMatchCampaign.Record(r, Won("test-party", 60), order);
        Equal(60, FirstMatchCampaign.StartHeroes(r, "test-all", order)[0].xp, "replays do not stack");

        first.kits.skill[0] = FirstMatchKits.ShoulderCharge;
        FirstMatchCampaign.Record(r, first, order);
        Equal(FirstMatchKits.RallyingHorn, FirstMatchCampaign.StartHeroes(r, "test-all", order)[0].skills[0],
            "an equal-XP replay cannot replace the learned skill with a different kit choice");

        FirstMatchCampaign.Save(store, r);
        var back = FirstMatchCampaign.Load(store);
        True(back.Stars("test-all") == 3 && back.Of("test-party").heroes[0].skills.Length == 1 && FirstMatchCampaign.Next(back, order) == "test-hold", "saved and read");
        store.Set(FirstMatchCampaign.Key, "{nonsense");
        True(FirstMatchCampaign.Load(store).missions.Count == 0 && store.Get(FirstMatchCampaign.CorruptKey, "") == "{nonsense", "a damaged record");
        const string newer = "{\"version\":2,\"missions\":[{\"id\":\"test-party\",\"stars\":2}],\"more\":1}";
        store.Set(FirstMatchCampaign.Key, newer);
        var ahead = FirstMatchCampaign.Load(store);
        FirstMatchCampaign.Save(store, ahead);
        True(ahead.Stars("test-party") == 2 && store.Get(FirstMatchCampaign.Key, "") == newer, "a newer record is read and left alone");
        all.targetTicks = 0;
    }
}
