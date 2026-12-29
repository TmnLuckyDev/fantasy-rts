// AI-241 (Q-11, Q-12): the combat core of the world, a port of the strike families of FirstMatchSimulation: automatic targets (StrikeInReach / AutoTarget) through the NavCore
// TargetGrid, the Attack order, Advance and Raid acquisition, melee strikes, ranged shots and arrows in flight (FirstMatchMissiles), worker and scout retaliation, CallDefenders and the
// Defend order, the damage formula and ApproachCell. The tick advances, retaliation timers lapse, arrows land, actors commit melee hits and combat steps, then the batches resolve.
// Integer logic only; every state lives in the Frame (WorldUnit, WMissiles). Scratch (CombatGrid.cs) is rebuilt each step from the frame content.
// Visibility is owned by AI-240. Towers and walls are in StructureRules (AI-242). Research, hero and ability bonuses (AI-243..245), the Hard raider's worker preference
// (computer, AI-247), ships, stats and corpses arrive separately.
namespace Quantum
{
    using System;
    using AshAndIron.NavCore;
    using AshAndIron.QuantumData;

    public static unsafe partial class WorldSim
    {
        public const int StrikeCooldownTicks = 12, RetaliationDamage = 4, UnitsPerCell = 32, SiegeStructureRange = 211, SiegeStructureBonus = 16, SiegeUnitPenalty = 4, GhoulWorkerBonus = 5,
            DefenseCells = 8, DefenseLeashCells = 11, DefenseTicks = 80, MaxRadius = 40; // MaxRadius: above the largest table radius (30), only bounds a grid query

        static RulesTables.KindRow RowOf(Frame f, WorldUnit* u) => WorldRules.Row(f.Global->WRace[u->Team], u->Role);
        static bool IsRangedRole(int r) => r == WorldRules.Ranged || r == WorldRules.Siege || r == WorldRules.Pathfinder || r == WorldRules.Marksman || r == WorldRules.Warship; // FirstMatchTroops.IsRanged
        static bool IsUnitRole(int r) => r <= WorldRules.Scout || r == WorldRules.Siege || r == WorldRules.Heavy || r == WorldRules.Vanguard || r == WorldRules.Pathfinder || r == WorldRules.Marksman || r == WorldRules.Transport || r == WorldRules.Warship || r == WorldRules.Support; // KindRow.IsUnit
        static int PopOf(int r) => r == WorldRules.Siege || r == WorldRules.Heavy || r == WorldRules.Warship ? 2 : 1; // FirstMatchTroops.Pop

        // AI-240 hook: the oracle's TeamSees (persisted fog for a human seat, live sight for the computer seat) and TeamSeesCell.
        static bool Sees(Frame f, int team, WorldUnit* target) => WorldFog.Sees(f, team, target);
        static bool CanSee(Frame f, WorldUnit* attacker, WorldUnit* target) => attacker != null && target != null && attacker->Team != target->Team && target->Hp > 0 && Sees(f, attacker->Team, target);

        // AI-036: one reach predicate for every strike: base range plus the target radius in simulation units (32 per cell), at least one cell, compared on squared integers.
        static bool Reaches(Frame f, WorldUnit* u, int x, int y, WorldUnit* t)
        {
            int range = RowOf(f, u).BaseRange;
            if (u->Role == WorldRules.Siege && WorldRules.IsStructure(t->Role)) range = Math.Max(range, SiegeStructureRange);
            if (range <= 0) return false;
            long dx = t->X - x, dy = t->Y - y, reach = Math.Max(range + WorldProgression.RangeBonus(f, u->Team, u->Role) + AbilityRange(f, u) + RowOf(f, t).Radius, UnitsPerCell);
            return (dx * dx + dy * dy) * UnitsPerCell * UnitsPerCell <= reach * reach;
        }

