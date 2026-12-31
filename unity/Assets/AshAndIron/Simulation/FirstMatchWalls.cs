using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-123: walls and wall / tower upgrades, ported from Phaser shared/economy.ts:26,34-37,80-83,130-148, shared/map.ts wallLine and
    // server/match.ts:853-866, 1037-1075, 1086-1099, 1747-1778, 1931, 1969. Integers only; cells, not pixels.
    //  * A Wall is a one-cell building (kind "Wall", one id for both races, Role.Wall): 360 HP, armor 4, 28 stone, 55 build ticks,
    //    foundation 72 HP. A wall line is the Phaser wallLine cell chain; one worker builds the segments in line order.
    //  * AI-435: land routing uses a shared view that closes structures, keeping own buildings open for workers and walls closed.
    //  * Tower and Wall levels 1..5: the level lives in the optional versioned block MatchState.fort (levels above 1 only, and the
    //    running upgrade jobs); a save without it loads as version 0 and Ensure makes it version 1 with every level 1 and no job.
    //    Max HP +100 per wall level and +85 per tower level, armor +2 per level, tower damage +5 per level (match.ts:1087, 1931, 1951, 1969).
    // Coast protection (map.ts naval shore rules) belongs to AI-163; the shoreline clearance below is the plain placementError rule.
    [Serializable] public sealed class StructureLevel { public int building, level; }
    [Serializable] public sealed class StructureJob { public int building, left, total; }

    [Serializable]
    public sealed class MatchFortify
    {
        public int version;                                              // FirstMatchWalls.Version = 1; 0 = missing (pre-AI-123 save)
        public List<StructureLevel> levels = new List<StructureLevel>(); // only buildings above level 1, ascending building id
        public List<StructureJob> jobs = new List<StructureJob>();       // running upgrades, ascending building id; one per building
    }

    // Read-only views for the Runtime (the UI card). Every query is pure: it never writes the state.
    public readonly struct StructureUpgradeInfo
    {
        public readonly int Building, Level, Next, Max, Gold, Wood, Stone, Ticks, MaxHp, NextMaxHp, Left, Total; // Next 0 = at the cap; Total 0 = no job
        public readonly bool CanStart; public readonly string Reason;
        public StructureUpgradeInfo(int building, int level, int next, int gold, int wood, int stone, int ticks, int maxHp, int nextMaxHp, int left, int total, bool canStart, string reason)
        { Building = building; Level = level; Next = next; Max = FirstMatchWalls.MaxLevel; Gold = gold; Wood = wood; Stone = stone; Ticks = ticks; MaxHp = maxHp; NextMaxHp = nextMaxHp; Left = left; Total = total; CanStart = canStart; Reason = reason; }
        public bool Running => Total > 0;
    }

    public readonly struct BulkUpgradeInfo
    {
        public readonly int Count, Gold, Wood, Stone; public readonly bool CanStart; public readonly string Reason; // the sum of the 20%-dearer prices of every eligible building
        public BulkUpgradeInfo(int count, int gold, int wood, int stone, bool canStart, string reason) { Count = count; Gold = gold; Wood = wood; Stone = stone; CanStart = canStart; Reason = reason; }
    }

    public readonly struct WallCell
    {
        public readonly int X, Y; public readonly string Reason; // "" = a segment can be placed; else the FirstMatchSimulation reason code
        public WallCell(int x, int y, string reason) { X = x; Y = y; Reason = reason; }
        public bool Valid => Reason == "";
    }

    public sealed class WallPreview
    {
        public readonly WallCell[] Cells; public readonly int Valid, Stone; public readonly string Notice; // Stone = the price of the valid segments; Notice = the last invalid cell's text
        public WallPreview(WallCell[] cells, int valid, int stone, string notice) { Cells = cells; Valid = valid; Stone = stone; Notice = notice; }
    }

    public static class FirstMatchWalls
    {
        public const int Version = 1, MaxLevel = 5, WallHpPerLevel = 100, TowerHpPerLevel = 85, ArmorPerLevel = 2, TowerDamagePerLevel = 5;
        public const string BuildShore = FirstMatchSimulation.BuildShore, NotFortification = "not_fortification";

        public static bool IsFortification(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r == Role.Wall || r == Role.Tower; }
        public static bool IsWall(string kind) => FirstMatchRaces.RoleOf(kind) == Role.Wall; // AI-161p: by role (each race may field its own wall kind)
        static string WallKind(MatchState s, int team) => FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), Role.Wall);

        // ---- the save block ----

        // Normalises s.fort. Pure, never throws; touches only s.fort. A missing (version 0) or newer block becomes an empty version-1 block.
        public static MatchFortify Ensure(MatchState s)
        {
            var f = s.fort;
            if (f == null || f.version != Version) return s.fort = new MatchFortify { version = Version };
            if (f.levels == null) f.levels = new List<StructureLevel>();
            if (f.jobs == null) f.jobs = new List<StructureJob>();
            if (f.levels.Count == 0 && f.jobs.Count == 0) return f;
            var levels = new List<StructureLevel>();
            foreach (var l in f.levels)
            {
                var b = l == null ? null : s.buildings.Find(v => v.id == l.building && v.hp > 0);
                if (b == null || !IsFortification(b.kind) || l.level < 2 || levels.Exists(k => k.building == l.building)) continue;
                levels.Add(new StructureLevel { building = l.building, level = Math.Min(MaxLevel, l.level) });
            }
            levels.Sort((a, c) => a.building.CompareTo(c.building));
            var jobs = new List<StructureJob>();
            foreach (var j in f.jobs)
            {
                var b = j == null ? null : s.buildings.Find(v => v.id == j.building && v.hp > 0);
                if (b == null || !IsFortification(b.kind) || b.order != "Ready" || j.total < 1 || j.left < 1 || j.left > j.total || jobs.Exists(k => k.building == j.building)) continue;
                if (LevelOf(levels, b.id) >= MaxLevel) continue;
                jobs.Add(new StructureJob { building = j.building, left = j.left, total = j.total });
            }
            jobs.Sort((a, c) => a.building.CompareTo(c.building));
            if (!SameLevels(levels, f.levels)) f.levels = levels;
            if (!SameJobs(jobs, f.jobs)) f.jobs = jobs;
            return f;
        }

        public static MatchFortify Start(MatchState s) => s.fort = new MatchFortify { version = Version };

        static bool SameLevels(List<StructureLevel> a, List<StructureLevel> b)
        { if (a.Count != b.Count) return false; for (int i = 0; i < a.Count; i++) if (b[i] == null || a[i].building != b[i].building || a[i].level != b[i].level) return false; return true; }
        static bool SameJobs(List<StructureJob> a, List<StructureJob> b)
        { if (a.Count != b.Count) return false; for (int i = 0; i < a.Count; i++) if (b[i] == null || a[i].building != b[i].building || a[i].left != b[i].left || a[i].total != b[i].total) return false; return true; }

        // det-ok: Read returns this sentinel for queries. Writes initialize or use the match fortification state.
        static readonly MatchFortify Empty = new MatchFortify { version = Version };
        // The block as Ensure would make it, without storing it (read rule: a query never writes).
        static MatchFortify Read(MatchState s) { var f = s?.fort; return f != null && f.version == Version && f.levels != null && f.jobs != null ? f : Empty; }

        static int LevelOf(List<StructureLevel> levels, int id) { foreach (var l in levels) if (l != null && l.building == id) return Math.Clamp(l.level, 1, MaxLevel); return 1; }

        // ---- levels, HP and combat values ----

        // 1..5 for a Wall or Tower; 1 for every other building.
        public static int Level(MatchState s, MatchUnit b) => b == null || !IsFortification(b.kind) ? 1 : LevelOf(Read(s).levels, b.id);

        // The full HP of a building now: the table value, plus 100 per wall level or 85 per tower level above 1 (match.ts:1086-1088).
        public static int MaxHp(MatchState s, MatchUnit b)
        {
            int baseHp = FirstMatchRaces.RepairMaxHp(b.kind), level = Level(s, b);
            return Fortified(s, b, level <= 1 ? baseHp : baseHp + (level - 1) * (IsWall(b.kind) ? WallHpPerLevel : TowerHpPerLevel));
        }

        // AI-161d (match.ts:1078-1089, economy.ts:167-170): after Fortress Engineering a wall or tower holds round(HP x 1.12), its level tiers included,
        // and a repair pulse restores round(20 x 1.12) = 22. Every other building, and every team without the research, is unchanged.
        public const int FortressPercent = 112;
        public static int Fortified(MatchState s, MatchUnit b, int hp) => b != null && IsFortification(b.kind) && FirstMatchProgression.FortressDone(s, b.team) ? (hp * FortressPercent + 50) / 100 : hp;
        public static int RepairPulse(MatchState s, MatchUnit site) => Fortified(s, site, FirstMatchSimulation.RepairHealth);

        // Extra armor of a Wall or Tower target: +2 per level above 1 (match.ts:1969).
        public static int ArmorBonus(MatchState s, MatchUnit target) => target == null || !IsFortification(target.kind) ? 0 : (Level(s, target) - 1) * ArmorPerLevel;

        // Extra damage of an arrow from tower building `id`: +5 per level above 1 (match.ts:1951); 0 when it is gone or no tower.
        public static int TowerDamageBonus(MatchState s, int id)
        {
            var f = s.fort; if (f == null || f.levels == null || f.levels.Count == 0) return 0;
            var b = s.buildings.Find(v => v.id == id);
            return b == null || FirstMatchRaces.RoleOf(b.kind) != Role.Tower ? 0 : (Level(s, b) - 1) * TowerDamagePerLevel;
        }

        // ---- upgrade prices (economy.ts:80-83, 34-37) ----

        public static int UpgradeCost(string kind, int level, int resource)
        {
            if (level < 2 || level > MaxLevel || !IsFortification(kind)) return 0;
            bool wall = IsWall(kind);
            switch (resource) { case 0: return wall ? 0 : 45 * level; case 1: return wall ? 15 * level : 30 * level; case 2: return wall ? 65 * level : 50 * level; default: return 0; }
        }
        public static int UpgradeTicks(int level) => 75 + level * 35;
        // ceil(1.2 * price), exact in integers: the bulk surcharge is 20% per eligible building.
        public static int BulkCost(string kind, int level, int resource) => (UpgradeCost(kind, level, resource) * 12 + 9) / 10;

        // ---- upgrade orders (match.ts:1037-1075) ----

        public const string Ended = FirstMatchProgression.Ended, NoSite = FirstMatchProgression.NoSite, Unfinished = FirstMatchProgression.Unfinished, Busy = FirstMatchProgression.Busy,
            AtMax = FirstMatchProgression.AtMax, NeedGold = FirstMatchProgression.NeedGold, NeedWood = FirstMatchProgression.NeedWood, NeedStone = FirstMatchProgression.NeedStone, NoneEligible = "none_eligible";

        static MatchUnit Site(MatchState s, int team, int id) => s.buildings.Find(v => v.id == id && v.team == team && v.hp > 0 && IsFortification(v.kind));

        static string UpgradeError(MatchState s, int team, int id)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return Ended;
            var b = Site(s, team, id);
            if (b == null) return NoSite;
            if (!FirstMatchMissions.ResearchOpen(s, team, FirstMatchMissions.WallUpgrades)) return FirstMatchMissions.Locked;
            if (b.order != "Ready") return Unfinished;
            if (Read(s).jobs.Exists(j => j.building == id)) return Busy;
            int next = Level(s, b) + 1; if (next > MaxLevel) return AtMax;
            for (int r = 0; r < 3; r++) if (s.bank[team * 3 + r] < UpgradeCost(b.kind, next, r)) return r == 0 ? NeedGold : r == 1 ? NeedWood : NeedStone;
            return "";
        }

        // Starts the next level of the team's completed Wall or Tower `id`: pays the full price once, only when accepted; the job runs
        // UpgradeTicks(next) steps; no cancel. Returns "" or the notice; `reason` is a stable code. A rejection leaves the state unchanged.
        public static string StartUpgrade(MatchState s, int team, int id, out string reason)
        {
            reason = UpgradeError(s, team, id);
            if (reason != "") return Notice(reason, s, team, id);
            var f = Ensure(s); var b = Site(s, team, id); int next = Level(s, b) + 1;
            for (int r = 0; r < 3; r++) s.bank[team * 3 + r] -= UpgradeCost(b.kind, next, r);
            AddJob(f, id, UpgradeTicks(next));
            return "";
        }

        static void AddJob(MatchFortify f, int id, int ticks)
        { int at = 0; while (at < f.jobs.Count && f.jobs[at].building < id) at++; f.jobs.Insert(at, new StructureJob { building = id, left = ticks, total = ticks }); }

        static bool Eligible(MatchState s, MatchUnit b, int team, Role role) =>
            b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == role && Level(s, b) < MaxLevel && !Read(s).jobs.Exists(j => j.building == b.id);

        static void BulkSum(MatchState s, int team, Role role, out int count, int[] total)
        {
            count = 0; total[0] = total[1] = total[2] = 0;
            foreach (var b in s.buildings)
            {
                if (!Eligible(s, b, team, role)) continue;
                count++; int next = Level(s, b) + 1;
                for (int r = 0; r < 3; r++) total[r] += BulkCost(b.kind, next, r);
            }
        }

        // match.ts:1037-1054: upgrades every eligible Wall (or Tower) of the team at once for 20% more; all or nothing. `role` is Role.Wall or Role.Tower.
        public static string StartBulkUpgrade(MatchState s, int team, Role role, out string reason)
        {
            reason = BulkError(s, team, role, out var total);
            if (reason != "") return Notice(reason, s, team, 0);
            var f = Ensure(s);
            for (int r = 0; r < 3; r++) s.bank[team * 3 + r] -= total[r];
            foreach (var b in s.buildings) if (Eligible(s, b, team, role)) AddJob(f, b.id, UpgradeTicks(Level(s, b) + 1));
            return "";
        }

        static string BulkError(MatchState s, int team, Role role, out int[] total)
        {
            total = new int[3];
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return Ended;
            if (role != Role.Wall && role != Role.Tower) return NotFortification;
            if (!FirstMatchMissions.ResearchOpen(s, team, FirstMatchMissions.WallUpgrades)) return FirstMatchMissions.Locked;
            BulkSum(s, team, role, out int count, total);
            if (count == 0) return NoneEligible;
            for (int r = 0; r < 3; r++) if (s.bank[team * 3 + r] < total[r]) return r == 0 ? NeedGold : r == 1 ? NeedWood : NeedStone;
            return "";
        }

        public static string Notice(string reason, MatchState s, int team, int id)
        {
            switch (reason)
            {
                case FirstMatchMissions.Locked: return FirstMatchMissions.LockedNotice;
                case Ended: return "Match ended. Tap NEW to start another match.";
                case NoSite: return "Select one of your Walls or Towers.";
                case Unfinished: return "Finish building it first.";
                case Busy: return "Already upgrading.";
                case AtMax: return "Already at the maximum level.";
                case NeedGold: return "Not enough gold.";
                case NeedWood: return "Not enough wood.";
                case NeedStone: return "Not enough stone.";
                case NoneEligible: return "Nothing to upgrade.";
                case NotFortification: return "Only Walls and Towers upgrade in bulk.";
                default: return "";
            }
        }

        // ---- the upgrade phase: after the progression phase (FirstMatchSimulation.Step) ----

        public static void Tick(MatchState s, Action<string> notice)
        {
            var f = s.fort; if (f == null || f.jobs == null || f.jobs.Count == 0) return;
            for (int i = 0; i < f.jobs.Count; i++)
            {
                var j = f.jobs[i];
                var b = s.buildings.Find(v => v.id == j.building && v.hp > 0 && v.order == "Ready");
                if (b == null) { f.jobs.RemoveAt(i--); continue; } // lost with its building, no refund (Phaser)
                if (--j.left > 0) continue;
                f.jobs.RemoveAt(i--);
                int old = MaxHp(s, b), level = Math.Min(MaxLevel, Level(s, b) + 1);
                var row = f.levels.Find(l => l.building == b.id);
                if (row != null) row.level = level;
                else { int at = 0; while (at < f.levels.Count && f.levels[at].building < b.id) at++; f.levels.Insert(at, new StructureLevel { building = b.id, level = level }); }
                b.hp += MaxHp(s, b) - old; // match.ts:1097-1098: the added health arrives with the level
                if (b.team == FirstMatchRaces.PlayerTeam) notice?.Invoke(b.kind + " upgraded to level " + level + ".");
            }
        }

        // ---- queries for the Runtime ----

        // One building's upgrade state: level, next level, price, time, HP now and after, the running job and whether it can start now.
        public static StructureUpgradeInfo Upgrade(MatchState s, MatchUnit b)
        {
            if (b == null || !IsFortification(b.kind)) return new StructureUpgradeInfo(b == null ? 0 : b.id, 1, 0, 0, 0, 0, 0, b == null ? 0 : FirstMatchRaces.RepairMaxHp(b.kind), 0, 0, 0, false, Notice(NoSite, s, 0, 0));
            int level = Level(s, b), next = level >= MaxLevel ? 0 : level + 1; var job = Read(s).jobs.Find(j => j.building == b.id);
            string why = UpgradeError(s, b.team, b.id);
            int cur = MaxHp(s, b), after = next == 0 ? cur : cur + (IsWall(b.kind) ? WallHpPerLevel : TowerHpPerLevel);
            return new StructureUpgradeInfo(b.id, level, next, UpgradeCost(b.kind, next, 0), UpgradeCost(b.kind, next, 1), UpgradeCost(b.kind, next, 2), next == 0 ? 0 : UpgradeTicks(next),
                cur, after, job?.left ?? 0, job?.total ?? 0, why == "", why == "" ? "" : Notice(why, s, b.team, b.id));
        }

        // The bulk button: how many Walls (or Towers) would upgrade, the summed 20%-dearer price, and whether it can start now.
        public static BulkUpgradeInfo BulkUpgrade(MatchState s, int team, Role role)
        {
            string why = BulkError(s, team, role, out var total); BulkSum(s, team, role, out int count, total);
            return new BulkUpgradeInfo(count, total[0], total[1], total[2], why == "", why == "" ? "" : Notice(why, s, team, 0));
        }

        // ---- wall lines (map.ts:321-346, match.ts:853-866) ----

        // The Phaser wallLine chain between two cells, one axis step at a time so a diagonal still makes a continuous wall. Empty when
        // an endpoint is off the map.
        public static List<Cell> Line(MatchState s, int x0, int y0, int x1, int y1)
        {
            var cells = new List<Cell>(); int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
            if (x0 < 0 || y0 < 0 || x1 < 0 || y1 < 0 || x0 >= w || x1 >= w || y0 >= h || y1 >= h) return cells;
            int x = x0, y = y0, dx = Math.Abs(x1 - x0), dy = Math.Abs(y1 - y0), sx = Math.Sign(x1 - x0), sy = Math.Sign(y1 - y0), ix = 0, iy = 0;
            cells.Add(new Cell(x, y));
            while (ix < dx || iy < dy)
            {
                if (ix < dx && (iy >= dy || (2 * ix + 1) * dy <= (2 * iy + 1) * dx)) { x += sx; ix++; } else { y += sy; iy++; }
                cells.Add(new Cell(x, y));
            }
            return cells;
        }

        // Pure preview of a line for the player's seat: each cell's placement reason (a segment may touch the next), the funds in line
        // order (cells beyond the stone left read need_stone), and the total stone of the valid segments. `workerId` 0 skips reachability.
        public static WallPreview Preview(MatchState s, int team, int workerId, int x0, int y0, int x1, int y1)
        {
            var line = Line(s, x0, y0, x1, y1); var cells = new WallCell[line.Count];
            string wall = WallKind(s, team); int cost = FirstMatchRaces.BuildStone(wall), left = team >= 0 && team <= 1 ? s.bank[team * 3 + 2] : 0, valid = 0; string last = "";
            var w = workerId == 0 ? null : FirstMatchSimulation.Find(s, workerId);
            for (int i = 0; i < cells.Length; i++)
            {
                string e = FirstMatchSimulation.PlacementError(s, team, wall, line[i].x, line[i].y);
                if (e == "" && left < cost) e = FirstMatchSimulation.BuildStone;
                if (e == "" && w != null && FirstMatchTerrain.WorkerDistance(s, w, line[i].x, line[i].y) < 0) e = FirstMatchSimulation.BuildUnreachable;
                if (e == "") { left -= cost; valid++; } else last = e;
                cells[i] = new WallCell(line[i].x, line[i].y, e);
            }
            if (cells.Length == 0) last = FirstMatchSimulation.BuildOutside;
            return new WallPreview(cells, valid, valid * cost, last == "" ? "" : FirstMatchSimulation.PlacementNotice(last, FirstMatchRaces.RaceOf(s, FirstMatchTwoSeats.HumanSeat(s, team) ? team : FirstMatchRaces.PlayerTeam)));
        }

        // One segment: a line of one cell.
        public static string TryBuildWall(MatchState s, int team, int workerId, int x, int y, out string reason) => TryBuildWallLine(s, team, workerId, x, y, x, y, out reason, out _);

        // Phaser `wall-line`: every legal segment is paid (28 stone) and founded in line order; a bad cell (terrain, shore, a unit, too
        // close, no stone, no route) is skipped with its notice; the worker builds the first and then each next unclaimed foundation by
        // id (BuildTick). Accepted when at least one segment is placed; otherwise the state is unchanged and `reason` is the last code.
        public static string TryBuildWallLine(MatchState s, int team, int workerId, int x0, int y0, int x1, int y1, out string reason, out int placed)
        {
            reason = ""; placed = 0;
            string race = FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam);
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = FirstMatchSimulation.BuildEnded; return FirstMatchSimulation.PlacementNotice(reason); }
            if (!FirstMatchTwoSeats.HumanSeat(s, team)) { reason = FirstMatchSimulation.BuildTeam; return FirstMatchSimulation.PlacementNotice(reason, race); } // AI-222
            if (!FirstMatchMissions.BuildOpen(s, team, WallKind(s, team))) { reason = FirstMatchMissions.Locked; return FirstMatchMissions.LockedNotice; } // AI-527
            race = FirstMatchRaces.RaceOf(s, team);
            var w = FirstMatchSimulation.Find(s, workerId);
            if (w == null || w.team != team || w.hp <= 0 || !FirstMatchSimulation.IsWorker(w)) { reason = FirstMatchSimulation.BuildWorker; return FirstMatchSimulation.PlacementNotice(reason, race); }
            var line = Line(s, x0, y0, x1, y1);
            if (line.Count == 0) { reason = FirstMatchSimulation.BuildOutside; return FirstMatchSimulation.PlacementNotice(reason, race); }
            string wall = WallKind(s, team); int stone = FirstMatchRaces.BuildStone(wall); string last = ""; MatchUnit first = null;
            foreach (var c in line)
            {
                string e = FirstMatchSimulation.PlacementError(s, team, wall, c.x, c.y);
                if (e == "" && s.bank[team * 3 + 2] < stone) e = FirstMatchSimulation.BuildStone;
                if (e == "" && FirstMatchTerrain.WorkerDistance(s, w, c.x, c.y) < 0) e = FirstMatchSimulation.BuildUnreachable;
                if (e != "") { last = e; continue; }
                s.bank[team * 3 + 2] -= stone;
                var b = new MatchUnit { id = s.nextId++, team = team, kind = wall, x = c.x, y = c.y, hp = FirstMatchRaces.FoundationHp(wall), order = "Building" };
                s.buildings.Add(b); placed++; if (first == null) first = b;
            }
            if (first == null) { reason = last; return FirstMatchSimulation.PlacementNotice(last, race); }
            w.order = "Build"; w.work = first.id;
            return "";
        }

        // The wall foundation a worker takes after finishing a segment: the team's unclaimed one with the lowest id (line order), else null.
        public static MatchUnit NextSite(MatchState s, MatchUnit worker)
        {
            MatchUnit best = null;
            foreach (var b in s.buildings)
                if (b.team == worker.team && b.hp > 0 && b.order == "Building" && IsWall(b.kind) && (best == null || b.id < best.id) && !FirstMatchSimulation.HasBuilder(s, b)) best = b;
            return best;
        }

        // The plain placementError rule for walls only (economy.ts:136-148): the cell must be grass or road (not a bridge) and no water
        // may touch it, including diagonally. "" for first-land (no water, no bridge).
        public static string SiteError(MatchState s, int x, int y)
        {
            var t = FirstMatchTerrain.Of(s); if (t == null) return "";
            var tile = t.Map.TileAt(x, y);
            if (tile != MapTile.Grass && tile != MapTile.Road) return FirstMatchSimulation.BuildTerrain;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                if (t.Map.InBounds(x + dx, y + dy) && t.Map.TileAt(x + dx, y + dy) == MapTile.Water) return BuildShore;
            return "";
        }

        // ---- routing around structures ----

        // Slots: 0 and 1 the workers of each team, 2 every structure, 3 and 4 the other walkers of a fogged team that has not seen all of them.
        const int Slots = 5, AllSlot = 2;
        sealed class WallView { public readonly MapTerrain[] Terrain = new MapTerrain[Slots]; public readonly int[][] Cells = new int[Slots][]; }
        // det-ok: Weakly keyed cache keeps derived wall terrain separate per match and team.
        static readonly ConditionalWeakTable<MatchState, WallView> Views = new ConditionalWeakTable<MatchState, WallView>();
        // det-ok: The single simulation thread clears this buffer before use and copies its cells into the match view.
        [ThreadStatic] static List<int> scratch;
        // det-ok: The simulation thread builds this base grid from fixed First Land geometry and wall views copy it.
        static NavGrid firstLandGrid;

        sealed class RoutingStep
        {
            public MatchState State;
            public int Checked;
            public readonly MapTerrain[] Terrain = new MapTerrain[Slots];
            public readonly Dictionary<Cell, int> Footprints = new Dictionary<Cell, int>();

            public void Add(MatchUnit structure)
            {
                if (structure.hp <= 0) return;
                var cell = new Cell(structure.x, structure.y);
                Footprints.TryGetValue(cell, out int seats);
                Footprints[cell] = seats | (1 << structure.team);
            }
        }

        // det-ok: Derived from live structures at each actor phase, never read by saves or hashes.
        [ThreadStatic] static RoutingStep routingStep;

        internal static void BeginRouting(MatchState s)
        {
            var step = routingStep ??= new RoutingStep();
            step.State = s;
            step.Checked = 0;
            step.Footprints.Clear();
            foreach (var b in s.buildings) step.Add(b);
            foreach (var u in s.units)
                if (FirstMatchSimulation.IsHeadquarters(u)) step.Add(u);
        }

        internal static void EndRouting() => routingStep.State = null;

        internal static bool TryStructureAt(MatchState s, int x, int y, int team, out bool covered)
        {
            covered = false;
            var step = routingStep;
            if (step == null || step.State != s) return false;
            if (step.Footprints.TryGetValue(new Cell(x, y), out int seats))
                covered = team < 0 || (seats & (1 << team)) != 0;
            return true;
        }

        // AI-517: a seat's routes close its own structures and the enemy structures it has seen; an unseen one still blocks the step into it
        // (NextToward). The computer seat is not fogged and knows them all, as before.
        public static bool Known(MatchState s, int team, MatchUnit b) =>
            b.team == team || !FirstMatchTwoSeats.HumanSeat(s, team) || (b.seen & (1 << team)) != 0 || FirstMatchTerrain.Fog(s, team, b.x, b.y) == 2;

        // Refresh each visible remembered cell from live enemy wall occupancy. Hidden cells retain their last observation.
        internal static void RememberSeen(MatchState s)
        {
            int width = FirstMatchTerrain.Width(s), height = FirstMatchTerrain.Height(s);
            var observed = occupiedRouteCells ??= new HashSet<int>();
            observed.Clear();
            foreach (var b in s.buildings)
            {
                Remember(s, b);
                int team = 1 - b.team;
                if (b.hp > 0 && IsWall(b.kind) && FirstMatchTwoSeats.HumanSeat(s, team) && FirstMatchTerrain.Fog(s, team, b.x, b.y) == 2)
                    observed.Add(RememberWall(s, team, b.y * width + b.x));
            }
            if (s.rememberedWalls?.Count > 0)
                s.rememberedWalls.RemoveAll(key => !observed.Contains(key) &&
                    FirstMatchVisibility.At(FirstMatchTwoSeats.FogOf(s, key % 2), width, height,
                        (key / 2) % width, (key / 2) / width) == 2);
            foreach (var u in s.units) if (FirstMatchSimulation.IsHeadquarters(u)) Remember(s, u);
        }

        // Saves from AI-517 only carry knowledge on surviving structures.
        public static void RestoreLegacyWallMemory(MatchState s)
        {
            if (s.rememberedWalls?.Count > 0 || s.buildings == null) return;
            int width = FirstMatchTerrain.Width(s), height = FirstMatchTerrain.Height(s);
            foreach (var b in s.buildings)
            {
                int team = 1 - b.team;
                if (b.hp > 0 && FirstMatchTwoSeats.HumanSeat(s, team) && (b.seen & (1 << team)) != 0 && IsWall(b.kind) &&
                    b.x >= 0 && b.x < width && b.y >= 0 && b.y < height)
                    RememberWall(s, team, b.y * width + b.x);
            }
        }

        static int RememberWall(MatchState s, int team, int cell)
        {
            var walls = s.rememberedWalls ??= new List<int>();
            int key = cell * 2 + team;
            int index = walls.BinarySearch(key);
            if (index < 0) walls.Insert(~index, key);
            return key;
        }

        static void Remember(MatchState s, MatchUnit b)
        {
            int team = 1 - b.team;
            if (b.hp > 0 && (team == 0 || team == 1) && (b.seen & (1 << team)) == 0 && FirstMatchTwoSeats.HumanSeat(s, team) && FirstMatchTerrain.Fog(s, team, b.x, b.y) == 2) b.seen |= 1 << team;
        }

        // Worker views are seat-specific. The other walkers of a team share the all-structure view unless a structure is unknown to the team.
        public static MapTerrain View(MatchState s, int team, bool worker) =>
            View(s, team, worker ? team : FirstMatchTwoSeats.HumanSeat(s, team) ? 3 + team : AllSlot, worker);

        static MapTerrain View(MatchState s, int team, int slot, bool worker)
        {
            var step = routingStep;
            if (step == null || step.State != s) return BuildView(s, team, worker, slot);
            int bit = 1 << slot;
            if ((step.Checked & bit) == 0)
            {
                step.Terrain[slot] = BuildView(s, team, worker, slot);
                step.Checked |= bit;
            }
            return step.Terrain[slot];
        }

        static MapTerrain BuildView(MatchState s, int team, bool worker, int slot)
        {
            var baseTerrain = FirstMatchTerrain.Of(s);
            int w = baseTerrain?.Width ?? FirstMatchPath.Width, h = baseTerrain?.Height ?? FirstMatchPath.Height;
            var cells = scratch ??= new List<int>();
            cells.Clear();
            bool unknown = false, known = slot != AllSlot; // the all view asks nothing about sight
            foreach (var b in s.buildings) AddBlocker(s, b, w, h, team, worker, known, cells, ref unknown);
            foreach (var u in s.units)
                if (FirstMatchSimulation.IsHeadquarters(u)) AddBlocker(s, u, w, h, team, worker, known, cells, ref unknown);
            bool addedMemory = known && FirstMatchTwoSeats.HumanSeat(s, team) && AddRememberedWalls(s, team, w * h, cells);
            if (!worker && known && !unknown && !addedMemory) return View(s, team, AllSlot, false);
            if (cells.Count == 0) return null;
            var view = Views.GetOrCreateValue(s); var last = view.Cells[slot];
            if (last != null && view.Terrain[slot] != null && last.Length == cells.Count)
            {
                bool same = true; for (int i = 0; i < last.Length && same; i++) same = last[i] == cells[i];
                if (same) return view.Terrain[slot];
            }
            NavGrid source;
            if (baseTerrain != null) source = baseTerrain.Grid;
            else
            {
                if (firstLandGrid == null)
                {
                    firstLandGrid = new NavGrid(FirstMatchPath.Width, FirstMatchPath.Height);
                    for (int y = 0; y < FirstMatchPath.Height; y++) for (int x = 0; x < FirstMatchPath.Width; x++) firstLandGrid.SetOpen(x, y, FirstMatchPath.IsPassable(x, y));
                }
                source = firstLandGrid;
            }
            var terrain = view.Terrain[slot] ?? (view.Terrain[slot] = new MapTerrain(baseTerrain?.Map, new NavGrid(w, h)));
            terrain.CloseCells(source, cells);
            view.Cells[slot] = cells.ToArray();
            return terrain;
        }

        // det-ok: Membership only, reused by observation refresh and route view building.
        [ThreadStatic] static HashSet<int> occupiedRouteCells;

        static bool AddRememberedWalls(MatchState s, int team, int cellCount, List<int> cells)
        {
            if (!(s.rememberedWalls?.Count > 0)) return false;
            var occupied = occupiedRouteCells ??= new HashSet<int>();
            occupied.Clear();
            foreach (int cell in cells) occupied.Add(cell);
            int before = cells.Count;
            foreach (int key in s.rememberedWalls)
            {
                int cell = key / 2;
                if (key >= 0 && key % 2 == team && cell < cellCount && occupied.Add(cell)) cells.Add(cell);
            }
            return cells.Count != before;
        }

        static void AddBlocker(MatchState s, MatchUnit b, int width, int height, int team, bool worker, bool known, List<int> cells, ref bool unknown)
        {
            if (b.hp <= 0 || (worker && b.team == team && !IsWall(b.kind)) || b.x < 0 || b.y < 0 || b.x >= width || b.y >= height) return;
            if (known && !Known(s, team, b)) unknown = true;
            else cells.Add(b.y * width + b.x);
        }

    }
}
