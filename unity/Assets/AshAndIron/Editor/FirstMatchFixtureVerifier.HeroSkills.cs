using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    // A two-seat match at tick 1000 with a level 5 kit hero of `team` at (18, 8) that has learned `skills`. Nothing else stands near (18, 8).
    static MatchState SkillMatch(int team, int hero, int[] skills, out MatchUnit unit)
    {
        var kit = Kit(hero, team == 0 ? (hero == 1 ? 1 : 2) : (hero == 3 ? 1 : 2));
        for (int i = 0; i < skills.Length; i++) { kit.Skills[i + 1] = skills[i]; kit.Ranks[i + 1] = 1; }
        var s = KitMatch(team == 0 ? kit : null, team == 1 ? kit : null);
        True(s.kits.version == FirstMatchKits.Version, "hero_skills: the kit applies");
        s.tick = 1000;
        unit = SkillUnit(s, team, FirstMatchKits.Table.Hero(hero).Kind, 18, 8);
        unit.hp = FirstMatchProgression.MaxHp(s, unit);
        s.heroes.version = 1; s.heroes.xp[team * 2 + (FirstMatchKits.Table.Hero(hero).Role == (int)Role.Pathfinder ? 1 : 0)] = FirstMatchHeroes.MaxXp;
        unit.hp = FirstMatchProgression.MaxHp(s, unit);
        foreach (int id in skills)
        {
            Equal(1, FirstMatchKits.Table.Skill(id).Cost, "hero_skills: cost of skill " + id);
            Equal(FirstMatchKits.CastNotLearned, KitDo(s, team, MatchCommandKind.SkillCast, unit.id, id), "hero_skills: not learned " + id);
            int points = FirstMatchKits.Points(s, team);
            Equal("", KitDo(s, team, MatchCommandKind.LearnSkill, 0, id), "hero_skills: learn " + id);
            Equal(points - 1, FirstMatchKits.Points(s, team), "hero_skills: learning " + id + " spends one point");
        }
        return s;
    }

    static MatchUnit SkillUnit(MatchState s, int team, string kind, int x, int y)
    {
        var u = FirstMatchSimulation.Add(s, s.nextId++, team, kind, x, y, FirstMatchRaces.SpawnHp(kind));
        FirstMatchTerrain.RecomputeFog(s);
        return u;
    }

    static MatchUnit SkillFoe(MatchState s, int team, Role role, int x, int y) => SkillUnit(s, team, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role), x, y);

    static string SkillCastAt(MatchState s, MatchUnit hero, int skill, int x, int y)
    {
        FirstMatchCommands.Apply(s, new MatchCommand(hero.team, s.tick, MatchCommandKind.SkillCast, new[] { hero.id }, x, y, skill), out var reason);
        return reason;
    }

    static void SkillOk(MatchState s, MatchUnit hero, int skill, int cooldown)
    {
        Equal("", SkillCastAt(s, hero, skill, hero.x, hero.y), "hero_skills: cast " + skill);
        Equal(cooldown, FirstMatchKits.CooldownLeft(s, hero.team, skill), "hero_skills: cooldown of " + skill);
        Equal(FirstMatchHeroes.CastCooldown, SkillCastAt(s, hero, skill, hero.x, hero.y), "hero_skills: " + skill + " waits for its cooldown");
    }

    // What one ordinary hit of `attacker` would take from `target` now.
    static int SkillBlow(MatchState s, MatchUnit attacker, MatchUnit target) =>
        FirstMatchSimulation.ArrowDamage(s, new MatchMissile { team = attacker.team, kind = attacker.kind, attacker = attacker.id }, target);

    // The movement ticks the abilities and kits add over `ticks` steps from now.
    static int SkillPace(MatchState s, MatchUnit u, int ticks)
    {
        int start = s.tick, sum = 0;
        for (; s.tick < start + ticks; s.tick++) sum += FirstMatchAbilities.SpeedStep(s, u);
        s.tick = start; return sum;
    }

    // AI-301c / AI-301d: every skill with a rule, its effect, cost, cooldown and target rules.
    static void VerifyHeroSkills(System.Text.StringBuilder keys)
    {
        // Rallying Horn (20): troops within 112 px of the hero 15 percent faster for 100 ticks; not workers, not far units.
        var s = SkillMatch(0, 1, new[] { 20 }, out var h);
        var near = SkillFoe(s, 0, Role.Blade, 21, 8); var far = SkillFoe(s, 0, Role.Blade, 23, 8); var worker = SkillFoe(s, 0, Role.Worker, 19, 8);
        Equal(0, SkillPace(s, near, 100), "kit_horn: nothing before the cast");
        SkillOk(s, h, 20, 320);
        Equal(15, SkillPace(s, near, 100), "kit_horn: 15 percent"); Equal(0, SkillPace(s, far, 100), "kit_horn: outside 112 px"); Equal(0, SkillPace(s, worker, 100), "kit_horn: not a worker");
        s.tick += 100; Equal(0, SkillPace(s, near, 100), "kit_horn: ends after 100 ticks");
        keys.Append(" kit_horn=1");

        // Brace (21): 30 percent less damage for 80 ticks.
        s = SkillMatch(0, 1, new[] { 21 }, out h);
        SkillOk(s, h, 21, 280);
        Equal(70, FirstMatchAbilities.IncomingPercent(s, h), "kit_brace: 30 percent off");
        s.tick += 80; Equal(100, FirstMatchAbilities.IncomingPercent(s, h), "kit_brace: ends after 80 ticks");
        keys.Append(" kit_brace=1");

        // Banner Plant (23): troops within 96 px of the banner take 2 less for 100 ticks; the banner stays where it was planted.
        s = SkillMatch(0, 1, new[] { 23 }, out h);
        near = SkillFoe(s, 0, Role.Blade, 21, 8); far = SkillFoe(s, 0, Role.Blade, 22, 8); worker = SkillFoe(s, 0, Role.Worker, 17, 8);
        var foe = SkillFoe(s, 1, Role.Blade, 30, 3);
        int plain = SkillBlow(s, foe, near), plainFar = SkillBlow(s, foe, far), plainWorker = SkillBlow(s, foe, worker);
        SkillOk(s, h, 23, 500);
        h.x = 25;
        Equal(plain - 2, SkillBlow(s, foe, near), "kit_banner: 2 armor at 96 px, after the hero left"); Equal(plainFar, SkillBlow(s, foe, far), "kit_banner: outside 96 px"); Equal(plainWorker, SkillBlow(s, foe, worker), "kit_banner: not a worker");
        s.tick += 100; Equal(plain, SkillBlow(s, foe, near), "kit_banner: ends after 100 ticks");
        keys.Append(" kit_banner=1");

        // Last Stand (24): below 30 percent HP, 20 percent of max over 80 ticks; once per 900 ticks; cannot be cast.
        s = SkillMatch(0, 1, new[] { 24 }, out h);
        int max = FirstMatchProgression.MaxHp(s, h), edge = (max * 30 + 99) / 100;
        Equal(FirstMatchKits.CastPassive, SkillCastAt(s, h, 24, h.x, h.y), "kit_laststand: passive");
        h.hp = edge; FirstMatchKits.Tick(s); Equal(0, FirstMatchKits.CooldownLeft(s, 0, 24), "kit_laststand: not at 30 percent");
        h.hp = edge - 1; FirstMatchKits.Tick(s); Equal(900, FirstMatchKits.CooldownLeft(s, 0, 24), "kit_laststand: starts below 30 percent");
        for (int i = 0; i < 100; i++) { s.tick++; FirstMatchKits.Tick(s); }
        Equal(edge - 1 + max * 20 / 100, h.hp, "kit_laststand: heals 20 percent of max");
        h.hp = 1; FirstMatchKits.Tick(s); Equal(1, h.hp, "kit_laststand: once per 45 seconds");
        keys.Append(" kit_laststand=1");

        // Pinning Shot (25): 18 power to the visible enemy nearest the aim cell within 224 px, which moves 40 percent slower for 40 ticks.
        s = SkillMatch(0, 2, new[] { 25 }, out h);
        var a = SkillFoe(s, 1, Role.Blade, 20, 8); var b = SkillFoe(s, 1, Role.Blade, 22, 8);
        Equal(FirstMatchHeroes.CastRange, SkillCastAt(s, h, 25, 26, 8), "kit_pinning: aim past 7 cells");
        Equal(0, FirstMatchKits.CooldownLeft(s, 0, 25), "kit_pinning: a refusal costs nothing");
        int hpA = a.hp, hpB = b.hp;
        Equal("", SkillCastAt(s, h, 25, 23, 8), "kit_pinning: cast");
        Equal(180, FirstMatchKits.CooldownLeft(s, 0, 25), "kit_pinning: cooldown");
        Equal(hpA, a.hp, "kit_pinning: not the enemy nearest the hero");
        Equal(hpB - (18 - FirstMatchCombat.Armor(b.kind)), b.hp, "kit_pinning: 18 power on the enemy nearest the aim");
        Equal(-16, SkillPace(s, b, 40), "kit_pinning: 40 percent slower"); Equal(0, SkillPace(s, a, 40), "kit_pinning: only the target");
        s.tick += 40; Equal(0, SkillPace(s, b, 40), "kit_pinning: ends after 40 ticks");
        keys.Append(" kit_pinning=1");

        // Quickdraw (26): attacks 25 percent faster for 100 ticks.
        s = SkillMatch(0, 2, new[] { 26 }, out h);
        SkillOk(s, h, 26, 300);
        Equal(16, FirstMatchKits.AttackCooldown(s, h, 20), "kit_quickdraw: 25 percent faster");
        s.tick += 100; Equal(20, FirstMatchKits.AttackCooldown(s, h, 20), "kit_quickdraw: ends after 100 ticks");
        keys.Append(" kit_quickdraw=1");

        // Blood Rush (30): 20 percent faster and 5 more damage for 80 ticks, or until the hero's next kill.
        s = SkillMatch(1, 3, new[] { 30 }, out h);
        a = SkillFoe(s, 0, Role.Worker, 19, 8);
        plain = SkillBlow(s, h, a);
        SkillOk(s, h, 30, 280);
        Equal(plain + 5, SkillBlow(s, h, a), "kit_bloodrush: 5 more damage"); Equal(16, SkillPace(s, h, 80), "kit_bloodrush: 20 percent faster");
        s.tick += 80; Equal(plain, SkillBlow(s, h, a), "kit_bloodrush: ends after 80 ticks");
        s.tick += 200; SkillOk(s, h, 30, 280);
        FirstMatchSimulation.SkillHit(s, 1, h.kind, a, 10000);
        b = SkillFoe(s, 0, Role.Worker, 20, 8);
        Equal(plain, SkillBlow(s, h, b), "kit_bloodrush: a kill ends the damage"); Equal(0, SkillPace(s, h, 80), "kit_bloodrush: a kill ends the speed");
        keys.Append(" kit_bloodrush=1");

        // Cleaving Swing (31): the hero's melee hit also deals 30 percent of it to the other enemies beside the target.
        foreach (bool learned in new[] { false, true })
        {
            s = SkillMatch(1, 3, new[] { learned ? 31 : 34 }, out h);
            if (learned) Equal(FirstMatchKits.CastPassive, SkillCastAt(s, h, 31, h.x, h.y), "kit_cleave: passive");
            a = SkillFoe(s, 0, Role.Worker, 19, 8); b = SkillFoe(s, 0, Role.Worker, 19, 9); var c = SkillFoe(s, 0, Role.Worker, 21, 8);
            int a0 = a.hp, b0 = b.hp, c0 = c.hp;
            Equal("", FirstMatchSimulation.Issue(s, 1, h.id, "Attack", 0, 0, a.id), "kit_cleave: attack order");
            FirstMatchSimulation.Step(s);
            True(a.hp < a0, "kit_cleave: the hero struck");
            Equal(learned ? b0 - FirstMatchCombat.Scaled(a0 - a.hp, 30) : b0, b.hp, "kit_cleave: splash beside the target");
            Equal(c0, c.hp, "kit_cleave: not two cells away");
        }
        keys.Append(" kit_cleave=1");

        // Thick Hide (32): 2 armor, 5 percent slower.
        s = SkillMatch(1, 3, new[] { 34 }, out h); foe = SkillFoe(s, 0, Role.Blade, 30, 3); plain = SkillBlow(s, foe, h);
        s = SkillMatch(1, 3, new[] { 32 }, out h); foe = SkillFoe(s, 0, Role.Blade, 30, 3);
        Equal(FirstMatchKits.CastPassive, SkillCastAt(s, h, 32, h.x, h.y), "kit_thickhide: passive");
        Equal(plain - 2, SkillBlow(s, foe, h), "kit_thickhide: 2 armor"); Equal(-5, SkillPace(s, h, 100), "kit_thickhide: 5 percent slower");
        keys.Append(" kit_thickhide=1");

        // Intimidating Roar (33): enemy units within 112 px of the hero hit 3 less for 80 ticks.
        s = SkillMatch(1, 3, new[] { 33 }, out h);
        near = SkillFoe(s, 0, Role.Blade, 21, 8); far = SkillFoe(s, 0, Role.Blade, 23, 8); var friend = SkillFoe(s, 1, Role.Blade, 20, 8);
        plain = SkillBlow(s, near, friend); plainFar = SkillBlow(s, far, friend);
        SkillOk(s, h, 33, 320);
        Equal(plain - 3, SkillBlow(s, near, friend), "kit_roar: 3 less within 112 px"); Equal(plainFar, SkillBlow(s, far, friend), "kit_roar: outside 112 px");
        s.tick += 80; Equal(plain, SkillBlow(s, near, friend), "kit_roar: ends after 80 ticks");
        keys.Append(" kit_roar=1");

        // Hurled Axe (34): 22 power to the visible enemy nearest the aim cell, range 224 px.
        s = SkillMatch(1, 3, new[] { 34 }, out h);
        Equal(FirstMatchAbilities.NoTarget, SkillCastAt(s, h, 34, 20, 8), "kit_axe: no enemy");
        a = SkillFoe(s, 0, Role.Blade, 20, 8); b = SkillFoe(s, 0, Role.Blade, 22, 8);
        Equal(FirstMatchHeroes.CastRange, SkillCastAt(s, h, 34, 26, 8), "kit_axe: aim past 7 cells");
        Equal(0, FirstMatchKits.CooldownLeft(s, 1, 34), "kit_axe: a refusal costs nothing");
        hpA = a.hp; hpB = b.hp;
        Equal("", SkillCastAt(s, h, 34, 23, 8), "kit_axe: cast");
        Equal(200, FirstMatchKits.CooldownLeft(s, 1, 34), "kit_axe: cooldown");
        Equal(hpA, a.hp, "kit_axe: not the enemy nearest the hero");
        Equal(hpB - (22 - FirstMatchCombat.Armor(b.kind)), b.hp, "kit_axe: 22 power on the enemy nearest the aim");
        keys.Append(" kit_axe=1");

        // Scavenger (36): each kill by the hero restores 6 HP.
        s = SkillMatch(1, 4, new[] { 36 }, out h);
        Equal(FirstMatchKits.CastPassive, SkillCastAt(s, h, 36, h.x, h.y), "kit_scavenger: passive");
        a = SkillFoe(s, 0, Role.Worker, 19, 8);
        h.hp -= 20; int before = h.hp;
        FirstMatchSimulation.SkillHit(s, 1, h.kind, a, 10000);
        Equal(before + 6, h.hp, "kit_scavenger: 6 HP for a kill");
        keys.Append(" kit_scavenger=1");

        // The skills without a rule keep a whole loadout out.
        foreach (var (hero, seat, id) in new[] { (1, 0, 22), (2, 0, 27), (2, 0, 28), (2, 0, 29), (4, 1, 35), (4, 1, 37), (4, 1, 38), (4, 1, 39) })
        {
            var kit = Kit(hero, hero % 2 == 0 ? 2 : 1, id);
            Equal(0, KitMatch(seat == 0 ? kit : null, seat == 1 ? kit : null).kits.version, "hero_skills: skill " + id + " is refused");
        }
    }
}