        // ---- queries through the target grids -----------------------------------------------------------------------------------------------
        struct ReachFilter : ITargetFilter
        {
            public Frame F; public Actors* A; public WorldUnit* U;
            public bool Accept(in NavTarget t) { var e = A->A[t.Id]; return e->Hp > 0 && Reaches(F, U, U->X, U->Y, e) && Sees(F, U->Team, e); }
        }

        struct LiveFilter : ITargetFilter
        {
            public Frame F; public Actors* A; public int Team;
            public bool Accept(in NavTarget t) { var e = A->A[t.Id]; return e->Hp > 0 && Sees(F, Team, e); }
        }

        // The oracle's AutoTarget: the hostile entity in reach with the smallest edge separation, ties by lower id.
        static WorldUnit* AutoTarget(Frame f, Actors* a, WorldUnit* u)
        {
            int range = RowOf(f, u).BaseRange; if (u->Role == WorldRules.Siege) range = Math.Max(range, SiegeStructureRange);
            if (range <= 0) return null;
            long reach = Math.Max(range + WorldProgression.RangeBonus(f, u->Team, u->Role) + AbilityRange(f, u) + MaxRadius, UnitsPerCell), maxD2 = reach * reach / (UnitsPerCell * UnitsPerCell) + 1;
            GridQueries++;
            // AI-331 (AI-340): the shared ranking (class, separation, hp, id) over every hostile entity in reach.
            int n = GatherFoes(cs.All, u, (int)(reach / UnitsPerCell) + 1); WorldUnit* best = null;
            for (int k = 0; k < n; k++)
            {
                var e = a->A[cs.All.Item(cs.Rank[k]).Id];
                if (e->Team == u->Team || e->Hp <= 0 || !Reaches(f, u, u->X, u->Y, e) || !Sees(f, u->Team, e)) continue;
                if (Outranks(f, a, u, e, best)) best = e;
            }
            return best;
        }

        // Advance and Raid acquisition (AdvanceTarget / RaidTarget): the nearest hostile combat unit within RaidAcquireCells by squared cell distance, ties by lower id.
        static WorldUnit* NearestFoe(Frame f, Actors* a, WorldUnit* u)
        {
            GridQueries++;
            // AI-331 (AI-340): combat units inside RaidAcquireCells, best by the shared ranking.
            int n = GatherFoes(cs.Fight, u, RaidAcquireCells); WorldUnit* best = null;
            for (int k = 0; k < n; k++)
            {
                var e = a->A[cs.Fight.Item(cs.Rank[k]).Id];
                if (e->Team == u->Team || e->Hp <= 0 || D2(e->X, e->Y, u->X, u->Y) > RaidAcquireCells * RaidAcquireCells || !Sees(f, u->Team, e)) continue;
                if (!MayChase(f, u, e)) continue; // AI-454
                if (Outranks(f, a, u, e, best)) best = e;
            }
            return best;
        }

