using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-514 result_hero: the online result's buttons stay put under a second tap, a departure is told under the headline, the own
// hero's death is said once with the way back, the place of a vanished skill button gives no order, and a rematch names a new colour.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyResultAndHero(System.Text.StringBuilder keys)
    {
        ResultButtonsStayPut(); FallenHeroIsSaid(); VanishedSkillButtons();
        keys.Append(" result_hero=1");
    }

    static void ResultButtonsStayPut()
    {
        foreach (var size in new[] { (320f, 568f), (360f, 640f), (412f, 915f) })
            foreach (float ratio in new[] { 1f, 2f })
            {
                float w = size.Item1 * ratio, high = size.Item2 * ratio; var tag = "result_hero " + size.Item1 + "x" + size.Item2 + " @" + ratio + ": ";
                var h = FirstMatchHud.Compute(w, high, new Rect(0, 0, w, high), ratio);
                var solo = FirstMatchResultScreen.Compute(h, false, default, true, 3, true, true);
                foreach (var b in new[] { solo.PlayAgain, solo.Menu, solo.Easier })
                    True(b.height * h.Scale / ratio >= 47.99f && b.width * h.Scale / ratio >= 47.99f, tag + "the offline buttons are 48 CSS px (" + b + ")");
                var ready = FirstMatchResultScreen.Compute(h, true, RematchStatus.Ready);
                foreach (RematchStatus status in System.Enum.GetValues(typeof(RematchStatus)))
                {
                    var l = FirstMatchResultScreen.Compute(h, true, status);
                    Equal(ready.Menu, l.Menu, tag + "BACK TO MENU never moves (" + status + ")");
                    Equal(l.Rows.Length, ready.Rows.Length, tag + "nor does the table come and go (" + status + ")");
                    foreach (var b in new[] { l.Rematch, l.RematchDead, l.CancelRematch, l.Menu })
                        if (b.height > 0) True(b.height * h.Scale / ratio >= 47.99f && b.width * h.Scale / ratio >= 47.99f && b.xMin >= 0 && b.xMax <= h.Width && b.yMax <= h.Height - h.InsetB, tag + "48 CSS px on the screen (" + status + " " + b + ")");
                    False(l.Menu.Overlaps(ready.Rematch) || l.CancelRematch.Overlaps(ready.Rematch), tag + "no button takes REMATCH's place (" + status + ")");
                }
                var waiting = FirstMatchResultScreen.Compute(h, true, RematchStatus.Waiting);
                Equal(ready.Rematch, waiting.RematchDead, tag + "that place turns into the dead waiting button");
                True(waiting.Rematch.height == 0 && waiting.CancelRematch.height > 0, tag + "with CANCEL elsewhere");
                True(ready.Rows.Length == 0 || ready.Rematch.yMin >= ready.Rows[7].yMax, tag + "under the table");
            }
        var s = BuildArena(500, 500); s.outcome = "Victory"; s.outcomeReason = "opponent_left";
        True(FirstMatchResultScreen.Detail(s, true).EndsWith("\nYour opponent left the match."), "result_hero: a departure has its reason line");
        False(System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchFlow.cs").Contains("detail.Substring"), "result_hero: and the result page shows it");
    }

    static MatchUnit FallingHero(MatchState s, int id, int team) => FirstMatchSimulation.Add(s, id, team, team == 0 ? FirstMatchRaces.AldrenTheWarden : FirstMatchRaces.GorakIronhand, 10 + team, 10, 403);

    static void FallenHeroIsSaid()
    {
        var s = BuildArena(500, 500); var watch = new HeroLossWatch();
        var mine = FallingHero(s, 900, 0); var theirs = FallingHero(s, 901, 1);
        s.tick = 100; Equal("", watch.Observe(s), "result_hero: a living hero says nothing");
        theirs.hp = 0; s.tick = 120; Equal("", watch.Observe(s), "result_hero: nor the enemy's");
        s.tick = 140; Equal("", watch.Observe(s), "result_hero: still not the enemy's");
        mine.hp = 0; s.tick = 150; Equal("", watch.Observe(s), "result_hero: a death first has to stay");
        s.units.Remove(mine); s.tick = 150 + HeroLossWatch.ConfirmTicks;
        var hall = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Headquarters);
        Equal("Aldren has fallen. Recruit again at the " + hall + " for 460 gold, 80 wood.", watch.Observe(s), "result_hero: the fallen hero and the way back");
        s.tick += 100; Equal("", watch.Observe(s), "result_hero: once per death");

        var low = BuildArena(500, 500); low.settings.progression = true; low.progression = FirstMatchProgression.Start(low); low.progression.hall[0] = 1;
        var message = HeroLossWatch.Message(low, FirstMatchRaces.AldrenTheWarden);
        Equal("Aldren has fallen. Recruiting again needs " + hall + " level 3 and 460 gold, 80 wood.", message, "result_hero: below level 3 the level is named");
        var head = low.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        FirstMatchTroops.Train(low, 0, head.id, FirstMatchRaces.AldrenTheWarden, out var why); Equal(FirstMatchTroops.TrainTier, why, "result_hero: as the rules have it");

        var gone = BuildArena(500, 500); gone.tick = 500; Equal("", watch.Observe(gone), "result_hero: a loaded match without its hero says nothing");
        gone.tick = 600; Equal("", watch.Observe(gone), "result_hero: not later either");
        var back = FallingHero(gone, 900, 0); gone.tick = 610; watch.Observe(gone); watch.Reset(); gone.units.Remove(back); gone.tick = 700;
        Equal("", watch.Observe(gone), "result_hero: after a rejoin an old death is not news");
        gone.tick = 800; Equal("", watch.Observe(gone), "result_hero: not later either");
        back = FallingHero(gone, 902, 0); gone.tick = 810; watch.Observe(gone); watch.Silence(new[] { 902 }); gone.units.Remove(back); gone.tick = 820; watch.Observe(gone); gone.tick = 840;
        Equal("", watch.Observe(gone), "result_hero: a dismissed hero has not fallen");
        back = FallingHero(gone, 903, 0); gone.tick = 850; watch.Observe(gone); gone.units.Remove(back);
        FirstMatchFerry.Ensure(gone); gone.ferry.cargo.Add(back); gone.ferry.ship.Add(1); gone.tick = 860; watch.Observe(gone); gone.tick = 900;
        Equal("", watch.Observe(gone), "result_hero: aboard a Transport is not fallen");
    }

    static void VanishedSkillButtons()
    {
        using (var p = new InputProbe(BuildArena(500, 500)))
        {
            var shown = p.Get<Rect[]>("skillShown"); shown[0] = new Rect(100, 200, 90, 90); shown[1] = new Rect(200, 200, 90, 90); p.Set("skillShownCount", 2);
            var spot = shown[1].center;
            False((bool)p.Ret("VanishedSkillHit", spot, 10f), "result_hero: a button on the screen is not a vanished one");
            p.Call("WatchSkillButtons", 10f); // no hero selected: the strip is gone
            True((bool)p.Ret("VanishedSkillHit", spot, 10.3f), "result_hero: the tap right after is swallowed");
            False((bool)p.Ret("VanishedSkillHit", new Vector2(600, 600), 10.3f), "result_hero: only where a button was");
            False((bool)p.Ret("VanishedSkillHit", spot, 10.6f), "result_hero: and only for half a second");
        }
        var run = System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        Equal(2, System.Text.RegularExpressions.Regex.Matches(run, @"IsHud\(point\)\|\|VanishedSkillHit\(point,Time\.unscaledTime\)\)return;").Count, "result_hero: taps and right clicks both ask");
        Equal("You are red this time. ", FirstMatchRuntime.ColourText(0, 1, 1), "result_hero: a rematch in another colour says so");
        Equal("", FirstMatchRuntime.ColourText(1, 1, 2), "result_hero: the same colour says nothing");
        Equal("", FirstMatchRuntime.ColourText(0, 1, 0), "result_hero: nor does a first match");
    }
}
