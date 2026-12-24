namespace Quantum
{
    using System;
    using AshAndIron.NavCore;
    using static Quantum.WorldRules;

    // AI-242: fortification levels, upgrades, repairs and Fortress Engineering effects.
    public static unsafe class StructureRules
    {
        const int MaxLevel = 5, WallHpPerLevel = 100, TowerHpPerLevel = 85, ArmorPerLevel = 2,
            TowerDamagePerLevel = 5, FortressPercent = 112;

        static bool IsFortification(int role) => role == Wall || role == Tower;
        static int LevelOffset(WorldUnit* site) => site->FortificationLevelOffset;

        public static int ArmorBonus(WorldUnit* site) => IsFortification(site->Role) ? LevelOffset(site) * ArmorPerLevel : 0;

        public static int TowerDamageBonus(WorldUnit* site) => site != null && site->Role == Tower ? LevelOffset(site) * TowerDamagePerLevel : 0;

        static int UnfortifiedMaxHp(Frame f, WorldUnit* site)
        {
            int hp = Row(f.Global->WRace[site->Team], site->Role).Hp;
            return IsFortification(site->Role) ? hp + LevelOffset(site) * (site->Role == Wall ? WallHpPerLevel : TowerHpPerLevel) : hp;
        }

        static int Fortified(Frame f, WorldUnit* site, int hp) =>
            IsFortification(site->Role) && (f.Global->WFortressSeats & (1 << site->Team)) != 0 ? (hp * FortressPercent + 50) / 100 : hp;

        public static int MaxHp(Frame f, WorldUnit* site) => Fortified(f, site, UnfortifiedMaxHp(f, site));
        public static int RepairPulse(Frame f, WorldUnit* site, int baseAmount) => Fortified(f, site, baseAmount);

        public static void ApplyFortressResearch(Frame f, WorldSim.Actors* a, int team)
        {
            int bit = 1 << team;
            if ((f.Global->WFortressSeats & bit) != 0) return;
            f.Global->WFortressSeats |= bit;
            for (int i = 0; i < a->N; i++)
            {
                var site = a->A[i];
                if (site->Team != team || site->Hp <= 0 || !IsFortification(site->Role)) continue;
                int oldHp = UnfortifiedMaxHp(f, site), newHp = MaxHp(f, site);
                if (site->Order == WorldSim.Building)
                {
                    var row = Row(f.Global->WRace[team], site->Role);
                    int previous = (oldHp - row.FoundationHp) * site->Work / row.Ticks;
                    int next = (newHp - row.FoundationHp) * site->Work / row.Ticks;
                    site->Hp = Math.Min(newHp, site->Hp + next - previous);
                }
                else site->Hp = Math.Min(newHp, (int)((2L * site->Hp * newHp + oldHp) / (2L * oldHp)));
            }
        }

        static int UpgradeCost(int role, int level, int resource)
        {
            if (role == Wall) return resource == Wood ? 15 * level : resource == Stone ? 65 * level : 0;
            return (resource == Gold ? 45 : resource == Wood ? 30 : 50) * level;
        }

        static string Charge(Frame f, int team, int* costs)
        {
            int start = team * 3;
            if (f.Global->Bank[start + Gold] < costs[Gold]) return "need_gold";
            if (f.Global->Bank[start + Wood] < costs[Wood]) return "need_wood";
            if (f.Global->Bank[start + Stone] < costs[Stone]) return "need_stone";
            for (int resource = Gold; resource <= Stone; resource++) f.Global->Bank[start + resource] -= costs[resource];
            return "";
        }

        static int NextLevel(WorldUnit* site) => LevelOffset(site) + 2;
        static void Start(WorldUnit* site) => site->FortificationUpgradeLeft = 75 + NextLevel(site) * 35;

        public static string Upgrade(Frame f, WorldSim.Actors* a, int team, int id)
        {
            var site = WorldSim.Find(a, id);
            if (site == null || site->Team != team || site->Hp <= 0 || !IsFortification(site->Role)) return "no_site";
            if (site->Order != WorldSim.Ready) return "unfinished";
            if (site->FortificationUpgradeLeft > 0) return "busy";
            int next = NextLevel(site);
            if (next > MaxLevel) return "max_level";
            int* costs = stackalloc int[3];
            for (int resource = Gold; resource <= Stone; resource++) costs[resource] = UpgradeCost(site->Role, next, resource);
            string reason = Charge(f, team, costs);
            if (reason == "") Start(site);
            return reason;
        }

        static bool Eligible(WorldUnit* site, int team, int role) =>
            site->Team == team && site->Hp > 0 && site->Role == role && site->Order == WorldSim.Ready &&
            site->FortificationUpgradeLeft == 0 && NextLevel(site) <= MaxLevel;

        public static string UpgradeAll(Frame f, WorldSim.Actors* a, int team, int role)
        {
            if (!IsFortification(role)) return "not_fortification";
            int* costs = stackalloc int[3];
            for (int resource = Gold; resource <= Stone; resource++) costs[resource] = 0;
            int eligible = 0;
            for (int i = 0; i < a->N; i++)
            {
                var site = a->A[i];
                if (!Eligible(site, team, role)) continue;
                eligible++;
                int next = NextLevel(site);
                for (int resource = Gold; resource <= Stone; resource++)
                    costs[resource] += (UpgradeCost(role, next, resource) * 12 + 9) / 10;
            }
            if (eligible == 0) return "none_eligible";
            string reason = Charge(f, team, costs);
            if (reason != "") return reason;
            for (int i = 0; i < a->N; i++) if (Eligible(a->A[i], team, role)) Start(a->A[i]);
            return "";
        }

        public static void TickUpgrades(Frame f, WorldSim.Actors* a)
        {
            for (int i = 0; i < a->N; i++)
            {
                var site = a->A[i];
                if (site->Hp <= 0 || site->FortificationUpgradeLeft <= 0 || --site->FortificationUpgradeLeft > 0) continue;
                int oldHp = MaxHp(f, site);
                site->FortificationLevelOffset++;
                site->Hp += MaxHp(f, site) - oldHp;
            }
        }
    }

    public static unsafe partial class WorldSim
    {
        struct TowerTargetFilter : ITargetFilter
        {
            public Frame Frame;
            public Actors* Actors;
            public WorldUnit* Tower;

            public bool Accept(in NavTarget target)
            {
                var unit = Actors->A[target.Id];
                // The Unity oracle keeps headquarters in its unit list.
                return (IsUnitRole(unit->Role) || unit->Role == Headquarters) && unit->Hp > 0
                    && Reaches(Frame, Tower, Tower->X, Tower->Y, unit) && Sees(Frame, Tower->Team, unit);
            }
        }

        static void FireTowers(Frame f, Actors* a)
        {
            for (int i = 0; i < a->N; i++)
            {
                var tower = a->A[i];
                if (tower->Role != Tower || tower->Order != Ready || tower->Hp <= 0) continue;
                if (tower->Cooldown > 0) tower->Cooldown--;
                if (tower->Cooldown != 0) continue;

                // Bound the broad query by the maximum target radius. Reaches checks the exact range and radius.
                long reach = RowOf(f, tower).BaseRange + WorldProgression.RangeBonus(f, tower->Team, Tower) + MaxRadius;
                long maxD2 = reach * reach / (UnitsPerCell * UnitsPerCell) + 1;
                GridQueries++;
                if (!cs.All.FindBest(tower->X, tower->Y, tower->Team,
                    new TowerTargetFilter { Frame = f, Actors = a, Tower = tower }, maxD2, out int index, 1)) continue;

                tower->Cooldown = RowOf(f, tower).CooldownTicks;
                Launch(f, tower, a->A[cs.All.Item(index).Id]);
            }
        }
    }
}