        static WorldUnit* AdvanceTarget(Frame f, Actors* a, WorldUnit* u)
        {
            var target = NearestFoe(f, a, u);
            if (target != null || IsShip(u->Role) ||
                D2(u->X, u->Y, u->TargetX, u->TargetY) > GroupSlotSteps * GroupSlotSteps) return target;

            // A formation slot can be outside melee reach of the visible Hall it surrounds.
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i];
                if (e->Team == u->Team || e->Hp <= 0 || e->Role != WorldRules.Headquarters ||
                    D2(e->X, e->Y, u->TargetX, u->TargetY) > RaidAcquireCells * RaidAcquireCells || !CanSee(f, u, e)) continue;
                if (Outranks(f, a, u, e, target)) target = e;
            }
            return target;
        }

        static WorldUnit* RaidTarget(Frame f, Actors* a, WorldUnit* u)
        {
            var t = NearestFoe(f, a, u); // AI-454: a raid is the computer's attack-move, so it has the chase limit too
            if (t == null && u->Work >= 4) // AI-027: the enemy Hall only when seen; otherwise hold
            {
                WorldUnit* hq = null;
                for (int i = 0; i < a->N && hq == null; i++) { var e = a->A[i]; if (e->Team != u->Team && e->Hp > 0 && e->Role == WorldRules.Headquarters) hq = e; }
                if (CanSee(f, u, hq)) t = hq;
            }
            return t;
        }

        // ---- the strike -----------------------------------------------------------------------------------------------------------------------
        static void StrikeInReach(Frame f, Actors* a, WorldUnit* u)
        {
            if (!WorldRules.IsCombat(u->Role) || u->Cooldown != 0) return;
            var t = AutoTarget(f, a, u); if (t != null) Strike(f, a, u, t);
        }

        static void Strike(Frame f, Actors* a, WorldUnit* u, WorldUnit* b)
        {
            if (IsRangedRole(u->Role) && Covered(f, a, b)) return; // AI-331 (AI-341): the arrows in flight already kill it; keep the shot (no cooldown spent)
            WorldFog.Reveal(f, u); // AI-240: a ranged ambusher is exposed when it fires.
            if (u->Role == WorldRules.Worker) u->Queued = f.Global->Tick + RowOf(f, u).CooldownTicks; else u->Cooldown = KitCooldown(f, u, RowOf(f, u).CooldownTicks); // AI-331 (AI-320): a worker's Cooldown is Gather's
            if (IsRangedRole(u->Role)) { Launch(f, u, b); return; } // the arrow lands FlightTicks later; no damage now
            cs.Strikes.Add(new MeleeHit { Attacker = u, Target = b, Damage = HitDamage(f, a, u->Team, u->Role, u->Id, b, 0, true) });
        }

        struct MeleeHit { public WorldUnit* Attacker, Target; public int Damage; }

        // AI-425: commit melee hits during actor actions, then apply fixed damage before responses.
        static void ResolveStrikes(Frame f, Actors* a)
        {
            foreach (var hit in cs.Strikes)
            {
                var u = hit.Attacker; var b = hit.Target;
                if (b->Hp <= 0) continue;
                b->Hp -= AshAndIron.QuantumData.SoldierCounters.Adjust(f.Global->WRace[u->Team], u->Role, b->Role, hit.Damage);
                ApplyHitEffects(f, a, u->Team, u->Role, u->Id, b, true, true);
                KitCleave(f, a, u, b, hit.Damage); // AI-301d
            }
            foreach (var hit in cs.Strikes)
            {
                var u = hit.Attacker; var b = hit.Target;
                if (u->Hp <= 0) continue;
                if (u->Order == Attack && u->Work == b->Id && b->Hp <= 0)
                {
                    u->Order = Idle;
                    if (u->FightTarget == 0 && WorldRules.IsCombat(u->Role)) Acquire(f, a, u, true);
                }
                if (u->Team != b->Team) { Retaliate(f, a, b, u); CallDefenders(f, a, b, u); }
            }
            cs.Strikes.Clear();
        }

        // FirstMatchCombat.ApplyHit: Ghoul against workers, siege adjustment, and fortification armor.
        // The population of a dead unit is released here, as the oracle's Damage does (every hit that leaves Hp <= 0).
        static void Damage(Frame f, Actors* a, int team, int role, int attackerId, WorldUnit* b, int extra)
        {
            bool alive = b->Hp > 0;
            b->Hp -= AshAndIron.QuantumData.SoldierCounters.Adjust(f.Global->WRace[team], role, b->Role, HitDamage(f, a, team, role, attackerId, b, extra, true));
            ApplyHitEffects(f, a, team, role, attackerId, b, alive, true);
        }

        // AI-331 (AI-341): the damage of one hit with every term (the oracle's HitBonusSum), shared by Damage and the arrow prediction (PendingDamage).
        // AI-245: abilities=false leaves the ability terms out (the arrow prediction does not model them, as the oracle's does not).
        static int HitDamage(Frame f, Actors* a, int team, int role, int attackerId, WorldUnit* b, int extra, bool abilities)
        {
            int race = f.Global->WRace[team];
            int bonus = extra + (race == WorldRules.Undead && role == WorldRules.Polearm && b->Role == WorldRules.Worker ? GhoulWorkerBonus : 0);
            bonus -= StructureRules.ArmorBonus(b); // AI-242
            int adjust = role != WorldRules.Siege ? 0 : WorldRules.IsStructure(b->Role) ? SiegeStructureBonus : -SiegeUnitPenalty;
            int research = WorldProgression.AttackBonus(f, team, role) - WorldProgression.ArmorBonus(f, b->Team, b->Role);
            bonus += HeroDamageBonus(f, team, role, b) + KitHitBonus(f, a, team, role, attackerId, b); // AI-301d: also in the arrow prediction, as the oracle
            if (abilities) bonus += AbilityHitBonus(f, a, team, role, attackerId, b);
            int raw = WorldRules.Row(race, role).Damage - RowOf(f, b).Armor + bonus + adjust + research;
            int damage = abilities ? AbilityScaleDamage(f, b, raw) : Math.Max(1, Scale(raw, KitPercent(f, b, 100)));
            return KitMarkDamage(f, a, team, role, b, damage); // AI-301c: the oracle's prediction scales by Brace too
        }

        static void AbilitySkillHit(Frame f, Actors* a, WorldUnit* caster, WorldUnit* target, int power)
        {
            int raw = power - RowOf(f, target).Armor - StructureRules.ArmorBonus(target);
            bool alive = target->Hp > 0;
            target->Hp -= KitMarkDamage(f, a, caster->Team, caster->Role, target, AbilityScaleDamage(f, target, raw));
            ApplyHitEffects(f, a, caster->Team, caster->Role, caster->Id, target, alive, false);
        }

        static void ApplyHitEffects(Frame f, Actors* a, int team, int role, int attackerId, WorldUnit* b, bool alive, bool ordinary)
        {
            if (alive)
            {
                WorldFog.Reveal(f, b); // AI-240: a target is exposed on impact.
                NoteHeroHit(f, a, team, role, b);
                if (b->Hp <= 0)
                {
                    if (ordinary) NoteDead(b); // Commands run before the tick rebuilds combat occupancy.
                    if (WorldRules.IsStructure(b->Role))
                    {
                        f.Global->WBuildingsRazed[team]++;
                        f.Global->WBuildingsLost[b->Team]++;
                    }
                    else
                    {
                        f.Global->WEnemiesKilled[team]++;
                        f.Global->WUnitsLost[b->Team]++;
                    }
                    AwardHeroKill(f, a, team, b);
                    if (ordinary) AbilityOnKill(f, a, team, role, attackerId, b);
                    KitOnKill(f, a, team, role); // AI-301c
                }
            }
            if (b->Hp <= 0 && IsUnitRole(b->Role)) f.Global->WUsed[b->Team] = Math.Max(0, f.Global->WUsed[b->Team] - PopOf(b->Role));
        }

        // AI-178: a worker or Scout strikes back in place when hit from an adjacent cell (its Queued field holds the cooldown).
        static void Retaliate(Frame f, Actors* a, WorldUnit* victim, WorldUnit* attacker)
        {
            StartWorkerFight(f, victim, attacker); // AI-331 (AI-320)
            if (victim->Hp <= 0 || victim->Order == Stop || victim->Queued > f.Global->Tick || !(victim->Role == WorldRules.Worker || victim->Role == WorldRules.Scout)) return;
            if (D2(victim->X, victim->Y, attacker->X, attacker->Y) > 1 || !CanSee(f, victim, attacker)) return;
            victim->Queued = f.Global->Tick + StrikeCooldownTicks;
            Damage(f, a, victim->Team, victim->Role, victim->Id, attacker, victim->Role == WorldRules.Worker ? 0 : RetaliationDamage); // AI-331 (AI-320): a worker hits with its own damage; a Scout keeps the flat 4
        }

        // ---- arrows (FirstMatchMissiles) ------------------------------------------------------------------------------------------------------
        // Exact for max(2, ceil(distance_px / 24)): the smallest n >= 2 with 9 n^2 >= 16 d2 (d2 the squared cell distance at launch).
        static int FlightTicks(int d2) { int n = 2; while (9L * n * n < 16L * d2) n++; return n; }

        static void Launch(Frame f, WorldUnit* u, WorldUnit* b)
        {
            var list = f.ResolveList(f.Global->WMissiles);
            list.Add(new WorldMissile { Attacker = u->Id, Team = u->Team, Role = u->Role, Target = b->Id, Arrives = f.Global->Tick + FlightTicks(D2(u->X, u->Y, b->X, b->Y)) });
        }

        [ThreadStatic] static WorldMissile[] dueScratch;

        // Called right after tick++: every arrow due lands, in launch order. A target that is gone or dead wastes the arrow; landing homes (no reach or fog check).
        static void LandMissiles(Frame f, Actors* a)
        {
            var list = f.ResolveList(f.Global->WMissiles); int count = list.Count; if (count == 0) return;
            int tick = f.Global->Tick, due = 0;
            for (int i = 0; i < count; i++) if (list[i].Arrives <= tick) due++;
            if (due == 0) return;
            if (dueScratch == null || dueScratch.Length < due) dueScratch = new WorldMissile[Math.Max(due, 64)];
            int d = 0, keep = 0;
            for (int i = 0; i < count; i++) { var m = list[i]; if (m.Arrives <= tick) dueScratch[d++] = m; else list[keep++] = m; }
            while (list.Count > keep) list.RemoveAt(list.Count - 1);
            for (int i = 0; i < due; i++)
            {
                var m = dueScratch[i]; var b = Find(a, m.Target);
                if (b == null || b->Hp <= 0) continue; // wasted: no damage, stat or population change
                var shooter = Find(a, m.Attacker);
                Damage(f, a, m.Team, m.Role, m.Attacker, b, MissilePower(m, shooter)); // AI-242: read the level on impact.
                if (m.Team == b->Team) continue;
                if (shooter == null || shooter->Hp <= 0) continue;
                Retaliate(f, a, b, shooter);
                if (IsUnitRole(shooter->Role)) CallDefenders(f, a, b, shooter);
            }
        }

        // ---- retaliation: CallDefenders and the Defend order (AI-076, AI-090) ----------------------------------------------------------------
        // Every Idle or Defend combat unit of the victim's seat within DefenseCells of the victim (one more for a structure) takes Defend on the attacker. State in existing fields:
        // Work = attacker id, Cargo = anchor cell (y * stride + x at the last hit), Queued = expiry tick. A computer seat answers with its Blade role only.
        static int AnchorStride(Frame f) => Nav(f).Route ? 1024 : 64;

        static void CallDefenders(Frame f, Actors* a, WorldUnit* victim, WorldUnit* attacker)
        {
            if (attacker->Hp <= 0 || !Sees(f, victim->Team, attacker)) return;
            if (D2(victim->X, victim->Y, attacker->X, attacker->Y) > DefenseLeashCells * DefenseLeashCells) return;
            int radius = DefenseCells + (WorldRules.IsCombat(victim->Role) || victim->Role == WorldRules.Worker ? 0 : 1), anchor = victim->Y * AnchorStride(f) + victim->X;
            bool computerSeat = victim->Team == 1 && f.Global->WComputerSeat1 != 0;
            var c = cs; int n = c.Fight.Gather(victim->X, victim->Y, radius, victim->Team, 1, c.Results);
            for (int k = 0; k < n; k++)
            {
                var u = a->A[c.Fight.Item(c.Results[k]).Id];
                if (u->Hp <= 0 || KitDisengaged(f, u) || (computerSeat && u->Role != WorldRules.Blade) || (u->Order != Idle && u->Order != Defend && !(u->Order == Move && u->FightHome != 0 && u->FightTarget == 0)) || D2(u->X, u->Y, victim->X, victim->Y) > radius * radius) continue;
                // AI-454: the answer starts from home (kept while idle soldiers fight), and an attacker too far from home is left alone unless already in reach.
                int stride = AnchorStride(f), home = u->FightHome != 0 && !(u->Order == Idle && u->FightTarget == 0) ? u->FightHome : HomeOf(f, u);
                if (D2(attacker->X, attacker->Y, (home - 1) % stride, (home - 1) / stride) > DefenseLeashCells * DefenseLeashCells && !Reaches(f, u, u->X, u->Y, attacker)) continue;
                if (u->Order == Defend && u->Work != attacker->Id)
                {
                    var current = DefenseTarget(f, a, u);
                    if (current != null && !Outranks(f, a, u, attacker, current)) continue; // AI-331 (AI-340): switch only to a better-ranked attacker
                }
                u->Order = Defend; u->Work = attacker->Id; u->Cargo = anchor; u->Queued = f.Global->Tick + DefenseTicks;
                u->FightTarget = 0; u->FightUntil = 0; u->FightHome = home;
            }
        }

        // The attacker a Defend unit still fights, or null when the response is over (gone, dead, timer lapsed, unseen, or either side beyond the leash from the anchor).
        static WorldUnit* DefenseTarget(Frame f, Actors* a, WorldUnit* u)
        {
            var t = Find(a, u->Work);
            if (t == null || WorldRules.IsBuilding(t->Role) || t->Hp <= 0 || f.Global->Tick >= u->Queued || !Sees(f, u->Team, t)) return null;
            int stride = AnchorStride(f), ax = u->Cargo % stride, ay = u->Cargo / stride, lim = DefenseLeashCells * DefenseLeashCells;
            if (D2(u->X, u->Y, ax, ay) > lim || D2(t->X, t->Y, ax, ay) > lim) return null;
            return MayChase(f, u, t, DefenseLeashCells) ? t : null; // AI-454: the home leash, which further hits do not move
        }

        static void DefendTick(Frame f, Actors* a, WorldUnit* u)
        {
            var t = DefenseTarget(f, a, u);
            if (t == null) { u->Order = Idle; u->Work = 0; u->Cargo = 0; u->Queued = 0; u->TargetX = u->X; u->TargetY = u->Y; StrikeInReach(f, a, u); ReturnHome(f, a, u); return; }
            u->TargetX = t->X; u->TargetY = t->Y;
            if (Reaches(f, u, u->X, u->Y, t)) { if (u->Cooldown == 0) Strike(f, a, u, t); return; }
            Walk(f, a, u);
        }

        // ---- Attack, Advance, Raid -------------------------------------------------------------------------------------------------------------
        // Attack on one hostile entity (unit, Hall or building) the seat sees. A group Attack is "unknown_order" in the oracle.
        static string IssueAttack(Frame f, Actors* a, WorldUnit* u, int targetId)
        {
            if (IsShip(u->Role)) return NotYet; // AI-245
            if (!WorldRules.IsCombat(u->Role) && u->Role != WorldRules.Worker) return "not_combat"; // AI-331 (AI-320): workers fight too
            var e = Find(a, targetId);
            if (e == null || e->Team == u->Team) return "bad_target";
            if (e->Hp <= 0 || !SeatSeesCell(f, u->Team, e->X, e->Y) || !WorldFog.PassesAmbush(f, u->Team, e)) return "hidden"; // AI-240
            if (KitDisengaged(f, u)) SetKitData(f, u->Team, KitSlot(f, u->Team, PaceBreaker), 1);
            ClearDefend(u); u->Order = Attack; u->TargetX = e->X; u->TargetY = e->Y; u->Work = targetId; if (u->FightTarget == 0) u->FightHome = 0; return ""; // AI-466
        }

        static WorldUnit* VisibleAttackTarget(Frame f, Actors* a, WorldUnit* u) { var t = Find(a, u->Work); return CanSee(f, u, t) ? t : null; }

        // R17-U06c: chase while visible; if hidden, walk to the last seen cell and stop there unless the target is seen again first. Strikes in passing during that walk.
        static void AttackTick(Frame f, Actors* a, WorldUnit* u)
        {
            var t = Find(a, u->Work);
            if (CanSee(f, u, t))
            {
                u->TargetX = t->X; u->TargetY = t->Y;
                if (Reaches(f, u, u->X, u->Y, t)) { if (StrikeReady(f, u)) Strike(f, a, u, t); return; }
            }
            else if (t != null && t->Hp <= 0 && SeatSeesCell(f, u->Team, t->X, t->Y)) { u->Order = Idle; return; }
            else StrikeInReach(f, a, u);
            Walk(f, a, u);
        }

        // Attack-move: the destination stays in TargetX/Y; every tick the nearest visible hostile combat unit within RaidAcquireCells is the target: stand and strike while in reach,
        // close in otherwise, resume the walk when none.
        // AI-454 / AI-466 (the oracle's MayDropAnchor and DropAnchor): only a step of the unit's own route (never a pursuit step) that ends closer to the goal in
        // TargetX/Y than both the cell it left and the anchor, asked before the step with no enemy combat unit seen within RaidAcquireCells.
        static bool MayDropAnchor(Frame f, Actors* a, WorldUnit* u)
        {
            if (u->FightHome == 0 || u->FightTarget != 0) return false;
            int n = GatherFoes(cs.Fight, u, RaidAcquireCells);
            for (int k = 0; k < n; k++)
            {
                var e = a->A[cs.Fight.Item(cs.Rank[k]).Id];
                if (e->Team != u->Team && e->Hp > 0 && D2(e->X, e->Y, u->X, u->Y) <= RaidAcquireCells * RaidAcquireCells && Sees(f, u->Team, e)) return false;
            }
            return true;
        }

        static void DropAnchor(Frame f, WorldUnit* u, int nx, int ny)
        {
            int stride = AnchorStride(f), h = u->FightHome - 1, gx = u->TargetX, gy = u->TargetY, after = D2(nx, ny, gx, gy);
            if (after < D2(u->X, u->Y, gx, gy) && after < D2(h % stride, h / stride, gx, gy)) u->FightHome = 0;
        }

        static void AdvanceTick(Frame f, Actors* a, WorldUnit* u)
        {
            var t = AdvanceTarget(f, a, u); // AI-454: against the anchor as it stands
            if (t == null) { bool route = MayDropAnchor(f, a, u); StrikeInReach(f, a, u); Walk(f, a, u, -1, route); return; }
            if (Reaches(f, u, u->X, u->Y, t)) { if (u->Cooldown == 0) Strike(f, a, u, t); return; }
            if (u->FightHome == 0) u->FightHome = HomeOf(f, u); // AI-454: it leaves its route here
            Walk(f, a, u);
        }

        // ---- pursuit ---------------------------------------------------------------------------------------------------------------------------
        // The free cell from which `u` is in reach of `t`: nearest by hop path from u (static terrain, 8-connected, no corner cutting), ties by lower y then lower x, never the target's
        // own cell. Free means no friendly or visible hostile there (AI-240). The oracle asks a field per candidate; the same distances come from one breadth-first search from u that stops at the first
        // level holding a candidate. False when every in-reach cell is taken; the pursuer then closes on the target and waits.
        static bool ApproachCell(Frame f, Actors* a, WorldUnit* u, WorldUnit* t, out int ax, out int ay)
        {
            ax = u->X; ay = u->Y; var nav = Nav(f); var c = cs;
            bool ship = IsShip(u->Role);
            var route = ship ? nav : StructureTerrain(f, a, u->Team, u->Role == WorldRules.Worker, nav)?.Nav ?? nav;
            int w = Math.Max(2, (Math.Max(RowOf(f, u).BaseRange, u->Role == WorldRules.Siege ? SiegeStructureRange : 0) + WorldProgression.RangeBonus(f, u->Team, u->Role) + AbilityRange(f, u) + 30) / UnitsPerCell), side = 2 * w + 1, ox = t->X - w, oy = t->Y - w;
            byte* cand = stackalloc byte[side * side]; int count = 0;
            for (int y = oy; y <= t->Y + w; y++)
                for (int x = ox; x <= t->X + w; x++)
                {
                    int at = (y - oy) * side + (x - ox); cand[at] = 0;
                    if ((x == t->X && y == t->Y) || !CombatTravelOpen(f, u, route, x, y) || (!ship && StructureAt(x, y)) || !Reaches(f, u, x, y, t) || ApproachCellTaken(f, a, u, x, y)) continue; // AI-240
                    cand[at] = 1; count++;
                }
            if (count == 0) return false;
            int W = nav.W, gen = ++c.Gen, head = 0, tail = 1, end = 1; var stamp = c.Stamp; var q = c.Queue;
            // Use the same corner for diagonal contact, as in the oracle's ApproachCell.
            bool diagonalContact = D2(u->X, u->Y, t->X, t->Y) == 2;
            int start = u->Y * W + u->X; stamp[start] = gen; q[0] = start;
            while (head < end)
            {
                int bx = 0, by = 0, order = int.MaxValue;
                for (int i = head; i < end; i++)
                {
                    int cx = q[i] % W, cy = q[i] / W, rx = cx - ox, ry = cy - oy;
                    if (rx < 0 || ry < 0 || rx >= side || ry >= side || cand[ry * side + rx] == 0) continue;
                    int candidate = diagonalContact ? cy * W + cx : SeatOrder(nav, u->Team, cx, cy);
                    if (candidate < order) { order = candidate; bx = cx; by = cy; }
                }
                if (order != int.MaxValue) { ax = bx; ay = by; return true; }
                for (int i = head; i < end; i++)
                {
                    int cx = q[i] % W, cy = q[i] / W;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            int nx = cx + dx, ny = cy + dy;
                            if (!CombatTravelOpen(f, u, route, nx, ny) || stamp[ny * W + nx] == gen) continue;
                            if (dx != 0 && dy != 0 && (!CombatTravelOpen(f, u, route, cx + dx, cy) || !CombatTravelOpen(f, u, route, cx, cy + dy))) continue;
                            stamp[ny * W + nx] = gen; q[tail++] = ny * W + nx;
                        }
                }
                head = end; end = tail;
            }
            return false;
        }

        static bool CombatTravelOpen(Frame f, WorldUnit* unit, WorldNav route, int x, int y) =>
            IsShip(unit->Role) ? TravelOpen(f, unit, x, y) : route.Passable(x, y);

        // ---- the start of a step ---------------------------------------------------------------------------------------------------------------
        // Scratch for this step, worker and scout retaliation timers lapse, then the arrows due this tick land before any unit acts.
        static void CombatStepStart(Frame f, Actors* a)
        {
            CombatBegin(f, a);
            int tick = f.Global->Tick;
            for (int i = 0; i < a->N; i++) { var u = a->A[i]; if (u->Queued > 0 && u->Queued <= tick && (u->Role == WorldRules.Worker || u->Role == WorldRules.Scout)) u->Queued = 0; }
            LandMissiles(f, a);
        }
    }
}
