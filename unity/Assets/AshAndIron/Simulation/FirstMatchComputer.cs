using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-135 (D-133-06, D-133-03): the skirmish computer, Phaser server/computer.ts think() with progression off, ported for the
    // kinds Unity has. FirstMatchSimulation.ThinkComputer hands over here when
    // RulesetOf(s) == Skirmish; first-land keeps the AI-009 script byte for byte. Order as Phaser: workers, build, gather,
    // train, maneuver. Every write is to a computer-seat entity.
    // Checkpoint (Phaser ComputerCheckpoint, D-135-02, no save-format change): the computer Hall's `work` is nextAssault
    // (0 = the plan's first wave, so tick 0 and older saves read right) and its `cargo` the recruit count; the attacking set
    // is the units on order "Raid" (a wave is never retasked). The play style (AI-136) is in FirstMatchComputerStyle.cs.
    public static partial class FirstMatchComputer
    {
        public readonly struct Plan
        {
            public readonly int Workers, FirstWaveTick, IntervalTicks, Guard, Wave, QueueDepth, FarmSlack, MarginPercent, HoldTicks; public readonly bool AdvancedEconomy;
            // AI-373: the escalation columns. Target = worker target once the first wave is due (Workers stays the opening count); Waves = the wave size by wave number
            // (the last entry repeats); Second / Third = the tick the second / third production building may be started.
            public readonly int Target, Second, Third, Wave2, Wave3, Wave4;
            public readonly int Rest; // AI-390: ticks added to IntervalTicks between waves. Separate so the exported (and Quantum-generated) intervalTicks stays unchanged.
            public Plan(int workers, int first, int interval, int guard, int wave, int depth, int farmSlack, bool advanced, int margin, int hold, int target, int wave2, int wave3, int wave4, int second, int third, int rest = 0, int homeCap = int.MaxValue)
            { Workers = workers; FirstWaveTick = first; IntervalTicks = interval; Guard = guard; Wave = wave; QueueDepth = depth; FarmSlack = farmSlack; AdvancedEconomy = advanced; MarginPercent = margin; HoldTicks = hold; Target = target; Wave2 = wave2; Wave3 = wave3; Wave4 = wave4; Second = second; Third = third; Rest = rest; HomeCap = homeCap; }
            // AI-404: the standing army. No new soldier is ordered while the fighters at home (every one not on a Raid) plus those in production number at least
            // HomeCap; losses and a departed wave are replaced. int.MaxValue = no cap (Normal, Hard). Not exported, like Rest.
            public readonly int HomeCap;
            public int WaveSize(int index) => index <= 0 ? Wave : index == 1 ? Wave2 : index == 2 ? Wave3 : Wave4;
            public int WaveCap => Wave4;
        }
        // computer.ts:12-16 in ticks (20 Hz), plus :205 queue depth and :246 farm slack; cadence stays FirstMatchDifficulty.ThinkTicks (40 / 20 / 20, the same values).
        // AI-390: Easy is winnable for a new player: a wave of 5 at most every 2000 ticks (760 + 1240), 4 workers, and a wave that has left is never reinforced.
        public static readonly Plan Easy = new Plan(4, 2100, 760, 3, 5, 1, 1, false, 200, 3600, 4, 5, 5, 5, 8400, int.MaxValue, 1240, 10),
            Normal = new Plan(4, 1500, 560, 3, 7, 1, 1, true, 150, 2400, 9, 9, 11, 13, 4800, int.MaxValue),
            Hard = new Plan(5, 1160, 480, 4, 10, 2, 3, true, 120, 1800, 13, 12, 15, 18, 3600, 8400); // AI-373: workers 6 / 10 / 14 with the tier bonus; wave sizes grow, caps 10 / 13 / 18 (AI-390: Easy 4 workers, flat 5)
        // AI-350: wave strength. A wave leaves when its HP x damage sum beats the defence the computer sees by MarginPercent (Easy 200, Normal 150,
        // Hard 120), or HoldTicks after the wave was due (the timer fallback; the table above only changed by these two columns).
        public static Plan Of(MatchState s)
        {
            var d = s?.seats?.difficulty;
            var p = Styled(d == MatchSetup.Easy ? Easy : d == MatchSetup.Hard ? Hard : Normal, StyleOf(s), d);
            if (Before) p = Opening(p);
            var mission = FirstMatchMissions.Enemy(s);
            if (mission == null) return p;
            int size = mission.waveSize, interval = mission.waveIntervalTicks;
            return new Plan(p.Workers, mission.firstWaveTick < 0 ? p.FirstWaveTick : mission.firstWaveTick,
                interval > 0 ? interval : p.IntervalTicks, size > 0 ? 0 : p.Guard, size > 0 ? size : p.Wave,
                p.QueueDepth, p.FarmSlack, p.AdvancedEconomy, p.MarginPercent, p.HoldTicks, p.Target,
                size > 0 ? size : p.Wave2, size > 0 ? size : p.Wave3, size > 0 ? size : p.Wave4,
                p.Second, p.Third, interval > 0 ? 0 : p.Rest, size > 0 ? Math.Max(size, p.HomeCap) : p.HomeCap);
        }

        static bool Allows(string[] list, string kind) => list == null || Array.IndexOf(list, kind) >= 0;
        static bool UsesBuilding(MatchState s, MatchUnit b) => Allows(FirstMatchMissions.Enemy(s)?.buildings, b.kind);
        static bool CanBuild(MatchState s, string kind)
        {
            var mission = FirstMatchMissions.Enemy(s);
            return Allows(mission?.buildings, kind) && (mission?.rebuild != false || s.mission.lostEnemyBuildings?.Contains(kind) != true);
        }

        static bool CanTrain(MatchState s, string kind) => Allows(FirstMatchMissions.Enemy(s)?.units, kind);
        static bool Train(MatchState s, MatchUnit producer, string kind) => UsesBuilding(s, producer) && CanTrain(s, kind) &&
            FirstMatchTroops.Train(s, producer.team, producer.id, kind, out _) == "";

        static bool HasAllowedRecruit(MatchState s, string race, MatchUnit producer) =>
            FirstMatchMissions.Enemy(s)?.units == null ||
            TrainedAt(race, producer).Exists(role => CanTrain(s, FirstMatchRaces.Kind(race, role)));

        static bool Recruit(MatchState s, string race, MatchUnit producer, Role role, Role fallback)
        {
            string kind = FirstMatchRaces.Kind(race, role), other = FirstMatchRaces.Kind(race, fallback);
            if (CanTrain(s, kind) || CanTrain(s, other))
                return Train(s, producer, kind) || (role != fallback && Train(s, producer, other));
            foreach (var candidate in TrainedAt(race, producer))
                if (CanTrain(s, FirstMatchRaces.Kind(race, candidate)))
                    return Train(s, producer, FirstMatchRaces.Kind(race, candidate));
            return false;
        }
        // AI-373: the plan as it was before the escalation (no worker growth, no extra production, one wave size). Fixture-only A/B switch for the before/after
        // measurement: never set by the game, never saved or hashed; a fixture toggles it around a run and restores it.
        // det-ok: fixture-only switch, false in every real match.
        public static bool Before;
        static Plan Opening(Plan p) => new Plan(p.Workers, p.FirstWaveTick, p.IntervalTicks, p.Guard, p.Wave, p.QueueDepth, p.FarmSlack, p.AdvancedEconomy, p.MarginPercent, p.HoldTicks, p.Workers, p.Wave, p.Wave, p.Wave, int.MaxValue, int.MaxValue, p.Rest, p.HomeCap);

        public const int AdvancedEconomyTick = 4000, HomeDefenseCells = 7, HomeSkipCells = 3;
        // det-ok: Fixed opening resource assignments, read by index.
        static readonly int[] Assignments = { 0, 1, 2, 0 }, ExtraAssignments = { 0, 1, 0, 2, 0, 1 }; // AI-373: workers past the fourth split gold 3 : wood 2 : stone 1 // computer.ts:11 gold, wood, stone, gold; the rest gold
        // det-ok: Fixed recruitment mixes. The planner reads the arrays in their declared order.
        static readonly Role[] BarracksMix = { Role.Blade, Role.Blade, Role.Polearm }, EasyBarracksMix = { Role.Blade }, /* AI-503: guards got stronger against close troops; without them Easy stays as easy as it was (a late attack wins 17 of 20, 10 of 20 with them) */ RangeMix = { Role.Ranged, Role.Ranged, Role.Marksman }, EasyRangeMix = { Role.Ranged, Role.Ranged, Role.Ranged }, EliteMix = { Role.Heavy }; // computer.ts:32-33; AI-192: the Marksman (Crossbowman / Axe Thrower) takes the third Range slot on Normal and Hard (D-192-01: Easy keeps Archers only); :33 elite heavy
        // AI-187 (computer.ts:27, :257): the Elite building (Stables / Ogre Den) closes both orders, at offset (3, -2), once the match
        // reaches 90 s (Human and Orc) and the hall is at tier 3; one at a time like every other kind.
        // AI-192 (D-192-02, no Phaser counterpart: computer.ts never builds a Settlement): after the Range, Normal and Hard place one Settlement
        // beside a deposit a gathering worker hauls from at least SettlementHaulCells from its nearest drop-off (in practice a finite-stock
        // home deposit ran dry and Choose moved the workers on). Offsets are unused for it (SettlementSites).
        // det-ok: Fixed classic construction order and offsets.
        static readonly (Role role, int ox, int oy)[] BuildOrder = { (Role.Barracks, 6, 2), (Role.Farm, 4, 4), (Role.Range, 6, -3), (Role.Settlement, 0, 0), (Role.Elite, 3, -2) }; // computer.ts:21-28, :247-258
        // AI-130i (computer.ts:247-256 with progression on): Barracks, Blacksmith, Farm, Range, tower; each gated by its hall tier.
        // det-ok: Fixed tiered construction order and offsets.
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
            FirstMatchComputerMemory.Record(s, team); // AI-353c: write what the computer sees now into its last-seen memory
            var workers = s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchSimulation.IsWorker(u) && !FirstMatchMissions.ScriptedEnemy(s, u)); workers.Sort((a, b) => a.id.CompareTo(b.id));
            int tier = FirstMatchProgression.HallLevel(s, team); // 3 while tiers are off, so the off path is the AI-135 one byte for byte
            bool later = Later(race); // AI-161f: Dwarf, Elf and Undead use their own economy, production and ability rules.
            if (!later) EnsureMark(hall, s.settings.map);
            var style = StyleOf(s); // AI-136
            int target = plan.Workers + ((later && race == FirstMatchRaces.Undead) || (plan.AdvancedEconomy && tier == FirstMatchProgression.MaxHallLevel && s.tick >= AdvancedEconomyTick) ? 1 : 0); // computer.ts:132
            if (style == ComputerStrategy.Expansion || WaveIndex(hall) >= 2 || s.tick >= plan.FirstWaveTick + plan.HoldTicks) target = Math.Max(target, plan.Target + (target - plan.Workers)); // AI-373: the economy grows once the second wave has left (or the first is a hold overdue), so growth never starves the opening army (the bonus worker stays on top)
            if (workers.Count < target && hall.queued <= 0) Train(s, hall, FirstMatchRaces.Kind(race, Role.Worker));
            // AI-130i (computer.ts:137-140, 174-180, 190): with tiers on the computer orders the hall upgrade as soon as the next
            // level's buildings stand, and saves for it (no army, no research) until it is paid; then Weapons L1 and Armor L1.
            bool saving = UsesBuilding(s, hall) && FirstMatchProgression.Enabled(s) && FirstMatchProgression.HallUpgrade(s, team) is var up && up.Next > 0 && !up.Upgrading && Array.TrueForAll(up.Requirements, r => r.Ready);
            if (saving) FirstMatchProgression.UpgradeHall(s, team, out _);
            if (workers.Count >= 4) Build(s, terrain, workers, race, plan);
            Mend(s, hall, workers); // AI-445
            if (later) Scout(s, terrain, hall, race, workers.Count);
            for (int i = 0; i < workers.Count; i++)
            {
                var w = workers[i]; int r = i < Assignments.Length ? Assignments[i] : ExtraAssignments[(i - Assignments.Length) % ExtraAssignments.Length];
                if (w.order == "Build" || w.order == FirstMatchSimulation.RepairOrder || (w.order == "Gather" && w.resource == r)) continue;
                FirstMatchSimulation.Issue(s, team, w.id, "Gather", r, 0, 0);
            }
            var army = s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchSimulation.IsCombat(u) && !FirstMatchMissions.ScriptedEnemy(s, u)); army.Sort((a, b) => a.id.CompareTo(b.id));
            if (FirstMatchProgression.Enabled(s) && !saving) Research(s, team);
            if (later && race == FirstMatchRaces.Dwarf) Fortress(s, team);
            // AI-264 (computer.ts:187-189): the counter strategy changes only the classic hero kind.
            // Train still checks population, resources, progression and live or queued heroes.
            if (army.Count >= HeroArmy && !HomeCovered(s, army, plan) && workers.Count >= 4 && hall.queued <= 0 && !FirstMatchTroops.HasHero(s, team))
            {
                Role hero = HeroRole(s);
                string kind = FirstMatchRaces.Kind(race, hero);
                // AI-404: a capped (Easy) computer never saves up for a hero: the match's starting gold must pay for one. Its gold used to go to soldiers,
                // so on the default start it had none; with the cap it banks gold, and a hero bought from that makes late attacks lose.
                // Keep the existing purchase timing for autonomous opponents. Their ordinary Train command still allows buyback.
                if (FirstMatchProgression.HallLevel(s, team) >= FirstMatchProgression.MaxHallLevel &&
                    (plan.HomeCap == int.MaxValue || FirstMatchSettings.StartBank(s.settings)[0] >= FirstMatchRaces.GoldCost(kind)))
                    Train(s, hall, kind);
            }
            if (!saving && !HomeCovered(s, army, plan)) { if (later) TrainRaceArmy(s, hall, army, race, plan); else TrainArmy(s, hall, army, race, plan); }
            if (later) { Cast(s, army); Escort(s, army); }
            else CastClassicHero(s, army);
            Bombard(s, terrain, hall, army, s.seats?.difficulty == MatchSetup.Easy);
            ScoutStep(s, hall, army); // AI-353e
            Maneuver(s, terrain, hall, army, plan);
        }

        // AI-304: the computer's own worker rules (a player's workers stay idle). A builder returns to Gather with the resource it had.
        public static void WorkerBuilt(MatchUnit u) => u.order = "Gather";

        // A new computer worker starts on the resource with the fewest of its workers on Gather (ties: nearer deposit, then lower site id);
        // Think gives it its assigned resource at the next think.
        public static void WorkerSpawned(MatchState s, MatchUnit u)
        {
            int best = -1, bestCount = 0, bestDist = 0, bestSite = 0;
            for (int r = 0; r < 3; r++)
            {
                int count = 0; foreach (var w in s.units) if (w != u && w.team == u.team && w.hp > 0 && w.order == "Gather" && w.resource == r && FirstMatchSimulation.IsWorker(w)) count++;
                FirstMatchSimulation.DepositFor(s, u.team, r, out int gx, out int gy);
                u.resource = r;
                if (FirstMatchDeposits.Limited(s, r) && !FirstMatchDeposits.Choose(s, u, out gx, out gy)) continue;
                int d = (u.x - gx) * (u.x - gx) + (u.y - gy) * (u.y - gy), site = FirstMatchDeposits.Key(gx, gy);
                if (best < 0 || count < bestCount || (count == bestCount && (d < bestDist || (d == bestDist && site < bestSite)))) { best = r; bestCount = count; bestDist = d; bestSite = site; }
            }
            u.resource = 0; if (best < 0) return;
            u.order = "Gather"; u.resource = best; u.work = 0; u.cooldown = 0;
        }

        // computer.ts:174-180: an idle completed Blacksmith starts Weapons, else Armor, level 1 only, when affordable.
        static void Research(MatchState s, int team)
        {
            var smith = s.buildings.Find(b => b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Smithy && UsesBuilding(s, b) && FirstMatchProgression.ResearchQueue(s, team).Length == 0);
            if (smith == null) return;
            foreach (var line in new[] { FirstMatchProgression.Weapons, FirstMatchProgression.Armor })
                if (FirstMatchProgression.Level(s, team, line) == 0 && FirstMatchProgression.StartResearch(s, team, smith.id, line, out _) == "") return;
        }

        // computer.ts:237-270: one structure at a time by the newest worker; a blocked site is skipped unpaid (retried next think).
        static void Build(MatchState s, MapTerrain terrain, List<MatchUnit> workers, string race, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var builder = workers[workers.Count - 1];
            if (builder.order == "Build") return;
            var unfinished = s.buildings.Find(b => b.team == team && b.hp > 0 && b.order == "Building" && UsesBuilding(s, b));
            if (unfinished != null && Fortifies(s) && workers.Exists(w => w.order == "Build" && w.work == unfinished.id)) return; // AI-445: the defence builder is at work
            if (unfinished != null) { builder.order = "Build"; builder.work = unfinished.id; return; }
            int limit = FirstMatchSimulation.PopulationLimit(s, team);
            bool needsFarm = limit - s.used[team] - s.reserved[team] <= plan.FarmSlack && limit < FirstMatchSettings.Cap(s);
            int fx = 0, fy = 0; bool settle = plan.AdvancedEconomy && !s.buildings.Exists(b => b.team == team && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == Role.Settlement) && FarDeposit(s, out fx, out fy); // AI-192
            bool later = Later(race), waiting = false;
            var own = Hall(s); bool walled = Standing(s, Role.Wall) > 0;
            if (!needsFarm && TowersFirst(s, terrain, own, workers, race)) return; // AI-136: Defensive
            foreach (var (role, ox, oy, count, start) in StyledOrder(s, later ? RaceOrder(s, race, plan) : FirstMatchProgression.Enabled(s) ? Classic(TierOrder, plan) : Classic(BuildOrder, plan)))
            {
                if (!CanBuild(s, FirstMatchRaces.Kind(race, role))) continue;
                if (FirstMatchProgression.BuildError(s, team, FirstMatchRaces.Kind(race, role)) != "") continue; // AI-130i: tier gate
                if (s.tick < start || (!later && role == Role.Elite && s.tick < EliteTick)) continue; // AI-187; AI-161f: the race order carries its own start tick
                bool needed = role == Role.Farm ? needsFarm : role == Role.Settlement ? settle : s.buildings.FindAll(b => b.team == team && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role).Count < count;
                string kind = FirstMatchRaces.Kind(race, role); int wood = FirstMatchTroops.BuildWood(kind), stone = FirstMatchTroops.BuildStone(kind);
                if (!needed) continue;
                if (s.bank[team * 3 + 1] < wood || s.bank[team * 3 + 2] < stone) { waiting = true; continue; }
                foreach (var c in role == Role.Settlement ? SettlementSites(s, fx, fy) : terrain.BuildSites(team, ox, oy))
                {
                    if (!SiteFree(s, kind, c.x, c.y) || FirstMatchTerrain.Distance(s, builder.x, builder.y, c.x, c.y) < 0) continue;
                    if (walled && !KeepsOpen(s, terrain, c.x, c.y)) continue; // AI-445: with walls up, no later building may close the way
                    s.bank[team * 3 + 1] -= wood; s.bank[team * 3 + 2] -= stone;
                    var b = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = c.x, y = c.y, hp = FirstMatchTroops.FoundationHp(kind), order = "Building" };
                    s.buildings.Add(b); builder.order = "Build"; builder.work = b.id; return;
                }
            }
            if (!waiting && own != null) Fortify(s, terrain, own, workers, race); // AI-445
        }

        static IEnumerable<(Role, int, int, int, int)> Classic((Role role, int ox, int oy)[] order, Plan plan)
        {
            foreach (var (r, x, y) in order) yield return (r, x, y, 1, 0);
            foreach (var e in Extra(plan, 1)) yield return e;
        }

        // AI-373: the second (and on Hard the third) production building, last in the order so the opening is unchanged; the race's own Barracks at the usual offset.
        static IEnumerable<(Role, int, int, int, int)> Extra(Plan plan, int have)
        {
            yield return (Role.Barracks, 6, 2, have + 1, plan.Second);
            if (plan.Third != int.MaxValue) yield return (Role.Barracks, 6, 2, have + 2, plan.Third);
        }

        // ---- AI-161f: the Dwarf, Elf and Undead computer (Phaser computer.ts race branches :132, :144, :181-185, :192-198, :203-234, :247-258) ----
        public static bool Later(string race) => race != FirstMatchRaces.Human && race != FirstMatchRaces.Orc;
        public const int DwarfEliteTick = 1000, ElfEliteTick = 1300, SecondCryptTick = 600, UndeadSmithyTick = 1100, SmithyTick = 2000, CastReachPx = 144, UndeadSecondSupportArmy = 14;

        // computer.ts:247-258 (desired) for a later race: (role, offset, how many must stand or rise, first tick). Phaser's generic second
        // `tower` entry is kept (the Human / Orc off path left it out for AI-135); the AI-192 Settlement follows the Range as for Human / Orc.
        static IEnumerable<(Role, int, int, int, int)> RaceOrder(MatchState s, string race, Plan plan)
        {
            bool dwarf = race == FirstMatchRaces.Dwarf, undead = race == FirstMatchRaces.Undead;
            yield return (Role.Barracks, 6, 2, 1, 0);
            if (FirstMatchProgression.Enabled(s)) yield return (Role.Smithy, 2, 5, 1, 0);
            yield return (Role.Farm, 4, 4, 1, 0);
            if (dwarf) yield return (Role.Tower, 8, 0, 1, 0);                       // :252 Tower first
            if (undead) yield return (Role.Barracks, 6, 2, 2, SecondCryptTick);    // :253 a second Crypt at 30 s
            yield return (Role.Range, 6, -3, 1, 0);
            yield return (Role.Settlement, 0, 0, 1, 0);
            yield return (Role.Tower, 8, 0, 1, 0);
            yield return (Role.Elite, 3, -2, 1, dwarf ? DwarfEliteTick : race == FirstMatchRaces.Elf ? ElfEliteTick : EliteTick); // :257
            if (undead || plan.AdvancedEconomy) yield return (Role.Smithy, 2, 5, 1, undead ? UndeadSmithyTick : SmithyTick); // :258 (Easy is the plan without advanced economy)
            // AI-373: the Undead already own two Crypts at 30 s, so only their Hard third is new.
            if (undead) { if (plan.Third != int.MaxValue) yield return (Role.Barracks, 6, 2, 3, plan.Third); }
            else foreach (var e in Extra(plan, 1)) yield return e;
        }

        // computer.ts:141-145: an Elf computer with 4 workers and an idle Hall trains one Scout; an idle later-race Scout walks to the enemy start
        // (Unity's Explore reads the player's fog only, so the computer scout takes the public start cell instead of Phaser's explore).
        static void Scout(MatchState s, MapTerrain terrain, MatchUnit hall, string race, int workers)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var scout = s.units.Find(u => u.team == team && u.hp > 0 && FirstMatchScout.IsScout(u) && !FirstMatchMissions.ScriptedEnemy(s, u));
            if (scout != null && scout.order == "Idle") { terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by); if (scout.x != bx || scout.y != by) FirstMatchSimulation.Issue(s, team, scout.id, "Move", bx, by, 0); }
            if (race == FirstMatchRaces.Elf && scout == null && hall.queued <= 0 && workers >= 4 && UsesBuilding(s, hall) &&
                CanTrain(s, FirstMatchRaces.Kind(race, Role.Scout))) FirstMatchScout.Train(s, team);
        }

        // computer.ts:181-185: a Dwarf computer starts Fortress Engineering at a finished Foundry when it can pay (with or without tiers).
        static void Fortress(MatchState s, int team)
        {
            if (FirstMatchProgression.FortressDone(s, team)) return;
            var foundry = s.buildings.Find(b => b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Elite);
            if (foundry != null && UsesBuilding(s, foundry) && !Array.Exists(FirstMatchProgression.ResearchQueue(s, team), j => j.kind == FirstMatchProgression.Fortress)) FirstMatchProgression.StartResearch(s, team, foundry.id, FirstMatchProgression.Fortress, out _);
        }

        // det-ok: Fixed army role preference order, read-only after initialization.
        static readonly Role[] ArmyRoles = { Role.Blade, Role.Polearm, Role.Ranged, Role.Marksman, Role.Heavy, Role.Support, Role.Siege };
        // det-ok: Fixed Undead recruitment mix, read-only after initialization.
        static readonly Role[] CryptMix = { Role.Blade, Role.Ranged, Role.Blade, Role.Ranged, Role.Polearm }; // computer.ts:224

        // Phaser trainedAt(building, race) in its production order (race-rules.ts:15-29: Elf elite heavy, support, siege; Undead barracks blade,
        // polearm, ranged): the army roles whose row names this building's role as producer.
        static List<Role> TrainedAt(string race, MatchUnit b)
        {
            var list = new List<Role>(); var at = FirstMatchRaces.RoleOf(b.kind);
            foreach (var r in race == FirstMatchRaces.Elf && at == Role.Elite ? new[] { Role.Heavy, Role.Support, Role.Siege } : ArmyRoles)
            { var row = FirstMatchRaces.Of(FirstMatchRaces.Kind(race, r)); if (row != null && row.Producer != null && row.Producer == at) list.Add(r); }
            return list;
        }

        static int Count(List<MatchUnit> army, Role role) => army.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == role).Count;

        // computer.ts:203-234 for a later race. Producers are every finished building that trains an army role (the Undead Dark Sanctum trains
        // the Necromancer, the Elf Dawn Sanctuary the Druid). Priority: support (Elf one, Undead one then two from an army of 14), siege
        // (Dwarf always one; two seen towers two), Range while ranged * (Elf 2, else 3 or the Hard counter 4) < army, the Elite heavy from 8,
        // then the Undead Crypt order blade, ranged, blade, ranged, polearm, then any Barracks. A second open Crypt alternates skeleton / archer.
        // The army count adds the support units (Phaser army is every non-worker unit; Unity IsCombat leaves Support out).
        static void TrainRaceArmy(MatchState s, MatchUnit hall, List<MatchUnit> combat, string race, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var open = s.buildings.FindAll(b => b.team == team && b.hp > 0 && b.order == "Ready" && b.queued < plan.QueueDepth && FirstMatchRaces.RoleOf(b.kind) != Role.Port && UsesBuilding(s, b) && TrainedAt(race, b).Count > 0 && HasAllowedRecruit(s, race, b));
            if (open.Count == 0) return;
            var army = new List<MatchUnit>(combat); army.AddRange(s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Support && !FirstMatchMissions.ScriptedEnemy(s, u)));
            bool elf = race == FirstMatchRaces.Elf, undead = race == FirstMatchRaces.Undead, dwarf = race == FirstMatchRaces.Dwarf;
            int ranged = Count(army, Role.Ranged) + Count(army, Role.Marksman);
            bool heavySeen = WatchesHeavies(s) && s.units.Exists(e => e.team != team && e.hp > 0 && FirstMatchRaces.RoleOf(e.kind) == Role.Heavy && FirstMatchSimulation.TeamSees(s, team, e));
            int towers = SeenTowers(s, team, false);
            MatchUnit support = (elf || undead) && Count(army, Role.Support) < (undead && army.Count >= UndeadSecondSupportArmy ? 2 : 1) ? open.Find(b => TrainedAt(race, b).Contains(Role.Support)) : null;
            MatchUnit mortar = (dwarf || towers >= SiegeTowers) && Count(army, Role.Siege) < (towers >= SiegeTowers ? SiegeCap : 1) ? open.Find(b => TrainedAt(race, b).Contains(Role.Siege)) : null;
            MatchUnit range = WantsRanged(s, ranged, army.Count, elf ? 2 : heavySeen ? 4 : 3) ? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Range) : null;
            MatchUnit elite = army.Count >= EliteArmy && Count(army, Role.Heavy) == 0 ? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Elite) : null;
            MatchUnit crypt = undead ? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Barracks) : null;
            var at = support ?? mortar ?? range ?? elite ?? crypt ?? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Barracks) ?? open[0];
            var choices = at == crypt ? new List<Role>(StyleOf(s) == ComputerStrategy.Counter ? CounterCryptMix : CryptMix) : TrainedAt(race, at);
            var role = at == support ? Role.Support : at == mortar ? Role.Siege : heavySeen && FirstMatchRaces.RoleOf(at.kind) == Role.Barracks ? Role.Polearm : choices[Math.Max(0, hall.cargo) % choices.Count];
            if (Recruit(s, race, at, role, choices[0])) hall.cargo = Math.Max(0, hall.cargo) + 1;
            if (!undead) return;
            var other = open.Find(b => b != at && FirstMatchRaces.RoleOf(b.kind) == Role.Barracks && b.queued < plan.QueueDepth);
            if (other != null && Train(s, other, FirstMatchRaces.Kind(race, hall.cargo % 2 != 0 ? Role.Blade : Role.Ranged))) hall.cargo = Math.Max(0, hall.cargo) + 1;
        }

        // AI-228: a Vanguard uses normal melee reach. A Pathfinder waits until Arrow Storm can hit at least three enemies.
        static void CastClassicHero(MatchState s, List<MatchUnit> army)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            UseKit(s); // AI-486
            if (FirstMatchHeroes.CooldownLeft(s, team) != 0) return;
            var hero = army.Find(u => FirstMatchRaces.IsHero(u.kind));
            if (hero == null) return;

            var role = FirstMatchRaces.RoleOf(hero.kind);
            bool shouldCast = role == Role.Vanguard
                ? FirstMatchSimulation.AutoTarget(s, hero) != null
                : role == Role.Pathfinder && HasArrowStormClump(s, hero);
            if (shouldCast)
                FirstMatchCommands.Apply(s, new MatchCommand(team, s.tick, MatchCommandKind.HeroCast, new[] { hero.id }, hero.x, hero.y));
        }

        static bool HasArrowStormClump(MatchState s, MatchUnit hero)
        {
            int targets = 0;
            foreach (var enemy in s.units)
                if (FirstMatchHeroes.IsArrowStormTarget(s, hero, enemy) && ++targets == 3) return true;
            return false;
        }

        // computer.ts:192-198: every ready unit or hero ability is cast when a seen enemy is within max(radius, 144) px, a Support's always
        // (Mend with nobody wounded and Raise without a corpse refuse with no cooldown spent, so they wait for a wounded ally or a corpse).
        static void Cast(MatchState s, List<MatchUnit> combat)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var casters = new List<MatchUnit>(combat); casters.AddRange(s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Support && !FirstMatchMissions.ScriptedEnemy(s, u)));
            foreach (var u in casters)
            {
                var a = FirstMatchAbilities.Of(u.kind); if (a == null || FirstMatchAbilities.ReadyAt(s, u) > s.tick) continue;
                long reach = Math.Max(a.Radius, CastReachPx); bool near = FirstMatchRaces.RoleOf(u.kind) == Role.Support;
                foreach (var list in new[] { s.units, s.buildings })
                foreach (var e in list) if (!near && e.team != team && e.hp > 0 && FirstMatchSimulation.TeamSees(s, team, e) && FirstMatchAbilities.Px2(u, e) <= reach * reach) near = true;
                if (near) FirstMatchAbilities.TryCast(s, team, u.id, out _);
            }
        }

        // Phaser sends the Support with the army (Druid, Necromancer are in `army`); Unity's Support cannot take Raid or Advance, so an idle or
        // moving Support walks to the lowest-id raider's cell when that is more than 2 cells away (Mend and Raise need the fight within 112 / 125 px).
        static void Escort(MatchState s, List<MatchUnit> combat)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var lead = combat.Find(u => u.order == "Raid"); if (lead == null) return;
            foreach (var u in s.units)
                if (u.team == team && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Support && (u.order == "Idle" || u.order == "Move") && Dist2(u, lead) > 4 && !FirstMatchMissions.ScriptedEnemy(s, u))
                    FirstMatchSimulation.Issue(s, team, u.id, "Move", lead.x, lead.y, 0);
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
        static List<Cell> SettlementSites(MatchState s, int fx, int fy)
        {
            var keys = new List<long>();
            for (int y = fy - SettlementMaxCells; y <= fy + SettlementMaxCells; y++)
            for (int x = fx - SettlementMaxCells; x <= fx + SettlementMaxCells; x++)
            {
                int d = (x - fx) * (x - fx) + (y - fy) * (y - fy);
                if (x < 0 || y < 0 || d < SettlementMinCells * SettlementMinCells || d > SettlementMaxCells * SettlementMaxCells) continue;
                keys.Add(((long)d << 40) | ((long)y << 20) | (long)x);
            }
            keys.Sort(); var cells = new List<Cell>(keys.Count);
            foreach (var k in keys) cells.Add(new Cell((int)(k & 0xFFFFF), (int)((k >> 20) & 0xFFFFF)));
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
                (FirstMatchRaces.RoleOf(b.kind) == Role.Barracks || FirstMatchRaces.RoleOf(b.kind) == Role.Range || FirstMatchRaces.RoleOf(b.kind) == Role.Elite) &&
                UsesBuilding(s, b) && HasAllowedRecruit(s, race, b));
            if (open.Count == 0) return;
            int ranged = army.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Ranged || FirstMatchRaces.RoleOf(u.kind) == Role.Marksman).Count; // computer.ts:206 (AI-192: the Marksman counts)
            bool heavySeen = WatchesHeavies(s) && s.units.Exists(e => e.team != team && e.hp > 0 && FirstMatchRaces.RoleOf(e.kind) == Role.Heavy && FirstMatchSimulation.TeamSees(s, team, e));
            var elite = open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Elite);
            MatchUnit mortar = elite != null && SeenTowers(s, team, false) >= SiegeTowers && army.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege).Count < SiegeCap ? elite : null;
            MatchUnit at = mortar ?? (WantsRanged(s, ranged, army.Count, heavySeen ? 4 : 3) ? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Range) : null);
            at = at ?? (army.Count >= EliteArmy && !army.Exists(u => FirstMatchRaces.RoleOf(u.kind) == Role.Heavy) ? elite : null);
            at = at ?? open.Find(b => FirstMatchRaces.RoleOf(b.kind) == Role.Barracks) ?? open[0];
            var mix = FirstMatchRaces.RoleOf(at.kind) == Role.Range ? (plan.AdvancedEconomy ? RangeMix : EasyRangeMix) : FirstMatchRaces.RoleOf(at.kind) == Role.Elite ? EliteMix : plan.AdvancedEconomy ? BarracksMix : EasyBarracksMix;
            var role = at == mortar ? Role.Siege : heavySeen && mix == BarracksMix ? Role.Polearm : mix[Math.Max(0, hall.cargo) % mix.Length];
            if (Recruit(s, race, at, role, mix[0])) hall.cargo = Math.Max(0, hall.cargo) + 1;
        }

        // AI-404: fighters at home plus those already ordered: every building queue and a hero queued at the Hall (queued workers do not count).
        static bool HomeCovered(MatchState s, List<MatchUnit> army, Plan plan)
        {
            if (plan.HomeCap == int.MaxValue) return false;
            const int team = FirstMatchRaces.ComputerTeam;
            int n = army.FindAll(u => u.order != "Raid").Count;
            foreach (var b in s.buildings) if (b.team == team && b.hp > 0 && b.queued > 0) n += b.queued;
            var hall = Hall(s); int slot = hall == null ? 0 : FirstMatchTroops.HeroSlot(hall);
            if (slot > 0 && slot <= hall.queued) n++;
            return n >= plan.HomeCap;
        }

        // computer.ts:319-360: idle reserves answer a seen intruder within 7 cells (and no wave leaves then); otherwise a wave of
        // min(wave, reserve - guard) departs once reserve >= guard + 4 and the assault time has come.
        static void Maneuver(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> army, Plan plan)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            var mission = FirstMatchMissions.Enemy(s);
            bool fixedSize = mission != null && mission.waveSize > 0;
            var reserve = army.FindAll(u => !OnWave(u)); // AI-187: a bombarding engine is on the wave
            if (s.computerMemory != null && s.computerMemory.scoutId != 0) reserve.RemoveAll(u => u.id == s.computerMemory.scoutId); // AI-353e: the scout is out on its own errand
            bool grouped = s.seats?.difficulty != MatchSetup.Easy;
            int due = NextAssault(s);
            bool overdue = s.tick >= due + plan.HoldTicks;
            Retreat(s, hall, army, grouped && overdue);
            MatchUnit intruder = Intruder(s, hall);
            if (intruder != null)
            {
                StrikeBack(s, hall); // AI-136: Counter
                foreach (var u in reserve) if ((u.order == "Idle" || (grouped && u.order == "Move" && Dist2(u, hall) <= HomeRecallCells * HomeRecallCells)) && Dist2(u, intruder) > HomeSkipCells * HomeSkipCells) FirstMatchSimulation.Issue(s, team, u.id, "Advance", intruder.x, intruder.y, 0);
                // AI-373: a wave still within HomeRecallCells of the Hall turns back to the intruder (a wave far out keeps going).
                foreach (var u in army) if (u.order == "Raid" && Dist2(u, hall) <= HomeRecallCells * HomeRecallCells) FirstMatchSimulation.Issue(s, team, u.id, "Advance", intruder.x, intruder.y, 0);
                CallBack(s, terrain, hall, army, reserve, intruder); // AI-445
                return;
            }
            if (mission?.attacks == false) return;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            int index = WaveIndex(hall), size = plan.WaveSize(index), guard = plan.Guard;
            if (grouped)
            {
                // Deployment starts around the Hall. Returning raiders keep their Move order until they get home.
                foreach (var u in reserve)
                {
                    if (u.order == "Idle" && Dist2(u, hall) > HomeRecallCells * HomeRecallCells &&
                        FirstMatchSimulation.TrySpawnCell(s, hall, out var rally))
                        FirstMatchSimulation.Issue(s, team, u.id, "Move", rally.x, rally.y, 0);
                }
                reserve.RemoveAll(u => Dist2(u, hall) > HomeRecallCells * HomeRecallCells || (index > 0 && u.order == "Move") || u.fightTarget != 0);
            }
            // AI-445: Hard's first wave takes all but two fighters. Later counted waves are at least as large as the one before and grow by up to three.
            if (!fixedSize && index == 0 && s.seats?.difficulty == MatchSetup.Hard) guard = HardOpeningGuard;
            if (army.Exists(u => grouped ? OnWave(u) : u.order == "Raid")) return;
            int need = index <= 1 || plan.Wave4 == plan.Wave || overdue ? 4 : (2 * size + 2) / 3;
            if (grouped && index > 0 && !overdue) need = Math.Min(size, plan.WaveSize(index - 1) + Math.Min(index, 3));
            // AI-445: Normal's second wave does not wait for the long hold: from SecondWaveHoldTicks after it was due, everyone at home leaves, seven or more.
            bool second = grouped && index == 1 && s.seats?.difficulty != MatchSetup.Hard && s.tick >= due + SecondWaveHoldTicks;
            if (second) { need = SecondWaveNeed; guard = 0; }
            if (fixedSize) need = size;
            if (s.tick < due || reserve.Count < guard + need) return;
            // From the second wave on, use a soft remembered goal if available.
            int raidWork = 0;
            if (index >= 1 && FirstMatchComputerMemory.SoftTarget(s, team, out int sx, out int sy))
            { bx = sx; by = sy; raidWork = FirstMatchSimulation.SoftRaid; }
            if (HuntsWorkers(s) && WorkerGround(s, terrain, hall, out var ground)) // AI-136: a Rush walks to the player's gold workers first
            { bx = ground.x; by = ground.y; raidWork = FirstMatchSimulation.SoftRaid; }
            // AI-187 (computer.ts:345-350): 2+ seen towers near the enemy start hold the wave until an engine is ready or the reserve
            // covers guard + wave + 2 per tower; then engines lead and the wave grows by one per tower.
            int towers = 0;
            foreach (var b in s.buildings)
                if (b.team != team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Tower && FirstMatchSimulation.TeamSees(s, team, b) &&
                    (b.x - bx) * (b.x - bx) + (b.y - by) * (b.y - by) < TowerBaseCells * TowerBaseCells) towers++;
            bool siegeReady = reserve.Exists(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege);
            if ((!grouped || !overdue) && towers >= SiegeTowers && !siegeReady && reserve.Count < guard + size + towers * 2) return;
            if (towers >= SiegeTowers) { var engines = reserve.FindAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege); reserve.RemoveAll(u => FirstMatchRaces.RoleOf(u.kind) == Role.Siege); reserve.InsertRange(0, engines); } // stable, as the JS sort
            int n = Math.Min(size + (!fixedSize && towers >= SiegeTowers ? towers : 0), reserve.Count - guard);
            long mine = 0; for (int i = 0; i < n; i++) mine += Strength(reserve[i]);
            if (!overdue && !second && mine * 100 <= SeenDefence(s, team) * plan.MarginPercent) return; // AI-350: hold until the strength beats the seen defence by the margin, or the fallback timer
            for (int i = 0; i < n; i++)
            {
                var u = reserve[i];
                if (u.order == "Defend") { u.cargo = 0; u.queued = 0; }
                u.order = "Raid"; u.fightHome = 0; u.work = raidWork; u.targetX = bx; u.targetY = by;
            }
            hall.work = s.tick + plan.IntervalTicks + plan.Rest;
            hall.movement = (int)mine;
            hall.targetX = hall.x + index + 1; // Persist the departure count once for the whole wave.
        }

        // AI-353e: when a wave is near due and the approach to the player's base is stale, one idle reserve unit (the cheapest, then the lowest id) walks a plain Move to the stalest
        // sector (from the second wave on; only when the reserve is larger than guard + the next wave, so the wave is never short) and its id goes to scoutId. It returns to the rally cell on arrival or after ScoutTimeoutTicks and is a reserve again. Never on Easy; minimum gap between scouts per difficulty.
        const int ScoutLeadTicks = 1200, ScoutTimeoutTicks = 900; // private on purpose: not exported
        static void ScoutStep(MatchState s, MatchUnit hall, List<MatchUnit> army)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            int gap = FirstMatchComputerMemory.ScoutGap(s); var m = s.computerMemory; if (gap <= 0 || WaveIndex(hall) < 1) return; // the opening wave is never scouted for (AI-009 route and timing stay)
            if (m != null && m.scoutId != 0)
            {
                var scout = army.Find(u => u.id == m.scoutId);
                if (scout == null || scout.order == "Raid") m.scoutId = 0; // lost or taken by a wave
                else if (scout.order != "Move" || s.tick - m.scoutAt >= ScoutTimeoutTicks)
                {
                    if (FirstMatchSimulation.TrySpawnCell(s, hall, out var rally)) FirstMatchSimulation.Issue(s, team, scout.id, "Move", rally.x, rally.y, 0);
                    m.scoutId = 0;
                }
                return;
            }
            if (s.tick < FirstMatchComputerMemory.StaleTicks(s) || NextAssault(s) - s.tick > ScoutLeadTicks || (m != null && m.scoutAt > 0 && s.tick - m.scoutAt < gap) || army.Exists(OnWave)) return;
            if (!FirstMatchComputerMemory.StalestApproach(s, team, out int sector, out _) || !FirstMatchComputerMemory.SectorCell(s, sector, out int x, out int y)) return;
            // Keep the overdue pair intact. The optional scout must leave at least two fighters above the guard.
            if (army.FindAll(u => !OnWave(u) && Dist2(u, hall) <= HomeRecallCells * HomeRecallCells).Count <= Of(s).Guard + 2) return;
            MatchUnit pick = null;
            foreach (var u in army) // army is sorted by id, so a strict < on the cost keeps the lowest id
            {
                if (u.order != "Idle" || FirstMatchRaces.IsHero(u.kind) || FirstMatchRaces.RoleOf(u.kind) == Role.Siege) continue;
                if (pick == null || FirstMatchRaces.GoldCost(u.kind) < FirstMatchRaces.GoldCost(pick.kind)) pick = u;
            }
            if (pick == null || FirstMatchComputerMemory.Writable(s) is not { } w) return;
            if (FirstMatchSimulation.Issue(s, team, pick.id, "Move", x, y, 0) != "") return;
            w.scoutId = pick.id; w.scoutAt = s.tick;
        }

        // AI-373: waves launched so far, as targetX - x on the computer Hall (a Hall never walks and starts with targetX = x, so older saves read the first wave). Private const: not exported.
        const int HomeRecallCells = 14, HardOpeningGuard = 2, SecondWaveHoldTicks = 700, SecondWaveNeed = 7;
        public static int WaveIndex(MatchUnit hall) => hall == null ? 0 : Math.Max(0, hall.targetX - hall.x);

        // AI-373: a seen enemy within HomeDefenseCells of the Hall or of any computer structure is an attack on the base (integer squared distances).
        static bool NearHome(MatchState s, int team, MatchUnit hall, MatchUnit e)
        {
            if (Dist2(e, hall) < HomeDefenseCells * HomeDefenseCells) return true;
            foreach (var b in s.buildings) if (b.team == team && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) != Role.Wall && Dist2(e, b) < HomeDefenseCells * HomeDefenseCells) return true;
            return false;
        }

        // AI-352: a wave whose strength fell under WaveRetreatPercent of its departure strength walks back to the rally cell as one; otherwise a
        // member under WoundedPercent of its max HP falls back alone. A plain Move (no acquire, no leash overlay), then the unit is a reserve again.
        // Reads only the computer's own units; the same for every race and difficulty.
        // The departure strength lives in the Hall's `movement` (a Hall never walks, so the field was always 0; it is already saved and hashed, so no save or hash change).
        const int WaveRetreatPercent = 33, WoundedPercent = 25; // private on purpose: public consts of this class are exported to rules-export.json
        static bool OnWave(MatchUnit u) => u.order == "Raid" || (u.order == "Attack" && FirstMatchRaces.RoleOf(u.kind) == Role.Siege);

        static void Retreat(MatchState s, MatchUnit hall, List<MatchUnit> army, bool expired)
        {
            if (hall == null) return;
            var wave = army.FindAll(OnWave);
            if (wave.Count == 0) { hall.movement = 0; return; }
            if (!FirstMatchSimulation.TrySpawnCell(s, hall, out var rally)) return;
            long now = 0; foreach (var u in wave) now += Strength(u);
            bool all = expired || (hall.movement > 0 && now * 100 < (long)hall.movement * WaveRetreatPercent);
            foreach (var u in wave)
                if (all || u.hp * 100 < FirstMatchProgression.MaxHp(s, u) * WoundedPercent)
                { u.order = "Move"; u.work = 0; u.targetX = rally.x; u.targetY = rally.y; FirstMatchSimulation.ClearHold(u); }
            if (all) hall.movement = 0;
        }

        // AI-350: HP x damage of one unit or tower; AI-353c: the defence is live sight plus the aged last-seen memory of the sectors it does not see now (no bonus, no fog cheat).
        public static long Strength(MatchUnit u) => (long)u.hp * FirstMatchRaces.Of(u.kind).Damage;
        public static long SeenDefence(MatchState s, int team) => FirstMatchComputerMemory.RememberedDefence(s, team);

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
        static void Bombard(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> army, bool legacyRejoin)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            foreach (var u in army)
            {
                if (FirstMatchRaces.RoleOf(u.kind) != Role.Siege) continue;
                var t = u.order == "Attack" ? FirstMatchSimulation.AttackTarget(s, u.work) : null;
                if (u.order == "Attack" ? t == null || t.hp <= 0 : legacyRejoin && u.order == "Idle" && Dist2(u, hall) > 4 * HomeDefenseCells * HomeDefenseCells) // the target fell (an engine that saw it fall is Idle far from home)
                { u.order = "Raid"; u.fightHome = 0; u.work = 0; u.targetX = bx; u.targetY = by; continue; }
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
