using System;

namespace AshAndIron.Game.Rules
{
    // AI-074: Scout training at the Town Hall and the deterministic Explore order. Phaser: economy.ts:90 (85 gold,
    // 110 ticks, 1 population), units.ts (48 HP, speed 148 against Footman 77 gives pace 5), battle.ts:543 and
    // server/match.ts scoutDestination. Sight is 9 cells: Phaser 13 against Footman 7, scaled to Unity's Footman 5.
    // The Hall queue reuses the Hall's own `queued` and `cooldown`, so MatchState gains no field.
    public static class FirstMatchScout
    {
        public const int GoldCost = 85, TrainTicks = 110, Hp = 48, Pace = 5, Sight = 9, SpreadCells = 6, Radius = 7; // AI-138a / D-138-01: Phaser units.ts scout radius 7 (the AI-009 default is 8)
        public const string Kind = FirstMatchRaces.Scout, ExploreOrder = "Explore"; // AI-093: one id in both races

        public static bool IsScout(MatchUnit u) => u != null && FirstMatchRaces.IsScout(u.kind); // AI-161p: by role (a later race fields its own Scout kind)

        // AI-093: the team's headquarters (Headquarters role), so a Great Hall trains Scouts and Peons too.
        public static MatchUnit Hall(MatchState s, int team) => s.units.Find(u => u.team == team && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));

