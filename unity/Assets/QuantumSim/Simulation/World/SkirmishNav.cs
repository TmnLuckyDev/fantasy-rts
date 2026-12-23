// AI-248a (AI-278 option b): the Skirmish nav ruleset, FF-to-SLOT. Only runs when Global->WNavRuleset == 1 (RuntimeConfig.WorldNavRuleset "skirmish"); Oracle never enters this file.
//  - Routing is the shared hop field of (goal, class, NavHash) with no A* route step (WorldNav.NextStep skips it under Skirmish); fields are ushort, the cache holds 256 (NavWorld).
//  - A group order has ONE goal: every unit's NavAgent.Group is the goal key and all units step down that one field until their cell is within the slot radius r of the goal
//    (field cost <= r; r starts at 6 and grows by one until the free reachable cells inside r number at least the group size).
//  - At command time, once: the free cells inside r are ordered by (hop cost, squared distance to goal, y, x) (AI-248b), the units by (field cost at their cell, id); the k-th unit takes the k-th slot (WorldUnit.Target).
//    Cost O(n log n) plus one pass over the actors; no per-unit path search.
//  - Inside r a unit takes a greedy local step toward its slot (direct sign step first, then N, W, E, S, NW, NE, SW, SE; strictly nearer by Chebyshev distance; hostile structures and the
//    passage queue block as in Walk). With no progress for 20 ticks, or when its slot holds a friendly unit that is not walking, it settles: the nearest cell free of other units within 8
//    cells becomes its slot (once more allowed); a second stall ends the order where it stands. No per-tick search.
// State lives in the frame only: NavAgent.Group (goal key, y * 1024 + x + 1), NavAgent.Local (radius, settle phase, stalled ticks). Integer logic only.
namespace Quantum
{
    using System;
    using System.Collections.Generic;

    public static unsafe partial class WorldSim
    {
        public const int SkirmishGroupCap = 200; // AI-248b: default of the ruleset value Global->WNavGroupCap (RuntimeConfig.WorldNavGroupCap)
        public const int SkirmishStartRadius = 6, SkirmishMaxRadius = 64, SkirmishStallTicks = 20, SkirmishSettleRadius = 8, SkirmishMaxSettles = 6;
        [ThreadStatic] static bool skHold; // scratch of one Next/Walk call: the unit waits near its slot (never read across calls)
        static readonly int[] SkDx = { 0, -1, 1, 0, -1, 1, -1, 1 }, SkDy = { -1, 0, 0, 1, -1, -1, 1, 1 }; // the oracle's flow-field neighbour order N, W, E, S, NW, NE, SW, SE

        static int GroupKey(int x, int y) => y * Stride + x + 1;
        static int LRadius(int l) => l & 0xFF;
        static int LPhase(int l) => (l >> 8) & 7;
        static int LStall(int l) => (l >> 16) & 0x7FFF;
        const int LocalFlag = 0x800; // set once the unit is inside r: from then on it stays in local mode (no ping-pong across the radius)
        static int LPack(int r, int phase, int stall) => r | (phase << 8) | (stall << 16);

        static NavAgent* AgentOf(Frame f, Actors* a, WorldUnit* u)
        {
            int at = IndexOf(a, u->Id);
            return at >= 0 && f.Unsafe.TryGetPointer<NavAgent>(a->E[at], out NavAgent* ag) ? ag : null;
        }

        static void SkirmishGoal(NavAgent* ag, int x, int y, int radius) { if (ag == null) return; ag->Group = GroupKey(x, y); ag->GoalX = x; ag->GoalY = y; ag->Local = LPack(radius, 0, 0); }

        // A single Move or Advance: the unit's slot is the destination itself, so the shared field of that cell is its whole route.
        static void SkirmishSingle(Frame f, Actors* a, WorldUnit* u, int x, int y) => SkirmishGoal(AgentOf(f, a, u), x, y, 0);

