using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    static readonly string[] NarrowsDifficulties = { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard };

    public static void VerifyMission07(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission07.Def), "Iron Ships data");
        True(Mission07.Def.triggers.SelectMany(t => t.actions).Where(a => a.act == MissionDo.Say)
            .All(a => a.text.Length <= 60), "dialogue line length");
        for (int i = 0; i < NarrowsDifficulties.Length; i++)
        {
            var difficulty = NarrowsDifficulties[i];
            var idle = StartNarrows(difficulty);
            var goals = FirstMatchMissions.Goals(idle);
            int limit = new[] { 15, 12, 10 }[i] * 60 * Second;
            Equal(1, goals.Count, "the beacon goal is hidden until discovery");
            Equal(limit, goals[0].TicksLeft, "one clock for " + difficulty);
            True(idle.units.Where(u => u.team == 0 && u.kind == "Peasant").All(u => u.order == "Idle"), "workers wait for orders");
            True(idle.buildings.Where(b => b.team == 1).All(b => FirstMatchTerrain.Fog(idle, b.x, b.y) == 0), "enemy structures begin hidden");
            var warships = idle.units.FindAll(u => u.team == 1 && u.kind == FirstMatchRaces.WarshipKind);
            Equal(new[] { 0, 2, 3 }[i], warships.Count, "approved Warship count");
            var posts = warships.Select(u => new Cell(u.x, u.y)).ToArray();
            True(warships.All(u => FirstMatchTerrain.IsWater(idle, u.x, u.y)), "Warships start at sea");
            var sailed = new bool[warships.Count];
            for (int tick = 0; tick < 3 * Second; tick++)
            {
                FirstMatchSimulation.Step(idle);
                for (int ship = 0; ship < warships.Count; ship++)
                {
                    var u = warships[ship];
                    True(FirstMatchTerrain.IsWater(idle, u.x, u.y), "Warship patrol stays on water");
                    sailed[ship] |= Distance(u, posts[ship].x, posts[ship].y) > 0;
                }
            }
            True(sailed.All(moved => moved), "every Warship sails its patrol");
            idle.tick = limit - 1;
            while (idle.outcome == "" && idle.tick <= limit) FirstMatchSimulation.Step(idle);
            Equal("Defeat", idle.outcome, "deadline resolves inactivity on " + difficulty);

            var atLimit = StartNarrows(difficulty);
            atLimit.tick = limit - 1;
            foreach (var shed in atLimit.buildings.Where(b => b.team == 1 && b.kind == "Farm")) shed.hp = 0;
            FirstMatchSimulation.Step(atLimit);
            Equal("Defeat", atLimit.outcome, "clock wins a tie with the last shed");

            var beforeLimit = StartNarrows(difficulty);
            beforeLimit.tick = limit - 2;
            foreach (var shed in beforeLimit.buildings.Where(b => b.team == 1 && b.kind == "Farm")) shed.hp = 0;
            FirstMatchSimulation.Step(beforeLimit);
            var complete = FirstMatchMissions.Goals(beforeLimit).Single();
            Equal(MissionGoalState.Done, complete.State, "clearing the sheds stops the clock");
            Equal(0, complete.TicksLeft, "no clock during the ending");
            var closingSave = MatchSaveStore.Parse(MatchSaveStore.Text(beforeLimit));
            True(MatchSaveStore.IsValid(closingSave), "valid save with a pending ending");
            var scene = new FirstMatchTalkScenes();
            True(scene.Pending(closingSave) && scene.KeepsCamera, "the saved finale holds the camera");
            Equal("captives", scene.Current.look, "the finale frames the freed captives");
            FinishNarrows(beforeLimit);
            FinishNarrows(closingSave);
            Equal("Victory", beforeLimit.outcome, "a timely win survives the closing lines");
            Equal(MatchHash.Compute(beforeLimit), MatchHash.Compute(closingSave), "same finish when resuming the ending");

            for (int player = 0; player < NarrowsDifficulties.Length; player++)
            {
                var match = PlayNarrows(difficulty, player, reload: false, trace: null);
                True(match.outcome == "Victory" || match.outcome == "Defeat", "every player run resolves");
                if (player == i)
                {
                    Equal("Victory", match.outcome, "intended player wins on " + difficulty);
                    var saved = PlayNarrows(difficulty, player, reload: true, trace: null);
                    Equal(MatchHash.Compute(match), MatchHash.Compute(saved), "same finish after saving passengers at sea");
                }
            }
        }

        var cove = StartNarrows(MatchSetup.Normal);
        var visitor = cove.units.Find(u => u.kind == FirstMatchRaces.AldrenTheWarden);
        visitor.x = 18; visitor.y = 38;
        FirstMatchSimulation.Step(cove);
        int boatId = cove.mission.tagged.Single(e => e.tag == "oll-boat").id;
        var boat = cove.units.Single(u => u.id == boatId);
        int startX = boat.x, startY = boat.y;
        for (int tick = 0; tick < Second && boat.x == startX && boat.y == startY; tick++)
            FirstMatchSimulation.Step(cove);
        True(Distance(boat, startX, startY) > 0 && FirstMatchTerrain.IsWater(cove, boat.x, boat.y),
            "Oll's boat moves before the save");
        int ollId = cove.mission.tagged.Single(e => e.tag == "oll").id;
        True(FirstMatchFerry.Aboard(cove, boatId) == 3 && cove.units.All(u => u.id != ollId),
            "Oll and the two Archers start aboard");
        var coveSave = MatchSaveStore.Parse(MatchSaveStore.Text(cove));
        True(MatchSaveStore.IsValid(coveSave), "valid save on Oll's approach");
        for (int tick = 0; tick < 5 * Second; tick++)
        {
            FirstMatchSimulation.Step(cove);
            FirstMatchSimulation.Step(coveSave);
        }
        Equal(0, FirstMatchFerry.Aboard(cove, boatId), "Oll's boat lands its party");
        var arrivals = cove.mission.tagged.FindAll(e => e.tag == "oll" || e.tag == "oll-archer");
        Equal(3, arrivals.Count, "Oll joins with two Archers");
        True(arrivals.All(e => cove.units.Exists(u => u.id == e.id && u.team == 0 &&
            FirstMatchTerrain.IsPassable(cove, u.x, u.y))), "the party disembarks on land");
        True(Enumerable.Range(0, FirstMatchMissions.LineCount(cove))
            .Any(i => FirstMatchMissions.Line(cove, i).Speaker == "Gammer Oll"), "Oll speaks after landing");
        Equal(MatchHash.Compute(cove), MatchHash.Compute(coveSave), "same arrival after resuming Oll's crossing");

        // Isolate story triggers from travel and combat. Visit the optional sites in either order, before,
        // between, or alongside shed destruction. A victory can also leave either find untouched.
        foreach (var order in new[] { "012", "021", "102", "120", "201", "210" })
        foreach (int beacon in new[] { -1, 0, 1, 2 })
        foreach (int oll in new[] { -1, 0, 1, 2 })
        {
            var s = StartNarrows(MatchSetup.Normal);
            var hero = s.units.Find(u => u.kind == FirstMatchRaces.AldrenTheWarden);
            var sheds = s.buildings.FindAll(b => b.team == 1 && b.kind == "Farm");
            for (int step = 0; step < 3; step++)
            {
                if (step == oll) { hero.x = 18; hero.y = 38; FirstMatchSimulation.Step(s); }
                if (step == beacon) { hero.x = 39; hero.y = 36; }
                sheds[order[step] - '0'].hp = 0;
                FirstMatchSimulation.Step(s);
                Equal(step == 2 ? MissionGoalState.Done : MissionGoalState.Active,
                    FirstMatchMissions.Goals(s)[0].State, "only the last shed clears the goal");
            }
            Equal(beacon >= 0, NarrowsBeaconLit(s), "beacon stays optional");
            Equal(oll >= 0 ? 2 : 0, s.mission.tagged.Count(e => e.tag == "oll-archer"), "Oll's archers join once");
        }
        keys.Append(" mission_seven=1");
    }

    static void FinishNarrows(MatchState s)
    {
        int until = s.tick + Mission07.ClosingTicks;
        while (s.outcome == "" && s.tick < until) FirstMatchSimulation.Step(s);
    }

    static bool NarrowsBeaconLit(MatchState s) =>
        FirstMatchMissions.Goals(s).Any(g => g.Optional && g.State == MissionGoalState.Done);

    static MatchState StartNarrows(string difficulty)
    {
        var s = FirstMatchSimulation.NewMission(Mission07.Def.id, difficulty: difficulty);
        True(s != null, "Gull Narrows loads: " + FirstMatchMaps.LastError);
        return s;
    }

    // Three players with distinct command cadence, scouting, reinforcement and target selection.
    // All use production orders. Only the trigger-order cases above set positions or hit points.
    public static MatchState PlayNarrows(string difficulty, int player, bool reload, Action<MatchState, string> trace, int seed = 0, Action<MatchState> tick = null, bool director = false, Func<MatchState, MatchState> saveCheck = null) =>
        PlayNarrows(StartNarrows(difficulty), player, reload, trace, seed, tick, director, saveCheck);

    static MatchState PlayNarrows(MatchState s, int player, bool reload, Action<MatchState, string> trace, int seed = 0, Action<MatchState> tick = null, bool director = false, Func<MatchState, MatchState> saveCheck = null, Action<MatchState, int> beforeStep = null)
    {
        var workers = s.units.FindAll(u => u.team == 0 && u.kind == "Peasant");
        int cadence = new[] { 5, 3, 2 }[player] * Second + (seed == 0 ? 0 : seed - 15);
        var hero = s.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
        int heroId = hero.id;
        bool reinforced = false, boarded = false, saved = false;
        bool landed = false, beaconLanded = false, reboarded = false, returned = false;
        int leg = 0;
        var route = player == 0
            ? new[] { new Cell(56, 27), new Cell(58, 28), new Cell(64, 21), new Cell(67, 16), new Cell(68, 22), new Cell(64, 34) }
            : new[] { new Cell(57, 12), new Cell(65, 17), new Cell(67, 16), new Cell(68, 22), new Cell(64, 34) };

        MatchUnit Ferry() => s.units.Find(u => s.mission.tagged.Exists(e => e.tag == "fisher-ferry" && e.id == u.id));
        void Check(string error, string intent)
        {
            if (beforeStep == null) Equal("", error, intent + " at " + s.tick);
        }
        void Move(MatchUnit u, int x, int y)
        {
            if (u != null) Check(FirstMatchSimulation.Issue(s, 0, u.id, "Move", x, y, 0), "move to " + x + "," + y);
        }
        List<MatchUnit> Army() => s.units.FindAll(u => u.team == 0 && !FirstMatchRaces.IsShip(u.kind) &&
            !FirstMatchRaces.IsWorker(u.kind) && !FirstMatchRaces.IsHeadquarters(u.kind));
        void Board(MatchUnit ship) => Check(FirstMatchSimulation.IssueGroup(s, 0, Army().Select(u => u.id).ToArray(),
            FirstMatchFerry.BoardOrder, 0, 0, out _, ship.id), "board the Transport");
        void Unload(MatchUnit ship, int x, int y) => Check(FirstMatchSimulation.Issue(s, 0, ship.id,
            FirstMatchFerry.UnloadOrder, x, y, 1), "unload the Transport");

        for (int i = 1; i < workers.Count; i++)
            if (player > 0) Check(FirstMatchSimulation.Issue(s, 0, workers[i].id, "Gather", i < 4 ? 0 : 1, 0, 0), "order gather");
        Move(hero, player == 2 ? 18 : 26, player == 2 ? 38 : 22);
        if (player == 2 || director)
        {
            FirstMatchKits.TryLearn(s, 0, FirstMatchKits.LastStand, out _);
            FirstMatchKits.TryLearn(s, 0, FirstMatchKits.ShoulderCharge, out _);
            if (director) FirstMatchKits.TryLearn(s, 0, FirstMatchKits.RallyingHorn, out _);
        }

        if (saveCheck != null) s = saveCheck(s);
        while (s.outcome == "" && s.tick <= 15 * 60 * Second + Mission07.ClosingTicks)
        {
            if (reload && !saved && Ferry() is MatchUnit crossing && crossing.x >= 40 &&
                crossing.x <= 45 && FirstMatchFerry.Aboard(s, crossing.id) > 0)
            {
                var copy = MatchSaveStore.Parse(MatchSaveStore.Text(s));
                True(MatchSaveStore.IsValid(copy), "valid save with passengers");
                Equal(MatchHash.Compute(s), MatchHash.Compute(copy), "cargo save hash");
                s = copy;
                saved = true;
            }
            int gold = s.bank[0];
            if (s.tick % cadence == 0)
            {
                hero = s.units.Find(u => u.id == heroId);
                var ship = Ferry();
                if (player == 2 && !returned && s.units.Exists(u =>
                    s.mission.tagged.Exists(e => e.tag == "oll" && e.id == u.id)))
                {
                    Move(hero, 26, 22);
                    returned = true;
                }
                if (!reinforced && player > 0)
                {
                    var producer = s.buildings.Find(b => b.team == 0 && b.kind == "Stables");
                    reinforced = FirstMatchTroops.Train(s, 0, producer.id, FirstMatchRaces.SiegeEngine, out _) == "";
                }
                if (!boarded && ship != null && (player < 2 || returned) &&
                    (player == 0 || s.units.Exists(u => u.team == 0 && u.kind == FirstMatchRaces.SiegeEngine)))
                {
                    True(FirstMatchTerrain.IsWater(s, ship.x, ship.y), "the ready ferry is afloat");
                    Board(ship);
                    boarded = true;
                }
                if (boarded && !landed && ship != null && Army().Count == 0)
                {
                    int seaX = player == 0 ? 50 : 52, seaY = player == 0 ? 27 : 10;
                    if (player == 2 && !beaconLanded) { seaX = 31; seaY = 34; }
                    if (ship.x != seaX || ship.y != seaY) Move(ship, seaX, seaY);
                    else if (player == 2 && !beaconLanded)
                    {
                        Unload(ship, 35, 34);
                        hero = s.units.Find(u => u.id == heroId);
                        Move(hero, 39, 36);
                        beaconLanded = true;
                        trace?.Invoke(s, "island");
                    }
                    else
                    {
                        Unload(ship, player == 0 ? 54 : 57, player == 0 ? 27 : 10);
                        landed = true;
                        trace?.Invoke(s, "far shore");
                    }
                }
                if (ship != null && beaconLanded && !reboarded && NarrowsBeaconLit(s))
                {
                    Board(ship);
                    reboarded = true;
                }
                if (landed)
                {
                    var army = Army();
                    hero = s.units.Find(u => u.id == heroId);
                    var front = hero ?? army.FirstOrDefault();
                    if (front != null)
                    {
                        var point = route[leg];
                        var enemy = s.units.Concat(s.buildings).Where(u => u.team == 1 && u.hp > 0 &&
                            FirstMatchTerrain.Fog(s, u.x, u.y) == 2 && Distance(front, u.x, u.y) <= 8 &&
                            (player > 0 || FirstMatchRaces.Of(u.kind).IsBuilding))
                            .OrderBy(u => FirstMatchRaces.Of(u.kind).IsBuilding).ThenBy(u => Distance(front, u.x, u.y)).FirstOrDefault();
                        if (enemy != null)
                        {
                            foreach (var u in army)
                                if (u.order != "Attack" || u.work != enemy.id)
                                    FirstMatchSimulation.Issue(s, 0, u.id, "Attack", enemy.x, enemy.y, enemy.id);
                            if (hero != null && (player == 2 || director) && Distance(hero, enemy.x, enemy.y) <= (director ? 4 : 2))
                            {
                                FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
                                if (director) FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.RallyingHorn, hero.x, hero.y, out _);
                                FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.ShoulderCharge, enemy.x, enemy.y, out _);
                            }
                        }
                        else
                        {
                            if ((Distance(front, point.x, point.y) <= 2 || (front.order == "Idle" && Distance(front, point.x, point.y) <= 4)) && leg + 1 < route.Length) point = route[++leg];
                            if (front.order != "Advance" || front.targetX != point.x || front.targetY != point.y)
                            {
                                FirstMatchSimulation.IssueGroup(s, 0, army.Select(u => u.id).ToArray(), "Advance", point.x, point.y, out _);
                                if (director && hero != null)
                                    FirstMatchSimulation.Issue(s, 0, hero.id, "Advance", point.x, point.y, 0);
                            }
                        }
                    }
                }
            }
            beforeStep?.Invoke(s, gold);
            FirstMatchSimulation.Step(s);
            if (saveCheck != null) s = saveCheck(s);
            tick?.Invoke(s);
        }
        trace?.Invoke(s, "finish");
        if (reload) True(saved, "tested a save with live cargo");
        return s;
    }

    static int Distance(MatchUnit u, int x, int y) => Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y));
}
