// AI-239 (Q-9, Q-10): movement and group orders of the world, a port of the order families of FirstMatchSimulation that only walk: a single Move or Advance, the group
// Move / Advance / Retreat with its formation slots (GroupSlots, SlotFree), the Raid route walk and the Advance walk. Routing is the shared hop flow field of
// NavWorld (goal, class and NavHash keyed) plus, on the five file maps, the oracle's A* route step in WorldNav; the passage queue stays in WorldSim.Walk / StepBlock.
// Integer logic only; every rule state lives in the Frame (WorldUnit and the NavAgent goal).
// Ships use the water class (AI-245). Target acquisition of Advance and Raid and the Defend
// walk are real since AI-241 (CombatRules.cs); Guard is set only by the computer (AI-247).
namespace Quantum
{
    using System;
    using Photon.Deterministic;

    public static unsafe partial class WorldSim
    {
        public const int GroupSlotSteps = 4, RaidAcquireCells = 3;
        public static readonly string[] RoleNames = { "Worker", "Blade", "Polearm", "Ranged", "Scout", "Headquarters", "Barracks", "Range", "Farm", "Smithy", "Tower", "Wall", "Siege", "Elite", "Heavy", "Vanguard", "Pathfinder", "Marksman", "Settlement", "Port", "Transport", "Warship", "Support" }; // oracle Role enum names
        static readonly int[] RaidWaypointX = { 24, 19, 14, 9 }; // First Land raid route along y = 13 (RaidTick, terrain == null)

        // A cell an order may name: open ground on the map and not blocked in the frame's dynamic blocker layer (Global->NavMask, land bit). The oracle has only the static
        // rule (FirstMatchTerrain.IsPassable); NavMask equals the static map until buildings and walls write it (AI-238), so both agree today. Out of bounds is closed.
        public static bool OpenCell(Frame f, int x, int y)
        {
            var nav = Nav(f);
            return nav.Passable(x, y) && (f.Global->NavMask[y * nav.W + x] & (1 << NavWorld.Land)) != 0;
        }

        // AI-240: the oracle's occupancy policy for a cell, separate from detecting a concealed actor.
        static bool SeatSeesCell(Frame f, int team, int x, int y) => WorldFog.SeesCell(f, team, x, y);

        static void ClearDefend(WorldUnit* u) { if (u->Order == Defend) { u->Cargo = 0; u->Queued = 0; } } // F-076-01: Defend borrows Cargo (anchor) and Queued (expiry)
        static bool IsShip(int role) => role == WorldRules.Transport || role == WorldRules.Warship;
        static int TravelClass(WorldUnit* u) => IsShip(u->Role) ? NavWorld.Water : NavWorld.Land;
        static bool TravelOpen(Frame f, WorldUnit* u, int x, int y) => IsShip(u->Role) ? Nav(f).Map.IsWater(x, y) : OpenCell(f, x, y);

        // Single Move or Advance (FirstMatchSimulation.Issue): an Advance needs a combat unit, the cell must be open land.
        static string IssueMove(Frame f, WorldUnit* u, string order, int x, int y)
        {
            if (order == "Advance" && !WorldRules.IsCombat(u->Role)) return "not_combat";
            if (!TravelOpen(f, u, x, y)) return "blocked";
            ClearDefend(u); u->Order = order == "Advance" ? Advance : Move; u->TargetX = x; u->TargetY = y; u->Work = 0; ClearHold(f, u); return "";
        }

        static int IndexOf(Actors* a, int id)
        {
            int lo = 0, hi = a->N - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1, v = a->A[mid]->Id; if (v == id) return mid; if (v < id) lo = mid + 1; else hi = mid - 1; }
            return -1;
        }