        // Group Move, Advance or Retreat under Skirmish (the destination was validated by GroupMove): one shared field, slots by (field cost, y, x), units by (field cost, id).
        static string SkirmishGroupMove(Frame f, Actors* a, int team, List<IntPtr> group, string order, int x, int y)
        {
            var nav = Nav(f); int n = group.Count, w = nav.W, h = nav.H;
            var field = NavWorld.Field(x, y, NavWorld.Land);
            bool* inGroup = stackalloc bool[MaxActors]; for (int i = 0; i < a->N; i++) inGroup[i] = false;
            foreach (var p in group) { int at = IndexOf(a, ((WorldUnit*)p)->Id); if (at >= 0) inGroup[at] = true; }
            // cells a slot may not use (oracle SlotFree, computed once for the order): a hostile actor the seat sees, a friendly actor outside the group, the target of another friendly Move or Advance
            byte* bad = stackalloc byte[NavWorld.MaxCells]; for (int i = 0; i < w * h; i++) bad[i] = 0;
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i]; if (v->Hp <= 0 || inGroup[i]) continue;
                if (v->Team != team) { if (nav.InBounds(v->X, v->Y) && SeatSeesCell(f, team, v->X, v->Y) && WorldFog.PassesAmbush(f, team, v)) bad[v->Y * w + v->X] = 1; continue; } // AI-240
                if (nav.InBounds(v->X, v->Y)) bad[v->Y * w + v->X] = 1;
                if ((v->Order == Move || v->Order == Advance) && nav.InBounds(v->TargetX, v->TargetY)) bad[v->TargetY * w + v->TargetX] = 1;
            }
            // AI-248b: soft cap per order. The first Cap units by the unit ordering below (field cost, id) take slots; the rest keep their previous order. Counts go to the frame (WNavAccepted / WNavDeclined) for the HUD log.
            var rank = new long[n]; var units = new IntPtr[n];
            for (int i = 0; i < n; i++) { var u = (WorldUnit*)group[i]; units[i] = group[i]; int c = field.CostAt(u->X, u->Y); rank[i] = ((long)(c < 0 ? int.MaxValue : c) << 32) | (uint)u->Id; } // unreachable units rank last
            Array.Sort(rank, units);
            int cap = f.Global->WNavGroupCap, m = cap > 0 && cap < n ? cap : n;
            f.Global->WNavAccepted = m; f.Global->WNavDeclined = n - m;
            var keys = new long[w * h]; int slots = 0, r = SkirmishStartRadius;
            for (; ; r++)
            {
                slots = 0;
                for (int cy = Math.Max(0, y - r); cy <= Math.Min(h - 1, y + r); cy++)
                    for (int cx = Math.Max(0, x - r); cx <= Math.Min(w - 1, x + r); cx++)
                    {
                        if (bad[cy * w + cx] != 0 || !OpenCell(f, cx, cy) || IsChoke(f, cx, cy)) continue; // AI-248b: no slot in a passage
                        int d = field.CostAt(cx, cy);
                        if (d >= 0 && d <= r) keys[slots++] = ((long)d << 40) | ((long)D2(cx, cy, x, y) << 20) | ((long)cy << 10) | (long)cx; // AI-248b: (hop cost, squared distance to goal, y, x)
                    }
                if (slots >= m || r >= SkirmishMaxRadius) break;
            }
            if (slots < m) { f.Global->WNavAccepted = 0; f.Global->WNavDeclined = n; return "no_room"; }
            Array.Sort(keys, 0, slots);
            if (order != "Retreat") keys = Spaced(keys, slots, m); // AI-382

