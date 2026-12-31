using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

// AI-390: a scripted Human player for measuring the computer on Ashford Classic, offline. It reads only its own units, the enemies its seat sees and
// the map's public base cells, and it orders through FirstMatchCommands.Apply (the normal command path). Integer only, no random numbers: one
// (difficulty, skill, offset) always plays the same match. Engine-free on purpose, so it also runs outside Unity.
public static class FirstMatchEasyBot
{
    public enum Skill { New, Average, Good, Passive } // AI-404 Passive: the average script's economy and defence, but it never attacks

    // The five start offsets (ticks): added to the first decision and to every timed milestone.
    // det-ok: fixed table, only read
    public static readonly int[] Offsets = { 0, 47, 93, 141, 187 };

    public const int LimitTicks = 24000; // 20 minutes
    public const int SurviveTicks = 9600; // 8 minutes

    public sealed class Result
    {
        public string Outcome = "Hold";
        public int EndTick, Waves, Launched, HallHp, HallMin, ArmyPeak, FirstWave = -1, Trickle, TopUps, Gold5;
        public List<int> Sizes = new List<int>();
        public List<int> Fighters = new List<int>(), Own = new List<int>(); // AI-404: living computer / own fighters at each full minute
        public List<string> Reinforcements = new List<string>();
        public bool Survived => Outcome != "Defeat" || EndTick >= SurviveTicks;
    }

    sealed class Profile
    {
        public int MaxArmy, React, Start, Workers, BarracksAt, SecondBarracksAt, RangeAt, FarmSlack, Queue, TrainEvery, AttackArmy, AttackAt, IdleDelay, DefendCells;
    }

    static Profile Of(Skill skill, int off)
    {
        if (skill == Skill.Passive) { var q = Of(Skill.Average, off); q.AttackArmy = 0; return q; }
        switch (skill)
        {
            // Slow and wasteful: a decision every 6 s, everything on gold (one worker moves only after a building was unaffordable for 30 s), one
            // Barracks at 2:00, a Footman every 20 s at best, the army stays home.
            case Skill.New: return new Profile { React = 120, Start = 100 + off, Workers = 3, BarracksAt = 2400 + off, SecondBarracksAt = -1, RangeAt = -1, FarmSlack = 0, Queue = 1, TrainEvery = 400, AttackArmy = 0, AttackAt = 0, IdleDelay = 320, DefendCells = 9 };
            // Sensible: 3 s decisions, 6 workers split 4:2:1, a Barracks and later a Range, one soldier every 10 s, attacks only when clearly ahead.
            case Skill.Average: return new Profile { React = 60, Start = 60 + off, Workers = 6, BarracksAt = 600 + off, SecondBarracksAt = -1, RangeAt = 3600 + off, FarmSlack = 1, Queue = 1, TrainEvery = 200, AttackArmy = 16, AttackAt = 6000 + off, IdleDelay = 120, DefendCells = 12 };
            // Efficient: 1 s decisions, 9 workers, early production and pressure.
            default: return new Profile { React = 20, Start = off, Workers = 9, BarracksAt = off, SecondBarracksAt = 1200 + off, RangeAt = 2000 + off, FarmSlack = 3, Queue = 2, TrainEvery = 0, AttackArmy = 14, AttackAt = 3000 + off, IdleDelay = 0, DefendCells = 12 };
        }
    }

    // AI-136: `opponent` (the computer's race, "" = Orc) and `style` choose what the Human script plays against.
    // `heroes` gives each side the starting hero a match from the menu has (AI-459).
    public static MatchState Start(string difficulty, string style = "", string opponent = "", bool heroes = false)
    {
        var settings = FirstMatchSettings.SkirmishDefaults(); if (heroes) settings.heroes = new[] { 0, 0 };
        return FirstMatchSimulation.NewMatch(new MatchSetup { difficulty = difficulty, computerStyle = style, opponentRace = opponent }, settings);
    }

