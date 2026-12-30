using System;

namespace AshAndIron.Game.Rules
{
    // AI-486: the Normal and Hard computer spends its hero's kit points and uses the skills, through the same commands, costs, cooldowns and sight
    // as a player. Easy keeps to the signature. Only the Standard kits are covered (the computer never has another one); a refused cast costs
    // nothing, so TryCast stays the judge of range, ground and visibility. Integer only; every enemy read here is one the hero's seat can see.
    public static partial class FirstMatchComputer
    {
        // det-ok: fixed learning order (the first unlearned skill the kit holds is taken), only read.
        static readonly int[] LearnOrder =
        {
            FirstMatchKits.RallyingHorn, FirstMatchKits.Brace, FirstMatchKits.BannerPlant,
            FirstMatchKits.Quickdraw, FirstMatchKits.CaltropLine, FirstMatchKits.SpottersFlare,
            FirstMatchKits.HurledAxe, FirstMatchKits.ThickHide, FirstMatchKits.BloodRush,
            FirstMatchKits.FirePot, FirstMatchKits.Scavenger, FirstMatchKits.PaceBreaker
        };

        // Cells. A "fight" is a seen enemy soldier this close to the hero; "several soldiers" is this many of the computer's own inside the skill's radius.
        const int KitFightCells = 5, KitTroopsNear = 3, KitCaltropCells = 6, KitFirePotCells2 = 4, KitFlareQuietCells = 8, KitFlareBaseCells = 16, KitFlareStep = 3;

        // Learns every point it holds, then casts at most one skill per think.
        static void UseKit(MatchState s)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            if (s.seats?.difficulty == MatchSetup.Easy) return;
            var def = FirstMatchKits.HeroOfSeat(s, team); if (def == null) return;
            var hero = s.units.Find(u => u.team == team && u.hp > 0 && u.kind == def.Kind);
            if (hero != null && FirstMatchMissions.ScriptedEnemy(s, hero)) return;
            foreach (var id in LearnOrder)
            {
                if (FirstMatchKits.Points(s, team) == 0) break;
                if (FirstMatchKits.SlotOf(s, team, id) >= 0 && !FirstMatchKits.Learned(s, team, id))
                    FirstMatchCommands.Apply(s, new MatchCommand(team, s.tick, MatchCommandKind.LearnSkill, null, target: id));
            }
            // AI-535: a point left over, after every skill is learned, goes to rank 2 (in the same order)
            foreach (var id in LearnOrder)
                if (FirstMatchKits.CanRank2(s, team, id))
                    FirstMatchCommands.Apply(s, new MatchCommand(team, s.tick, MatchCommandKind.LearnSkill, null, target: id + FirstMatchKits.Rank2Order));
            if (hero == null) return;

            // The nearest seen enemy soldier or hero (threat), any seen enemy unit (prey, soldiers first), and how many threats are close.
            MatchUnit threat = null, prey = null; int threatD = int.MaxValue, close = 0, adjacent = 0, soldiers = 0;
            foreach (var e in s.units)
            {
                if (e.team == team || e.hp <= 0 || !FirstMatchSimulation.CanSee(s, hero, e)) continue;
                if (FirstMatchSimulation.IsWorker(e)) continue;
                int d = Dist2(hero, e);
                if (d <= KitFightCells * KitFightCells) close++;
                // AI-301j: Brace answers soldiers, not a headquarters that happens to be in the unit list
                if (!FirstMatchSimulation.IsHeadquarters(e)) { if (d <= KitFightCells * KitFightCells) soldiers++; if (d <= 2) adjacent++; }
                if (d < threatD || (d == threatD && e.id < threat.id)) { threat = e; threatD = d; }
            }
            bool fight = close > 0, hurt = hero.hp * 100 < FirstMatchProgression.MaxHp(s, hero) * 70;

