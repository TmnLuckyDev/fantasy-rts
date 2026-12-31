using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // AI-526: a player for mission 1 that only taps: a ground tap moves the selection, a tap on a seen enemy attacks it, and
    // the two hero buttons. It looks about once a second. Talk scenes stop a real match, so ticks here are play time.
    public sealed class Mission01Player
    {
        // Neither: the skilled player (War Cry and the charge, guards before their leader, a hurt hero pulled out, rests between fights).
        public bool Careless;   // walks the hero ahead alone, remembers the men late, presses nothing in a hurry, never pulls back
        public bool Plain;      // the road player, also a new one: sends everyone in, presses no hero button, never pulls back or rests
        public Cell[] Route = Road;
        uint dice;
        int next, leg = -1, menAt, sworn;

        public int FirstBlood, Lowest = 100;
        public static readonly Cell[] Road = { new Cell(25, 17), new Cell(33, 15), new Cell(36, 17), new Cell(35, 24), new Cell(36, 26), new Cell(50, 3), new Cell(52, 15), new Cell(59, 15), new Cell(74, 12), new Cell(68, 27), new Cell(70, 39) };
        // the cart over the north bridge and the mill before the village, the old well behind the lookout
        public static readonly Cell[] Finds = { new Cell(25, 17), new Cell(23, 28), new Cell(25, 8), new Cell(33, 15), new Cell(36, 17), new Cell(35, 24), new Cell(36, 26), new Cell(50, 3), new Cell(52, 15), new Cell(54, 29), new Cell(59, 15), new Cell(74, 12), new Cell(68, 27), new Cell(70, 39) };

        public Mission01Player(int seed) { dice = (uint)seed * 2654435761u + 1; }
        int Roll(int n) { dice = dice * 1664525u + 1013904223u; return (int)((dice >> 16) % (uint)n); }

        static int Cells(MatchUnit a, int x, int y) => Math.Max(Math.Abs(a.x - x), Math.Abs(a.y - y));

        public void Act(MatchState s)
        {
            var hero = s.units.Find(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
            if (hero == null) return;
            if (FirstBlood == 0 && s.units.Exists(u => u.hp < FirstMatchProgression.MaxHp(s, u))) FirstBlood = s.tick;
            int percent = hero.hp * 100 / FirstMatchProgression.MaxHp(s, hero);
            Lowest = Math.Min(Lowest, percent);
            if (s.tick < next) return;
            next = s.tick + (Careless ? 30 + Roll(40) : 14 + Roll(20));

            var men = s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind != "Peasant" && u != hero);
            MatchUnit foe = null; int near = 9;
            foreach (var e in s.units)
                if (e.team == 1 && e.hp > 0 && Cells(hero, e.x, e.y) < near && FirstMatchTerrain.Fog(s, e.x, e.y) == 2) { foe = e; near = Cells(hero, e.x, e.y); }
            if (foe == null) // the men meet somebody the hero is not at yet
                foreach (var m in men)
                    foreach (var e in s.units)
                        if (foe == null && e.team == 1 && e.hp > 0 && Cells(m, e.x, e.y) <= 2) foe = e;

            if (foe != null && !Careless && !Plain && FirstMatchMissions.Person(s, foe.id)?.name == Mission01.Leader)
            {
                int other = 9;
                foreach (var e in s.units)
                    if (e.team == 1 && e.hp > 0 && e.id != foe.id && Cells(hero, e.x, e.y) < other && FirstMatchTerrain.Fog(s, e.x, e.y) == 2) { foe = e; other = Cells(hero, e.x, e.y); }
            }
            var all = new List<MatchUnit>(men) { hero };
            if (FirstMatchKits.Points(s, 0) > 0 && (!Careless || Roll(4) == 0)) FirstMatchKits.TryLearn(s, 0, FirstMatchKits.ShoulderCharge, out _);
            if (foe != null)
            {
                if (sworn == 0) sworn = s.tick;
                if (!Careless && !Plain && percent < 25 && men.Count >= 2) // pulls the hero out while the men hold them
                {
                    if (FirstMatchSimulation.Issue(s, 0, hero.id, "Move", hero.x + 5 * Math.Sign(hero.x - foe.x), hero.y + 5 * Math.Sign(hero.y - foe.y), 0) != "")
                        FirstMatchSimulation.Issue(s, 0, hero.id, "Move", Math.Max(1, hero.x - 5), hero.y, 0);
                    foreach (var m in men) if (m.order != "Attack") FirstMatchSimulation.Issue(s, 0, m.id, "Attack", foe.x, foe.y, foe.id);
                    return;
                }
                foreach (var u in all)
                {
                    if (Careless && u != hero && s.tick < menAt) continue;
                    var old = u.order == "Attack" ? s.units.Find(e => e.id == u.work && e.hp > 0) : null;
                    if (old == null || (!Careless && !Plain && old.id != foe.id && FirstMatchMissions.Person(s, old.id)?.name == Mission01.Leader)) FirstMatchSimulation.Issue(s, 0, u.id, "Attack", foe.x, foe.y, foe.id);
                }
                if (!Plain && (!Careless || Roll(3) == 0))
                {
                    if (Cells(hero, foe.x, foe.y) <= 2) FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
                    FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.ShoulderCharge, foe.x, foe.y, out _);
                }
                return;
            }
            sworn = 0;
            while (next < int.MaxValue && leg + 1 < Route.Length && (leg < 0 || Cells(hero, Route[leg].x, Route[leg].y) <= 1))
            {
                leg++;
                menAt = Careless ? s.tick + Roll(14 * Second) : s.tick;
            }
            if (!Careless && !Plain && percent < 40) // catches breath before the next fight
            {
                foreach (var u in all) if (u.order == "Move") FirstMatchSimulation.Issue(s, 0, u.id, "Stop", u.x, u.y, 0);
                return;
            }
            var goal = Route[Math.Max(0, leg)];
            var walkers = new List<int>();
            if (hero.order != "Move" || Cells(hero, hero.targetX, hero.targetY) == 0) walkers.Add(hero.id);
            if (s.tick >= menAt)
                foreach (var m in men) if (m.order != "Move" && Cells(m, goal.x, goal.y) > 2) walkers.Add(m.id);
            if (walkers.Count > 0 && (Cells(hero, goal.x, goal.y) > 1 || walkers.Count > 1))
                FirstMatchSimulation.IssueGroup(s, 0, walkers.ToArray(), "Move", goal.x, goal.y, out _);
        }
    }

    public struct Mission01Run
    {
        public string Outcome;
        public int Ticks, FirstBlood, HeroEnd, HeroLowest, MenLost, Stars, LevelTick, MeanGap, MaxGap; // gaps: from the last blow of a fight to the first of the next
    }

    public static Mission01Run PlayMission01(string difficulty, int seed, bool careless, Cell[] route, Action<MatchState> look = null, bool plain = false, int reload = 0, Func<MatchState, MatchState> saveCheck = null)
    {
        var s = FirstMatchSimulation.NewMission(Mission01.Def.id, null, null, null, difficulty);
        var p = new Mission01Player(seed) { Careless = careless, Plain = plain, Route = route };
        var four = s.units.FindAll(u => u.team == 0 && u.kind == "Footman").ConvertAll(u => u.id);
        int level = 0, blow = 0, gaps = 0, gapSum = 0, gapMax = 0;
        var health = new Dictionary<int, int>();
        if (saveCheck != null) s = saveCheck(s);
        for (int i = 0; i < 900 * Second && s.outcome.Length == 0; i++)
        {
            if (reload > 0 && s.tick % reload == 0) { s = MatchSaveStore.Parse(MatchSaveStore.Text(s)); True(MatchSaveStore.IsValid(s), "a saved mission loads at " + s.tick); }
            p.Act(s); FirstMatchSimulation.Step(s);
            if (saveCheck != null) s = saveCheck(s);
            look?.Invoke(s);
            bool struck = false;
            foreach (var u in s.units) { if (health.TryGetValue(u.id, out var was) && u.hp < was) struck = true; health[u.id] = u.hp; }
            if (struck)
            {
                if (blow > 0 && s.tick - blow > 3 * Second) { gaps++; gapSum += s.tick - blow; gapMax = Math.Max(gapMax, s.tick - blow); }
                blow = s.tick;
            }
            if (level == 0 && FirstMatchHeroes.LevelOf(s, 0, FirstMatchRaces.AldrenTheWarden) >= 2) level = s.tick;
        }
        var hero = s.units.Find(u => u.team == 0 && u.kind == FirstMatchRaces.AldrenTheWarden);
        int men = s.units.FindAll(u => u.hp > 0 && four.Contains(u.id)).Count;
        return new Mission01Run
        {
            Outcome = s.outcome, Ticks = s.tick, FirstBlood = p.FirstBlood, HeroLowest = p.Lowest, MenLost = 4 - men,
            HeroEnd = hero == null || hero.hp <= 0 ? 0 : hero.hp * 100 / FirstMatchProgression.MaxHp(s, hero),
            Stars = CampaignStarsOf(s), LevelTick = level, MeanGap = gaps == 0 ? 0 : gapSum / gaps, MaxGap = gapMax
        };
    }

    // As FirstMatchCampaign.StarsFor, which needs the Unity record type.
    static int CampaignStarsOf(MatchState s)
    {
        if (s.outcome != "Victory") return 0;
        if (s.mission.goals[3] != (int)MissionGoalState.Done) return 1;
        return s.tick <= Mission01.Def.targetTicks ? 3 : 2;
    }

    static void Mission01Stand(MatchState s, string area)
    {
        var a = Mission01.Def.Area(area);
        var hero = MissionHero(s);
        int best = int.MaxValue, bx = -1, by = -1;
        for (int y = a.y; y < a.y + a.height; y++)
        for (int x = a.x; x < a.x + a.width; x++)
        {
            int d = Math.Abs(x - a.CentreX) + Math.Abs(y - a.CentreY);
            if (d < best && FirstMatchTerrain.IsPassable(s, x, y) && !s.units.Exists(u => u != hero && u.x == x && u.y == y)) { best = d; bx = x; by = y; }
        }
        True(bx >= 0, "a free cell in " + area);
        hero.x = hero.targetX = bx; hero.y = hero.targetY = by; hero.order = "Idle"; hero.fightTarget = 0; hero.fightHome = 0; hero.hp = FirstMatchProgression.MaxHp(s, hero);
        FirstMatchSimulation.Step(s);
    }

    // One step of a mission played out of order: stand in an area, or a tagged group dies.
    static void Mission01Do(MatchState s, string step)
    {
        if (step.StartsWith("kill:", StringComparison.Ordinal)) { MissionKill(s, step.Substring(5)); FirstMatchSimulation.Step(s); }
        else Mission01Stand(s, step);
    }

    static string Mission01End(MatchState s) =>
        $"{s.outcome} goals={string.Join("", s.mission.goals)} fired={string.Join("", Array.ConvertAll(s.mission.fired, f => f >= 0 ? "1" : "0"))} props={string.Join("", s.mission.props)} units={s.units.Count}";

    static void VerifyMission01(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission01.Def), "mission 1 data");
        foreach (var d in Mission01.Def.triggers)
            foreach (var a in d.actions)
            {
                if (a.act == MissionDo.Say) True(a.text.Length <= 60, "line fits: " + a.text);
                if (a.act == MissionDo.Talk) foreach (var l in a.lines) True(l.text.Length <= 60, "line fits: " + l.text);
            }

        // the scripted win
        var sizes = new List<int>();
        foreach (var difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var start = FirstMatchSimulation.NewMission(Mission01.Def.id, null, null, null, difficulty);
            True(MatchSaveStore.IsValid(start), "a valid match");
            sizes.Add(start.units.FindAll(u => u.team == 1).Count);
            bool charge = false;
            var run = PlayMission01(difficulty, 1, false, Mission01Player.Road, x => charge |= FirstMatchKits.Learned(x, 0, FirstMatchKits.ShoulderCharge));
            True(charge, "the hero reaches level 2 and learns the charge on " + difficulty);
            Equal("Victory", run.Outcome, "the road wins on " + difficulty);
        }
        True(sizes[0] < sizes[1] && sizes[1] < sizes[2], "more enemies on each difficulty");
        var whole = PlayMission01(MatchSetup.Hard, 1, false, Mission01Player.Road);
        var loaded = PlayMission01(MatchSetup.Hard, 1, false, Mission01Player.Road, reload: 60);
        True(whole.Outcome == loaded.Outcome && whole.Ticks == loaded.Ticks && whole.HeroEnd == loaded.HeroEnd && whole.MenLost == loaded.MenLost, "save and load during play give the same end");

        // past everything to the leader on a plain march: the march ends in a win or a loss, never in a match that cannot end
        var march = FirstMatchSimulation.NewMission(Mission01.Def.id);
        var party = march.units.FindAll(u => u.team == 0 && u.kind != "Peasant").ConvertAll(u => u.id).ToArray();
        Equal("", FirstMatchSimulation.IssueGroup(march, 0, party, "Move", 68, 27, out _), "march to the camp");
        var after = new Mission01Player(1) { Route = new[] { new Cell(68, 27), new Cell(70, 39), new Cell(36, 17), new Cell(35, 24), new Cell(36, 26) } };
        for (int i = 0; i < 600 * Second && march.outcome.Length == 0; i++) { if (march.tick > 60 * Second) after.Act(march); FirstMatchSimulation.Step(march); }
        True(march.outcome.Length > 0, "a march past everything ends in a win or a loss");

        var finds = PlayMission01(MatchSetup.Normal, 1, false, Mission01Player.Finds);
        True(finds.Outcome == "Victory" && finds.Stars == 3, "all three finds, " + finds.Outcome + " stars=" + finds.Stars);

        // every order: no dead end, and a save in the middle of each step ends the same
        var orders = new[]
        {
            new[] { "bell", "kill:pen", "pen", "kill:camp", "kill:chief" },
            new[] { "camp", "kill:camp", "chief", "kill:chief", "bell", "kill:pen", "pen" },
            new[] { "chief", "kill:chief", "kill:camp", "kill:pen", "pen", "bell" },
            new[] { "kill:pen", "pen", "bell", "shrine", "kill:shrine", "kill:chief", "kill:camp" },
            new[] { "shrine", "kill:shrine", "village", "bell", "kill:pen", "pen", "north", "kill:cart", "south", "kill:mill", "lookout", "ford", "kill:loot", "well", "camp", "kill:camp", "chief", "kill:chief" },
            new[] { "kill:shrine", "shrine", "kill:cart", "north", "kill:mill", "south", "kill:pen", "pen", "kill:freed", "kill:camp", "kill:chief", "bell" },
            new[] { "bell", "kill:hob", "kill:jory", "shrine", "north", "pen", "kill:pen", "pen", "camp", "kill:camp", "kill:chief" },
        };
        foreach (var order in orders)
        {
            var plain = FirstMatchSimulation.NewMission(Mission01.Def.id);
            var saved = FirstMatchSimulation.NewMission(Mission01.Def.id);
            foreach (var step in order)
            {
                Mission01Do(plain, step);
                saved = MatchSaveStore.Parse(MatchSaveStore.Text(saved));
                True(MatchSaveStore.IsValid(saved), "a saved mission loads before " + step);
                Mission01Do(saved, step);
            }
            Equal("Victory", plain.outcome, "won: " + string.Join(" ", order));
            Equal(Mission01End(plain), Mission01End(saved), "the same end after saves: " + string.Join(" ", order));
        }

        // lines that are stale stay unsaid, the village's second group comes, the well heals once, the ford is level 2
        var late = FirstMatchSimulation.NewMission(Mission01.Def.id);
        Mission01Do(late, "kill:pen"); Mission01Do(late, "pen"); Mission01Do(late, "bell");
        True(late.mission.fired[14] >= 0 && late.mission.fired[12] < 0, "no call from the pen once it is empty");
        Mission01Do(late, "ford");
        Equal(2, FirstMatchHeroes.LevelOf(late, 0, FirstMatchRaces.AldrenTheWarden), "level 2 at the ford");
        var roused = FirstMatchSimulation.NewMission(Mission01.Def.id);
        MissionTaggedUnits(roused, "village")[0].hp--; FirstMatchSimulation.Step(roused);
        True(MissionTaggedUnits(roused, "houses")[0].order == "Advance", "the second group comes when the first is attacked");
        var thirsty = FirstMatchSimulation.NewMission(Mission01.Def.id);
        foreach (var u in thirsty.units) if (u.team == 0) u.hp = 10;
        Mission01Stand(thirsty, "well");
        Equal(FirstMatchProgression.MaxHp(thirsty, MissionHero(thirsty)), MissionHero(thirsty).hp, "the well heals");

        // the men are gone, the hero is not: still winnable; the hero is gone: lost
        var alone = FirstMatchSimulation.NewMission(Mission01.Def.id);
        alone.units.RemoveAll(u => u.team == 0 && !FirstMatchRaces.IsHero(u.kind));
        foreach (var step in new[] { "kill:pen", "pen", "kill:camp", "kill:chief" }) Mission01Do(alone, step);
        Equal("", alone.outcome, "winning the fights does not visit the bell tower");
        Equal((int)MissionGoalState.Active, alone.mission.goals[0], "the unvisited bell stays active");
        Mission01Do(alone, "bell");
        Equal("Victory", alone.outcome, "the hero alone can finish");
        var fallen = FirstMatchSimulation.NewMission(Mission01.Def.id);
        MissionHero(fallen).hp = 0; FirstMatchSimulation.Step(fallen);
        Equal("Defeat", fallen.outcome, "Aldren falls");

        // a unit joining on a taken cell stands beside it
        var full = FirstMatchSimulation.NewMission(Mission01.Def.id);
        var hero = MissionHero(full); hero.x = hero.targetX = 76; hero.y = hero.targetY = 42;
        foreach (var step in new[] { "kill:pen" }) Mission01Do(full, step);
        Mission01Stand(full, "bell");
        var lady = MissionHero(full); Mission01Stand(full, "pen"); lady.x = lady.targetX = 76; lady.y = lady.targetY = 42;
        Mission01Do(full, "kill:camp"); Mission01Do(full, "kill:chief");
        True(full.units.Exists(u => u.kind == FirstMatchRaces.NeraThePathfinder && (u.x != 76 || u.y != 42)), "Nera joins beside a taken cell");
        keys.Append(" mission01=1");
    }
}
