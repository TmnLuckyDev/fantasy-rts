namespace AshAndIron.Game.Rules
{
    // AI-535: rank 2 of the twelve Standard kit skills (approved 2026-12-29). A hero of level 3 spends a point on a learned one: the order is
    // LearnSkill with target = skill id + Rank2Order, and the seat's learned bit `slot + Slots` holds it, so an older state reads as rank 1.
    // One number gets better per skill; reach, cooldown and the rest stay. The Quantum twin is WorldKits.Rank2.cs.
    public static partial class FirstMatchKits
    {
        public const int Rank2Order = 100, Rank2Level = 3;
        public const string CastNoRank2 = "no_rank2", CastLevelLow = "level_low";

        public static bool HasRank2(int skillId) => Rank2Value(skillId) != 0;

        // The better number: the power (percent, HP or damage), or for the four timed skills the duration in ticks. 0 = the skill has no rank 2.
        // Banner Plant 5.25 s = 105 ticks, Quickdraw 5.5 s = 110, Spotter's Flare and Caltrop Line 7 s = 140.
        static int Rank2Value(int id)
        {
            switch (id)
            {
                case RallyingHorn: return 20;
                case Brace: return 35;
                case BannerPlant: return 105;
                case Quickdraw: return 110;
                case SpottersFlare: return 140;
                case CaltropLine: return 140;
                case BloodRush: return 6;
                case ThickHide: return 3;
                case HurledAxe: return 25;
                case FirePot: return 15;
                case Scavenger: return 8;
                case PaceBreaker: return 35;
                default: return 0;
            }
        }

        public static bool IsTimedRank(int id) => id == BannerPlant || id == Quickdraw || id == SpottersFlare || id == CaltropLine;

        // The number rank 2 changes, at `rank`. Blood Rush: the extra damage. Thick Hide: the percent it slows the hero.
        public static int ValueAt(int id, int rank)
        {
            if (rank > 1 && HasRank2(id)) return Rank2Value(id);
            if (id == BloodRush) return BloodRushDamage;
            if (id == ThickHide) return ThickHideSlowPercent;
            var d = Table.Skill(id); return d == null ? 0 : IsTimedRank(id) ? d.Duration : d.Power;
        }

        // 0 = not learned.
        public static int Rank(MatchState s, int team, int skillId)
        {
            int i = SlotOf(s, team, skillId);
            return i < 0 || (s.kits.learned[team] & (1 << i)) == 0 ? 0 : (s.kits.learned[team] & (1 << (i + Slots))) != 0 ? 2 : 1;
        }

        static int Value(MatchState s, int team, int id) => ValueAt(id, Rank(s, team, id));
        static int DurationOf(MatchState s, int team, SkillDef d) => IsTimedRank(d.Id) ? Value(s, team, d.Id) : d.Duration;

        public static bool CanRank2(MatchState s, int team, int skillId) =>
            HasRank2(skillId) && Rank(s, team, skillId) == 1 && Points(s, team) > 0 && FirstMatchHeroes.LevelOf(s, team, HeroOfSeat(s, team).Kind) >= Rank2Level;

        static string TryRank2(MatchState s, int team, int skillId, out string reason)
        {
            int i = SlotOf(s, team, skillId);
            if (i < 0) { reason = CastNoSkill; return "That skill is not in your loadout."; }
            if (!HasRank2(skillId)) { reason = CastNoRank2; return "That skill has no rank 2."; }
            int rank = Rank(s, team, skillId);
            if (rank == 0) { reason = CastNotLearned; return "Learn the skill first."; }
            if (rank == 2) { reason = CastLearned; return "Already at rank 2."; }
            if (FirstMatchHeroes.LevelOf(s, team, HeroOfSeat(s, team).Kind) < Rank2Level) { reason = CastLevelLow; return "Rank 2 needs hero level " + Rank2Level + "."; }
            if (Points(s, team) <= 0) { reason = CastNoPoints; return "No skill point to spend."; }
            s.kits.learned[team] |= 1 << (i + Slots); reason = CastOk; return "";
        }

        // A loaded block: a rank bit stands only on a learned skill that has a rank 2.
        static int CleanLearned(MatchKits k, int team)
        {
            int learned = k.learned[team] & ((1 << Slots) - 1), ranks = 0;
            for (int i = 0; i < Slots; i++)
                if ((learned & (1 << i)) != 0 && HasRank2(k.skill[team * Slots + i])) ranks |= k.learned[team] & (1 << (i + Slots));
            return learned | ranks;
        }
    }
}
