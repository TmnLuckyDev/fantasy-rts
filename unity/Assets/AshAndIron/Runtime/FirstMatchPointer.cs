using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-127 PC mouse contract (docs/team/ai-127-desktop-mouse-controls.md). Pure and presentation-only; nothing here is saved.
    //   Left   click selects (own unit, own building, visible enemy for info; empty ground clears, Shift toggles), drag
    //          box-selects without the SELECT mode, and an open placement ghost or an armed card command takes the click first.
    //   Right  a clean release (no drag past the mouse slop) orders the selection by what is under the cursor, as Phaser
    //          battle.ts orderAt; a right drag does nothing. Nothing selected is a no-op.
    //   Middle drag pans. Arrow keys pan, the wheel zooms.
    // Touch keeps its own rules (FirstMatchRuntime.TryWorldTap); AI-110 maps one-finger drag onto the same Box intent.
    public enum PointerOrderKind { None, Move, Advance, Attack, Gather, Resume, Repair, Return }

    public struct PointerOrder
    {
        public PointerOrderKind Kind;
        public string Order;   // the Simulation order sent through FirstMatchCommandCard.Execute ("" for Resume and None)
        public int[] Ids;
        public int X, Y, Target;
        public string Reason;  // why nothing is sent (None), for the AI127_RIGHT log
    }

    internal struct PointerActors
    {
        public bool Any, Workers, Army, Carriers;
    }

    public static class FirstMatchPointer
    {
        public const int Left = 0, Right = 1, Middle = 2;
        public const string NoSelection = "no_selection", NoActor = "no_actor";
        // Own deposits (FirstMatchSimulation.DepositFor team 0): gold, wood, stone. The painted props stand about 1.6 cells
        // tall, so a click on the art lands up to two cells north of the deposit cell.
        static readonly Cell[] OwnDeposits = { new Cell(2, 9), new Cell(2, 17), new Cell(9, 18) };

        public static Cell OwnDeposit(int resource) => OwnDeposits[resource];

        // 0 gold, 1 wood, 2 stone for a click on an own deposit, else -1.
        public static int OwnDepositAt(int x, int y, bool? classic = null)
        {
            bool old = classic ?? FirstMatchDepositInfo.ClassicArt;
            for (int r = 0; r < OwnDeposits.Length; r++)
            {
                if (FirstMatchDepositInfo.Covers(OwnDeposits[r].x - x, OwnDeposits[r].y - y, old && r != 1)) return r;
            }
            return -1;
        }

        // 0 gold, 1 wood, 2 stone for a tap on a deposit: First Land uses the fixed own deposits; a loaded map reads the tiles under
        // the drawing (AI-450: a mine or quarry as FirstMatchDepositInfo.Covers; a forest the tapped cell and two cells north).
        // The Simulation picks the seat's own deposit.
        // The cell a resolved Gather order works: the tapped deposit cell on a loaded map, the fixed own deposit on First Land.
        public static Cell GatherCell(MatchState s, PointerOrder o)
        {
            if (FirstMatchTerrain.Of(s) != null && FirstMatchDeposits.Valid(s, o.X, o.Target)) { FirstMatchDeposits.Decode(o.Target, out int x, out int y); return new Cell(x, y); }
            if (FirstMatchKnownDeposits.SeatOf(s) == 1 && FirstMatchTerrain.Of(s) == null) return new Cell(FirstMatchVisibility.Width - 1 - OwnDeposit(o.X).x, OwnDeposit(o.X).y);
            return OwnDeposit(o.X);
        }

        public static int DepositAt(MatchState s, int x, int y, bool? classic = null) => DepositCellAt(s, x, y, out _, classic);

        // The tapped deposit cell on a loaded map: the nearest Mine, Forest or Quarry cell whose window holds the tap.
        public static int DepositCellAt(MatchState s, int x, int y, out Cell cell, bool? classic = null)
        {
            cell = default;
            bool old = classic ?? FirstMatchDepositInfo.ClassicArt;
            var t = AshAndIron.Game.Rules.FirstMatchTerrain.Of(s);
            if (t == null)
            {   // AI-446: the second player of a room starts in the mirrored corner
                bool east = FirstMatchKnownDeposits.SeatOf(s) == 1; int own = OwnDepositAt(east ? FirstMatchVisibility.Width - 1 - x : x, y, old);
                if (own < 0) return -1;
                var at = OwnDeposits[own]; return FirstMatchKnownDeposits.Hidden(s, east ? FirstMatchVisibility.Width - 1 - at.x : at.x, at.y) ? -1 : own;
            }
            int best = -1, bd = int.MaxValue;
            for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
            {
                int cx = x + dx, cy = y + dy, r = FirstMatchDeposits.TileResource(s, cx, cy);
                if (r < 0 || FirstMatchKnownDeposits.Hidden(s, cx, cy)) continue; // AI-446
                if (r == 1 ? dy < 0 || dx < -1 || dx > 1 : !FirstMatchDepositInfo.Covers(dx, dy, old)) continue;
                int d = dx * dx + dy * dy;
                if (d < bd) { bd = d; best = r; cell = new Cell(cx, cy); }
            }
            return best;
        }

        // AI-450: a tap on a building's own cell (also where the runtime put a tap on its drawing) means the building, not a deposit
        // drawn beside it. An unseen enemy building does not count.
        static bool BuildingAnchor(MatchState s, int x, int y)
        {
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y && (b.team == 0 || FirstMatchTerrain.Fog(s, x, y) == 2)) return true;
            foreach (var u in s.units) if (u.hp > 0 && u.x == x && u.y == y && FirstMatchSimulation.IsHeadquarters(u) && (u.team == 0 || FirstMatchTerrain.Fog(s, x, y) == 2)) return true;
            return false;
        }

        // A visible enemy building (not the Hall, which lives in the unit list) under the click.
        public static MatchUnit EnemyBuildingAt(MatchState s, int x, int y)
        {
            MatchUnit best = null; float bd = 1.1f;
            foreach (var b in s.buildings)
            {
                if (b.team == 0 || b.hp <= 0 || FirstMatchTerrain.Fog(s, b.x, b.y) != 2) continue;
                float d = Vector2.Distance(new Vector2(b.x, b.y), new Vector2(x, y));
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        // AI-148 crowded tap: the selection can attack and the own unit under the tap is already in it (its units stand on the
        // target), so the tap means the visible enemy there (unit first, then building). An own unit outside the selection, or a
        // selection with no combat unit, returns null and keeps the select behaviour.
        public static MatchUnit CrowdedEnemy(MatchState s, List<int> selection, MatchUnit nearest, MatchUnit enemyUnit, int x, int y)
        {
            if (nearest == null || nearest.team != 0 || selection == null || !selection.Contains(nearest.id)) return null;
            if (!Actors(s, selection).Army) return null;
            return enemyUnit != null && enemyUnit.team != 0 && enemyUnit.hp > 0 ? enemyUnit : EnemyBuildingAt(s, x, y);
        }

        // The visible living enemy that a selected unit is ordered to attack, for the target marker; 0 when none.
        public static int AttackTargetOf(MatchState s, List<int> selection)
        {
            foreach (var id in selection)
            {
                var u = FirstMatchSimulation.Find(s, id);
                if (u == null || u.hp <= 0 || u.order != "Attack" || u.work <= 0) continue;
                var t = s.units.Find(e => e.id == u.work && e.team != 0) ?? s.buildings.Find(e => e.id == u.work && e.team != 0);
                if (t != null && t.hp > 0 && FirstMatchSimulation.TeamSees(s, 0, t)) return t.id;
            }
            return 0;
        }

        // AI-205: the selected workers that carry a load, and the own drop-offs (the Hall, a finished Settlement).
        public static int[] Carriers(MatchState s, int[] workers)
        {
            var list = new List<int>();
            foreach (var id in workers) { var u = FirstMatchSimulation.Find(s, id); if (u != null && u.cargo > 0) list.Add(id); }
            return list.ToArray();
        }

        public static bool IsDropOff(MatchUnit b) => b != null && b.team == 0 && b.hp > 0 &&
            (FirstMatchSimulation.IsHeadquarters(b) || (b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Settlement));

        // Right click. `nearest` is the visible unit the Runtime found under the cursor (fog-filtered, rendered feet), or null.
        // Order of checks follows Phaser orderAt: own deposit with workers (gather), own foundation or damaged own building
        // with workers (resume or repair; AI-205: an own Hall or finished Settlement with loaded workers returns the cargo first), a visible enemy unit or building (attack), else the ground (move, or attack-move
        // while ATTACK MOVE is armed). Each unit type takes what fits it: gather, resume and repair go to the workers only,
        // attack and attack-move to the combat units only, move to everyone selected.
        internal static PointerActors Actors(MatchState s, List<int> selection)
        {
            var actors = new PointerActors();
            foreach (var u in s.units)
            {
                if (u.team != 0 || u.hp <= 0 || !selection.Contains(u.id)) continue;
                string type = FirstMatchCommandCard.TypeOf(u);
                actors.Any |= type.Length > 0;
                actors.Army |= type == FirstMatchCommandCard.TypeArmy;
                actors.Workers |= type == FirstMatchCommandCard.TypeWorkers;
                actors.Carriers |= type == FirstMatchCommandCard.TypeWorkers && u.cargo > 0;
            }
            return actors;
        }

        public static PointerOrder Resolve(MatchState s, List<int> selection, int x, int y, MatchUnit nearest, bool advance)
        {
            var order = Describe(s, Actors(s, selection), x, y, nearest, advance);
            return WithActors(s, selection, order);
        }

        // Target resolution needs no arrays. Only a released order asks for the actor IDs.
        internal static PointerOrder WithActors(MatchState s, List<int> selection, PointerOrder order)
        {
            switch (order.Kind)
            {
                case PointerOrderKind.None: order.Ids = System.Array.Empty<int>(); break;
                case PointerOrderKind.Return:
                    order.Ids = Carriers(s, FirstMatchCommandCard.Ids(s, selection, FirstMatchCommandCard.TypeWorkers)); break;
                case PointerOrderKind.Gather:
                case PointerOrderKind.Resume:
                case PointerOrderKind.Repair:
                    order.Ids = FirstMatchCommandCard.Ids(s, selection, FirstMatchCommandCard.TypeWorkers); break;
                case PointerOrderKind.Advance:
                case PointerOrderKind.Attack:
                    order.Ids = FirstMatchCommandCard.Ids(s, selection, FirstMatchCommandCard.TypeArmy);
                    if (FirstMatchCommandCard.OnlySupport(s, order.Ids)) order.Ids = FirstMatchCommandCard.Ids(s, selection, ""); // AI-485: then whoever can strike comes too
                    break;
                default: order.Ids = FirstMatchCommandCard.Ids(s, selection, ""); break;
            }
            return order;
        }

        internal static PointerOrder Describe(MatchState s, PointerActors actors, int x, int y, MatchUnit nearest, bool advance)
        {
            var o = new PointerOrder { Kind = PointerOrderKind.None, Order = "", X = x, Y = y, Reason = "" };
            if (!actors.Any) { o.Reason = NoSelection; return o; }
            if (actors.Workers)
            {
                // With an own unit under the finger the wide classic drawing does not count: the unit stands in front of it.
                bool? wide = nearest == null ? null : (bool?)false;
                int r = DepositCellAt(s, x, y, out var gc, wide);
                if (r >= 0 && (nearest == null || nearest.team == 0) && !BuildingAnchor(s, x, y))
                {
                    o.Kind = PointerOrderKind.Gather; o.Order = "Gather"; o.X = r; o.Y = 1;
                    if (FirstMatchTerrain.Of(s) != null) o.Target = FirstMatchDeposits.Key(gc.x, gc.y) + 1;
                    return o;
                }
                var site = FirstMatchCommandCard.RepairSiteAt(s, x, y);
                if (site != null && (nearest == null || nearest.team == 0))
                {
                    o.X = site.x; o.Y = site.y; o.Target = site.id;
                    if (FirstMatchPlacement.IsFoundation(site)) { o.Kind = PointerOrderKind.Resume; return o; }
                    if (actors.Carriers && IsDropOff(site))
                    { o.Kind = PointerOrderKind.Return; o.Order = FirstMatchSimulation.ReturnOrder; return o; }
                    if (site.hp < FirstMatchSimulation.RepairMaxHp(s, site))
                    { o.Kind = PointerOrderKind.Repair; o.Order = FirstMatchSimulation.RepairOrder; return o; }
                    o.X = x; o.Y = y; o.Target = 0;
                }
            }
            var enemy = nearest != null && nearest.team != 0 && nearest.hp > 0 ? nearest : EnemyBuildingAt(s, x, y);
            if (enemy != null)
            {
                o.Kind = PointerOrderKind.Attack; o.Order = "Attack"; o.X = enemy.x; o.Y = enemy.y; o.Target = enemy.id;
                return o; // With no combat units the simulation supplies the same rejection on release.
            }
            if (advance && actors.Army) { o.Kind = PointerOrderKind.Advance; o.Order = "Advance"; return o; }
            o.Kind = PointerOrderKind.Move; o.Order = "Move"; return o;
        }
    }
}
