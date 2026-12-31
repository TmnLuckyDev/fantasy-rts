using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // AI-542: a scripted player for mission 3. It gives the orders a person can give, at a person's pace, and reads only
    // what a person sees. Three kinds: new (slow, forgets idle workers, no skills), average and good.
    public sealed class Mission03Player
    {
        public string name;
        public int think, idleEvery, start, workers, army, barracks = 1, buyDelay, march, look; // think: one order each; march: not before; look: stop after each camp
        public bool skills, retreat, warCry;
        public int variant;                 // shifts the player's timing
        public bool neverFight, rush;       // rush: straight at the raiders' yard with the first party

        public static Mission03Player New(int v) => new Mission03Player { name = "new", think = 160, idleEvery = 45 * Second, start = 30 * Second, workers = 6, army = 12, buyDelay = 45 * Second, march = 240 * Second, look = 60 * Second, variant = v };
        public static Mission03Player Average(int v) => new Mission03Player { name = "average", think = 60, idleEvery = 12 * Second, start = 12 * Second, workers = 7, army = 13, buyDelay = 12 * Second, march = 180 * Second, look = 30 * Second, warCry = true, retreat = true, variant = v };
        public static Mission03Player Good(int v) => new Mission03Player { name = "good", think = 30, idleEvery = 4 * Second, start = 3 * Second, workers = 9, army = 14, barracks = 2, march = 150 * Second, look = 12 * Second, warCry = true, skills = true, retreat = true, variant = v };
    }

    public sealed class Mission03Run
    {
        public string outcome;
        public MatchState state;
        public int ticks, farm = -1, barracks = -1, soldier = -1, heroFalls, buyBacks, soldiersLost, workersLost, hallLow, attackAt = -1;
        public List<string> raids = new List<string>(); // "spawned-beaten" in seconds
    }

    // det-ok: the order in which the player takes the mission's places. Read only.
    static readonly string[] Mission03Route = { "cart", "toll", "gate", "pens", "guard", "hall" };
    static readonly int[] Mission03X = { 37, 36, 66, 74, 79, 81 }, Mission03Y = { 34, 5, 28, 24, 27, 28 };

    public static Mission03Run PlayMission03(string difficulty, Mission03Player p, int maxTicks = 75 * 60 * 20, Func<MatchState, MatchState> each = null, Func<MatchState, MatchState> saveCheck = null) =>
        PlayMission03(FirstMatchSimulation.NewMission(Mission03.Id, difficulty: difficulty), p, maxTicks, each, saveCheck);

    static Mission03Run PlayMission03(MatchState s, Mission03Player p, int maxTicks = 75 * 60 * Second, Func<MatchState, MatchState> each = null, Func<MatchState, MatchState> saveCheck = null)
    {
        if (saveCheck != null) s = saveCheck(s);
        var bot = new Mission03Bot { s = s, p = p, run = new Mission03Run { state = s } };
        for (int i = 0; i < maxTicks && s.outcome.Length == 0; i++)
        {
            if (each != null) s = bot.s = bot.run.state = each(s); // a fixture may swap in a loaded state
            if (s.tick >= p.start + p.variant * 7 && (s.tick + p.variant * 13) % p.think == 0) bot.Think();
            FirstMatchSimulation.Step(s);
            bot.Note();
            if (saveCheck != null) s = bot.s = bot.run.state = saveCheck(s);
        }
        bot.run.outcome = s.outcome; bot.run.ticks = s.tick;
        return bot.run;
    }

    sealed class Mission03Bot
    {
        public MatchState s; public Mission03Player p; public Mission03Run run;
        int lastIdle = -100000, fallenAt = -1, route, onRoad, rest;
        bool attacking, heroUp = true;
        readonly Dictionary<int, string> mine = new Dictionary<int, string>(); readonly HashSet<int> gone = new HashSet<int>();

        static bool Soldier(MatchUnit u) => u.team == 0 && u.hp > 0 && !FirstMatchSimulation.IsWorker(u) && !FirstMatchSimulation.IsHeadquarters(u);
        MatchUnit Hall => s.units.Find(u => u.team == 0 && u.hp > 0 && u.kind == "Town Hall");
        MatchUnit Hero => s.units.Find(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));
        bool Seen(MatchUnit u) => FirstMatchTerrain.Fog(s, u.x, u.y) == 2;
        static int D2(int ax, int ay, int bx, int by) => (ax - bx) * (ax - bx) + (ay - by) * (ay - by);

        // What happened since the last tick.
        public void Note()
        {
            foreach (var b in s.buildings)
                if (b.team == 0 && b.hp > 0 && b.order == "Ready")
                {
                    if (b.kind == "Farm" && run.farm < 0) run.farm = s.tick;
                    if (b.kind == "Barracks" && run.barracks < 0) run.barracks = s.tick;
                }
            var now = new HashSet<int>();
            foreach (var u in s.units)
            {
                if (u.team != 0 || u.hp <= 0) continue;
                now.Add(u.id);
                if (mine.ContainsKey(u.id)) continue;
                mine[u.id] = u.kind;
                if (s.tick > 2 && run.soldier < 0 && u.kind == "Footman") run.soldier = s.tick;
            }
            foreach (var pair in mine)
            {
                if (now.Contains(pair.Key) || !gone.Add(pair.Key) || FirstMatchRaces.IsHero(pair.Value)) continue;
                if (pair.Value == "Peasant") run.workersLost++; else if (pair.Value != "Town Hall") run.soldiersLost++;
            }
            TrackHero();
            var hall = Hall;
            if (hall != null && (run.hallLow == 0 || hall.hp < run.hallLow)) run.hallLow = hall.hp;
            if (s.tick % 20 == 0) Raids();
        }

        public void TrackHero()
        {
            bool up = Hero != null;
            if (heroUp && !up) { run.heroFalls++; fallenAt = s.tick; }
            if (!heroUp && up) run.buyBacks++;
            heroUp = up;
        }

        int raidFrom = -1; bool raidOpen;
        void Raids()
        {
            bool alive = false, any = false;
            foreach (var e in s.mission.tagged)
            {
                if (e.tag == null || !e.tag.StartsWith("raid", StringComparison.Ordinal)) continue;
                any = true; var u = FirstMatchSimulation.Find(s, e.id); if (u != null && u.hp > 0) alive = true;
            }
            if (!any) return;
            if (alive && !raidOpen) { raidOpen = true; raidFrom = s.tick; }
            else if (!alive && raidOpen) { raidOpen = false; run.raids.Add(raidFrom / 20 + "-" + s.tick / 20); }
        }

        public void Think()
        {
            var hall = Hall; if (hall == null) return;
            var hero = Hero;
            if (hero != null) Skills(hero);
            if (!p.neverFight) Fight(hall);
            if (hero == null && fallenAt >= 0 && s.tick >= fallenAt + p.buyDelay && FirstMatchTroops.Train(s, 0, hall.id, "Aldren the Warden", out _) == "") return;
            Economy(hall);
        }

        public void Economy(MatchUnit hall)
        {
            var workers = s.units.FindAll(u => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u));
            if (s.tick - lastIdle >= p.idleEvery)
            {
                lastIdle = s.tick; bool sent = false;
                foreach (var o in FirstMatchWorkers.PlanIdle(s, 0))
                    sent |= FirstMatchSimulation.Issue(s, 0, o.Worker, "Gather", o.Resource, 0, o.Target) == "";
                if (sent) return;
            }
            var farms = s.buildings.FindAll(b => b.team == 0 && b.hp > 0 && b.kind == "Farm");
            var barracks = s.buildings.FindAll(b => b.team == 0 && b.hp > 0 && b.kind == "Barracks");
            // A foundation that lost its builder gets another one.
            foreach (var b in s.buildings)
                if (b.team == 0 && b.hp > 0 && b.order == "Building" && !workers.Exists(w => w.order == "Build" && w.work == b.id) && workers.Count > 0)
                { FirstMatchBuildQueue.TryQueue(s, 0, workers[0].id, new List<int> { b.id }, out _); return; }
            if (!s.buildings.Exists(b => b.team == 0 && b.order == "Building"))
            {
                int used = s.used[0] + (s.reserved == null ? 0 : s.reserved[0]);
                string want = farms.Count == 0 ? "Farm" : barracks.Count == 0 ? "Barracks" : used >= FirstMatchSimulation.PopulationLimit(s, 0) - 2 ? "Farm"
                    : barracks.Count < p.barracks && s.bank[0] >= 150 ? "Barracks" : null;
                if (want != null && Build(want, hall, workers)) return;
            }
            if (workers.Count < p.workers && Queued(hall) == 0 && (barracks.Count > 0 || workers.Count < 5) && FirstMatchTroops.Train(s, 0, hall.id, "Peasant", out _) == "") return;
            if (Hero == null && s.bank[0] < 535) return; // saving for the hero
            foreach (var b in barracks)
            {
                if (b.order != "Ready" || Queued(b) >= 1) continue;
                int foot = s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind == "Footman").Count, pike = s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind == "Pikeman").Count;
                string kind = pike < foot && s.bank[0] >= 105 && FirstMatchMissions.TrainOpen(s, 0, "Pikeman") ? "Pikeman" : "Footman";
                if (FirstMatchTroops.Train(s, 0, b.id, kind, out _) == "") return;
            }
        }

        static int Queued(MatchUnit producer) => producer.queued;

        bool Build(string kind, MatchUnit hall, List<MatchUnit> workers)
        {
            if (workers.Count == 0 || s.bank[1] < FirstMatchTroops.BuildWood(kind) || s.bank[2] < FirstMatchTroops.BuildStone(kind)) return false;
            var w = workers.Find(u => u.order == "Idle" || u.order == "Stop") ?? workers[workers.Count - 1];
            for (int r = 3; r < 12; r++)
            for (int dy = -r; dy <= r; dy++)
            for (int dx = -r; dx <= r; dx++)
            {
                if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                if (FirstMatchSimulation.TryBuild(s, 0, w.id, kind, hall.x + dx, hall.y + dy, out _) == "") return true;
            }
            return false;
        }

        void Skills(MatchUnit hero)
        {
            FirstMatchKits.TryLearn(s, 0, FirstMatchKits.ShoulderCharge, out _);
            FirstMatchKits.TryLearn(s, 0, FirstMatchKits.RallyingHorn, out _);
            MatchUnit near = null; int foes = 0;
            foreach (var e in s.units)
            {
                if (e.team != 1 || e.hp <= 0 || !Seen(e) || D2(e.x, e.y, hero.x, hero.y) > 16) continue;
                foes++; if (near == null || D2(e.x, e.y, hero.x, hero.y) < D2(near.x, near.y, hero.x, hero.y)) near = e;
            }
            if (foes < 2) return;
            if (p.warCry) FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
            if (!p.skills) return;
            FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.RallyingHorn, hero.x, hero.y, out _);
            FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.ShoulderCharge, near.x, near.y, out _);
        }

        void Order(MatchUnit u, int x, int y)
        {
            if (u.order == "Advance" && u.targetX == x && u.targetY == y) return;
            if (u.x == x && u.y == y) return;
            FirstMatchSimulation.Issue(s, 0, u.id, "Advance", x, y, 0);
        }

        void Fight(MatchUnit hall)
        {
            var army = s.units.FindAll(Soldier);
            MatchUnit raider = null;
            foreach (var e in s.units)
                if (e.team == 1 && e.hp > 0 && Seen(e) && D2(e.x, e.y, hall.x, hall.y) <= 196 && (raider == null || D2(e.x, e.y, hall.x, hall.y) < D2(raider.x, raider.y, hall.x, hall.y))) raider = e;
            int target = p.army + (p.variant % 3) - 1;
            var hero = Hero;
            if (p.rush) { attacking = true; route = Math.Max(route, 2); }
            else if (!attacking && s.tick >= p.march && army.Count >= target && (hero != null || p.think > 100) && raider == null) { attacking = true; if (run.attackAt < 0) run.attackAt = s.tick; }
            else if (attacking && army.Count <= (p.retreat ? target / 3 : 1) && route > 1) attacking = false;
            while (route < Mission03Route.Length - 1 && !Stands(Mission03Route[route]) && (route > 1 || Claimed(route))) { route++; rest = s.tick + p.look; }

            // The crowd walks together: the leader of the march waits for half of the men.
            foreach (var u in army)
            {
                bool home = D2(u.x, u.y, hall.x, hall.y) <= 400;
                if (raider != null && (!attacking || home)) { Order(u, raider.x, raider.y); continue; }
                if (!attacking) { if (D2(u.x, u.y, hall.x, hall.y) > 36) Order(u, 14, 10); continue; }
                if (p.retreat && hero != null && u.id == hero.id && u.hp < 130) { Order(u, 14, 10); continue; }
                int x = Mission03X[route], y = Mission03Y[route];
                if (route == 5)
                {
                    var great = s.units.Find(e => e.team == 1 && e.hp > 0 && e.kind == "Great Hall");
                    if (great != null && Seen(great) && D2(u.x, u.y, great.x, great.y) <= 25) { if (u.order != "Attack") FirstMatchSimulation.Issue(s, 0, u.id, "Attack", great.x, great.y, great.id); continue; }
                }
                if (s.tick < rest) continue; // looking around, gathering the men
                if (route >= 2 && !Gathered(army)) { x = 52; y = 29; } // wait on the far side of the south bridge
                Order(u, x, y);
            }
        }

        // The hero has been to an optional place (or there is no hero to bring).
        bool Claimed(int place) => place > 1 || s.mission.goals[1 + place] == (int)MissionGoalState.Done || Hero == null;
        bool Gathered(List<MatchUnit> army)
        {
            if (onRoad == 1) return true;
            int there = 0; foreach (var u in army) if (u.x >= 49) there++;
            if (there * 4 >= army.Count * 3) { onRoad = 1; return true; }
            return false;
        }

        bool Stands(string tag)
        {
            foreach (var e in s.mission.tagged)
            {
                if (e.tag != tag) continue;
                var u = FirstMatchSimulation.Find(s, e.id); if (u != null && u.hp > 0) return true;
            }
            return false;
        }
    }

    // AI-542: the mission can be won on every difficulty and cannot get stuck.
    static void VerifyMission03(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission03.Def), "mission 3 data");

        var levels = new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard };
        foreach (var level in levels)
        {
            var fresh = FirstMatchSimulation.NewMission(Mission03.Id, difficulty: level);
            int wanted = 0; foreach (var p in Mission03.Def.place) if (FirstMatchMissions.There(fresh, p.from)) wanted++;
            Equal(wanted, fresh.units.Count + fresh.buildings.Count, "every unit of mission 3 finds a cell, " + level);
            foreach (var u in fresh.units)
                True(FirstMatchTerrain.IsPassable(fresh, u.x, u.y), "mission 3 unit on open ground");
            var run = PlayMission03(level, Mission03Player.Good(0));
            Equal("Victory", run.outcome, "mission 3 is won, " + level);
        }

        // Saving and loading every minute changes nothing, from the first step to the end.
        var whole = PlayMission03(MatchSetup.Normal, Mission03Player.Average(0));
        var loaded = PlayMission03(MatchSetup.Normal, Mission03Player.Average(0), each: s =>
        {
            if (s.tick % (60 * Second) != 7) return s;
            var next = MatchSaveStore.Parse(MatchSaveStore.Text(s));
            True(MatchSaveStore.IsValid(next), "a mission 3 save is valid at tick " + s.tick);
            return next;
        });
        Equal("Victory", whole.outcome, "mission 3, average player");
        True(whole.ticks == loaded.ticks && MatchHash.Compute(whole.state) == MatchHash.Compute(loaded.state), "save and load give the same end");

        // Nobody does anything: the raids end it.
        var idle = MissionSteps(FirstMatchSimulation.NewMission(Mission03.Id, difficulty: MatchSetup.Easy), 60 * 60 * Second);
        Equal("Defeat", idle.outcome, "an idle player loses");

        // No worker, no money, no soldier.
        var broke = FirstMatchSimulation.NewMission(Mission03.Id);
        foreach (var u in broke.units) if (u.team == 0 && !FirstMatchSimulation.IsHeadquarters(u)) u.hp = 0;
        broke.bank[0] = broke.bank[1] = broke.bank[2] = 0;
        MissionSteps(broke, 60 * 60 * Second);
        Equal("Defeat", broke.outcome, "with nothing left the raids still end it");

        // The hero falls three times and is bought back each time.
        int falls = 0, next3 = 100 * Second;
        var thrice = PlayMission03(MatchSetup.Normal, Mission03Player.Good(0), each: s =>
        {
            var hero = MissionHero(s);
            if (falls < 3 && hero != null && s.tick >= next3) { hero.hp = 0; falls++; next3 = s.tick + 70 * Second; }
            return s;
        });
        True(thrice.outcome == "Victory" && thrice.heroFalls == 3 && thrice.buyBacks == 3, "three falls, three buy-backs: " + thrice.outcome + " " + thrice.heroFalls + " " + thrice.buyBacks);

        // Buildings on the spots where units arrive, and a full population when the Pikemen join.
        var crowd = FirstMatchSimulation.NewMission(Mission03.Id);
        var worker = crowd.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        crowd.buildings.Add(new MatchUnit { id = crowd.nextId++, team = 0, kind = "Barracks", x = 12, y = 15, hp = 550, order = "Ready" });
        crowd.used[0] = FirstMatchSimulation.PopulationLimit(crowd, 0);
        int before = crowd.units.Count;
        MissionSteps(crowd, 2);
        Equal(before + 2, crowd.units.Count, "the Pikemen join a full camp");
        True(!crowd.units.Exists(u => u.x == 12 && u.y == 15), "and stand beside a building, not in it");
        True(FirstMatchTroops.Train(crowd, 0, crowd.units.Find(u => u.team == 0 && u.kind == "Town Hall").id, "Peasant", out _) != "", "no room to train until a Farm");

        // The places taken before the hero has seen them: nothing is paid until he walks in, then both lines and the reward.
        var early = FirstMatchSimulation.NewMission(Mission03.Id);
        MissionKill(early, "cart"); MissionKill(early, "toll"); MissionSteps(early, 2);
        Equal(250, early.bank[0], "not before the hero is there");
        var aldren = MissionHero(early);
        aldren.x = 37; aldren.y = 33; MissionSteps(early, 2);
        aldren.x = 36; aldren.y = 6; MissionSteps(early, 2);
        True(early.bank[0] == 370 && early.bank[2] == 180, "cart and toll paid");
        True(FirstMatchMissions.Goals(early).FindAll(g => g.Optional && g.State == MissionGoalState.Done).Count == 2, "both optional goals done");

        // The hall first, everything else untouched.
        var straight = FirstMatchSimulation.NewMission(Mission03.Id);
        MissionKill(straight, "hall"); MissionSteps(straight, 2);
        Equal("Victory", straight.outcome, "the hall alone wins");
        keys.Append(" mission_three=1");
    }

    public static string Mission03Line(string difficulty, Mission03Run r)
    {
        string T(int t) => t < 0 ? "-" : t / 1200 + ":" + (t / 20 % 60).ToString("00");
        return $"{difficulty,-6} {r.outcome,-7} {T(r.ticks)} farm {T(r.farm)} barracks {T(r.barracks)} soldier {T(r.soldier)} attack {T(r.attackAt)} falls {r.heroFalls} buys {r.buyBacks} lost {r.soldiersLost}s/{r.workersLost}w hallLow {r.hallLow} left {r.state.bank[0]}/{r.state.bank[1]}/{r.state.bank[2]} raids {string.Join(" ", r.raids)}";
    }
}
