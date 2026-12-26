using System.Collections.Generic;
using System.Globalization;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-455 fight_read: a fight the player can follow. Drawing only.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyFightRead(System.Text.StringBuilder keys)
    {
        // Timing: the strike holds at the target, the struck unit goes back once, a fallen one is seen before it fades.
        True(FirstMatchCombatFx.Lunge(FirstMatchCombatFx.LungeHold) == 1f && FirstMatchCombatFx.Lunge(.2f) > 0f && FirstMatchCombatFx.Lunge(FirstMatchCombatFx.StrikeSeconds) == 0f, "fight_read: the strike holds and returns");
        True(FirstMatchFightRead.Recoil(0f) == 0f && FirstMatchFightRead.Recoil(.05f) > .15f && FirstMatchFightRead.Recoil(FirstMatchFightRead.RecoilSeconds) == 0f, "fight_read: one knock back and home");
        for (var t = 0f; t < FirstMatchFightRead.RecoilSeconds; t += .01f) True(FirstMatchFightRead.Recoil(t) >= 0f, "fight_read: the recoil never swings forward");
        True(FirstMatchFightRead.GhostAlpha(FirstMatchFightRead.GhostHold) == 1f && FirstMatchFightRead.GhostAlpha(FirstMatchFightRead.GhostHold + FirstMatchFightRead.GhostFade + .001f) == 0f, "fight_read: a fallen unit holds, then fades");
        // Numbers: fewer while many fight, the own side still wins a place.
        var hud = new FirstMatchCombatHud { Limit = FirstMatchFightRead.CrowdNumbers };
        var hits = new List<ViewEvent>();
        for (var i = 0; i < 7; i++) hits.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, Seat = i < 4 ? 1 : 0, Id = 100 + i, X = 10 + i, Y = 10, Amount = 10 });
        hud.Ingest(hits, 0f, null);
        True(hud.ActiveNumbers(.01f) == FirstMatchFightRead.CrowdNumbers && System.Array.FindAll(hud.Numbers, n => n.End > .01f && n.Own).Length == 2, "fight_read: two numbers in a crowd, the own side first");
        hud.Reset(); hud.Ingest(hits, 0f, null); Equal(FirstMatchCombatHud.Cap, hud.ActiveNumbers(.01f), "fight_read: four numbers before the crowd");
        hud.Limit = FirstMatchFightRead.CrowdNumbers; hud.Ingest(new List<ViewEvent>(), .02f, null);
        Equal(FirstMatchFightRead.CrowdNumbers, hud.ActiveNumbers(.03f), "fight_read: a forming crowd trims them");
        hud.Reset(); Equal(FirstMatchCombatHud.Cap, hud.Limit, "fight_read: a new match starts with all numbers");
        VerifyFightDrawing();
        keys.Append(" fight_read=1");
    }

    // The painted pose and materials, in a drawn frame.
    static void VerifyFightDrawing()
    {
        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            FirstMatchAtlasArt.Force(true);
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s);
            MatchUnit Put(int team, int x) { var kind = FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, Role.Blade); var u = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = hall.y - 5, targetX = x, targetY = hall.y - 5, hp = 500, order = "Idle" }; s.units.Add(u); return u; }
            var mine = Put(0, hall.x); var theirs = Put(1, hall.x + 1);
            theirs.cooldown = 100; // it only takes the blow: its own lunge would hide the knock back
            using (var stage = new TouchStage(s))
            {
                var art = stage.P.Get<AshAndIronPresentation>("presentation");
                stage.Frame(hall, 17.3f); art.ObserveCombat(s);
                True(ViewSprite(stage, mine.id).sharedMaterial.GetFloat("_Paint") == 1f, "fight_read: the own side keeps its full colour");
                var foe = ViewSprite(stage, theirs.id).sharedMaterial;
                True(foe.GetFloat("_Paint") == FirstMatchFightRead.EnemyPaint && foe.GetFloat("_Flash") == 0f, "fight_read: an enemy keeps most of its own colours, " + foe.name);
                stage.Frame(hall, 17.3f); Equal(foe, ViewSprite(stage, theirs.id).sharedMaterial, "fight_read: the muted material is made once");
                var now = FirstMatchCombatFx.Clock(Time.unscaledTime);
                FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s);
                var strike = art.CombatFx.Pose(mine.id, now + FirstMatchCombatFx.ContactSeconds, true);
                True(strike.dx > .3f && strike.sx == 1f, "fight_read: the painted soldier goes at its target, dx " + strike.dx);
                True(art.CombatFx.Pose(theirs.id, now + FirstMatchCombatFx.ContactSeconds + .05f, true).dx > .1f, "fight_read: the struck one is knocked back");
                False(art.CombatFx.Crowded, "fight_read: two fighters are no crowd");
                theirs.hp = 0; s.units.Remove(theirs); s.tick++; art.ObserveCombat(s);
                Equal(1, art.CombatFx.ActiveGhosts, "fight_read: a painted death leaves a body");
                art.CombatFx.Update(now + FirstMatchFightRead.GhostHold + .5f); Equal(1, art.CombatFx.ActiveGhosts, "fight_read: the body lies past the old 950 ms");
                art.CombatFx.Update(now + FirstMatchFightRead.GhostHold + FirstMatchFightRead.GhostFade + .2f); Equal(0, art.CombatFx.ActiveGhosts, "fight_read: and is gone");
            }
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
    }

    // Quick entry, editor timing of one drawn frame with 40 and 100 fighting units (not part of the fixture run).
    public static void RunFightCost()
    {
        var was = FirstMatchAtlasArt.Forced; FirstMatchAtlasArt.Force(true);
        try { foreach (var units in new[] { 40, 100 }) for (var run = 0; run < 2; run++) FightCost(units, run); }
        finally { FirstMatchMotion.FixedFrame = 0f; FirstMatchAtlasArt.Force(was); }
        Debug.Log("AI455_COST_SUCCEEDED");
    }

    static void FightCost(int count, int run)
    {
        const float Frame = 1f / 60f;
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
        s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
        var hall = ArtHall(s);
        var rows = count / 8;
        for (var i = 0; i < count; i++)
        {
            int team = i % 2, n = i / 2, x = team == 0 ? hall.x + 6 - n % 4 : hall.x + 8 + n % 4, y = hall.y - rows / 2 + n / 4;
            var kind = FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, n % 4 == 3 ? Role.Ranged : Role.Blade);
            var u = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, order = "Idle", hp = 100000 };
            s.units.Add(u);
        }
        using (var stage = new TouchStage(s))
        {
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            var centre = new MatchUnit { x = hall.x + 7, y = hall.y };
            FirstMatchMotion.FixedFrame = Frame;
            var draw = new System.Diagnostics.Stopwatch(); long heap = 0; var frames = 0;
            for (var tick = 1; tick <= 400; tick++)
            {
                FirstMatchSimulation.Step(s, NoThink);
                var measured = tick > 100;
                if (tick == 101) { System.GC.Collect(); heap = System.GC.GetTotalMemory(false); }
                if (measured) draw.Start();
                art.ObserveCombat(s);
                for (var k = 0; k < 3; k++)
                {
                    stage.P.Set("accumulator", k * Frame); stage.Frame(centre, 17.3f); art.UpdateTransient();
                    if (measured) frames++;
                }
                if (measured) draw.Stop();
            }
            var fighting = s.units.FindAll(u => u.hp > 0 && u.cooldown > 0).Count;
            var c = CultureInfo.InvariantCulture;
            Debug.Log("AI455_COST units=" + count + " run=" + run + " on_cooldown_at_end=" + fighting + " frames=" + frames + " ms_per_frame=" + (draw.Elapsed.TotalMilliseconds / frames).ToString("0.000", c)
                + " heap_delta_kb=" + ((System.GC.GetTotalMemory(false) - heap) / 1024));
            FirstMatchMotion.FixedFrame = 0f;
        }
    }
}
