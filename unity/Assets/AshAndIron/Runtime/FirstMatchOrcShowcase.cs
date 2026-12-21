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
