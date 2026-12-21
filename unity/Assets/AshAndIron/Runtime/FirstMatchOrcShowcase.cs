using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-313e: developer-only ?oshow=1 (with ?art=atlas), gated like ?bshow: editor and development builds, never a session (networked) match. After a new match starts it adds,
    // beside the player's Hall, a row of the six Orc atlas units (Peon, Grunt, Spearman, Cleaver, Axe Thrower, Ogre) plus the heroes Gorak and Vesha next to a Human row (Peasant, Footman, Archer, Pikeman, Knight)
    // for the scale check, and two Orc Peons ordered to gather wood. Never used by the player path, the fixtures or the saves of a normal match.
    public static class FirstMatchOrcShowcase
    {
        public static bool On => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("oshow=");

        // AI-319: developer-only ?seat=orc,human (player race, opponent race; the opponent is optional) for the colour captures; the lobby choice is unchanged without it.
        public static MatchSetup SeatOverride(MatchSetup s)
        {
            var url = Application.absoluteURL ?? ""; var at = url.IndexOf("seat=");
            if (!FirstMatchAtlasArt.DevBuild || at < 0) return s;
            var v = url.Substring(at + 5); var end = v.IndexOfAny(new[] { '&', '#' }); if (end >= 0) v = v.Substring(0, end);
            var p = v.Split(','); var o = new MatchSetup { playerRace = p[0], opponentRace = p.Length > 1 ? p[1] : "", difficulty = s.difficulty };
            return FirstMatchRaces.IsRace(o.playerRace) ? o : s;
        }

        // AI-319: developer-only ?cshow=1: three own units stand just behind the Hall (north, drawn under its roof) and two behind the nearest tree, for the occlusion silhouette captures.
        public static bool CoverOn => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("cshow=");
        public static void AddCover(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)); if (hall == null) return;
            var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, 0), Role.Blade);
            Unit(state, kind, hall.x - 1, hall.y + 2); Unit(state, kind, hall.x, hall.y + 3); Unit(state, kind, hall.x + 1, hall.y + 2); Unit(state, kind, hall.x + 5, hall.y + 2);
            var terrain = FirstMatchTerrain.Of(state); if (terrain == null) return;
            var best = -1; int bx = 0, by = 0;
            for (var y = 0; y < terrain.Map.Height; y++) for (var x = 0; x < terrain.Map.Width; x++)
                if (terrain.Map.TileAt(x, y) == MapTile.Forest && ((x + y) & 1) == 0)
                { var d = (x - hall.x) * (x - hall.x) + (y - hall.y) * (y - hall.y); if (d > 36 && (best < 0 || d < best)) { best = d; bx = x; by = y; } }
            if (best >= 0) { Unit(state, kind, bx, by + 1); Unit(state, kind, bx + 1, by + 1); }
        }
        static void Unit(MatchState state, string kind, int x, int y)
        {
            var u = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = x, y = y, order = "Idle" };
            u.targetX = u.x; u.targetY = u.y; u.hp = FirstMatchCombatFx.MaxHp(u); state.units.Add(u);
        }

        public static void Add(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && u.kind == "Town Hall") ?? state.buildings.Find(u => u.team == 0 && u.kind == "Town Hall");
            if (hall == null) return;
            Row(state, hall, new[] { "Peon", "Grunt", "Spearman", "Cleaver", "Axe Thrower", "Ogre" }, 6);
            Row(state, hall, new[] { "Gorak Ironhand", "Vesha Emberbow" }, 4);
            Row(state, hall, new[] { "Peasant", "Footman", "Archer", "Pikeman", "Knight" }, 8);
            for (var i = 0; i < 2; i++)
            {
                var id = Row(state, hall, new[] { "Peon" }, 10 + i * 2, i * 2 - 3);
                FirstMatchSimulation.Issue(state, 0, id, "Gather", 1, 0, 0);
            }
        }

        static int Row(MatchState state, MatchUnit hall, string[] kinds, int dy, int dx0 = -3)
        {
            var last = 0;
            for (var i = 0; i < kinds.Length; i++)
            {
                var u = new MatchUnit { id = state.nextId++, team = 0, kind = kinds[i], x = hall.x + dx0 + i * 2, y = hall.y + dy, order = "Idle" };
                u.targetX = u.x; u.targetY = u.y; u.hp = FirstMatchCombatFx.MaxHp(u);
                state.units.Add(u); last = u.id;
            }
            return last;
        }
    }
}
