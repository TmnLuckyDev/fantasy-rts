using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-309b: developer-only ?bshow=1 (with ?art=atlas): after a new match starts, six Human buildings are added around the player's Hall in every state the atlas shows
    // (complete, damaged d1/d2, under construction c1/c2/c3), so the screenshots do not need a 5 minute build order. Never used by the player path, the fixtures or saves of a normal match.
    public static class FirstMatchBuildingShowcase
    {
        // AI-371: ?bshow=4: the Hall at half HP, a Ready tower with an enemy Grunt in range (tower shots), and a Footman far from the camera under attack (off-screen alert).
        static void Base371(MatchState state, MatchUnit hall, string race)
        {
            hall.hp = Mathf.Max(1, Mathf.RoundToInt(FirstMatchCombatFx.MaxHp(hall) * .5f));
            MatchUnit Put(int team, string kind, int x, int y, string order) { var u = new MatchUnit { id = state.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, order = order }; u.hp = FirstMatchCombatFx.MaxHp(u); return u; }
            state.buildings.Add(Put(0, FirstMatchRaces.Kind(race, Role.Tower), hall.x + 5, hall.y, "Ready"));
            state.units.Add(Put(1, "Grunt", hall.x + 7, hall.y + 2, "Idle")); state.units.Add(Put(1, "Grunt", hall.x + 7, hall.y - 2, "Idle"));
            int fx = hall.x < 48 ? hall.x + 26 : hall.x - 26;
            state.units.Add(Put(0, FirstMatchRaces.Kind(race, Role.Worker), fx, hall.y, "Idle"));
            state.units.Add(Put(1, "Grunt", fx + 1, hall.y, "Idle"));
        }

        // AI-312d: it mutates sim state from a URL parameter, so it exists only in the editor and development builds (never a release build; the runtime also skips it in a session match).
        public static bool On => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("bshow=");

        public static void Add(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)); // AI-328: any race Hall
            if (hall == null) return;
            var race = FirstMatchRaces.RaceOf(state, 0); // AI-328: ?seat=orc,human shows the Orc set (bshow works for the seat's own race)
            string K(Role r) => FirstMatchRaces.Kind(race, r);
            if ((Application.absoluteURL ?? "").Contains("bshow=4")) { Base371(state, hall, race); return; } // AI-371
            //                kind             dx  dy  hp-or-work fraction, construction
            // bshow=1: the five other Human buildings complete. bshow=2: construction c1, c2, c3 (top row) and damage d1, d2, d2 (bottom row). Columns 4 cells apart, rows 6.5 above and below the Hall.
            var two = (Application.absoluteURL ?? "").Contains("bshow=2");
            if (two) hall.hp = Mathf.Max(1, Mathf.RoundToInt(FirstMatchCombatFx.MaxHp(hall) * .25f)); // AI-315: the Hall itself shows its d2 (below 35 percent)
            var rows = two ? new (string, int, int, float, bool)[] {
                (K(Role.Range), -4, -6, .15f, true), (K(Role.Farm), 0, -6, .5f, true), (K(Role.Smithy), 4, -6, .85f, true),
                (K(Role.Barracks), -4, 7, .6f, false), (K(Role.Tower), 0, 7, .25f, false), (K(Role.Farm), 4, 7, .25f, false) }
                : new (string, int, int, float, bool)[] {
                (K(Role.Barracks), -4, -6, 1f, false), (K(Role.Tower), 0, -6, 1f, false), (K(Role.Smithy), 4, -6, 1f, false),
                (K(Role.Range), -4, 7, 1f, false), (K(Role.Farm), 4, 7, 1f, false), (K(Role.Elite), 0, 7, 1f, false) }; // AI-328: the Orc Ogre Den (the Human Stables has no atlas and stays default art)
            foreach (var (kind, dx, dy, f, build) in rows)
            {
                var b = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = hall.x + dx, y = hall.y + dy, targetX = hall.x + dx, targetY = hall.y + dy, order = build ? "Building" : "Idle" };
                var max = FirstMatchCombatFx.MaxHp(b);
                b.hp = build ? Mathf.Max(1, Mathf.RoundToInt(max * .2f)) : Mathf.Max(1, Mathf.RoundToInt(max * f));
                if (build) b.work = Mathf.RoundToInt(FirstMatchTroops.BuildTicks(kind) * f);
                state.buildings.Add(b);
            }
            // AI-312d: a sorting proof: a Peasant and a Footman standing behind the Hall (further up the screen, drawn under it) and a Footman in front (drawn over it).
            foreach (var (kind, dx, dy) in new[] { (K(Role.Worker), -1, 2), (K(Role.Blade), 1, 3), (K(Role.Blade), 0, -3) })
            {
                var u = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = hall.x + dx, y = hall.y + dy, targetX = hall.x + dx, targetY = hall.y + dy, order = "Idle" };
                u.hp = FirstMatchCombatFx.MaxHp(u);
                state.units.Add(u);
            }
        }
    }
}
