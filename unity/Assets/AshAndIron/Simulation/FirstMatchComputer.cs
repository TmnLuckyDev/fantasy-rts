using System;
using System.Collections.Generic;
using AshAndIron.Game;
using UnityEngine;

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
        static readonly Role[] BarracksMix = { Role.Blade, Role.Blade, Role.Polearm }, RangeMix = { Role.Ranged, Role.Ranged, Role.Marksman }, EasyRangeMix = { Role.Ranged, Role.Ranged, Role.Ranged }, EliteMix = { Role.Heavy }; // computer.ts:32-33; AI-192: the Marksman (Crossbowman / Axe Thrower) takes the third Range slot on Normal and Hard (D-192-01: Easy keeps Archers only); :33 elite heavy
        // AI-187 (computer.ts:27, :257): the Elite building (Stables / Ogre Den) closes both orders, at offset (3, -2), once the match
        // reaches 90 s (Human and Orc) and the hall is at tier 3; one at a time like every other kind.
        // AI-192 (D-192-02, no Phaser counterpart: computer.ts never builds a Settlement): after the Range, Normal and Hard place one Settlement
        // beside a deposit a gathering worker hauls from at least SettlementHaulCells from its nearest drop-off (in practice a finite-stock
        // home deposit ran dry and Choose moved the workers on). Offsets are unused for it (SettlementSites).
        static readonly (Role role, int ox, int oy)[] BuildOrder = { (Role.Barracks, 6, 2), (Role.Farm, 4, 4), (Role.Range, 6, -3), (Role.Settlement, 0, 0), (Role.Elite, 3, -2) }; // computer.ts:21-28, :247-258
        // AI-130i (computer.ts:247-256 with progression on): Barracks, Blacksmith, Farm, Range, tower; each gated by its hall tier.
        static readonly (Role role, int ox, int oy)[] TierOrder = { (Role.Barracks, 6, 2), (Role.Smithy, 2, 5), (Role.Farm, 4, 4), (Role.Range, 6, -3), (Role.Settlement, 0, 0), (Role.Tower, 8, 0), (Role.Elite, 3, -2) };
        // AI-187: computer.ts:257 elite at 90 s (Human / Orc); :210 elite training from an army of 8; :187 hero from an army of 8 and 4 workers;
        // :215-217 siege once 2 enemy towers are seen (at most 2); :345-350 towers within 12 cells of the enemy start hold or widen a wave.
        public const int SettlementHaulCells = 12, SettlementMinCells = 2, SettlementMaxCells = 4; // AI-192
        public const int EliteTick = 1800, EliteArmy = 8, HeroArmy = 8, SiegeTowers = 2, SiegeCap = 2, TowerBaseCells = 12;
        // Phaser advancing siege acquisition (match.ts:1533-1535): max(180, 211 + 30) px = 241 px against a structure, here in cells squared.
        public const int BombardCells2 = (FirstMatchCombat.SiegeStructureRange + 30) * (FirstMatchCombat.SiegeStructureRange + 30) / (FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell);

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
            // AI-187 (computer.ts:187-189): a hero (Vanguard; Pathfinder is the counter strategy, which Unity has not) once the army is 8
            // and the hall is idle; the rules keep it to one live or queued hero. Hero abilities are a later hook (computer.ts:192-197).
            if (army.Count >= HeroArmy && workers.Count >= 4 && hall.queued <= 0 && !army.Exists(u => FirstMatchRaces.IsHero(u.kind)))
                FirstMatchTroops.Train(s, team, hall.id, FirstMatchRaces.Kind(race, Role.Vanguard), out _);
            if (!saving) TrainArmy(s, hall, army, race, plan);
            Bombard(s, terrain, hall, army);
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
            int fx = 0, fy = 0; bool settle = plan.AdvancedEconomy && !s.buildings.Exists(b => b.team == team && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == Role.Settlement) && FarDeposit(s, out fx, out fy); // AI-192
            foreach (var (role, ox, oy) in FirstMatchProgression.Enabled(s) ? TierOrder : BuildOrder)
            {
                if (FirstMatchProgression.BuildError(s, team, FirstMatchRaces.Kind(race, role)) != "") continue; // AI-130i: tier gate
                if (role == Role.Elite && s.tick < EliteTick) continue; // AI-187
                bool needed = role == Role.Farm ? needsFarm : role == Role.Settlement ? settle : !s.buildings.Exists(b => b.team == team && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role);
                string kind = FirstMatchRaces.Kind(race, role); int wood = FirstMatchTroops.BuildWood(kind), stone = FirstMatchTroops.BuildStone(kind);
                if (!needed || s.bank[team * 3 + 1] < wood || s.bank[team * 3 + 2] < stone) continue;
                foreach (var c in role == Role.Settlement ? SettlementSites(s, fx, fy) : terrain.BuildSites(team, ox, oy))
                {
                    if (!SiteFree(s, kind, c.x, c.y) || FirstMatchTerrain.Distance(s, builder.x, builder.y, c.x, c.y) < 0) continue;
                    s.bank[team * 3 + 1] -= wood; s.bank[team * 3 + 2] -= stone;
                    var b = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = c.x, y = c.y, hp = FirstMatchTroops.FoundationHp(kind), order = "Building" };
                    s.buildings.Add(b); builder.order = "Build"; builder.work = b.id; return;
                }
            }
        }

        // AI-192: the farthest deposit (squared cells, > SettlementHaulCells^2; ties keep the lower worker id) a computer worker on Gather works,
        // measured to its nearest own drop-off (the Hall or a finished Settlement, as FirstMatchSimulation.DropOff). The deposit is the one an
        // empty-handed worker would walk to (FirstMatchSimulation.DepositCell: tapped, else Choose under finite stock or limits, else the seat's).
        public static bool FarDeposit(MatchState s, out int fx, out int fy)
        {
            const int team = FirstMatchRaces.ComputerTeam; fx = fy = 0; int best = SettlementHaulCells * SettlementHaulCells;
            foreach (var w in s.units)
            {
                if (w.team != team || w.hp <= 0 || w.order != "Gather" || !FirstMatchSimulation.IsWorker(w)) continue;
                if (!FirstMatchDeposits.Tapped(s, w, out int gx, out int gy) && !(FirstMatchDeposits.Limited(s, w.resource) && FirstMatchDeposits.Choose(s, w, out gx, out gy)))
                    FirstMatchSimulation.DepositFor(s, team, w.resource, out gx, out gy);
                int near = int.MaxValue;
                foreach (var list in new[] { s.units, s.buildings })
                foreach (var d in list)
                    if (d.team == team && d.hp > 0 && (FirstMatchSimulation.IsHeadquarters(d) || (list == s.buildings && d.order == "Ready" && FirstMatchRaces.RoleOf(d.kind) == Role.Settlement)))
                        near = Math.Min(near, (d.x - gx) * (d.x - gx) + (d.y - gy) * (d.y - gy));
                if (near > best && near != int.MaxValue) { best = near; fx = gx; fy = gy; }
            }
            return best > SettlementHaulCells * SettlementHaulCells;
        }

        // AI-192: Settlement sites 2..4 cells (squared) from the deposit, nearest first, ties by lower y then x. Build checks each is free and reachable.
        static List<Vector2Int> SettlementSites(MatchState s, int fx, int fy)
        {
            var keys = new List<long>();
            for (int y = fy - SettlementMaxCells; y <= fy + SettlementMaxCells; y++)
            for (int x = fx - SettlementMaxCells; x <= fx + SettlementMaxCells; x++)
            {
                int d = (x - fx) * (x - fx) + (y - fy) * (y - fy);
                if (x < 0 || y < 0 || d < SettlementMinCells * SettlementMinCells || d > SettlementMaxCells * SettlementMaxCells) continue;
                keys.Add(((long)d << 40) | ((long)y << 20) | (long)x);
            }
            keys.Sort(); var cells = new List<Vector2Int>(keys.Count);
            foreach (var k in keys) cells.Add(new Vector2Int((int)(k & 0xFFFFF), (int)((k >> 20) & 0xFFFFF)));
            return cells;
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
        // AI-187 (computer.ts:206-224): the Elite building joins the producers. Priority siege (2+ enemy towers seen, fewer than 2
        // engines), then Range, then a heavy while the army is 8+ and has none, then Barracks. Only Archers / Spearmen count as
        // ranged (Phaser ranged + marksman; AI-192 counts the Marksman). Hard (Phaser counter) asks for one ranged in
        // four and a Polearm at the Barracks while it sees an enemy heavy.
        static void TrainArmy(MatchState s, MatchUnit hall, List<MatchUnit> army, string race, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var open = s.buildings.FindAll(b => b.team == team && b.hp > 0 && b.order == "Ready" && b.queued < plan.QueueDepth &&
                (FirstMatchRaces.RoleOf(b.kind) == Role.Barracks || FirstMatchRaces.RoleOf(b.kind) == Role.Range || FirstMatchRaces.RoleOf(b.kind) == Role.Elite));
            if (open.Count == 0) return;
            int ranged = army.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Ranged || FirstMatchRaces.RoleOf(u.kind) == Role.Marksman).Count; // computer.ts:206 (AI-192: the Marksman counts)
            bool heavySeen = s.seats != null && s.seats.difficulty == MatchSetup.Hard && s.units.Exists(e => e.team != team && e.hp > 0 && FirstMatchRaces.RoleOf(e.kind) == Role.Heavy && FirstMatchSimulation.TeamSees(s, team, e));
            var elite = open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Elite);
            MatchUnit mortar = elite != null && SeenTowers(s, team, false) >= SiegeTowers && army.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege).Count < SiegeCap ? elite : null;
            MatchUnit at = mortar ?? (ranged * (heavySeen ? 4 : 3) < army.Count ? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Range) : null);
            at = at ?? (army.Count >= EliteArmy && !army.Exists(u => FirstMatchRaces.RoleOf(u.kind) == Role.Heavy) ? elite : null);
            at = at ?? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Barracks) ?? open[0];
            var mix = FirstMatchRaces.RoleOf(at.kind) == Role.Range ? (plan.AdvancedEconomy ? RangeMix : EasyRangeMix) : FirstMatchRaces.RoleOf(at.kind) == Role.Elite ? EliteMix : BarracksMix;
            var role = at == mortar ? Role.Siege : heavySeen && mix == BarracksMix ? Role.Polearm : mix[Math.Max(0, hall.cargo) % mix.Length];
            if (FirstMatchTroops.Train(s, team, at.id, FirstMatchRaces.Kind(race, role), out _) == "" ||
                (role != mix[0] && FirstMatchTroops.Train(s, team, at.id, FirstMatchRaces.Kind(race, mix[0]), out _) == "")) hall.cargo = Math.Max(0, hall.cargo) + 1;
        }

        // computer.ts:319-360: idle reserves answer a seen intruder within 7 cells (and no wave leaves then); otherwise a wave of
        // min(wave, reserve - guard) departs once reserve >= guard + 4 and the assault time has come.
        static void Maneuver(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> army, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var reserve = army.FindAll(u => u.order != "Raid" && !(u.order == "Attack" && FirstMatchRaces.RoleOf(u.kind) == Role.Siege)); // AI-187: a bombarding engine is on the wave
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
            // AI-187 (computer.ts:345-350): 2+ seen towers near the enemy start hold the wave until an engine is ready or the reserve
            // covers guard + wave + 2 per tower; then engines lead and the wave grows by one per tower.
            int towers = 0;
            foreach (var b in s.buildings)
                if (b.team != team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Tower && FirstMatchSimulation.TeamSees(s, team, b) &&
                    (b.x - bx) * (b.x - bx) + (b.y - by) * (b.y - by) < TowerBaseCells * TowerBaseCells) towers++;
            bool siegeReady = reserve.Exists(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege);
            if (towers >= SiegeTowers && !siegeReady && reserve.Count < plan.Guard + plan.Wave + towers * 2) return;
            if (towers >= SiegeTowers) { var engines = reserve.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege); reserve.RemoveAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege); reserve.InsertRange(0, engines); } // stable, as the JS sort
            int n = Math.Min(plan.Wave + (towers >= SiegeTowers ? towers : 0), reserve.Count - plan.Guard);
            for (int i = 0; i < n; i++)
            {
                var u = reserve[i];
                if (u.order == "Defend") { u.cargo = 0; u.queued = 0; }
                u.order = "Raid"; u.work = 0; u.targetX = bx; u.targetY = by;
            }
            hall.work = s.tick + plan.IntervalTicks;
        }

        // Completed enemy towers the computer sees now (computer.ts:215); `walls` adds Walls (the bombard targets).
        static int SeenTowers(MatchState s, int team, bool walls)
        {
            int n = 0;
            foreach (var b in s.buildings) if (IsBombardTarget(s, team, b, walls)) n++;
            return n;
        }

        static bool IsBombardTarget(MatchState s, int team, MatchUnit b, bool walls) =>
            b.team != team && b.hp > 0 && b.order == "Ready" && (FirstMatchRaces.RoleOf(b.kind) == Role.Tower || walls && FirstMatchRaces.RoleOf(b.kind) == Role.Wall) && FirstMatchSimulation.TeamSees(s, team, b);

        // AI-187 (match.ts:1533-1563): an advancing Phaser siege engine takes the nearest structure within 241 px; a Unity Raid
        // ignores structures, so the computer points each raiding engine at the nearest seen enemy tower or wall within that reach
        // (ties by lower id). When the target falls the engine rejoins the raid on the enemy start (Idle beyond 14 cells of its Hall
        // only happens to an engine whose target fell in sight).
        static void Bombard(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> army)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            foreach (var u in army)
            {
                if (FirstMatchRaces.RoleOf(u.kind) != Role.Siege) continue;
                var t = u.order == "Attack" ? FirstMatchSimulation.AttackTarget(s, u.work) : null;
                if (u.order == "Attack" ? t == null || t.hp <= 0 : u.order == "Idle" && Dist2(u, hall) > 4 * HomeDefenseCells * HomeDefenseCells) // the target fell (an engine that saw it fall is Idle far from home)
                { u.order = "Raid"; u.work = 0; u.targetX = bx; u.targetY = by; continue; }
                if (u.order == "Attack") continue;
                if (u.order != "Raid") continue;
                MatchUnit target = null; int best = BombardCells2 + 1;
                foreach (var b in s.buildings)
                {
                    if (!IsBombardTarget(s, team, b, true)) continue;
                    int d = Dist2(u, b);
                    if (d < best || (d == best && b.id < target.id)) { best = d; target = b; }
                }
                if (target != null) FirstMatchSimulation.Issue(s, team, u.id, "Attack", 0, 0, target.id);
            }
        }

        static int Dist2(MatchUnit a, MatchUnit b) => (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y);
    }
}
