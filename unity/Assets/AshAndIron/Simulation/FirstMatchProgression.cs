using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-130b/e/f (D-130-03..05): Town Hall levels and Blacksmith research, ported from Phaser shared/economy.ts:41-49, 66-79,
    // 177-189 and server/match.ts:869-871, 1056-1067, 1091-1128. Integers only. Optional, versioned save block (the AI-080
    // pattern): a save without it loads as version 0 and Ensure makes it version 1 with halls at 1, no research and no jobs.
    // The ruleset flag is settings.progression (Enabled); the block is progress. With the flag off the hall counts as level 3,
    // the hall cannot upgrade and research takes its flat base time (Phaser progression:false); research itself works in both.
    [Serializable]
    public sealed class ResearchJob { public int building; public string kind; public int left, total; }

    [Serializable]
    public sealed class MatchProgression
    {
        public int version;                        // FirstMatchProgression.Version = 1; 0 = missing (pre-AI-130 save)
        public int[] hall = { 1, 1 };              // by team, 1..MaxHallLevel; HallLevel() answers 3 while the flag is off
        public int[] hallLeft = { 0, 0 };          // by team; 0 = no hall job
        public int[] hallTotal = { 0, 0 };         // by team; the job length ("Upgrading NN%")
        public int[] research = new int[12];       // [team * 6 + line], 0..5; line order weapons, armor, precision, vitality, range, speed
        public List<ResearchJob> jobs = new List<ResearchJob>(); // one per Blacksmith, kept in ascending building id
    }

    // Read-only views for the Runtime (AI-130j). Every query is pure: it never writes the state.
    public readonly struct Requirement { public readonly string Kind; public readonly bool Ready; public Requirement(string kind, bool ready) { Kind = kind; Ready = ready; } }

    public readonly struct HallUpgradeInfo
    {
        public readonly int Level, Next, Gold, Wood, Stone, Ticks, Left, Total;   // Next 0 = no further level (or tiers off)
        public readonly bool Enabled, Upgrading, CanStart;
        public readonly string Reason;                                          // "" when CanStart, else the rejection text UpgradeHall would give
        public readonly Requirement[] Requirements;                             // for Next; empty when Next is 0
        public readonly string[] Unlocks;                                       // what Next unlocks
        public HallUpgradeInfo(int level, int next, int gold, int wood, int stone, int ticks, int left, int total, bool enabled, bool upgrading, bool canStart, string reason, Requirement[] req, string[] unlocks)
        { Level = level; Next = next; Gold = gold; Wood = wood; Stone = stone; Ticks = ticks; Left = left; Total = total; Enabled = enabled; Upgrading = upgrading; CanStart = canStart; Reason = reason; Requirements = req; Unlocks = unlocks; }
        public int Percent => Total > 0 ? (Total - Left) * 100 / Total : 0;
    }

    public readonly struct ResearchInfo
    {
        public readonly string Line, Name;
        public readonly int Level, Next, Max, Bonus, NextBonus, Gold, Wood, Stone, Ticks, HallNeeded, Building, Left, Total; // Next 0 = fully researched; Building 0 = not running
        public readonly bool CanStart; public readonly string Reason;
        public ResearchInfo(string line, string name, int level, int next, int bonus, int nextBonus, int gold, int wood, int stone, int ticks, int hall, int building, int left, int total, bool canStart, string reason)
        { Line = line; Name = name; Level = level; Next = next; Max = FirstMatchProgression.MaxResearchLevel; Bonus = bonus; NextBonus = nextBonus; Gold = gold; Wood = wood; Stone = stone; Ticks = ticks; HallNeeded = hall; Building = building; Left = left; Total = total; CanStart = canStart; Reason = reason; }
        public bool Running => Building != 0;
    }

    public static class FirstMatchProgression
    {
        public const int Version = 1, MaxHallLevel = 3, MaxResearchLevel = 5, Lines = 6;
        public const string Weapons = "weapons", Armor = "armor", Precision = "precision", Vitality = "vitality", Reach = "range", Speed = "speed";
        // det-ok: Fixed research index order. Current callers only read the array.
        public static readonly string[] LineIds = { Weapons, Armor, Precision, Vitality, Reach, Speed };
        // economy.ts:41-47: name, base gold, wood, stone, ticks, bonus per level.
        // det-ok: Fixed display names keyed by research index.
        static readonly string[] Names = { "Weapons +2 damage", "Armor +1 defense", "Ranged precision +2 damage", "Troop vitality +12 HP", "Ranged reach +12 range", "Troop speed +5%" };
        // det-ok: Fixed research costs, timings, and bonuses.
        static readonly int[,] Base = { { 170, 45, 0, 240, 2 }, { 130, 0, 60, 220, 1 }, { 155, 75, 0, 250, 2 }, { 145, 0, 55, 250, 12 }, { 170, 90, 0, 270, 12 }, { 165, 65, 0, 250, 5 } };
        // economy.ts:177-180 hallUpgrades, by the level reached: required roles, gold, wood, stone, ticks.
        // det-ok: Fixed Hall requirements, read by tier and role order.
        static readonly Role[][] HallRequires = { null, null, new[] { Role.Barracks, Role.Smithy }, new[] { Role.Range, Role.Tower } };
        // det-ok: Fixed Hall upgrade costs and timings, read by tier.
        static readonly int[,] HallCost = { { 0, 0, 0, 0 }, { 0, 0, 0, 0 }, { 240, 150, 70, 480 }, { 480, 280, 150, 880 } };

        public const string Ended = "match_ended", Off = "tiers_off", AtMax = "max_level", Busy = "busy", Missing = "missing", NoHall = "no_hall",
            NeedGold = "need_gold", NeedWood = "need_wood", NeedStone = "need_stone", Tier = "tier", NoSite = "no_site", Unfinished = "unfinished",
            Unknown = "unknown_line", SameLine = "same_line", Full = "fully_researched", NotRace = "other_race";

        // AI-161d (economy.ts:48, :67, :70, :79; match.ts:1105-1106, :1130-1137): Fortress Engineering, the Dwarf-only seventh line. Researched at the
        // Elite building (the Foundry), one level, 150 gold 115 stone, 280 ticks either way (researchTicks of level 1 is the base). Its job is an
        // ordinary research job (kind "fortress"); completion is a bit per team in the abilities block (MatchAbilities.fortress), so the research
        // array and every pinned Human / Orc save keep their shape. Effect: FirstMatchWalls.Fortified (wall / tower HP x1.12, repair pulse 22).
        public const string Fortress = "fortress";
        public const int FortressGold = 150, FortressStone = 115, FortressTicks = 280, FortressBonus = 12;
        public static bool FortressDone(MatchState s, int team) => s?.abilities != null && team >= 0 && team < 2 && (s.abilities.fortress & (1 << team)) != 0;
        static bool IsLine(string line) => line == Fortress || Array.IndexOf(LineIds, line) >= 0;
        static int MaxOf(string line) => line == Fortress ? 1 : MaxResearchLevel;
        static Role SiteRole(string line) => line == Fortress ? Role.Elite : Role.Smithy;

        // ---- the save block ----

        // Normalises s.progression (D-130-04). Pure, never throws; touches s.progression, and settings.progression only to turn a
        // flag off that has no well-formed block (a missing or newer-version block always reads as "off").
        public static MatchProgression Ensure(MatchState s)
        {
            var p = s.progression;
            if (p == null || p.version != Version)
            {
                if (s.settings != null && s.settings.progression) s.settings.progression = false; // a flag-on save is always written with the block
                return s.progression = new MatchProgression { version = Version };
            }
            if (p.hall == null || p.hall.Length != 2) p.hall = new[] { 1, 1 };
            if (p.hallLeft == null || p.hallLeft.Length != 2) p.hallLeft = new[] { 0, 0 };
            if (p.hallTotal == null || p.hallTotal.Length != 2) p.hallTotal = new[] { 0, 0 };
            if (p.research == null || p.research.Length != 12) p.research = new int[12];
            for (int t = 0; t < 2; t++)
            {
                p.hall[t] = Math.Clamp(p.hall[t], 1, MaxHallLevel);
                if (p.hallLeft[t] < 0 || p.hallLeft[t] > p.hallTotal[t] || (p.hallLeft[t] > 0 && p.hall[t] >= MaxHallLevel)) { p.hallLeft[t] = 0; }
                if (p.hallLeft[t] == 0) p.hallTotal[t] = 0;
            }
            for (int i = 0; i < 12; i++) p.research[i] = Math.Clamp(p.research[i], 0, MaxResearchLevel);
            if (p.jobs == null) p.jobs = new List<ResearchJob>();
            int kept = 0;
            bool sorted = true;
            for (int i = 0; i < p.jobs.Count; i++)
            {
                var j = p.jobs[i];
                var b = j == null ? null : FirstMatchSimulation.FindById(s.buildings, j.building);
                if (b == null || b.hp <= 0 || b.order != "Ready" || !IsLine(j.kind) ||
                    FirstMatchRaces.RoleOf(b.kind) != SiteRole(j.kind) || j.left < 1 || j.left > j.total) continue;
                if (HasDuplicateJob(s, p.jobs, kept, j, b.team)) continue;
                if (j.kind == Fortress ? FirstMatchRaces.RaceOf(s, b.team) != FirstMatchRaces.Dwarf || FortressDone(s, b.team) : p.research[b.team * Lines + Array.IndexOf(LineIds, j.kind)] >= MaxResearchLevel) continue; // AI-161d
                if (kept > 0 && p.jobs[kept - 1].building > j.building) sorted = false;
                p.jobs[kept++] = j;
            }
            if (kept < p.jobs.Count) p.jobs.RemoveRange(kept, p.jobs.Count - kept);
            if (!sorted) p.jobs.Sort((a, c) => a.building.CompareTo(c.building));
            return p;
        }

        // NewMatch: a fresh version-1 block (halls 1, no research, no jobs), written before Ensure so a flag-on start keeps its flag.
        public static MatchProgression Start(MatchState s) => s.progression = new MatchProgression { version = Version };

        static int TeamOf(MatchState s, int building) => FirstMatchSimulation.FindById(s.buildings, building)?.team ?? -1;

        static bool HasDuplicateJob(MatchState s, List<ResearchJob> jobs, int count, ResearchJob job, int team)
        {
            for (int i = 0; i < count; i++)
            {
                var prior = jobs[i];
                if (prior.building == job.building ||
                    (prior.kind == job.kind && FirstMatchSimulation.FindById(s.buildings, prior.building)?.team == team))
                    return true;
            }
            return false;
        }

        // The block as Ensure would make it, without storing it (read rule: a query never writes).
        static MatchProgression Read(MatchState s)
        {
            var p = s?.progression;
            if (p != null && p.version == Version && p.hall != null && p.hall.Length == 2 && p.hallLeft != null && p.hallLeft.Length == 2 &&
                p.hallTotal != null && p.hallTotal.Length == 2 && p.research != null && p.research.Length == 12 && p.jobs != null) return p;
            return new MatchProgression { version = Version };
        }

        // ---- rule readers ----

        // D-130-03: the ruleset flag (settings.progression); a missing settings block is off.
        public static bool Enabled(MatchState s) => s != null && s.settings != null && s.settings.version >= FirstMatchSettings.Version && s.settings.progression;

        // match.ts:869-871: 3 while the flag is off; else the stored level (1..3).
        public static int HallLevel(MatchState s, int team) => !Enabled(s) ? MaxHallLevel : team < 0 || team > 1 ? 1 : Math.Clamp(Read(s).hall[team], 1, MaxHallLevel);

        // Completed research levels of a line (0..5) for a team; 0 for an unknown line.
        public static int Level(MatchState s, int team, string line)
        {
            if (line == Fortress) return FortressDone(s, team) ? 1 : 0; // AI-161d
            int i = Array.IndexOf(LineIds, line);
            return i < 0 || team < 0 || team > 1 ? 0 : Math.Clamp(Read(s).research[team * Lines + i], 0, MaxResearchLevel);
        }

        // economy.ts:182-184 buildingTier by role: Range and Tower need hall 2, the rest 1.
        public static int BuildingTier(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r == Role.Elite || r == Role.Port ? 3 : r == Role.Range || r == Role.Tower ? 2 : 1; } // AI-141: economy.ts:183
        // economy.ts:187 researchTier: L1 hall 1, L2-3 hall 2, L4-5 hall 3.
        public static int ResearchTier(int level) => level >= 4 ? 3 : level >= 2 ? 2 : 1;

        // Cost of level L: ceil(base/2) * 3^(L-1) per resource (economy.ts:68-77).
        public static int ResearchCost(string line, int level, int resource)
        {
            if (line == Fortress) return level != 1 ? 0 : resource == 0 ? FortressGold : resource == 2 ? FortressStone : 0; // AI-161d: economy.ts:70 one flat level
            int i = Array.IndexOf(LineIds, line); if (i < 0 || level < 1 || resource < 0 || resource > 2) return 0;
            int c = (Base[i, resource] + 1) / 2; for (int l = 1; l < level; l++) c *= 3; return c;
        }

        // Time of level L: flag on ceil(base * (100 + 35 (L-1)) / 100) (economy.ts:188-189 in integers); flag off the flat base (match.ts:1115).
        public static int ResearchTicks(string line, int level, bool progression)
        {
            if (line == Fortress) return FortressTicks;
            int i = Array.IndexOf(LineIds, line); if (i < 0) return 0;
            int b = Base[i, 3]; return progression ? (b * (100 + 35 * (Math.Max(1, level) - 1)) + 99) / 100 : b;
        }

        public static int BonusPerLevel(string line) { if (line == Fortress) return FortressBonus; int i = Array.IndexOf(LineIds, line); return i < 0 ? 0 : Base[i, 4]; }
        public static string ResearchName(string line) { if (line == Fortress) return "Fortress Engineering +12% defensive HP"; int i = Array.IndexOf(LineIds, line); return i < 0 ? "" : Names[i]; }

        // ---- research effects (match.ts:1123-1128, 1895, 1951-1953, 284, economy.ts:52-58) ----

        // Attack bonus of a hit: +2 per Weapons level for a unit attacker, +2 per Precision level for a Ranged one (not towers).
        public static int AttackBonus(MatchState s, int team, string attackerKind)
        {
            var row = FirstMatchRaces.Of(attackerKind); if (!row.IsUnit) return 0;
            int bonus = Level(s, team, Weapons) * 2;
            if (row.Role == Role.Ranged || row.Role == Role.Marksman) bonus += Level(s, team, Precision) * 2;
            return bonus;
        }

        // Armor bonus of a target: +1 per Armor level for a unit that is not a worker.
        public static int ArmorBonus(MatchState s, int team, string targetKind)
        { var row = FirstMatchRaces.Of(targetKind); return row.IsUnit && row.Role != Role.Worker ? Level(s, team, Armor) : 0; }

        // Reach bonus in simulation units (32 per cell): +12 per Range level for Ranged units and towers.
        public static int RangeBonus(MatchState s, int team, string kind)
        { var r = FirstMatchRaces.RoleOf(kind); return r == Role.Ranged || r == Role.Marksman || r == Role.Tower ? Level(s, team, Reach) * 12 : 0; }

        // +12 HP per Vitality level for units that are not workers or Scouts.
        public static int VitalityBonus(MatchState s, int team, string kind)
        { var r = FirstMatchRaces.RoleOf(kind); return r != null && r <= Role.Scout && r != Role.Worker && r != Role.Scout ? Level(s, team, Vitality) * 12 : 0; }

        // The current maximum HP of an entity (Runtime HP bars): the table value plus Vitality for eligible units.
        public static int MaxHp(MatchState s, MatchUnit u)
        {
            if (u == null) return 0;
            var row = FirstMatchRaces.Of(u.kind);
            return row.IsUnit ? row.Hp + VitalityBonus(s, u.team, u.kind) + FirstMatchHeroes.HpBonus(s, u.team, u.kind) + FirstMatchMissions.ExtraHp(s, u) : FirstMatchWalls.MaxHp(s, u); // AI-123: wall and tower levels
        }

        // D-130-05b superseded: Troop Speed +5% per level as an integer movement accrual. A walker earns one extra movement tick on
        // every state tick where floor(tick * 5 L / 100) advances, so its pace averages (1 + 0.05 L) of the base. 0 with no Speed.
        public static int SpeedStep(MatchState s, int team)
        {
            int l = Level(s, team, Speed); if (l == 0) return 0;
            long t = s.tick; return (t * 5 * l) / 100 != ((t - 1) * 5 * l) / 100 ? 1 : 0;
        }

        // ---- orders ----

        // The hall's next level for `team`, or 0 when there is none (tiers off, at the maximum).
        public static int NextHallLevel(MatchState s, int team) { int l = HallLevel(s, team); return !Enabled(s) || l >= MaxHallLevel ? 0 : l + 1; }

        // match.ts:1056-1067: starts the hall upgrade. Pays the full cost only when accepted; one job per hall; no cancel.
        // Returns "" or the notice text; `reason` is a stable code. A rejection leaves the state unchanged.
        public static string UpgradeHall(MatchState s, int team, out string reason)
        {
            reason = HallError(s, team);
            if (reason != "") return Notice(reason, s, team, null);
            Ensure(s);
            int next = HallLevel(s, team) + 1;
            for (int r = 0; r < 3; r++) s.bank[team * 3 + r] -= HallCost[next, r];
            s.progression.hallLeft[team] = s.progression.hallTotal[team] = HallCost[next, 3];
            return "";
        }

        static string HallError(MatchState s, int team)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return Ended;
            if (team < 0 || team > 1 || FirstMatchScout.Hall(s, team) == null) return NoHall;
            if (!Enabled(s)) return Off;
            int level = HallLevel(s, team); if (level >= MaxHallLevel) return AtMax;
            if (Read(s).hallLeft[team] > 0) return Busy;
            if (!FirstMatchMissions.HallOpen(s, team, level + 1)) return FirstMatchMissions.Locked; // AI-527
            foreach (var role in HallRequires[level + 1]) if (!HasReady(s, team, role)) return Missing;
            for (int r = 0; r < 3; r++) if (s.bank[team * 3 + r] < HallCost[level + 1, r]) return r == 0 ? NeedGold : r == 1 ? NeedWood : NeedStone;
            return "";
        }

        static bool HasReady(MatchState s, int team, Role role) => s.buildings.Exists(b => b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == role);

        // match.ts:1101-1118: starts the next level of `line` at the team's completed Blacksmith `buildingId`. One job per
        // Blacksmith, one running job per line and team, the next level is completed + 1, the hall gate is ResearchTier, the full
        // cost is paid at the start and only when accepted. Returns "" or the notice; a rejection leaves the state unchanged.
        public static string StartResearch(MatchState s, int team, int buildingId, string line, out string reason)
        {
            reason = ResearchError(s, team, buildingId, line);
            if (reason != "") return Notice(reason, s, team, line);
            Ensure(s);
            int level = Level(s, team, line) + 1;
            for (int r = 0; r < 3; r++) s.bank[team * 3 + r] -= ResearchCost(line, level, r);
            int ticks = ResearchTicks(line, level, Enabled(s));
            var jobs = s.progression.jobs; int at = 0; while (at < jobs.Count && jobs[at].building < buildingId) at++;
            jobs.Insert(at, new ResearchJob { building = buildingId, kind = line, left = ticks, total = ticks });
            return "";
        }

        static string ResearchError(MatchState s, int team, int buildingId, string line)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return Ended;
            if (!IsLine(line)) return Unknown;
            if (line == Fortress && FirstMatchRaces.RaceOf(s, team) != FirstMatchRaces.Dwarf) return NotRace; // AI-161d: match.ts:1106
            if (!FirstMatchMissions.ResearchOpen(s, team, line)) return FirstMatchMissions.Locked; // AI-527
            var b = s.buildings.Find(v => v.id == buildingId && v.team == team && v.hp > 0);
            if (b == null || FirstMatchRaces.RoleOf(b.kind) != SiteRole(line)) return NoSite;
            if (b.order != "Ready") return Unfinished;
            var p = Read(s);
            if (p.jobs.Exists(j => j.building == buildingId)) return Busy;
            int level = Level(s, team, line) + 1;
            if (level > MaxOf(line)) return Full;
            if (p.jobs.Exists(j => j.kind == line && TeamOf(s, j.building) == team)) return SameLine;
            if (ResearchTier(level) > HallLevel(s, team)) return Tier;
            for (int r = 0; r < 3; r++) if (s.bank[team * 3 + r] < ResearchCost(line, level, r)) return r == 0 ? NeedGold : r == 1 ? NeedWood : NeedStone;
            return "";
        }

        // TryBuild's tier gate: "" or Tier (match.ts:758-759).
        public static string BuildError(MatchState s, int team, string kind) => BuildingTier(kind) > HallLevel(s, team) ? Tier : "";

        public static string Notice(string reason, MatchState s, int team, string line)
        {
            string race = FirstMatchRaces.RaceOf(s, team), hall = FirstMatchRaces.Kind(race, Role.Headquarters), smithy = FirstMatchRaces.Kind(race, line == Fortress ? Role.Elite : Role.Smithy);
            int level = HallLevel(s, team);
            switch (reason)
            {
                case FirstMatchMissions.Locked: return FirstMatchMissions.LockedNotice;
                case Ended: return "Match ended. Tap NEW to start another match.";
                case NoHall: return "There is no " + hall + ".";
                case Off: return hall + " tiers are off in this match.";
                case AtMax: return hall + " is at the maximum level.";
                case Busy: return line == null ? "The " + hall + " is already upgrading." : "The " + smithy + " is already researching.";
                case Missing: return "Requires " + MissingText(s, team, level + 1) + ".";
                case NeedGold: return "Not enough gold.";
                case NeedWood: return "Not enough wood.";
                case NeedStone: return "Not enough stone.";
                case Tier: return "Requires Town Hall Level " + (line == null ? 2 : ResearchTier(Level(s, team, line) + 1)) + ".";
                case NoSite: return "Select one of your " + smithy + "s.";
                case Unfinished: return "Finish building it first.";
                case Unknown: return "Unknown research.";
                case SameLine: return ResearchName(line) + " is already being researched.";
                case Full: return ResearchName(line) + " is fully researched.";
                case NotRace: return "Only the Ironbound Clans can research Fortress Engineering.";
                default: return "";
            }
        }

        // The tier-gate text for a building kind: "Requires Town Hall Level N." (Phaser match.ts:759; the wording is Phaser's for every race).
        public static string TierNotice(string kind) => "Requires Town Hall Level " + BuildingTier(kind) + ".";

        static string MissingText(MatchState s, int team, int next)
        {
            if (next < 2 || next > MaxHallLevel) return "";
            var names = new List<string>(); string race = FirstMatchRaces.RaceOf(s, team);
            foreach (var role in HallRequires[next]) if (!HasReady(s, team, role)) names.Add(FirstMatchRaces.Kind(race, role));
            return string.Join(" and ", names);
        }

        // ---- the progression phase (D-130-05): after tick++, before arrows land and units act ----

        public static void Tick(MatchState s, Action<string> notice)
        {
            var p = s.progression;
            for (int t = 0; t < 2; t++)
            {
                if (p.hallLeft[t] <= 0 || FirstMatchScout.Hall(s, t) == null) continue;
                if (--p.hallLeft[t] > 0) continue;
                p.hall[t] = Math.Min(MaxHallLevel, p.hall[t] + 1); p.hallTotal[t] = 0;
                if (t == FirstMatchRaces.PlayerTeam) notice?.Invoke(FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, t), Role.Headquarters) + " reached level " + p.hall[t] + ".");
            }
            if (p.jobs.Count > 0) TickResearch(s, notice);
        }

        static void TickResearch(MatchState s, Action<string> notice)
        {
            var p = s.progression;
            for (int i = 0; i < p.jobs.Count; i++)
            {
                var j = p.jobs[i];
                var b = FirstMatchSimulation.FindById(s.buildings, j.building);
                if (b == null || b.hp <= 0 || b.order != "Ready") { p.jobs.RemoveAt(i--); continue; } // lost with its building, no refund (Phaser)
                if (--j.left > 0) continue;
                p.jobs.RemoveAt(i--);
                if (j.kind == Fortress) { CompleteFortress(s, b.team); if (b.team == FirstMatchRaces.PlayerTeam) notice?.Invoke("Fortress Engineering complete."); continue; } // AI-161d
                int line = Array.IndexOf(LineIds, j.kind), slot = b.team * Lines + line;
                p.research[slot] = Math.Min(MaxResearchLevel, p.research[slot] + 1);
                if (j.kind == Vitality)
                {
                    var living = s.units.FindAll(u => u.team == b.team && u.hp > 0 && VitalityBonus(s, b.team, u.kind) > 0); living.Sort((a, c) => a.id.CompareTo(c.id));
                    foreach (var u in living) u.hp += BonusPerLevel(Vitality);
                }
                if (b.team == FirstMatchRaces.PlayerTeam) notice?.Invoke(ResearchName(j.kind) + " level " + p.research[slot] + " complete.");
            }
        }

        // match.ts:1130-1137: the team's standing walls and towers keep their HP fraction at the new maximum, round(hp / old x new).
        static void CompleteFortress(MatchState s, int team)
        {
            var forts = s.buildings.FindAll(v => v.team == team && v.hp > 0 && FirstMatchWalls.IsFortification(v.kind)); var old = forts.ConvertAll(v => FirstMatchWalls.MaxHp(s, v));
            var a = s.abilities ?? (s.abilities = new MatchAbilities()); if (a.timers == null) a.timers = new List<MatchAbilityTimer>();
            a.version = FirstMatchAbilities.Version; a.fortress |= 1 << team;
            for (int i = 0; i < forts.Count; i++)
            {
                var fort = forts[i];
                int max = FirstMatchWalls.MaxHp(s, fort);
                if (fort.order == "Building")
                {
                    // Credit only the change in HP earned at the current build progress.
                    int start = FirstMatchTroops.FoundationHp(fort.kind), duration = FirstMatchTroops.BuildTicks(fort.kind);
                    int previous = (old[i] - start) * fort.work / duration;
                    int next = (max - start) * fort.work / duration;
                    fort.hp = Math.Min(max, fort.hp + next - previous);
                }
                else fort.hp = Math.Min(max, (int)((2L * fort.hp * max + old[i]) / (2L * old[i])));
            }
        }

        // ---- queries for the Runtime (AI-130j) ----

        public static HallUpgradeInfo HallUpgrade(MatchState s, int team)
        {
            var p = Read(s); bool on = Enabled(s); int level = HallLevel(s, team), next = NextHallLevel(s, team);
            int left = team >= 0 && team <= 1 ? p.hallLeft[team] : 0, total = team >= 0 && team <= 1 ? p.hallTotal[team] : 0;
            var req = new List<Requirement>(); string race = FirstMatchRaces.RaceOf(s, team);
            if (next > 0) foreach (var role in HallRequires[next]) req.Add(new Requirement(FirstMatchRaces.Kind(race, role), HasReady(s, team, role)));
            string why = HallError(s, team);
            return new HallUpgradeInfo(level, next, next > 0 ? HallCost[next, 0] : 0, next > 0 ? HallCost[next, 1] : 0, next > 0 ? HallCost[next, 2] : 0, next > 0 ? HallCost[next, 3] : 0,
                left, total, on, left > 0, why == "", why == "" ? "" : Notice(why, s, team, null), req.ToArray(), next > 0 ? Unlocks(s, team, next) : new string[0]);
        }

        // What reaching hall `level` unlocks for the team's race (Phaser main.ts:1776-1812 "Unlocks ..."): buildings of that
        // tier, the units they train, and the research levels that tier opens, e.g. "Weapons 2/3".
        public static string[] Unlocks(MatchState s, int team, int level)
        {
            var list = new List<string>(); string race = FirstMatchRaces.RaceOf(s, team);
            foreach (Role role in new[] { Role.Barracks, Role.Farm, Role.Smithy, Role.Range, Role.Tower })
            {
                string kind = FirstMatchRaces.Kind(race, role); if (BuildingTier(kind) != level || !FirstMatchMissions.BuildOpen(s, team, kind)) continue; // AI-527
                list.Add(kind);
            }
            foreach (Role role in new[] { Role.Worker, Role.Scout, Role.Blade, Role.Polearm, Role.Ranged, Role.Marksman })
            {
                string kind = FirstMatchRaces.Kind(race, role), producer = FirstMatchRaces.Kind(race, FirstMatchRaces.Of(kind).Producer ?? Role.Headquarters);
                if (!FirstMatchMissions.TrainOpen(s, team, kind)) continue; // AI-527
                if (FirstMatchRaces.IsHeadquarters(producer) ? level == 1 : BuildingTier(producer) == level) list.Add(kind);
            }
            int lo = level == 1 ? 1 : level == 2 ? 2 : 4, hi = level == 1 ? 1 : level == 2 ? 3 : 5;
            foreach (var line in LineIds) if (FirstMatchMissions.ResearchOpen(s, team, line)) list.Add(Short(line) + " " + (lo == hi ? lo.ToString() : lo + "/" + hi));
            return list.ToArray();
        }

        public static string Short(string line) => line == Reach ? "Ranged Reach" : line == Speed ? "Troop Speed" : line.Length == 0 ? "" : char.ToUpperInvariant(line[0]) + line.Substring(1);

        // One research line for the team: current and next level and bonus, the next level's cost, time and hall gate, the
        // running job (any Blacksmith of the team) and whether `buildingId` (0 = any completed Blacksmith) can start it now.
        public static ResearchInfo Research(MatchState s, int team, string line, int buildingId = 0)
        {
            int level = Level(s, team, line), next = level >= MaxOf(line) ? 0 : level + 1, per = BonusPerLevel(line);
            var job = Read(s).jobs.Find(j => j.kind == line && TeamOf(s, j.building) == team);
            if (buildingId == 0) { var b = s.buildings.Find(v => v.team == team && v.hp > 0 && v.order == "Ready" && FirstMatchRaces.RoleOf(v.kind) == SiteRole(line) && !Read(s).jobs.Exists(j => j.building == v.id)); buildingId = b?.id ?? -1; }
            string why = ResearchError(s, team, buildingId, line);
            return new ResearchInfo(line, ResearchName(line), level, next, level * per, next * per, next > 0 ? ResearchCost(line, next, 0) : 0, next > 0 ? ResearchCost(line, next, 1) : 0,
                next > 0 ? ResearchCost(line, next, 2) : 0, next > 0 ? ResearchTicks(line, next, Enabled(s)) : 0, next > 0 ? ResearchTier(next) : 0,
                job?.building ?? 0, job?.left ?? 0, job?.total ?? 0, why == "", why == "" ? "" : Notice(why, s, team, line));
        }

        // The team's running research jobs, in building id order (copies).
        public static ResearchJob[] ResearchQueue(MatchState s, int team)
        {
            var list = new List<ResearchJob>();
            foreach (var j in Read(s).jobs) if (TeamOf(s, j.building) == team) list.Add(new ResearchJob { building = j.building, kind = j.kind, left = j.left, total = j.total });
            return list.ToArray();
        }

        // The selection line: "Level N/3" while tiers are on, "" while off (D-130-01).
        public static string HallLabel(MatchState s, int team) => Enabled(s) ? "Level " + HallLevel(s, team) + "/" + MaxHallLevel : "";
    }
}
