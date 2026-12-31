using System;
using System.IO;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    public static void VerifyCampaignRow(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        string[] difficulties = { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard };
        var order = FirstMatchMissions.All;
        Equal(8, order.Length, "campaign length");

        for (int level = 0; level < difficulties.Length; level++)
        {
            string difficulty = difficulties[level];
            string changed = difficulties[(level + 1) % difficulties.Length];
            var store = new MemorySetupStore();
            var progress = FirstMatchCampaign.Load(store);
            string folder = Path.Combine(Path.GetTempPath(), "ash-iron-campaign-" + Guid.NewGuid().ToString("N"));
            string save = Path.Combine(folder, "match");
            Directory.CreateDirectory(folder);
            try
            {
                for (int i = 0; i < order.Length; i++)
                {
                    var mission = order[i];
                    Equal(mission.id, FirstMatchCampaign.Next(progress), "next after reload");
                    for (int j = 0; j < order.Length; j++)
                        Equal(j <= i, FirstMatchCampaign.Unlocked(progress, order[j].id), "unlock " + order[j].id);

                    var start = FirstMatchCampaign.Start(progress, mission.id, difficulty: difficulty);
                    var carried = FirstMatchCampaign.StartHeroes(progress, mission.id);
                    CheckCampaignXp(start, carried, initial: true);
                    if (i == 1 || i == 3)
                    {
                        var attempt = ReloadCampaignMatch(save, start);
                        var victim = i == 1 ? MissionHero(attempt) : FirstMatchScout.Hall(attempt, 0);
                        victim.hp = 0; // Inject the loss, then let the real mission resolve it.
                        FirstMatchSimulation.Step(attempt);
                        Equal("Defeat", attempt.outcome, "defeat " + mission.id);
                        string beforeDefeat = store.Get(FirstMatchCampaign.Key, "");
                        Equal(0, FirstMatchCampaign.Record(progress, attempt), "defeat awards nothing");
                        CampaignSave.Write(save, attempt);
                        Equal("Defeat", ReloadCampaignMatch(save, attempt).outcome, "defeat resumes until acknowledged");
                        progress = ReloadCampaignRecord(store, progress);
                        Equal(beforeDefeat, store.Get(FirstMatchCampaign.Key, ""), "defeat leaves the campaign record intact");
                        CampaignSave.Clear(save);
                        var newChoice = FirstMatchCampaign.Start(progress, mission.id, difficulty: changed);
                        Equal(changed, ReloadCampaignMatch(save, newChoice).seats.difficulty, "changed difficulty survives reload");
                        CampaignSave.Clear(save);
                        start = FirstMatchCampaign.Restart(progress, attempt);
                        Equal(difficulty, start.seats.difficulty, "retry uses the lost attempt's difficulty");
                        Equal(0, start.tick, "restart starts fresh");
                        CheckCampaignXp(start, FirstMatchCampaign.StartHeroes(progress, mission.id), initial: true);
                    }

                    start = ReloadCampaignMatch(save, start);
                    if (i == 4)
                    {
                        var changedKit = FirstMatchCampaign.Start(progress, mission.id,
                            picks: new[] { FirstMatchKits.Brace }, difficulty: changed);
                        ulong openingHash = MatchHash.Compute(changedKit);
                        changedKit = ReloadCampaignMatch(save, MissionSteps(changedKit, 10 * Second));
                        var restarted = FirstMatchCampaign.Restart(progress, changedKit);
                        Equal(changed, restarted.seats.difficulty, "restart uses the saved attempt's difficulty");
                        Equal(openingHash, MatchHash.Compute(restarted), "restart restores the saved custom kit at tick zero");
                    }
                    if (i == 6 || i == 7)
                        Equal(2, FirstMatchKits.Rank(start, 0, FirstMatchKits.RallyingHorn), "Horn rank restored at " + mission.id);

                    var won = PlayCampaignMission(start, i, level);
                    Equal("Victory", won.outcome, difficulty + " " + mission.id + " at tick " + won.tick);
                    CheckCampaignXp(won, carried, initial: false);
                    won = ReloadCampaignMatch(save, won);
                    var stars = FirstMatchCampaign.Record(progress, won);
                    int optional = mission.goals.Count(g => g.optional);
                    bool allOptional = optional > 0 && FirstMatchMissions.Goals(won).Count(g => g.Optional && g.State == MissionGoalState.Done) == optional;
                    Equal(allOptional ? won.tick <= mission.targetTicks ? 3 : 2 : 1, stars, "earned stars " + mission.id);
                    progress = ReloadCampaignRecord(store, progress);
                    CampaignSave.Clear(save);
                    var heroes = progress.Of(mission.id).heroes;
                    for (int slot = 0; slot < 2; slot++)
                    {
                        Equal(Math.Max(carried[slot].xp, won.heroes.xp[slot]), heroes[slot].xp, "best XP carried forward");
                        True(carried[slot].skills.All(heroes[slot].skills.Contains), "known skills carried forward");
                    }
                    Console.WriteLine($"{difficulty} {mission.id} ticks={won.tick} stars={stars} xp={heroes[0].xp}/{heroes[1].xp} skills={string.Join(",", heroes[0].skills)}/{string.Join(",", heroes[1].skills)} hash={MatchHash.Compute(won):x16}");

                    if (i == 2 || i == 5 || i == 7)
                    {
                        var replay = ReloadCampaignMatch(save, FirstMatchCampaign.Start(progress, order[0].id, difficulty: changed));
                        Equal(0, replay.heroes.xp[0], "later XP does not enter a mission 1 replay");
                        replay = PlayCampaignMission(replay, 0, level, weaker: true);
                        replay = ReloadCampaignMatch(save, replay);
                        string before = store.Get(FirstMatchCampaign.Key, "");
                        Equal(1, FirstMatchCampaign.Record(progress, replay), "weaker replay victory");
                        progress = ReloadCampaignRecord(store, progress);
                        Equal(before, store.Get(FirstMatchCampaign.Key, ""), "weaker replay preserves every mission record");
                        CampaignSave.Clear(save);
                    }
                }
                Equal<string>(null, FirstMatchCampaign.Next(progress), "completed campaign");
                var end = progress.Of(order[7].id).heroes;
                Equal(FirstMatchHeroes.MaxXp, end[0].xp, "Aldren finishes at level 5");
                Equal(FirstMatchHeroes.XpFor(4), end[1].xp, "Nera's level 4 survives both final missions");
                True(end[0].skills.Contains(FirstMatchKits.RallyingHorn + FirstMatchKits.Rank2Order), "rank 2 survives in the final record");

                var reedmarsh = ReloadCampaignMatch(save, FirstMatchCampaign.Start(progress, Mission02.Def.id, difficulty: MatchSetup.Easy));
                Equal(0, reedmarsh.heroes.xp[1], "replay starts without XP from the original win");
                reedmarsh = ReloadCampaignMatch(save, PlayCampaignMission(reedmarsh, 1, 0));
                var beforeReplay = store.Get(FirstMatchCampaign.Key, "");
                True(FirstMatchCampaign.Record(progress, reedmarsh) > 0, "earlier mission replay finishes");
                progress = ReloadCampaignRecord(store, progress);
                Equal(beforeReplay, store.Get(FirstMatchCampaign.Key, ""), "replay without a learned skill keeps the original build");
                CampaignSave.Clear(save);
            }
            finally { Directory.Delete(folder, true); }
        }

        var old = new MemorySetupStore();
        old.Set(FirstMatchCampaign.Key, "{\"version\":1,\"missions\":[{\"id\":\"c1-01\",\"stars\":2},{\"id\":\"c1-02\",\"stars\":1,\"heroes\":[{},{}]},{\"id\":\"c1-03\",\"stars\":1,\"heroes\":[{\"xp\":300,\"skills\":[" + FirstMatchKits.RallyingHorn + "]}]}]}");
        var migrated = ReloadCampaignRecord(old, FirstMatchCampaign.Load(old));
        Equal(2, migrated.Stars("c1-01"), "old stars survive");
        Equal(0, migrated.Of("c1-02").heroes[1].xp, "missing old hero values default to zero");
        Equal("c1-04", FirstMatchCampaign.Next(migrated), "old unlock survives");
        var oldStart = FirstMatchCampaign.Start(migrated, "c1-04");
        Equal(1, FirstMatchKits.Rank(oldStart, 0, FirstMatchKits.RallyingHorn), "old learned skill stays rank 1");
        keys.Append(" campaign_row=1");
    }

    static CampaignRecord ReloadCampaignRecord(ISetupStore store, CampaignRecord progress)
    {
        True(FirstMatchCampaign.Save(store, progress), "campaign writes");
        var loaded = FirstMatchCampaign.Load(store);
        Equal(progress.missions.Count, loaded.missions.Count, "campaign record count after reload");
        foreach (var mission in progress.missions)
        {
            var back = loaded.Of(mission.id);
            Equal(mission.stars, back.stars, "saved stars " + mission.id);
            for (int slot = 0; slot < 2; slot++)
            {
                Equal(mission.heroes[slot].xp, back.heroes[slot].xp, "saved XP " + mission.id);
                True(mission.heroes[slot].skills.SequenceEqual(back.heroes[slot].skills), "saved skills " + mission.id);
            }
        }
        return loaded;
    }

    static MatchState ReloadCampaignMatch(string save, MatchState s)
    {
        CampaignSave.Write(save, s);
        True(CampaignSave.TryLoad(save, out var loaded, out _), "mission save loads " + s.mission.id);
        Equal(MatchHash.Compute(s), MatchHash.Compute(loaded), "match hash after reload " + s.mission.id);
        Equal(s.seats.difficulty, loaded.seats.difficulty, "match difficulty after reload");
        return loaded;
    }

    static void CheckCampaignXp(MatchState s, CampaignHero[] carried, bool initial)
    {
        var mission = FirstMatchMissions.Of(s);
        for (int slot = 0; slot < 2; slot++)
        {
            int cap = mission.heroLimit[slot] == 0 ? FirstMatchHeroes.MaxXp : FirstMatchHeroes.XpFor(mission.heroLimit[slot]);
            int floor = Math.Min(cap, Math.Max(carried[slot].xp, FirstMatchHeroes.XpFor(mission.heroLevel[slot])));
            if (initial) Equal(floor, s.heroes.xp[slot], "starting XP " + mission.id);
            else if (mission == Mission01.Def && slot == 0)
                Equal(FirstMatchHeroes.XpFor(2), s.heroes.xp[slot], "the ford grants level 2 above the combat cap");
            else
            {
                if (mission == Mission02.Def && slot == 1) cap = FirstMatchHeroes.XpFor(3); // The west camps can grant level 3.
                True(s.heroes.xp[slot] >= floor && s.heroes.xp[slot] <= cap, $"XP within mission limits {mission.id} slot {slot}: {s.heroes.xp[slot]} in {floor}..{cap}");
            }
        }
    }

    static MatchState PlayCampaignMission(MatchState s, int index, int level, bool weaker = false)
    {
        switch (index)
        {
            case 0:
                var road = new Mission01Player(1) { Route = weaker ? Mission01Player.Road : Mission01Player.Finds };
                return MissionSteps(s, 900 * Second, road.Act);
            case 1:
                return MissionSteps(s, 420 * Second, new ReedmarshPlayer(level, 1).Act);
            case 2:
                return PlayMission03(s, Mission03Player.Good(0)).state;
            case 3:
                return MissionSteps(s, 640 * Second, new Mission04Player("good", 0).Tick);
            case 4:
                return PlayCampaignPinewatch(s);
            case 5:
                return PlayMission06(s, level, level == 2 ? 1 : 0, reload: true).state;
            case 6:
                return PlayNarrows(s, level, reload: true, trace: null);
            case 7:
                return PlayIronbreak(s, Math.Max(1, level), reload: true);
            default:
                throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    static MatchState PlayCampaignPinewatch(MatchState s)
    {
        var economy = new Mission03Bot { s = s, p = Mission03Player.Good(0) };
        var route = new[] { new Cell(28, 19), new Cell(68, 34), new Cell(97, 57), new Cell(101, 57) };
        int leg = 0;
        return MissionSteps(s, 25 * 60 * Second, x =>
        {
            if (x.tick % (2 * Second) != 0) return;
            var hero = MissionHero(x);
            var hall = FirstMatchScout.Hall(x, 0);
            if (hall == null) return;
            if (hero == null) FirstMatchTroops.Train(x, 0, hall.id, FirstMatchRaces.AldrenTheWarden, out _);
            economy.Economy(hall);
            if (hero == null) return;
            const int horn = FirstMatchKits.RallyingHorn;
            FirstMatchKits.TryLearn(x, 0, horn, out _);
            FirstMatchKits.TryLearn(x, 0, horn + FirstMatchKits.Rank2Order, out _);
            var army = x.units.FindAll(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsCombat(u.kind));
            int Distance(MatchUnit u, int px, int py) => Math.Max(Math.Abs(u.x - px), Math.Abs(u.y - py));
            var enemy = x.units.Concat(x.buildings).Where(u => u.team == 1 && u.hp > 0 &&
                !FirstMatchRaces.IsWorker(u.kind) && FirstMatchTerrain.Fog(x, u.x, u.y) == 2)
                .Where(u => Distance(u, hero.x, hero.y) <= 10 || Distance(u, hall.x, hall.y) <= 14)
                .OrderBy(u => Distance(u, hero.x, hero.y)).FirstOrDefault();

            if (enemy != null)
            {
                if (Distance(enemy, hero.x, hero.y) <= 5)
                {
                    FirstMatchHeroes.TryCast(x, 0, hero.id, hero.x, hero.y, out _);
                    FirstMatchKits.TryCast(x, 0, hero.id, horn, hero.x, hero.y, out _);
                    FirstMatchKits.TryCast(x, 0, hero.id, FirstMatchKits.ShoulderCharge, enemy.x, enemy.y, out _);
                }
                foreach (var u in army)
                    if (u.order != "Attack" || u.work != enemy.id)
                        FirstMatchSimulation.Issue(x, 0, u.id, "Attack", enemy.x, enemy.y, enemy.id);
                return;
            }

            var goal = route[leg];
            if (leg < route.Length - 1 && Distance(hero, goal.x, goal.y) <= 2) goal = route[++leg];
            if (x.tick < 120 * Second || army.Count < 12 && leg < 2) return;
            if (x.mission.goals[0] == (int)MissionGoalState.Done)
            {
                if (Distance(hero, 101, 57) > 1)
                    FirstMatchSimulation.Issue(x, 0, hero.id, "Move", 101, 57, 0);
                return;
            }
            foreach (var u in army)
                if (Distance(u, goal.x, goal.y) > 2 && (u.order != "Advance" || u.targetX != goal.x || u.targetY != goal.y))
                    FirstMatchSimulation.Issue(x, 0, u.id, "Advance", goal.x, goal.y, 0);
        });
    }
}
