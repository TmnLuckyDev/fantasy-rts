using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-036: the 20 Hz match step and player intents, moved out of FirstMatchRuntime so Editor fixtures drive the
    // exact code the player runs. Pure integer state in MatchState; presentation only reads it.
    public static partial class FirstMatchSimulation
    {
        public const int ThinkInterval = 20, RaidStartTick = 3600, RaidAcquireCells = 3, ProductionTicks = 95;
        const int SpawnSearchCells = 4, ShipSpawnCells = 6;

        // AI-093 step 2: the default setup (Human vs Orc, Normal); the same state as before the seats block existed.
        public static MatchState NewMatch() => NewMatch(new MatchSetup());

        // AI-105: the first-land default settings; NewMatch(setup) == NewMatch(setup, null).
        public static MatchState NewMatch(MatchSetup setup) => NewMatch(setup, null);

        // Starts the setup as resolved by FirstMatchRaces.Resolve and the settings as resolved by FirstMatchSettings.Resolve
        // (null or unknown fields fall back field by field); never throws. Defaults give the AI-009 start byte for byte.
        public static MatchState NewMatch(MatchSetup setup, MatchSettings settings)
        {
            var s = NewMatchCore(setup, settings);
            if (setup != null && !setup.computerSeat1) FirstMatchTwoSeats.Enable(s); // AI-222 (Q-P5): seat 1 is a second human
            else FirstMatchComputer.InitializeStrategy(s);
            StartHeroes(s); // AI-459
            if (setup != null) FirstMatchKits.Apply(s, setup.loadout0, setup.loadout1, setup.standardKit); // AI-301c; AI-301i
            return s;
        }

        static MatchState NewMatchCore(MatchSetup setup, MatchSettings settings)
        {
            var s = new MatchState(); s.units.Clear(); s.buildings.Clear();
            s.seats = FirstMatchRaces.SeatsFor(setup); // before Spawn: names and HP come from the seat races
            s.settings = FirstMatchSettings.ResolveForStart(settings);
            if (s.settings.map != FirstMatchSettings.FirstLand) // AI-143: a map the data can load starts the skirmish; else first-land as before
            {
                var terrain = FirstMatchMaps.Get(s.settings.map);
                if (terrain != null) return NewSkirmish(s, terrain);
                s.settings.map = FirstMatchSettings.FirstLand;
            }
            s.bank = FirstMatchSettings.StartBank(s.settings); // AI-105 (D-105-01, D-133-04)
            // AI-009 seat start (D6): ids, cells and roles by seat; names and HP from the seat's race (FirstMatchRaces).
            // AI-393: the workers that stood behind a Hall stand beside it, at the same walking distance to the resource they stand by.
            const int p = FirstMatchRaces.PlayerTeam, c = FirstMatchRaces.ComputerTeam;
            Spawn(s, 1, p, Role.Headquarters, 5, 13); Spawn(s, 2, p, Role.Worker, 4, 10); Spawn(s, 3, p, Role.Worker, 1, 16); Spawn(s, 4, p, Role.Worker, 8, 15); Spawn(s, 5, p, Role.Blade, 8, 12); Spawn(s, 6, p, Role.Blade, 8, 14);
            Spawn(s, 7, c, Role.Headquarters, 30, 13); Spawn(s, 8, c, Role.Worker, 31, 10); Spawn(s, 9, c, Role.Worker, 34, 16); Spawn(s, 10, c, Role.Worker, 27, 15); Spawn(s, 11, c, Role.Blade, 27, 12);
            s.humanVisibility = FirstMatchTerrain.EnsureFog(s); // AI-117b: sized from the map; first-land unchanged
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchStats.Ensure(s);
            FirstMatchMissiles.Ensure(s); // AI-091
            FirstMatchProgression.Start(s); // AI-130: halls 1, no research; the flag comes from settings
            FirstMatchDeposits.Ensure(s); // AI-118
            return s;
        }

        // The offline lesson opts in through its map setting. A missing map cannot start a lesson.
        public static MatchState NewPractice()
        {
            var terrain = FirstMatchMaps.Get(FirstMatchMaps.Practice);
            if (terrain == null) return null;

            const int p = FirstMatchRaces.PlayerTeam, c = FirstMatchRaces.ComputerTeam;
            var s = new MatchState { seats = FirstMatchRaces.SeatsFor(new MatchSetup { computerSeat1 = false }) };
            s.settings = FirstMatchSettings.Defaults();
            s.settings.map = FirstMatchMaps.Practice;
            s.settings.starting = new[] { 5 * FirstMatchEconomy.FootmanGoldCost, FirstMatchEconomy.BarracksWoodCost, FirstMatchEconomy.BarracksStoneCost };
            s.bank = FirstMatchSettings.StartBank(s.settings);
            terrain.Base(p, out int px, out int py);
            terrain.Base(c, out int cx, out int cy);
            Spawn(s, 1, p, Role.Headquarters, px, py);
            Spawn(s, 2, p, Role.Worker, px - 3, py - 1);
            Spawn(s, 3, p, Role.Worker, px - 3, py);
            Spawn(s, 4, p, Role.Worker, px - 3, py + 1);
            Spawn(s, 5, p, Role.Vanguard, px + 3, py - 2);
            Spawn(s, 7, c, Role.Headquarters, cx, cy);
            Find(s, 7).fightUntil = int.MaxValue; // AI-480: the practice camp never shoots
            s.used = new[] { 3 * FirstMatchTroops.Pop(FirstMatchRaces.Peasant) + FirstMatchTroops.Pop(Find(s, 5).kind), 0 };
            FirstMatchTwoSeats.Enable(s);
            FirstMatchStats.Ensure(s);
            FirstMatchMissiles.Ensure(s);
            FirstMatchProgression.Start(s);
            FirstMatchDeposits.Ensure(s);
            return s;
        }

        // AI-117b test start (D-133-08): the AI-009 seat roster (same ids, roles and offsets from each Hall; seat 1 keeps its
        // first-land mirror) placed at the map's fixed bases, seat 0 west. settings.map must name a map that loads, else this is
        // NewMatch(setup, settings). The other settings resolve as NewMatch does (Validate still rejects the map, so the menu
        // cannot reach this; AI-143 owns the skirmish start). The save stores settings.map only.
        // det-ok: Fixed roster offsets, read by spawn index.
        public static readonly int[] RosterOffsets = { -1, -3, -1, 3, 2, 2, 3, -1, 3, 1, 1, -3, 1, 3, -2, 2, -3, -1 }; // ids 2..6, then 8..11
        public static MatchState NewMatchOnMap(MatchSetup setup, MatchSettings settings)
        {
            if (settings?.map == FirstMatchMaps.Practice) return NewMatch(setup, settings);
            var terrain = FirstMatchMaps.Get(settings?.map);
            if (terrain == null || settings.map == FirstMatchSettings.FirstLand) return NewMatch(setup, settings);
            var s = new MatchState(); s.units.Clear(); s.buildings.Clear();
            s.seats = FirstMatchRaces.SeatsFor(setup);
            s.settings = FirstMatchSettings.ResolveForStart(settings); s.settings.map = terrain.Map.Id; s.bank = FirstMatchSettings.StartBank(s.settings);
            const int p = FirstMatchRaces.PlayerTeam, c = FirstMatchRaces.ComputerTeam;
            terrain.Base(p, out int px, out int py); terrain.Base(c, out int cx, out int cy);
            var o = RosterOffsets;
            Spawn(s, 1, p, Role.Headquarters, px, py); Spawn(s, 2, p, Role.Worker, px + o[0], py + o[1]); Spawn(s, 3, p, Role.Worker, px + o[2], py + o[3]); Spawn(s, 4, p, Role.Worker, px + o[4], py + o[5]); Spawn(s, 5, p, Role.Blade, px + o[6], py + o[7]); Spawn(s, 6, p, Role.Blade, px + o[8], py + o[9]);
            Spawn(s, 7, c, Role.Headquarters, cx, cy); Spawn(s, 8, c, Role.Worker, cx + o[10], cy + o[11]); Spawn(s, 9, c, Role.Worker, cx + o[12], cy + o[13]); Spawn(s, 10, c, Role.Worker, cx + o[14], cy + o[15]); Spawn(s, 11, c, Role.Blade, cx + o[16], cy + o[17]);
            s.humanVisibility = FirstMatchTerrain.EnsureFog(s);
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchStats.Ensure(s);
            FirstMatchMissiles.Ensure(s);
            FirstMatchProgression.Start(s);
            FirstMatchDeposits.Ensure(s); // AI-118
            if (setup != null && !setup.computerSeat1) FirstMatchTwoSeats.Enable(s); // AI-222
            else FirstMatchComputer.InitializeStrategy(s);
            StartHeroes(s); // AI-459
            return s;
        }

        // AI-459: with a starting hero each side gets one living level 1 hero beside its Hall, after the roster (so every earlier id and cell
        // stays). A human seat takes its chosen kind, the computer the kind it would recruit. First Land: fixed mirrored cells; a map: 3 cells
        // out on the soldiers' side and 2 toward the camera (the same rule for both seats, WorldSim.StartHeroes).
        const int HeroSideCells = 3, HeroDepthCells = -2;
        static void StartHeroes(MatchState s)
        {
            if (!FirstMatchSettings.HeroStart(s)) return;
            var t = FirstMatchTerrain.Of(s);
            for (int team = 0; team < 2; team++)
            {
                if (team == FirstMatchRaces.ComputerTeam && !FirstMatchTwoSeats.Human1(s)) s.settings.heroes[team] = FirstMatchComputer.HeroRole(s) == Role.Pathfinder ? 1 : 0;
                Role role = s.settings.heroes[team] == 1 ? Role.Pathfinder : Role.Vanguard;
                int x = team == 0 ? 7 : 28, y = 11;
                if (t != null) StartCell(s, t, team, role, HeroSideCells, HeroDepthCells, out x, out y);
                Spawn(s, s.nextId, team, role, x, y); s.nextId++;
                s.used[team] += FirstMatchTroops.Pop(FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role));
            }
            FirstMatchTerrain.RecomputeFog(s);
        }

        // AI-143 (D-133-02): the Phaser skirmish start (match.ts:152-172) on a loaded map: the Hall, 3 workers, 3 Blades, 2 Ranged
        // and 1 Polearm per seat, the same bank for both (StartBank), at the map's fixed bases (seat 0 west).
        // Ids keep the AI-009 ones (Hall 1/7, workers 2..4/8..10, Blades 5,6/11); the new units follow from 12. Population 9 of 10.
        // AI-393 start cells: nobody stands behind the Hall's drawing (the camera looks from the south; the Hall covers |dx| <= 2 to the north).
        // Offsets are in the seat-0 frame; seat 1 is their point mirror, like the maps, so both seats walk the same distances.
        // Workers stand together beside the Hall (|dx| 3, then 4, 5) on the side of their nearest gold. A worker row (dx, dy) here is a
        // reference cell, not the start cell: the worker starts at the same walking distance to that gold as the reference (AI-143's start),
        // so the first delivery keeps its timing. Soldiers stand on the other side, dx counted away from the gold, a free cell between them
        // (Ranged behind at 4, Polearm and two Blades in front at 6; this spread also keeps the Normal computer's economy growing, AI-381).
        // The door cell and the default rally cell stay free. A taken or blocked cell resolves to the nearest free open cell (ties by y then x).
        // (role, dx, dy, player id, computer id); the list order is the id order, so the units list is sorted by id.
        // det-ok: Fixed Skirmish start offsets in roster order.
        static readonly int[] SkirmishRoster =
        {
            (int)Role.Headquarters, 0, 0, 1, 7,
            (int)Role.Worker, -1, 1, 2, 8, (int)Role.Worker, 0, 2, 3, 9, (int)Role.Worker, 1, 2, 4, 10,
            (int)Role.Blade, 6, 1, 5, 11, (int)Role.Blade, 4, -1, 6, 16, (int)Role.Blade, 6, -3, 12, 17,
            (int)Role.Ranged, 4, 1, 13, 18, (int)Role.Ranged, 4, -3, 14, 19, (int)Role.Polearm, 6, -1, 15, 20
        };
        const int StartBeside = 3, StartColumns = 3, StartReach = 3;
        public const int SkirmishFirstFreeId = 21, SkirmishUsed = 9;

        static MatchState NewSkirmish(MatchState s, MapTerrain terrain)
        {
            s.settings.map = terrain.Map.Id; s.bank = FirstMatchSettings.StartBank(s.settings);
            var rows = new List<int[]>(); // id, team, role, cell x, cell y
            for (int team = 0; team < 2; team++)
                for (int i = 0; i < SkirmishRoster.Length; i += 5)
                    rows.Add(new[] { SkirmishRoster[i + 3 + team], team, SkirmishRoster[i], SkirmishRoster[i + 1], SkirmishRoster[i + 2] });
            rows.Sort((a, b) => a[0].CompareTo(b[0]));
            foreach (var r in rows)
            {
                StartCell(s, terrain, r[1], (Role)r[2], r[3], r[4], out int x, out int y);
                Spawn(s, r[0], r[1], (Role)r[2], x, y);
            }
            s.nextId = SkirmishFirstFreeId; s.used = new[] { SkirmishUsed, SkirmishUsed };
            s.humanVisibility = FirstMatchTerrain.EnsureFog(s);
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchStats.Ensure(s);
            FirstMatchMissiles.Ensure(s);
            FirstMatchProgression.Start(s);
            FirstMatchDeposits.Ensure(s); // AI-118
            return s;
        }

        // AI-393: the start cell of one roster row. The same rule is WorldSim.StartCell in the Quantum world.
        static void StartCell(MatchState s, MapTerrain t, int team, Role role, int rx, int ry, out int x, out int y)
        {
            t.Base(team, out int bx, out int by); int dir = team == 0 ? 1 : -1, facing = bx < t.Width / 2 ? 1 : -1;
            if (role == Role.Headquarters) { SpawnCell(s, t, bx, by, bx, by, 0, out x, out y); return; }
            DepositFor(s, team, 0, out int gx, out int gy);
            int vx = (gx - bx) * dir, vy = (gy - by) * dir, side = vx > 0 ? 1 : -1;
            if (role != Role.Worker) { SpawnCell(s, t, bx - side * rx * dir, by + ry * dir, bx, by, facing, out x, out y); return; }
            int walk = Math.Max(Math.Abs(vx - rx), Math.Abs(vy - ry)), dy = Math.Clamp(vy >= 0 ? vy - walk : vy + walk, -StartReach, StartReach);
            y = by + dy * dir;
            for (int c = StartBeside; c < StartBeside + StartColumns; c++)
            {
                x = bx + side * c * dir;
                if (t.IsPassable(x, y) && !Occupied(s, x, y) && !StartReserved(x, y, bx, by, facing)) return;
            }
            SpawnCell(s, t, bx + side * StartBeside * dir, y, bx, by, facing, out x, out y);
        }

        // The door cell (2 cells toward the map centre, TryHeroSlot) and the default rally cell (FirstMatchSpread.RallyAhead) of the Hall; facing 0 = none.
        static bool StartReserved(int x, int y, int bx, int by, int facing) => facing != 0 && y == by && (x == bx + 2 * facing || x == bx + FirstMatchSpread.RallyAhead * facing);

        // The wanted cell, else the nearest free open cell within SpawnSearchCells (ties by y then x).
        static void SpawnCell(MatchState s, MapTerrain t, int wx, int wy, int bx, int by, int facing, out int x, out int y)
        {
            x = wx; y = wy; int best = int.MaxValue;
            if (t.IsPassable(wx, wy) && !Occupied(s, wx, wy) && !StartReserved(wx, wy, bx, by, facing)) return;
            for (int cy = wy - SpawnSearchCells; cy <= wy + SpawnSearchCells; cy++)
            for (int cx = wx - SpawnSearchCells; cx <= wx + SpawnSearchCells; cx++)
            {
                int d = (cx - wx) * (cx - wx) + (cy - wy) * (cy - wy);
                if (d >= best || !t.IsPassable(cx, cy) || Occupied(s, cx, cy) || StartReserved(cx, cy, bx, by, facing)) continue;
                best = d; x = cx; y = cy;
            }
        }

        public static MatchUnit Add(MatchState s, int id, int team, string kind, int x, int y, int hp)
        { var u = new MatchUnit { id = id, team = team, kind = kind, x = x, y = y, hp = hp, targetX = x, targetY = y, order = "Idle" }; s.units.Add(u); return u; }

        static void Spawn(MatchState s, int id, int team, Role role, int x, int y)
        { var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role); Add(s, id, team, kind, x, y, FirstMatchRaces.SpawnHp(kind)); }

        // Validates and applies one player intent for `team`. Returns "" when accepted, otherwise the rejection text;
        // a rejection leaves the state unchanged.
        public static string Issue(MatchState s, int team, int unitId, string order, int x, int y, int target)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return "Match ended. Tap NEW to start another match.";
            var u = Find(s, unitId);
            if (u == null || u.team != team || u.hp <= 0) return "Select a unit first.";
            if (IsHeadquarters(u)) return "Headquarters cannot take that order.";
            if (order == RepairOrder) return TryRepair(s, team, new[] { unitId }, target, out _);
            if (order == FirstMatchFerry.BoardOrder || order == FirstMatchFerry.UnloadOrder) return IssueGroup(s, team, new[] { unitId }, order, x, y, out _, target); // AI-163c
            if (order == ReturnOrder) return IssueGroup(s, team, new[] { unitId }, order, x, y, out _); // AI-205
            if (order == "Gather")
            {
                if (!IsWorker(u)) return "Only Peasants and Peons can gather.";
                u.order = "Gather"; u.resource = Math.Clamp(x, 0, 2); u.work = 0; u.cooldown = FirstMatchDeposits.Valid(s, u.resource, target) ? target : 0; ClearHold(u); return "";
            }
            if (order == FirstMatchScout.ExploreOrder)
            {
                if (!FirstMatchScout.IsScout(u)) return "Only Scouts can explore.";
                FirstMatchScout.Begin(u); ClearHold(u); return "";
            }
            if (order == "Stop") { ClearDefend(u); u.order = "Stop"; u.targetX = u.x; u.targetY = u.y; u.work = 0; ClearHold(u); return ""; }
            if (order == "Attack")
            {
                if (!IsCombat(u) && !IsWorker(u)) return "Only Footmen and Grunts can attack."; // AI-320: workers fight too
                // AI-127a / AI-147 (Phaser match.ts:484-487): any visible enemy entity is a target, workers, Scouts and foundations
                // included; own entities are not.
                var enemy = s.units.Find(e => e.id == target && e.team != u.team) ?? s.buildings.Find(e => e.id == target && e.team != u.team);
                if (enemy == null) return "That target cannot be attacked.";
                if (enemy.hp <= 0 || !TeamSeesCell(s, u.team, enemy.x, enemy.y) || !FirstMatchVisibility.PassesAmbush(s, u.team, enemy, u)) return "Target is hidden by fog. Scout it again.";
                FirstMatchKits.ResumeCombat(s, u); ClearDefend(u); u.order = "Attack"; u.targetX = enemy.x; u.targetY = enemy.y; u.work = target; if (u.fightTarget == 0) u.fightHome = 0; return ""; // AI-466: the chase anchor goes; the stride count stays
            }
            if (order == "Advance" && !IsCombat(u)) return "Only Footmen and Grunts can attack-move.";
            if (order != "Move" && order != "Advance") return "Unknown order.";
            // R17-U09: only open land inside the map; rock and resource cells are static, public terrain.
            if (FirstMatchRaces.IsShip(u.kind) ? !FirstMatchTerrain.IsWater(s, x, y) : !FirstMatchTerrain.IsPassable(s, x, y)) return FirstMatchRaces.IsShip(u.kind) ? ShipWaterNotice : "That ground is blocked. Tap open land."; // AI-163a: ships sail on water only
            ClearDefend(u); u.order = order; u.targetX = x; u.targetY = y; u.work = 0; ClearHold(u); return "";
        }

        // AI-073 free placement (Phaser economy.ts placementError). TryBuild validates one player-seat build intent as a
        // whole and, on success, spends the cost, adds the foundation (the player race's Barracks, Range or Farm kind,
        // order "Building", its foundation hp, snapped to the cell) and orders the worker to build it. A rejection leaves the
        // state unchanged and sets a stable `reason` code. The computer keeps its own fixed site (ThinkOrcs) and does not use this path.
        public const string BuildEnded = "match_ended", BuildTeam = "team", BuildKind = "unknown_kind", BuildWorker = "worker",
            BuildOutside = "outside_map", BuildUnexplored = "unexplored", BuildTerrain = "terrain", BuildBlocked = "blocked_site",
            BuildTooClose = "too_close", BuildUnit = "unit_in_way", BuildWood = "need_wood", BuildStone = "need_stone", BuildUnreachable = "unreachable", BuildTier = "tier", BuildShore = "shoreline", BuildCoast = "coast";
        public const int CheckpointBarracksX = 9, CheckpointBarracksY = 9, CheckpointFarmX = 9, CheckpointFarmY = 16;

        public static string TryBuild(MatchState s, int team, int workerId, string kind, int x, int y, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = BuildEnded; return PlacementNotice(reason); }
            string race = FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam); // F-093-07: the player's race names the notices
            if (!FirstMatchTwoSeats.HumanSeat(s, team)) { reason = BuildTeam; return PlacementNotice(reason, race); } // AI-222: seat 1 builds too in no-computer mode
            race = FirstMatchRaces.RaceOf(s, team);
            if (!Buildable(s, team, kind)) { reason = BuildKind; return PlacementNotice(reason, race); } // AI-081: Archery Range; AI-093: by role
            if (!FirstMatchMissions.BuildOpen(s, team, kind)) { reason = FirstMatchMissions.Locked; return FirstMatchMissions.LockedNotice; } // AI-527
            if (FirstMatchProgression.BuildError(s, team, kind) != "") { reason = BuildTier; return FirstMatchProgression.TierNotice(kind); } // AI-130 (match.ts:758-759)
            var w = Find(s, workerId);
            if (w == null || w.team != team || w.hp <= 0 || !IsWorker(w)) { reason = BuildWorker; return PlacementNotice(reason, race); }
            reason = PlacementError(s, team, kind, x, y);
            if (reason == "")
            {
                int wood = FirstMatchTroops.BuildWood(kind), stone = FirstMatchTroops.BuildStone(kind);
                if (s.bank[team * 3 + 1] < wood) reason = BuildWood;
                else if (s.bank[team * 3 + 2] < stone) reason = BuildStone;
                else if (FirstMatchTerrain.WorkerDistance(s, w, x, y) < 0) reason = BuildUnreachable;
                else
                {
                    s.bank[team * 3 + 1] -= wood; s.bank[team * 3 + 2] -= stone;
                    var b = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, hp = FirstMatchTroops.FoundationHp(kind), order = "Building" };
                    s.buildings.Add(b); w.order = "Build"; w.work = b.id; return "";
                }
            }
            return PlacementNotice(reason, race);
        }

        // AI-093 / AI-130: a team builds its own race's Barracks, Range, Farm, Blacksmith and Tower kinds only (Kind(RaceOf(s, team), role); F-093-01 fixtures).
        static bool Buildable(MatchState s, int team, string kind)
        {
            var role = FirstMatchRaces.RoleOf(kind);
            return (role == Role.Barracks || role == Role.Range || role == Role.Farm || role == Role.Smithy || role == Role.Tower || role == Role.Elite || role == Role.Settlement || role == Role.Port) && kind == FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role.Value);
        }

        // Placement checks without cost or builder: "" when legal, else a reason code. Presentation (AI-075 ghost) uses it.
        // Terrain, explored ground and visible entities report their own code; a hidden obstruction reports the same
        // generic BuildBlocked as terrain-free "blocked", so a rejection leaks no fogged entity.
        public static string PlacementError(MatchState s, string kind, int x, int y) => PlacementError(s, FirstMatchRaces.PlayerTeam, kind, x, y);

        // AI-222: the same checks for a human seat, read through that seat's own fog (seat 0 = humanVisibility, the old behavior).
        public static string PlacementError(MatchState s, int team, string kind, int x, int y)
        {
            if (x < 0 || y < 0 || x >= FirstMatchTerrain.Width(s) || y >= FirstMatchTerrain.Height(s)) return BuildOutside;
            if (FirstMatchTerrain.Fog(s, team, x, y) < 1) return BuildUnexplored; // AI-093: player seat (placement is a player-only path)
            if (!FirstMatchTerrain.IsPassable(s, x, y)) return BuildTerrain;
            if (FirstMatchRaces.RoleOf(kind) == Role.Port && !TouchesWater(s, x, y)) return BuildCoast; // AI-163a (economy.ts:149-152)
            if (FirstMatchWalls.IsWall(kind)) { string site = FirstMatchWalls.SiteError(s, x, y); if (site != "") return site; } // AI-123
            int radius = BuildRadius(kind); bool hidden = false; string seen = "";
            foreach (var list in new[] { s.units, s.buildings })
            foreach (var e in list)
            {
                if (e.hp <= 0) continue;
                bool structure = IsHeadquarters(e) || list == s.buildings;
                if (!structure && e.team == team && e.x == x && e.y == y && IsWorker(e)) continue;
                int need = structure ? radius + BuildRadius(e.kind) : radius + UnitRadius + 2;
                if ((long)((e.x - x) * (e.x - x) + (e.y - y) * (e.y - y)) * 1024 >= (long)need * need) continue;
                int fog = FirstMatchTerrain.Fog(s, team, e.x, e.y);
                if (e.team != team && (fog < (structure ? 1 : 2) || !FirstMatchVisibility.PassesAmbush(s, team, e))) { hidden = true; continue; }
                if (seen == "") seen = structure ? BuildTooClose : BuildUnit;
                else if (structure) seen = BuildTooClose;
            }
            return seen != "" ? seen : hidden ? BuildBlocked : "";
        }

        // Footprint radii in Phaser pixels (32 px per cell): round(radius * 0.78) for Barracks, Archery Range (24 -> 19)
        // and Farm, full for halls.
        internal const int UnitRadius = 9;
        static int BuildRadius(string kind) => FirstMatchRaces.Of(kind).BuildRadius; // AI-093: the table's placement radius

        // The Human texts; PlacementNotice(reason, race) names the player's race (F-093-07).
        public static string PlacementNotice(string reason) => PlacementNotice(reason, FirstMatchRaces.Human);

        public static string PlacementNotice(string reason, string race) => reason switch
        {
            BuildEnded => "Match ended. Tap NEW to start another match.",
            BuildTeam => "Only the " + (race == FirstMatchRaces.Orc ? "Orc" : "Human") + " side can build here.",
            BuildKind => "Unknown building.",
            BuildWorker => "Select a living " + FirstMatchRaces.Kind(race, Role.Worker) + " to build.",
            BuildOutside => "That site is outside the map.",
            BuildUnexplored => "Explore that ground first.",
            BuildTerrain => "Blocked by terrain.",
            BuildShore => "Walls need clearance from the shoreline.",
            BuildCoast => HarborCoastNotice,
            BuildBlocked => "That site is blocked.",
            BuildTooClose => "Too close to another building.",
            BuildUnit => "Blocked by a unit.",
            BuildWood => "Not enough wood.",
            BuildStone => "Not enough stone.",
            BuildUnreachable => "The builder cannot reach that site.",
            _ => ""
        };

        // The fixed-cell path for the existing HUD buttons: worker 2 builds the Barracks at (9,9), worker 3 the Farm at (9,16).
        public static string BuildAtCheckpoint(MatchState s, string kind, out string reason) =>
            FirstMatchRaces.IsFarm(kind) ? TryBuild(s, FirstMatchRaces.PlayerTeam, 3, kind, CheckpointFarmX, CheckpointFarmY, out reason) : TryBuild(s, FirstMatchRaces.PlayerTeam, 2, kind, CheckpointBarracksX, CheckpointBarracksY, out reason);

        // A29-04: a passage hold keeps movement above Pace; a new order never inherits that wait.
        // F-076-01: Defend borrows cargo (anchor cell) and queued (expiry tick); an explicit order must not leave them behind.
        internal static void DisengageKitHero(MatchUnit u)
        {
            if (u.order == "Attack" || u.order == "Defend" || u.order == "Raid")
            {
                ClearDefend(u);
                u.order = "Idle"; u.work = 0; u.targetX = u.x; u.targetY = u.y; u.walking = false;
            }
            u.fightTarget = 0; u.fightUntil = 0; u.fightHome = 0;
        }

        static void ClearDefend(MatchUnit u) { if (u.order == "Defend") { u.cargo = 0; u.queued = 0; } }
        // AI-454: every new order also forgets the chase anchor (an overlay that still has its target is cleared by EngageTick on the next tick).
        internal static void ClearHold(MatchUnit u) { if (u.movement >= Pace(u)) u.movement = Pace(u) - 1; if (u.fightTarget == 0) u.fightHome = 0; }

        // AI-029 group order. `order` is "Move" (destination x,y) or "Retreat" (own headquarters). Accepted as a whole:
        // every unit gets its own destination slot and a plain Move order that replaces its previous order, so the
        // save format is unchanged. Returns "" when accepted, otherwise the notice text; `reason` is a stable code
        // (GroupEnded, GroupEmpty, GroupDuplicate, GroupActor, GroupOrder, GroupBlocked, GroupNoRoom, GroupNoHome).
        public const string GroupEnded = "match_ended", GroupEmpty = "empty", GroupDuplicate = "duplicate", GroupActor = "actor",
            GroupOrder = "unknown_order", GroupBlocked = "blocked_destination", GroupNoRoom = "no_room", GroupNoHome = "no_headquarters";
        public const int GroupSlotSteps = 4;
        public const string ShipWaterNotice = "Ships sail on water. Tap open water.", ShipMixedNotice = "Order ships and land troops separately.", HarborCoastNotice = "A harbor needs a navigable coastline."; // AI-163a

        public static string IssueGroup(MatchState s, int team, int[] unitIds, string order, int x, int y, out string reason, int target = 0)
        {
            reason = "";
            if (order == RepairOrder) return TryRepair(s, team, unitIds, target, out reason);
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = GroupEnded; return "Match ended. Tap NEW to start another match."; }
            if (unitIds == null || unitIds.Length == 0) { reason = GroupEmpty; return "Select a unit first."; }
            var group = new List<MatchUnit>();
            foreach (var id in unitIds)
            {
                var u = Find(s, id);
                if (group.Exists(g => g.id == id)) { reason = GroupDuplicate; return "Each unit can be ordered once."; }
                if (u == null || u.team != team || u.hp <= 0 || IsHeadquarters(u)) { reason = GroupActor; return "Only your living units can take that order."; }
                group.Add(u);
            }
            if (order == FirstMatchFerry.BoardOrder) return FirstMatchFerry.TryBoard(s, team, group, target, out reason); // AI-198: ships in a boarding group are skipped, never boarded
            bool ships = group.Exists(g => FirstMatchRaces.IsShip(g.kind)); // AI-163a: a ship group moves on water; a mixed group is refused (Phaser splits it, a later slice)
            if (ships && (!group.TrueForAll(g => FirstMatchRaces.IsShip(g.kind)) || order == "Retreat")) { reason = GroupBlocked; return ShipMixedNotice; }
            if (order == FirstMatchFerry.UnloadOrder) return FirstMatchFerry.TryUnload(s, team, group, out reason, target > 0, x, y); // AI-163c: Transports land their cargo
            if (order == "Gather") return GroupGather(s, group, x, target, out reason);
            if (order == FirstMatchWorkers.Split) return FirstMatchWorkers.GroupSplit(s, group, out reason); // AI-369
            if (order == ReturnOrder) return GroupReturn(s, group, out reason); // AI-205
            if (order == "Build") return GroupBuild(s, team, group, x, y, out reason);
            if (order == "Retreat")
            {
                var hq = s.units.Find(v => v.team == team && v.hp > 0 && IsHeadquarters(v));
                if (hq == null) { reason = GroupNoHome; return "There is no headquarters to retreat to."; }
                x = hq.x; y = hq.y;
            }
            else if (order == FirstMatchScout.ExploreOrder)
            {
                // AI-074: accepted as a whole, Scouts only; each Scout then picks its own target from its fog.
                if (!group.TrueForAll(FirstMatchScout.IsScout)) { reason = GroupActor; return "Only Scouts can explore."; }
                group.Sort((a, b) => a.id.CompareTo(b.id));
                foreach (var g in group) { FirstMatchScout.Begin(g); ClearHold(g); }
                return "";
            }
            else if (order != "Move" && order != "Advance") { reason = GroupOrder; return "Unknown order."; }
            else if (ships ? !FirstMatchTerrain.IsWater(s, x, y) : !FirstMatchTerrain.IsPassable(s, x, y)) { reason = GroupBlocked; return ships ? ShipWaterNotice : "That ground is blocked. Tap open land."; }
            var slots = GroupSlots(s, team, group, x, y);
            if (slots.Count < group.Count) { reason = GroupNoRoom; return "No room for the group there. Tap open land."; }
            if (order != "Retreat") slots = FirstMatchSpread.Spaced(slots, group.Count); // AI-382: visible spacing between the slots
            // Nearest unit (path distance to the destination, ties by lower ID) takes the nearest slot.
            group.Sort((a, b) => { int c = (ships ? FirstMatchTerrain.ShipDistance(s, a.x, a.y, x, y) : FirstMatchTerrain.Distance(s, a.x, a.y, x, y)).CompareTo(ships ? FirstMatchTerrain.ShipDistance(s, b.x, b.y, x, y) : FirstMatchTerrain.Distance(s, b.x, b.y, x, y)); return c != 0 ? c : a.id.CompareTo(b.id); });
            for (int i = 0; i < group.Count; i++)
            {
                var u = group[i];
                ClearDefend(u); u.order = order == "Advance" && IsCombat(u) ? "Advance" : "Move"; u.targetX = slots[i].x; u.targetY = slots[i].y; u.work = 0;
                ClearHold(u); // a queued stride resumes next tick, never carries a wait
            }
            return "";
        }

        // AI-408: the last tie-break between equal cells, in the seat's own frame: lower y, then lower x for the west seat, and the mirrored order for the east seat
        // (the point mirror on a map, the x mirror on First Land), so mirrored seats make mirrored choices. The same rule is WorldSim.SeatOrder.
        public static int SeatOrder(MatchState s, int team, int x, int y)
        {
            if (team != FirstMatchRaces.PlayerTeam) { var t = FirstMatchTerrain.Of(s); if (t != null) { x = t.Width - 1 - x; y = t.Height - 1 - y; } else x = FirstMatchPath.Width - 1 - x; }
            return (y << 10) | x;
        }

        // AI-077 group economy orders. Reject codes added to the AI-029 set; a rejection leaves the state unchanged.
        public const string GroupNotWorker = "not_worker", GroupResource = "unknown_resource", GroupNoSite = "no_foundation",
            GroupHasBuilder = "has_builder", GroupUnreachable = "unreachable", GroupComplete = "complete";

        // Group "Gather": `resource` is 0 gold, 1 wood, 2 stone (the x argument of IssueGroup). Every worker gets a standing
        // cell on the ring around the deposit (nearest worker takes the nearest free cell, ties by lower id, then StandsBefore (AI-408);
        // the ring is reused when the group is larger). The cell is kept in targetX/Y; GatherTick works from it.
        // AI-408: of two equally near stand cells the one with the shorter haul (squared distance to the seat's nearest Hall or finished Settlement) wins, then SeatOrder.
        static bool StandsBefore(MatchState s, int team, Cell a, Cell b)
        {
            int ha = Haul(s, team, a), hb = Haul(s, team, b);
            return ha != hb ? ha < hb : SeatOrder(s, team, a.x, a.y) < SeatOrder(s, team, b.x, b.y);
        }

        static int Haul(MatchState s, int team, Cell c)
        {
            var drop = DropOff(s, new MatchUnit { team = team, x = c.x, y = c.y });
            return drop == null ? 0 : (c.x - drop.x) * (c.x - drop.x) + (c.y - drop.y) * (c.y - drop.y);
        }

        internal static string GroupGather(MatchState s, List<MatchUnit> group, int resource, int tapped, out string reason)
        {
            reason = "";
            foreach (var u in group) if (!IsWorker(u)) { reason = GroupNotWorker; return "Only Peasants and Peons can gather."; }
            if (resource < 0 || resource > 2) { reason = GroupResource; return "Unknown resource."; }
            int dx, dy; bool tap = FirstMatchDeposits.Valid(s, resource, tapped);
            if (tap) FirstMatchDeposits.Decode(tapped, out dx, out dy); else DepositFor(s, group[0].team, resource, out dx, out dy);
            var ring = new List<Cell>();
            for (int y = dy - 1; y <= dy + 1; y++)
            for (int x = dx - 1; x <= dx + 1; x++)
                if ((x != dx || y != dy) && FirstMatchTerrain.IsPassable(s, x, y) && !StructureAt(s, x, y)) ring.Add(new Cell(x, y));
            var left = new List<MatchUnit>(group); var plan = new List<(MatchUnit u, Cell c)>();
            while (left.Count > 0)
            {
                var free = new List<Cell>(ring); bool any = false;
                while (left.Count > 0 && free.Count > 0)
                {
                    MatchUnit bu = null; Cell bc = default; int bd = int.MaxValue;
                    foreach (var u in left) foreach (var c in free)
                    {
                        int d = FirstMatchTerrain.WorkerDistance(s, u, c.x, c.y);
                        if (d < 0) continue;
                        if (d < bd || (d == bd && (u.id < bu.id || (u.id == bu.id && StandsBefore(s, u.team, c, bc))))) { bd = d; bu = u; bc = c; }
                    }
                    if (bu == null) break;
                    plan.Add((bu, bc)); left.Remove(bu); free.Remove(bc); any = true;
                }
                if (!any) { reason = GroupUnreachable; return "The group cannot reach that resource."; }
            }
            foreach (var (u, c) in plan) { u.order = "Gather"; u.resource = resource; u.work = 0; u.cooldown = tap ? tapped : 0; u.targetX = c.x; u.targetY = c.y; ClearHold(u); }
            return "";
        }

        // AI-205 return cargo (a tap or right click on an own drop-off). Every worker that carries a load takes the standing
        // Gather order for its cargo kind: GatherTick walks it to the nearest drop-off (DropOff), delivers, then goes back to
        // that resource (the deposit it tapped last when still valid). Workers without cargo keep their orders. Rejected as a
        // whole when a unit is no worker or nobody carries anything. No new state: the save format is unchanged.
        public const string ReturnOrder = "Return", GroupNoCargo = "no_cargo", NoCargoNotice = "Nothing to deliver. Gather first.";

        static string GroupReturn(MatchState s, List<MatchUnit> group, out string reason)
        {
            reason = "";
            foreach (var u in group) if (!IsWorker(u)) { reason = GroupNotWorker; return "Only Peasants and Peons can gather."; }
            if (!group.Exists(u => u.cargo > 0)) { reason = GroupNoCargo; return NoCargoNotice; }
            foreach (var u in group)
            {
                if (u.cargo <= 0) continue;
                ClearDefend(u); int kind = Math.Clamp(u.cargoType, 0, 2);
                if (!(u.order == "Gather" && u.resource == kind)) { u.cooldown = FirstMatchDeposits.Valid(s, kind, u.cooldown) ? u.cooldown : 0; u.targetX = u.x; u.targetY = u.y; }
                u.order = "Gather"; u.resource = kind; u.work = 0; ClearHold(u);
            }
            return "";
        }

        // The foundation a Build order means: the unfinished structure on the tapped cell (x,y), else on the id in x when y < 0.
        static MatchUnit FoundationAt(MatchState s, int team, int x, int y) =>
            y < 0 ? s.buildings.Find(b => b.id == x && b.team == team && b.hp > 0) : s.buildings.Find(b => b.team == team && b.hp > 0 && b.x == x && b.y == y);

        public static bool HasBuilder(MatchState s, MatchUnit site) =>
            s.units.Exists(u => u.hp > 0 && u.team == site.team && u.order == "Build" && u.work == site.id);

        // Group "Build" (resume): the nearest given worker takes an abandoned foundation (path distance, ties lower id).
        // Work and HP are kept and nothing is charged again. A foundation with a builder rejects (Phaser: duplicate builder).
        static string GroupBuild(MatchState s, int team, List<MatchUnit> group, int x, int y, out string reason)
        {
            reason = "";
            foreach (var u in group) if (!IsWorker(u)) { reason = GroupNotWorker; return "Only Peasants and Peons can build."; }
            var site = FoundationAt(s, team, x, y);
            if (site == null) { reason = GroupNoSite; return "Tap an unfinished building."; }
            if (site.order != "Building") { reason = GroupComplete; return "That building is already complete."; }
            if (HasBuilder(s, site)) { reason = GroupHasBuilder; return "That building already has a builder."; }
            MatchUnit best = null; int bd = int.MaxValue;
            foreach (var u in group)
            {
                int d = FirstMatchTerrain.WorkerDistance(s, u, site.x, site.y);
                if (d < 0) continue;
                if (d < bd || (d == bd && u.id < best.id)) { bd = d; best = u; }
            }
            if (best == null) { reason = GroupUnreachable; return "The builder cannot reach that site."; }
            best.order = "Build"; best.work = site.id; ClearHold(best);
            return "";
        }

        public const string DismissNotAllowed = "not_dismissable";

        // AI-171a dismiss (Phaser match.ts dismiss): removes own Peasants, Peons and Scouts for good, no refund, no stats loss.
        // The whole order is rejected when any id is missing, foreign or a soldier. Population falls with the unit, its cargo is
        // lost, and a foundation it was building simply has no builder (resumable by another worker, as AI-077).
        public static string TryDismiss(MatchState s, int team, IList<int> ids, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = GroupEnded; return "Match ended. Tap NEW to start another match."; }
            if (ids == null || ids.Count == 0) { reason = GroupEmpty; return "Select a worker or scout."; }
            var group = new List<MatchUnit>();
            foreach (int id in ids)
            {
                var u = s.units.Find(v => v.id == id && v.hp > 0);
                if (u == null || u.team != team || !(IsWorker(u) || FirstMatchScout.IsScout(u)) || group.Contains(u)) { reason = DismissNotAllowed; return "Only your own Peasants, Peons and Scouts can be dismissed."; }
                group.Add(u);
            }
            foreach (var u in group) { s.units.Remove(u); if (UsesMatchPopulation(s, u)) s.used[team] = Math.Max(0, s.used[team] - FirstMatchTroops.Pop(u.kind)); }
            return "";
        }

        public const string DemolishNotAllowed = "not_demolishable", DemolishHall = "demolish_hall", DemolishFoundation = "demolish_foundation";

        // AI-171b demolish (Phaser match.ts demolish): removes one finished own building that is not the headquarters, no refund.
        // A foundation is rejected (use CancelFoundation). A producer's queue is dropped as for a razed one (gold stays spent,
        // reservations released); housing falls with the building (PopulationLimit reads the living Farms). Not a loss in stats.
        public static string TryDemolish(MatchState s, int team, int buildingId, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = GroupEnded; return "Match ended. Tap NEW to start another match."; }
            var b = s.buildings.Find(v => v.id == buildingId && v.hp > 0);
            var hq = s.units.Find(v => v.id == buildingId && v.team == team && v.hp > 0 && IsHeadquarters(v)); // the Halls live in the unit list
            if (hq != null) { reason = DemolishHall; return "Your Hall cannot be demolished."; }
            if (b == null || b.team != team) { reason = DemolishNotAllowed; return "Select one of your own buildings."; }
            if (IsHeadquarters(b)) { reason = DemolishHall; return "Your Hall cannot be demolished."; }
            if (b.order == "Building") { reason = DemolishFoundation; return "Cancel an unfinished building instead."; }
            if (b.order == "Ready") s.reserved[team] = Math.Max(0, s.reserved[team] - FirstMatchTroops.ReservedBy(s, b));
            s.buildings.Remove(b);
            FirstMatchRally.Remove(s, b.id);
            return "";
        }

        // AI-077 cancel: removes an unfinished foundation of `team`, releases its builder and refunds
        // floor(cost * (duration - work) / duration) per resource (AI-009, Phaser match.ts cancelConstruction).
        public static string CancelFoundation(MatchState s, int team, int foundationId, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = GroupEnded; return "Match ended. Tap NEW to start another match."; }
            var site = s.buildings.Find(b => b.id == foundationId && b.team == team && b.hp > 0);
            if (site == null) { reason = GroupNoSite; return "Select an unfinished building."; }
            if (site.order != "Building") { reason = GroupComplete; return "That building is already complete."; }
            int duration = FirstMatchTroops.BuildTicks(site.kind), wood = FirstMatchTroops.BuildWood(site.kind), stone = FirstMatchTroops.BuildStone(site.kind);
            s.bank[team * 3 + 1] += wood * (duration - site.work) / duration; s.bank[team * 3 + 2] += stone * (duration - site.work) / duration;
            foreach (var u in s.units) if (u.team == team && u.order == "Build" && u.work == site.id) { u.order = "Idle"; u.work = 0; u.targetX = u.x; u.targetY = u.y; }
            s.buildings.Remove(site);
            return "";
        }

        // Free cells within GroupSlotSteps path steps of the destination: nearest by path, then squared distance, then
        // SeatOrder (AI-408). Free excludes structures, friendly units outside the group and the destinations of
        // other friendly Moves; a Human group ignores hostiles it cannot see, so the choice leaks nothing.
        static List<Cell> GroupSlots(MatchState s, int team, List<MatchUnit> group, int cx, int cy)
        {
            var cells = new List<Cell>(); var keys = new List<long>(); bool ships = group.Exists(g => FirstMatchRaces.IsShip(g.kind));
            for (int y = cy - GroupSlotSteps; y <= cy + GroupSlotSteps; y++)
            for (int x = cx - GroupSlotSteps; x <= cx + GroupSlotSteps; x++)
            {
                if (ships ? !FirstMatchTerrain.IsWater(s, x, y) : !FirstMatchTerrain.IsPassable(s, x, y)) continue;
                int d = ships ? FirstMatchTerrain.ShipDistance(s, x, y, cx, cy) : FirstMatchTerrain.Distance(s, x, y, cx, cy);
                if (d < 0 || d > GroupSlotSteps || !SlotFree(s, team, group, x, y)) continue;
                long key = ((long)d << 40) | ((long)((x - cx) * (x - cx) + (y - cy) * (y - cy)) << 20) | (long)SeatOrder(s, team, x, y);
                int at = 0; while (at < keys.Count && keys[at] < key) at++;
                keys.Insert(at, key); cells.Insert(at, new Cell(x, y));
            }
            return cells;
        }

        static bool SlotFree(MatchState s, int team, List<MatchUnit> group, int x, int y)
        {
            bool seen = TeamSeesCell(s, team, x, y); // AI-093 (D4)
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y && (b.team == team || seen)) return false;
            foreach (var v in s.units)
            {
                if (v.hp <= 0 || group.Contains(v)) continue;
                if (v.team != team) { if (seen && v.x == x && v.y == y && FirstMatchVisibility.PassesAmbush(s, team, v)) return false; continue; }
                if ((v.x == x && v.y == y) || ((v.order == "Move" || v.order == "Advance") && v.targetX == x && v.targetY == y)) return false;
            }
            return true;
        }

        // det-ok: Fixed method delegate without captured state.
        static readonly Action<MatchState, MatchMissile, MatchUnit, Action<int, int>> LandHit = Hit;
        // det-ok: Fixed method delegate without captured state.
        static readonly Action<MatchState> DefaultThink = ThinkComputer;

        // One simulation step N -> N+1. AI intents due at tick N apply first (R17-U05), then actors in list order.
        public static void Step(MatchState s, Action<MatchState> think = null, Action<int, int> strike = null, Action<string> notice = null)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return;
            FirstMatchStats.Ensure(s); // AI-080: normalises an old or damaged stats block; no gameplay effect
            FirstMatchRaces.Ensure(s); // AI-093: normalises an old or damaged seats block (infers the races); no gameplay effect on a well-formed save
            FirstMatchSettings.Ensure(s); // AI-105: a missing block becomes Defaults(), the rules every older save played under
            FirstMatchMissiles.Ensure(s); // AI-091: a missing block means nothing in flight
            FirstMatchProgression.Ensure(s); // AI-130: a missing block means halls 1, no research, tiers off
            FirstMatchWalls.Ensure(s); // AI-123: a missing block means every wall and tower is level 1 with no upgrade running
            FirstMatchDeposits.Ensure(s); // AI-118: a missing block means every deposit is untouched
            FirstMatchFerry.Ensure(s); // AI-163c: a missing block means nobody is aboard
            FirstMatchKeepTraining.Step(s); // AI-502: as an order given before this step
            if (!FirstMatchTwoSeats.Human1(s) && s.tick % FirstMatchDifficulty.ThinkTicks(s) == 0) (think ?? DefaultThink)(s); // AI-222: a human seat 1 gets no computer orders
            s.tick++;
            FirstMatchProgression.Tick(s, notice); // AI-130 (D-130-05): hall and research jobs complete before arrows land and units act
            FirstMatchWalls.Tick(s, notice); // AI-123: wall and tower upgrade jobs complete in the same phase
            foreach (var u in s.units)
            {
                u.walking = false;
                u.retaliationTarget = 0;
                u.harvestSite = 0;
                if (u.queued > 0 && u.queued <= s.tick && (IsWorker(u) || FirstMatchScout.IsScout(u))) u.queued = 0;
            }
            FirstMatchMissiles.Land(s, LandHit, strike); // AI-091: arrows due this tick land before any unit acts (Phaser step order)
            var strikes = s.strikeBatch ??= new List<(MatchUnit attacker, MatchUnit target, int damage)>();
            strikes.Clear();
            var moves = s.combatMoves ??= new List<(MatchUnit unit, Cell next, int stride, bool route)>();
            moves.Clear();
            FirstMatchWalls.BeginRouting(s);
            // A boarder can leave the live list while it acts. Keep the original iteration order.
            var actors = s.stepUnits ??= new List<MatchUnit>();
            actors.Clear();
            actors.AddRange(s.units);
            foreach (var u in actors)
            {
                if (u.hp <= 0) continue;
                if (IsCombat(u)) FirstMatchCombat.ElapseCooldown(ref u.cooldown);
                var missionOrder = FirstMatchMissions.EnemyOrder(s, u);
                if (missionOrder?.order == (int)MissionOrder.Hold) { MissionGuardTick(s, u, missionOrder, strike); continue; }
                if (FirstMatchKits.Disengaged(s, u))
                {
                    if (u.order == "Advance") u.order = "Move";
                    if (u.order == "Move") Walk(s, u);
                    continue;
                }
                if (EarlyEasyRaidRetreat(s, u)) continue;
                bool wasChase = u.order == "Attack" || u.order == "Defend"; // AI-341: a kill ends these orders Idle; the unit then takes the next target in the same tick
                if (u.fightHome != 0 && u.fightTarget == 0 && u.order == "Idle" && IsCombat(u)) u.fightHome = 0; // AI-454: home again (or stopped on the way)
                bool engaged = false; // AI-320: acquire (Idle/Guard combat units) and the fight overlay run before the unit's own order
                if (u.fightTarget != 0 || (u.order == "Idle" && IsCombat(u))) // Guard (the computer's hold marker) never acquires; it strikes what is in reach
                { if (u.fightTarget == 0) Acquire(s, u); if (u.fightTarget != 0) engaged = EngageTick(s, u, strike); }
                if (engaged) { }
                else if (u.order == "Gather") GatherTick(s, u, notice);
                else if (u.order == "Build") BuildTick(s, u, notice);
                else if (u.order == RepairOrder) RepairTick(s, u, notice);
                else if (u.order == "Move") { StrikeInReach(s, u, strike); Walk(s, u); }
                else if (u.order == "Advance") AdvanceTick(s, u, strike);
                else if (u.order == FirstMatchScout.ExploreOrder) FirstMatchScout.Tick(s, u);
                else if (u.order == "Attack") AttackTick(s, u, strike);
                else if (u.order == "Defend") DefendTick(s, u, strike);
                else if (u.order == "Raid") RaidTick(s, u, strike);
                else if (u.order == "Idle" || u.order == "Guard") { StrikeInReach(s, u, strike); FirstMatchSpread.SeparateIdle(s, u); } // AI-378: an Idle stack spreads
                else if (u.order == FirstMatchFerry.BoardOrder) FirstMatchFerry.BoardTick(s, u); // AI-163c
                else if (u.order == FirstMatchFerry.PickupOrder) FirstMatchFerry.PickupTick(s, u);
                if (!u.walking && WorkerInside(s, u)) LeaveStructure(s, u, false);
                if (wasChase && u.order == "Idle" && u.fightTarget == 0 && u.hp > 0 && IsCombat(u)) Acquire(s, u, true); // AI-341
                if (FirstMatchRaces.HasElfAmbush(u.kind))
                    u.ambushWalking = u.walking && (u.order == "Advance" || u.order == "Raid");
            }
            actors.Clear();
            FirstMatchWalls.EndRouting();
            ResolveStrikes(s, strikes, strike);
            ResolveCombatMoves(s, moves);
            FirstMatchFerry.Sweep(s); // AI-163c: a sunk Transport takes its cargo down
            FirstMatchBuildQueue.Advance(s); // AI-170a: a worker whose active site ended takes the next valid queued site, else idles
            for (int i = 0; i < s.buildings.Count; i++) { var b = s.buildings[i]; if (b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Tower) TowerTick(s, b); } // AI-130: towers fire after the units
            foreach (var hall in s.units)
                if (hall.hp > 0 && IsHeadquarters(hall)) DefenseShot(s, hall, true);
            FirstMatchKits.BurnStep(s);
            FirstMatchCorpses.Step(s); // AI-161c: raised skeletons expire, corpses expire and drop (nothing without an Undead seat)
            if (FirstMatchMissions.Enemy(s)?.rebuild == false)
                foreach (var b in s.buildings)
                    if (b.team == FirstMatchRaces.ComputerTeam && b.hp <= 0)
                    {
                        var losses = s.mission.lostEnemyBuildings ??= new List<string>();
                        if (!losses.Contains(b.kind)) losses.Add(b.kind);
                    }
            foreach (var u in s.units)
                if (u.hp <= 0)
                {
                    FirstMatchHeroes.RecordFall(s, u);
                    if (IsHeadquarters(u)) FirstMatchRally.Remove(s, u.id);
                }
            s.units.RemoveAll(u => u.hp <= 0);
            foreach (var b in s.buildings)
                if (b.hp <= 0 && b.order == "Ready")
                {
                    s.reserved[b.team] = Math.Max(0, s.reserved[b.team] - FirstMatchTroops.ReservedBy(s, b));
                    FirstMatchRally.Remove(s, b.id);
                }
            s.buildings.RemoveAll(b => b.hp <= 0);
            foreach (var b in s.buildings) { FirstMatchTroops.MaskQueue(b); if (b.queued > 0 && b.order == "Ready") ProductionTick(s, b); } // F-081-02
            FirstMatchScout.ProductionTick(s);
            FirstMatchHeroes.Tick(s); // AI-186: hero regeneration (nothing without a fought hero)
            FirstMatchAbilities.Tick(s); // AI-161p: drops the timers of fallen units (nothing while no unit ability was cast)
            FirstMatchKits.Tick(s); // AI-301c (nothing without a loadout)
            FirstMatchWalls.BeginRouting(s);
            foreach (var u in s.units) if (u.order != "Raid") u.walking = WillWalk(s, u);
            FirstMatchWalls.EndRouting();
            s.humanVisibility = FirstMatchTerrain.EnsureFog(s); // AI-117b: sized from the map; first-land unchanged
            FirstMatchTerrain.RecomputeFog(s);
            if (s.mission.version != 0) { MissionStep(s); return; } // AI-522: the mission's triggers decide the result, not the headquarters
            if (s.settings.map == FirstMatchMaps.Practice) return; // the lesson owns completion, including an early camp kill
            bool hq0 = HeadquartersAlive(s, FirstMatchRaces.PlayerTeam), hq1 = HeadquartersAlive(s, FirstMatchRaces.ComputerTeam); // AI-222: the HQs come from the state, not ids 1 and 7
            bool gave0 = (s.surrendered & 1) != 0, gave1 = (s.surrendered & 2) != 0; // AI-270: a seat is out without a headquarters or after it surrendered
            s.outcome = FirstMatchCombat.ResolveOutcome(hq0 && !gave0, hq1 && !gave1);
            if (s.outcome.Length > 0) s.outcomeReason = (hq0 && gave0) || (hq1 && gave1) ? "surrender" : "headquarters"; // "surrender" when a seat with a standing headquarters is out
        }

        // AI-222 (Q-P5): a seat is alive while one of its Headquarters units has hp. NewMatch gives them ids 1 and 7, but nothing reads the ids.
        public static bool HeadquartersAlive(MatchState s, int team)
        {
            foreach (var u in s.units) if (u.team == team && u.hp > 0 && IsHeadquarters(u)) return true;
            return false;
        }

        // AI-097 (AI-009 / Phaser src/shared/economy.ts:9-13 GATHERING): work ticks and one load per resource 0 gold, 1 wood, 2 stone.
        // AI-180: one extra tool stroke per wood and stone load. Gold uses its existing mine-entry cycle.
        // AI-188 (D-188-01, user playtest): every load takes about 50% longer, gold 28 -> 42, wood 32 -> 48, stone 40 -> 60, both seats.
        // AI-205 (D-205-01, user decision 2026-12-15): every base load is 25 (Phaser 30, 35, 25); race modifiers apply on top (LoadAmount).
        // D-268-03: double the work at each deposit for every seat and mode. Loads and walking retain their own rules.
        // det-ok: Fixed gather timings and yields keyed by resource. Current callers only read the arrays.
        public static readonly int[] GatherWorkTicks = { 84, 96, 120 }, GatherAmount = { 25, 25, 25 };

        static void GatherTick(MatchState s, MatchUnit u, Action<string> notice)
        {
            bool limited = FirstMatchDeposits.Limited(s, u.resource);
            if (limited && u.cargo == 0 && !FirstMatchDeposits.Tapped(s, u, out _, out _) && !FirstMatchDeposits.Choose(s, u, out _, out _)) // AI-118: every deposit of this resource is exhausted
            { u.order = "Idle"; u.work = 0; u.targetX = u.x; u.targetY = u.y; u.walking = false; return; }
            DepositCell(s, u, out int gx, out int gy);
            if (u.cargo == 0)
            {
                // AI-077: a group Gather keeps a standing cell beside the deposit in targetX/Y; work starts only on it.
                if (HasStand(s, u, gx, gy)) { if (u.x != u.targetX || u.y != u.targetY) { Walk(s, u); return; } }
                else if (Math.Abs(u.x - gx) > 1 || Math.Abs(u.y - gy) > 1 || WorkerInside(s, u)) { u.targetX = gx; u.targetY = gy; Walk(s, u, 2); return; }
                if (limited)
                {
                    int limit = FirstMatchDeposits.Limit(s, u.resource);
                    if (u.work > 0 && (Math.Abs(u.x - gx) > 1 || Math.Abs(u.y - gy) > 1)) u.work = 0; // the deposit changed: start the load over
                    if (limit > 0 && FirstMatchDeposits.Rank(s, u, gx, gy) >= limit) return; // all slots taken: wait beside the deposit
                }
                u.harvestSite = FirstMatchDeposits.Key(gx, gy) + 1;
                u.work++; if (u.work < GatherWorkTicks[u.resource]) return;
                int load = FirstMatchRaces.LoadAmount(s, u.team, u.resource, GatherAmount[u.resource]); u.cargo = limited ? FirstMatchDeposits.Take(s, u.resource, gx, gy, load) : load; u.cargoType = u.resource; u.work = 0;
            }
            var hq = DropOff(s, u);
            if (hq != null && CellDistance2(u, hq) <= 4 && !WorkerInside(s, u)) { s.bank[u.team * 3 + u.cargoType] += u.cargo; FirstMatchStats.Delivered(s, u.team, u.cargoType, u.cargo); u.cargo = 0; u.work = 0; if (u.team == FirstMatchRaces.PlayerTeam) notice?.Invoke("Resource delivered."); }
            else if (hq != null)
            {
                bool stand = HasStand(s, u, gx, gy); int sx = u.targetX, sy = u.targetY;
                u.targetX = hq.x; u.targetY = hq.y; Walk(s, u, 4);
                if (stand) { u.targetX = sx; u.targetY = sy; }
            }
        }

        // AI-169a (match.ts:1341-1350): the nearest own drop-off by squared cell distance. The Hall is the first candidate and a finished Settlement
        // replaces it only when strictly nearer, so a team without a Settlement gets the Hall exactly as before (same find, same ties).
        static MatchUnit FirstHall(MatchState s, int team)
        {
            foreach (var u in s.units)
                if (u.team == team && IsHeadquarters(u)) return u;
            return null;
        }

        public static MatchUnit DropOff(MatchState s, MatchUnit u)
        {
            var best = FirstHall(s, u.team); int gap = best == null ? int.MaxValue : CellDistance2(u, best);
            foreach (var b in s.buildings)
            {
                if (b.team != u.team || b.hp <= 0 || b.order != "Ready" || FirstMatchRaces.RoleOf(b.kind) != Role.Settlement) continue;
                int d = CellDistance2(u, b); if (d < gap) { best = b; gap = d; }
            }
            return best;
        }

        // True when targetX/Y is a standing cell: a passable, unbuilt cell touching the deposit cell (not the deposit itself).
        static bool HasStand(MatchState s, MatchUnit u, int gx, int gy) =>
            Math.Max(Math.Abs(u.targetX - gx), Math.Abs(u.targetY - gy)) == 1 && FirstMatchTerrain.IsPassable(s, u.targetX, u.targetY) &&
            !StructureAt(s, u.targetX, u.targetY);

        // AI-079 repair (Phaser economy.ts REPAIR/repairCost, match.ts:832 and :1292). A worker with order "Repair" and
        // work = site id walks beside an owned, completed, damaged building or Hall, and every RepairTicks steps spends
        // 1 wood and 1 stone to restore RepairHealth HP (the last pulse is paid in full, as Phaser), stopping at full HP,
        // when the site is gone, when the stock is short, or on any new order. `cooldown` of a worker (unused by
        // non-combat units) counts the ticks of the current pulse, so MatchState gains no field. One repairer per site.
        public const string RepairOrder = "Repair", RepairNotFriendly = "not_friendly", RepairNotBuilding = "not_building",
            RepairFoundation = "foundation", RepairFull = "full_hp", RepairBusy = "already_repairing";
        public const int RepairHealth = 20, RepairTicks = 14, RepairWoodCost = 1, RepairStoneCost = 1;

        // AI-123: a wall or tower above level 1 holds more; the state-aware overload is the rule, this one answers level 1.
        public static int RepairMaxHp(MatchState s, MatchUnit site) => FirstMatchWalls.MaxHp(s, site);
        public static int RepairMaxHp(MatchUnit site) => FirstMatchRaces.RepairMaxHp(site.kind);
        static int RepairReach(MatchUnit site) => IsHeadquarters(site) ? 4 : 2;
        // AI-123 (economy.ts:39): a Wall repairs for stone alone.
        static int RepairWood(MatchUnit site) => FirstMatchWalls.IsWall(site.kind) ? 0 : RepairWoodCost;
        static bool HasRepairStock(MatchState s, int team, MatchUnit site) => s.bank[team * 3 + 1] >= RepairWood(site) && s.bank[team * 3 + 2] >= RepairStoneCost;

        // An owned live structure: a completed or building-order building, or a Hall.
        static MatchUnit RepairSite(MatchState s, int team, int id)
        {
            var b = s.buildings.Find(v => v.id == id && v.team == team && v.hp > 0);
            if (b != null) return b.order == "Building" ? null : b;
            var h = Find(s, id); return h != null && h.team == team && h.hp > 0 && IsHeadquarters(h) ? h : null;
        }

        // Accepted as a whole. The worker nearest the site (path distance, ties by lower ID) repairs; the others keep
        // their orders (Phaser assignWorkers). Reason codes: match_ended empty duplicate actor not_friendly (missing, hostile
        // or hidden: one code, so no id probing) not_building foundation full_hp need_wood need_stone already_repairing unreachable.
        public static string TryRepair(MatchState s, int team, int[] workerIds, int siteId, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = GroupEnded; return RepairNotice(reason); }
            if (workerIds == null || workerIds.Length == 0) { reason = GroupEmpty; return RepairNotice(reason); }
            var group = new List<MatchUnit>();
            foreach (var id in workerIds)
            {
                var w = Find(s, id);
                if (group.Exists(g => g.id == id)) { reason = GroupDuplicate; return RepairNotice(reason); }
                if (w == null || w.team != team || w.hp <= 0 || !IsWorker(w)) { reason = GroupActor; return RepairNotice(reason); }
                group.Add(w);
            }
            var site = RepairSite(s, team, siteId);
            if (site == null && s.buildings.Exists(v => v.id == siteId && v.team == team && v.hp > 0 && v.order == "Building")) reason = RepairFoundation;
            else if (site == null) { var own = Find(s, siteId); reason = own != null && own.team == team && own.hp > 0 ? RepairNotBuilding : RepairNotFriendly; }
            else if (site.hp >= RepairMaxHp(s, site)) reason = RepairFull;
            else if (s.bank[team * 3 + 1] < RepairWood(site)) reason = BuildWood;
            else if (s.bank[team * 3 + 2] < RepairStoneCost) reason = BuildStone;
            else if (s.units.Exists(v => v.hp > 0 && v.order == RepairOrder && v.team == team && v.work == siteId && !group.Contains(v))) reason = RepairBusy;
            if (reason != "") return RepairNotice(reason);
            MatchUnit best = null; int bestD = int.MaxValue;
            foreach (var w in group)
            {
                int d = FirstMatchTerrain.WorkerDistance(s, w, site.x, site.y);
                if (d < 0) continue;
                if (d < bestD || (d == bestD && w.id < best.id)) { bestD = d; best = w; }
            }
            if (best == null) { reason = BuildUnreachable; return RepairNotice(reason); }
            best.order = RepairOrder; best.work = siteId; best.cooldown = 0; best.targetX = site.x; best.targetY = site.y; ClearHold(best);
            return "";
        }

        public static string RepairNotice(string reason) => reason switch
        {
            GroupEnded => "Match ended. Tap NEW to start another match.",
            GroupEmpty => "Select a Peasant to repair.",
            GroupDuplicate => "Each unit can be ordered once.",
            GroupActor => "Only your living Peasants and Peons can repair.",
            RepairNotFriendly => "Select one of your own buildings to repair.",
            RepairNotBuilding => "Only buildings can be repaired.",
            RepairFoundation => "Finish building it first.",
            RepairFull => "Already at full health.",
            BuildWood => "Not enough wood to repair.",
            BuildStone => "Not enough stone to repair.",
            RepairBusy => "A worker is already repairing that building.",
            BuildUnreachable => "The worker cannot reach that building.",
            _ => ""
        };

        static void RepairTick(MatchState s, MatchUnit u, Action<string> notice)
        {
            var site = RepairSite(s, u.team, u.work);
            if (site == null || site.hp >= RepairMaxHp(s, site)) { StopRepair(u); return; }
            if (!HasRepairStock(s, u.team, site)) { StopRepair(u); if (u.team == FirstMatchRaces.PlayerTeam) notice?.Invoke(s.bank[u.team * 3 + 1] < RepairWood(site) ? RepairNotice(BuildWood) : RepairNotice(BuildStone)); return; }
            if (CellDistance2(u, site) > RepairReach(site) || WorkerInside(s, u)) { u.targetX = site.x; u.targetY = site.y; Walk(s, u, RepairReach(site)); return; }
            if (++u.cooldown < RepairTicks) return;
            u.cooldown = 0; s.bank[u.team * 3 + 1] -= RepairWood(site); s.bank[u.team * 3 + 2] -= RepairStoneCost;
            site.hp = Math.Min(RepairMaxHp(s, site), site.hp + FirstMatchWalls.RepairPulse(s, site)); // AI-161d: 22 on a fortified wall or tower
            if (site.hp >= RepairMaxHp(s, site)) { StopRepair(u); if (u.team == FirstMatchRaces.PlayerTeam) notice?.Invoke(site.kind + " repaired."); }
        }

        static void StopRepair(MatchUnit u) { u.order = "Idle"; u.work = 0; u.cooldown = 0; u.walking = false; }

        static void BuildTick(MatchState s, MatchUnit u, Action<string> notice)
        {
            var b = Foundation(s, u, liveOnly: true); // AI-127a: a site razed earlier this step is gone (Phaser destroy)
            if (b == null) { u.order = "Idle"; return; }
            int duration = FirstMatchTroops.BuildTicks(b.kind), maxHp = FirstMatchWalls.Fortified(s, b, FirstMatchTroops.BuildMaxHp(b.kind)), start = FirstMatchTroops.FoundationHp(b.kind);
            if (CellDistance2(u, b) > 1 || WorkerInside(s, u))
            {
                u.targetX = b.x; u.targetY = b.y; Walk(s, u, 1);
                return;
            }

            // Difference of cumulative integer gains preserves damage and carries the rounding remainder.
            int previous = (maxHp - start) * b.work / duration;
            b.work = Math.Min(duration, b.work + 1);
            int next = (maxHp - start) * b.work / duration;
            b.hp = Math.Min(maxHp, b.hp + next - previous);
            if (b.work < duration) return;

            b.order = "Ready";
            FirstMatchStats.Built(s, b.team);
            var follow = FirstMatchWalls.IsWall(b.kind) ? FirstMatchWalls.NextSite(s, u) : null;
            if (follow != null) { u.order = "Build"; u.work = follow.id; }
            else if (FirstMatchTwoSeats.HumanSeat(s, u.team)) { u.order = "Idle"; u.work = 0; }
            else FirstMatchComputer.WorkerBuilt(u);
            if (u.team == FirstMatchRaces.PlayerTeam) notice?.Invoke(b.kind + " complete.");
        }

        static void ProductionTick(MatchState s, MatchUnit building)
        {
            // AI-081: the head's kind sets its work ticks (Footman and Grunt 95, Pikeman and Archer 120).
            string kind = FirstMatchTroops.HeadKind(s, building); int ticks = FirstMatchTroops.TrainTicks(kind);
            if (building.cooldown < ticks) building.cooldown++;
            if (building.cooldown < ticks) return;
            int team = building.team;
            // R17-A36-06 (AI-009): the head waits at full work until live capacity exists, so a lost Farm blocks spawning.
            int pop = FirstMatchTroops.Pop(kind); // AI-141: a Siege Engine takes 2
            if (s.used[team] + pop > PopulationLimit(s, team)) return;
            if (!TrySpawnCell(s, building, out var cell)) return;
            var trained = Add(s, s.nextId++, team, kind, cell.x, cell.y, FirstMatchTroops.MaxHp(kind) + FirstMatchProgression.VitalityBonus(s, team, kind)); // AI-130: Vitality (match.ts:284)
            FirstMatchStats.Trained(s, team, trained.kind); FirstMatchRally.Apply(s, building, trained); // AI-122
            if (trained.order == "Idle" && IsWorker(trained) && !FirstMatchTwoSeats.HumanSeat(s, trained.team)) FirstMatchComputer.WorkerSpawned(s, trained); // AI-304: a player's worker stays idle
            building.cooldown = 0; building.queued--; FirstMatchTroops.PopHead(building); s.used[team] += pop; s.reserved[team] = Math.Max(0, s.reserved[team] - pop);
        }

        // AI-009 spawn search: cells outside the producer, nearest first, ties by y then x, never on an occupied cell.
        public static bool TrySpawnCell(MatchState s, MatchUnit producer, out Cell cell)
        {
            cell = default; int best = int.MaxValue;
            bool ship = FirstMatchRaces.RoleOf(producer.kind) == Role.Port && FirstMatchRaces.IsShip(FirstMatchTroops.HeadKind(s, producer));
            if (!ship && TryHeroSlot(s, producer, out cell)) return true; // AI-263 (heroes) and AI-378 (every unit): the door cell, 2 cells out toward the map centre
            int reach = ship ? ShipSpawnCells : SpawnSearchCells; // AI-163a: a ship launches on the nearest free water (match.ts:1249-1257, within 6 cells)
            int order = int.MaxValue;
            for (int y = producer.y - reach; y <= producer.y + reach; y++)
            for (int x = producer.x - reach; x <= producer.x + reach; x++)
            {
                int d = (x - producer.x) * (x - producer.x) + (y - producer.y) * (y - producer.y);
                if (d == 0 || d > best || !(ship ? FirstMatchTerrain.IsWater(s, x, y) : FirstMatchTerrain.IsPassable(s, x, y)) || Occupied(s, x, y)) continue;
                int o = SeatOrder(s, producer.team, x, y); if (d == best && o > order) continue; // AI-408
                best = d; order = o; cell = new Cell(x, y);
            }
            return best != int.MaxValue;
        }

        // AI-263 (ruling 3, TS match.ts train slots rounded to cells): a trained hero takes the first free slot 2 cells out toward the map centre, else the nearest-free search above. D-263-01.
        // det-ok: Fixed slot offsets in TS fan order.
        static readonly int[] HeroSlotDx = { 2, 2, 2, 1, 1, -1, -1, -2 };
        // det-ok: Fixed slot offsets in TS fan order.
        static readonly int[] HeroSlotDy = { 0, 1, -1, 2, -2, 2, -2, 0 };
        public static bool TryHeroSlot(MatchState s, MatchUnit producer, out Cell cell)
        {
            int facing = producer.x < FirstMatchTerrain.Width(s) / 2 ? 1 : -1;
            int turn = producer.team != FirstMatchRaces.PlayerTeam && FirstMatchTerrain.Of(s) != null ? -1 : 1; // AI-408: the fan is the point mirror for the east seat
            for (int i = 0; i < HeroSlotDx.Length; i++)
            {
                int x = producer.x + HeroSlotDx[i] * facing, y = producer.y + HeroSlotDy[i] * turn;
                if (FirstMatchTerrain.IsPassable(s, x, y) && !Occupied(s, x, y)) { cell = new Cell(x, y); return true; }
            }
            cell = default; return false;
        }

        // AI-163a (economy.ts:149-152): a Port stands on land with water 1 to 3 cells away in a straight line (E, W, S or N).
        static bool TouchesWater(MatchState s, int x, int y)
        {
            for (int d = 1; d <= 3; d++) if (FirstMatchTerrain.IsWater(s, x + d, y) || FirstMatchTerrain.IsWater(s, x - d, y) || FirstMatchTerrain.IsWater(s, x, y + d) || FirstMatchTerrain.IsWater(s, x, y - d)) return true;
            return false;
        }

        static bool Occupied(MatchState s, int x, int y)
        {
            foreach (var u in s.units) if (u.hp > 0 && u.x == x && u.y == y) return true;
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y) return true;
            return false;
        }

        // Live population capacity: 10 plus 10 per completed Farm (AI-009), at most the settings cap (AI-105, match.ts:1154).
        public static int PopulationLimit(MatchState s, int team)
        {
            int cap = FirstMatchSettings.HeroStart(s) ? FirstMatchSettings.HeroStartPopulation : 10; // AI-459
            foreach (var b in s.buildings) if (b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.IsFarm(b.kind)) cap += 10; // AI-093: Farm role
            return Math.Min(cap, FirstMatchSettings.Cap(s));
        }

        public static int Pace(MatchUnit u) => FirstMatchRaces.PaceOf(u.kind); // AI-161p: the per-row table (FirstMatchRaces.Stats.Pace); every pre-AI-161p kind keeps its value (Worker 8, Scout 5, Knight 7, Transport 7, Warship 8, else 9)

        internal static void Walk(MatchState s, MatchUnit u, int workReach = -1, bool route = false)
        {
            u.walking = true;
            u.movement += 1 + FirstMatchProgression.SpeedStep(s, u.team) + FirstMatchAbilities.SpeedStep(s, u); if (u.movement < Pace(u)) return; // AI-130: Troop Speed; AI-161d: Windstride
            FirstMatchSpread.SettleMove(s, u); // AI-378: a Move arriving at a held cell takes the nearest free one
            if (u.x == u.targetX && u.y == u.targetY && !WorkerInside(s, u) && !(u.order == "Advance" && AdvanceTarget(s, u) != null)) { u.movement = 0; u.order = "Idle"; u.walking = false; return; }
            var next = Next(s, u, out bool pursuing, workReach: workReach);
            if (next.x == u.x && next.y == u.y)
            {
                if (WorkerInside(s, u) && LeaveStructure(s, u, true)) return;
                // A Move never enters a hostile structure, and an Attack walking to a last seen cell never enters a
                // hostile: both stop at the last free cell and become Idle. A pursuer waits for a free in-reach cell.
                u.movement = 0;
                if (u.order == "Defend") { ClearDefend(u); u.work = 0; } // AI-090 follow-up (F-090-02): no stale response fields behind an Idle
                if (u.order == "Move" || u.order == FirstMatchScout.ExploreOrder || ((u.order == "Attack" || u.order == "Advance" || u.order == "Defend") && !pursuing)) { u.order = "Idle"; u.walking = false; }
                return;
            }
            // AI-029 passage queue: a Move takes a free passage lane, else holds its stride (movement keeps counting)
            // for at most PassageWaitTicks, then passes through as AI-009 allows for friendly units.
            if (Queues(u) && FirstMatchTerrain.Of(s) == null)
            {
                next = Next(s, u, out _, true, workReach);
                if (next.x == u.x && next.y == u.y) return;
            }
            int dbx = next.x - u.x, dby = next.y - u.y;
            int stride = dbx != 0 && dby != 0 ? -DiagonalDebt(Pace(u)) : 0; // AI-361: diagonals add a stride debt
            if ((IsCombat(u) || u.fightTarget != 0) && s.combatMoves != null)
            {
                s.combatMoves.Add((u, next, stride, route));
                return;
            }
            u.movement = stride;
            if (route) DropAnchor(s, u, next);
            u.x = next.x; u.y = next.y;
        }

        // AI-425: choose the leading claim by origin (row, column, then ID for a stack).
        // Odd and even ticks prefer opposite ends of that order. Resolve from the snapshot
        // so the result never depends on which actor or seat is visited first.
        static void ResolveCombatMoves(MatchState s, List<(MatchUnit unit, Cell next, int stride, bool route)> moves)
        {
            if (moves.Count == 0) return;
            var claims = s.combatClaims ??= new Dictionary<Cell, MatchUnit>();
            claims.Clear();
            bool lowFirst = (s.tick & 1) != 0;
            foreach (var (u, next, _, _) in moves)
            {
                if (u.hp <= 0) continue;
                if (!claims.TryGetValue(next, out var lead))
                {
                    claims[next] = u;
                    continue;
                }
                bool lower = u.y != lead.y ? u.y < lead.y : u.x != lead.x ? u.x < lead.x : u.id < lead.id;
                if (lower == lowFirst) claims[next] = u;
            }
            foreach (var (u, next, stride, route) in moves)
            {
                if (u.hp <= 0) continue;
                var lead = claims[next];
                if (lead.team != u.team) { u.movement = Pace(u); continue; }
                // Two friends that chose the same free passage lane from the snapshot: one takes it, the other keeps holding its stride.
                if (lead != u && Queues(u) && InPassage(next.x, next.y) && FirstMatchTerrain.Of(s) == null) continue;
                u.movement = stride; if (route) DropAnchor(s, u, next); u.x = next.x; u.y = next.y;
            }
            moves.Clear();
            claims.Clear();
        }

        // AI-361: integer 0.414 * Pace, rounded (Pace 9 -> 4, 5 -> 2, 8 -> 3, 7 -> 3).
        public static int DiagonalDebt(int pace) => (pace * 414 + 500) / 1000;

        // The step Walk would take next; presentation previews the same cell (a queued unit previews its own cell).
        public static Cell NextCell(MatchState s, MatchUnit u)
        {
            if (WorkerInside(s, u) && (u.order == "Idle" || u.order == "Guard")) return ExitStep(s, u);
            // AI-205: a loaded gatherer walks to its drop-off while targetX/Y keeps its standing cell (GatherTick restores it), so the
            // preview aims where GatherTick's Walk does. Aiming at the stand made the render lerp back toward the deposit, then snap
            // about two cells forward on every step: the "zoom" out of the mine. Read-only; no state is changed.
            if (u.fightTarget != 0 && u.order != "Attack") { var ft = FightTarget(s, u); if (ft != null) { string o = u.order; int w = u.work; u.order = "Attack"; u.work = ft.id; var c = NextCell(s, u); u.order = o; u.work = w; return c; } } // AI-320
            if (u.order == "Gather" && u.cargo > 0)
            {
                var drop = DropOff(s, u); if (drop == null) return new Cell(u.x, u.y);
                int sx = u.targetX, sy = u.targetY; u.targetX = drop.x; u.targetY = drop.y;
                var step = Next(s, u, out _, workReach: 4); u.targetX = sx; u.targetY = sy; return step;
            }
            return PreviewStep(s, u, MovementTarget(s, u));
        }

        static Cell PreviewStep(MatchState s, MatchUnit u, MatchUnit target)
        {
            var next = NextToward(s, u, target, false, -1);
            if ((next.x == u.x && next.y == u.y) || !Queues(u) || FirstMatchTerrain.Of(s) != null) return next;
            return NextToward(s, u, target, true, -1);
        }

        public const int PassageWaitTicks = 20;
        public static bool InPassage(int x, int y) => (x == 17 || x == 18) && y >= 11 && y <= 14;
        static bool Queues(MatchUnit u) => (u.order == "Move" || u.order == "Advance") && u.movement < Pace(u) + PassageWaitTicks;

        // A passage cell held by another friendly unit that is still walking a Move order.
        static bool PassageHeld(MatchState s, MatchUnit u, int x, int y)
        {
            if (!InPassage(x, y) || FirstMatchTerrain.Of(s) != null) return false; // AI-117b: the passage is first-land terrain
            foreach (var v in s.units) if (v != u && v.team == u.team && v.hp > 0 && (v.order == "Move" || v.order == "Advance") && v.x == x && v.y == y && (v.x != v.targetX || v.y != v.targetY)) return true;
            return false;
        }

        // R17-A36-01: a pursuer (Attack on a visible target, Raid with a target) heads for its approach cell, and every
        // Attack or pursuit treats hostile units as blocked, so a chaser never stands on an enemy. Blocking is only
        // evaluated on the mover's neighbours, which a Human unit always sees.
        static MatchUnit MovementTarget(MatchState s, MatchUnit u) =>
            u.order == "Attack" ? VisibleAttackTarget(s, u) : u.order == "Defend" ? DefenseTarget(s, u) :
            u.order == "Raid" ? RaidTarget(s, u) : u.order == "Advance" ? AdvanceTarget(s, u) : null;

        static Cell Next(MatchState s, MatchUnit u, out bool pursuing, bool queue = false, int workReach = -1)
        {
            var target = MovementTarget(s, u);
            pursuing = target != null;
            return NextToward(s, u, target, queue, workReach);
        }

        // A route query is synchronous. Keep its predicate with the match so previews and
        // actual movement can both use it without allocating a closure per unit.
        internal sealed class RouteBlocker
        {
            readonly MatchState state;
            internal readonly Func<int, int, bool> Blocked;
            internal MatchUnit unit;
            internal bool ship, avoid, queue;

            internal RouteBlocker(MatchState state)
            {
                this.state = state;
                Blocked = IsBlocked;
            }

            bool IsBlocked(int x, int y) =>
                (!ship && StructureAt(state, x, y, 1 - unit.team)) ||
                (avoid && HostileUnitAt(state, unit.team, x, y)) ||
                (!ship && queue && PassageHeld(state, unit, x, y));
        }

        static Cell NextToward(MatchState s, MatchUnit u, MatchUnit target, bool queue, int workReach)
        {
            int gx = u.targetX, gy = u.targetY;
            if (target != null && !ApproachCell(s, u, target, out gx, out gy)) { gx = target.x; gy = target.y; }
            var blocker = s.routeBlocker ??= new RouteBlocker(s);
            blocker.unit = u;
            blocker.ship = FirstMatchRaces.IsShip(u.kind);
            blocker.avoid = target != null || u.order == "Attack" || u.order == "Defend";
            blocker.queue = queue;
            if (blocker.ship) return FirstMatchTerrain.ShipStep(s, u.x, u.y, gx, gy, blocker.Blocked);
            var view = FirstMatchWalls.View(s, u.team, IsWorker(u));
            // SettleMove can redirect a worker off its own structure. If no stand was found, keep it off that footprint.
            if (IsWorker(u) && u.order == "Move" && StructureAt(s, gx, gy, u.team)) return new Cell(u.x, u.y);
            var step = Step(gx, gy);
            if (workReach >= 0 && Gap(step.x, step.y, gx, gy) <= workReach && StructureAt(s, step.x, step.y))
            {
                if (!FindWorkStand(s, u, view, gx, gy, workReach, out var stand)) return new Cell(u.x, u.y);
                step = Step(stand.x, stand.y);
            }
            return step;

            Cell Step(int x, int y) => view == null
                ? FirstMatchTerrain.NextStep(s, u.x, u.y, x, y, blocker.Blocked)
                : view.NextStep(u.x, u.y, x, y, blocker.Blocked);
        }

        // The free cell from which `u` is in reach of `target`: nearest by path, ties by SeatOrder, never
        // the target's own cell. Free means no other live unit or structure; a Human pursuer ignores hostiles it
        // cannot see. False when every in-reach cell is taken; the pursuer then closes on the target and waits.
        static bool ApproachCell(MatchState s, MatchUnit u, MatchUnit target, out int ax, out int ay)
        {
            ax = u.x; ay = u.y; int best = int.MaxValue, order = int.MaxValue, w = FirstMatchCombat.ReachCells(u.kind, FirstMatchProgression.RangeBonus(s, u.team, u.kind) + FirstMatchAbilities.ReachBonus(s, u)); // AI-081: 4 for an Archer, 2 for melee
            // Adjacent diagonal melee pursuers can trade corners forever if each takes
            // its mirrored approach. Give both the same preference at that distance.
            bool diagonalContact = CellDist2(u, target) == 2;
            int width = FirstMatchTerrain.Width(s);
            bool ship = FirstMatchRaces.IsShip(u.kind);
            var terrain = FirstMatchTerrain.Of(s);
            var view = ship ? terrain?.Water : FirstMatchWalls.View(s, u.team, IsWorker(u)) ?? terrain;
            for (int y = target.y - w; y <= target.y + w; y++)
            for (int x = target.x - w; x <= target.x + w; x++)
            {
                if ((x == target.x && y == target.y) || !(ship ? FirstMatchTerrain.IsWater(s, x, y) : FirstMatchTerrain.IsPassable(s, x, y))) continue;
                if ((!ship && StructureAt(s, x, y)) || !Reaches(s, u, x, y, target) || Taken(s, u, x, y)) continue;
                int d = view != null ? view.DistanceFrom(u.x, u.y, x, y) :
                    ship ? -1 : FirstMatchPath.Distance(u.x, u.y, x, y);
                int candidate = diagonalContact ? y * width + x : SeatOrder(s, u.team, x, y);
                if (d >= 0 && (d < best || (d == best && candidate < order))) { best = d; order = candidate; ax = x; ay = y; }
            }
            return best != int.MaxValue;
        }

        static bool Taken(MatchState s, MatchUnit u, int x, int y)
        {
            bool seen = TeamSeesCell(s, u.team, x, y); // AI-093 (D4)
            foreach (var v in s.units) if (v.x == x && v.y == y && v != u && v.hp > 0 && (v.team == u.team || (seen && FirstMatchVisibility.PassesAmbush(s, u.team, v, u)))) return true;
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y && (b.team == u.team || seen)) return true;
            return false;
        }

        internal static bool StructureAt(MatchState s, int x, int y, int team = -1)
        {
            if (FirstMatchWalls.TryStructureAt(s, x, y, team, out bool covered)) return covered;
            foreach (var b in s.buildings)
                if (b.x == x && b.y == y && b.hp > 0 && (team < 0 || b.team == team)) return true;
            foreach (var u in s.units)
                if (u.x == x && u.y == y && u.hp > 0 && (team < 0 || u.team == team) && IsHeadquarters(u)) return true;
            return false;
        }

        static bool WorkerInside(MatchState s, MatchUnit u) => IsWorker(u) && StructureAt(s, u.x, u.y, u.team);

        static int Gap(int x, int y, int gx, int gy) => (x - gx) * (x - gx) + (y - gy) * (y - gy);

        static bool FindWorkStand(MatchState s, MatchUnit u, MapTerrain view, int gx, int gy, int reach, out Cell stand)
        {
            stand = default;
            int best = int.MaxValue, tie = int.MaxValue;
            for (int y = gy - 2; y <= gy + 2; y++)
            for (int x = gx - 2; x <= gx + 2; x++)
            {
                if (Gap(x, y, gx, gy) > reach || !FirstMatchTerrain.IsPassable(s, x, y) || StructureAt(s, x, y)) continue;
                int distance = view == null ? FirstMatchTerrain.Distance(s, u.x, u.y, x, y) : view.Distance(u.x, u.y, x, y);
                int order = SeatOrder(s, u.team, x, y);
                if (distance < 0 || distance > best || (distance == best && order >= tie)) continue;
                stand = new Cell(x, y); best = distance; tie = order;
            }
            return best != int.MaxValue;
        }

        // Find an exit through the connected friendly footprint. The first free land cell ends the
        // search, so each forced step reduces the hop count to the outside, even in a dense block.
        static Cell ExitStep(MatchState s, MatchUnit u)
        {
            bool Open(int x, int y) => FirstMatchTerrain.IsPassable(s, x, y) && !StructureAt(s, x, y, 1 - u.team);
            int dir = u.team == 0 ? 1 : -1, vertical = FirstMatchTerrain.Of(s) == null ? 1 : dir;
            var start = new Cell(u.x, u.y);
            Cell fallback = start;
            var queue = new Queue<(Cell cell, Cell first)>();
            var seen = new HashSet<Cell> { start };
            queue.Enqueue((start, start));
            while (queue.Count > 0)
            {
                var (cell, first) = queue.Dequeue();
                if (!StructureAt(s, cell.x, cell.y, u.team))
                {
                    if (!Occupied(s, cell.x, cell.y)) return first;
                    if (fallback == start) fallback = first;
                    continue;
                }
                for (int dy = -vertical; dy != 2 * vertical; dy += vertical)
                for (int dx = -dir; dx != 2 * dir; dx += dir)
                {
                    var next = new Cell(cell.x + dx, cell.y + dy);
                    if (!Open(next.x, next.y) || (dx != 0 && dy != 0 && (!Open(next.x, cell.y) || !Open(cell.x, next.y))) || !seen.Add(next)) continue;
                    queue.Enqueue((next, cell.Equals(start) ? next : first));
                }
            }
            return fallback;
        }

        static bool LeaveStructure(MatchState s, MatchUnit u, bool strideDue)
        {
            u.walking = true;
            if (!strideDue)
            {
                u.movement += 1 + FirstMatchProgression.SpeedStep(s, u.team) + FirstMatchAbilities.SpeedStep(s, u);
                if (u.movement < Pace(u)) return true;
            }
            var step = ExitStep(s, u);
            if (step.x == u.x && step.y == u.y) return false;
            u.movement = step.x != u.x && step.y != u.y ? -DiagonalDebt(Pace(u)) : 0;
            u.x = step.x; u.y = step.y;
            return true;
        }

        static bool HostileUnitAt(MatchState s, int team, int x, int y)
        {
            foreach (var v in s.units)
                if (v.team != team && v.hp > 0 && v.x == x && v.y == y && TeamSeesCell(s, team, x, y) &&
                    FirstMatchVisibility.PassesAmbush(s, team, v)) return true;
            return false;
        }

        static MatchUnit VisibleAttackTarget(MatchState s, MatchUnit u)
        { var t = AttackTarget(s, u.work); return CanSee(s, u, t) ? t : null; }

        // AI-127a: an Attack order's target is a unit or a building (ids are unique across both lists).
        public static MatchUnit AttackTarget(MatchState s, int id) => Find(s, id) ?? FindById(s.buildings, id);

        // R17-U06c: chase while visible; if hidden, walk to the last seen cell (targetX/Y) and stop there unless the
        // target is seen again first. Strikes in passing during that walk.
        // R17-A36-02 (Phaser match.ts:1537-1548): a missing or dead target is handled like a hidden one, so a death in
        // fog is not revealed. Idle at once only when the death is seen: this unit's own kill, or a corpse still on a
        // visible cell this step.
        static void AttackTick(MatchState s, MatchUnit u, Action<int, int> strike)
        {
            var target = AttackTarget(s, u.work);
            if (CanSee(s, u, target))
            {
                u.targetX = target.x; u.targetY = target.y;
                if (Reaches(s, u, u.x, u.y, target))
                { if (StrikeReady(s, u)) Strike(s, u, target, strike); return; }
            }
            else if (target != null && target.hp <= 0 && TeamSeesCell(s, u.team, target.x, target.y)) { u.order = "Idle"; return; } // AI-093 (D4)
            else StrikeInReach(s, u, strike);
            Walk(s, u);
        }

        // AI-072 attack-move. The order keeps its destination in targetX/Y and stores no target: every tick it picks the
        // nearest hostile combat unit within RaidAcquireCells that the unit can see (Human fog, so hidden enemies are
        // ignored), ties by lower ID. It stands and strikes while that target is in reach, closes on it otherwise, and
        // resumes the walk once none is visible. Reaching the destination with no target ends it Idle like a Move.
        public static MatchUnit AdvanceTarget(MatchState s, MatchUnit u)
        {
            MatchUnit target = null; // AI-340: the shared ranking (class, separation, hp, id) inside RaidAcquireCells
            foreach (var e in s.units)
            {
                if (e.team == u.team || e.hp <= 0 || CellDist2(e, u) > RaidAcquireCells * RaidAcquireCells || !IsCombat(e) || !CanSee(s, u, e)) continue;
                if (!MayChase(s, u, e)) continue; // AI-454
                if (Outranks(s, u, e, target)) target = e;
            }
            // A formation slot can be outside melee reach of the Hall it surrounds.
            // Close on a visible Hall near the destination before treating Advance as complete.
            if (target == null && !FirstMatchRaces.IsShip(u.kind) &&
                AdvanceGoalDistance2(u, u) <= GroupSlotSteps * GroupSlotSteps)
            {
                foreach (var e in s.units)
                {
                    if (e.team == u.team || e.hp <= 0 || !IsHeadquarters(e) ||
                        AdvanceGoalDistance2(u, e) > RaidAcquireCells * RaidAcquireCells || !CanSee(s, u, e)) continue;
                    if (Outranks(s, u, e, target)) target = e;
                }
            }
            return target;
        }

        static int AdvanceGoalDistance2(MatchUnit u, MatchUnit from)
        {
            int dx = from.x - u.targetX, dy = from.y - u.targetY;
            return dx * dx + dy * dy;
        }

        // AI-454: the chase limit. A unit with an anchor (fightHome: where an attack-move left its route, or where an idle unit stood) goes only for enemies it already
        // reaches or that stand within `cells` of the anchor (attack-move: LeashCells; answering a hit: DefenseLeashCells, the Defend order's own leash). It reads the enemy's cell and the fixed anchor, never the unit's own distance, so it cannot flip back and forth.
        static bool MayChase(MatchState s, MatchUnit u, MatchUnit e, int cells = LeashCells)
        {
            if (u.fightHome == 0 || u.fightTarget != 0 || Reaches(s, u, u.x, u.y, e)) return true;
            int stride = FirstMatchTerrain.AnchorStride(s), h = u.fightHome - 1, dx = e.x - h % stride, dy = e.y - h / stride;
            return dx * dx + dy * dy <= cells * cells;
        }

        // AI-454 / AI-466: the anchor is dropped only by a step of the soldier's own route (never a pursuit step) that ends closer to the goal in targetX/Y than
        // both the cell it left and the anchor. MayDropAnchor is asked before the step: no enemy left within sight range of the attack-move (one it gave up
        // on and still walks beside counts).
        static bool MayDropAnchor(MatchState s, MatchUnit u)
        {
            if (u.fightHome == 0 || u.fightTarget != 0) return false;
            foreach (var e in s.units)
                if (e.team != u.team && e.hp > 0 && IsCombat(e) && CellDist2(e, u) <= RaidAcquireCells * RaidAcquireCells && CanSee(s, u, e)) return false;
            return true;
        }

        static void DropAnchor(MatchState s, MatchUnit u, Cell next)
        {
            int stride = FirstMatchTerrain.AnchorStride(s), h = u.fightHome - 1, gx = u.targetX, gy = u.targetY;
            int after = (next.x - gx) * (next.x - gx) + (next.y - gy) * (next.y - gy), ax = h % stride - gx, ay = h / stride - gy;
            if (after < (u.x - gx) * (u.x - gx) + (u.y - gy) * (u.y - gy) && after < ax * ax + ay * ay) u.fightHome = 0;
        }

        static void AdvanceTick(MatchState s, MatchUnit u, Action<int, int> strike)
        {
            var target = AdvanceTarget(s, u); // AI-454: against the anchor as it stands
            if (target == null) { bool route = MayDropAnchor(s, u); StrikeInReach(s, u, strike); Walk(s, u, route: route); return; }
            if (Reaches(s, u, u.x, u.y, target)) { if (u.cooldown == 0) Strike(s, u, target, strike); return; }
            if (u.fightHome == 0) u.fightHome = HomeOf(s, u); // AI-454: it leaves its route here
            Walk(s, u);
        }

        // AI-009 Orc raid: nearest combat unit within three cells, ties by lower ID; otherwise the route, then the HQ.
        static MatchUnit RaidTarget(MatchState s, MatchUnit u)
        {
            MatchUnit target = null; // AI-340: the shared ranking
            foreach (var e in s.units)
            {
                if (e.team == u.team || e.hp <= 0 || CellDist2(e, u) > RaidAcquireCells * RaidAcquireCells || !IsCombat(e) || !CanSee(s, u, e)) continue;
                if (!MayChase(s, u, e)) continue; // AI-454: a raid is the computer's attack-move
                if (Outranks(s, u, e, target)) target = e;
            }
            if (target == null && (FirstMatchDifficulty.WorkerPreference(s) || FirstMatchComputer.HuntsWorkers(s))) // AI-136 Rush; AI-094 (D-130-06): Hard takes the nearest worker the raider sees, any distance, ties by lower id
            {
                int bestW = int.MaxValue;
                foreach (var e in s.units)
                {
                    if (e.team == u.team || e.hp <= 0 || !IsWorker(e) || !CanSee(s, u, e) || !CanEverStrike(s, u, e)) continue;
                    int d = (e.x - u.x) * (e.x - u.x) + (e.y - u.y) * (e.y - u.y);
                    if (d < bestW || (d == bestW && e.id < target.id)) { bestW = d; target = e; }
                }
            }
            if (target == null && u.work >= 4 && u.work != SoftRaid) { var hq = s.units.Find(e => e.team != u.team && e.hp > 0 && IsHeadquarters(e)); if (CanSee(s, u, hq)) target = hq; } // AI-027: attack the HQ only when the Orcs see it; otherwise hold
            return target;
        }

        // AI-094: a worker is a preferred target only when the raider can ever strike it from a passable neighbouring cell (ApproachCell
        // never offers the target's own cell). Since D-094-01 every melee attacker reaches an orthogonal neighbour, so this stays as a
        // general guard (a worker walled in by terrain). Static geometry, no occupancy.
        static bool CanEverStrike(MatchState s, MatchUnit u, MatchUnit e)
        {
            int w = FirstMatchCombat.ReachCells(u.kind, FirstMatchProgression.RangeBonus(s, u.team, u.kind) + FirstMatchAbilities.ReachBonus(s, u));
            for (int y = e.y - w; y <= e.y + w; y++)
            for (int x = e.x - w; x <= e.x + w; x++)
                if ((x != e.x || y != e.y) && FirstMatchTerrain.IsPassable(s, x, y) && Reaches(s, u, x, y, e)) return true;
            return false;
        }

        internal const int SoftRaid = 8; // AI-353d: Raid work value for a raid walking to a computer-chosen soft target (0-4 are the base route); internal, so rules-export.json is unchanged
        // det-ok: the First Land raid route along y = 13; only read.
        static readonly int[] RaidWaypointX = { 24, 19, 14, 9 };

        static void RaidTick(MatchState s, MatchUnit u, Action<int, int> strike)
        {
            var terrain = FirstMatchTerrain.Of(s);
            var target = RaidTarget(s, u);
            if (target != null)
            {
                if (Reaches(s, u, u.x, u.y, target)) { if (u.cooldown == 0) Strike(s, u, target, strike); return; }
                if (u.fightHome == 0 && IsCombat(target)) u.fightHome = HomeOf(s, u); // AI-454
                u.targetX = target.x; u.targetY = target.y; Walk(s, u); return;
            }
            if (u.work == SoftRaid) // AI-353d: a soft-target raid walks to its goal in targetX/Y; on arrival it joins the normal route to the base
            {
                if ((u.x - u.targetX) * (u.x - u.targetX) + (u.y - u.targetY) * (u.y - u.targetY) <= RaidAcquireCells * RaidAcquireCells || (u.x == u.targetX && u.y == u.targetY)) u.work = 0; else Walk(s, u, route: MayDropAnchor(s, u));
                return;
            }
            if (u.work >= 4)
            {   // AI-466: a finished route has no step left to take; the anchor goes once the raider stands closer to the enemy base than it, with no enemy near
                if (MayDropAnchor(s, u))
                {
                    int gx = RaidWaypointX[3], gy = 13; if (terrain != null) terrain.Base(1 - u.team, out gx, out gy);
                    int stride = FirstMatchTerrain.AnchorStride(s), h = u.fightHome - 1, ax = h % stride - gx, ay = h / stride - gy;
                    if ((u.x - gx) * (u.x - gx) + (u.y - gy) * (u.y - gy) < ax * ax + ay * ay) u.fightHome = 0;
                }
                return;
            }
            if (terrain == null) { u.targetX = RaidWaypointX[u.work]; u.targetY = 13; if (u.x == u.targetX && u.y == u.targetY) u.work++; else Walk(s, u, route: MayDropAnchor(s, u)); return; }
            // AI-117b / AI-130h (D-130-02): on a map the raid heads for the start cell of the enemy seat's Hall (a fixed start is
            // public map data; never Phaser's corner probe). Within RaidAcquireCells of it the route is done (work 4), so RaidTarget
            // takes the Hall once seen.
            terrain.Base(1 - u.team, out int bx, out int by);
            u.targetX = bx; u.targetY = by;
            if ((u.x - bx) * (u.x - bx) + (u.y - by) * (u.y - by) <= RaidAcquireCells * RaidAcquireCells) u.work = 4; else Walk(s, u, route: MayDropAnchor(s, u));
        }

        // R17-U06a/b: Idle, Guard and Move strike the nearest visible hostile already in reach, ties by lower ID, and
        // never move to do so. Stop never strikes.
        static void StrikeInReach(MatchState s, MatchUnit u, Action<int, int> strike)
        {
            if (!IsCombat(u) || u.cooldown != 0) return;
            var target = AutoTarget(s, u);
            if (target != null) Strike(s, u, target, strike);
        }

        public static MatchUnit AutoTarget(MatchState s, MatchUnit u)
        {
            var target = PickInReach(s, u, s.units, null);
            return PickInReach(s, u, s.buildings, target);
        }

        static MatchUnit PickInReach(MatchState s, MatchUnit u, List<MatchUnit> candidates, MatchUnit target)
        {
            int rangeBonus = FirstMatchProgression.RangeBonus(s, u.team, u.kind) + FirstMatchAbilities.ReachBonus(s, u);
            foreach (var e in candidates)
            {
                if (e.team == u.team || e.hp <= 0 ||
                    !FirstMatchCombat.InReach(u.kind, u.x, u.y, e.kind, e.x, e.y, rangeBonus) || !CanSee(s, u, e)) continue;
                if (Outranks(s, u, e, target)) target = e; // AI-340: class, then AI-219 separation, then hp, then id
            }
            return target;
        }

        // AI-320 (user 2026-12-22): auto-fight. Every seat runs the same rules (the computer included); nothing here reads a seat.
        //  * Acquire: an Idle combat unit (not the computer's Guard hold marker) takes the nearest visible enemy unit within its acquire radius (combat units before
        //    workers and Scouts, then nearest, then lower id), checked every AcquireEvery ticks by (tick + id). The radius is the attack
        //    reach in cells plus 2, at most AcquireCap: melee 4, Pikeman 4, Archer 6, Crossbowman 7, Siege 7. It remembers its cell as home.
        //  * Chase and leash: the unit fights as an Attack order would (overlay: its order stays Idle or Guard), but gives up when it
        //    stands more than LeashCells from home, when the target dies or is lost to fog, or after the expiry (EngageTicks, refreshed to
        //    EngageRefresh while in reach). It then walks home on a plain Move and is Idle again there.
        //  * Retaliation: a unit that is hit while Idle already answers through CallDefenders (Defend); a Move, Attack, Advance, Stop or
        //    Raid unit keeps its order (a plain Move is a force move, classic RTS). Workers answer only a hit on themselves: see Retaliate.
        //  * Workers never acquire. Hit while Gather, Idle or Guard (any cargo), a worker fights its attacker within WorkerLeashCells of
        //    where it was hit for at most WorkerFightTicks, then its own order resumes (the overlay leaves order, work and cargo alone).
        public const int AcquireCap = 7, AcquireEvery = 4, LeashCells = 8, WorkerLeashCells = 4, EngageTicks = 160, EngageRefresh = 60, WorkerFightTicks = 100;

        public static int AcquireCells(string kind) => Math.Min(AcquireCap, FirstMatchCombat.ReachCells(kind) + 2);

        static bool CanFight(MatchUnit u) => u.order == "Idle" || u.order == "Guard" ? IsCombat(u) || IsWorker(u) : u.order == "Gather" && IsWorker(u);

        static int HomeOf(MatchState s, MatchUnit u) => u.y * FirstMatchTerrain.AnchorStride(s) + u.x + 1;

        // The overlay's live target, or null when the fight is over (pure: callers that must clear the fields call EndFight).
        public static MatchUnit FightTarget(MatchState s, MatchUnit u)
        {
            if (u.fightTarget == 0 || u.fightHome <= 0 || !CanFight(u) || s.tick >= u.fightUntil) return null;
            var t = Find(s, u.fightTarget);
            if (t == null || !CanSee(s, u, t)) return null;
            int stride = FirstMatchTerrain.AnchorStride(s), h = u.fightHome - 1, hx = h % stride, hy = h / stride, lim = IsWorker(u) ? WorkerLeashCells : LeashCells;
            return (u.x - hx) * (u.x - hx) + (u.y - hy) * (u.y - hy) > lim * lim ? null : t;
        }

        // Clears the overlay. A combat unit that is away from home walks back on a plain Move; a worker keeps its own order.
        static void EndFight(MatchState s, MatchUnit u)
        {
            int h = u.fightHome - 1; u.fightTarget = 0; u.fightHome = 0; u.fightUntil = 0;
            if (h < 0 || IsWorker(u) || (u.order != "Idle" && u.order != "Guard")) return;
            int stride = FirstMatchTerrain.AnchorStride(s), hx = h % stride, hy = h / stride;
            if (u.x == hx && u.y == hy) return;
            u.order = "Move"; u.targetX = hx; u.targetY = hy; u.work = 0; ClearHold(u);
            u.fightHome = h + 1; // AI-454: a Move that still has a home is the walk back; it may answer a hit (CallDefenders)
        }

        // AI-340: the shared candidate for Acquire and re-acquire (units only, ships only fight ships, inside the acquire radius, seen).
        static MatchUnit PickAcquire(MatchState s, MatchUnit u, bool leashed = false)
        {
            int r = AcquireCells(u.kind); MatchUnit target = null; bool ship = FirstMatchRaces.IsShip(u.kind);
            foreach (var e in s.units)
            {
                if (e.team == u.team || e.hp <= 0 || CellDist2(e, u) > r * r || !FirstMatchRaces.Of(e.kind).IsUnit || FirstMatchRaces.IsShip(e.kind) != ship) continue;
                if (!CanSee(s, u, e) || (leashed && !MayChase(s, u, e))) continue;
                if (Outranks(s, u, e, target)) target = e;
            }
            return target;
        }

        // `force` skips the 4-tick cadence (AI-341: a unit whose Attack or Defend just ended by a kill looks again at once).
        static void Acquire(MatchState s, MatchUnit u, bool force = false)
        {
            if (!force && (s.tick + u.id) % AcquireEvery != 0) return;
            var target = PickAcquire(s, u);
            if (target == null) return;
            u.fightTarget = target.id; u.fightHome = HomeOf(s, u); u.fightUntil = s.tick + EngageTicks;
        }

        // AI-340: does candidate `e` rank before `best` for striker `u`? A ranged striker first leaves out a target that its team's arrows in flight already
        // kill (AI-341), then: class (can hit back now, ranged, melee, worker or Scout, structure), edge separation (AI-219), lower hp, lower id.
        // Pure on the state, the same for every seat; best == null always loses.
        public static bool Outranks(MatchState s, MatchUnit u, MatchUnit e, MatchUnit best)
        {
            if (best == null) return true;
            if (!s.fixtureNoArrowGuard && FirstMatchTroops.IsRanged(u.kind)) { bool ce = Covered(s, e), cb = Covered(s, best); if (ce != cb) return cb; }
            int ke = TargetClass(s, u, e), kb = TargetClass(s, u, best);
            if (ke != kb) return ke < kb;
            int c = FirstMatchCombat.CompareSeparation(u, e, u, best);
            if (c != 0) return c < 0;
            if (e.hp != best.hp) return e.hp < best.hp;
            return e.id < best.id;
        }

        public const int ClassHitsBack = 0, ClassRanged = 1, ClassMelee = 2, ClassWorker = 3, ClassStructure = 4;

        public static int TargetClass(MatchState s, MatchUnit u, MatchUnit e)
        {
            if (!FirstMatchRaces.Of(e.kind).IsUnit) return ClassStructure;
            if (!IsCombat(e)) return ClassWorker;
            if (Reaches(s, e, e.x, e.y, u)) return ClassHitsBack;
            return FirstMatchTroops.IsRanged(e.kind) ? ClassRanged : ClassMelee;
        }

        // AI-341: damage of the arrows in flight at `b` (each predicted with the hit's own terms), and whether it already covers b's hp.
        // Derived from the missile list; no state of its own.
        public static int PendingDamage(MatchState s, MatchUnit b)
        {
            var list = s.missiles?.list; if (list == null || list.Count == 0) return 0;
            int sum = 0;
            foreach (var m in list)
            {
                if (m.target != b.id) continue;
                sum += ArrowDamage(s, m, b);
            }
            return sum;
        }

        // What the arrow `m` would do to `b` if it landed now (same terms as Hit).
        public static int ArrowDamage(MatchState s, MatchMissile m, MatchUnit b) =>
            CounterDamage(m.kind, b.kind, HitDamage(s, m.team, m.kind, b, MissilePower(s, m), m.attacker));

        public static bool Covered(MatchState s, MatchUnit b) => b.hp > 0 && PendingDamage(s, b) >= b.hp;

        // Runs the overlay as an Attack order on the target and puts the real order back (a Gather worker also gets its stand cell back).
        static bool EngageTick(MatchState s, MatchUnit u, Action<int, int> strike)
        {
            var t = FightTarget(s, u);
            if (t == null)
            {
                // AI-341: a combat unit whose target died takes the next one in reach at once (same tick, home and leash kept); none = the home walk.
                var old = u.fightTarget == 0 ? null : Find(s, u.fightTarget);
                if (!IsWorker(u) && u.fightHome > 0 && CanFight(u) && s.tick < u.fightUntil && (u.fightTarget == 0 || old == null || old.hp <= 0))
                {
                    var next = PickAcquire(s, u);
                    if (next != null) { u.fightTarget = next.id; u.fightUntil = s.tick + EngageTicks; t = FightTarget(s, u); }
                }
                if (t == null) { EndFight(s, u); return false; }
            }
            if (!s.fixtureNoArrowGuard && !IsWorker(u) && FirstMatchTroops.IsRanged(u.kind) && Covered(s, t)) // AI-341: its arrows are already enough: take the best target that is not
            { var alt = PickAcquire(s, u); if (alt != null && alt != t && !Covered(s, alt)) { u.fightTarget = alt.id; t = alt; } }
            string order = u.order; int work = u.work, tx = u.targetX, ty = u.targetY;
            u.order = "Attack"; u.work = t.id;
            AttackTick(s, u, strike);
            u.order = order; u.work = work;
            if (order == "Gather") { u.targetX = tx; u.targetY = ty; }
            if (t.hp > 0 && Reaches(s, u, u.x, u.y, t)) u.fightUntil = Math.Max(u.fightUntil, s.tick + EngageRefresh);
            return true;
        }

        // A worker hit by an enemy unit while it gathers or idles starts the fight overlay (cargo is kept; Stop, Move, Build and Repair orders are left alone).
        static void StartWorkerFight(MatchState s, MatchUnit victim, MatchUnit attacker)
        {
            if (victim.hp <= 0 || attacker.hp <= 0 || !IsWorker(victim) || !FirstMatchRaces.Of(attacker.kind).IsUnit || !CanFight(victim) || !CanSee(s, victim, attacker)) return;
            if (victim.fightTarget == 0) { victim.fightTarget = attacker.id; victim.fightHome = HomeOf(s, victim); }
            if (victim.fightTarget == attacker.id) victim.fightUntil = s.tick + WorkerFightTicks;
        }

        // A worker's strike is gated by `queued` (its `cooldown` belongs to Gather and Repair); every other unit uses `cooldown`.
        static bool StrikeReady(MatchState s, MatchUnit u) => IsWorker(u) ? u.queued <= s.tick : u.cooldown == 0;

        // AI-130: the reach test of a unit's own strikes, with its team's Ranged Reach research (Ranged units only).
        static bool Reaches(MatchState s, MatchUnit u, int x, int y, MatchUnit t) =>
            FirstMatchCombat.InReach(u.kind, x, y, t.kind, t.x, t.y, FirstMatchProgression.RangeBonus(s, u.team, u.kind) + FirstMatchAbilities.ReachBonus(s, u));

        // AI-130 (AI-130d; Phaser match.ts:1531-1568, 1911): a completed tower is a static attacker. Its cooldown (the building's
        // `cooldown`, unused by a non-producer) elapses every step; when ready it fires an arrow at the enemy unit it can see in reach
        // with the smallest edge separation, ties by lower id. Units only, never structures; it never moves.
        static void TowerTick(MatchState s, MatchUnit tower)
        {
            FirstMatchCombat.ElapseCooldown(ref tower.cooldown);
            if (tower.cooldown == 0) DefenseShot(s, tower, false);
        }

        static void DefenseShot(MatchState s, MatchUnit tower, bool hall)
        {
            if (hall && s.tick < tower.fightUntil) return;
            int bonus = hall ? 0 : FirstMatchProgression.RangeBonus(s, tower.team, tower.kind);
            MatchUnit target = null;
            foreach (var e in s.units)
            {
                if (e.team == tower.team || e.hp <= 0) continue;
                bool inRange = hall ? CellDist2(tower, e) <= FirstMatchRaces.HallShotCells * FirstMatchRaces.HallShotCells && IsCombat(e) :
                    FirstMatchCombat.InReach(tower.kind, tower.x, tower.y, e.kind, e.x, e.y, bonus);
                if (!inRange || !CanSee(s, tower, e)) continue;
                int c = target == null ? -1 : FirstMatchCombat.CompareSeparation(tower, e, tower, target);
                if (c < 0 || (c == 0 && e.id < target.id)) target = e;
            }
            if (target == null) return;
            if (hall) tower.fightUntil = s.tick + FirstMatchRaces.HallShotTicks;
            else tower.cooldown = FirstMatchCombat.CooldownTicks(tower.kind);
            FirstMatchMissiles.Launch(s, tower, target);
        }

        static void Strike(MatchState s, MatchUnit a, MatchUnit b, Action<int, int> strike)
        {
            if (!s.fixtureNoArrowGuard && FirstMatchTroops.IsRanged(a.kind) && Covered(s, b)) return; // AI-341: the arrows already in flight kill it; keep the shot (no cooldown spent)
            FirstMatchCombat.RevealAmbusher(s, a);
            strike?.Invoke(a.id, s.tick);
            if (IsWorker(a)) { a.queued = s.tick + FirstMatchCombat.CooldownTicks(a.kind); a.retaliationTarget = b.id; } else a.cooldown = FirstMatchKits.AttackCooldown(s, a, FirstMatchCombat.CooldownTicks(a.kind)); // AI-320: a worker's cooldown field is Gather's
            // AI-091 (closes D-086-01): a ranged shot launches an arrow that lands FlightTicks later (FirstMatchMissiles.Land -> Hit).
            if (FirstMatchTroops.IsRanged(a.kind)) { FirstMatchMissiles.Launch(s, a, b); return; }
            s.strikeBatch.Add((a, b, HitDamage(s, a.team, a.kind, b, 0, a.id)));
        }

        // AI-425: all actors commit their melee hits before any of those hits can kill a striker.
        // Apply fixed damage in actor order for deterministic kill credit, then handle responses.
        static void ResolveStrikes(MatchState s, List<(MatchUnit attacker, MatchUnit target, int damage)> strikes, Action<int, int> strike)
        {
            foreach (var (a, b, damage) in strikes)
            {
                if (b.hp <= 0) continue;
                ApplyDamage(s, a.team, a.kind, b, CounterDamage(a.kind, b.kind, damage), a.id);
                int splash = FirstMatchKits.CleaveDamage(s, a.team, a.kind, damage); // AI-301d
                bool ogre = a.kind == FirstMatchRaces.Ogre;
                if (ogre) splash = FirstMatchCombat.Scaled(damage, FirstMatchRaces.OgreCleavePercent);
                MatchUnit secondary = null;
                for (int i = 0; splash > 0 && i < s.units.Count; i++)
                {
                    var e = s.units[i];
                    if (e == b || e.team == a.team || e.hp <= 0 || (ogre && !FirstMatchRaces.Of(e.kind).IsUnit) ||
                        Math.Abs(e.x - b.x) > 1 || Math.Abs(e.y - b.y) > 1) continue;
                    if (!ogre) ApplyDamage(s, a.team, a.kind, e, splash, a.id);
                    // Quantum walks actors by ID. The oracle can append a lower ID after ferry unloading.
                    else if (secondary == null || e.id < secondary.id) secondary = e;
                }
                if (secondary != null) ApplyDamage(s, a.team, a.kind, secondary, splash, a.id);
            }
            foreach (var (a, b, _) in strikes)
            {
                if (a.hp <= 0) continue;
                if (a.order == "Attack" && a.work == b.id && b.hp <= 0)
                {
                    a.order = "Idle";
                    if (a.fightTarget == 0 && IsCombat(a)) Acquire(s, a, true);
                }
                if (a.team != b.team)
                {
                    Retaliate(s, b, a, strike);
                    CallDefenders(s, b, a);
                }
            }
            strikes.Clear();
        }

        // AI-178: workers and Scouts can strike back in place when hit. Their queued field saves the cooldown without
        // borrowing Gather's deposit or Repair's progress from cooldown. Other roles use queued for production or Defend.
        static void Retaliate(MatchState s, MatchUnit victim, MatchUnit attacker, Action<int, int> strike)
        {
            StartWorkerFight(s, victim, attacker); // AI-320
            if (victim.hp <= 0 || victim.order == "Stop" || victim.queued > s.tick || !(IsWorker(victim) || FirstMatchScout.IsScout(victim))) return;
            if (CellDist2(victim, attacker) > 1 || !CanSee(s, victim, attacker)) return;

            victim.queued = s.tick + FirstMatchCombat.StrikeCooldownTicks;
            victim.retaliationTarget = attacker.id;
            strike?.Invoke(victim.id, s.tick);
            int retaliationDamage = IsWorker(victim) ? 0 : 4; // AI-320: a worker hits with its own damage (FirstMatchTroops.WorkerDamage); a Scout keeps the flat 4
            Damage(s, victim.team, victim.kind, attacker, retaliationDamage, victim.id);
        }

        // AI-130 (match.ts:1950-1969): Weapons / Precision of the attacking team and Armor of the target's team, read at the hit.
        // AI-340: pulled out of Damage unchanged, so PendingDamage predicts an arrow's hit with the same terms.
        static int HitBonusSum(MatchState s, int team, string kind, MatchUnit b, int extra, int attacker) =>
            FirstMatchProgression.AttackBonus(s, team, kind) - FirstMatchProgression.ArmorBonus(s, b.team, b.kind) - FirstMatchWalls.ArmorBonus(s, b) + extra + FirstMatchHeroes.DamageBonus(s, team, kind) + FirstMatchHeroes.PassiveBonus(s, team, kind, b) + FirstMatchKits.HitBonus(s, team, kind, attacker, b) + FirstMatchAbilities.HitBonus(s, attacker, kind, b) // AI-161b: an open unit-ability window (Steady Aim); AI-123: fortification levels; AI-186: hero level damage
            + CampaignKeepsakes.Attack(s, team, kind) - CampaignKeepsakes.Armour(s, b) - FirstMatchAbilities.ArmorAura(s, b) + FirstMatchAbilities.SiegeAura(s, attacker, kind, b) + FirstMatchRaces.GhoulBonus(kind, b); // AI-161d: Stoneheart Aura, Siege Command, Ghoul vs workers

        static int HitDamage(MatchState s, int team, string kind, MatchUnit target, int extra, int attacker)
        {
            int hp = target.hp;
            return FirstMatchKits.MarkDamage(s, team, kind, target, FirstMatchCombat.ApplyHit(kind, target.kind, ref hp, HitBonusSum(s, team, kind, target, extra, attacker), FirstMatchAbilities.IncomingPercent(s, target)));
        }

        static void Damage(MatchState s, int team, string kind, MatchUnit b, int extra = 0, int attacker = 0) =>
            ApplyDamage(s, team, kind, b, CounterDamage(kind, b.kind, HitDamage(s, team, kind, b, extra, attacker)), attacker);

        public static int CounterDamage(string attacker, string target, int damage) =>
            AshAndIron.QuantumData.SoldierCounters.Adjust(FirstMatchRaces.RaceIndex(FirstMatchRaces.OwnerRace(attacker)), (int?)FirstMatchRaces.RoleOf(attacker) ?? -1, (int?)FirstMatchRaces.RoleOf(target) ?? -1, damage);

        static void ApplyDamage(MatchState s, int team, string kind, MatchUnit b, int damage, int attacker)
        {
            bool alive = b.hp > 0;
            b.hp -= damage;
            if (alive) { FirstMatchCombat.RevealAmbusher(s, b); FirstMatchHeroes.OnHit(s, team, kind, b); } // AI-186: hero XP and the combat pause
            if (alive && b.hp <= 0) { FirstMatchStats.Destroyed(s, team, b, IsHeadquarters(b) || s.buildings.Contains(b)); FirstMatchHeroes.OnKill(s, team, b); FirstMatchAbilities.OnKill(s, attacker, kind, b); FirstMatchKits.OnKill(s, team, kind); } // AI-080; AI-186; AI-161d: Grave Might
            if (b.hp <= 0 && UsesMatchPopulation(s, b)) s.used[b.team] = Math.Max(0, s.used[b.team] - FirstMatchTroops.Pop(b.kind));
        }

        // AI-186c (match.ts:1928 heroSkillHit): an ability hit ignores research and passives; power minus armor and wall level, at least 1.
        public static void SkillHit(MatchState s, int team, string kind, MatchUnit b, int power)
        {
            int damage = FirstMatchCombat.Scaled(power - FirstMatchCombat.Armor(b.kind) - FirstMatchWalls.ArmorBonus(s, b), FirstMatchAbilities.IncomingPercent(s, b)); // AI-161d: Shield Wall
            BurnHit(s, team, kind, b, FirstMatchKits.MarkDamage(s, team, kind, b, damage));
        }

        internal static void BurnHit(MatchState s, int team, string kind, MatchUnit b, int damage)
        {
            bool alive = b.hp > 0; b.hp -= damage;
            if (alive) { FirstMatchCombat.RevealAmbusher(s, b); FirstMatchHeroes.OnHit(s, team, kind, b); }
            if (alive && b.hp <= 0) { FirstMatchStats.Destroyed(s, team, b, IsHeadquarters(b) || s.buildings.Contains(b)); FirstMatchHeroes.OnKill(s, team, b); FirstMatchKits.OnKill(s, team, kind); }
            if (b.hp <= 0 && UsesMatchPopulation(s, b)) s.used[b.team] = Math.Max(0, s.used[b.team] - FirstMatchTroops.Pop(b.kind));
        }

        static int MissilePower(MatchState s, MatchMissile m) =>
            FirstMatchRaces.IsHeadquarters(m.kind) ? FirstMatchRaces.HallShotPower : FirstMatchWalls.TowerDamageBonus(s, m.attacker);

        // AI-091: an arrow lands on a live target. Damage and stats go to the launch team and kind; defenders are called only
        // while the shooter lives (Phaser callDefenders requires units.has(attacker)).
        static void Hit(MatchState s, MatchMissile m, MatchUnit b, Action<int, int> strike)
        {
            Damage(s, m.team, m.kind, b, MissilePower(s, m), m.attacker); // AI-161b: the window is read when the arrow lands (Phaser hit)
            if (m.team == b.team) return;
            var a = AttackTarget(s, m.attacker);
            if (a == null || a.hp <= 0) return;
            Retaliate(s, b, a, strike);
            if (FirstMatchRaces.Of(a.kind).IsUnit) CallDefenders(s, b, a);
        }

        // AI-076 counterattack (Phaser server/match.ts callDefenders/defendedAgainst, lines 1630-1655). When a Human unit or
        // structure is struck by an Orc the Human fog shows, every Idle Human combat unit within DefenseCells of the victim
        // (one more cell for a structure) takes the "Defend" order on the attacker. It never touches Move, Stop (Phaser
        // halt), Attack, Advance, Gather or Build. The state lives in existing MatchUnit fields so the save format is
        // unchanged: work = attacker ID, cargo = anchor cell (y * 64 + x, the victim cell at the last hit), queued = expiry
        // tick. The response ends Idle where the unit stands when the attacker dies, leaves the fog, the 80-tick timer
        // lapses (each further hit refreshes it) or either side is more than DefenseLeashCells from the anchor.
        public const int DefenseCells = 8, DefenseLeashCells = 11, DefenseTicks = 80;
        static void CallDefenders(MatchState s, MatchUnit victim, MatchUnit attacker)
        {
            // AI-090: the victim's team answers. It reacts only to an attacker its own sight shows (TeamSees), so Human fog never drives an Orc.
            if (attacker.hp <= 0 || !TeamSees(s, victim.team, attacker)) return;
            if (CellDist2(victim, attacker) > DefenseLeashCells * DefenseLeashCells) return;
            int radius = DefenseCells + (IsCombat(victim) || IsWorker(victim) ? 0 : 1), anchor = victim.y * FirstMatchTerrain.AnchorStride(s) + victim.x; // AI-117b: 64 on first-land
            foreach (var u in s.units)
            {
                // Orc responders are Idle or Defend Grunts only: Guard (D-090-01), Raid and Attack never switch.
                // AI-093: the computer seat's Blade kind (Grunt for the Orc seat), named by the seat's race.
                if (u.team != victim.team || u.hp <= 0 || !IsCombat(u) || FirstMatchKits.Disengaged(s, u) || (u.team == FirstMatchRaces.ComputerTeam && !FirstMatchTwoSeats.HumanSeat(s, u.team) && u.kind != FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, u.team), Role.Blade)) || (u.order != "Idle" && u.order != "Defend" && !(u.order == "Move" && u.fightHome != 0 && u.fightTarget == 0)) || CellDist2(u, victim) > radius * radius) continue;
                if (FirstMatchMissions.HeldEnemy(s, u)) continue;
                // AI-454: the answer starts from home (kept while idle soldiers fight), and an attacker too far from home is left alone unless already in reach.
                int home = u.fightHome != 0 && !(u.order == "Idle" && u.fightTarget == 0) ? u.fightHome : HomeOf(s, u), stride = FirstMatchTerrain.AnchorStride(s), dx = attacker.x - (home - 1) % stride, dy = attacker.y - (home - 1) / stride;
                if (dx * dx + dy * dy > DefenseLeashCells * DefenseLeashCells && !Reaches(s, u, u.x, u.y, attacker)) continue;
                if (u.order == "Defend" && u.work != attacker.id)
                {
                    var current = DefenseTarget(s, u);
                    if (current != null && !Outranks(s, u, attacker, current)) continue; // AI-340: switch only to a better-ranked attacker
                }
                u.order = "Defend"; u.work = attacker.id; u.cargo = anchor; u.queued = s.tick + DefenseTicks;
                u.fightTarget = 0; u.fightUntil = 0; u.fightHome = home;
            }
        }

        // AI-090 / AI-093 (D4): the only fog readers of the rules. They branch on the seat, never on the race. The player seat
        // reads the persisted seat-0 fog (humanVisibility); the computer seat reads live sight (a pure function of the state),
        // so the player's fog never leaks into a computer decision. `viewer` is tested first (the usual attacker); the
        // answer does not depend on it.
        public static bool Concealed(MatchState s, MatchUnit unit) => FirstMatchVisibility.Concealed(s, unit); // AI-261: presentation reads the rule through here
        public static bool TeamSees(MatchState s, int team, MatchUnit target, MatchUnit viewer = null) =>
            target != null && (FirstMatchTwoSeats.HumanSeat(s, team) ? FirstMatchTerrain.Fog(s, team, target.x, target.y) == 2 : FirstMatchKits.FlareCell(s, team, target.x, target.y) || FirstMatchVisibility.Sees(team, target, viewer, s.units, s.buildings)) &&
            FirstMatchVisibility.PassesAmbush(s, team, target, viewer);

        // Occupancy (SlotFree, Taken, HostileUnitAt, the dead-target check): the player seat knows a cell it sees now; the
        // computer seat treats every cell as known (AI-009/AI-027 pathing, unchanged).
        public static bool TeamSeesCell(MatchState s, int team, int x, int y) =>
            !FirstMatchTwoSeats.HumanSeat(s, team) || FirstMatchTerrain.Fog(s, team, x, y) == 2;

        // The attacker a Defend unit still fights, or null when the response is over.
        static MatchUnit DefenseTarget(MatchState s, MatchUnit u)
        {
            var t = Find(s, u.work);
            if (t == null || t.hp <= 0 || s.tick >= u.queued || !TeamSees(s, u.team, t)) return null;
            int stride = FirstMatchTerrain.AnchorStride(s), ax = u.cargo % stride, ay = u.cargo / stride, lim = DefenseLeashCells * DefenseLeashCells;
            if ((u.x - ax) * (u.x - ax) + (u.y - ay) * (u.y - ay) > lim || (t.x - ax) * (t.x - ax) + (t.y - ay) * (t.y - ay) > lim) return null;
            return MayChase(s, u, t, DefenseLeashCells) ? t : null; // AI-454: the home leash, which further hits do not move
        }

        static void DefendTick(MatchState s, MatchUnit u, Action<int, int> strike)
        {
            var target = DefenseTarget(s, u);
            if (target == null)
            { u.order = "Idle"; u.work = 0; u.cargo = 0; u.queued = 0; u.targetX = u.x; u.targetY = u.y; u.walking = false; StrikeInReach(s, u, strike); ReturnHome(s, u); return; }
            u.targetX = target.x; u.targetY = target.y;
            if (Reaches(s, u, u.x, u.y, target)) { if (u.cooldown == 0) Strike(s, u, target, strike); return; }
            Walk(s, u);
        }

        // AI-454: after a Defend answer the unit takes the next enemy it may chase, else walks back to where it stood.
        static void ReturnHome(MatchState s, MatchUnit u)
        {
            if (u.fightHome == 0) return;
            int stride = FirstMatchTerrain.AnchorStride(s), h = u.fightHome - 1;
            if (u.x == h % stride && u.y == h / stride) { u.fightHome = 0; return; }
            // AI-466: the fight that follows is the idle overlay, which drops its target once the soldier is more than LeashCells from home; a soldier that far off walks home.
            int dx = u.x - h % stride, dy = u.y - h / stride;
            var next = dx * dx + dy * dy > LeashCells * LeashCells ? null : PickAcquire(s, u, leashed: true); // filtered before the ranking, so an enemy too far off hides no nearer one
            if (next != null) { u.fightTarget = next.id; u.fightUntil = s.tick + EngageTicks; } // the overlay, with the same home
            else EndFight(s, u);
        }

        // AI-027: Human targets are filtered by the persisted Human fog; an Orc sees a target only while it is inside the
        // vision radius of a live Orc unit or building this step. That is a pure function of the state, so Orc fog adds
        // nothing to MatchState and the save format is unchanged.
        public static bool CanSee(MatchState s, MatchUnit attacker, MatchUnit target)
        {
            if (attacker == null || target == null || attacker.team == target.team || target.hp <= 0) return false;
            return TeamSees(s, attacker.team, target, attacker); // AI-093 (D4)
        }

        // AI-093 step 3: the forwarding alias the fixtures and older callers use.
        public static void ThinkOrcs(MatchState s) => ThinkComputer(s);

        // AI-009 computer brain (R17-A36-04: runs at state ticks 0, 20, ... before the tick advances). Roles live in the
        // persisted unit orders (Build, Gather, Guard, Raid), so no AI field is stored.
        // AI-093: race-generic. Names, costs and the headquarters come from the computer seat's race (FirstMatchRaces) and the
        // bank is bank[ComputerTeam * 3 + r]; ids 8/9/10, the site (26,9) and the route stay seat-based. Every write is to a
        // computer-seat entity (D4: the script never orders the player seat).
        public static void ThinkComputer(MatchState s)
        {
            if (FirstMatchMissions.Is(s)) { FirstMatchComputer.Think(s); return; }
            // AI-135: under the skirmish ruleset (any loaded map) the computer plays Phaser's plan (FirstMatchComputer); first-land below is unchanged.
            if (FirstMatchSettings.RulesetOf(s) == Ruleset.Skirmish && FirstMatchTerrain.Of(s) != null) { FirstMatchComputer.Think(s); return; }
            const int team = FirstMatchRaces.ComputerTeam, gold = team * 3, wood = team * 3 + 1, stone = team * 3 + 2;
            string race = FirstMatchRaces.RaceOf(s, team), barracks = FirstMatchRaces.Kind(race, Role.Barracks), blade = FirstMatchRaces.Kind(race, Role.Blade);
            int barracksWood = FirstMatchTroops.BuildWood(barracks), barracksStone = FirstMatchTroops.BuildStone(barracks), bladeGold = FirstMatchTroops.GoldCost(blade);
            foreach (var id in new[] { 8, 9, 10 }) { var u = Find(s, id); if (u == null || u.team != team || u.order != "Idle") continue; u.order = "Gather"; u.resource = id == 8 ? 0 : id == 9 ? 1 : 2; u.targetY = 1; }
            var barr = s.buildings.Find(b => b.team == team);
            // AI-027: a blocked site is retried at the next think without paying.
            if (barr == null && s.bank[wood] >= barracksWood && s.bank[stone] >= barracksStone && ComputerSite(s, team, out int siteX, out int siteY)) { s.bank[wood] -= barracksWood; s.bank[stone] -= barracksStone; barr = new MatchUnit { id = s.nextId++, team = team, kind = barracks, x = siteX, y = siteY, hp = FirstMatchTroops.FoundationHp(barracks), order = "Building" }; s.buildings.Add(barr); }
            if (barr != null && barr.order == "Building" && !s.units.Exists(u => u.team == team && u.hp > 0 && u.order == "Build" && u.work == barr.id))
            {
                // #10 builds; if it is gone, the lowest-ID surviving worker takes over (also after a builder loss).
                var builder = Find(s, 10); if (builder != null && builder.team != team) builder = null; if (builder == null) foreach (var w in s.units) if (w.team == team && w.hp > 0 && IsWorker(w) && (builder == null || w.id < builder.id)) builder = w;
                if (builder != null) { builder.order = "Build"; builder.work = barr.id; }
            }
            int bladeCount = 0; foreach (var unit in s.units) if (unit.team == team && unit.kind == blade) bladeCount++;
            if (barr != null && barr.order == "Ready" && bladeCount + s.reserved[team] < FirstMatchDifficulty.BladeTarget(s) && s.bank[gold] >= bladeGold && s.used[team] + s.reserved[team] + 1 <= PopulationLimit(s, team)) { s.bank[gold] -= bladeGold; s.reserved[team]++; barr.queued++; }
            // AI-211 (D-211-01): while a wave lives the computer Hall's `work` (unused by a first-land Hall; the skirmish D-135-02
            // checkpoint field) is pushed to one think plus WaveRestTicks ahead, so the next wave leaves at least 90 s after the last
            // raider died (Easy and Normal; Hard rests 0 and never writes it). 0 = no rest, so tick 0 and older saves read right.
            int rest = FirstMatchDifficulty.WaveRestTicks(s); var hall = s.units.Find(u => u.team == team && u.hp > 0 && IsHeadquarters(u));
            if (rest > 0 && hall != null && s.units.Exists(u => u.team == team && u.hp > 0 && u.order == "Raid")) hall.work = s.tick + FirstMatchDifficulty.ThinkTicks(s) + rest;
            if (barr == null || barr.order != "Ready") return;
            // Home guard: keep exactly one; if it dies the lowest-ID Blade outside the raid takes the post.
            if (!s.units.Exists(u => u.team == team && u.hp > 0 && u.order == "Guard"))
            { MatchUnit guard = null; foreach (var u in s.units) if (u.team == team && u.hp > 0 && u.kind == blade && u.order == "Idle" && (guard == null || u.id < guard.id)) guard = u; if (guard != null) guard.order = "Guard"; }
            HomeDefense(s);
            // Wave: at or after the difficulty's first-wave tick (Normal 3600) and the rest after the last wave, once no raider lives, send the WaveSize lowest-ID reserves together.
            if (s.tick < FirstMatchDifficulty.FirstWaveTick(s) || (hall != null && s.tick < hall.work) || s.units.Exists(u => u.team == team && u.hp > 0 && u.order == "Raid")) return;
            var reserves = s.units.FindAll(u => u.team == team && u.hp > 0 && u.kind == blade && u.order == "Idle"); reserves.Sort((a, b) => a.id.CompareTo(b.id));
            if (reserves.Count >= FirstMatchDifficulty.WaveSize(s)) for (int i = 0; i < FirstMatchDifficulty.WaveSize(s); i++) { reserves[i].order = "Raid"; reserves[i].fightHome = 0; }
        }

        // The computer's Barracks cell: first-land (26,9) when free; on a map the first free site relative to its Hall
        // (MapTerrain.BuildSites, Phaser computer.ts:21-28). False (retry at the next think, unpaid) when none is free.
        static bool ComputerSite(MatchState s, int team, out int x, out int y)
        {
            var terrain = FirstMatchTerrain.Of(s);
            x = 26; y = 9;
            if (terrain == null) return !Occupied(s, 26, 9);
            foreach (var c in terrain.BuildSites(team)) if (!Occupied(s, c.x, c.y)) { x = c.x; y = c.y; return true; }
            return false;
        }

        // AI-068 (AI-065 C1): one Idle Grunt answers the visible Human non-Peasant nearest the Great Hall within
        // 7 cells. The ordinary Attack order tracks the active response, including movement to the last seen cell.
        public const int HomeDefenseCells = 7, HomeLeashCells = 11, HomeSkipCells = 3;
        static void HomeDefense(MatchState s)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            string race = FirstMatchRaces.RaceOf(s, team), headquarters = FirstMatchRaces.Kind(race, Role.Headquarters), blade = FirstMatchRaces.Kind(race, Role.Blade);
            var hall = s.units.Find(u => u.team == team && u.hp > 0 && u.kind == headquarters);
            if (hall == null) return;
            // A response ends when a seen target is farther than the leash from the Hall. A hidden target is never read here
            // (A68-01): the ordinary hidden path walks to the last seen cell, so the leash leaks nothing about fog.
            bool hasResponder = false;
            foreach (var u in s.units)
            {
                if (u.team != team || u.hp <= 0 || u.kind != blade || u.order != "Attack") continue;
                var t = Find(s, u.work);
                if (CanSee(s, hall, t) && CellDist2(t, hall) > HomeLeashCells * HomeLeashCells)
                {
                    u.order = "Idle";
                    u.walking = false;
                    continue;
                }
                hasResponder = true;
            }
            if (hasResponder) return;
            MatchUnit intruder = null; int best = int.MaxValue;
            foreach (var e in s.units)
            {
                if (e.team != FirstMatchRaces.PlayerTeam || e.hp <= 0 || IsWorker(e) || IsHeadquarters(e) || !CanSee(s, hall, e)) continue;
                int d = CellDist2(e, hall);
                if (d > HomeDefenseCells * HomeDefenseCells) continue;
                if (d < best || (d == best && e.id < intruder.id)) { best = d; intruder = e; }
            }
            if (intruder == null) return;
            MatchUnit reserve = null;
            foreach (var u in s.units)
            {
                if (u.team != team || u.hp <= 0 || u.kind != blade || u.order != "Idle" || CellDist2(u, intruder) <= HomeSkipCells * HomeSkipCells) continue;
                if (reserve == null || u.id < reserve.id) reserve = u;
            }
            if (reserve == null) return;
            reserve.order = "Attack";
            reserve.targetX = intruder.x;
            reserve.targetY = intruder.y;
            reserve.work = intruder.id;
        }

        static int CellDist2(MatchUnit a, MatchUnit b) => (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y);

        static MatchUnit Foundation(MatchState s, MatchUnit worker, bool liveOnly)
        {
            foreach (var b in s.buildings)
                if (b.id == worker.work && b.team == worker.team && b.order == "Building" && (!liveOnly || b.hp > 0)) return b;
            return null;
        }

        public static bool WillWalk(MatchState s, MatchUnit u)
        {
            if (WorkerInside(s, u)) return true;
            if (u.fightTarget != 0 && u.order != "Attack") { var ft = FightTarget(s, u); if (ft != null) { string o = u.order; int w = u.work; u.order = "Attack"; u.work = ft.id; bool r = WillWalk(s, u); u.order = o; u.work = w; return r; } } // AI-320
            if (u.order == "Move" || u.order == FirstMatchScout.ExploreOrder) return u.x != u.targetX || u.y != u.targetY;
            if (u.order == "Advance")
            {
                var foe = AdvanceTarget(s, u);
                if (foe == null) return u.x != u.targetX || u.y != u.targetY;
                if (Reaches(s, u, u.x, u.y, foe)) return false;
                var step = PreviewStep(s, u, foe); return step.x != u.x || step.y != u.y;
            }
            if (u.order == "Defend")
            {
                var foe = DefenseTarget(s, u);
                if (foe == null || Reaches(s, u, u.x, u.y, foe)) return false;
                var step = PreviewStep(s, u, foe); return step.x != u.x || step.y != u.y;
            }
            if (u.order == "Attack")
            {
                var target = AttackTarget(s, u.work);
                if (!CanSee(s, u, target)) return u.x != u.targetX || u.y != u.targetY;
                if (Reaches(s, u, u.x, u.y, target)) return false;
                var next = PreviewStep(s, u, target); return next.x != u.x || next.y != u.y;
            }
            if (u.order == "Gather")
            {
                DepositCell(s, u, out int gx, out int gy);
                if (u.cargo == 0) return HasStand(s, u, gx, gy) ? u.x != u.targetX || u.y != u.targetY : Math.Abs(u.x - gx) > 1 || Math.Abs(u.y - gy) > 1;
                var hq = FirstHall(s, u.team);
                return hq != null && CellDistance2(u, hq) > 4;
            }
            if (u.order == "Build")
            { var building = Foundation(s, u, liveOnly: false); return building != null && CellDistance2(u, building) > 1; }
            if (u.order == RepairOrder)
            { var site = RepairSite(s, u.team, u.work); return site != null && site.hp < RepairMaxHp(s, site) && CellDistance2(u, site) > RepairReach(site) && HasRepairStock(s, u.team, site); }
            return false;
        }

        // AI-118: with finite stock or a worker limit for this resource an empty-handed worker works the deposit FirstMatchDeposits.Choose
        // picks (diverting from a full or exhausted one); otherwise, and while carrying, the seat's fixed deposit.
        static void DepositCell(MatchState s, MatchUnit u, out int gx, out int gy)
        {
            if (FirstMatchDeposits.Tapped(s, u, out gx, out gy)) return;
            if (u.cargo == 0 && FirstMatchDeposits.Limited(s, u.resource) && FirstMatchDeposits.Choose(s, u, out gx, out gy)) return;
            DepositFor(s, u.team, u.resource, out gx, out gy);
        }

        // AI-117b: on a map the seat's deposit comes from the map data (MapTerrain.Deposit); first-land keeps its fixed cells.
        public static void DepositFor(MatchState s, int team, int resource, out int gx, out int gy)
        {
            var terrain = FirstMatchTerrain.Of(s);
            if (terrain != null && terrain.Deposit(team, resource, out gx, out gy)) return;
            gx = team == FirstMatchRaces.PlayerTeam ? (resource == 2 ? 9 : 2) : (resource == 2 ? 26 : 33);
            gy = resource == 0 ? 9 : resource == 1 ? 17 : 18;
        }

        public static MatchUnit Find(MatchState s, int id) => FindById(s.units, id);

        internal static MatchUnit FindById(List<MatchUnit> actors, int id)
        {
            foreach (var actor in actors) if (actor.id == id) return actor;
            return null;
        }
        // AI-093: by role (FirstMatchRaces): Worker; Blade, Polearm or Ranged; Headquarters.
        public static bool IsWorker(MatchUnit u) => FirstMatchRaces.IsWorker(u.kind);
        public static bool IsCombat(MatchUnit u) => FirstMatchRaces.IsCombat(u.kind);
        public static bool IsHeadquarters(MatchUnit u) => FirstMatchRaces.IsHeadquarters(u.kind);
        static int CellDistance2(MatchUnit a, MatchUnit b) => (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y);
    }
}
