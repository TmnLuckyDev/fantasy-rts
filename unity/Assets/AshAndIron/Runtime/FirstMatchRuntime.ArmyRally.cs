using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-420: the army rally as ordinary RallySet / RallyClear orders, one per military building; no rule is added. Pure parts first.
    public static class FirstMatchArmyRally
    {
        // Finished own soldier producers. Never the Hall (the workers' rally), never a Port (its rally is a water cell).
        public static bool Military(MatchState s, MatchUnit b)
        {
            if (b == null || b.team != FirstMatchRaces.PlayerTeam || b.hp <= 0 || b.order != "Ready" || !s.buildings.Contains(b)) return false;
            var role = FirstMatchRaces.RoleOf(b.kind);
            return role == Role.Barracks || role == Role.Range || role == Role.Elite;
        }

        public static bool Follows(MatchState s, MatchUnit b) => s.armyRally.on && Military(s, b) && !s.armyRally.own.Contains(b.id);

        public static void Note(MatchArmyRally army, int id, bool own)
        {
            if (!army.seen.Contains(id)) army.seen.Add(id);
            army.own.Remove(id);
            if (own) army.own.Add(id);
        }

        // The orders for the military buildings that have not had the army rally yet (all of them just after it is set), and marks them seen.
        // A building put on the cell since then moves that building's rally to the nearest open cell.
        public static List<MatchCommand> Due(MatchState s)
        {
            var orders = new List<MatchCommand>(); var army = s.armyRally;
            if (!army.on) return orders;
            army.Prune(s);
            foreach (var b in s.buildings)
            {
                if (army.seen.Contains(b.id) || !Military(s, b)) continue;
                army.seen.Add(b.id);
                if (Near(s, army.x, army.y, out int x, out int y)) orders.Add(FirstMatchOrders.Of(MatchCommandKind.RallySet, new[] { b.id }, x, y));
            }
            // AI-485: the Dark Sanctum is not a rally building in the rules, so its new Necromancers are sent by an ordinary Move.
            foreach (var u in s.units)
                if (WalksByOrder(u) && !army.seen.Contains(u.id))
                {
                    army.seen.Add(u.id);
                    if (Near(s, army.x, army.y, out int x, out int y)) orders.Add(FirstMatchOrders.Of(MatchCommandKind.Issue, new[] { u.id }, x, y, 0, "Move"));
                }
            return orders;
        }

        static bool WalksByOrder(MatchUnit u) => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchGroup.IsSupport(u) && FirstMatchRaces.Of(u.kind).Producer == Role.Smithy;

        // Those already standing are left where they are, as the soldiers are.
        public static void Keep(MatchState s) { foreach (var u in s.units) if (WalksByOrder(u) && !s.armyRally.seen.Contains(u.id)) s.armyRally.seen.Add(u.id); }

        static bool Near(MatchState s, int x, int y, out int nx, out int ny)
        {
            for (int ring = 0; ring <= 12; ring++)
                for (int dy = -ring; dy <= ring; dy++)
                    for (int dx = -ring; dx <= ring; dx++)
                        if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) == ring && FirstMatchTerrain.IsPassable(s, x + dx, y + dy)) { nx = x + dx; ny = y + dy; return true; }
            nx = x; ny = y; return false;
        }

        // Turns the army rally off; the buildings that followed it go back to their door rally.
        public static List<MatchCommand> Clear(MatchState s)
        {
            var orders = new List<MatchCommand>(); var army = s.armyRally;
            foreach (var b in s.buildings) if (Follows(s, b)) orders.Add(FirstMatchOrders.Of(MatchCommandKind.RallyClear, new[] { b.id }));
            army.on = false; army.seen.Clear(); army.own.Clear();
            return orders;
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        void RallyHereTap()
        {
            if (armed != FirstMatchCommandCard.ArmRallyHere || !state.armyRally.on) { ToggleArm(FirstMatchCommandCard.ArmRallyHere); return; }
            var orders = FirstMatchArmyRally.Clear(state);
            Disarm();
            notice = "Army rally cleared.";
            Debug.Log("AI420_RALLY clear buildings=" + orders.Count + " tick=" + state.tick);
            SendRally(orders);
        }

        void SetArmyRally(int x, int y)
        {
            // AI-446, AI-078: unexplored ground is taken like open ground; each building gets the nearest open cell (Due)
            bool open = FirstMatchTerrain.IsPassable(state, x, y) || FirstMatchKnownDeposits.Blank(state, x, y);
            if (!open || (state.armyRally.on && x == state.armyRally.x && y == state.armyRally.y))
            {
                if (open) { RallyHereTap(); return; } // a tap on the flag clears it, as a tap on a building clears its own rally
                const string blocked = "Choose a clear rally point on land.";
                Reject(blocked, x, y, true); toast.Show(blocked, Time.unscaledTime); return;
            }
            var army = state.armyRally;
            army.on = true; army.x = x; army.y = y; army.seen.Clear(); army.own.Clear();
            FirstMatchArmyRally.Keep(state);
            var orders = FirstMatchArmyRally.Due(state);
            Disarm(); orderSeq++;
            notice = "Army rally set. New soldiers walk there.";
            AddOrderMark(x, y, false);
            Debug.Log("AI420_RALLY set x=" + x + " y=" + y + " buildings=" + orders.Count + " tick=" + state.tick);
            SendRally(orders);
        }

        void ArmyRallyUpkeep()
        {
            if (state == null || !state.armyRally.on || paused || state.outcome.Length > 0) return;
            var orders = FirstMatchArmyRally.Due(state);
            if (orders.Count == 0) return;
            Debug.Log("AI420_RALLY new buildings=" + orders.Count + " tick=" + state.tick);
            SendRally(orders);
        }

        void SendRally(List<MatchCommand> orders)
        {
            if (orders.Count > 0) Sink.SubmitBatch(orders.ToArray(), results => Save());
            else Save();
        }

        // One flag for the army rally, whatever is selected; cut to the land like the building rally (AI-392).
        void DrawArmyFlag(HudLayout h)
        {
            if (gameCamera == null || !state.armyRally.on) return;
            var p = gameCamera.WorldToScreenPoint(new Vector3(state.armyRally.x + .5f, .4f, state.armyRally.y + .5f));
            if (p.z < 0) return;
            float top = h.TopPixels, bottom = Screen.height - h.BottomPixels, s = h.Scale;
            var at = new Vector2(p.x, Screen.height - p.y);
            var keep = GUI.matrix; GUI.matrix = Matrix4x4.identity;
            var pole = ClipRectToBand(new Rect(at.x - 2 * s, at.y - 32 * s, 4 * s, 32 * s), top, bottom); if (pole.width > 0) GUI.DrawTexture(pole, blackTexture);
            var cloth = ClipRectToBand(new Rect(at.x + 2 * s, at.y - 32 * s, 22 * s, 14 * s), top, bottom); if (cloth.width > 0) GUI.DrawTexture(cloth, armTexture);
            GUI.matrix = keep;
        }
    }
}