            for (int i = 0; i < m; i++)
            {
                var u = (WorldUnit*)units[i]; long k = keys[i];
                ClearDefend(u); u->Order = order == "Advance" && WorldRules.IsCombat(u->Role) ? Advance : Move;
                u->TargetX = (int)(k & 0x3FF); u->TargetY = (int)((k >> 10) & 0x3FF); u->Work = 0;
                ClearHold(f, u);
                SkirmishGoal(AgentOf(f, a, u), x, y, r);
            }
            return "";
        }

        // One step of a unit in group mode: down the shared field while outside r, a greedy local step into the slot inside r. `queue` is Walk's second, passage-aware look at the same
        // step and changes no state.
        static void SkirmishNext(Frame f, Actors* a, WorldUnit* u, StepBlock filter, bool queue, out int nx, out int ny)
        {
            var ag = a->Agent; nx = u->X; ny = u->Y;
            int g = ag->Group - 1, gx = g % Stride, gy = g / Stride;
            ag->GoalX = gx; ag->GoalY = gy; ag->Class = NavWorld.Land;
            var layer = NavWorld.Layer; var field = NavWorld.Field(gx, gy, NavWorld.Land);
            int c = field.CostAt(u->X, u->Y), l = ag->Local, r = LRadius(l);
            if ((l & LocalFlag) == 0)
            {
                if (c < 0 || c > r) { field.NextStep(layer, u->X, u->Y, filter, out nx, out ny); return; }
                if (!queue) { l |= LocalFlag; ag->Local = l; ag->Best = Math.Min(255, Math.Max(Math.Abs(u->TargetX - u->X), Math.Abs(u->TargetY - u->Y))) | (c << 8); }
            }
            int keep = l & LocalFlag;

            int sx = u->TargetX, sy = u->TargetY;
            if (u->X == sx && u->Y == sy) return;
            if (!queue && Math.Max(Math.Abs(sx - u->X), Math.Abs(sy - u->Y)) <= 1 && FriendlyStillAt(a, u, sx, sy))
            {
                if (!CanSettle(f, u, LPhase(l))) { u->TargetX = u->X; u->TargetY = u->Y; return; } // out of settles: end here (AI-248b: never on a passage cell)
                Settle(f, a, u, ag, field); sx = u->TargetX; sy = u->TargetY; l = ag->Local;
                if (u->X == sx && u->Y == sy) return;
            }
            int cur = Math.Max(Math.Abs(sx - u->X), Math.Abs(sy - u->Y)), best = cur, bx = u->X, by = u->Y;
            int gsx = Math.Sign(sx - u->X), gsy = Math.Sign(sy - u->Y);
            for (int i = -1; i < 8; i++)
            {
                int dx = i < 0 ? gsx : SkDx[i], dy = i < 0 ? gsy : SkDy[i];
                if ((dx == 0 && dy == 0) || !layer.CanStep(u->X, u->Y, dx, dy, NavWorld.Land)) continue;
                int mx = u->X + dx, my = u->Y + dy, d = Math.Max(Math.Abs(sx - mx), Math.Abs(sy - my));
                if (d >= best || filter.Blocked(mx, my)) continue;
                best = d; bx = mx; by = my;
            }
            int bestCheb = ag->Best & 0xFF, bestCost = ag->Best >> 8, phase = LPhase(l), stall = LStall(l), pace = Pace(f, u);
            if (best < cur) // a nearer cell toward the slot
            {
                nx = bx; ny = by; if (queue) return;
                bool progress = best < bestCheb; ag->Best = Math.Min(bestCheb, best) | (bestCost << 8);
                stall = progress ? 0 : stall + pace;
            }
            else
            {
                // the slot lies behind an obstacle: walk the shared field toward the goal (down the wall to the door) while it keeps reaching new lows of the field cost
                field.NextStep(layer, u->X, u->Y, filter, out int fx, out int fy);
                if (fx != u->X || fy != u->Y)
                {
                    nx = fx; ny = fy; if (queue) return;
                    int fc = field.CostAt(fx, fy); bool progress = fc >= 0 && fc < bestCost; if (progress) ag->Best = bestCheb | (fc << 8);
                    stall = progress ? 0 : stall + pace;
                }
                else { if (queue) return; stall += pace; }
            }
            if (stall >= SkirmishStallTicks) // no progress for 20 ticks: settle (up to SkirmishMaxSettles times), then end where it stands
            {
                nx = u->X; ny = u->Y;
                if (CanSettle(f, u, phase)) { Settle(f, a, u, ag, field); skHold = !(u->X == u->TargetX && u->Y == u->TargetY); }
                else { u->TargetX = u->X; u->TargetY = u->Y; ag->Local = LPack(r | keep, phase, 0); }
                return;
            }
            ag->Local = LPack(r | keep, phase, stall);
            if (nx == u->X && ny == u->Y) skHold = true;
        }

        // AI-248b: a settle is allowed while phase < SkirmishMaxSettles, plus one extra search (phase == SkirmishMaxSettles) when the unit would otherwise end on a passage cell.
        static bool CanSettle(Frame f, WorldUnit* u, int phase) => phase < SkirmishMaxSettles || (phase == SkirmishMaxSettles && IsChoke(f, u->X, u->Y));

        // AI-248b: choke cells are the nav's existing passage cells: the First Land passage (the file maps have no Route flag set, same test as StepBlock), columns 17-18, rows 11-14.
        static bool IsChoke(Frame f, int x, int y) => !Nav(f).Route && (x == 17 || x == 18) && y >= 11 && y <= 14;

        // A friendly unit stands on the cell and is not walking (Idle, Stop, Guard, gathering...) or has reached its own slot there: the slot is taken for good.
        static bool FriendlyStillAt(Actors* a, WorldUnit* u, int x, int y)
        {
            var c = cs; if (c.Ent[(y * c.W + x) * 2 + u->Team] == 0) return false;
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i];
                if (v == u || v->Hp <= 0 || v->Team != u->Team || v->X != x || v->Y != y) continue;
                if ((v->Order != Move && v->Order != Advance && v->Order != Attack && v->Order != Defend && v->Order != Raid && v->Order != Explore) || (v->X == v->TargetX && v->Y == v->TargetY)) return true; // arrived (about to go Idle) counts
            }
            return false;
        }

        // Does the greedy local step (terrain only) get from (x, y) to (tx, ty)?
        static bool GreedyReach(int x, int y, int tx, int ty)
        {
            var layer = NavWorld.Layer;
            while (x != tx || y != ty)
            {
                int cur = Math.Max(Math.Abs(tx - x), Math.Abs(ty - y)), best = cur, bx = x, by = y, gsx = Math.Sign(tx - x), gsy = Math.Sign(ty - y);
                for (int i = -1; i < 8; i++)
                {
                    int dx = i < 0 ? gsx : SkDx[i], dy = i < 0 ? gsy : SkDy[i];
                    if ((dx == 0 && dy == 0) || !layer.CanStep(x, y, dx, dy, NavWorld.Land)) continue;
                    int d = Math.Max(Math.Abs(tx - x - dx), Math.Abs(ty - y - dy));
                    if (d < best) { best = d; bx = x + dx; by = y + dy; }
                }
                if (best >= cur) return false;
                x = bx; y = by;
            }
            return true;
        }

        // The nearest cell (squared distance, then lower y, then lower x) within SkirmishSettleRadius of the unit that no other unit stands on becomes its slot.
        static void Settle(Frame f, Actors* a, WorldUnit* u, NavAgent* ag, AshAndIron.NavCore.FlowField field)
        {
            var c = cs; int w = c.W, bx = u->X, by = u->Y, bd = int.MaxValue, rad = SkirmishSettleRadius + 4 * LPhase(ag->Local), side = 2 * rad + 1; // the search ring widens with every settle
            byte* taken = stackalloc byte[side * side]; for (int i = 0; i < side * side; i++) taken[i] = 0; // slots other friendly walkers already aim at (one pass, derived from the frame)
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i]; if (v == u || v->Hp <= 0 || v->Team != u->Team || (v->Order != Move && v->Order != Advance)) continue;
                int tx = v->TargetX - (u->X - rad), ty = v->TargetY - (u->Y - rad);
                if (tx >= 0 && ty >= 0 && tx < side && ty < side) taken[ty * side + tx] = 1;
            }
            for (int cy = u->Y - rad; cy <= u->Y + rad; cy++)
                for (int cx = u->X - rad; cx <= u->X + rad; cx++)
                {
                    if (!OpenCell(f, cx, cy) || IsChoke(f, cx, cy)) continue; // AI-248b
                    int cell = (cy * w + cx) * 2, occ = c.Ent[cell] + c.Ent[cell + 1];
                    if (cx == u->X && cy == u->Y) occ--;
                    int d = D2(cx, cy, u->X, u->Y);
                    if (occ > 0 || d >= bd || taken[(cy - u->Y + rad) * side + (cx - u->X + rad)] != 0) continue;
                    if (!GreedyReach(u->X, u->Y, cx, cy)) continue; // a settle cell must be reachable by the local step (no wall between)
                    bd = d; bx = cx; by = cy;
                }
            u->TargetX = bx; u->TargetY = by; ag->Best = Math.Min(255, Math.Max(Math.Abs(bx - u->X), Math.Abs(by - u->Y))) | (Math.Max(0, field.CostAt(u->X, u->Y)) << 8); ag->Local = LPack((ag->Local & (0xFF | LocalFlag)), Math.Min(SkirmishMaxSettles + 1, LPhase(ag->Local) + 1), 0);
        }
    }
}
