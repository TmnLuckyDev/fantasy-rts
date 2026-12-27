using System.Collections.Generic;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // D20 dense passage fixture (AI-024 scene D20). Developer-only entry, never used by the player path or the AI-009
    // fixtures. State is built from constants only and the driver is a pure function of MatchState, so the same start
    // gives the same tick-stamped outcome. Combat, movement and fog stay in the ordinary tick.
    // Once per simulated second the driver (1) tops each side back up to 20 melee units at its spawn block and
    // (2) gives every unit an Attack order on its nearest living enemy (ties: lowest id), which holds density for 300 s.
    public static class FirstMatchDensityFixture
    {
        public const int UnitsPerSide = 20;
        public const int SpawnHumanX = 13, SpawnOrcX = 22, SpawnTopY = 11;
        public const float CameraTargetX = 17.5f, CameraTargetZ = 12.5f;

        // AI-302b: ?foot=1 puts Footmen on both sides (the atlas art exists for the Human Footman only), so the 40-unit fight shows 40 of them.
        public static bool BothFootmen => UnityEngine.Application.absoluteURL != null && UnityEngine.Application.absoluteURL.Contains("foot=1");

        public static void Populate(MatchState state)
        {
            state.units.Clear(); state.buildings.Clear();
            state.nextId = 12;
            AddUnit(state, 1, 0, "Town Hall", 3, 13, FirstMatchRaces.HallHitPoints);
            AddUnit(state, 7, 1, "Great Hall", 32, 13, FirstMatchRaces.HallHitPoints);
            Drive(state);
        }

        public static void Drive(MatchState state)
        {
            for (int team = 0; team < 2; team++)
            {
                int count = 0;
                foreach (var u in state.units) if (u.team == team && u.hp > 0 && IsMelee(u)) count++;
                for (int slot = count; slot < UnitsPerSide; slot++)
                {
                    bool human = team == 0;
                    int id = state.nextId++, column = (id / 4) % 3;
                    AddUnit(state, id, team, human || BothFootmen ? "Footman" : "Grunt",
                        human ? SpawnHumanX - column : SpawnOrcX + column, SpawnTopY + id % 4, human ? 96 : 94);
                }
            }
            foreach (var u in state.units)
            {
                if (u.hp <= 0 || !IsMelee(u)) continue;
                MatchUnit best = null; long bestD = long.MaxValue;
                foreach (var e in state.units)
                {
                    if (e.team == u.team || e.hp <= 0 || !IsMelee(e)) continue;
                    long dx = e.x - u.x, dy = e.y - u.y, d = dx * dx + dy * dy;
                    if (d < bestD || (d == bestD && e.id < best.id)) { best = e; bestD = d; }
                }
                if (best == null) continue;
                u.order = "Attack"; u.work = best.id; u.targetX = best.x; u.targetY = best.y;
            }
        }

        static bool IsMelee(MatchUnit u) => u.kind == "Footman" || u.kind == "Grunt";

        static void AddUnit(MatchState state, int id, int team, string kind, int x, int y, int hp)
        {
            state.units.Add(new MatchUnit { id = id, team = team, kind = kind, x = x, y = y, hp = hp, targetX = x, targetY = y, order = "Idle" });
        }
    }
}
