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
        // AI-326: developer-only ?dshow=1, same gate: the six Dwarf units and two heroes, a Delver beside the Orc Vesha, a Human Peasant and an Orc Peon (closest pair at 36 px), and two Delvers gathering wood.
        public static bool DwarfOn => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("dshow=");
        public static void AddDwarf(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind));
            if (hall == null) return;
            Row(state, hall, new[] { "Delver", "Ironbreaker", "Hammerguard", "Thunderer", "Runebolt Gunner", "Stoneguard" }, 6);
            Row(state, hall, new[] { "Durgan Stoneheart", "Bromm Thunderforge" }, 4);
            Row(state, hall, new[] { "Delver", "Vesha Emberbow", "Peasant", "Peon" }, 8);
            for (var i = 0; i < 2; i++) FirstMatchSimulation.Issue(state, 0, Row(state, hall, new[] { "Delver" }, 10 + i * 2, i * 2 - 3), "Gather", 1, 0, 0);
        }

        // AI-336: developer-only ?eshow=1, same gate: the nine Elf units, both heroes, a Grove Tender beside the Human Peasant, Orc Peon and Dwarf Delver, and two Tenders gathering wood.
        public static bool ElfOn => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("eshow=");
        public static void AddElf(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind));
            if (hall == null) return;
            Row(state, hall, new[] { "Grove Tender", "Bladedancer", "Thorn Guard", "Sylvan Archer", "Forest Sentinel", "Grove Warden" }, 6);
            Row(state, hall, new[] { "Druid", "Woodland Scout", "Thorn Ballista", "Faelar Swiftwind", "Aelindra Dawnsong" }, 4);
            Row(state, hall, new[] { "Grove Tender", "Peasant", "Peon", "Delver" }, 8);
            for (var i = 0; i < 2; i++) FirstMatchSimulation.Issue(state, 0, Row(state, hall, new[] { "Grove Tender" }, 10 + i * 2, i * 2 - 3), "Gather", 1, 0, 0);
        }

        // AI-364: developer-only ?ushow=1 (use with ?seat=undead,human), same gate: the eleven Undead units beside the Hall (?ushow=b instead lists the six non-Hall Undead buildings, a mirror match adds seat 1's in Marigold), a Human Peasant and Orc Peon for scale, and two Thralls gathering wood.
        public static bool UndeadOn => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("ushow=");
        public static void AddUndead(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind));
            if (hall == null) return;
            var url = Application.absoluteURL ?? ""; var buildingsOnly = url.Contains("ushow=b");
            if (!buildingsOnly)
            {
                Row(state, hall, new[] { "Thrall", "Skeleton Warrior", "Ghoul", "Bone Archer", "Grave Marksman", "Grave Wisp" }, 6);
                Row(state, hall, new[] { "Necromancer", "Bone Catapult", "Abomination", "Malachar the Lich", "Vorrak the Deathlord" }, 4);
                Row(state, hall, new[] { "Thrall", "Peasant", "Peon" }, 8);
                for (var i = 0; i < 2; i++) FirstMatchSimulation.Issue(state, 0, Row(state, hall, new[] { "Thrall" }, 10 + i * 2, i * 2 - 3), "Gather", 1, 0, 0);
            }
            var kinds = new[] { "Crypt", "Graveyard", "Bone Spire", "Bone Arsenal", "Dark Sanctum", "Fleshworks" };
            // seat=undead,undead: a second row for seat 1 shows the other seat colour (Marigold) beside Violet.
            for (var t = 0; t < (FirstMatchRaces.RaceOf(state, 1) == FirstMatchRaces.Undead ? 2 : 1); t++)
                for (var i = 0; buildingsOnly && i < kinds.Length; i++)
                {
                    // ?ushow=b: two rows of three per seat, north of the Hall for seat 0 and south for seat 1 (a phone view is about twelve cells wide).
                    var b = new MatchUnit { id = state.nextId++, team = t, kind = kinds[i], x = hall.x - 7 + (i % 3) * 7, y = hall.y + (t == 0 ? 7 + (i / 3) * 7 : -7 - (i / 3) * 7), order = "Idle" };
                    b.targetX = b.x; b.targetY = b.y; b.hp = FirstMatchCombatFx.MaxHp(b);
                    state.buildings.Add(b);
                }
        }

        // AI-319: developer-only ?seat=orc,human (player race, opponent race; the opponent is optional) for the colour captures; the lobby choice is unchanged without it.
        public static MatchSetup SeatOverride(MatchSetup s)
        {
            var url = Application.absoluteURL ?? ""; var at = url.IndexOf("seat=");
            if (!FirstMatchAtlasArt.DevBuild || at < 0) return s;
            var v = url.Substring(at + 5); var end = v.IndexOfAny(new[] { '&', '#' }); if (end >= 0) v = v.Substring(0, end);
            var p = v.Split(','); var o = new MatchSetup { playerRace = p[0], opponentRace = p.Length > 1 ? p[1] : "", difficulty = s.difficulty };
            if (!FirstMatchRaces.IsRace(o.playerRace)) return s;
            FirstMatchSetup.MirrorPlayable = true; // dev capture of a mirror match (two seats of one race)
            return o;
        }

        // AI-319: developer-only ?cshow=1: three own units stand just behind the Hall (north, drawn under its roof) and two behind the nearest tree, for the occlusion silhouette captures.
        public static bool CoverOn => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("cshow=");
        public static void AddCover(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)); if (hall == null) return;
            var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, 0), Role.Blade);
            Unit(state, kind, hall.x - 1, hall.y + 2); Unit(state, kind, hall.x, hall.y + 3); Unit(state, kind, hall.x + 1, hall.y + 2); Unit(state, kind, hall.x + 5, hall.y + 2);
            Unit(state, kind, hall.x - 4, hall.y + 4); Unit(state, kind, hall.x - 3, hall.y + 5); Unit(state, kind, hall.x - 5, hall.y + 4); // behind the tree clump west of the Hall
            var foe = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, 1), Role.Blade); // two seat-1 units beside, to compare the two seat colours in one frame
            Unit(state, foe, hall.x + 4, hall.y - 3, 1); Unit(state, foe, hall.x + 4, hall.y - 5, 1);
        }
        // AI-448: developer-only ?base448=1, same gate: a full base round the Headquarters (two Barracks close behind each other, Range, Smithy, Tower and
        // two Farms) with own soldiers behind the buildings and the nearest trees and a few enemies at the Barracks. ?base448=100 adds a 50 against 50 fight.
        // The fixture crowded_base builds the same base. Use with ?seat=dwarf,human and, for the old look, ?crowd448=0.
        public static bool BaseOn => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("base448=");
        public static void AddBase(MatchState state, int fighters = 0)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)); if (hall == null) return;
            var race = FirstMatchRaces.RaceOf(state, 0); var foe = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state, 1), Role.Blade);
            var roles = new[] { Role.Barracks, Role.Barracks, Role.Range, Role.Smithy, Role.Tower, Role.Farm, Role.Farm };
            var at = new[] { new Vector2Int(6, -2), new Vector2Int(5, 1), new Vector2Int(1, -5), new Vector2Int(1, 5), new Vector2Int(6, 5), new Vector2Int(-3, -3), new Vector2Int(-3, 1) };
            for (var i = 0; i < roles.Length; i++)
            {
                var kind = FirstMatchRaces.Kind(race, roles[i]); if (string.IsNullOrEmpty(kind)) continue;
                var b = new MatchUnit { id = state.nextId++, team = 0, kind = kind, x = hall.x + at[i].x, y = hall.y + at[i].y, order = "Ready" };
                b.targetX = b.x; b.targetY = b.y; b.hp = FirstMatchCombatFx.MaxHp(b); state.buildings.Add(b);
            }
            var blade = FirstMatchRaces.Kind(race, Role.Blade); var ranged = FirstMatchRaces.Kind(race, Role.Ranged);
            foreach (var (x, y) in new[] { (0, 2), (1, 3), (6, 0), (7, 0), (5, 3), (4, 2), (1, -3), (-3, -1), (-2, 3), (6, 7) }) Unit(state, (x + y & 1) == 0 ? blade : ranged, hall.x + x, hall.y + y);
            var placed = 0;
            for (var r = 3; r <= 14 && placed < 5; r++)
                for (var y = hall.y - r; y <= hall.y + r && placed < 5; y++) for (var x = hall.x - r; x <= hall.x + r && placed < 5; x++)
                    if (Mathf.Max(Mathf.Abs(x - hall.x), Mathf.Abs(y - hall.y)) == r && ((x * 7 + y * 3) & 3) == 0 && FirstMatchTerrain.IsPassable(state, x, y) && FirstMatchDeposits.TileResource(state, x, y - 1) == 1) { Unit(state, blade, x, y); placed++; }
            Unit(state, foe, hall.x + 9, hall.y - 2, 1); Unit(state, foe, hall.x + 9, hall.y - 1, 1); Unit(state, foe, hall.x + 7, hall.y + 3, 1);
            for (var i = 0; i < fighters; i++)
            {
                var team = i & 1; var n = i / 2;
                Unit(state, team == 0 ? (n % 3 == 0 ? ranged : blade) : foe, hall.x + (team == 0 ? 2 : 6) + n % 5, hall.y - 6 + n / 5, team);
                state.units[state.units.Count - 1].hp = 100000;
            }
        }

        static void Unit(MatchState state, string kind, int x, int y, int team = 0)
        {
            var u = new MatchUnit { id = state.nextId++, team = team, kind = kind, x = x, y = y, order = "Idle" };
            u.targetX = u.x; u.targetY = u.y; u.hp = FirstMatchCombatFx.MaxHp(u); state.units.Add(u);
        }

        public static void Add(MatchState state)
        {
            var hall = state.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)) ?? state.buildings.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)); // AI-326: any race Hall (was Town Hall only, so ?oshow did nothing for an Orc seat)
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
