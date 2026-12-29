using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using S = AshAndIron.Game.Rules.FirstMatchSimulation;
using R = AshAndIron.Game.Rules.FirstMatchRaces;

// One scripted opening. Counts are targets; the bot keeps them up as far as the bank allows.
class Plan
{
    public string Name;
    public int Workers, Barracks, Ranges, Towers, Elites, AttackAt, FloorAt;
    public bool TowersFirst, WorkersFirst, Raid; // Raid: an attack goes for the enemy workers before the Hall
    public bool SkipUnusedRange, TryOtherUnits;
    // wanted share of the army by role (weights); only roles whose building the plan has are ever trained
    public Dictionary<Role, int> Mix = new Dictionary<Role, int> { { Role.Blade, 2 }, { Role.Polearm, 1 }, { Role.Ranged, 2 } };
    public Plan With(Action<Plan> f) { var p = (Plan)MemberwiseClone(); f(p); return p; }
}

class Bot
{
    readonly Plan P; readonly int T; int hallX, hallY, dir; bool attacking;
    public int FirstAttackTick = -1;
    public Bot(Plan p, int team) { P = p; T = team; }

    static int Bank(MatchState s, int t, int r) => s.bank[t * 3 + r];

    public void Think(MatchState s)
    {
        var mine = s.units.Where(u => u.team == T && u.hp > 0).ToList();
        var hall = mine.FirstOrDefault(u => S.IsHeadquarters(u)); if (hall == null) return;
        hallX = hall.x; hallY = hall.y; dir = T == 0 ? 1 : -1;
        var workers = mine.Where(u => S.IsWorker(u)).ToList();
        var army = mine.Where(u => S.IsCombat(u)).ToList();
        var builds = s.buildings.Where(b => b.team == T && b.hp > 0).ToList();
        int Count(Role r) => builds.Count(b => R.RoleOf(b.kind) == r);
        string Kind(Role r) => R.Kind(R.RaceOf(s, T), r);

        // Buildings: one foundation at a time, in the plan's priority order.
        bool pending = builds.Any(b => b.order == "Building");
        Role? want = null;
        int limit = S.PopulationLimit(s, T), used = s.used[T] + s.reserved[T];
        bool economyReady = !P.WorkersFirst || workers.Count >= P.Workers - 3;
        if (used >= limit - 3 && limit < 100 && (used >= limit - 1 || Count(Role.Barracks) > 0 || P.WorkersFirst)) want = Role.Farm;
        else if (P.TowersFirst && Count(Role.Tower) < P.Towers) want = Role.Tower;
        else if (economyReady && Count(Role.Barracks) < Math.Min(1, P.Barracks)) want = Role.Barracks;
        else if (economyReady && Count(Role.Range) < P.Ranges &&
            (!P.SkipUnusedRange || P.Mix.Keys.Any(role => R.Of(Kind(role)).Producer == Role.Range))) want = Role.Range;
        else if (Count(Role.Tower) < P.Towers) want = Role.Tower;
        else if (economyReady && Count(Role.Barracks) < P.Barracks) want = Role.Barracks;
        else if (economyReady && Count(Role.Elite) < P.Elites) want = Role.Elite;
        var k = want == null ? null : Kind(want.Value);
        var idleSite = builds.FirstOrDefault(b => b.order == "Building" && !workers.Any(w => w.order == "Build" && w.work == b.id));
        if (idleSite != null && workers.Count > 0) S.IssueGroup(s, T, new[] { workers[0].id }, "Build", idleSite.x, idleSite.y, out _);
        if (!pending && want != null && Bank(s, T, 1) >= R.BuildWood(k) && Bank(s, T, 2) >= R.BuildStone(k)) Place(s, workers, k, want.Value);

        // Workers: send idle ones, and move one gatherer a think when a stock piles up.
        var need = new int[] { 6, want == Role.Farm || want != null ? 3 : 2, want != null ? 2 : 1 };
        for (int r = 1; r < 3; r++) if (Bank(s, T, r) > 350) need[r] = 0;
        var on = new int[3]; foreach (var w in workers) if (w.order == "Gather") on[w.resource]++;
        int Deficit() { int best = 0; double bv = double.MaxValue; for (int r = 0; r < 3; r++) { if (need[r] == 0) continue; double v = (on[r] + 0.5) / need[r]; if (v < bv) { bv = v; best = r; } } return best; }
        foreach (var w in workers.Where(w => w.order == "Idle" || w.order == "Stop" || w.order == "Move"))
        { int r = Deficit(); if (S.IssueGroup(s, T, new[] { w.id }, "Gather", r, 0, out _) == "") on[r]++; }
        if (s.tick % 200 == 0)
            for (int r = 1; r < 3; r++)
                if (need[r] == 0 && on[r] > 0) { var w = workers.First(x => x.order == "Gather" && x.resource == r); S.IssueGroup(s, T, new[] { w.id }, "Gather", Deficit(), 0, out _); on[r]--; }

        // Training.
        if (workers.Count + (hall.queued > 0 ? 1 : 0) < P.Workers && hall.queued == 0) FirstMatchTroops.Train(s, T, hall.id, Kind(Role.Worker), out _);
        bool saving = want != null && !pending && (want == Role.Farm || want == Role.Barracks || want == Role.Range || (P.TowersFirst && want == Role.Tower));
        var have = new Dictionary<Role, int>(); foreach (var u in army) { var r = R.RoleOf(u.kind).Value; have[r] = (have.TryGetValue(r, out var n) ? n : 0) + 1; }
        foreach (var b in builds.Where(b => b.order == "Ready" && b.queued < 1).OrderBy(b => b.id))
        {
            var options = P.Mix.Keys.Where(r => FirstMatchTroops.Trains(s, b, Kind(r))).ToList();
            if (options.Count == 0) continue;
            var picks = options.OrderBy(r => (have.TryGetValue(r, out var n) ? n + 0.5 : 0.5) / P.Mix[r]).ThenBy(r => (int)r);
            foreach (var pick in picks)
            {
                if (FirstMatchTroops.Train(s, T, b.id, Kind(pick), out _) == "")
                {
                    have[pick] = (have.TryGetValue(pick, out var m) ? m : 0) + 1;
                    break;
                }
                if (!P.TryOtherUnits) break;
            }
        }

        Command(s, army);
    }

