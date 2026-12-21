using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-309b: developer-only ?bshow=1 (with ?art=atlas): after a new match starts, six Human buildings are added around the player's Hall in every state the atlas shows
    // (complete, damaged d1/d2, under construction c1/c2/c3), so the screenshots do not need a 5 minute build order. Never used by the player path, the fixtures or saves of a normal match.
    public static class FirstMatchBuildingShowcase
    {
        // AI-312d: it mutates sim state from a URL parameter, so it exists only in the editor and development builds (never a release build; the runtime also skips it in a session match).
        public static bool On => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("bshow=");

        public static void Add(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && u.kind == "Town Hall");
            if (hall == null) return;
            //                kind             dx  dy  hp-or-work fraction, construction
            // bshow=1: the five other Human buildings complete. bshow=2: construction c1, c2, c3 (top row) and damage d1, d2, d2 (bottom row). Columns 4 cells apart, rows 6.5 above and below the Hall.
            var two = (Application.absoluteURL ?? "").Contains("bshow=2");
            if (two) hall.hp = Mathf.Max(1, Mathf.RoundToInt(FirstMatchCombatFx.MaxHp(hall) * .25f)); // AI-315: the Hall itself shows its d2 (below 35 percent)
            var rows = two ? new (string, int, int, float, bool)[] {
                ("Archery Range", -4, -6, .15f, true), ("Farm", 0, -6, .5f, true), ("Blacksmith", 4, -6, .85f, true),
                ("Barracks", -4, 7, .6f, false), ("Guard Tower", 0, 7, .25f, false), ("Farm", 4, 7, .25f, false) }
                : new (string, int, int, float, bool)[] {
                ("Barracks", -4, -6, 1f, false), ("Guard Tower", 0, -6, 1f, false), ("Blacksmith", 4, -6, 1f, false),
                ("Archery Range", -4, 7, 1f, false), ("Farm", 4, 7, 1f, false) };
            foreach (var (kind, dx, dy, f, build) in rows)
            {
                var b = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = hall.x + dx, y = hall.y + dy, targetX = hall.x + dx, targetY = hall.y + dy, order = build ? "Building" : "Idle" };
                var max = FirstMatchCombatFx.MaxHp(b);
                b.hp = build ? Mathf.Max(1, Mathf.RoundToInt(max * .2f)) : Mathf.Max(1, Mathf.RoundToInt(max * f));
                if (build) b.work = Mathf.RoundToInt(FirstMatchTroops.BuildTicks(kind) * f);
                state.buildings.Add(b);
            }
            // AI-312d: a sorting proof: a Peasant and a Footman standing behind the Hall (further up the screen, drawn under it) and a Footman in front (drawn over it).
            foreach (var (kind, dx, dy) in new[] { ("Peasant", -1, 2), ("Footman", 1, 3), ("Footman", 0, -3) })
            {
                var u = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = hall.x + dx, y = hall.y + dy, targetX = hall.x + dx, targetY = hall.y + dy, order = "Idle" };
                u.hp = FirstMatchCombatFx.MaxHp(u);
                state.units.Add(u);
            }
        }
    }
}
