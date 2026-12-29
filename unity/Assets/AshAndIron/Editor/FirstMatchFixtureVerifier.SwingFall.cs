using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-499 swing_fall: weapons swing and soldiers fall. Drawing only.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifySwingFall(System.Text.StringBuilder keys)
    {
        True(FirstMatchCombatFx.FallTilt(0f, 1f) == 0f && FirstMatchCombatFx.FallTilt(1f, 1f) == -FirstMatchCombatFx.TipDegrees && FirstMatchCombatFx.FallTilt(1f, -1f) == FirstMatchCombatFx.TipDegrees && FirstMatchCombatFx.FallTilt(1f, 0f) == 0f, "swing_fall: the body tips away from the blow");
        True(FirstMatchCombatFx.FallMarkAlpha(0f) == 1f && FirstMatchCombatFx.FallMarkAlpha(FirstMatchCombatFx.FallMarkHold + FirstMatchCombatFx.FallMarkFade) == 0f, "swing_fall: the mark holds, then fades");
        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            FirstMatchAtlasArt.Force(true);
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s);
            var mine = new List<MatchUnit>(); var theirs = new List<MatchUnit>();
            MatchUnit Put(int team, int x, int y) { var u = new MatchUnit { id = s.nextId++, team = team, kind = FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, Role.Blade), x = x, y = y, targetX = x, targetY = y, hp = 5000, order = "Idle" }; s.units.Add(u); return u; }
            for (var i = 0; i < 14; i++) { mine.Add(Put(0, hall.x - 7 + i, hall.y - 6)); theirs.Add(Put(1, hall.x - 7 + i, hall.y - 5)); }
            using (var stage = new TouchStage(s))
            {
                var art = stage.P.Get<AshAndIronPresentation>("presentation"); var fx = art.CombatFx;
                stage.Frame(hall, 17.3f); art.ObserveCombat(s);
                var now = FirstMatchCombatFx.Clock(Time.unscaledTime);
                FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s);
                var rules = JsonUtility.ToJson(s);
                Equal(FirstMatchCombatFx.ArcSlots, fx.ActiveArcs, "swing_fall: 28 blows at once stay within the arc pool");
                fx.Update(now); Equal(0, fx.ShownArcs, "swing_fall: no arc before the blow lands");
                fx.Update(now + FirstMatchCombatFx.ContactSeconds + .05f); Equal(FirstMatchCombatFx.ArcSlots, fx.ShownArcs, "swing_fall: the arc starts with the hit");
                fx.Update(now + FirstMatchCombatFx.ContactSeconds + FirstMatchCombatFx.ArcSeconds + .1f); Equal(0, fx.ActiveArcs, "swing_fall: and is short");
                Equal(rules, JsonUtility.ToJson(s), "swing_fall: drawing writes nothing into the match");

                void Kill(MatchUnit u) { u.hp = 0; s.units.Remove(u); }
                for (var i = 0; i < 13; i++) { Kill(mine[i]); Kill(theirs[i]); }
                s.tick++; var at = FirstMatchCombatFx.Clock(Time.unscaledTime); art.ObserveCombat(s);
                Equal(FirstMatchCombatFx.FallMarks, fx.ActiveFallMarks, "swing_fall: 26 deaths stay within the mark pool");
                fx.Update(at + .5f); Equal(FirstMatchCombatFx.FallMarks, fx.ShownFallMarks, "swing_fall: the marks show");

                System.Array.Clear(s.humanVisibility, 0, s.humanVisibility.Length);
                fx.Update(at + .6f); var shown = fx.ShownFallMarks;
                True(shown > 0 && shown <= 13, "swing_fall: enemy marks hide when their land goes dark, own stay, " + shown);
                fx.Update(at + FirstMatchCombatFx.FallMarkHold + FirstMatchCombatFx.FallMarkFade + .1f); Equal(0, fx.ActiveFallMarks, "swing_fall: and are gone");
                var ghosts = fx.ActiveGhosts; Kill(theirs[13]); s.tick++; art.ObserveCombat(s);
                Equal(0, fx.ActiveFallMarks, "swing_fall: no mark for a death in unseen land");
                Equal(ghosts, fx.ActiveGhosts, "swing_fall: and no body");

                FirstMatchCombatFx.ReducedMotion = true;
                var a = Put(0, hall.x, hall.y - 6); var b = Put(1, hall.x, hall.y - 5);
                s.tick++; art.ObserveCombat(s);
                FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s);
                Equal(0, fx.ActiveArcs, "swing_fall: calm effects draw no arc");
                FirstMatchCombatFx.ReducedMotion = false;

                for (var i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink);
                art.ObserveCombat(s); // a jump in ticks: baseline again
                for (var i = 0; i < 40 && fx.ActiveArcs == 0; i++) { FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s); }
                Kill(b); s.tick++; art.ObserveCombat(s);
                True(fx.ActiveArcs > 0 && fx.ActiveFallMarks == 1, "swing_fall: fighting again, " + fx.ActiveArcs + " " + fx.ActiveFallMarks);
                fx.Reset();
                True(fx.ActiveArcs == 0 && fx.ActiveFallMarks == 0 && fx.ShownFallMarks == 0 && fx.ActiveGhosts == 0, "swing_fall: a rematch starts clean");
            }
        }
        finally { FirstMatchCombatFx.ReducedMotion = false; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" swing_fall=1");
    }
}
