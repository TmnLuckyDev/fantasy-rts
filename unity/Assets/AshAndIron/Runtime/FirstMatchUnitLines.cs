using AshAndIron.Game.Rules;
using AshAndIron.QuantumData;

namespace AshAndIron.Game
{
    // AI-483: one short line per soldier. Counter claims come from the combat table.
    // Words by hand, compared within the race's own soldiers; the reach in cells is read from the table (with Ranged Reach research).
    // The unit_lines fixture checks every phrase against the rule tables, so a changed number that breaks a claim fails there.
    public static class FirstMatchUnitLines
    {
        public const int MaxLength = 24;
        const string CheapClose = "Cheap close fighter", ToughArmor = "Tough, good armor", FastArmor = "Fast, heavy armor", Wrecks = "Wrecks far-off buildings";

        // Cells a shot reaches in a straight line, against a soldier of the Footman's size.
        public static int Cells(string kind, int rangeBonus) =>
            (FirstMatchCombat.BaseRange(kind) + rangeBonus + FirstMatchCombat.Radius(FirstMatchRaces.Footman)) / FirstMatchCombat.UnitsPerCell;

        static string Range(string kind, int bonus) => "Range " + Cells(kind, bonus) + " cells";

        public static string Of(MatchState s, int team, string kind) => Of(kind, FirstMatchProgression.RangeBonus(s, team, kind));

        static string CounterLine(string kind)
        {
            int role = (int?)FirstMatchRaces.RoleOf(kind) ?? -1;
            int againstShooters = SoldierCounters.Bonus(role, (int)Role.Ranged);
            int againstRear = SoldierCounters.Bonus(role, (int)Role.Siege);
            if (againstShooters > 0 && againstShooters == againstRear) return "Close + vs backline";
            if (SoldierCounters.Bonus(role, (int)Role.Blade) > 0) return "Guard + vs close";
            if (SoldierCounters.Bonus(role, (int)Role.Polearm) > 0) return "Shooter + vs guards";
            if (SoldierCounters.Group(role) == SoldierCounters.Rear && SoldierCounters.Bonus((int)Role.Blade, role) > 0) return "Rear weak vs close";
            return "";
        }

        // "" for heroes, workers, scouts, ships and buildings.
        public static string Of(string kind, int rangeBonus = 0)
        {
            string counter = CounterLine(kind);
            if (counter.Length > 0) return counter;
            if (FirstMatchRaces.IsSiege(kind)) return Wrecks;
            switch (kind)
            {
                case FirstMatchRaces.Footman:
                case FirstMatchRaces.Grunt:
                case FirstMatchRaces.Ironbreaker: return CheapClose;
                case FirstMatchRaces.SkeletonWarrior: return "Very cheap close fighter";
                case FirstMatchRaces.Bladedancer: return "Cheap, hides by trees";
                case FirstMatchRaces.Pikeman:
                case FirstMatchRaces.Hammerguard: return ToughArmor;
                case FirstMatchRaces.Cleaver: return "Tough close fighter";
                case FirstMatchRaces.ThornGuard: return "Tougher than Bladedancer";
                case FirstMatchRaces.Ghoul: return "Fast, hurts workers more";
                case FirstMatchRaces.Archer:
                case FirstMatchRaces.Spearman:
                case FirstMatchRaces.Thunderer: return Range(kind, rangeBonus) + ", frail";
                case FirstMatchRaces.BoneArcher: return Range(kind, rangeBonus) + ", no armor";
                case FirstMatchRaces.SylvanArcher: return "Range " + Cells(kind, rangeBonus) + ", hides by trees";
                case FirstMatchRaces.Crossbowman:
                case FirstMatchRaces.AxeThrower:
                case FirstMatchRaces.RuneboltGunner:
                case FirstMatchRaces.ForestSentinel:
                case FirstMatchRaces.GraveMarksman: return Range(kind, rangeBonus) + ", hard hits";
                case FirstMatchRaces.Knight:
                case FirstMatchRaces.GroveWarden: return FastArmor;
                case FirstMatchRaces.Ogre: return "Tough, hits two at once";
                case FirstMatchRaces.Stoneguard: return "Very tough, Shield Wall";
                case FirstMatchRaces.Abomination: return "Very tough and slow";
                case FirstMatchRaces.Druid: return "Heals allies, no attack";
                case FirstMatchRaces.Necromancer: return "Raises dead, no attack";
                default: return "";
            }
        }
    }
}
