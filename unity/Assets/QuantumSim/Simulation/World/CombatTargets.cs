// AI-331: the Quantum port of AI-320 (worker combat, auto-acquire, leash, home walk, worker fight overlay) and AI-340/341 (target ranking, re-acquire after a kill, no arrow overkill)
// from FirstMatchSimulation. The overlay state lives in WorldUnit.FightTarget / FightHome / FightUntil (the oracle's fightTarget/fightHome/fightUntil; home = y * stride + x + 1).
// Candidates come from the per-step target grids; every ranking is a strict total order (covered, class, separation, hp, id), so the answer does not depend on the scan order.
namespace Quantum
{
    using System;
    using AshAndIron.NavCore;

    public static unsafe partial class WorldSim
    {
        public const int AcquireCap = 7, AcquireEvery = 4, LeashCells = 8, WorkerLeashCells = 4, EngageTicks = 160, EngageRefresh = 60, WorkerFightTicks = 100;
        public const int ClassHitsBack = 0, ClassRanged = 1, ClassMelee = 2, ClassWorker = 3, ClassStructure = 4;

        // FirstMatchCombat.ReachCells(kind): the reach in whole cells (at least 2); the acquire radius is that plus 2, at most AcquireCap.
        static int AcquireCells(Frame f, WorldUnit* u)
        {
            int range = Math.Max(RowOf(f, u).BaseRange, u->Role == WorldRules.Siege ? SiegeStructureRange : 0);
            return Math.Min(AcquireCap, Math.Max(2, (range + 30) / UnitsPerCell) + 2);
        }

        static bool CanFight(WorldUnit* u) => u->Order == Idle || u->Order == Guard ? WorldRules.IsCombat(u->Role) || u->Role == WorldRules.Worker : u->Order == Gather && u->Role == WorldRules.Worker;

        static int HomeOf(Frame f, WorldUnit* u) => u->Y * AnchorStride(f) + u->X + 1;

        // The overlay's live target, or null when the fight is over (pure: callers that must clear the fields call EndFight).
        static WorldUnit* FightTargetOf(Frame f, Actors* a, WorldUnit* u)
        {
            if (u->FightTarget == 0 || u->FightHome <= 0 || !CanFight(u) || f.Global->Tick >= u->FightUntil) return null;
            var t = Find(a, u->FightTarget);
            if (t == null || !CanSee(f, u, t)) return null;
            int stride = AnchorStride(f), h = u->FightHome - 1, hx = h % stride, hy = h / stride, lim = u->Role == WorldRules.Worker ? WorkerLeashCells : LeashCells;
            return D2(u->X, u->Y, hx, hy) > lim * lim ? null : t;
        }

        // Clears the overlay. A combat unit that is away from home walks back on a plain Move; a worker keeps its own order.
        static void EndFight(Frame f, Actors* a, WorldUnit* u)
        {
            int h = u->FightHome - 1; u->FightTarget = 0; u->FightHome = 0; u->FightUntil = 0;
            if (h < 0 || u->Role == WorldRules.Worker || (u->Order != Idle && u->Order != Guard)) return;
            int stride = AnchorStride(f), hx = h % stride, hy = h / stride;
            if (u->X == hx && u->Y == hy) return;
            u->Order = Move; u->TargetX = hx; u->TargetY = hy; u->Work = 0; ClearHold(f, u);
            if (a->Agent != null) a->Agent->Group = 0; // AI-466: an older group order's goal is not the way home (a->Agent is this unit's)
            u->FightHome = h + 1; // AI-454: a Move that still has a home is the walk back; it may answer a hit (CallDefenders)
        }

        // AI-454: the chase limit (the oracle's MayChase). With an anchor, only enemies already in reach or within `cells` of the anchor.
        static bool MayChase(Frame f, WorldUnit* u, WorldUnit* e, int cells = LeashCells)
        {
            if (u->FightHome == 0 || u->FightTarget != 0 || Reaches(f, u, u->X, u->Y, e)) return true;
            int stride = AnchorStride(f), h = u->FightHome - 1;
            return D2(e->X, e->Y, h % stride, h / stride) <= cells * cells;
        }