    void Command(MatchState s, List<MatchUnit> army)
    {
        if (army.Count == 0) { attacking = false; return; }
        var foeHall = s.units.FirstOrDefault(u => u.team != T && u.hp > 0 && S.IsHeadquarters(u)); if (foeHall == null) return;
        var intruder = s.units.Where(u => u.team != T && u.hp > 0 && S.IsCombat(u) && (u.x - hallX) * (u.x - hallX) + (u.y - hallY) * (u.y - hallY) <= 14 * 14)
            .OrderBy(u => (u.x - hallX) * (u.x - hallX) + (u.y - hallY) * (u.y - hallY)).ThenBy(u => u.id).FirstOrDefault();
        if (!attacking && army.Count >= P.AttackAt) { attacking = true; if (FirstAttackTick < 0) FirstAttackTick = s.tick; }
        if (attacking && army.Count < P.FloorAt) attacking = false;
        int tx, ty;
        if (intruder != null) { tx = intruder.x; ty = intruder.y; }
        else if (attacking)
        {
            var prey = P.Raid ? s.units.Where(u => u.team != T && u.hp > 0 && S.IsWorker(u)).OrderBy(u => army.Min(m => Math.Abs(u.x - m.x) + Math.Abs(u.y - m.y))).ThenBy(u => u.id).FirstOrDefault() : null;
            if (prey != null) { tx = prey.x; ty = prey.y; } else { tx = foeHall.x - 3 * dir; ty = foeHall.y; }
        }
        else { tx = hallX + 7 * dir; ty = hallY; }
        if (!FirstMatchTerrain.IsPassable(s, tx, ty)) { tx = hallX + 6 * dir; ty = hallY; }
        // at the enemy Hall with no defender in sight: strike the Hall itself
        if (attacking && intruder == null)
            foreach (var u in army)
            {
                int d = Math.Max(Math.Abs(u.x - foeHall.x), Math.Abs(u.y - foeHall.y));
                if (d <= 6 && u.order != "Attack" && u.fightTarget == 0 && !s.units.Any(e => e.team != T && S.IsCombat(e) && Math.Abs(e.x - u.x) <= 3 && Math.Abs(e.y - u.y) <= 3))
                    S.Issue(s, T, u.id, "Attack", 0, 0, foeHall.id);
            }
        var idle = army.Where(u => u.order != "Attack" && (u.order == "Idle" || s.tick % 160 == 0) && u.fightTarget == 0 && Math.Max(Math.Abs(u.x - tx), Math.Abs(u.y - ty)) > 3).ToList();
        // reinforcements join an attack in groups of four, never one by one
        if (attacking && intruder == null)
        {
            bool Home(MatchUnit u) => (u.x - hallX) * (u.x - hallX) + (u.y - hallY) * (u.y - hallY) <= 20 * 20;
            if (army.Count(Home) < 4 && army.Any(u => !Home(u))) idle.RemoveAll(Home);
        }
        var ids = idle.Select(u => u.id).ToArray();
        if (ids.Length > 0) S.IssueGroup(s, T, ids, "Advance", tx, ty, out _);
    }

    // Spiral around the Hall in the seat's own frame, so both seats search mirrored cells.
    void Place(MatchState s, List<MatchUnit> workers, string kind, Role role)
    {
        var w = workers.Where(u => u.order != "Build" && u.cargo == 0).OrderBy(u => u.id).FirstOrDefault() ?? workers.FirstOrDefault(u => u.order != "Build");
        if (w == null) return;
        if (role == Role.Tower)
        {
            foreach (var (dx, dy) in new[] { (5, -3), (5, 3), (7, 0), (4, -5), (4, 5), (8, -3), (8, 3), (6, -6), (6, 6), (9, 0) })
                for (int j = 0; j < 4; j++)
                    if (S.TryBuild(s, T, w.id, kind, hallX + (dx + j % 2) * dir, hallY + dy * dir + j / 2 * dir, out _) == "") return;
            return;
        }
        for (int ring = 4; ring <= 14; ring++)
            for (int dy = -ring; dy <= ring; dy++)
                for (int dx = -ring; dx <= ring; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != ring || (dx & 1) != 0 || (dy & 1) != 0) continue;
                    if (dx > 2 && Math.Abs(dy) < 4) continue; // keep the lane to the front open
                    if (S.TryBuild(s, T, w.id, kind, hallX + dx * dir, hallY + dy * dir, out _) == "") return;
                }
    }
}
