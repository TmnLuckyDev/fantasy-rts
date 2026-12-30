// AI-535: the Quantum twin of FirstMatchKits.Rank2.cs (rules described there). The rank is bit slot + KitSlots of the header row's learned bits, so
// no .qtn field changes and a frame without a rank 2 is byte for byte as before.
namespace Quantum
{
    public static unsafe partial class WorldSim
    {
        const int Rank2Order = 100, Rank2Level = 3;

        // The better number: power (percent, HP or damage), or for the four timed skills the duration in ticks. 0 = no rank 2.
        static int Rank2Value(int id)
        {
            switch (id)
            {
                case 20: return 20;   // Rallying Horn, percent faster
                case 21: return 35;   // Brace, percent less
                case 23: return 105;  // Banner Plant, ticks
                case 26: return 110;  // Quickdraw, ticks
                case 27: return 140;  // Spotter's Flare, ticks
                case 28: return 140;  // Caltrop Line, ticks
                case 30: return 6;    // Blood Rush, extra damage
                case 32: return 3;    // Thick Hide, percent slower
                case 34: return 25;   // Hurled Axe, damage
                case 35: return 15;   // Fire Pot, first damage
                case 36: return 8;    // Scavenger, HP
                case 37: return 35;   // Pace Breaker, percent faster
                default: return 0;
            }
        }

        static bool IsTimedRank(int id) => id == 23 || id == 26 || id == 27 || id == 28;

        // The number rank 2 changes, at the seat's rank of the skill.
        static int KitValue(Frame f, int team, int id)
        {
            int slot = KitSlot(f, team, id);
            if (slot >= 0 && (KitLearnedBits(f, team) & (1 << (slot + KitSlots))) != 0) return Rank2Value(id);
            var row = KitSkill(id);
            if (row.Effect == "blood-rush") return BloodRushDamage;
            if (row.Effect == "thick-hide") return ThickHideSlowPercent;
            return IsTimedRank(id) ? row.Duration : row.Power;
        }

        static int KitPoints(Frame f, int team, AshAndIron.QuantumData.RulesTables.KitHeroRow hero)
        {
            int learned = KitLearnedBits(f, team), points = HeroLevel(f.Global->WHeroXp[HeroSlot(team, hero.Role)]) - 1;
            for (int i = 0; i < 2 * KitSlots; i++) if ((learned & (1 << i)) != 0) points--;
            return points;
        }

        static string LearnRank2(Frame f, int team, int skill)
        {
            var hero = KitHero(f, team);
            int slot = KitSlot(f, team, skill);
            if (hero == null || slot < 0) return "no_skill";
            if (Rank2Value(skill) == 0) return "no_rank2";
            int learned = KitLearnedBits(f, team);
            if ((learned & (1 << slot)) == 0) return "not_learned";
            if ((learned & (1 << (slot + KitSlots))) != 0) return "already_learned";
            if (HeroLevel(f.Global->WHeroXp[HeroSlot(team, hero.Role)]) < Rank2Level) return "level_low";
            if (KitPoints(f, team, hero) <= 0) return "no_points";
            int at = KitRow(f, HeaderKey(team), out var header);
            header.ActiveUntil = learned | 1 << (slot + KitSlots);
            SetKitRow(f, at, header);
            return "";
        }
    }
}
