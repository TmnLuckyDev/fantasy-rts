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

        // AI-376: ?bshow=5 (on top of the bshow=1 base): a worker hammering a foundation, one repairing a damaged Tower, and a mid-game crowd (two Farms, soldiers, idle workers) for the FAR sprite count.
        static void Base376(MatchState state, MatchUnit hall, string race)
        {
            MatchUnit Put(int team, string kind, int x, int y, string order) { var u = new MatchUnit { id = state.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, order = order }; u.hp = FirstMatchCombatFx.MaxHp(u); return u; }
            string worker = FirstMatchRaces.Kind(race, Role.Worker);
            var site = Put(0, FirstMatchRaces.Kind(race, Role.Barracks), hall.x + 10, hall.y - 6, "Building"); site.work = 12; site.hp = Mathf.Max(1, FirstMatchTroops.FoundationHp(site.kind)); state.buildings.Add(site);
            var site2 = Put(0, FirstMatchRaces.Kind(race, Role.Farm), hall.x - 10, hall.y - 6, "Building"); site2.work = 20; site2.hp = Mathf.Max(1, FirstMatchTroops.FoundationHp(site2.kind)); state.buildings.Add(site2);
            var tower = Put(0, FirstMatchRaces.Kind(race, Role.Tower), hall.x + 10, hall.y + 6, "Ready"); tower.hp = Mathf.Max(1, FirstMatchCombatFx.MaxHp(tower) / 2); state.buildings.Add(tower);
            var b1 = Put(0, worker, site.x - 2, site.y, "Build"); b1.work = site.id; state.units.Add(b1);
            var b2 = Put(0, worker, site2.x + 2, site2.y, "Build"); b2.work = site2.id; state.units.Add(b2);
            var r1 = Put(0, worker, tower.x - 2, tower.y, "Repair"); r1.work = tower.id; state.units.Add(r1);
            state.buildings.Add(Put(0, FirstMatchRaces.Kind(race, Role.Farm), hall.x - 10, hall.y + 6, "Ready")); state.buildings.Add(Put(0, FirstMatchRaces.Kind(race, Role.Farm), hall.x - 10, hall.y + 10, "Ready"));
            for (int i = 0; i < 12; i++) state.units.Add(Put(0, i % 3 == 0 ? worker : FirstMatchRaces.Kind(race, Role.Blade), hall.x - 6 + i % 6 * 2, hall.y + 12 + i / 6 * 2, "Idle"));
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
            if ((Application.absoluteURL ?? "").Contains("bshow=5")) Base376(state, hall, race);
            foreach (var (kind, dx, dy) in new[] { (K(Role.Worker), -1, 2), (K(Role.Blade), 1, 3), (K(Role.Blade), 0, -3) })
            {
                var u = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = hall.x + dx, y = hall.y + dy, targetX = hall.x + dx, targetY = hall.y + dy, order = "Idle" };
                u.hp = FirstMatchCombatFx.MaxHp(u);
                state.units.Add(u);
            }
        }
    }
}