        // AI-454: after a Defend answer the unit takes the next enemy it may chase, else walks back to where it stood.
        static void ReturnHome(Frame f, Actors* a, WorldUnit* u)
        {
            if (u->FightHome == 0) return;
            int stride = AnchorStride(f), h = u->FightHome - 1;
            if (u->X == h % stride && u->Y == h / stride) { u->FightHome = 0; return; }
            // AI-466: the fight that follows is the idle overlay, which drops its target once the unit is more than LeashCells from home.
            var next = D2(u->X, u->Y, h % stride, h / stride) > LeashCells * LeashCells ? null : PickAcquire(f, a, u, true); // filtered before the ranking, so an enemy too far off hides no nearer one
            if (next != null) { u->FightTarget = next->Id; u->FightUntil = f.Global->Tick + EngageTicks; } // the overlay, with the same home
            else EndFight(f, a, u);
        }

        // ---- candidate queries ------------------------------------------------------------------------------------------------------------
        // Rank = the scratch list of grid indices (grid item index = actor index for `All`; Item(i).Id for `Fight`).
        static int GatherFoes(TargetGrid g, WorldUnit* u, int cells) => g.Gather(u->X, u->Y, cells, 1 - u->Team, 1, cs.Rank);

        // PickAcquire: units only (ships only fight ships) inside the acquire radius that the unit sees, best by Outranks.
        static WorldUnit* PickAcquire(Frame f, Actors* a, WorldUnit* u, bool leashed = false)
        {
            int r = AcquireCells(f, u); bool ship = IsShip(u->Role); WorldUnit* best = null;
            int n = GatherFoes(cs.All, u, r);
            for (int k = 0; k < n; k++)
            {
                var e = a->A[cs.All.Item(cs.Rank[k]).Id];
                if (e->Team == u->Team || e->Hp <= 0 || !IsUnitRole(e->Role) || IsShip(e->Role) != ship) continue;
                if (D2(e->X, e->Y, u->X, u->Y) > r * r || !CanSee(f, u, e) || (leashed && !MayChase(f, u, e))) continue;
                if (Outranks(f, a, u, e, best)) best = e;
            }
            return best;
        }

        // `force` skips the 4-tick cadence (a unit whose Attack or Defend just ended by a kill looks again at once).
        static void Acquire(Frame f, Actors* a, WorldUnit* u, bool force)
        {
            if (!force && (f.Global->Tick + u->Id) % AcquireEvery != 0) return;
            var t = PickAcquire(f, a, u); if (t == null) return;
            u->FightTarget = t->Id; u->FightHome = HomeOf(f, u); u->FightUntil = f.Global->Tick + EngageTicks;
        }

        // ---- the ranking (AI-340) and the arrows in flight (AI-341) -------------------------------------------------------------------------
        public static int TargetClass(Frame f, WorldUnit* u, WorldUnit* e)
        {
            if (!IsUnitRole(e->Role)) return ClassStructure;
            if (!WorldRules.IsCombat(e->Role)) return ClassWorker;
            if (Reaches(f, e, e->X, e->Y, u)) return ClassHitsBack;
            return IsRangedRole(e->Role) ? ClassRanged : ClassMelee;
        }

        // Does candidate `e` rank before `best` for striker `u`? A ranged striker first leaves out a target its team's arrows in flight already kill, then class, separation, lower hp, lower id.
        static bool Outranks(Frame f, Actors* a, WorldUnit* u, WorldUnit* e, WorldUnit* best)
        {
            if (best == null) return true;
            if (IsRangedRole(u->Role)) { bool ce = Covered(f, a, e), cb = Covered(f, a, best); if (ce != cb) return cb; }
            int ke = TargetClass(f, u, e), kb = TargetClass(f, u, best);
            if (ke != kb) return ke < kb;
            int c = Separation.Compare(D2(u->X, u->Y, e->X, e->Y), RowOf(f, e).Radius, D2(u->X, u->Y, best->X, best->Y), RowOf(f, best).Radius);
            if (c != 0) return c < 0;
            if (e->Hp != best->Hp) return e->Hp < best->Hp;
            return e->Id < best->Id;
        }