            foreach (var id in LearnOrder)
            {
                if (!FirstMatchKits.Learned(s, team, id) || FirstMatchKits.CooldownLeft(s, team, id) > 0) continue;
                var skill = FirstMatchKits.Table.Skill(id); int x = hero.x, y = hero.y;
                switch (id)
                {
                    case FirstMatchKits.RallyingHorn:
                    case FirstMatchKits.BannerPlant:
                        if (!fight || TroopsWithin(s, hero, skill.Radius) < KitTroopsNear) continue;
                        break;
                    case FirstMatchKits.Brace:
                        if (adjacent < 2 && !(hurt && soldiers > 0)) continue;
                        break;
                    case FirstMatchKits.Quickdraw:
                        if (FirstMatchSimulation.AutoTarget(s, hero) == null) continue;
                        break;
                    case FirstMatchKits.BloodRush:
                        if (threat == null || threatD > 9) continue;
                        break;
                    case FirstMatchKits.HurledAxe:
                        // Soldiers before workers, then the one with the least HP, then the lower id.
                        prey = null;
                        foreach (var e in s.units)
                        {
                            if (e.team == team || e.hp <= 0 || FirstMatchAbilities.Px2(hero, e) > (long)skill.Radius * skill.Radius || !FirstMatchSimulation.CanSee(s, hero, e)) continue;
                            if (prey == null || Softer(e, prey)) prey = e;
                        }
                        if (prey == null) continue;
                        x = prey.x; y = prey.y;
                        break;
                    case FirstMatchKits.FirePot:
                        if (!FirePotAim(s, hero, skill.Radius, out x, out y)) continue;
                        break;
                    case FirstMatchKits.CaltropLine:
                        // In front of an enemy on its way (one cell toward the hero), or under one already on top of a retreating hero.
                        if (threat == null || threatD > KitCaltropCells * KitCaltropCells || (close < 2 && !hurt)) continue;
                        x = threat.x; y = threat.y;
                        if (threatD > 4) { x += Math.Sign(hero.x - x); y += Math.Sign(hero.y - y); }
                        int reach = skill.Radius / FirstMatchCombat.UnitsPerCell;
                        while ((x - hero.x) * (x - hero.x) + (y - hero.y) * (y - hero.y) > reach * reach) { x += Math.Sign(hero.x - x); y += Math.Sign(hero.y - y); }
                        break;
                    case FirstMatchKits.SpottersFlare:
                        // AI-301j: looking ahead on a wave toward where the enemy has been seen (never the map's start cell), while no
                        // enemy soldier is in sight.
                        if (hero.order != "Raid" || threatD <= KitFlareQuietCells * KitFlareQuietCells) continue;
                        if (!FirstMatchComputerMemory.NearestSeen(s, hero.x, hero.y, KitFlareStep, KitFlareBaseCells, out int bx, out int by)) continue;
                        int dx = bx - hero.x, dy = by - hero.y, len = Math.Max(Math.Abs(dx), Math.Abs(dy));
                        x += dx * KitFlareStep / len; y += dy * KitFlareStep / len;
                        break;
                    case FirstMatchKits.PaceBreaker:
                        // A badly hurt Raider breaks off and runs home.
                        if (!fight || hero.hp * 100 >= FirstMatchProgression.MaxHp(s, hero) * 40) continue;
                        break;
                    default:
                        continue; // passives
                }
                if (FirstMatchCommands.Apply(s, new MatchCommand(team, s.tick, MatchCommandKind.SkillCast, new[] { hero.id }, x, y, id)) != "") continue;
                if (id == FirstMatchKits.PaceBreaker)
                    FirstMatchCommands.Apply(s, new MatchCommand(team, s.tick, MatchCommandKind.IssueGroup, new[] { hero.id }, extra: "Retreat"));
                return;
            }
        }

        static bool Softer(MatchUnit a, MatchUnit b)
        {
            bool aw = FirstMatchSimulation.IsWorker(a), bw = FirstMatchSimulation.IsWorker(b);
            if (aw != bw) return bw;
            return a.hp != b.hp ? a.hp < b.hp : a.id < b.id;
        }

        // The computer's own land soldiers (the hero not counted) within `radius` px of the hero.
        static int TroopsWithin(MatchState s, MatchUnit hero, int radius)
        {
            int n = 0;
            foreach (var u in s.units)
                if (u != hero && u.team == hero.team && u.hp > 0 && FirstMatchAbilities.Troop(u) && FirstMatchAbilities.Px2(hero, u) <= (long)radius * radius) n++;
            return n;
        }

        // The seen enemy unit cell in range with the most seen enemy units around it (two or more); ties: the lower id.
        static bool FirePotAim(MatchState s, MatchUnit hero, int radius, out int x, out int y)
        {
            x = y = 0; int best = 1;
            foreach (var e in s.units)
            {
                if (e.team == hero.team || e.hp <= 0 || FirstMatchAbilities.Px2(hero, e) > (long)radius * radius || !FirstMatchSimulation.CanSee(s, hero, e)) continue;
                int n = 0;
                foreach (var o in s.units)
                    if (o.team != hero.team && o.hp > 0 && !FirstMatchRaces.IsShip(o.kind) && Dist2(e, o) <= KitFirePotCells2 && FirstMatchSimulation.CanSee(s, hero, o)) n++;
                if (n > best) { best = n; x = e.x; y = e.y; }
            }
            return best > 1;
        }
    }
}
