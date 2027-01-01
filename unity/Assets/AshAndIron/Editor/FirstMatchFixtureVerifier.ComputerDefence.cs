using System.Linq;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-445: the Normal and Hard computer's towers, walls, home defence and repair, and a guard so that later cards cannot make Normal or Hard
// easier unseen. Appends computer_towers, computer_walls_open, computer_defends and computer_difficulty_guard.
public static partial class FirstMatchFixtureVerifier
{
    static int DefenceCount(MatchState s, Role role) => s.buildings.FindAll(b => b.team == FirstMatchRaces.ComputerTeam && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role).Count;

    static MatchUnit DefenceStand(MatchState s, string kind, int x, int y, int hp)
    { var b = new MatchUnit { id = s.nextId++, team = FirstMatchRaces.ComputerTeam, kind = kind, x = x, y = y, hp = hp, order = "Ready" }; s.buildings.Add(b); return b; }

    // A computer against a player who only mines; the player's Hall is kept whole.
    static void DefenceRun(MatchState s, int until)
    {
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        while (s.tick < until && s.outcome.Length == 0) { FirstMatchSimulation.Step(s); home.hp = FirstMatchProgression.MaxHp(s, home); }
    }

    static void VerifyComputerTowers(StringBuilder keys, Dictionary<string, HeldTuning> prepared)
    {
        var easy = new HeldTuning(MatchSetup.Easy); easy.Advance(6000);
        Equal(0, DefenceCount(easy.State, Role.Tower) + DefenceCount(easy.State, Role.Wall), "AI-445: Easy builds no tower and no wall");
        prepared.Add(MatchSetup.Easy, easy);
        var got = new List<string>(); int normal = 0;
        foreach (var difficulty in new[] { MatchSetup.Normal, MatchSetup.Hard })
        {
            var prefix = new HeldTuning(difficulty); var s = prefix.State; int cap = FirstMatchComputer.TowerCap(s), walls = FirstMatchComputer.WallCap(s);
            prefix.Advance(FirstMatchComputer.Of(s).FirstWaveTick);
            Equal(0, DefenceCount(s, Role.Tower) + DefenceCount(s, Role.Wall), "AI-445: no defence is paid for before the first wave has left (" + difficulty + ")");
            prefix.Advance(9000);
            int towers = DefenceCount(s, Role.Tower), built = DefenceCount(s, Role.Wall);
            True(towers >= 2 && towers <= cap, "AI-445: " + difficulty + " holds 2.." + cap + " towers (" + towers + ")");
            True(built >= 1 && built <= walls, "AI-445: " + difficulty + " holds 1.." + walls + " wall pieces (" + built + ")");
            // The replacement check mutates its own branch; tuning will finish the undamaged match.
            prepared.Add(difficulty, prefix);
            s = Clone(s);
            var lost = s.buildings.Find(b => b.team == 1 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Tower); lost.hp = 0;
            DefenceRun(s, 11000);
            True(DefenceCount(s, Role.Tower) >= towers, "AI-445: a lost tower is built again (" + difficulty + ")");
            got.Add(difficulty + "=" + towers + "/" + built); if (difficulty == MatchSetup.Normal) normal = cap; else True(cap > normal, "AI-445: Hard may hold more towers than Normal");
        }
        Debug.Log("AI445_TOWERS " + string.Join(" ", got));
        keys.Append(" computer_towers=1");
    }

    static void VerifyComputerWallsOpen(StringBuilder keys)
    {
        var rows = new List<string>(); int wallsSeen = 0;
        foreach (var map in FirstMatchMaps.Selectable)
        {
            if (map == FirstMatchSettings.FirstLand) continue;
            foreach (var race in new[] { "human", "orc", "dwarf", "elf", "undead" })
            {
                var settings = FirstMatchSettings.SkirmishDefaults(); settings.map = map;
                var s = FirstMatchSimulation.NewMatch(new MatchSetup { opponentRace = race, difficulty = MatchSetup.Hard }, settings);
                HashSet<int> previousClosed = null;
                bool[] reached = null;
                for (int until = 1000; until <= 7000; until += 1000)
                {
                    DefenceRun(s, until);
                    DefenceOpen(s, map + " " + race + " tick " + until, ref previousClosed, ref reached);
                }
                int walls = DefenceCount(s, Role.Wall); wallsSeen += walls;
                rows.Add(map + ":" + race + "=" + DefenceCount(s, Role.Tower) + "/" + walls);
            }
        }
        True(wallsSeen > 0, "AI-445: walls were built");
        // The check itself refuses the last open cell beside a computer building, and a cell that seals a pocket.
        var c = Skirmish(); var terrain = FirstMatchTerrain.Of(c); int bx = 70, by = 28;
        DefenceStand(c, "War Barracks", bx, by, 550);
        var open = new List<Cell>();
        for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if ((dx != 0 || dy != 0) && terrain.IsPassable(bx + dx, by + dy)) open.Add(new Cell(bx + dx, by + dy));
        True(open.Count >= 2 && FirstMatchComputer.KeepsOpen(c, terrain, open[0].x, open[0].y), "AI-445: one neighbour of a building may be taken");
        int refused = 0;
        foreach (var cell in open)
        {
            if (!FirstMatchComputer.KeepsOpen(c, terrain, cell.x, cell.y)) { refused++; continue; }
            DefenceStand(c, "Wall", cell.x, cell.y, 360);
        }
        True(refused > 0, "AI-445: the cell that would shut a building in is refused");
        Debug.Log("AI445_WALLS " + string.Join(" ", rows) + " refused=" + refused);
        keys.Append(" computer_walls_open=1");
    }

