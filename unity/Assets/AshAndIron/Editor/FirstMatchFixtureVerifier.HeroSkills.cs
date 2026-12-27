using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    // A two-seat match at tick 1000 with a level 5 kit hero of `team` at (18, 8) that has learned `skills`. Nothing else stands near (18, 8).
    static MatchState SkillMatch(int team, int hero, int[] skills, out MatchUnit unit)
    {
        var definition = FirstMatchKits.Table.Hero(hero);
        var kit = Kit(hero, definition.Signature);
        for (int i = 0; i < skills.Length; i++) { kit.Skills[i + 1] = skills[i]; kit.Ranks[i + 1] = 1; }
        var s = FirstMatchSimulation.NewMatch(new MatchSetup
        {
            playerRace = team == 0 ? definition.Race : MatchSetup.Human,
            opponentRace = team == 1 ? definition.Race : MatchSetup.Orc,
            computerSeat1 = false, loadout0 = team == 0 ? kit : null, loadout1 = team == 1 ? kit : null
        });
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

    }

    static MatchState PoolSkillMatch(int team, int skill, out MatchUnit hero)
    {
        int heroId = skill == 22 ? 1 : skill < 30 ? 2 : 4;
        var s = SkillMatch(team, heroId, new[] { skill }, out hero);
        hero.x = hero.targetX = team == 0 ? 10 : 25;
        hero.y = hero.targetY = 12;
        hero.order = "Stop";
        FirstMatchTerrain.RecomputeFog(s);
        return s;
    }

    static void RefusePoolCast(MatchState s, MatchUnit h, int skill, int x, int y, string reason)
    {
        ulong hash = MatchHash.Compute(s);
        Equal(reason, SkillCastAt(s, h, skill, x, y), "kit " + skill + ": refusal");
        Equal(hash, MatchHash.Compute(s), "kit " + skill + ": refusal leaves the state and cooldown unchanged");
    }

    static void CastPoolAt(MatchState s, MatchUnit h, int skill, int x, int y, int cooldown)
    {
        Equal("", SkillCastAt(s, h, skill, x, y), "kit " + skill + ": cast");
        Equal(cooldown, FirstMatchKits.CooldownLeft(s, h.team, skill), "kit " + skill + ": cooldown");
    }

    // AI-301d2: run the eight rank-one rules and their refusal and expiry cases with each caster seat.
    static void VerifyRemainingHeroSkills(System.Text.StringBuilder keys)
    {
        for (int team = 0; team < 2; team++)
        {
            int foe = 1 - team, dir = team == 0 ? 1 : -1;
            var s = PoolSkillMatch(team, 22, out var h);
            int x = h.x, y = h.y;
            var a = SkillFoe(s, foe, Role.Worker, x + 4 * dir, y);
            var b = SkillFoe(s, team, Role.Worker, x + 2 * dir, y);
            RefusePoolCast(s, h, 22, x + 5 * dir, y, FirstMatchHeroes.CastRange);
            RefusePoolCast(s, h, 22, a.x, y, "blocked");
            Equal(x, h.x, "kit_charge: a blocked dash leaves the hero in place");
            b.hp = 0;
            int hp = a.hp;
            CastPoolAt(s, h, 22, a.x, y, 240);
            Equal(x + 3 * dir, h.x, "kit_charge: stops in melee reach");
            Equal(hp - 20 + FirstMatchCombat.Armor(a.kind), a.hp, "kit_charge: 20 power");
            Equal(-5, SkillPace(s, a, 20), "kit_charge: 25 percent slow");
            s.tick += 20;
            Equal(0, SkillPace(s, a, 20), "kit_charge: expires");

            s = PoolSkillMatch(team, 27, out h); x = h.x + 5 * dir; y = h.y;
            int w = FirstMatchTerrain.Width(s);
            var fog = FirstMatchTwoSeats.FogOf(s, team);
            fog[y * w + x] = 0; // the aim is legal even when its fog has yet to be updated
            int farY = y + 8;
            Equal(0, FirstMatchTerrain.Fog(s, team, x, farY), "kit_flare: initially unscouted");
            int opposingFog = FirstMatchTerrain.Fog(s, foe, x, farY);
            RefusePoolCast(s, h, 27, x + dir, y, FirstMatchHeroes.CastRange);
            CastPoolAt(s, h, 27, x, y, 400);
            Equal(2, FirstMatchTerrain.Fog(s, team, x, farY), "kit_flare: includes the edge");
            Equal(0, FirstMatchTerrain.Fog(s, team, x + dir, farY), "kit_flare: outside the circle");
            Equal(opposingFog, FirstMatchTerrain.Fog(s, foe, x, farY), "kit_flare: private to casting seat");
            s.tick += 119; FirstMatchTerrain.RecomputeFog(s);
            Equal(2, FirstMatchTerrain.Fog(s, team, x, farY), "kit_flare: visible through its final active tick");
            s.tick++; FirstMatchTerrain.RecomputeFog(s);
            Equal(1, FirstMatchTerrain.Fog(s, team, x, farY), "kit_flare: counts as scouting");
            s.tick = 1400;
            CastPoolAt(s, h, 27, x, y, 400);
            h.hp = 0; FirstMatchTerrain.RecomputeFog(s);
            Equal(1, FirstMatchTerrain.Fog(s, team, x, farY), "kit_flare: caster death ends live sight");

            s = PoolSkillMatch(team, 28, out h); x = h.x + 4 * dir; y = h.y;
            a = SkillFoe(s, foe, Role.Worker, x, y + 2 * dir);
            b = SkillFoe(s, foe, Role.Worker, x, y + 3 * dir);
            var ally = SkillFoe(s, team, Role.Worker, x, y + dir);
            RefusePoolCast(s, h, 28, x + dir, y, FirstMatchHeroes.CastRange);
            CastPoolAt(s, h, 28, x, y, 360);
            Equal(-36, SkillPace(s, a, 120), "kit_caltrops: 30 percent at the last cell");
            Equal(0, SkillPace(s, b, 120), "kit_caltrops: one cell beyond the end");
            Equal(0, SkillPace(s, ally, 120), "kit_caltrops: only enemies");
            for (int i = -1; i <= 2; i++)
            {
                a.y = y + i * dir;
                Equal(-3, SkillPace(s, a, 10), "kit_caltrops: all four cells");
            }
            s.tick += 120;
            Equal(0, SkillPace(s, a, 10), "kit_caltrops: expires");

            s = PoolSkillMatch(team, 29, out h); x = h.x + 4 * dir; y = h.y;
            a = SkillFoe(s, foe, Role.Blade, x, y);
            b = SkillFoe(s, foe, Role.Blade, x - dir, y + 1);
            ally = SkillFoe(s, team, Role.Blade, x - dir, y + 1);
            int plain = SkillBlow(s, ally, a);
            RefusePoolCast(s, h, 29, x + dir, y, FirstMatchHeroes.CastRange);
            fog = FirstMatchTwoSeats.FogOf(s, team); fog[y * w + x] = 1;
            RefusePoolCast(s, h, 29, x, y, FirstMatchAbilities.NoTarget);
            FirstMatchTerrain.RecomputeFog(s);
            CastPoolAt(s, h, 29, x, y, 280);
            Equal(plain + 4, SkillBlow(s, ally, a), "kit_quarry: +4 for an allied unit");
            Equal(plain, SkillBlow(s, ally, b), "kit_quarry: only the target");
            RefusePoolCast(s, h, 29, x, y, FirstMatchHeroes.CastCooldown);
            Equal(plain + 4, SkillBlow(s, ally, a), "kit_quarry: a second cast cannot stack");
            s.tick += 120;
            Equal(plain, SkillBlow(s, ally, a), "kit_quarry: expires");

            s = PoolSkillMatch(team, 35, out h); x = h.x + 4 * dir; y = h.y;
            RefusePoolCast(s, h, 35, x, y, FirstMatchAbilities.NoTarget);
            RefusePoolCast(s, h, 35, x + dir, y, FirstMatchHeroes.CastRange);
            a = SkillFoe(s, foe, Role.Worker, x, y);
            b = SkillFoe(s, foe, Role.Worker, x + dir, y);
            var c = SkillFoe(s, foe, Role.Worker, x, y + 1);
            var edge = SkillFoe(s, foe, Role.Worker, x, y + 2);
            var fifth = SkillFoe(s, foe, Role.Worker, x, y - 2);
            var outside = SkillFoe(s, foe, Role.Worker, x, y + 3);
            var hidden = SkillFoe(s, foe, Role.Worker, x - dir, y);
            fog = FirstMatchTwoSeats.FogOf(s, team); fog[y * w + hidden.x] = 1;
            hp = a.hp;
            CastPoolAt(s, h, 35, x, y, 280);
            int impact = hp - 14 + FirstMatchCombat.Armor(a.kind);
            foreach (var e in new[] { a, b, c, edge }) Equal(impact, e.hp, "kit_firepot: four visible victims including the blast edge");
            foreach (var e in new[] { fifth, outside, hidden }) Equal(hp, e.hp, "kit_firepot: skips overflow, out-of-radius and hidden enemies");
            foreach (var e in new[] { a, b, c, edge, fifth, outside, hidden }) e.order = "Stop";
            b.hp = 0;
            for (int i = 1; i <= 80; i++)
            {
                FirstMatchSimulation.Step(s);
                Equal(impact - 3 * System.Math.Min(i / 20, 3), a.hp, "kit_firepot: three one-second burn ticks");
                Equal(0, b.hp, "kit_firepot: a dead target takes no more burn damage");
            }
            s.tick = 1280;
            CastPoolAt(s, h, 35, x, y, 280);
            hp = a.hp; h.hp = 0;
            for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s);
            Equal(hp, a.hp, "kit_firepot: caster death ends its burn");

            s = PoolSkillMatch(team, 37, out h); x = h.x; y = h.y;
            a = SkillFoe(s, foe, Role.Blade, x + dir, y);
            a.order = "Stop";
            Equal("", FirstMatchSimulation.Issue(s, team, h.id, "Attack", 0, 0, a.id), "kit_pace: starting attack");
            CastPoolAt(s, h, 37, 0, 0, 240);
            Equal("Idle", h.order, "kit_pace: clears attack");
            Equal(24, SkillPace(s, h, 80), "kit_pace: 30 percent faster");
            Equal("", FirstMatchSimulation.Issue(s, team, h.id, "Move", x, y + 2, 0), "kit_pace: move order");
            RefusePoolCast(s, h, 37, x, y, FirstMatchHeroes.CastCooldown);
            FirstMatchSimulation.Step(s);
            Equal("Move", h.order, "kit_pace: keeps move order");
            Equal(0, s.missiles.list.Count, "kit_pace: no autoattack while moving");
            Equal("", FirstMatchSimulation.Issue(s, team, h.id, "Attack", 0, 0, a.id), "kit_pace: explicit attack resumes combat");
            FirstMatchSimulation.Step(s);
            True(s.missiles.list.Count > 0, "kit_pace: explicit attack fires");
            Equal(6, SkillPace(s, h, 20), "kit_pace: explicit attack keeps the speed boost");
            s.tick = 1080;
            Equal(0, SkillPace(s, h, 20), "kit_pace: speed expires");

            s = PoolSkillMatch(team, 38, out h); x = h.x + 3 * dir; y = h.y;
            a = SkillFoe(s, foe, Role.Worker, x, y);
            b = SkillFoe(s, foe, Role.Blade, x - dir, y + 1);
            ally = SkillFoe(s, team, Role.Blade, x - dir, y + 1);
            plain = SkillBlow(s, ally, a);
            RefusePoolCast(s, h, 38, x + dir, y, FirstMatchHeroes.CastRange);
            RefusePoolCast(s, h, 38, b.x, b.y, FirstMatchAbilities.NoTarget);
            CastPoolAt(s, h, 38, x, y, 320);
            Equal(FirstMatchCombat.Scaled(plain, 125), SkillBlow(s, ally, a), "kit_raider_mark: 25 percent");
            RefusePoolCast(s, h, 38, x, y, FirstMatchHeroes.CastCooldown);
            Equal(FirstMatchCombat.Scaled(plain, 125), SkillBlow(s, ally, a), "kit_raider_mark: a second cast cannot stack");
            s.tick += 120;
            Equal(plain, SkillBlow(s, ally, a), "kit_raider_mark: expires");
            s.tick += 200; a.hp = 0;
            string farm = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, foe), Role.Farm);
            var building = new MatchUnit { id = s.nextId++, team = foe, x = x, y = y, kind = farm, hp = 100, order = "Ready" };
            s.buildings.Add(building); FirstMatchTerrain.RecomputeFog(s);
            plain = SkillBlow(s, ally, building);
            CastPoolAt(s, h, 38, x, y, 320);
            Equal(FirstMatchCombat.Scaled(plain, 125), SkillBlow(s, ally, building), "kit_raider_mark: works on a building");
            h.hp = 0;
            Equal(plain, SkillBlow(s, ally, building), "kit_raider_mark: caster death ends the mark");

            s = PoolSkillMatch(team, 39, out h); x = h.x + 4 * dir; y = h.y;
            a = SkillFoe(s, foe, Role.Worker, x, y);
            RefusePoolCast(s, h, 39, x + dir, y, FirstMatchHeroes.CastRange);
            RefusePoolCast(s, h, 39, x - dir, y, FirstMatchAbilities.NoTarget);
            hp = a.hp;
            CastPoolAt(s, h, 39, x, y, 160);
            Equal(hp - 12 + FirstMatchCombat.Armor(a.kind), a.hp, "kit_dart: 12 power");
            Equal(-20, SkillPace(s, a, 40), "kit_dart: 50 percent slow");
            s.tick += 40;
            Equal(0, SkillPace(s, a, 40), "kit_dart: expires");
        }
        keys.Append(" kit_charge=1 kit_flare=1 kit_caltrops=1 kit_quarry=1 kit_firepot=1 kit_pace=1 kit_raider_mark=1 kit_dart=1");
    }

}
