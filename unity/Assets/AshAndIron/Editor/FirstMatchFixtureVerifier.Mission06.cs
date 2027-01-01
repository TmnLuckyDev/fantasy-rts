using System;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyMission06(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission06.Def), "mission 6 data");
        foreach (var action in Mission06.Def.triggers.SelectMany(t => t.actions))
        {
            if (action.act == MissionDo.Say) True(action.text.Length <= 60, "mission 6 line fits");
            if (action.act == MissionDo.Talk)
                foreach (var line in action.lines) True(line.text.Length <= 60, "mission 6 talk fits");
        }

        string[] levels = { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard };
        for (int level = 0; level < levels.Length; level++)
        {
            string difficulty = levels[level];
            CheckDelveOrder(difficulty, new[] { "aldren-door", "hob-door", "strongroom", "rock", "orc-door" }, 0);
            CheckDelveExit(difficulty, tamDies: false);
            CheckDelveExit(difficulty, tamDies: true);
            CheckDelveExitRoom(difficulty);
            for (int tam = 0; tam <= 1; tam++)
            {
                var s = FirstMatchSimulation.NewMission(Mission06.Id, difficulty: difficulty);
                VisitDelve(s, "rock");
                Equal(0, MissionTaggedUnits(s, "villagers").Count, "miners stay captive until guards fall");
                ClearDelve(s, "rock");
                Equal(8, MissionTaggedUnits(s, "villagers").Count + MissionTaggedUnits(s, "tam").Count, "eight workers rescued");
                int limit = new[] { 5, 3, 2 }[level];
                if (tam == 1) MissionKill(s, "tam");
                var villagers = MissionTaggedUnits(s, "villagers");
                for (int loss = tam; loss < limit - 1; loss++) villagers[loss - tam].hp = 0;
                FirstMatchSimulation.Step(s);
                Equal("", s.outcome, "one casualty below defeat");
                villagers[limit - 1 - tam].hp = 0;
                FirstMatchSimulation.Step(s);
                Equal("Defeat", s.outcome, "difficulty-specific casualty limit including Tam");
            }

            var lossMatch = FirstMatchSimulation.NewMission(Mission06.Id, difficulty: difficulty);
            MissionHero(lossMatch).hp = 0;
            FirstMatchSimulation.Step(lossMatch);
            Equal("Defeat", lossMatch.outcome, "Nera's death ends the mission");

            int routeVariant = level == 2 ? 1 : 0;
            var direct = PlayMission06(difficulty, level, routeVariant, reload: false);
            var loaded = PlayMission06(difficulty, level, routeVariant, reload: true);
            Equal("Victory", direct.state.outcome, difficulty + " scripted victory");
            Equal(MatchHash.Compute(direct.state), MatchHash.Compute(loaded.state), "loaded and uninterrupted run end identically");
        }
        keys.Append(" mission06=1");
    }

    static void CheckDelveOrder(string difficulty, string[] stops, int at)
    {
        if (at < stops.Length)
        {
            for (int i = at; i < stops.Length; i++)
            {
                (stops[at], stops[i]) = (stops[i], stops[at]);
                CheckDelveOrder(difficulty, stops, at + 1);
                (stops[at], stops[i]) = (stops[i], stops[at]);
            }
            return;
        }

        var s = FirstMatchSimulation.NewMission(Mission06.Id, difficulty: difficulty);
        Equal(1, s.units.Count(u => u.team == 0 && IsHero(u.kind)), "Nera is the sole hero");
        foreach (string stop in stops)
        {
            VisitDelve(s, stop);
            switch (stop)
            {
                case "aldren-door": case "hob-door": ClearDelve(s, "prison"); break;
                case "strongroom": ClearDelve(s, "strongroom"); break;
                case "rock": ClearDelve(s, "rock"); break;
                case "orc-door": ClearDelve(s, "cages"); break;
            }
        }

        var aldren = MissionTaggedUnits(s, "aldren").Single();
        Equal("Aldren", FirstMatchMissions.Person(s, aldren.id).name, "named companion");
        True(!IsHero(aldren.kind) && !IsCombat(aldren.kind), "unarmed companion");
        Equal(2, MissionTaggedUnits(s, "arms").Count, "strongroom gift is unique");
        True(MissionTaggedUnits(s, "captain").Count >= 2, "cage choice brings the captain");
        ClearDelve(s, "exit-watch");
        VisitDelve(s, "exit");
        Equal("", s.outcome, "Nera cannot leave the captives behind");
        var villagers = MissionTaggedUnits(s, "villagers");
        var tam = MissionTaggedUnits(s, "tam").Single();
        PlaceDelve(aldren, 1, 4);
        PlaceDelve(tam, 2, 4);
        for (int i = 0; i < villagers.Count; i++) PlaceDelve(villagers[i], 1 + i, 6);
        FirstMatchSimulation.Step(s);
        Equal("", s.outcome, "opened cages require clearing the captain");

        if (stops[0] == "aldren-door")
        {
            aldren.hp = 0;
            ClearDelve(s, "captain");
            Equal("Defeat", s.outcome, "Aldren loss beats a simultaneous exit");
        }
        else
        {
            ClearDelve(s, "captain");
            Equal("Victory", s.outcome, "rescues complete in any order");
        }
    }

    static MatchState RescueDelveParty(string difficulty)
    {
        var s = FirstMatchSimulation.NewMission(Mission06.Id, difficulty: difficulty);
        VisitDelve(s, "aldren-door");
        ClearDelve(s, "prison");
        Equal("Lead Aldren and the villagers to the tunnel", FirstMatchMissions.CurrentGoal(s), "count waits for rescue");
        VisitDelve(s, "rock");
        ClearDelve(s, "rock");
        return s;
    }

    static void CheckDelveExit(string difficulty, bool tamDies)
    {
        var s = RescueDelveParty(difficulty);
        var villagers = MissionTaggedUnits(s, "villagers");
        var tam = MissionTaggedUnits(s, "tam").Single();
        var aldren = MissionTaggedUnits(s, "aldren").Single();
        int lastId = (tamDies ? tam : villagers[0]).id;
        void Missing(int count) => True(FirstMatchMissions.CurrentGoal(s).EndsWith($"({count} missing)",
            StringComparison.Ordinal), "live escape goal count");

        Missing(9);
        // Try both watch/party orders and both orders of arrival between Aldren and the villagers.
        if (tamDies)
        {
            ClearDelve(s, "exit-watch");
            PlaceDelve(aldren, 1, 4);
        }
        VisitDelve(s, "exit");
        PlaceDelve(villagers[1], 2, 6);
        FirstMatchSimulation.Step(s);
        Equal("", s.outcome, "one villager cannot finish the mission");
        for (int i = 0; i < villagers.Count; i++)
            if (villagers[i].id != lastId) PlaceDelve(villagers[i], 1 + i, 6);
        if (!tamDies) PlaceDelve(tam, 2, 4);
        PlaceDelve(aldren, 1, 4);
        FirstMatchSimulation.Step(s);
        if (!tamDies) ClearDelve(s, "exit-watch");
        Equal("", s.outcome, "a living evacuee outside prevents victory");
        Missing(1);

        // The revision-2 save already has both old arrival milestones set. A villager leaving
        // after that checkpoint still counts as missing, including after reload.
        PlaceDelve(villagers[1], 9, 6);
        FirstMatchSimulation.Step(s);
        Missing(2);
        var restored = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        True(MatchSaveStore.IsValid(restored), "revision 2 escape save resumes");
        Equal(MatchHash.Compute(s), MatchHash.Compute(restored), "escape save hash");
        s = restored;
        FirstMatchSimulation.Find(s, lastId).hp = 0;
        FirstMatchSimulation.Step(s);
        Equal("", s.outcome, "losing one evacuee leaves the escape winnable");
        Missing(1);
        var lastArrival = tamDies ? MissionHero(s) : FirstMatchSimulation.Find(s, aldren.id);
        PlaceDelve(lastArrival, 9, 6);
        PlaceDelve(FirstMatchSimulation.Find(s, villagers[1].id), 2, 6);
        FirstMatchSimulation.Step(s);
        Equal("", s.outcome, "Aldren and Nera must also be present at victory");
        Missing(tamDies ? 0 : 1);
        PlaceDelve(lastArrival, 1, 5);
        FirstMatchSimulation.Step(s);
        Equal("Victory", s.outcome, "the returning survivor completes the escape");
    }

    static void CheckDelveExitRoom(string difficulty)
    {
        var s = RescueDelveParty(difficulty);
        VisitDelve(s, "hob-door");
        VisitDelve(s, "strongroom");
        ClearDelve(s, "strongroom");
        ClearDelve(s, "exit-watch");
        var exit = Mission06.Def.Area("exit");
        var party = s.units.Where(u => u.team == 0).ToArray();
        Equal(19, party.Length, "full party including Hob and the strongroom escorts");
        var approach = Enumerable.Range(3, 5).SelectMany(y => Enumerable.Range(9, 12).Select(x => (x, y)))
            .Where(c => FirstMatchTerrain.IsPassable(s, c.x, c.y)).ToArray();
        for (int i = 0; i < party.Length; i++) PlaceDelve(party[i], approach[i].x, approach[i].y);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, party.Select(u => u.id).ToArray(), "Move", exit.CentreX, exit.CentreY,
            out _), "the full party can move to the tunnel together");
        True(party.All(u => exit.Contains(u.targetX, u.targetY)), "formation slots outside the tunnel: " + string.Join(" ", party.Where(u => !exit.Contains(u.targetX, u.targetY)).Select(u => $"{u.kind} {u.targetX},{u.targetY}")));
        for (int i = 0; i < 10 * Second && s.outcome == ""; i++) FirstMatchSimulation.Step(s);
        Equal("Victory", s.outcome, "a full party can walk into the exit");
    }

    static void VisitDelve(MatchState s, string area)
    {
        var site = Mission06.Def.Area(area);
        PlaceDelve(MissionHero(s), site.CentreX, site.CentreY);
        FirstMatchSimulation.Step(s);
    }

    static void PlaceDelve(MatchUnit unit, int x, int y)
    {
        unit.x = unit.targetX = x;
        unit.y = unit.targetY = y;
        unit.order = "Idle";
        unit.fightTarget = 0;
    }

    static void ClearDelve(MatchState s, string tag)
    {
        MissionKill(s, tag);
        FirstMatchSimulation.Step(s);
    }

    // Public simulation commands only. Route knowledge substitutes for reading the map.
    public static (MatchState state, int heroPercent, int soldiersLost, int villagersLost) PlayMission06(
        string difficulty, int player, int variant, bool reload, Action<MatchState> each = null, Func<MatchState, MatchState> saveCheck = null) =>
        PlayMission06(FirstMatchSimulation.NewMission(Mission06.Id, difficulty: difficulty), player, variant, reload, each, saveCheck);

    static (MatchState state, int heroPercent, int soldiersLost, int villagersLost) PlayMission06(
        MatchState s, int player, int variant, bool reload, Action<MatchState> each = null, Func<MatchState, MatchState> saveCheck = null,
        Action<MatchState, int> beforeStep = null)
    {
        var route = new System.Collections.Generic.List<(int x, int y, int goal)>
        {
            (39, 40, -1), (29, 39, -1), (19, 34, -1), (10, 25, -1), (8, 26, 0), (8, 22, -1)
        };
        if (player > 0) route.Add((41, 28, 3));
        route.Add((24, 14, -1));
        route.Add((28, 14, -2));
        if (player > 0) route.Add((27, 12, -3));
        if (player == 2)
        {
            route.Add((46, 11, -1));
            route.Add((50, 18, 2));
            route.Add((38, 8, -1));
        }
        route.Add((31, 5, -1));
        route.Add((12, 4, -1));
        route.Add((4, 5, 1));
        int leg = 0;
        int cadence = (player == 0 ? 31 : player == 1 ? 23 : 15) + variant % 7;
        int next = cadence, resumeAt = -1;
        bool resumed = false;
        if (saveCheck != null) s = saveCheck(s);
        each?.Invoke(s);
        while (s.outcome == "" && s.tick < 12 * 60 * Second)
        {
            if (reload && !resumed && resumeAt >= 0 && s.tick >= resumeAt)
            {
                var restored = MatchSaveStore.Parse(MatchSaveStore.Text(s));
                True(MatchSaveStore.IsValid(restored), "mission 6 save validates during pursuit");
                Equal(MatchHash.Compute(s), MatchHash.Compute(restored), "mission 6 pursuit save hash");
                s = restored;
                resumed = true;
            }

            int gold = s.bank[0];
            if (s.tick >= next)
            {
                next = s.tick + cadence + (variant < 7 ? 0 : (variant / 7 + s.tick / Second) % 4);
                var hero = MissionHero(s);
                var soldiers = s.units.Where(u => u.team == 0 && u.hp > 0 && IsCombat(u.kind)).ToArray();
                var escorts = s.units.Where(u => u.team == 0 && u.hp > 0 && u.kind == Peasant).ToArray();
                bool freed = s.mission.tagged.Any(t => t.tag == "villagers");
                if (freed && resumeAt < 0) resumeAt = s.tick + 9 * Second;
                var stop = route[leg];
                int Distance(MatchUnit u, int x, int y) => Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y));
                bool nearStop = Distance(hero, stop.x, stop.y) <= 2;
                bool arrived = stop.goal >= 0 ? s.mission.goals[stop.goal] == (int)MissionGoalState.Done
                    : stop.goal == -2 ? freed : stop.goal == -3 ? s.tick >= resumeAt + 17 * Second : nearStop;
                var enemy = s.units.Where(u => u.team == 1 && u.hp > 0 &&
                        FirstMatchTerrain.Fog(s, u.x, u.y) == 2 && soldiers.Any(p => Distance(p, u.x, u.y) <= 6))
                    .OrderBy(u => Distance(hero, u.x, u.y)).FirstOrDefault();

                if (arrived && enemy == null && leg < route.Count - 1)
                {
                    leg++;
                    stop = route[leg];
                    next += (player == 0 ? 3 : 1) * Second;
                }

                if (enemy != null && player > 0)
                {
                    foreach (var skill in FirstMatchKits.Table.Skills.Where(k => Mission06.Def.skills.Contains(k.Key)))
                    {
                        FirstMatchKits.TryLearn(s, 0, skill.Id, out _);
                        if (player == 2 || skill.Key == "quickdraw")
                            FirstMatchKits.TryCast(s, 0, hero.id, skill.Id, enemy.x, enemy.y, out _);
                    }
                    if (player == 2)
                    {
                        foreach (var soldier in soldiers)
                            if (soldier.work != enemy.id)
                                FirstMatchSimulation.Issue(s, 0, soldier.id, "Attack", enemy.x, enemy.y, enemy.id);
                    }
                }

                if (enemy == null || player < 2)
                {
                    var march = soldiers.Where(u => u != hero && Distance(u, stop.x, stop.y) > 2
                        && (u.order != "Advance" || Math.Max(Math.Abs(u.targetX - stop.x), Math.Abs(u.targetY - stop.y)) > 3))
                        .Select(u => u.id).ToArray();
                    if (march.Length > 0)
                        FirstMatchSimulation.IssueGroup(s, 0, march, "Advance", stop.x, stop.y, out _);
                    if (Distance(hero, stop.x, stop.y) > 0 && (hero.targetX != stop.x || hero.targetY != stop.y || hero.order == "Idle"))
                        FirstMatchSimulation.Issue(s, 0, hero.id, "Advance", stop.x, stop.y, 0);
                }

                var aldren = escorts.FirstOrDefault(u => FirstMatchMissions.Person(s, u.id)?.name == "Aldren");
                if (aldren != null && leg > 5 && leg < route.Count - 2 &&
                    (enemy == null || player == 0) && Distance(aldren, hero.x, hero.y) > 4)
                {
                    FirstMatchSimulation.Issue(s, 0, aldren.id, "Move", hero.x, hero.y, 0);
                }

                if (freed && stop.y <= 8 && leg >= route.Count - 2 && (player == 0 || enemy == null))
                {
                    foreach (var escort in escorts)
                    {
                        int x = stop.goal == 1 ? 2 + escort.id % 5 : stop.x + escort.id % 3 - 1;
                        int y = stop.goal == 1 ? 4 + escort.id % 3 : stop.y;
                        if ((escort.x != x || escort.y != y) && (escort.targetX != x || escort.targetY != y || escort.order == "Idle"))
                            FirstMatchSimulation.Issue(s, 0, escort.id, "Move", x, y, 0);
                    }
                }
            }

            beforeStep?.Invoke(s, gold);
            FirstMatchSimulation.Step(s);
            if (saveCheck != null) s = saveCheck(s);
            each?.Invoke(s);
        }

        var nera = MissionHero(s);
        int hp = nera == null || nera.hp <= 0 ? 0 : 100 * nera.hp / FirstMatchProgression.MaxHp(s, nera);
        int soldiersLost = 7 + s.mission.tagged.Count(t => t.tag == "hob" || t.tag == "arms") -
            s.units.Count(u => u.team == 0 && u.hp > 0 && IsCombat(u.kind));
        int villagersLost = s.mission.tagged.Count(t => (t.tag == "villagers" || t.tag == "tam") &&
            !s.units.Exists(u => u.id == t.id && u.hp > 0));
        if (reload) True(resumed, "script reaches the pursuit save point");
        return (s, hp, soldiersLost, villagersLost);
    }
}