    // Walking with every structure closed: from each computer building to the player's Hall and to the computer's three home deposits, and
    // from the player's Hall to each computer building.
    static void DefenceOpen(MatchState s, string label, ref HashSet<int> previousClosed, ref bool[] previouslyReached)
    {
        var terrain = FirstMatchTerrain.Of(s); int w = terrain.Width, h = terrain.Height;
        var closed = new HashSet<int>();
        foreach (var b in s.buildings) if (b.hp > 0) closed.Add(b.y * w + b.x);
        foreach (var u in s.units) if (u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u)) closed.Add(u.y * w + u.x);
        bool Open(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && terrain.IsPassable(x, y) && !closed.Contains(y * w + x);
        bool[] From(int sx, int sy)
        {
            var seen = new bool[w * h];
            var queue = new Queue<Cell>();
            void Visit(int x, int y)
            {
                int cell = y * w + x;
                if (seen[cell]) return;
                seen[cell] = true;
                queue.Enqueue(new Cell(x, y));
            }

            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
                if (Open(sx + dx, sy + dy)) Visit(sx + dx, sy + dy);
            while (queue.Count > 0)
            {
                var at = queue.Dequeue();
                for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = at.x + dx, y = at.y + dy;
                    if (!Open(x, y) || seen[y * w + x] || (dx != 0 && dy != 0 && (!Open(at.x + dx, at.y) || !Open(at.x, at.y + dy)))) continue;
                    Visit(x, y);
                }
            }
            return seen;
        }
        terrain.Base(FirstMatchRaces.PlayerTeam, out int px, out int py);
        // Terrain and Hall origin are fixed for this match. The graph only changes when blocker cells change.
        if (previousClosed == null || !previousClosed.SetEquals(closed))
        {
            previouslyReached = From(px, py);
            previousClosed = closed;
        }
        var reached = previouslyReached;
        bool Beside(int cx, int cy)
        {
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cell = (cy + dy) * w + cx + dx;
                if (cell >= 0 && cell < reached.Length && reached[cell]) return true;
            }
            return false;
        }
        foreach (var list in new[] { s.units, s.buildings })
        foreach (var b in list)
            if (b.team == 1 && b.hp > 0 && (list == s.buildings || FirstMatchSimulation.IsHeadquarters(b))) True(Beside(b.x, b.y), "AI-445: " + label + ": " + b.kind + " at " + b.x + "," + b.y + " keeps a way to the player's Hall");
        for (int r = 0; r < 3; r++) { FirstMatchSimulation.DepositFor(s, 1, r, out int gx, out int gy); True(Beside(gx, gy), "AI-445: " + label + ": home deposit " + r + " is reachable"); }
    }

    static void VerifyComputerDefends(StringBuilder keys)
    {
        foreach (var outmatched in new[] { false, true })
        {
            var s = Skirmish(); var hall = FirstMatchComputer.Hall(s); const int c = FirstMatchRaces.ComputerTeam;
            var guard = new List<MatchUnit>(); for (int i = 0; i < 4; i++) guard.Add(FirstMatchSimulation.Add(s, s.nextId++, c, "Grunt", hall.x - 2 + i, hall.y + 4, FirstMatchRaces.SpawnHp("Grunt")));
            var raider = FirstMatchSimulation.Add(s, s.nextId++, c, "Grunt", hall.x - 20, hall.y, FirstMatchRaces.SpawnHp("Grunt")); raider.order = "Raid"; raider.targetX = 6; raider.targetY = 11;
            for (int i = 0; i < (outmatched ? 14 : 1); i++) FirstMatchSimulation.Add(s, s.nextId++, 0, "Footman", hall.x - 5 + i % 2, hall.y - 3 + i / 2, FirstMatchRaces.SpawnHp("Footman"));
            FirstMatchComputer.Think(s);
            True(guard.TrueForAll(u => u.order == "Advance"), "AI-445: the soldiers at home turn on the attacker together");
            Equal(outmatched ? "Advance" : "Raid", raider.order, outmatched ? "AI-445: an outmatched guard calls the near raider home" : "AI-445: a guard that holds leaves the raider out");
        }
        var m = Skirmish(); var tower = DefenceStand(m, "Watch Tower", 76, 28, 200);
        foreach (var w in m.units) if (w.team == 1 && FirstMatchSimulation.IsWorker(w)) { w.order = "Gather"; w.resource = 0; }
        FirstMatchComputer.Think(m);
        var mender = m.units.Find(u => u.team == 1 && u.order == FirstMatchSimulation.RepairOrder);
        True(mender != null && mender.work == tower.id, "AI-445: a worker repairs the damaged tower");
        for (int i = 0; i < 400; i++) FirstMatchSimulation.Step(m);
        Equal(FirstMatchSimulation.RepairMaxHp(m, tower), tower.hp, "AI-445: the tower is whole again");
        Debug.Log("AI445_DEFENDS home=4 recall=outmatched_only repaired=" + tower.hp);
        keys.Append(" computer_defends=1");
    }

    // A few of the bot matches behind docs/team/ai-445-computer-defence.md. The limits sit between the old computer and the current one, so
    // a change that makes Normal or Hard easier fails here.
    static void VerifyComputerDifficultyGuard(StringBuilder keys)
    {
        var rows = new List<string>();
        var stayedHome = new Dictionary<int, (string Outcome, int EndTick)>();
        (string Outcome, int EndTick) Play(string difficulty, FirstMatchEasyBot.Skill skill, int offset = 0)
        {
            // Passive uses the Average profile with attacking disabled. If Average never entered
            // that branch, the Passive orders and result are identical for this offset.
            (string Outcome, int EndTick) r;
            if (difficulty == MatchSetup.Normal && skill == FirstMatchEasyBot.Skill.Average)
            {
                r = FirstMatchEasyBot.Finish(difficulty, skill, offset, out bool attacked);
                if (!attacked) stayedHome.Add(offset, r);
            }
            else if (difficulty != MatchSetup.Normal || skill != FirstMatchEasyBot.Skill.Passive || !stayedHome.TryGetValue(offset, out r))
                r = FirstMatchEasyBot.Finish(difficulty, skill, offset);
            if (offset == 0) rows.Add(difficulty + "/" + skill + "=" + r.Outcome + "@" + r.EndTick);
            return r;
        }
        // AI-497: the limits hold for the average of the five start times; a single one moves by a minute with any small change.
        void Beats(string difficulty, FirstMatchEasyBot.Skill skill, int by, (string Outcome, int EndTick) first)
        {
            var five = FiveStarts(first, offset => Play(difficulty, skill, offset)); string all = string.Join(" ", five.Select(x => x.Outcome + "@" + x.EndTick));
            True(five.All(x => x.Outcome == "Defeat") && five.Average(x => x.EndTick) <= by, "AI-445 guard: " + difficulty + " defeats the " + skill + " player from every start time, by tick " + by + " on average (" + all + ")");
        }
        var n = Play(MatchSetup.Normal, FirstMatchEasyBot.Skill.New);
        True(n.Outcome == "Defeat" && n.EndTick >= 3128 && n.EndTick <= 5000, "AI-445 guard: Normal beats a beginner, and no earlier than before (" + n.EndTick + ")");
        foreach (var skill in new[] { FirstMatchEasyBot.Skill.Average, FirstMatchEasyBot.Skill.Passive })
        {
            var r = Play(MatchSetup.Normal, skill);
            Beats(MatchSetup.Normal, skill, 8400, r);
        }
        var hn = Play(MatchSetup.Hard, FirstMatchEasyBot.Skill.New);
        True(hn.Outcome == "Defeat" && hn.EndTick <= 2600, "AI-445 guard: Hard beats a beginner as fast as before (" + hn.EndTick + ")");
        var ha = Play(MatchSetup.Hard, FirstMatchEasyBot.Skill.Average);
        Beats(MatchSetup.Hard, FirstMatchEasyBot.Skill.Average, 7500, ha);
        foreach (var difficulty in new[] { MatchSetup.Normal, MatchSetup.Hard })
        {
            var r = Play(difficulty, FirstMatchEasyBot.Skill.Good);
            Equal("Victory", r.Outcome, "AI-445 guard: a good player still beats " + difficulty);
        }
        Debug.Log("AI445_GUARD " + string.Join(" ", rows));
        keys.Append(" computer_difficulty_guard=1");
    }
}
