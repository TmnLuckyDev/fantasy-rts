using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // Commands are paced and imperfect. Only camps and route landmarks are known up front.
    static readonly Cell[] ReedmarshRoute =
    {
        new Cell(10, 36), new Cell(16, 22), new Cell(33, 25), new Cell(34, 26),
        new Cell(33, 39), new Cell(42, 23), new Cell(55, 36),
    };

    sealed class ReedmarshPlayer
    {
        readonly Random random;
        readonly int skill;
        int next, leg;

        public ReedmarshPlayer(int skill, int seed)
        {
            this.skill = skill;
            random = new Random(seed);
        }

        static int Distance(MatchUnit a, int x, int y) => Math.Max(Math.Abs(a.x - x), Math.Abs(a.y - y));

        public void Act(MatchState s)
        {
            if (s.tick < next) return;
            next = s.tick + (3 - skill) * Second + random.Next(Second);
            var hero = MissionHero(s);
            var party = s.units.FindAll(u => u.team == 0 && u.hp > 0);
            MatchUnit target = null;
            int nearest = 9;
            foreach (var foe in s.units)
            {
                if (foe.team != 1 || foe.hp <= 0 || FirstMatchTerrain.Fog(s, foe.x, foe.y) != 2) continue;
                int distance = Distance(hero, foe.x, foe.y);
                if (distance < nearest)
                {
                    target = foe;
                    nearest = distance;
                }
            }

            var goal = ReedmarshRoute[leg];
            if (target != null)
            {
                if (skill > 0 && random.Next(4) != 0)
                {
                    if (FirstMatchKits.Points(s, 0) > 0)
                        FirstMatchKits.TryLearn(s, 0, FirstMatchKits.PinningShot, out _);
                    FirstMatchHeroes.TryCast(s, 0, hero.id, target.x, target.y, out _);
                    if (skill == 2) FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.PinningShot, target.x, target.y, out _);
                }
                foreach (var unit in party)
                {
                    if (unit.kind == FirstMatchRaces.Scout) continue;
                    if (unit.order == "Attack" && s.units.Exists(foe => foe.id == unit.work && foe.hp > 0)) continue;
                    FirstMatchSimulation.Issue(s, 0, unit.id, "Attack", target.x, target.y, target.id);
                }
                return;
            }

            if (leg < ReedmarshRoute.Length - 1 && Distance(hero, goal.x, goal.y) <= 1)
            {
                goal = ReedmarshRoute[++leg];
                // Players stop to look around between landmarks.
                next += (3 - skill) * Second;
            }
            if (hero.order == "Move" && hero.targetX == goal.x && hero.targetY == goal.y && random.Next(3) != 0) return;
            FirstMatchSimulation.Issue(s, 0, hero.id, "Move", goal.x, goal.y, 0);
            party.Remove(hero);
            if (party.Count > 0)
                FirstMatchSimulation.IssueGroup(s, 0, party.ConvertAll(u => u.id).ToArray(), "Move", goal.x, goal.y, out _);
        }
    }

    public static (string Outcome, int Ticks, int Hero, int Losses, ulong Hash) PlayMission02(
        string difficulty, int skill, int seed, bool reload = false, Action<MatchState> look = null, Func<MatchState, MatchState> saveCheck = null)
    {
        var s = FirstMatchSimulation.NewMission(Mission02.Def.id, null, null, null, difficulty);
        var started = s.units.FindAll(u => u.team == 0 && !FirstMatchRaces.IsHero(u.kind)).ConvertAll(u => u.id);
        var player = new ReedmarshPlayer(skill, seed);
        if (saveCheck != null) s = saveCheck(s);
        while (s.tick < 420 * Second && s.outcome.Length == 0)
        {
            if (reload && s.tick > 0 && s.tick % (10 * Second) == 0) s = ReloadReedmarsh(s);
            player.Act(s);
            FirstMatchSimulation.Step(s);
            if (saveCheck != null) s = saveCheck(s);
            look?.Invoke(s);
        }
        var hero = MissionHero(s);
        int hp = hero == null ? 0 : hero.hp * 100 / FirstMatchProgression.MaxHp(s, hero);
        int losses = started.FindAll(id => !s.units.Exists(u => u.id == id && u.hp > 0)).Count;
        return (s.outcome, s.tick, hp, losses, MatchHash.Compute(s));
    }

    static MatchState ReloadReedmarsh(MatchState s)
    {
        var loaded = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        True(MatchSaveStore.IsValid(loaded), "Reedmarsh save validates");
        Equal(MatchHash.Compute(s), MatchHash.Compute(loaded), "Reedmarsh save preserves the simulation");
        return loaded;
    }

    static void ReachReedmarsh(MatchState s, string area, int x, int y)
    {
        True(FirstMatchTerrain.IsPassable(s, x, y), area + " is reachable");
        var a = Mission02.Def.Area(area);
        True(x >= a.x && x < a.x + a.width && y >= a.y && y < a.y + a.height, area + " contains the test cell");
        var hero = MissionHero(s);
        hero.x = hero.targetX = x;
        hero.y = hero.targetY = y;
        FirstMatchSimulation.Step(s);
    }

    static void VerifyMission02(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission02.Def), "mission 2 data");
        foreach (var trigger in Mission02.Def.triggers)
            foreach (var action in trigger.actions)
            {
                if (action.act == MissionDo.Say) True(action.text.Length <= 60, "bark fits");
                if (action.act == MissionDo.Talk)
                    foreach (var line in action.lines) True(line.text.Length <= 60, "talk line fits");
            }

        var levels = new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard };
        for (int skill = 0; skill < levels.Length; skill++)
            Equal("Victory", PlayMission02(levels[skill], skill, 1).Outcome, "scripted Reedmarsh win on " + levels[skill]);
        Equal(PlayMission02(MatchSetup.Normal, 1, 1), PlayMission02(MatchSetup.Normal, 1, 1, true), "reloading an actual run preserves the end");

        var orders = new[]
        {
            new[] { "racks", "road", "fire" }, new[] { "road", "racks", "fire" },
            new[] { "fire", "road", "racks" }, new[] { "racks", "fire", "road" },
            new[] { "road", "fire", "racks" }, new[] { "fire", "racks", "road" },
        };
        foreach (string difficulty in levels)
        foreach (var order in orders)
        for (int detours = 0; detours < 3; detours++)
        {
            var s = FirstMatchSimulation.NewMission(Mission02.Def.id, null, null, null, difficulty);
            FirstMatchSimulation.Step(s);
            foreach (var place in Mission02.Def.place)
                True(FirstMatchTerrain.IsPassable(s, place.x, place.y), place.kind + " has open ground at " + place.x + "," + place.y);
            int i = 0;
            foreach (string camp in order)
            {
                if (i == detours)
                {
                    ReachReedmarsh(s, "ford", 42, 23);
                    int ambush = s.mission.tagged.FindAll(u => u.tag == "ambush").Count;
                    Equal(difficulty == MatchSetup.Easy ? 0 : difficulty == MatchSetup.Normal ? 2 : 4, ambush, "ford ambush count");
                    ReachReedmarsh(s, "watch", 33, 39);
                    var racks = Mission02.Def.Area("camp_nw");
                    True(FirstMatchTerrain.Fog(s, racks.x, racks.y) > 0, "watch stone reveals the racks");
                    ReachReedmarsh(s, "hut", 34, 26);
                    MissionKill(s, "hut");
                    FirstMatchSimulation.Step(s);
                    True(s.units.Exists(u => FirstMatchMissions.Person(s, u.id)?.name == "Gammer Oll"), "Oll joins once");
                }
                MissionKill(s, camp);
                FirstMatchSimulation.Step(s);
                Equal(i++ == 2 ? "Victory" : "", s.outcome, "only all three camps end the mission");
                s = ReloadReedmarsh(s);
            }
            for (int goal = 0; goal < 4; goal++)
                Equal((int)MissionGoalState.Done, s.mission.goals[goal], "goal " + goal);
        }

        // A Scout can slip around the causes of the fighting without advancing a hero trigger.
        var scouting = FirstMatchSimulation.NewMission(Mission02.Def.id);
        var scout = scouting.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.Scout);
        foreach (var landmark in new[] { new Cell(19, 17), new Cell(29, 7), new Cell(46, 12), new Cell(52, 22), new Cell(54, 27) })
        {
            Equal("", FirstMatchSimulation.Issue(scouting, 0, scout.id, "Move", landmark.x, landmark.y, 0), "scout back path order");
            for (int i = 0; i < 30 * Second && (scout.x != landmark.x || scout.y != landmark.y); i++)
                FirstMatchSimulation.Step(scouting);
            True(scout.hp > 0 && scout.x == landmark.x && scout.y == landmark.y, "Scout reaches " + landmark.x + "," + landmark.y);
        }
        True(FirstMatchTerrain.Fog(scouting, 55, 35) > 0, "Scout sees the east camp from the lookout");
        True(scouting.mission.fired[8] < 0 && scouting.mission.fired[10] < 0, "Scout cannot activate hero triggers");

        // A live scout traverses the back bank while Nera fights and spends both points.
        int scoutLeg = 0;
        bool pin = false, flare = false, storm = false, backBank = false;
        var backRoute = new[] { new Cell(19, 17), new Cell(29, 7), new Cell(46, 12), new Cell(51, 20) };
        var directed = PlayMission02(MatchSetup.Normal, 2, 1, look: s =>
        {
            pin |= FirstMatchKits.CooldownLeft(s, 0, FirstMatchKits.PinningShot) > 0;
            storm |= FirstMatchHeroes.CooldownLeft(s, 0) > 0;
            backBank |= s.mission.fired[19] >= 0;
            if (s.outcome.Length > 0) return;
            var nera = MissionHero(s);
            if (nera != null && pin && !flare && FirstMatchKits.Points(s, 0) > 0)
            {
                FirstMatchKits.TryLearn(s, 0, FirstMatchKits.SpottersFlare, out _);
                flare = FirstMatchKits.TryCast(s, 0, nera.id, FirstMatchKits.SpottersFlare,
                    nera.x + 3, nera.y, out _) == "";
            }
            var pathfinder = s.units.Find(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.Scout);
            if (pathfinder == null || scoutLeg >= backRoute.Length) return;
            var nextCell = backRoute[scoutLeg];
            if (pathfinder.x == nextCell.x && pathfinder.y == nextCell.y)
            {
                if (++scoutLeg >= backRoute.Length) return;
                nextCell = backRoute[scoutLeg];
            }
            if (pathfinder.order != "Move" || pathfinder.targetX != nextCell.x || pathfinder.targetY != nextCell.y)
                FirstMatchSimulation.Issue(s, 0, pathfinder.id, "Move", nextCell.x, nextCell.y, 0);
        });
        True(directed.Outcome == "Victory" && pin && flare && storm && backBank,
            $"live Reedmarsh route and casts: {directed.Outcome}, pin {pin}, flare {flare}, storm {storm}, scout {backBank}");

        var skipped = FirstMatchSimulation.NewMission(Mission02.Def.id);
        MissionKill(skipped, "hob");
        MissionKill(skipped, "hut");
        FirstMatchSimulation.Step(skipped);
        ReachReedmarsh(skipped, "hut", 34, 26);
        True(skipped.mission.fired[5] < 0, "no call from the hut after rescue");
        foreach (string camp in orders[0]) MissionKill(skipped, camp);
        FirstMatchSimulation.Step(skipped);
        Equal("Victory", skipped.outcome, "detours can be skipped entirely");

        var fallen = FirstMatchSimulation.NewMission(Mission02.Def.id);
        foreach (string camp in orders[0]) MissionKill(fallen, camp);
        MissionHero(fallen).hp = 0;
        FirstMatchSimulation.Step(fallen);
        Equal("Defeat", fallen.outcome, "Nera falling takes precedence even on the last kill");
        keys.Append(" mission02=1");
    }
}
