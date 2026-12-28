using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using PracticeStep = AshAndIron.Game.FirstMatchGoal.PracticeStep;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyPracticeScenario(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        True(Array.IndexOf(FirstMatchMaps.Selectable, FirstMatchMaps.Practice) < 0, "practice is outside the lobby maps");
        var settings = FirstMatchSettings.Defaults();
        settings.map = FirstMatchMaps.Practice;
        True(FirstMatchSettings.Validate(settings, out _) != "", "ordinary settings reject the practice map");
        var normal = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }, settings);
        Equal(FirstMatchSettings.FirstLand, normal.settings.map, "a two-seat match cannot opt in via the normal start");
        True(FirstMatchSimulation.HeadquartersAlive(normal, 0), "the normal player has a headquarters");
        normal.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)).hp = 0;
        FirstMatchSimulation.Step(normal);
        True(normal.outcome.Length > 0 && normal.outcomeReason == "headquarters", "normal HQ loss is terminal");

        var s = FirstMatchSetup.StartPractice();
        True(s != null && FirstMatchTerrain.Of(s) != null, "practice map loads " + FirstMatchMaps.LastError);
        var workers = s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        Equal(3, workers.Count, "practice starts with three workers");
        var hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
        True(hero != null && FirstMatchRaces.RaceOf(s, 0) == MatchSetup.Human, "practice starts with a Human Vanguard");
        Equal(5, s.units.FindAll(u => u.team == 0).Count, "the hall, workers and hero are the entire player roster");
        var camp = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsHeadquarters(u));
        Equal(int.MaxValue, camp.fightUntil, "the practice camp never shoots (AI-480)");
        True(camp != null && FirstMatchRaces.RaceOf(s, 1) == MatchSetup.Orc, "the opponent is an Orc headquarters");
        int campHp = camp.hp;
        Equal(0, FirstMatchTerrain.Fog(s, camp.x, camp.y), "the camp is unexplored");
        True(FirstMatchSimulation.PopulationLimit(s, 0) - s.used[0] >= 5, "five Footmen fit without a Farm");
        True(s.bank[0] >= 5 * FirstMatchEconomy.FootmanGoldCost, "the starting bank alone pays for five Footmen");

        const int fiveMinutes = 5 * 60 * 20;
        for (int tick = 0; tick < fiveMinutes; tick++) FirstMatchSimulation.Step(s);
        Equal(fiveMinutes, s.tick, "practice advances for five minutes");
        Equal("", s.outcome, "practice stays open through five minutes");
        True(workers.TrueForAll(w => w.order == "Idle" && w.cargo == 0) && s.stats.gathered[0] == 0,
            "workers wait for an order");
        True(FirstMatchTwoSeats.Human1(s) && s.units.FindAll(u => u.team == 1).Count == 1 &&
            !s.buildings.Exists(b => b.team == 1) && camp.hp == campHp && camp.order == "Idle" &&
            s.stats.unitsTrained[1] == 0 && s.stats.unitsLost[0] == 0 && s.stats.buildingsLost[0] == 0,
            "seat 1 stays passive without a wave or player losses");

        FirstMatchSimulation.DepositFor(s, 0, 0, out int mineX, out int mineY);
        int mine = FirstMatchDeposits.Key(mineX, mineY) + 1;
        True(FirstMatchDeposits.Valid(s, 0, mine) && FirstMatchTerrain.Fog(s, mineX, mineY) == 2, "the mine is visible and usable");
        Equal("", FirstMatchSimulation.Issue(s, 0, workers[0].id, "Gather", 0, 0, mine), "a gather order is accepted");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, workers[1].id, FirstMatchRaces.Barracks, 11, 14, out _),
            "a worker can place a Barracks on the clear site");
        var barracks = s.buildings.Find(b => b.team == 0 && b.kind == FirstMatchRaces.Barracks);
        for (int i = 0; i < 500 && (s.stats.gathered[0] == 0 || barracks.order != "Ready"); i++) FirstMatchSimulation.Step(s);
        True(s.stats.gathered[0] > 0 && barracks.order == "Ready", "workers deliver gold and finish the Barracks");

        for (int i = 0; i < 5; i++)
            Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "a Footman can be queued");
        for (int i = 0; i < 600 && barracks.queued > 0; i++) FirstMatchSimulation.Step(s);
        var troops = s.units.FindAll(u => u.team == 0 && u.kind == FirstMatchRaces.Footman);
        Equal(5, troops.Count, "five Footmen arrive");
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, troops.ConvertAll(u => u.id).ToArray(),
            "Move", camp.x - 4, camp.y, out _), "troops can move to the camp approach");
        for (int i = 0; i < 400 && troops.Exists(u => u.x < camp.x - 7); i++) FirstMatchSimulation.Step(s);
        True(troops.TrueForAll(u => u.x >= camp.x - 7) && FirstMatchTerrain.Fog(s, camp.x, camp.y) == 2,
            "troops reach the approach and scout the camp");
        foreach (var troop in troops)
            Equal("", FirstMatchSimulation.Issue(s, 0, troop.id, "Attack", 0, 0, camp.id), "attack the scouted camp");
        for (int i = 0; i < 1000 && FirstMatchSimulation.HeadquartersAlive(s, 1); i++) FirstMatchSimulation.Step(s);
        True(!FirstMatchSimulation.HeadquartersAlive(s, 1) && s.outcome == "", "destroying the camp before using War Cry keeps practice open");

        var loss = FirstMatchSetup.StartPractice();
        int thinks = 0;
        loss.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)).hp = 0;
        FirstMatchSimulation.Step(loss, _ => thinks++);
        FirstMatchSimulation.Step(loss);
        True(thinks == 0 && loss.tick == 2 && loss.outcome == "" && !FirstMatchSimulation.HeadquartersAlive(loss, 0),
            "there is no thinking, and an early player HQ loss does not end practice");
        keys.Append(" PracticeScenarioHasNoWavesOrLoss=1");
    }

    static void PracticeGoalsFollowAppliedState(StringBuilder keys)
    {
        var s = FirstMatchSetup.StartPractice();
        var goal = new FirstMatchGoal.Practice(s);
        var worker = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        var builder = s.units.Find(u => u.id != worker.id && u.team == 0 && FirstMatchSimulation.IsWorker(u));
        var hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
        var camp = FirstMatchGoal.EnemyHall(s);
        int campX = camp.x, campY = camp.y;

        void Tick(bool placing = false)
        {
            FirstMatchSimulation.Step(s);
            goal.AfterTick(placing);
        }

        True(!FirstMatchGoal.Practice.Applies(FirstMatchSimulation.NewMatch(new MatchSetup())), "normal match has no lesson");
        Equal(PracticeStep.Gather, goal.Step, "first instruction");
        True(goal.VisibleCamp == null, "unscouted camp cannot be marked");
        True(FirstMatchSimulation.Issue(s, 0, camp.id, "Gather", 0, 0, 0) != "", "enemy gather tap is rejected");
        Tick();
        True(!goal.GatheringGold && goal.Step == PracticeStep.Gather, "rejected gather leaves the worker mark");
        Equal("", FirstMatchSimulation.Issue(s, 0, worker.id, "Gather", 0, 0, 0), "worker gather applied");
        Tick();
        True(goal.GatheringGold && goal.Step == PracticeStep.Gather, "accepted gather hides the mark while delivery is pending");
        for (int i = 0; i < 500 && goal.Step == PracticeStep.Gather; i++) Tick();
        Equal(PracticeStep.Build, goal.Step, "gold delivery advances the lesson");

        True(FirstMatchSimulation.TryBuild(s, 0, builder.id, FirstMatchRaces.Barracks, -1, -1, out _) != "", "illegal foundation is rejected");
        Tick(true);
        True(!goal.HasBarracks && goal.Step == PracticeStep.Build, "rejected placement leaves the ground mark");
        Equal("", FirstMatchSimulation.TryBuild(s, 0, builder.id, FirstMatchRaces.Barracks, 11, 14, out _), "legal foundation applied");
        Tick(true);
        True(goal.HasBarracks && goal.Step == PracticeStep.Build, "accepted foundation marks STOP BUILDING");
        var barracks = s.buildings.Find(b => b.kind == FirstMatchRaces.Barracks);
        for (int i = 0; i < 500 && barracks.order != "Ready"; i++) Tick(true);
        Equal("Ready", barracks.order, "Barracks finishes");
        Equal(PracticeStep.Build, goal.Step, "finished Barracks waits while placement is active");
        Tick();
        Equal(PracticeStep.Recruit, goal.Step, "leaving placement unlocks recruitment");

        True(FirstMatchTroops.Train(s, 0, worker.id, FirstMatchRaces.Footman, out _) != "", "bad producer cannot train");
        Tick();
        Equal(0, goal.FootmenCommitted, "rejected training never hides the row mark");
        for (int i = 0; i < 5; i++)
            Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "Footman queued");
        Tick();
        Equal(5, goal.FootmenCommitted, "five queued Footmen hide the mark");
        Equal(PracticeStep.Recruit, goal.Step, "queue does not complete recruitment");
        Equal("", FirstMatchTroops.CancelNewest(s, 0, barracks.id, out _), "cancel last Footman");
        Tick();
        Equal(4, goal.FootmenCommitted, "canceling restores the row mark");
        Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "replace the canceled Footman");
        for (int i = 0; i < 600 && goal.Step == PracticeStep.Recruit; i++) Tick();
        Equal(PracticeStep.WarCry, goal.Step, "five fielded Footmen advance the lesson");

        True(FirstMatchHeroes.TryCast(s, 0, worker.id, worker.x, worker.y, out _) != "", "non-hero tap cannot cast");
        Tick();
        Equal(PracticeStep.WarCry, goal.Step, "rejected cast leaves the War Cry lesson");
        Equal("", FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _), "War Cry applied");
        Tick();
        Equal(PracticeStep.Camp, goal.Step, "applied War Cry advances the lesson");
        True(goal.VisibleCamp == null, "camp lesson still hides an unscouted camp");
        Equal("", FirstMatchSimulation.Issue(s, 0, hero.id, "Move", campX - 4, campY, 0), "scout the approach");
        for (int i = 0; i < 400 && goal.VisibleCamp == null; i++) Tick();
        Equal(camp.id, goal.VisibleCamp?.id ?? -1, "current sight allows a camp mark");
        Equal("", FirstMatchSimulation.Issue(s, 0, hero.id, "Move", 10, 9, 0), "return from the approach");
        for (int i = 0; i < 400 && goal.VisibleCamp != null; i++) Tick();
        True(FirstMatchTerrain.Fog(s, campX, campY) == 1 && goal.VisibleCamp == null, "explored fog removes the camp mark");
        while (FirstMatchHeroes.WarCryActive(s, 0)) Tick();
        Equal(PracticeStep.Camp, goal.Step, "War Cry stays credited after expiry");

        var troops = s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.Footman);
        Equal("", FirstMatchSimulation.IssueGroup(s, 0, troops.ConvertAll(u => u.id).ToArray(),
            "Move", campX - 4, campY, out _), "army can reach the camp");
        for (int i = 0; i < 400 && goal.VisibleCamp == null; i++) Tick();
        foreach (var troop in troops)
            Equal("", FirstMatchSimulation.Issue(s, 0, troop.id, "Attack", 0, 0, camp.id), "attack the scouted camp");
        for (int i = 0; i < 1000 && !goal.Complete; i++) Tick();
        True(goal.Complete && s.outcome == "", "camp destruction completes the lesson without ending the match");

        s = FirstMatchSetup.StartPractice();
        goal = new FirstMatchGoal.Practice(s);
        worker = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        builder = s.units.Find(u => u.id != worker.id && u.team == 0 && FirstMatchSimulation.IsWorker(u));
        hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
        Equal("", FirstMatchSimulation.TryBuild(s, 0, builder.id, FirstMatchRaces.Barracks, 11, 14, out _), "build before gathering");
        Equal("", FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _), "cast before gathering");
        FirstMatchGoal.EnemyHall(s).hp = 0; // exercise an early camp death without repeating the attack route
        Tick();
        barracks = s.buildings.Find(b => b.kind == FirstMatchRaces.Barracks);
        for (int i = 0; i < 500 && barracks.order != "Ready"; i++) Tick();
        for (int i = 0; i < 5; i++)
            Equal("", FirstMatchTroops.Train(s, 0, barracks.id, FirstMatchRaces.Footman, out _), "train before gathering");
        for (int i = 0; i < 600 && barracks.queued > 0; i++) Tick();
        Equal(PracticeStep.Gather, goal.Step, "earliest unfinished milestone wins");
        True(!FirstMatchHeroes.WarCryActive(s, 0) && !FirstMatchSimulation.HeadquartersAlive(s, 1), "early cast expired and camp is gone");
        Equal("", FirstMatchSimulation.Issue(s, 0, worker.id, "Gather", 0, 0, 0), "gather last");
        for (int i = 0; i < 500 && !goal.Complete; i++) Tick();
        True(goal.Complete, "last gold delivery credits all early milestones");
        keys.Append(" PracticeGoalsFollowAppliedState=1");
    }

    // AI-107e: what the screen marks is what the tap does, through the runtime's own touch path.
    static void PracticeMarksWorkAsShown(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var s = FirstMatchSetup.StartPractice();
        var art = NewArt(out var camObject); var cam = camObject.GetComponent<UnityEngine.Camera>(); cam.orthographic = true; cam.transform.position = new UnityEngine.Vector3(0, 30, 0); // above the land, so a screen ray meets it
        var target = new UnityEngine.RenderTexture(UnityEngine.Screen.width, UnityEngine.Screen.height, 16); cam.targetTexture = target;
        var ground = new UnityEngine.GameObject("AI-107e ground"); var box = ground.AddComponent<UnityEngine.BoxCollider>();
        box.center = new UnityEngine.Vector3(18, -.5f, 11); box.size = new UnityEngine.Vector3(400, 1, 400);
        try
        {
            using (var p = new InputProbe(s))
            {
                p.Set("gameCamera", cam); p.Set("presentation", art); p.Set("touch", new FirstMatchTouch()); p.Set("desktopInput", false);
                p.Call("AdoptPractice");
                var frame = p.Get<System.Collections.Generic.List<TouchSample>>("touchFrame"); var placing = p.Get<FirstMatchPlacement>("placing");
                HudLayout Hud() => (HudLayout)p.Ret("Hud");
                void Look(float x, float z)
                {   // the middle of the screen on this ground cell
                    cam.orthographicSize = 9;
                    var hud = Hud(); // the land between the tall bars
                    var ray = cam.ScreenPointToRay(new UnityEngine.Vector3(UnityEngine.Screen.width * .5f, (hud.BottomPixels + UnityEngine.Screen.height - hud.TopPixels) * .5f));
                    cam.transform.position += new UnityEngine.Vector3(x, 0, z) - ray.GetPoint(-ray.origin.y / ray.direction.y);
                    UnityEngine.Physics.SyncTransforms();
                }
                UnityEngine.Rect Mark() { p.Call("RefreshCard"); return (UnityEngine.Rect)p.Ret("PracticeMark", Hud()); }
                string Words() { Mark(); return (string)p.Ret("PracticeWords"); }
                void Tick() { FirstMatchSimulation.Step(s); p.Call("PracticeAfterTick"); }
                void TapMark()
                {
                    var mark = Mark(); True(mark.width > 0, "practice_marks: there is a mark for '" + Words() + "'");
                    var at = Hud().ToPixels(mark).center;
                    frame.Clear(); frame.Add(new TouchSample { Id = 1, Phase = UnityEngine.TouchPhase.Began, Pos = at }); p.Call("TouchFrame");
                    frame.Clear(); frame.Add(new TouchSample { Id = 1, Phase = UnityEngine.TouchPhase.Ended, Pos = at }); p.Call("TouchFrame");
                    p.Get<System.Action>("pendingPlacementUpdate")?.Invoke(); p.Call("PlacementUpkeep");
                }
                var workers = s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
                var hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);

                Look(9, 11);
                Equal("", FirstMatchSimulation.Issue(s, 0, workers[0].id, "Gather", 0, 0, 0), "practice_marks: a worker mines");
                for (int i = 0; i < 500 && s.stats.gathered[0] == 0; i++) Tick();
                Tick();

                // Step 2, at the moment it starts: the marked press builds the Barracks.
                Look(11, 12);
                p.Select(workers[1].id); p.Call("OpenSheet", SheetKind.Build, -1); p.Call("BuildTileTap", FirstMatchRaces.Barracks); p.Call("BuildButtonTap");
                p.Set("sheetShut", -10f); p.Set("menuShut", -10f);
                True(placing.Active, "practice_marks: placing the Barracks");
                Equal("Press the mark, lift to build.", Words(), "practice_marks: the words while placing");
                TapMark();
                True(s.buildings.Exists(b => b.team == 0 && b.kind == FirstMatchRaces.Barracks), "practice_marks: the press on the mark is accepted: " + p.Get<string>("notice"));
                False(placing.Active, "practice_marks: the wood is spent, so placing ends");
                Equal(FirstMatchRaces.Barracks + " started.", p.Get<string>("notice"), "practice_marks: and says it has started");
                Tick();
                Equal("Your Barracks is being built.", Words(), "practice_marks: while it is built");
                var barracks = s.buildings.Find(b => b.kind == FirstMatchRaces.Barracks);
                var builder = s.units.Find(u => u.team == 0 && u.order == "Build");
                Equal("", FirstMatchSimulation.Issue(s, 0, builder.id, "Stop", 0, 0, 0), "practice_marks: the builder is stopped");
                Tick();
                Equal("Send a Peasant to the Barracks.", Words(), "practice_marks: an abandoned site is said");
                p.Select(builder.id); Look(barracks.x, barracks.y); TapMark();
                Tick();
                Equal("Your Barracks is being built.", Words(), "practice_marks: the mark sends the Peasant back: " + p.Get<string>("notice") + " screen=" + UnityEngine.Screen.width + "x" + UnityEngine.Screen.height);
                for (int i = 0; i < 600 && barracks.order != "Ready"; i++) Tick();
                Tick(); p.Call("Deselect"); p.Flush();

                // Step 3: the list closes after the fifth order.
                p.Call("OpenSheet", SheetKind.Recruit, -1);
                Equal("Train five Footmen.", Words(), "practice_marks: recruiting");
                p.Set("sheetShut", -10f);
                p.Call("Recruit", FirstMatchRaces.Footman, 5);
                Tick();
                True(p.Get<SheetKind>("sheet") == SheetKind.None, "practice_marks: the fifth order closes the list");
                Equal("Wait for your Footmen.", Words(), "practice_marks: and says to wait");
                p.Set("sheetShut", -10f); // batch time stands still, so the closing grace never ends by itself
                True(Mark().width == 0, "practice_marks: with no mark");
                for (int i = 0; i < 800 && s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.Footman).Count < 5; i++) Tick();
                Tick();

                // Step 4: a Footman on the hero's cell does not take the marked tap.
                Look(hero.x, hero.y);
                Equal("Use your hero's War Cry.", Words(), "practice_marks: the War Cry step");
                var footmen = s.units.FindAll(u => u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.Footman);
                foreach (var f in footmen) { f.order = "Idle"; f.x = hero.x; f.y = hero.y; f.targetX = f.x; f.targetY = f.y; }
                p.Call("Deselect"); p.Flush(); Look(hero.x, hero.y); p.Set("tapClock", 100f);
                TapMark();
                Equal(hero.id, p.Selected, "practice_marks: the marked hero is picked: " + p.Get<string>("notice"));
                False((bool)p.Ret("get_HoldHintEligible"), "practice_marks: no army-saving hint in practice");
                Equal("", FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _), "practice_marks: War Cry");
                Tick();

                // Step 5: one soldier selected sends the player back to the army.
                p.Select(footmen[0].id);
                Equal("Select your army.", Words(), "practice_marks: one soldier is not the army");
                True(Mark() == (UnityEngine.Rect)p.Ret("ArmyShortcutRect", Hud()), "practice_marks: ARMY is marked again");
                p.Call("SelectArmy"); p.Flush();
                Equal("Find and destroy the camp.", Words(), "practice_marks: the army is selected");
                True(Mark().width > 0, "practice_marks: and a road mark is shown");
                var camp = FirstMatchGoal.EnemyHall(s);
                cam.transform.position += new UnityEngine.Vector3(60, 0, 0); UnityEngine.Physics.SyncTransforms();
                var words = Words();
                True(words == "Tap the small map." || words == "Tap MAP.", "practice_marks: an army off the screen: " + words);
                True(camp != null, "practice_marks: the camp stands");
            }

            // Spending the Barracks' wood on something else leaves only the restart.
            var spent = FirstMatchSetup.StartPractice(); spent.bank[1] = 0;
            using (var p = new InputProbe(spent))
            {
                p.Set("gameCamera", cam); p.Set("presentation", art);
                p.Call("AdoptPractice"); spent.stats.gathered[0]++; p.Call("PracticeAfterTick"); p.Call("RefreshCard");
                var h = (HudLayout)p.Ret("Hud");
                True((UnityEngine.Rect)p.Ret("PracticeMark", h) == h.Menu, "practice_marks: no wood marks MENU");
                Equal("Not enough wood. Tap MENU to restart.", (string)p.Ret("PracticeWords"), "practice_marks: and says so");
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(ground); cam.targetTexture = null; DropArt(art, camObject); UnityEngine.Object.DestroyImmediate(target);
        }
        keys.Append(" PracticeMarksWorkAsShown=1");
    }
}
