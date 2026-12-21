namespace Quantum
{
    using System.Collections.Generic;
    using AshAndIron.QuantumData;
    using Hall = AshAndIron.QuantumData.RulesTables.Hall;
    using Research = AshAndIron.QuantumData.RulesTables.Research;

    public static unsafe class WorldProgression
    {
        const int Weapons = 0, Armor = 1, Precision = 2, Vitality = 3, Reach = 4, Speed = 5, Fortress = 6, LineCount = 7;

        readonly struct ResearchRow
        {
            public readonly IReadOnlyList<int> Gold, Wood, Stone, Tier, FlatTicks, TierTicks;

            public ResearchRow(IReadOnlyList<int> gold, IReadOnlyList<int> wood, IReadOnlyList<int> stone, IReadOnlyList<int> tier,
                IReadOnlyList<int> flatTicks, IReadOnlyList<int> tierTicks)
            {
                Gold = gold; Wood = wood; Stone = stone; Tier = tier; FlatTicks = flatTicks; TierTicks = tierTicks;
            }
        }

        static readonly ResearchRow[] Rows =
        {
            new ResearchRow(Research.Weapons.Gold, Research.Weapons.Wood, Research.Weapons.Stone, Research.Weapons.HallLevelNeeded, Research.Weapons.TicksFlat, Research.Weapons.TicksWithTiers),
            new ResearchRow(Research.Armor.Gold, Research.Armor.Wood, Research.Armor.Stone, Research.Armor.HallLevelNeeded, Research.Armor.TicksFlat, Research.Armor.TicksWithTiers),
            new ResearchRow(Research.Precision.Gold, Research.Precision.Wood, Research.Precision.Stone, Research.Precision.HallLevelNeeded, Research.Precision.TicksFlat, Research.Precision.TicksWithTiers),
            new ResearchRow(Research.Vitality.Gold, Research.Vitality.Wood, Research.Vitality.Stone, Research.Vitality.HallLevelNeeded, Research.Vitality.TicksFlat, Research.Vitality.TicksWithTiers),
            new ResearchRow(Research.Range.Gold, Research.Range.Wood, Research.Range.Stone, Research.Range.HallLevelNeeded, Research.Range.TicksFlat, Research.Range.TicksWithTiers),
            new ResearchRow(Research.Speed.Gold, Research.Speed.Wood, Research.Speed.Stone, Research.Speed.HallLevelNeeded, Research.Speed.TicksFlat, Research.Speed.TicksWithTiers),
            new ResearchRow(Research.Fortress.Gold, Research.Fortress.Wood, Research.Fortress.Stone, Research.Fortress.HallLevelNeeded, Research.Fortress.TicksFlat, Research.Fortress.TicksWithTiers)
        };

        public static void Initialize(Frame f, RulesetRow profile)
        {
            var g = f.Global;
            g->WProgression = (profile == null ? f.RuntimeConfig.WorldProgression : profile.Progression != 0) ? 1 : 0;
            g->WMaxHallLevel = profile?.MaxHallLevel ?? Hall.MaxLevel;
            g->WHeroHallLevel = profile?.HeroHallLevel ?? (g->WProgression != 0 ? Hall.MaxLevel : 1);
            g->WHallLevel[0] = g->WHallLevel[1] = 1;
            g->WResearchJobs = f.AllocateList<WorldResearchJob>();
        }

        public static int HallLevel(Frame f, int team) => f.Global->WProgression != 0 ? f.Global->WHallLevel[team] : f.Global->WMaxHallLevel;
        public static int Level(Frame f, int team, int line) => f.Global->WResearchLevel[team * LineCount + line];
        public static bool FortressDone(Frame f, int team) => Level(f, team, Fortress) != 0;
        public static bool HeroTierReached(Frame f, int team) => HallLevel(f, team) >= f.Global->WHeroHallLevel;

        public static string UpgradeHall(Frame f, WorldSim.Actors* a, int team)
        {
            if (!WorldSim.HeadquartersAlive(a, team)) return "no_hall";
            var g = f.Global;
            if (g->WProgression == 0) return "tiers_off";
            int level = HallLevel(f, team);
            if (level >= g->WMaxHallLevel) return "max_level";
            if (g->WHallLeft[team] > 0) return "busy";

            bool second = level == 1;
            var required = second ? Hall.Level2.RequiresRoles : Hall.Level3.RequiresRoles;
            for (int i = 0; i < required.Count; i++)
                if (!HasReady(a, team, required[i])) return "missing";
            string reason = Pay(f, team, second ? Hall.Level2.Gold : Hall.Level3.Gold, second ? Hall.Level2.Wood : Hall.Level3.Wood,
                second ? Hall.Level2.Stone : Hall.Level3.Stone);
            if (reason.Length != 0) return reason;
            g->WHallLeft[team] = g->WHallTotal[team] = second ? Hall.Level2.Ticks : Hall.Level3.Ticks;
            return "";
        }

        static bool HasReady(WorldSim.Actors* a, int team, int role)
        {
            for (int i = 0; i < a->N; i++)
            {
                var b = a->A[i];
                if (b->Team == team && b->Role == role && b->Hp > 0 && b->Order == WorldSim.Ready) return true;
            }
            return false;
        }

        public static string StartResearch(Frame f, WorldSim.Actors* a, int team, int id, string kind)
        {
            int line = 0;
            while (line < LineCount && Research.Lines[line] != kind) line++;
            if (line == LineCount) return "unknown_line";
            bool fortress = line == Fortress;
            if (fortress && f.Global->WRace[team] != WorldRules.Dwarf) return "other_race";
            var b = WorldSim.Find(a, id);
            if (b == null || b->Team != team || b->Hp <= 0 || b->Role != (fortress ? WorldRules.Elite : WorldRules.Smithy)) return "no_site";
            if (b->Order != WorldSim.Ready) return "unfinished";

            var jobs = f.ResolveList(f.Global->WResearchJobs);
            for (int i = 0; i < jobs.Count; i++)
                if (jobs[i].Building == id) return "busy";
            var row = Rows[line];
            int level = Level(f, team, line); // zero-based index of the tier being researched
            if (level >= row.Gold.Count) return "fully_researched";
            for (int i = 0; i < jobs.Count; i++)
            {
                var job = jobs[i];
                if (job.Line != line) continue;
                var site = WorldSim.Find(a, job.Building);
                if (site != null && site->Hp > 0 && site->Team == team) return "same_line";
            }
            if (row.Tier[level] > HallLevel(f, team)) return "tier";
            string reason = Pay(f, team, row.Gold[level], row.Wood[level], row.Stone[level]);
            if (reason.Length != 0) return reason;

            int ticks = (f.Global->WProgression != 0 ? row.TierTicks : row.FlatTicks)[level];
            var newJob = new WorldResearchJob { Building = id, Line = line, Left = ticks, Total = ticks };
            // The oracle completes research in ascending site-id order, regardless of command order.
            int at = jobs.Count;
            jobs.Add(newJob);
            while (at > 0 && jobs[at - 1].Building > id)
            {
                jobs[at] = jobs[at - 1];
                at--;
            }
            jobs[at] = newJob;
            return "";
        }

        static string Pay(Frame f, int team, int gold, int wood, int stone)
        {
            var g = f.Global;
            int bank = team * 3;
            if (g->Bank[bank] < gold) return "need_gold";
            if (g->Bank[bank + 1] < wood) return "need_wood";
            if (g->Bank[bank + 2] < stone) return "need_stone";
            g->Bank[bank] -= gold;
            g->Bank[bank + 1] -= wood;
            g->Bank[bank + 2] -= stone;
            return "";
        }

        public static void Tick(Frame f, WorldSim.Actors* a)
        {
            var g = f.Global;
            for (int team = 0; team < 2; team++)
            {
                if (g->WHallLeft[team] <= 0 || !WorldSim.HeadquartersAlive(a, team)) continue;
                if (--g->WHallLeft[team] == 0)
                {
                    g->WHallLevel[team]++;
                    g->WHallTotal[team] = 0;
                }
            }

            var jobs = f.ResolveList(g->WResearchJobs);
            int kept = 0;
            for (int i = 0; i < jobs.Count; i++)
            {
                var job = jobs[i];
                var b = WorldSim.Find(a, job.Building);
                if (b == null || b->Hp <= 0 || b->Order != WorldSim.Ready) continue;
                if (--job.Left > 0) jobs[kept++] = job;
                else
                {
                    g->WResearchLevel[b->Team * LineCount + job.Line]++;
                    if (job.Line == Fortress) WorldSim.OnFortressResearched(f, a, b->Team);
                    if (job.Line == Vitality) GrantVitality(a, b->Team);
                }
            }
            while (jobs.Count > kept) jobs.RemoveAt(jobs.Count - 1);
        }

        static bool HasVitality(int role) => role > WorldRules.Worker && role < WorldRules.Scout;

        static void GrantVitality(WorldSim.Actors* a, int team)
        {
            for (int i = 0; i < a->N; i++)
            {
                var u = a->A[i];
                if (u->Team == team && u->Hp > 0 && HasVitality(u->Role)) u->Hp += Research.Vitality.BonusPerLevel;
            }
        }

        public static int VitalityBonus(Frame f, int team, int role) => HasVitality(role) ? Level(f, team, Vitality) * Research.Vitality.BonusPerLevel : 0;

        public static int AttackBonus(Frame f, int team, int role)
        {
            if (WorldRules.IsStructure(role)) return 0;
            int bonus = Level(f, team, Weapons) * Research.Weapons.BonusPerLevel;
            return IsPrecisionRole(role) ? bonus + Level(f, team, Precision) * Research.Precision.BonusPerLevel : bonus;
        }

        public static int ArmorBonus(Frame f, int team, int role) => !WorldRules.IsStructure(role) && role != WorldRules.Worker
            ? Level(f, team, Armor) * Research.Armor.BonusPerLevel : 0;

        static bool IsPrecisionRole(int role) => role == WorldRules.Ranged || role == WorldRules.Marksman;

        public static int RangeBonus(Frame f, int team, int role) => IsPrecisionRole(role) || role == WorldRules.Tower
            ? Level(f, team, Reach) * Research.Range.BonusPerLevel : 0;

        public static int SpeedStep(Frame f, int team)
        {
            int percent = Level(f, team, Speed) * Research.Speed.BonusPerLevel;
            if (percent == 0) return 0;
            long tick = f.Global->Tick;
            return tick * percent / 100 != (tick - 1) * percent / 100 ? 1 : 0;
        }
    }

    public static unsafe partial class WorldSim
    {
        internal static void OnFortressResearched(Frame f, Actors* a, int team) => ApplyFortressResearch(f, a, team);
        static partial void ApplyFortressResearch(Frame f, Actors* a, int team);
    }
}