    // attackAt >= 0 (AI-404): a late attack. The script stays home until that tick, then attacks with the average script's 16+ fighters whatever it sees.
    public static Result Play(string difficulty, Skill skill, int offset, int limit = LimitTicks, int attackAt = -1, string style = "", string opponent = "", bool heroes = false)
    {
        var s = Start(difficulty, style, opponent, heroes); var bot = new Bot(s, skill, offset, attackAt); var r = new Result(); const int c = FirstMatchRaces.ComputerTeam;
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)); r.HallMin = home.hp;
        var raiding = new HashSet<int>(); var ever = new HashSet<int>(); int live = 0;
        while (s.tick < limit && s.outcome.Length == 0)
        {
            bot.Act();
            FirstMatchSimulation.Step(s);
            r.HallMin = Math.Min(r.HallMin, Math.Max(0, home.hp));
            int raiders = 0, fresh = 0;
            foreach (var u in s.units)
            {
                if (u.team != c || u.hp <= 0 || u.order != "Raid") continue;
                raiders++; if (raiding.Add(u.id)) { fresh++; ever.Add(u.id); }
            }
            if (fresh > 0)
            {
                if (live == 0) { r.Waves++; r.Sizes.Add(fresh); if (r.FirstWave < 0) r.FirstWave = s.tick; }
                else
                {
                    r.TopUps++; if (fresh <= 2) r.Trickle += fresh;
                    r.Reinforcements.Add(s.tick + ":" + fresh + "/live" + live);
                }
            }
            live = raiders;
            raiding.RemoveWhere(id => { var u = FirstMatchSimulation.Find(s, id); return u == null || u.order != "Raid"; });
            if (s.tick == 6000) r.Gold5 = s.bank[0];
            if (s.tick % 1200 == 0) { r.Fighters.Add(Living(s, c)); r.Own.Add(Living(s, 0)); }
        }
        r.EndTick = s.tick; r.Launched = ever.Count; r.ArmyPeak = bot.ArmyPeak; r.HallHp = Math.Max(0, home.hp);
        if (s.outcome.Length > 0) r.Outcome = s.outcome;
        return r;
    }

    // Some fixtures only consume the terminal outcome and tick. Execute the same bot and rules without
    // building a wave and army report for those matches.
    public static (string Outcome, int EndTick) Finish(string difficulty, Skill skill, int offset,
        int limit = LimitTicks, int attackAt = -1) =>
        Finish(difficulty, skill, offset, out _, limit, attackAt);

    public static (string Outcome, int EndTick) Finish(string difficulty, Skill skill, int offset,
        out bool attacked, int limit = LimitTicks, int attackAt = -1)
    {
        var s = Start(difficulty);
        var bot = new Bot(s, skill, offset, attackAt);
        attacked = false;
        while (s.tick < limit && s.outcome.Length == 0)
        {
            bot.Act();
            attacked |= bot.Attacking;
            FirstMatchSimulation.Step(s);
        }
        return (s.outcome.Length == 0 ? "Hold" : s.outcome, s.tick);
    }

    static int Living(MatchState s, int team)
    {
        int n = 0;
        foreach (var u in s.units) if (u.team == team && u.hp > 0 && (FirstMatchSimulation.IsCombat(u) || FirstMatchRaces.RoleOf(u.kind) == Role.Support)) n++;
        return n;
    }

    sealed class Bot
    {
        readonly MatchState s; readonly Profile p; readonly Skill skill;
        readonly Dictionary<int, int> idleSince = new Dictionary<int, int>();
        int nextTrain, shortSince = -1, turn; bool attacking; readonly bool late;
        public int ArmyPeak;
        public bool Attacking => attacking;

        public Bot(MatchState state, Skill level, int offset, int attackAt)
        {
            s = state; skill = level; p = Of(level, offset); nextTrain = p.Start + p.TrainEvery;
            late = attackAt >= 0; if (late) { p.AttackAt = attackAt; p.AttackArmy = 16; p.MaxArmy = 20; } // a modest army, about what a slow player owns
        }

        static int D2(int ax, int ay, int bx, int by) => (ax - bx) * (ax - bx) + (ay - by) * (ay - by);
        string Order(MatchCommandKind kind, int[] ids, int x = 0, int y = 0, int target = 0, string extra = "") =>
            FirstMatchCommands.Apply(s, new MatchCommand(0, s.tick, kind, ids, x, y, target, extra));
        static int Stock(MatchState s, int r) => s.bank[r];

        public void Act()
        {
            if (s.tick < p.Start || (s.tick - p.Start) % p.React != 0 || s.outcome.Length > 0) return;
            var workers = new List<MatchUnit>(); var army = new List<MatchUnit>(); MatchUnit hall = null;
            foreach (var u in s.units)
            {
                if (u.team != 0 || u.hp <= 0) continue;
                if (FirstMatchSimulation.IsHeadquarters(u)) hall = u;
                else if (FirstMatchSimulation.IsWorker(u)) workers.Add(u);
                else if (FirstMatchSimulation.IsCombat(u)) army.Add(u);
            }
            if (hall == null) return;
            ArmyPeak = Math.Max(ArmyPeak, army.Count);
            Build(workers, hall);
            Gather(workers);
            Train(hall, workers.Count, army.Count);
            Command(army, hall);
        }

        // AI-304: a new or finished worker stays idle until ordered. The new player sends everyone to gold and notices an idle one late.
        void Gather(List<MatchUnit> workers)
        {
            var count = new int[3];
            foreach (var w in workers) if (w.order == "Gather" && w.resource >= 0 && w.resource < 3) count[w.resource]++;
            foreach (var w in workers)
            {
                if (w.order != "Idle" && w.order != "Stop") { idleSince.Remove(w.id); continue; }
                if (!idleSince.TryGetValue(w.id, out int since)) idleSince[w.id] = since = s.tick;
                if (s.tick - since < p.IdleDelay && s.tick > p.Start + p.React) continue;
                int r = 0;
                if (skill != Skill.New)
                {
                    // Wanted shares of gold, wood, stone: the resource furthest below its share; a bank that is piling up is left alone.
                    var share = skill == Skill.Good ? new[] { 6, 2, 1 } : new[] { 4, 2, 1 };
                    int best = int.MaxValue;
                    for (int i = 0; i < 3; i++)
                    {
                        int score = (count[i] + 1) * 1000 / share[i] + (Stock(s, i) > 400 ? 100000 : 0);
                        if (score < best) { best = score; r = i; }
                    }
                }
                count[r]++;
                Order(MatchCommandKind.Issue, new[] { w.id }, r, 0, 0, "Gather");
                idleSince.Remove(w.id);
            }
        }

        // The new player only notices a missing resource after a while, then moves one gold worker to it.
        void Short(List<MatchUnit> workers, int resource)
        {
            if (skill != Skill.New) return;
            if (shortSince < 0) shortSince = s.tick;
            if (s.tick - shortSince < 600 || workers.Exists(w => w.order == "Gather" && w.resource == resource)) return;
            var w0 = workers.Find(w => w.order == "Gather" && w.resource == 0);
            if (w0 != null) Order(MatchCommandKind.Issue, new[] { w0.id }, resource, 0, 0, "Gather");
        }

        int Buildings(Role role) => s.buildings.FindAll(b => b.team == 0 && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role).Count;

        void Build(List<MatchUnit> workers, MatchUnit hall)
        {
            if (workers.Count == 0) return;
            var site = s.buildings.Find(b => b.team == 0 && b.hp > 0 && b.order == "Building");
            if (site != null)
            {
                if (!workers.Exists(w => w.order == "Build")) Order(MatchCommandKind.IssueGroup, new[] { workers[workers.Count - 1].id }, site.x, site.y, 0, "Build");
                return;
            }
            int slack = FirstMatchSimulation.PopulationLimit(s, 0) - s.used[0] - s.reserved[0];
            Role role; int ox, oy;
            if (slack <= p.FarmSlack && s.tick >= p.Start) { role = Role.Farm; ox = 4; oy = 4; }
            else if (s.tick >= p.BarracksAt && Buildings(Role.Barracks) == 0) { role = Role.Barracks; ox = 6; oy = 2; }
            else if (p.RangeAt >= 0 && s.tick >= p.RangeAt && Buildings(Role.Range) == 0) { role = Role.Range; ox = 6; oy = -3; }
            else if (p.SecondBarracksAt >= 0 && s.tick >= p.SecondBarracksAt && Buildings(Role.Barracks) < 2) { role = Role.Barracks; ox = 6; oy = 2; }
            else return;
            string kind = FirstMatchRaces.Kind(MatchSetup.Human, role);
            if (s.bank[1] < FirstMatchTroops.BuildWood(kind) || s.bank[2] < FirstMatchTroops.BuildStone(kind)) { Short(workers, s.bank[1] < FirstMatchTroops.BuildWood(kind) ? 1 : 2); return; }
            shortSince = -1;
            var builder = workers.FindLast(w => w.order != "Build");
            if (builder == null) return;
            var terrain = FirstMatchTerrain.Of(s); int tries = 0;
            foreach (var cell in terrain.BuildSites(0, ox, oy))
            {
                if (FirstMatchSimulation.PlacementError(s, 0, kind, cell.x, cell.y) != "") continue;
                if (Order(MatchCommandKind.Build, new[] { builder.id }, cell.x, cell.y, 0, kind) == "" || ++tries >= 4) return;
            }
        }

        void Train(MatchUnit hall, int workers, int army)
        {
            if (workers < p.Workers && hall.queued <= 0 && skill != Skill.New) Order(MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Worker));
            if (p.MaxArmy > 0 && army >= p.MaxArmy) return;
            if (p.TrainEvery > 0 && s.tick < nextTrain) return;
            int count = s.buildings.Count;
            for (int i = 0; i < count; i++)
            {
                var b = s.buildings[(i + turn) % count];
                if (b.team != 0 || b.hp <= 0 || b.order != "Ready" || b.queued >= p.Queue) continue;
                var role = FirstMatchRaces.RoleOf(b.kind);
                if (role != Role.Barracks && role != Role.Range) continue;
                string kind = FirstMatchRaces.Kind(MatchSetup.Human, role == Role.Range ? Role.Ranged : Role.Blade);
                if (Order(MatchCommandKind.Train, new[] { b.id }, 0, 0, 0, kind) == "" && p.TrainEvery > 0) { nextTrain = s.tick + p.TrainEvery; turn = (i + turn + 1) % count; return; }
            }
        }

        void Command(List<MatchUnit> army, MatchUnit hall)
        {
            if (army.Count == 0) { attacking = false; return; }
            // The nearest seen enemy soldier close to the Hall or to any own building is an intruder.
            MatchUnit intruder = null; int best = int.MaxValue, seen = 0; int reach = p.DefendCells * p.DefendCells;
            foreach (var e in s.units)
            {
                if (e.team == 0 || e.hp <= 0 || FirstMatchSimulation.IsWorker(e) || FirstMatchSimulation.IsHeadquarters(e) || !FirstMatchSimulation.TeamSees(s, 0, e)) continue;
                seen++;
                int d = D2(e.x, e.y, hall.x, hall.y);
                bool near = d <= reach;
                foreach (var b in s.buildings) if (b.team == 0 && b.hp > 0 && D2(e.x, e.y, b.x, b.y) <= reach) near = true;
                if (near && (d < best)) { best = d; intruder = e; }
            }
            if (intruder != null)
            {
                Group(army, intruder.x, intruder.y, u => u.fightTarget == 0 && (u.order == "Idle" || u.order == "Move" || (u.order == "Advance" && D2(u.targetX, u.targetY, intruder.x, intruder.y) > 9)));
                return;
            }
            if (p.AttackArmy > 0)
            {
                if (!attacking && s.tick >= p.AttackAt && army.Count >= p.AttackArmy && (late || army.Count >= seen * 2)) attacking = true;
                else if (attacking && army.Count * 3 < p.AttackArmy) attacking = false;
            }
            var terrain = FirstMatchTerrain.Of(s); terrain.Base(FirstMatchRaces.ComputerTeam, out int ex, out int ey);
            if (attacking)
            {
                var enemyHall = s.units.Find(u => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
                if (enemyHall != null && FirstMatchSimulation.TeamSees(s, 0, enemyHall))
                    foreach (var u in army)
                        if (u.fightTarget == 0 && (u.order == "Idle" || u.order == "Advance") && D2(u.x, u.y, ex, ey) <= 100)
                            Order(MatchCommandKind.Issue, new[] { u.id }, 0, 0, enemyHall.id, "Attack");
                Group(army, ex, ey, u => u.fightTarget == 0 && u.order == "Idle" && D2(u.x, u.y, ex, ey) > 100);
                return;
            }
            Group(army, hall.x + 4, hall.y, u => u.fightTarget == 0 && u.order == "Idle" && D2(u.x, u.y, hall.x, hall.y) > 144);
        }

        void Group(List<MatchUnit> army, int x, int y, Predicate<MatchUnit> pick)
        {
            var ids = new List<int>(); foreach (var u in army) if (pick(u)) ids.Add(u.id);
            if (ids.Count > 0) Order(MatchCommandKind.IssueGroup, ids.ToArray(), x, y, 0, "Advance");
        }
    }
}