        // Queues one Scout at the team's Town Hall. Returns "" or the notice text; a rejection changes nothing.
        public static string Train(MatchState s, int team)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return "Match ended. Tap NEW to start another match.";
            var hall = Hall(s, team);
            if (hall == null) return "A Town Hall is required to train a Scout.";
            if (!FirstMatchMissions.TrainOpen(s, team, FirstMatchRaces.Trained(s, team, Role.Scout))) return FirstMatchMissions.LockedNotice; // AI-527
            if (s.bank[team * 3] < GoldCost || s.used[team] + s.reserved[team] + 1 > FirstMatchSimulation.PopulationLimit(s, team))
                return "Town Hall, 85 gold and free population required.";
            s.bank[team * 3] -= GoldCost; s.reserved[team]++; FirstMatchTroops.Append(hall, FirstMatchRaces.Trained(s, team, Role.Scout)); // AI-161p: the team's own Scout kind ("Scout" for Human and Orc)
            return "";
        }

        public static string CancelNewest(MatchState s, int team)
        {
            var hall = Hall(s, team);
            // AI-099: the newest slot may be a Peasant; refund by its own cost.
            string newest = hall != null && hall.queued > 0 ? FirstMatchTroops.KindAt(s, hall, hall.queued - 1) : ""; // AI-502
            if (hall == null || !FirstMatchRecruitment.TryCancelNewest(ref hall.queued, ref hall.cooldown, ref s.bank[team * 3], ref s.reserved[team], FirstMatchTroops.GoldCost(FirstMatchTroops.KindAt(s, hall, hall.queued - 1)), FirstMatchTroops.Pop(FirstMatchTroops.KindAt(s, hall, hall.queued - 1)), ref s.bank[team * 3 + 1], FirstMatchTroops.UnitWood(FirstMatchTroops.KindAt(s, hall, hall.queued - 1))))
                return "No queued Scout to cancel.";
            FirstMatchTroops.MaskQueue(hall); FirstMatchKeepTraining.Cancelled(s, team, newest); return "";
        }

        // Called once per step after the Barracks queues. Mirrors AI-009 production: the head waits at full work
        // while population or a free spawn cell is missing.
        public static void ProductionTick(MatchState s)
        {
            for (int i = 0, count = s.units.Count; i < count; i++)
            {
                var hall = s.units[i];
                if (hall.hp <= 0 || !FirstMatchSimulation.IsHeadquarters(hall)) continue;
                FirstMatchTroops.MaskQueue(hall); if (hall.queued <= 0) continue;
                // AI-099: the head's kind sets its work ticks and spawn (Peasant 95, Scout 110), FIFO.
                string kind = FirstMatchTroops.HeadKind(s, hall); int ticks = FirstMatchTroops.TrainTicks(kind);
                if (hall.cooldown < ticks) hall.cooldown++;
                if (hall.cooldown < ticks || s.used[hall.team] + 1 > FirstMatchSimulation.PopulationLimit(s, hall.team)) continue;
                if (!FirstMatchSimulation.TrySpawnCell(s, hall, out var cell)) continue;
                var made = FirstMatchSimulation.Add(s, s.nextId++, hall.team, kind, cell.x, cell.y, FirstMatchTroops.MaxHp(kind) + FirstMatchHeroes.HpBonus(s, hall.team, kind)); FirstMatchStats.Trained(s, hall.team, kind); FirstMatchRally.Apply(s, hall, made); // AI-122
                FirstMatchHeroes.RecordReturn(s, made);
                if (made.order == "Idle" && FirstMatchSimulation.IsWorker(made) && !FirstMatchTwoSeats.HumanSeat(s, made.team)) FirstMatchComputer.WorkerSpawned(s, made); // AI-304: a player's worker stays idle
                hall.cooldown = 0; hall.queued--; FirstMatchTroops.PopHead(hall); s.used[hall.team]++; s.reserved[hall.team] = Math.Max(0, s.reserved[hall.team] - 1);
            }
        }

        // Starts Explore for one Scout. The first target is chosen on the next step from the player's own fog.
        public static void Begin(MatchUnit u) { u.order = ExploreOrder; u.targetX = u.x; u.targetY = u.y; u.work = 0; u.walking = false; }

        // One step of Explore: pick the nearest unexplored reachable cell when needed, then walk toward it.
        public static void Tick(MatchState s, MatchUnit u)
        {
            if (!FirstMatchTwoSeats.HumanSeat(s, u.team)) { u.order = "Idle"; return; } // AI-093: player seat (reads the seat-0 fog)
            bool arrived = u.x == u.targetX && u.y == u.targetY;
            if (arrived || FirstMatchTerrain.Fog(s, u.team, u.targetX, u.targetY) != 0)
            {
                if (!Pick(s, u, out var cell)) { u.order = "Idle"; u.walking = false; u.movement = 0; return; }
                u.targetX = cell.x; u.targetY = cell.y;
            }
            FirstMatchSimulation.Walk(s, u);
        }

        // Nearest by path distance from the Scout, then lower y, then lower x. Candidates are passable cells that are
        // still unexplored in the Human fog. Cells within SpreadCells of another exploring Scout's target are skipped
        // first (Phaser spacing); if nothing else is left they are allowed. Only terrain and the player's own fog and
        // units are read, so hidden Orc state cannot steer it.
        static bool Pick(MatchState s, MatchUnit u, out Cell cell)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int best = int.MaxValue; cell = default;
                int h = FirstMatchTerrain.Height(s), w = FirstMatchTerrain.Width(s); // AI-117b: the map's grid; border cells are never passable on first-land
                for (int y = 1; y < h - 1; y++)
                for (int x = 1; x < w - 1; x++)
                {
                    if (!FirstMatchTerrain.IsPassable(s, x, y) || FirstMatchTerrain.Fog(s, u.team, x, y) != 0) continue;
                    int d = FirstMatchTerrain.Distance(s, x, y, u.x, u.y);
                    if (d < 0 || d >= best || (pass == 0 && Reserved(s, u, x, y))) continue;
                    best = d; cell = new Cell(x, y);
                }
                if (best != int.MaxValue) return true;
            }
            cell = default; return false;
        }

        static bool Reserved(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var v in s.units)
            {
                if (v == self || v.hp <= 0 || v.team != self.team || !IsScout(v) || v.order != ExploreOrder) continue;
                int dx = v.targetX - x, dy = v.targetY - y;
                if (dx * dx + dy * dy < SpreadCells * SpreadCells) return true;
            }
            return false;
        }
    }
}
