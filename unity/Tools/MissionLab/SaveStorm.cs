#if MISSION_FIXTURE
using System;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    public static void RunSaveStorm(string[] missionIds)
    {
        var folder = Path.Combine(Path.GetTempPath(), "ashiron-save-storm-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "first-match.json");
        try
        {
            VerifyCampaignSave(new System.Text.StringBuilder());
            CheckInvalidCampaignSaves(path);
            int total = 0, talks = 0, closing = 0, crossings = 0, builds = 0, fallen = 0;
            var missions = FirstMatchMissions.All.Where(m => missionIds.Length == 0 || missionIds.Contains(m.id)).ToArray();
            True(missionIds.All(id => missions.Any(m => m.id == id)), "unknown save storm mission");
            foreach (var mission in missions)
            foreach (var difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            {
                CampaignSave.Clear(path);
                int periodic = 0, saved = 0, scenesSaved = 0, endings = 0;
                bool crossing = false, building = false, heroDown = false;
                var crossingAreas = new[] { "ford", "crossing", "causeway" }.Select(mission.Area).Where(area => area != null).ToArray();
                int closingSpeech = mission.id switch { "c1-04" => 20, "c1-05" => 9, "c1-07" => 17, _ => -1 };
                MatchState Reload(MatchState state)
                {
                    CampaignSave.Write(path, state);
                    True(CampaignSave.TryLoad(path, out var copy, out var info, mission.id), $"load {mission.id} {difficulty} at {state.tick}: {info.Reason}");
                    Equal(MatchHash.Compute(state), MatchHash.Compute(copy), $"reload hash {mission.id} {difficulty} at {state.tick}");
                    Equal(state.seats.difficulty, copy.seats.difficulty, "reload difficulty");
                    Equal(state.mission.dialogueRead, copy.mission.dialogueRead, "reload dialogue cursor");
                    Equal(state.mission.dialoguePage, copy.mission.dialoguePage, "reload dialogue page");
                    Equal(state.mission.scenePage, copy.mission.scenePage, "reload scene page");
                    saved++;
                    return copy;
                }

                MatchState Run(bool reload)
                {
                    MatchState last = null;
                    var scenes = new FirstMatchTalkScenes();
                    MatchState Check(MatchState state)
                    {
                        bool atCrossing = !crossing && (state.units.Any(u => u.team == 0 &&
                            FirstMatchRaces.IsShip(u.kind) && u.x >= 40 && u.x <= 45 && FirstMatchFerry.Aboard(state, u.id) > 0) ||
                            (crossingAreas.Length > 0 && state.units.Any(u => u.team == 0 && FirstMatchRaces.IsHero(u.kind) &&
                                crossingAreas.Any(area => area.Contains(u.x, u.y)))));
                        bool atBuilding = !building && state.buildings.Any(b => b.team == 0 && b.order == "Building");
                        bool atFall = !heroDown && FirstMatchHeroes.Fallen(state, 0, FirstMatchRaces.AldrenTheWarden);
                        if (reload)
                        {
                            if (state.tick % 10 == 0) periodic++;
                            if (state.tick % 10 == 0 || state.outcome != "" || atCrossing || atBuilding || atFall)
                                state = Reload(state);
                            crossing |= atCrossing;
                            building |= atBuilding;
                            heroDown |= atFall;
                        }
                        for (int i = state.mission.dialogueRead; i < FirstMatchMissions.LineCount(state); i++)
                        {
                            if (FirstMatchMissions.SceneAt(state, i) == null && reload)
                            {
                                state.mission.dialogueRead = i;
                                state.mission.dialoguePage = 1;
                                state = Reload(state);
                                scenesSaved++;
                                if (state.mission.said[i] / FirstMatchMissions.ActionStride == closingSpeech) endings++;
                            }
                            state.mission.dialogueRead = i + 1;
                            state.mission.dialoguePage = 0;
                        }
                        while (scenes.Pending(state))
                        {
                            if (reload)
                            {
                                int key = scenes.Key;
                                state.mission.scenePage = 1;
                                if (scenes.Line == 0)
                                {
                                    scenesSaved++;
                                    if (scenes.KeepsCamera) endings++;
                                }
                                state = Reload(state);
                                True(scenes.Pending(state) && scenes.Key == key, "same line of the same talk");
                            }
                            scenes.Advance(0);
                            if (reload && !scenes.Pending(state))
                            {
                                state = Reload(state);
                                True(!scenes.Pending(state), "completed talk stays completed on the same tick");
                            }
                        }
                        return last = state;
                    }
                    switch (mission.id)
                    {
                        case "c1-01": PlayMission01(difficulty, 1, false, Mission01Player.Road, saveCheck: Check); break;
                        case "c1-02": PlayMission02(difficulty, 2, 1, saveCheck: Check); break;
                        case Mission03.Id: PlayMission03(difficulty, Mission03Player.Good(0), saveCheck: Check); break;
                        case "c1-04": PlayLongNight(difficulty, 0, Check); break;
                        case "c1-05": PlayEmptyCamp(difficulty, 0, saveCheck: Check); break;
                        case Mission06.Id: PlayMission06(difficulty, 2, difficulty == MatchSetup.Hard ? 1 : 0, reload: false, saveCheck: Check); break;
                        case "c1-07": PlayNarrows(difficulty, 2, reload: false, trace: null, saveCheck: Check); break;
                        case "c1-08": PlayIronbreak(difficulty, 2, reload: false, saveCheck: Check); break;
                        default: throw new InvalidOperationException("No scripted player for " + mission.id);
                    }
                    Equal("Victory", last.outcome, mission.id + " " + difficulty + " reaches the closing dialogue");
                    return last;
                }

                var uninterrupted = Run(false);
                var resumed = Run(true);
                Equal(uninterrupted.outcome, resumed.outcome, mission.id + " outcome");
                Equal(uninterrupted.tick, resumed.tick, mission.id + " outcome tick");
                Equal(MatchHash.Compute(uninterrupted), MatchHash.Compute(resumed), mission.id + " final hash");
                Equal(resumed.tick / 10 + 1, periodic, mission.id + " periodic coverage");
                True(endings > 0, mission.id + " closing dialogue coverage");
                if (mission.id == "c1-07") True(crossing, "saved with live passengers midway across the Narrows");
                if (!heroDown)
                {
                    var loss = FirstMatchSimulation.NewMission(mission.id, difficulty: difficulty);
                    var hero = MissionHero(loss);
                    True(hero != null, "hero starts in " + mission.id);
                    hero.hp = 0;
                    FirstMatchSimulation.Step(loss);
                    var recovered = Reload(loss);
                    True(!recovered.units.Exists(u => u.id == hero.id && u.hp > 0), "the fallen hero stays down");
                    FirstMatchSimulation.Step(loss);
                    FirstMatchSimulation.Step(recovered);
                    Equal(MatchHash.Compute(loss), MatchHash.Compute(recovered), "same tick after a fallen hero reload");
                    heroDown = true;
                }
                total += saved;
                talks += scenesSaved;
                closing += endings;
                if (crossing) crossings++;
                if (building) builds++;
                if (heroDown) fallen++;
                Console.WriteLine($"{mission.id} {difficulty} {resumed.outcome} tick={resumed.tick} hash={MatchHash.Compute(resumed):x16} periodic={periodic} saves={saved} talks={scenesSaved} closing={endings} crossing={crossing} construction={building} heroDown={heroDown}");
            }
            int pairs = missions.Length * 3;
            True(talks > 0 && closing > 0 && fallen == pairs, "save storm covers dialogue and fallen heroes");
            if (missionIds.Length == 0) True(crossings > 0 && builds > 0, "save storm covers crossings and construction");
            Console.WriteLine($"SAVE_STORM_OK pairs={pairs} reloads={total} talks={talks} closing={closing} crossingRuns={crossings} constructionRuns={builds} heroDownRuns={fallen}");
        }
        finally { Directory.Delete(folder, true); }
    }

    static void CheckInvalidCampaignSaves(string path)
    {
        var slot = CampaignSave.PathFor(path);
        var first = FirstMatchSimulation.NewMission(Mission01.Def.id);
        var second = FirstMatchSimulation.NewMission(Mission02.Def.id);
        void Refuse(string text, string reason, string expected = null)
        {
            File.WriteAllText(slot, text);
            True(!CampaignSave.TryLoad(path, out var state, out var info, expected) && state == null, "bad save did not load");
            Equal(reason, info.Reason, "bad save message");
        }

        Refuse("", CampaignSave.DamagedReason);
        Refuse("{broken", CampaignSave.DamagedReason);
        first.revision++;
        Refuse(MatchSaveStore.Text(first), CampaignSave.NewReason);
        first.revision -= 2;
        Refuse(MatchSaveStore.Text(first), CampaignSave.OldReason);
        first.revision++;
        first.mission.version++;
        Refuse(MatchSaveStore.Text(first), CampaignSave.NewReason);
        first.mission.version--;
        Refuse(MatchSaveStore.Text(first).Replace("\"mission\":{\"version\":1", "\"mission\":{\"version\":0"), CampaignSave.OldReason);
        first.mission.said.Add(int.MaxValue);
        Refuse(MatchSaveStore.Text(first), CampaignSave.DamagedReason);
        first.mission.said.RemoveAt(first.mission.said.Count - 1);
        File.WriteAllText(slot + ".previous", MatchSaveStore.Text(second));
        first.settings.map = second.settings.map;
        Refuse(MatchSaveStore.Text(first), CampaignSave.DamagedReason);
        Refuse(MatchSaveStore.Text(second), "The save belongs to a different mission.", first.mission.id);
        File.WriteAllText(slot + ".previous", MatchSaveStore.Text(second));
        File.WriteAllText(slot, "{broken");
        True(CampaignSave.TryLoad(path, out var restored, out var recovery, second.mission.id) &&
            restored.mission.id == second.mission.id && recovery.Reason == CampaignSave.RecoveryReason,
            "same-mission previous generation recovers with a message");
        CampaignSave.Clear(path);
        first.settings.map = Mission01.Def.map;
        CampaignSave.Write(path, first);
        CampaignSave.Write(path, first);
        CampaignSave.Write(path, second);
        Refuse("{broken", CampaignSave.DamagedReason);
        Console.WriteLine("INVALID_CAMPAIGN_OK empty malformed match-version mission-version invalid-dialogue wrong-map wrong-mission previous");
    }
}
#endif