        // Group Move, Advance or Retreat, accepted as a whole: every unit gets its own slot near the destination and a plain Move (Advance for a combat unit under an Advance
        // order) that replaces its previous order. Slots: free cells within GroupSlotSteps path steps of the destination, nearest by path, then squared distance, then lower y,
        // then lower x. The nearest unit by path to the destination (ties by lower id) takes the nearest slot. A group of more than the free slots (at most 81) is refused "no_room".
        static string GroupMove(Frame f, Actors* a, int team, System.Collections.Generic.List<IntPtr> group, string order, int x, int y)
        {
            bool ships = IsShip(((WorldUnit*)group[0])->Role);
            foreach (var p in group) if (IsShip(((WorldUnit*)p)->Role) != ships) return "blocked_destination";
            if (ships && order == "Retreat") return "blocked_destination";
            var nav = ships ? Nav(f).Water : Nav(f);
            if (order == "Retreat")
            {
                WorldUnit* hq = null;
                for (int i = 0; i < a->N && hq == null; i++) { var v = a->A[i]; if (v->Team == team && v->Hp > 0 && v->Role == WorldRules.Headquarters) hq = v; }
                if (hq == null) return "no_headquarters";
                x = hq->X; y = hq->Y;
            }
            else if (ships ? !nav.Passable(x, y) : !OpenCell(f, x, y)) return "blocked_destination";
            if (!ships && f.Global->WNavRuleset == 1) return SkirmishGroupMove(f, a, team, group, order, x, y); // AI-248a: FF-to-SLOT, no 81-unit refusal

            int n = group.Count;
            bool* inGroup = stackalloc bool[MaxActors]; for (int i = 0; i < a->N; i++) inGroup[i] = false;
            foreach (var p in group) { int at = IndexOf(a, ((WorldUnit*)p)->Id); if (at >= 0) inGroup[at] = true; }

            int side = 2 * GroupSlotSteps + 1; var keys = new long[side * side]; int slots = 0;
            for (int cy = y - GroupSlotSteps; cy <= y + GroupSlotSteps; cy++)
                for (int cx = x - GroupSlotSteps; cx <= x + GroupSlotSteps; cx++)
                {
                    if (ships ? !nav.Passable(cx, cy) : !OpenCell(f, cx, cy)) continue;
                    int d = nav.Distance(cx, cy, x, y);
                    if (d < 0 || d > GroupSlotSteps || !SlotFree(f, a, team, inGroup, cx, cy)) continue;
                    keys[slots++] = ((long)d << 40) | ((long)((cx - x) * (cx - x) + (cy - y) * (cy - y)) << 20) | (long)SeatOrder(nav, team, cx, cy);
                }
            if (slots < n) return "no_room";
            Array.Sort(keys, 0, slots);
            for (int i = 0; i < slots; i++) { int low = (int)(keys[i] & 0xFFFFF); keys[i] += SeatOrder(nav, team, low & 1023, low >> 10) - low; } // AI-408: back to the cell (SeatOrder is its own inverse)
            if (order != "Retreat") keys = Spaced(keys, slots, n); // AI-382: visible spacing between the slots

            var order2 = new long[n]; var units = new IntPtr[n];
            for (int i = 0; i < n; i++) { var u = (WorldUnit*)group[i]; units[i] = group[i]; order2[i] = ((long)(nav.Distance(u->X, u->Y, x, y) + 1) << 32) | (uint)u->Id; } // distance -1 (unreachable) sorts first, as the oracle's int compare
            Array.Sort(order2, units);
            for (int i = 0; i < n; i++)
            {
                var u = (WorldUnit*)units[i]; long k = keys[i];
                ClearDefend(u); u->Order = order == "Advance" && WorldRules.IsCombat(u->Role) ? Advance : Move;
                u->TargetX = (int)(k & 1023); u->TargetY = (int)((k >> 10) & 1023); u->Work = 0;
                ClearHold(f, u); // a queued stride resumes next tick, never carries a wait
            }
            return "";
        }

        // A slot cell is free of structures, of friendly units outside the group and of the destination of another friendly Move or Advance; a hostile unit or structure on it counts
        // while the seat can see it (AI-240).
        static bool SlotFree(Frame f, Actors* a, int team, bool* inGroup, int x, int y)
        {
            bool seen = SeatSeesCell(f, team, x, y);
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i]; if (v->Hp <= 0 || inGroup[i]) continue;
                if (v->Team != team) { if (seen && v->X == x && v->Y == y && WorldFog.PassesAmbush(f, team, v)) return false; continue; } // AI-240
                if ((v->X == x && v->Y == y) || ((v->Order == Move || v->Order == Advance) && v->TargetX == x && v->TargetY == y)) return false;
            }
            return true;
        }

        // Advance (attack-move): the order keeps its destination in TargetX/Y. Target acquisition, strike and close-in are AdvanceTick in CombatRules.cs (AI-241).
        // AI-241: AdvanceTick (target acquisition, strike, close in) is in CombatRules.cs.

        // Raid: a target first (RaidTarget, AI-241: the nearest hostile combat unit within RaidAcquireCells, the enemy Hall once the route is done and it is seen); with none, on First Land
        // the route y = 13 through x 24, 19, 14, 9 (Work = waypoint index), on a file map the start cell of the enemy seat's Hall; within RaidAcquireCells of it (Work = 4) the route is done
        // and the raider holds until a target shows. (The Hard raider's worker preference belongs to the computer, AI-247.)
        static void RaidTick(Frame f, Actors* a, WorldUnit* u)
        {
            var nav = Nav(f);
            var target = RaidTarget(f, a, u); // AI-241: the nearest hostile combat unit within RaidAcquireCells, else the enemy Hall once the route is done and it is seen
            if (target != null)
            {
                if (Reaches(f, u, u->X, u->Y, target)) { if (u->Cooldown == 0) Strike(f, a, u, target); return; }
                if (u->FightHome == 0 && WorldRules.IsCombat(target->Role)) u->FightHome = HomeOf(f, u); // AI-454
                u->TargetX = target->X; u->TargetY = target->Y; Walk(f, a, u); return;
            }
            if (u->Work >= 4)
            {   // AI-466: as in the oracle, a finished route has no step left to take
                if (MayDropAnchor(f, a, u))
                {
                    int gx = RaidWaypointX[3], gy = 13; if (nav.Route) nav.Base(1 - u->Team, out gx, out gy);
                    int stride = AnchorStride(f), h = u->FightHome - 1;
                    if (D2(u->X, u->Y, gx, gy) < D2(h % stride, h / stride, gx, gy)) u->FightHome = 0;
                }
                return;
            }
            if (!nav.Route)
            {
                u->TargetX = RaidWaypointX[u->Work]; u->TargetY = 13;
                if (u->X == u->TargetX && u->Y == u->TargetY) u->Work++; else Walk(f, a, u, -1, MayDropAnchor(f, a, u));
                return;
            }
            nav.Base(1 - u->Team, out int bx, out int by);
            u->TargetX = bx; u->TargetY = by;
            if ((u->X - bx) * (u->X - bx) + (u->Y - by) * (u->Y - by) <= RaidAcquireCells * RaidAcquireCells) u->Work = 4; else Walk(f, a, u, -1, MayDropAnchor(f, a, u));
        }
    }
}
