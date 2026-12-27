using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-476 hits: blows that are seen. Drawing only.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHits(System.Text.StringBuilder keys)
    {
        // Phases: drawn back before the blow, at the target at contact, held, home. A blow that never comes unwinds.
        True(FirstMatchFightRead.Windup(FirstMatchFightRead.WindSeconds) == 0f && FirstMatchFightRead.Windup(0f) == 1f && FirstMatchFightRead.Windup(-FirstMatchFightRead.UnwindSeconds) == 0f, "hits: the wind-up comes and goes");
        const float Reach = .5f;
        True(Mathf.Abs(FirstMatchFightRead.Strike(0f, Reach, true) + FirstMatchFightRead.WindBack) < .001f && FirstMatchFightRead.Strike(0f, Reach, false) == 0f, "hits: the step starts where the wind-up left the body");
        True(Mathf.Abs(FirstMatchFightRead.Strike(FirstMatchCombatFx.ContactSeconds, Reach, true) - Reach) < .001f && FirstMatchFightRead.Strike(FirstMatchCombatFx.LungeHold, Reach, true) == Reach && FirstMatchFightRead.Strike(FirstMatchCombatFx.StrikeSeconds, Reach, true) == 0f, "hits: at the target, held, home");
        True(FirstMatchFightRead.RecoilFrom(1.05f, 1f) > 1f + FirstMatchCombatFx.LungeHold && FirstMatchFightRead.RecoilFrom(3f, 1f) == 3f && FirstMatchFightRead.RecoilFrom(1f, -99f) == 1f, "hits: a trade of blows is thrown back after its own blow");
        True(FirstMatchFightRead.Calm(0f) == 1f && FirstMatchFightRead.Calm(1f) == FirstMatchFightRead.CrowdMotion && FirstMatchFightRead.CrowdMotion < 1f, "hits: calmer in a crowd");
        True(FirstMatchCombatFx.SignOf("war-cry") != FirstMatchCombatFx.SignOf("shield-wall") && FirstMatchCombatFx.SignOf("arrow-storm") == FirstMatchCombatFx.SignOf("moonshot"), "hits: the sign tells the kind of skill");

        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            FirstMatchAtlasArt.Force(true);
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s);
            MatchUnit Put(int team, string kind, int x, int y) { var u = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, hp = 5000, order = "Idle" }; s.units.Add(u); return u; }
            var mine = Put(0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), hall.x, hall.y - 5);
            var theirs = Put(1, FirstMatchRaces.Kind(MatchSetup.Orc, Role.Blade), hall.x + 1, hall.y - 5);
            var hero = Put(0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Vanguard), hall.x - 6, hall.y - 6);
            using (var stage = new TouchStage(s))
            {
                var art = stage.P.Get<AshAndIronPresentation>("presentation"); var fx = art.CombatFx;
                stage.Frame(hall, 17.3f); art.ObserveCombat(s);
                var now = FirstMatchCombatFx.Clock(Time.unscaledTime);
                FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s); // both strike on this tick
                var rules = JsonUtility.ToJson(s);
                var blow = fx.Pose(mine.id, now + FirstMatchCombatFx.ContactSeconds, true);
                True(blow.dx > .3f && blow.tilt < -8f, "hits: into the blow, leaning, dx " + blow.dx + " tilt " + blow.tilt);
                var thrown = fx.Pose(mine.id, now + .24f, true);
                True(thrown.dx < -.1f && thrown.tilt > 4f, "hits: then thrown back past home, dx " + thrown.dx);
                var crowd = fx.Pose(mine.id, now + FirstMatchCombatFx.ContactSeconds, true, 1f);
                True(Mathf.Abs(crowd.dx - blow.dx * FirstMatchFightRead.CrowdMotion) < .01f, "hits: half as far in a crowd");
                var ready = now + mine.cooldown * FirstMatchCombatFx.TickSeconds;
                var drawnBack = fx.Pose(mine.id, ready - .01f, true);
                True(mine.cooldown > 6 && drawnBack.dx < -.15f && drawnBack.tilt > 4f, "hits: drawn back before the next blow, dx " + drawnBack.dx);
                FirstMatchCombatFx.ReducedMotion = true;
                var still = fx.Pose(mine.id, now + FirstMatchCombatFx.ContactSeconds, true); var stillBack = fx.Pose(mine.id, ready - .01f, true);
                FirstMatchCombatFx.ReducedMotion = false;
                True(still.dx == 0f && still.dz == 0f && still.tilt == 0f && still.flash > 0f && stillBack.dx == 0f && stillBack.tilt == 0f, "hits: reduced motion keeps the flash only");
                stage.Frame(hall, 17.3f);
                Equal(rules, JsonUtility.ToJson(s), "hits: drawing writes nothing into the match");

                // The flash leaves the seat's parts their colour (shader) and is weaker in a crowd.
                var sprite = ViewSprite(stage, theirs.id);
                True(sprite.sharedMaterial.shader.name == "AshAndIron/TeamSprite" && FirstMatchAtlasArt.CrowdFlash < FirstMatchAtlasArt.FlashWhite, "hits: a weaker crowd flash");

                // A hero's skill: its sign on the ground and over the hero, and its name; also with reduced motion.
                s.heroes ??= new MatchHeroes(); s.tick++;
                s.heroes.cry = new[] { s.tick + FirstMatchHeroes.WarCryTicks, 0 }; s.heroes.ready = new[] { s.tick + FirstMatchHeroes.WarCryCooldown, 0 };
                art.ObserveCombat(s);
                True(fx.ActiveCastSigns == 2 && fx.CastName == "War Cry" && fx.CastUnit == hero.id && !fx.CastEnemy, "hits: the skill is named, " + fx.CastName + " " + fx.ActiveCastSigns);
                fx.Update(now + FirstMatchCombatFx.CastSeconds + 1f); Equal(0, fx.ActiveCastSigns, "hits: and the sign is gone");

                // A fallen body is thrown off the blow.
                theirs.hp = 0; s.units.Remove(theirs); s.tick++;
                var at = FirstMatchCombatFx.Clock(Time.unscaledTime); art.ObserveCombat(s);
                Equal(1, fx.ActiveGhosts, "hits: the body");
            }
        }
        finally { FirstMatchCombatFx.ReducedMotion = false; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" hits=1");
    }
}
