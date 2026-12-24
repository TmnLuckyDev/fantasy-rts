using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-400f: developer-only ?fxshow=1..4, gated like ?bshow (editor and development builds, never a session match): staged effect captures south of
    // the player's Hall. 1 mixed Human against Orc fight, 2 towers shooting, 3 damaged and collapsing buildings and loaded workers, 4 abilities
    // (cast again every few seconds). Never used by the player path, the fixtures or the saves of a normal match.
    public static class FirstMatchFxShowcase
    {
        static string Url => Application.absoluteURL ?? "";
        public static bool On => FirstMatchAtlasArt.DevBuild && Url.Contains("fxshow=");
        static int Scene { get { var at = Url.IndexOf("fxshow=", System.StringComparison.Ordinal); return at >= 0 && at + 7 < Url.Length ? Url[at + 7] - '0' : 0; } }

        static MatchUnit Hall(MatchState s) => s.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind));

        static MatchUnit Put(MatchState s, int team, string kind, int x, int y, string order = "Idle", int hp = 0)
        {
            var u = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, order = order };
            u.targetX = x; u.targetY = y; u.hp = hp > 0 ? hp : FirstMatchRaces.SpawnHp(kind);
            s.units.Add(u); return u;
        }

        static MatchUnit Build(MatchState s, int team, string kind, int x, int y, float health)
        {
            var b = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, order = "Ready" };
            b.targetX = x; b.targetY = y; b.hp = Mathf.Max(1, (int)(FirstMatchCombatFx.MaxHp(b) * health));
            s.buildings.Add(b); return b;
        }

        // The stage is the open road east of the Hall on the default map (south of the Hall is forest).
        const int East = 11, North = 1;
        static int doomedId; // scene 3
        public static Vector2 View(MatchState s) { var hall = Hall(s); return hall == null ? Vector2.zero : new Vector2(hall.x + East, hall.y + North - 2); }

        public static void Add(MatchState s)
        {
            var hall = Hall(s); if (hall == null) return;
            int x = hall.x + East, y = hall.y + North;
            switch (Scene)
            {
                case 1:
                    for (var i = 0; i < 4; i++) { Put(s, 0, "Footman", x - 1, y - 2 + i, "Idle", 900); Put(s, 1, "Grunt", x, y - 2 + i, "Idle", 900); }
                    for (var i = 0; i < 3; i++) { Put(s, 0, "Archer", x - 4, y - 2 + i, "Idle", 900); Put(s, 1, "Spearman", x + 3, y - 2 + i, "Idle", 900); }
                    Put(s, 0, "Crossbowman", x - 4, y + 1, "Idle", 900); Put(s, 1, "Axe Thrower", x + 3, y + 1, "Idle", 900);
                    Put(s, 0, "Siege Engine", x - 5, y - 1, "Idle", 900); Put(s, 1, "Vesha Emberbow", x + 4, y, "Idle", 900);
                    break;
                case 2:
                    Build(s, 0, "Guard Tower", x - 3, y, 1f); Build(s, 0, "Guard Tower", x - 3, y - 5, 1f);
                    for (var i = 0; i < 3; i++) { Put(s, 1, "Grunt", x + 2, y - 1 + i, "Stop", 3000); Put(s, 1, "Grunt", x + 2, y - 6 + i, "Stop", 3000); }
                    break;
                case 3:
                    Build(s, 0, "Barracks", x - 4, y + 1, .6f); Build(s, 0, "Barracks", x, y + 1, .3f); Build(s, 0, "Farm", x + 4, y + 1, .15f);
                    s.units.RemoveAll(u => u.team == 0 && !FirstMatchRaces.IsHeadquarters(u.kind) && !FirstMatchSimulation.IsWorker(u)); // no army to lure the grunts away
                    var doomed = Build(s, 0, "Farm", x - 5, y - 3, .34f); doomedId = doomed.id;
                    for (var i = 0; i < 3; i++) { Put(s, 1, "Grunt", doomed.x + 2, doomed.y - 1 + i, "Stop", 900); }
                    for (var i = 0; i < 6; i++) { var w = Put(s, 0, "Peasant", x + 1 + i % 3 * 2, y - 3 - i / 3 * 2, "Stop"); w.cargo = 10; w.cargoType = i % 3; }
                    break;
                case 4:
                    Put(s, 0, "Aldren the Warden", x - 4, y, "Stop", 3000); Put(s, 0, "Stoneguard", x - 2, y, "Stop", 3000); Put(s, 0, "Forest Sentinel", x, y, "Stop", 3000);
                    Put(s, 0, "Druid", x + 2, y, "Stop", 3000); Put(s, 0, "Footman", x + 3, y, "Stop", 40); Put(s, 0, "Footman", x + 2, y + 1, "Stop", 40);
                    Put(s, 0, "Faelar Swiftwind", x - 4, y - 5, "Stop", 3000); Put(s, 0, "Footman", x - 3, y - 4, "Stop", 900); Put(s, 0, "Footman", x - 5, y - 4, "Stop", 900);
                    Put(s, 0, "Nera the Pathfinder", x + 2, y - 5, "Stop", 3000); Put(s, 1, "Grunt", x + 4, y - 5, "Stop", 3000); Put(s, 1, "Grunt", x + 4, y - 4, "Stop", 3000);
                    break;
            }
        }

        // Scene 4: cast every ability each 3 s (timers and cooldowns cleared first), the wounded stay wounded.
        public static void Tick(MatchState s)
        {
            if (Scene == 3) // the computer would march the staged grunts off: hold them by the doomed farm, then attack it inside the capture burst
            {
                var hall = Hall(s); if (hall == null) return;
                var farm = s.buildings.Find(b => b.id == doomedId);
                var i = 0;
                if (farm != null) foreach (var g in s.units) if (g.team == 1 && g.kind == "Grunt" && g.hp > 500) // the staged three, not the computer's own
                {
                    if (s.tick < 600) { g.x = farm.x + 3; g.y = farm.y - 1 + i++; g.targetX = g.x; g.targetY = g.y; g.order = "Stop"; }
                    else { g.order = "Attack"; g.work = farm.id; g.targetX = farm.x; g.targetY = farm.y; }
                }
            }
            if (Scene != 4 || s.tick % 60 != 20) return;
            s.abilities?.timers?.Clear(); if (s.heroes?.ready != null && s.heroes.ready.Length == 2) { s.heroes.ready[0] = 0; }
            var n = s.units.Count;
            for (var i = 0; i < n; i++)
            {
                var u = s.units[i]; if (u.team != 0 || u.hp <= 0) continue;
                if (u.kind == "Footman" && u.hp < 900) u.hp = 40;
                if (FirstMatchRaces.IsHero(u.kind)) { if (u.kind != "Nera the Pathfinder") FirstMatchHeroes.TryCast(s, 0, u.id, u.x, u.y, out _); }
                else if (FirstMatchAbilities.Has(u.kind)) FirstMatchAbilities.TryCast(s, 0, u.id, out _);
            }
            // War Cry and Arrow Storm share the team's cooldown: Arrow Storm goes 1.5 s later.
        }

        public static void LateTick(MatchState s)
        {
            if (Scene != 4 || s.tick % 60 != 50) return;
            var nera = s.units.Find(u => u.team == 0 && u.kind == "Nera the Pathfinder"); if (nera == null) return;
            if (s.heroes?.ready != null && s.heroes.ready.Length == 2) s.heroes.ready[0] = 0;
            FirstMatchHeroes.TryCast(s, 0, nera.id, nera.x, nera.y, out _);
        }
    }
}
