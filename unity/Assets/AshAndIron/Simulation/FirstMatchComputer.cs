using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-135 (D-133-06, D-133-03): the skirmish computer, Phaser server/computer.ts think() with progression off, ported for the
    // kinds Unity has (Barracks, Farm, Range; no hero, D-135-03). FirstMatchSimulation.ThinkComputer hands over here when
    // RulesetOf(s) == Skirmish; first-land keeps the AI-009 script byte for byte. Order as Phaser: workers, build, gather,
    // train, maneuver. Every write is to a computer-seat entity.
    // Checkpoint (Phaser ComputerCheckpoint, D-135-02, no save-format change): the computer Hall's `work` is nextAssault
    // (0 = the plan's first wave, so tick 0 and older saves read right) and its `cargo` the recruit count; the attacking set
    // is the units on order "Raid" (a wave is never retasked).
    public static class FirstMatchComputer
    {
        public readonly struct Plan
        {
            public readonly int Workers, FirstWaveTick, IntervalTicks, Guard, Wave, QueueDepth, FarmSlack; public readonly bool AdvancedEconomy;
            public Plan(int workers, int first, int interval, int guard, int wave, int depth, int farmSlack, bool advanced)
            { Workers = workers; FirstWaveTick = first; IntervalTicks = interval; Guard = guard; Wave = wave; QueueDepth = depth; FarmSlack = farmSlack; AdvancedEconomy = advanced; }
        }

        // computer.ts:12-16 in ticks (20 Hz), plus :205 queue depth and :246 farm slack; cadence stays FirstMatchDifficulty.ThinkTicks (40 / 20 / 20, the same values).
        public static readonly Plan Easy = new Plan(4, 2100, 760, 3, 5, 1, 1, false), Normal = new Plan(4, 1500, 560, 3, 7, 1, 1, true), Hard = new Plan(5, 1160, 480, 4, 10, 2, 3, true);
        public static Plan Of(MatchState s) { var d = s != null && s.seats != null ? s.seats.difficulty : null; return d == MatchSetup.Easy ? Easy : d == MatchSetup.Hard ? Hard : Normal; }

        public const int AdvancedEconomyTick = 4000, HomeDefenseCells = 7, HomeSkipCells = 3;
        static readonly int[] Assignments = { 0, 1, 2, 0 }; // computer.ts:11 gold, wood, stone, gold; the rest gold
        static readonly Role[] BarracksMix = { Role.Blade, Role.Blade, Role.Polearm }, RangeMix = { Role.Ranged, Role.Ranged, Role.Ranged }; // D-133-06a: no marksman
        static readonly (Role role, int ox, int oy)[] BuildOrder = { (Role.Barracks, 6, 2), (Role.Farm, 4, 4), (Role.Range, 6, -3) }; // computer.ts:21-28, :247-258
        // AI-130i (computer.ts:247-256 with progression on): Barracks, Blacksmith, Farm, Range, tower; each gated by its hall tier.
        static readonly (Role role, int ox, int oy)[] TierOrder = { (Role.Barracks, 6, 2), (Role.Smithy, 2, 5), (Role.Farm, 4, 4), (Role.Range, 6, -3), (Role.Tower, 8, 0) };

        public static MatchUnit Hall(MatchState s) => s.units.Find(u => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
        public static int NextAssault(MatchState s) { var h = Hall(s); return h == null || h.work <= 0 ? Of(s).FirstWaveTick : h.work; }

        public static void Think(MatchState s)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var terrain = FirstMatchTerrain.Of(s); var hall = Hall(s);
            if (terrain == null || hall == null) return;
            var plan = Of(s); string race = FirstMatchRaces.RaceOf(s, team);
            var workers = s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchSimulation.IsWorker(u)); workers.Sort((a, b) => a.id.CompareTo(b.id));
            int tier = FirstMatchProgression.HallLevel(s, team); // 3 while tiers are off, so the off path is the AI-135 one byte for byte
            int target = plan.Workers + (plan.AdvancedEconomy && tier == FirstMatchProgression.MaxHallLevel && s.tick >= AdvancedEconomyTick ? 1 : 0);
            if (workers.Count < target && hall.queued <= 0) FirstMatchTroops.Train(s, team, hall.id, FirstMatchRaces.Kind(race, Role.Worker), out _);
            // AI-130i (computer.ts:137-140, 174-180, 190): with tiers on the computer orders the hall upgrade as soon as the next
            // level's buildings stand, and saves for it (no army, no research) until it is paid; then Weapons L1 and Armor L1.
            bool saving = FirstMatchProgression.Enabled(s) && FirstMatchProgression.HallUpgrade(s, team) is var up && up.Next > 0 && !up.Upgrading && Array.TrueForAll(up.Requirements, r => r.Ready);
            if (saving) FirstMatchProgression.UpgradeHall(s, team, out _);
            if (workers.Count >= 4) Build(s, terrain, workers[workers.Count - 1], race, plan);
            for (int i = 0; i < workers.Count; i++)
            {
                var w = workers[i]; int r = i < Assignments.Length ? Assignments[i] : 0;
                if (w.order == "Build" || (w.order == "Gather" && w.resource == r)) continue;
                FirstMatchSimulation.Issue(s, team, w.id, "Gather", r, 0, 0);
            }
            var army = s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchSimulation.IsCombat(u)); army.Sort((a, b) => a.id.CompareTo(b.id));
            if (FirstMatchProgression.Enabled(s) && !saving) Research(s, team);
            if (!saving) TrainArmy(s, hall, army, race, plan);
            Maneuver(s, terrain, hall, army, plan);
        }

        // computer.ts:174-180: an idle completed Blacksmith starts Weapons, else Armor, level 1 only, when affordable.
        static void Research(MatchState s, int team)
        {
            var smith = s.buildings.Find(b => b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Smithy && FirstMatchProgression.ResearchQueue(s, team).Length == 0);
            if (smith == null) return;
            foreach (var line in new[] { FirstMatchProgression.Weapons, FirstMatchProgression.Armor })
                if (FirstMatchProgression.Level(s, team, line) == 0 && FirstMatchProgression.StartResearch(s, team, smith.id, line, out _) == "") return;
        }

        // computer.ts:237-270: one structure at a time by the newest worker; a blocked site is skipped unpaid (retried next think).
        static void Build(MatchState s, MapTerrain terrain, MatchUnit builder, string race, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            if (builder.order == "Build") return;
            var unfinished = s.buildings.Find(b => b.team == team && b.hp > 0 && b.order == "Building");
            if (unfinished != null) { builder.order = "Build"; builder.work = unfinished.id; return; }
            int limit = FirstMatchSimulation.PopulationLimit(s, team);
            bool needsFarm = limit - s.used[team] - s.reserved[team] <= plan.FarmSlack && limit < FirstMatchSettings.Cap(s);
            foreach (var (role, ox, oy) in FirstMatchProgression.Enabled(s) ? TierOrder : BuildOrder)
            {
                if (FirstMatchProgression.BuildError(s, team, FirstMatchRaces.Kind(race, role)) != "") continue; // AI-130i: tier gate
                bool needed = role == Role.Farm ? needsFarm : !s.buildings.Exists(b => b.team == team && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role);
                string kind = FirstMatchRaces.Kind(race, role); int wood = FirstMatchTroops.BuildWood(kind), stone = FirstMatchTroops.BuildStone(kind);
                if (!needed || s.bank[team * 3 + 1] < wood || s.bank[team * 3 + 2] < stone) continue;
                foreach (var c in terrain.BuildSites(team, ox, oy))
                {
                    if (!SiteFree(s, kind, c.x, c.y) || FirstMatchTerrain.Distance(s, builder.x, builder.y, c.x, c.y) < 0) continue;
                    s.bank[team * 3 + 1] -= wood; s.bank[team * 3 + 2] -= stone;
                    var b = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = c.x, y = c.y, hp = FirstMatchTroops.FoundationHp(kind), order = "Building" };
                    s.buildings.Add(b); builder.order = "Build"; builder.work = b.id; return;
                }
            }
        }

        // Phaser validPlacement with full knowledge (the computer reads no player fog): open ground, clear of every live structure
        // and unit by the PlacementError radii.
        public static bool SiteFree(MatchState s, string kind, int x, int y)
        {
            if (!FirstMatchTerrain.IsPassable(s, x, y)) return false;
            int radius = FirstMatchRaces.Of(kind).BuildRadius;
            foreach (var list in new[] { s.units, s.buildings })
            foreach (var e in list)
            {
                if (e.hp <= 0) continue;
                bool structure = FirstMatchSimulation.IsHeadquarters(e) || list == s.buildings;
                int need = structure ? radius + FirstMatchRaces.Of(e.kind).BuildRadius : radius + FirstMatchSimulation.UnitRadius + 2;
                if ((long)((e.x - x) * (e.x - x) + (e.y - y) * (e.y - y)) * 1024 < (long)need * need) return false;
            }
            return true;
        }

        // computer.ts:203-227: a Range while ranged * 3 < army, else a Barracks, else any producer; the queue stays under the
        // plan depth (Hard 2). The recruit counter walks the mix and moves on each accepted order.
        static void TrainArmy(MatchState s, MatchUnit hall, List<MatchUnit> army, string race, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var open = s.buildings.FindAll(b => b.team == team && b.hp > 0 && b.order == "Ready" && b.queued < plan.QueueDepth &&
                (FirstMatchRaces.RoleOf(b.kind) == Role.Barracks || FirstMatchRaces.RoleOf(b.kind) == Role.Range));
            if (open.Count == 0) return;
            int ranged = army.FindAll(u => FirstMatchTroops.IsRanged(u.kind)).Count;
            MatchUnit at = ranged * 3 < army.Count ? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Range) : null;
            at = at ?? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Barracks) ?? open[0];
            var mix = FirstMatchRaces.RoleOf(at.kind) == Role.Range ? RangeMix : BarracksMix;
            var role = mix[Math.Max(0, hall.cargo) % mix.Length];
            if (FirstMatchTroops.Train(s, team, at.id, FirstMatchRaces.Kind(race, role), out _) == "" ||
                (role != mix[0] && FirstMatchTroops.Train(s, team, at.id, FirstMatchRaces.Kind(race, mix[0]), out _) == "")) hall.cargo = Math.Max(0, hall.cargo) + 1;
        }

        // computer.ts:319-360: idle reserves answer a seen intruder within 7 cells (and no wave leaves then); otherwise a wave of
        // min(wave, reserve - guard) departs once reserve >= guard + 4 and the assault time has come.
        static void Maneuver(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> army, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var reserve = army.FindAll(u => u.order != "Raid");
            MatchUnit intruder = null;
            foreach (var list in new[] { s.units, s.buildings })
            foreach (var e in list)
            {
                if (e.team == team || e.hp <= 0 || FirstMatchSimulation.IsWorker(e) || Dist2(e, hall) >= HomeDefenseCells * HomeDefenseCells) continue;
                if (!FirstMatchSimulation.TeamSees(s, team, e) || (intruder != null && e.id > intruder.id)) continue;
                intruder = e;
            }
            if (intruder != null)
            {
                foreach (var u in reserve) if (u.order == "Idle" && Dist2(u, intruder) > HomeSkipCells * HomeSkipCells) FirstMatchSimulation.Issue(s, team, u.id, "Advance", intruder.x, intruder.y, 0);
                return;
            }
            if (s.tick < NextAssault(s) || reserve.Count < plan.Guard + 4) return;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            int n = Math.Min(plan.Wave, reserve.Count - plan.Guard);
            for (int i = 0; i < n; i++)
            {
                var u = reserve[i];
                if (u.order == "Defend") { u.cargo = 0; u.queued = 0; }
                u.order = "Raid"; u.work = 0; u.targetX = bx; u.targetY = by;
            }
            hall.work = s.tick + plan.IntervalTicks;
        }

        static int Dist2(MatchUnit a, MatchUnit b) => (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y);
    }
}
