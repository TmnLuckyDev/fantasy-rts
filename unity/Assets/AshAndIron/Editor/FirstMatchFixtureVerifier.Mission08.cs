using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    public static void VerifyMission08(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission08.Def), "Ring the Bells data");
        True(Mission08.Def.triggers.SelectMany(t => t.actions)
            .SelectMany(a => a.act == MissionDo.Talk ? a.lines.Select(l => l.text) :
                a.act == MissionDo.Say ? new[] { a.text } : Array.Empty<string>()).All(text => text.Length <= 60),
            "dialogue line length");

        foreach (var difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var start = FirstMatchSimulation.NewMission(Mission08.Def.id, difficulty: difficulty);
            True(!FirstMatchTwoSeats.Human1(start), "Corven is run by the computer");
            True(start.units.Where(u => u.team == 0 && u.kind == "Peasant").All(u => u.order == "Idle"), "workers start idle");
            True(start.units.Concat(start.buildings).Where(b => b.team == 1).All(b => FirstMatchTerrain.Fog(start, b.x, b.y) == 0), "fort starts hidden");
            Equal(2, FirstMatchMissions.Goals(start).Count, "main goal and bell shown");
            Equal(0, FirstMatchMissions.Goals(start)[0].TicksLeft, "star time is not a deadline");
        }

        // Every ordering of the optional events around the fall of the fort. Natural battles are
        // exercised by the player below; these cases isolate the persistent trigger state.
        CheckIronbreakOrders(new List<int>(), new[] { 0, 1, 2, 3, 4 });
        var unscouted = FirstMatchSimulation.NewMission(Mission08.Def.id);
        unscouted.tick = 360 * Second - 1;
        FirstMatchSimulation.Step(unscouted);
        True(unscouted.mission.fired[Mission08.GateKnown] >= 0 && FirstMatchTerrain.Fog(unscouted, 116, 65) == 0,
            "Gorak's advice does not explore the gate");
        SetIronbreakDead(unscouted, "shrine");
        var scout = unscouted.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
        scout.x = 85; scout.y = 48;
        FirstMatchSimulation.Step(unscouted);
        True(FirstMatchTerrain.Fog(unscouted, 116, 65) > 0, "visiting the shrine still discloses the route after the advice");
        var recovery = FirstMatchSimulation.NewMission(Mission08.Def.id);
        var fallen = recovery.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
        fallen.hp = 0;
        FirstMatchSimulation.Step(recovery);
        Equal("", recovery.outcome, "Aldren may fall before either hall");
        var worker = recovery.units.Find(u => u.team == 0 && u.kind == "Peasant");
        BuildIronbreakFarm(recovery, worker);
        int gold = recovery.bank[0], wood = recovery.bank[1];
        var home = FirstMatchScout.Hall(recovery, 0);
        Equal("", FirstMatchTroops.Train(recovery, 0, home.id, FirstMatchRaces.AldrenTheWarden, out _),
            "Aldren can return at hall level one");
        Equal(gold - 460, recovery.bank[0], "hero buy-back costs 460 gold");
        Equal(wood - 80, recovery.bank[1], "hero buy-back costs 80 wood");

        CheckIronbreakRecovery();
        CheckIronbreakCallbacks();

        var closing = FirstMatchSimulation.NewMission(Mission08.Def.id);
        SetIronbreakDead(closing, "fort");
        FirstMatchSimulation.Step(closing);
        var closingSave = MatchSaveStore.Parse(MatchSaveStore.Text(closing));
        True(MatchSaveStore.IsValid(closingSave), "valid save with closing dialogue pending");
        Equal("", closingSave.outcome, "the closing scene is saved before victory");
        var scenes = new FirstMatchTalkScenes();
        True(scenes.Pending(closingSave), "loading the closing tick restores the Talk");
        True(scenes.KeepsCamera, "the closing Talk keeps the bell framed");
        Equal("bell", scenes.Current.look, "Tam puts the camera on the bell tower");
        Equal("Tam", scenes.Current.speaker, "Tam asks to ring the bell");
        True(scenes.BeforePropLight(closingSave, "bell"), "the bell starts dark");
        scenes.Advance(2f);
        Equal("Gorak", scenes.Current.speaker, "Gorak speaks after the bell rings");
        Equal("bell", scenes.Current.lightProp, "the bell rings as Gorak's line begins");
        True(!scenes.BeforePropLight(closingSave, "bell"), "the bell glows for the rest of the ending");
        scenes.Advance(3f);
        Equal("Aldren", scenes.Current.speaker, "Aldren closes the Talk");
        scenes.Advance(4f);
        True(!scenes.Pending(closingSave), "all three lines were shown");
        FirstMatchSimulation.Step(closing);
        FirstMatchSimulation.Step(closingSave);
        Equal("Victory", closing.outcome, "the next tick resolves the mission");
        Equal(MatchHash.Compute(closing), MatchHash.Compute(closingSave), "same finish when resuming the ending");

        var tie = FirstMatchSimulation.NewMission(Mission08.Def.id);
        SetIronbreakDead(tie, "home");
        SetIronbreakDead(tie, "fort");
        FirstMatchSimulation.Step(tie);
        Equal("Defeat", tie.outcome, "simultaneous halls fall to defeat");

        var match = PlayIronbreak(MatchSetup.Normal, 1, false);
        Equal("Victory", match.outcome, "average player wins");
        var loaded = PlayIronbreak(MatchSetup.Normal, 1, true);
        Equal(MatchHash.Compute(match), MatchHash.Compute(loaded), "save and resume through the same orders");
        keys.Append(" mission_eight=1");
    }

    static void CheckIronbreakCallbacks()
    {
        foreach (var choices in new[] { CampaignChoice.None, CampaignChoice.SparedWorkers | CampaignChoice.LitBeacon })
        {
            var s = FirstMatchSimulation.NewMission(Mission08.Def.id, earlierChoices: choices);
            s = MatchSaveStore.Parse(MatchSaveStore.Text(s));
            var hero = s.units.Find(u => u.kind == FirstMatchRaces.AldrenTheWarden);
            hero.x = 57;
            hero.y = 15;
            s.progression.hall[0] = 2;
            int wood = s.bank[1];
            FirstMatchSimulation.Step(s);
            s.tick += 8 * Second;
            FirstMatchSimulation.Step(s);
            var lines = Enumerable.Range(0, FirstMatchMissions.LineCount(s)).Select(i => FirstMatchMissions.Line(s, i).Text).ToArray();
            Equal(choices != CampaignChoice.None, lines.Any(text => text.Contains("Varr and Hesh")), "spared workers are remembered");
            Equal(choices != CampaignChoice.None, lines.Any(text => text.Contains("your beacon")), "Oll remembers the beacon");
            Equal(choices != CampaignChoice.None ? wood + 100 : wood, s.bank[1], "the callbacks bring supplies to this mission");
        }
    }

    static void CheckIronbreakRecovery()
    {
        MatchState Exhausted(string survivor = null, int gold = 0)
        {
            var s = FirstMatchSimulation.NewMission(Mission08.Def.id);
            var keeper = s.units.Find(u => u.team == 0 && u.kind == survivor);
            s.units.RemoveAll(u => u.team == 0 && !FirstMatchRaces.IsHeadquarters(u.kind) && u != keeper);
            s.used[0] = keeper == null ? 0 : FirstMatchTroops.Pop(keeper.kind);
            s.bank[0] = gold;
            s.bank[1] = s.bank[2] = 0;
            return s;
        }

        int peasantGold = FirstMatchTroops.GoldCost("Peasant");
        var exhausted = Exhausted(gold: peasantGold - 1);
        FirstMatchSimulation.Step(exhausted);
        Equal("Defeat", exhausted.outcome, "both halls stand but the player cannot recover");
        True(FirstMatchScout.Hall(exhausted, 0) != null && FirstMatchScout.Hall(exhausted, 1) != null, "stall defeat leaves both halls standing");
        Equal(MissionGoalState.Failed, FirstMatchMissions.Goals(exhausted)[0].State, "the main goal fails on exhaustion");

        foreach (var recovery in new[] { Exhausted("Peasant"), Exhausted("Archer"), Exhausted(gold: peasantGold) })
        {
            FirstMatchSimulation.Step(recovery);
            Equal("", recovery.outcome, "a worker, soldier or affordable worker keeps the mission live");
        }

        var queued = Exhausted(gold: peasantGold);
        Equal("", FirstMatchTroops.Train(queued, 0, FirstMatchScout.Hall(queued, 0).id, "Peasant", out _), "queue the last affordable worker");
        for (int i = 0; i < FirstMatchTroops.TrainTicks("Peasant"); i++) FirstMatchSimulation.Step(queued);
        Equal("", queued.outcome, "paid worker keeps the mission live");
        True(queued.units.Exists(u => u.team == 0 && u.kind == "Peasant" && u.order == "Idle"), "last worker finishes and waits for orders");

        var refunded = Exhausted(gold: FirstMatchScout.GoldCost);
        Equal("", FirstMatchScout.Train(refunded, 0), "queue a Scout whose refund buys a worker");
        FirstMatchSimulation.Step(refunded);
        Equal("", refunded.outcome, "the refundable queue keeps the mission live");
        Equal("", FirstMatchScout.CancelNewest(refunded, 0), "refund the Scout before it finishes");

        var lastStrike = Exhausted();
        SetIronbreakDead(lastStrike, "fort");
        FirstMatchSimulation.Step(lastStrike);
        Equal("", lastStrike.outcome, "a fallen fort takes priority over exhaustion");
        FirstMatchSimulation.Step(lastStrike);
        Equal("Victory", lastStrike.outcome, "the last strike starts the winning ending");
    }

    static void BuildIronbreakFarm(MatchState s, MatchUnit worker)
    {
        for (int x = 10; x <= 16 && s.used[0] >= FirstMatchSimulation.PopulationLimit(s, 0); x += 3)
        {
            Equal("", FirstMatchSimulation.TryBuild(s, 0, worker.id, "Farm", x, 4, out _), "place recovery housing");
            for (int i = 0; i < 30 * Second; i++) FirstMatchSimulation.Step(s);
        }
        True(s.used[0] < FirstMatchSimulation.PopulationLimit(s, 0), "room for the returning hero");
    }

    static void CheckIronbreakOrders(List<int> order, int[] events)
    {
        if (order.Count < events.Length)
        {
            foreach (int next in events.Where(e => !order.Contains(e)))
            {
                order.Add(next);
                CheckIronbreakOrders(order, events);
                order.RemoveAt(order.Count - 1);
            }
            return;
        }
        var s = FirstMatchSimulation.NewMission(Mission08.Def.id);
        var hero = s.units.Find(u => u.kind == FirstMatchRaces.AldrenTheWarden);
        // Finish the ordering even when the clock crosses six minutes after the fort falls.
        s.tick = 360 * Second - 1 - order.IndexOf(1);
        foreach (int next in order)
        {
            if (next == 0)
            {
                SetIronbreakDead(s, "shrine");
                hero.x = 85; hero.y = 48;
            }
            if (next == 2) s.progression.hall[0] = 2;
            if (next == 3) SetIronbreakDead(s, "bell");
            if (next == 4) SetIronbreakDead(s, "fort");
            FirstMatchSimulation.Step(s);
        }

        bool BeforeFort(int e) => order.IndexOf(e) < order.IndexOf(4);
        Equal(BeforeFort(2), s.mission.fired[Mission08.FriendsArrive] >= 0, "friends only arrive during the battle");
        Equal(BeforeFort(0) && order.IndexOf(0) < order.IndexOf(1),
            s.mission.fired[Mission08.ShrineFound] >= 0, "shrine reveals the gate early once");
        Equal(BeforeFort(1) && order.IndexOf(1) < order.IndexOf(0),
            s.mission.fired[Mission08.GateKnown] >= 0, "Gorak tells of an undiscovered gate");
        Equal((int)MissionPropState.Lit, s.mission.props[0], "bell rings in either tower outcome");
        var scene = FirstMatchMissions.SceneAt(s, FirstMatchMissions.LineCount(s) - 1);
        Equal("bell", scene[0].look, "closing shot survives either tower outcome");
        if (s.outcome.Length == 0) FirstMatchSimulation.Step(s);
        Equal("Victory", s.outcome, "fort always resolves the mission");
        Equal(BeforeFort(3) ? MissionGoalState.Failed : MissionGoalState.Done,
            FirstMatchMissions.Goals(s)[1].State, "tower goal is settled at the fall of the fort");
    }

    static void SetIronbreakDead(MatchState s, string tag)
    {
        foreach (var mark in s.mission.tagged.Where(t => t.tag == tag))
        {
            var unit = s.units.Find(u => u.id == mark.id) ?? s.buildings.Find(b => b.id == mark.id);
            unit.hp = 0;
        }
    }

    public static MatchState PlayIronbreak(string difficulty, int player, bool reload, Action<MatchState> trace = null, int seed = 0, Action<MatchState> tick = null, bool director = false, Func<MatchState, MatchState> saveCheck = null)
    {
        var picks = director && player == 1
            ? new[] { FirstMatchKits.RallyingHorn, FirstMatchKits.ShoulderCharge, FirstMatchKits.LastStand }
            : null;
        var learned = FirstMatchMissions.Kit(Mission08.Def.id, picks);
        var earlier = seed == 0 || player == 0 ? CampaignChoice.None : CampaignChoice.SparedWorkers;
        if (seed != 0 && player == 2) earlier |= CampaignChoice.LitBeacon;
        var s = FirstMatchSimulation.NewMission(Mission08.Def.id, learned: learned, picks: picks, difficulty: difficulty, earlierChoices: earlier);
        return PlayIronbreak(s, player, reload, trace, seed, tick, director, saveCheck);
    }

    static MatchState PlayIronbreak(MatchState s, int player, bool reload, Action<MatchState> trace = null,
        int seed = 0, Action<MatchState> tick = null, bool director = false, Func<MatchState, MatchState> saveCheck = null)
    {
        var orders = new IronbreakPlayer(player, seed, director);
        if (saveCheck != null) s = saveCheck(s);
        while (s.outcome == "" && s.tick < 25 * 60 * Second)
        {
            orders.Act(s);
            FirstMatchSimulation.Step(s);
            if (saveCheck != null) s = saveCheck(s);
            if (reload && s.tick == 450 * Second)
            {
                var saved = MatchSaveStore.Parse(MatchSaveStore.Text(s));
                True(MatchSaveStore.IsValid(saved), "valid mid-battle save");
                Equal(MatchHash.Compute(s), MatchHash.Compute(saved), "round trip at seven and a half minutes");
                s = saved;
            }
            tick?.Invoke(s);
            if (s.tick % (30 * Second) == 0) trace?.Invoke(s);
        }
        return s;
    }

    sealed class IronbreakPlayer
    {
        readonly int player, cadenceOffset, departureOffset;
        readonly bool director;
        readonly Cell[] route;
        int leg = -1, nextEconomy, nextOrder, lastRally;

        public IronbreakPlayer(int player, int seed, bool director)
        {
            this.player = player;
            this.director = director;
            cadenceOffset = seed == 0 ? 0 : seed - 15;
            departureOffset = cadenceOffset * Second;
            route = player == 0
                ? new[] { new Cell(53, 14), new Cell(66, 14), new Cell(77, 14), new Cell(105, 36), new Cell(107, 51), new Cell(140, 38), new Cell(140, 57), new Cell(138, 64) }
                : new[] { new Cell(53, 14), new Cell(66, 14), new Cell(77, 14), new Cell(79, 35), new Cell(85, 49),
                    new Cell(88, 55), new Cell(107, 53), new Cell(92, 67), new Cell(111, 68), new Cell(119, 68), new Cell(128, 67), new Cell(135, 65) };
        }

        static int Distance(MatchUnit u, int x, int y) => Math.Max(Math.Abs(x - u.x), Math.Abs(y - u.y));
        static bool Worker(MatchUnit u) => u.kind == "Peasant";
        static bool HeroUnit(MatchUnit u) => u.kind == FirstMatchRaces.AldrenTheWarden;
        static bool Visible(MatchState s, MatchUnit u) => FirstMatchTerrain.Fog(s, u.x, u.y) == 2;

        public void Act(MatchState s)
        {
            if (s.mission.fired[Mission08.FortFallen] >= 0) return;
            if (s.tick >= nextEconomy)
            {
                nextEconomy = s.tick + (player == 0 ? 10 : player == 1 ? 7 : 5) * Second + cadenceOffset;
                Economy(s);
            }
            if (s.tick < nextOrder) return;
            nextOrder = s.tick + (player == 0 ? 7 : player == 1 ? 4 : 3) * Second + cadenceOffset;
            var army = s.units.Where(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.Of(u.kind).IsUnit && !Worker(u)).ToList();
            var hero = army.Find(HeroUnit);
            var lead = hero ?? army.FirstOrDefault();
            if (lead == null) return;
            var raider = s.units.Where(u => u.team == 1 && u.hp > 0 && !Worker(u) && u.x < 30 && Visible(s, u))
                .OrderBy(u => u.x).FirstOrDefault();
            if (raider != null && Distance(lead, raider.x, raider.y) > 10)
            {
                Rally(s, army, raider.x, raider.y);
                return;
            }
            var enemy = s.units.Concat(s.buildings).Where(u => u.team == 1 && u.hp > 0 && Visible(s, u) &&
                    Distance(lead, u.x, u.y) <= 10 && (!Worker(u) || Distance(lead, u.x, u.y) <= 4))
                .OrderBy(u => Distance(lead, u.x, u.y)).FirstOrDefault();

            if (enemy != null)
            {
                var nearby = army.Where(u => Distance(u, lead.x, lead.y) <= 22).ToList();
                if (hero != null && (player > 0 || director))
                {
                    if (Distance(hero, enemy.x, enemy.y) <= 4)
                        FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
                    if (director && Distance(hero, enemy.x, enemy.y) <= 4)
                        foreach (int skill in s.kits.skill.Take(FirstMatchKits.Slots))
                            if (skill != 0 && FirstMatchKits.Table.Skill(skill).Kind != SkillKinds.Passive)
                                FirstMatchKits.TryCast(s, 0, hero.id, skill, enemy.x, enemy.y, out _);
                    if (player == 2 && !FirstMatchRaces.Of(enemy.kind).IsStructure)
                        FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.ShoulderCharge, enemy.x, enemy.y, out _);
                    if (nearby.Count >= 4 && hero.hp * 3 < FirstMatchProgression.MaxHp(s, hero))
                    {
                        FirstMatchSimulation.Issue(s, 0, hero.id, "Move", Math.Max(1, hero.x - 6), hero.y, 0);
                        nearby.Remove(hero);
                    }
                }
                foreach (var u in nearby)
                    if (u.order != "Attack" || !s.units.Concat(s.buildings).Any(e => e.id == u.work && e.hp > 0))
                        FirstMatchSimulation.Issue(s, 0, u.id, "Attack", enemy.x, enemy.y, enemy.id);
                if (leg >= 0) Rally(s, army.Except(nearby).Where(u => u != hero).ToList(), lead.x, lead.y);
                return;
            }

            // The first sortie scouts the pass. Each player takes time at home preparing an assault.
            if (leg < 0 && s.tick < (director ? 25 : player == 0 ? 425 : player == 1 ? 495 : 450) * Second + departureOffset) return;
            if (leg < 0 || (leg + 1 < route.Length && Distance(lead, route[leg].x, route[leg].y) <= 4)) leg++;
            var goal = route[leg];
            if (!director && leg >= 3 && s.tick < (player == 0 ? 655 : player == 1 ? 625 : 637) * Second + departureOffset)
            {
                var staging = route[leg - 1];
                Rally(s, army, staging.x, staging.y);
                return;
            }
            if (player > 0 && leg < 4)
            {
                var reserve = army.Where(u => !HeroUnit(u)).OrderBy(u => u.id).Take(director ? 2 : player * 4).ToList();
                var raiders = s.units.Where(u => u.team == 1 && u.hp > 0 && !Worker(u) && u.x < 38 && Visible(s, u)).ToList();
                foreach (var guard in reserve)
                {
                    var target = raiders.OrderBy(u => Distance(guard, u.x, u.y)).FirstOrDefault();
                    if (target != null) FirstMatchSimulation.Issue(s, 0, guard.id, "Attack", target.x, target.y, target.id);
                    else if (Distance(guard, 13, 9) > 5 && guard.order != "Advance")
                        FirstMatchSimulation.Issue(s, 0, guard.id, "Advance", 13, 9, 0);
                }
                army = army.Except(reserve).ToList();
            }
            Rally(s, army, goal.x, goal.y);
        }

        void Rally(MatchState s, List<MatchUnit> army, int x, int y)
        {
            if (army.Count == 0 || s.tick - lastRally < 13 * Second) return;
            lastRally = s.tick;
            var ready = army.Where(u => Distance(u, x, y) > 3).Select(u => u.id).ToArray();
            if (ready.Length == 0) return;
            FirstMatchSimulation.IssueGroup(s, 0, ready, "Advance", x, y, out _);
            var hero = army.Find(HeroUnit);
            if (hero != null && Distance(hero, x, y) > 3)
                FirstMatchSimulation.Issue(s, 0, hero.id, "Advance", x, y, 0);
        }

        void Economy(MatchState s)
        {
            if (s.tick < (player == 0 ? 30 : player == 1 ? 17 : 10) * Second) return;
            var workers = s.units.Where(u => u.team == 0 && u.hp > 0 && Worker(u)).ToList();
            var hall = FirstMatchScout.Hall(s, 0);
            if (hall == null) return;
            var mine = workers.Count / 2 + 1;
            for (int i = 0; i < workers.Count; i++)
                if (workers[i].order == "Idle") FirstMatchSimulation.Issue(s, 0, workers[i].id, "Gather", i < mine ? 0 : i % 3 == 2 ? 2 : 1, 0, 0);

            int Count(string kind) => s.buildings.Count(b => b.team == 0 && b.hp > 0 && b.kind == kind);
            var builder = workers.FindLast(u => u.order == "Gather" && u.cargo == 0);
            if (!workers.Any(u => u.order == "Build") && builder != null)
            {
                int spare = FirstMatchSimulation.PopulationLimit(s, 0) - s.used[0] - s.reserved[0];
                if (spare < 5) Build(s, builder, "Farm");
                else if (Count("Barracks") == 0) Build(s, builder, "Barracks");
                else if (Count("Blacksmith") == 0) Build(s, builder, "Blacksmith");
                else if (Count("Archery Range") == 0 && FirstMatchProgression.HallLevel(s, 0) >= 2) Build(s, builder, "Archery Range");
                else if (player > 0 && Count("Guard Tower") < 2 && FirstMatchProgression.HallLevel(s, 0) >= 2) Build(s, builder, "Guard Tower");
                else if (player > 0 && Count("Barracks") < 2 && s.tick >= 240 * Second) Build(s, builder, "Barracks");
                else if (player == 2 && Count("Stables") == 0 && FirstMatchProgression.HallLevel(s, 0) >= 3) Build(s, builder, "Stables");
            }

            if (workers.Count < 9 + player && hall.queued == 0)
                FirstMatchTroops.Train(s, 0, hall.id, "Peasant", out _);
            if (!s.units.Exists(u => u.team == 0 && u.hp > 0 && HeroUnit(u)) && hall.queued == 0)
                FirstMatchTroops.Train(s, 0, hall.id, FirstMatchRaces.AldrenTheWarden, out _);
            int level = FirstMatchProgression.HallLevel(s, 0);
            if (level == 1 || (player == 2 && level == 2 && s.tick < 560 * Second))
                FirstMatchProgression.UpgradeHall(s, 0, out _);
            if (level == 1 && s.bank[0] < 310) return;
            if (s.units.Count(u => u.team == 0 && FirstMatchRaces.Of(u.kind).IsUnit && !Worker(u)) >= 17 + player * 5) return;
            foreach (var b in s.buildings.Where(b => b.team == 0 && b.hp > 0 && b.order == "Ready" && b.queued == 0))
            {
                string kind = b.kind == "Barracks" ? player == 0 || s.tick % 3 != 0 ? "Footman" : "Pikeman"
                    : b.kind == "Archery Range" ? "Archer" : b.kind == "Stables" ? "Knight" : null;
                if (kind != null) FirstMatchTroops.Train(s, 0, b.id, kind, out _);
            }
        }

        static void Build(MatchState s, MatchUnit worker, string kind)
        {
            for (int y = 4; y <= 13; y += 3)
            for (int x = 10; x <= 29; x += 3)
                if (FirstMatchSimulation.TryBuild(s, 0, worker.id, kind, x, y, out _) == "") return;
        }
    }
}