        // Damage of the arrows in flight at `b`, each predicted with the hit's own terms; derived from the missile list.
        static int PendingDamage(Frame f, Actors* a, WorldUnit* b)
        {
            var list = f.ResolveList(f.Global->WMissiles); int count = list.Count, sum = 0;
            for (int i = 0; i < count; i++)
            {
                var m = list[i]; if (m.Target != b->Id) continue;
                sum += AshAndIron.QuantumData.SoldierCounters.Adjust(f.Global->WRace[m.Team], m.Role, b->Role,
                    HitDamage(f, a, m.Team, m.Role, m.Attacker, b, MissilePower(m, Find(a, m.Attacker)), false));
            }
            return sum;
        }

        static bool Covered(Frame f, Actors* a, WorldUnit* b) => b->Hp > 0 && PendingDamage(f, a, b) >= b->Hp;

        // ---- the overlay ------------------------------------------------------------------------------------------------------------------
        // Runs the overlay as an Attack order on the target and puts the real order back (a Gather worker also gets its stand cell back).
        static bool EngageTick(Frame f, Actors* a, WorldUnit* u)
        {
            bool worker = u->Role == WorldRules.Worker; int tick = f.Global->Tick;
            var t = FightTargetOf(f, a, u);
            if (t == null)
            {
                // A combat unit whose target died takes the next one in reach at once (same tick, home and leash kept); none = the home walk.
                var old = u->FightTarget == 0 ? null : Find(a, u->FightTarget);
                if (!worker && u->FightHome > 0 && CanFight(u) && tick < u->FightUntil && (u->FightTarget == 0 || old == null || old->Hp <= 0))
                {
                    var next = PickAcquire(f, a, u);
                    if (next != null) { u->FightTarget = next->Id; u->FightUntil = tick + EngageTicks; t = FightTargetOf(f, a, u); }
                }
                if (t == null) { EndFight(f, a, u); return false; }
            }
            if (!worker && IsRangedRole(u->Role) && Covered(f, a, t)) { var alt = PickAcquire(f, a, u); if (alt != null && alt != t && !Covered(f, a, alt)) { u->FightTarget = alt->Id; t = alt; } }
            int order = u->Order, work = u->Work, tx = u->TargetX, ty = u->TargetY;
            u->Order = Attack; u->Work = t->Id;
            AttackTick(f, a, u);
            u->Order = order; u->Work = work;
            if (order == Gather) { u->TargetX = tx; u->TargetY = ty; }
            if (t->Hp > 0 && Reaches(f, u, u->X, u->Y, t)) u->FightUntil = Math.Max(u->FightUntil, tick + EngageRefresh);
            return true;
        }

        // A worker hit by an enemy unit while it gathers or idles starts the fight overlay (cargo is kept; Stop, Move, Build and Repair orders are left alone).
        static void StartWorkerFight(Frame f, WorldUnit* victim, WorldUnit* attacker)
        {
            if (victim->Hp <= 0 || attacker->Hp <= 0 || victim->Role != WorldRules.Worker || !IsUnitRole(attacker->Role) || !CanFight(victim) || !CanSee(f, victim, attacker)) return;
            if (victim->FightTarget == 0) { victim->FightTarget = attacker->Id; victim->FightHome = HomeOf(f, victim); }
            if (victim->FightTarget == attacker->Id) victim->FightUntil = f.Global->Tick + WorkerFightTicks;
        }

        // A worker's strike is gated by Queued (its Cooldown belongs to Gather and Repair); every other unit uses Cooldown.
        static bool StrikeReady(Frame f, WorldUnit* u) => u->Role == WorldRules.Worker ? u->Queued <= f.Global->Tick : u->Cooldown == 0;
    }
}
