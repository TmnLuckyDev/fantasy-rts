using System.Collections.Generic;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using AshAndIron.QuantumSim.View;
using AshAndIron.QuantumSpike.Editor;
using Photon.Deterministic;
using Quantum;
using UnityEngine;

// AI-270: online_menu. The surrender scripts give the same result on the same tick offline and in the Quantum world, seen from both seats. A real FirstMatchRuntime
// adopts a stub room over a FrameEmulator: with the MENU open the opponent plays on and nothing pauses, SURRENDER needs its confirmation and then ends the match
// through the real command sink. A lost connection is no result, an opponent who left is a win, First Land is not offered online, and the menu fits the screen.
public static partial class FirstMatchFixtureVerifier
{
    // AI-270: the quick entry for this card alone (Unity -executeMethod FirstMatchFixtureVerifier.RunOnlineMenu).
    public static void RunOnlineMenu() { var k = new System.Text.StringBuilder(); VerifyOnlineMenu(k); Debug.Log("ONLINE_MENU_OK" + k); }

    private static void VerifyOnlineMenu(System.Text.StringBuilder keys)
    {
        int checks = 0;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // no pin lines from the runtime; a failed check still throws
        try
        {
            checks += SurrenderParity("p1-outcome-surrender", "Victory", "surrender", 21);
            checks += SurrenderParity("p1-outcome-surrender-both", "Draw", "surrender", 21);
            checks += SurrenderParity("p1-outcome-surrender-hall-winner", "Draw", "surrender", 320);
            checks += SurrenderParity("p1-outcome-surrender-hall-loser", "Victory", "headquarters", 320);
            for (int seat = 0; seat < 2; seat++) OnlineMenuRun(seat);
            OnlineEnds();
            OnlineMenuGeometry();
            OnlineHeaderGeometry(); // AI-482
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        Debug.Log("ONLINE_MENU ticks=" + checks);
        keys.Append(" online_menu=1");
    }

    private static int SurrenderParity(string name, string outcome, string reason, int endTick)
    {
        var script = SimScript.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../QuantumSim/Parity/" + name + ".replay")));
        var rules = FirstMatchSettings.Defaults();
        rules.map = script.Map; rules.populationCap = script.PopulationCap; rules.starting = script.Starting; rules.stock = script.Stock; rules.workers = script.Workers; rules.progression = script.Progression;
        var oracle = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = script.PlayerRace, opponentRace = script.OpponentRace, difficulty = script.Difficulty, computerSeat1 = false }, rules);
        foreach (var sp in script.Spawns) { var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(oracle, sp.Seat), (Role)System.Enum.Parse(typeof(Role), WorldSim.RoleNames[sp.Role])); FirstMatchSimulation.Add(oracle, oracle.nextId++, sp.Seat, kind, sp.X, sp.Y, FirstMatchRaces.SpawnHp(kind)); }
        using var emulator = WorldParity.Make(script);
        var views = new[] { new QuantumMatchView { LocalSeat = 0 }, new QuantumMatchView { LocalSeat = 1 } };
        var seen = new[] { new RoomMatchView(views[0], 0, () => false), new RoomMatchView(views[1], 1, () => false) };
        for (int t = 0; t < script.Ticks; t++)
        {
            foreach (var row in script.Rows)
            {
                if (row.Tick != t) continue;
                var o = row.Order;
                FirstMatchCommands.Apply(oracle, new MatchCommand(row.Seat, t, (MatchCommandKind)o.Kind, o.Ids, o.X, o.Y, o.Target, o.Extra, o.X2, o.Y2));
                emulator.AddCommand(row.Seat, OrderCommand.Of(o));
            }
            FirstMatchSimulation.Step(oracle, _ => { }); emulator.Step();
            var frame = emulator.Frame;
            var tag = "online_menu " + name + " tick " + (t + 1) + ": ";
            for (int seat = 0; seat < 2; seat++)
            {
                views[seat].Update(frame, frame, 0f);
                var want = oracle.outcome.Length == 0 ? ViewOutcome.None : oracle.outcome == "Draw" ? ViewOutcome.Draw : (oracle.outcome == "Victory") == (seat == 0) ? ViewOutcome.Victory : ViewOutcome.Defeat;
                Equal(want, seen[seat].Outcome, tag + "seat " + seat + " outcome"); Equal(oracle.outcomeReason, seen[seat].OutcomeReason, tag + "seat " + seat + " reason");
            }
            Equal(oracle.outcome.Length > 0, t + 1 >= endTick, tag + "the match ends on tick " + endTick);
        }
        Equal(outcome, oracle.outcome, "online_menu " + name + " result"); Equal(reason, oracle.outcomeReason, "online_menu " + name + " reason");
        return script.Ticks;
    }

    private static void OnlineMenuRun(int seat)
    {
        var script = SimScript.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../QuantumSim/Parity/p1-outcome-surrender.replay")));
        using var emulator = WorldParity.Make(script);
        var view = new QuantumMatchView { LocalSeat = seat };
        var sink = new QuantumCommandSink(seat, c => { emulator.AddCommand(seat, (OrderCommand)c); return DeterministicCommandSendResult.Success; });
        var room = new FogRoom { Seat = seat, Seen = new RoomMatchView(view, seat, () => false), Orders = sink };
        var mine = new MatchSetup { playerRace = seat == 0 ? "human" : "orc", opponentRace = seat == 0 ? "orc" : "human", difficulty = "normal" };
        var cameraObject = new GameObject("online_menu camera"); var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true; cameraObject.transform.rotation = Quaternion.Euler(68, 0, 0);
        InputProbe probe = null;
        try
        {
            var presentation = new AshAndIronPresentation(camera, new Dictionary<string, Material>()); presentation.BuildWorld(script.Map);
            var shadow = FirstMatchSimulation.NewMatch(mine, FirstMatchSettings.Defaults());
            probe = new InputProbe(shadow); probe.Set("gameCamera", camera); probe.Set("presentation", presentation);
            True((bool)probe.Ret("AdoptRoom", room), "online_menu: the room is adopted");
            var tag = "online_menu seat " + seat + ": ";
            void Frame(int steps) { for (int i = 0; i < steps; i++) { sink.Flush(); emulator.Step(); var f = emulator.Frame; view.Update(f, f, 0f); probe.Ret("SessionFrame"); } }
            Frame(2);
            probe.Set("menuOpen", true);
            var worker = shadow.units.Find(u => u.team == 1 && FirstMatchSimulation.IsWorker(u)); int id = worker.id, x = worker.x, y = worker.y, tick = shadow.tick;
            emulator.AddCommand(1 - seat, OrderCommand.Of(new SimOrder(SimKind.Issue, new[] { id }, x, seat == 0 ? y - 3 : y + 3, 0, "Move"))); // the opponent orders while this menu is open
            Frame(60);
            var moved = shadow.units.Find(u => u.id == id);
            True(shadow.tick == tick + 60 && (moved.x != x || moved.y != y), tag + "the opponent plays on under the open menu");
            probe.Call("MenuPauseUpkeep"); // AI-457
            True(!probe.Get<bool>("pausedState") && !room.Paused && probe.Get<bool>("menuOpen"), tag + "nothing is paused");
            probe.Ret("TogglePause"); True(!probe.Get<bool>("pausedState"), tag + "PAUSE does nothing online");
            var h = FirstMatchHud.Compute(Screen.width, Screen.height, Screen.safeArea);
            True((bool)probe.Ret("IsHud", h.ToPixels(FirstMatchOnlineMenu.Compute(h).Panel).center), tag + "a tap on the menu does not reach the land");

            probe.Ret("OnlineMenuTap", 1); True(probe.Get<bool>("surrenderAsk"), tag + "SURRENDER asks first");
            probe.Ret("OnlineMenuTap", 1); True(!probe.Get<bool>("surrenderAsk") && !probe.Get<bool>("menuOpen") && sink.Pending == 0, tag + "the second tap on the same spot keeps playing");
            probe.Set("menuOpen", true); probe.Ret("OnlineMenuTap", 0); True(!probe.Get<bool>("menuOpen") && sink.Pending == 0, tag + "RESUME closes");
            Frame(2); Equal("", shadow.outcome, tag + "still running");
            OnlineLocked(probe, room, camera, shadow.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).id, sink, tag);
            probe.Set("menuOpen", true); probe.Ret("OnlineMenuTap", 1); probe.Ret("OnlineMenuTap", 0);
            True(sink.Pending == 1 && probe.Get<bool>("surrenderSent"), tag + "YES sends one order");
            Frame(1);
            Equal("Defeat", shadow.outcome, tag + "the surrenderer loses"); Equal("surrender", shadow.outcomeReason, tag + "reason");
            True(!probe.Get<bool>("menuOpen"), tag + "the menu closes at the end");
            Equal("You surrendered.", FirstMatchResultScreen.Reason(shadow), tag + "words");
            var other = new QuantumMatchView { LocalSeat = 1 - seat }; other.Update(emulator.Frame, emulator.Frame, 0f);
            var them = new RoomMatchView(other, 1 - seat, () => false); Equal(ViewOutcome.Victory, them.Outcome, tag + "the opponent wins on the same tick");
            var theirs = FirstMatchSimulation.NewMatch(mine, FirstMatchSettings.Defaults()); theirs.outcome = "Victory"; theirs.outcomeReason = them.OutcomeReason;
            Equal("Your opponent surrendered.", FirstMatchResultScreen.Reason(theirs), tag + "winner words");
        }
        finally
        {
            if (probe != null) probe.Dispose();
            var world = GameObject.Find("world"); if (world != null) Object.DestroyImmediate(world);
            Object.DestroyImmediate(cameraObject);
        }
    }

    // AI-482: on the way back every order is dropped, so none can be given: the armed order is put away, a tap or a drag on the land does nothing,
    // SURRENDER is dead, and the camera still moves. Everything works again once play resumes.
    private static void OnlineLocked(InputProbe probe, FogRoom room, Camera camera, int workerId, QuantumCommandSink sink, string tag)
    {
        var worker = probe.Get<MatchState>("state").units.Find(u => u.id == workerId);
        camera.transform.position = new Vector3(worker.x, 28, worker.y - 28f / Mathf.Tan(68f * Mathf.Deg2Rad));
        // The worker is moved on screen to a place that is land: the probe's small screen has HUD over much of it.
        var at = Vector2.zero;
        for (int i = 0; i < 81 && at == Vector2.zero; i++)
        {
            var p = new Vector2(Screen.width * (i % 9 + .5f) / 9f, Screen.height * (i / 9 + .5f) / 9f);
            if (!(bool)probe.Ret("IsHud", p)) at = p;
        }
        True(at != Vector2.zero, tag + "a land point");
        camera.transform.position += new Vector3(worker.x, 0, worker.y) - OnGround(camera, at);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.position = new Vector3(worker.x, 0, worker.y); floor.transform.localScale = new Vector3(20, 1, 20); // the probe's world has nothing a tap ray hits
        Physics.SyncTransforms();
        foreach (var phase in new[] { RejoinPhase.Interrupted, RejoinPhase.Syncing })
        {
            room.Rejoin = phase;
            probe.Set("selected", 0); probe.Group.Clear(); probe.Set("armed", "move"); probe.Ret("LockOrders");
            True((bool)probe.Prop("Rejoining") && probe.Get<string>("armed") == "", tag + phase + ": the armed order is put away");
            Unguard(probe); probe.Ret("TryWorldTap", at, false, false); probe.Ret("SelectIdleWorker");
            True(probe.Selected == 0 && probe.Group.Count == 0 && sink.Pending == 0, tag + phase + ": taps and IDLE do nothing");
            True(!(bool)probe.Ret("HoldAllowed") && !(bool)probe.Ret("TouchBoxStart", at), tag + phase + ": a drag only looks around");
            var from = camera.transform.position; probe.Ret("Pan", new Vector2(60, 0));
            True(camera.transform.position != from, tag + phase + ": the camera moves");
            camera.transform.position = from;
            probe.Set("menuOpen", true); probe.Ret("OnlineMenuTap", 1);
            True(!probe.Get<bool>("surrenderAsk") && probe.Get<bool>("menuOpen") && sink.Pending == 0, tag + phase + ": SURRENDER does nothing");
            probe.Ret("OnlineMenuTap", 0); True(!probe.Get<bool>("menuOpen"), tag + phase + ": RESUME closes");
        }
        room.Rejoin = RejoinPhase.Playing;
        Unguard(probe); probe.Ret("TryWorldTap", at, false, false);
        True(probe.Selected == workerId || probe.Group.Contains(workerId), tag + "play resumes: the same tap selects the worker");
        probe.Set("menuOpen", true); probe.Ret("OnlineMenuTap", 1); True(probe.Get<bool>("surrenderAsk"), tag + "play resumes: SURRENDER asks again");
        probe.Ret("OnlineMenuTap", 1); probe.Set("selected", 0); probe.Group.Clear(); Object.DestroyImmediate(floor);
    }

    // The moment after a menu tap guards its place against a second tap; editor time stands still, so it is cleared by hand.
    private static void Unguard(InputProbe probe) { probe.Set("menuShut", -10f); probe.Set("menuPress", -10f); }

    private static Vector3 OnGround(Camera camera, Vector2 screen)
    {
        var ray = camera.ScreenPointToRay(screen); return ray.GetPoint(-ray.origin.y / ray.direction.y);
    }

    // Opponent left and connection lost are not part of the simulation: the runtime latches them even though no new tick arrives.
    private static void OnlineEnds()
    {
        foreach (var (lost, outcome, reason, words, headline) in new[] {
            (false, "Victory", "opponent_left", "Your opponent left the match.", "VICTORY"),
            (true, "Draw", "connection_lost", "Connection lost. The match has no result.", "NO RESULT") })
        {
            bool gone = false, cut = false;
            var room = new FogRoom { Seat = 0, Seen = new RoomMatchView(new StubView(), 0, () => gone, () => cut) };
            var shadow = FirstMatchSimulation.NewMatch();
            using var probe = new InputProbe(shadow);
            True((bool)probe.Ret("AdoptRoom", room), "online_menu: adopt");
            probe.Set("shadowTick", room.View.Tick); probe.Ret("SessionFrame"); Equal("", shadow.outcome, "online_menu: running");
            gone = true; cut = lost; // a cut connection also looks like an empty room
            probe.Ret("SessionFrame");
            Equal(outcome, shadow.outcome, "online_menu: " + reason + " result"); Equal(reason, shadow.outcomeReason, "online_menu: " + reason + " reason");
            Equal(words, FirstMatchResultScreen.Reason(shadow), "online_menu: " + reason + " words"); Equal(headline, FirstMatchResultScreen.Headline(shadow), "online_menu: " + reason + " headline");
        }
        foreach (var (reason, words) in new[] { (MatchRejoin.Missed, "You were away too long. The match went on without you."), (MatchRejoin.Away, "You were away too long to get back in. The result is not known here.") })
        {
            var room = new FogRoom { Seat = 0, Seen = new RoomMatchView(new StubView(), 0, () => false, () => true, null, () => reason) };
            var shadow = FirstMatchSimulation.NewMatch();
            using var probe = new InputProbe(shadow);
            True((bool)probe.Ret("AdoptRoom", room), "online_menu: adopt");
            probe.Set("shadowTick", room.View.Tick); probe.Ret("SessionFrame"); // AI-482
            Equal("Draw", shadow.outcome, "online_menu: " + reason + " claims no defeat"); Equal(reason, shadow.outcomeReason, "online_menu: " + reason + " reason");
            Equal(words, FirstMatchResultScreen.Reason(shadow), "online_menu: " + reason + " words"); Equal("MATCH MISSED", FirstMatchResultScreen.Headline(shadow), "online_menu: " + reason + " headline");
            True(FirstMatchResultScreen.Untrusted(shadow), "online_menu: " + reason + " offers no rematch");
        }
        using (var offline = new InputProbe(FirstMatchSimulation.NewMatch()))
        {
            offline.Set("session", new FogRoom { Seat = 0, Seen = new RoomMatchView(new StubView(), 0, () => false) }); // the local Quantum session is an IRoomSession too, but is never adopted
            bool paused = offline.Get<bool>("pausedState"); offline.Ret("TogglePause");
            True(offline.Get<bool>("pausedState") != paused, "online_menu: a local session that did not come from the lobby still pauses");
        }
        var fallen = FirstMatchSimulation.NewMatch(); fallen.outcome = "Defeat"; fallen.outcomeReason = "headquarters";
        Equal("Your Town Hall has fallen.", FirstMatchResultScreen.Reason(fallen), "online_menu: headquarters words");
        True(!FirstMatchResultScreen.Detail(fallen, true).Contains("Normal") && FirstMatchResultScreen.Detail(fallen).Contains("Normal"), "online_menu: only an offline result names a difficulty");
        var custom = FirstMatchSettings.Defaults();
        Equal(FirstMatchSetup.DefaultMap, FirstMatchSetup.OnlineSettings(FirstMatchSettings.FirstLand, custom).map, "online_menu: First Land is not offered online");
        True(ReferenceEquals(custom, FirstMatchSetup.OnlineSettings(FirstMatchSetup.DefaultMap, custom)), "online_menu: other maps keep their settings");
    }

    // AI-482: the opponent line keeps its clock whole beside the floating minimap, for every race, long matches, both text sizes and map shapes.
    private static void OnlineHeaderGeometry()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        bool large = FirstMatchComfort.LargeText, had = PlayerPrefs.HasKey(FirstMatchComfort.TextKey);
        try
        {
            foreach (var on in new[] { false, true })
            foreach (var (w, ht) in new[] { (320f, 568f), (360f, 640f), (412f, 915f) })
            foreach (var (mapW, mapH) in new[] { (64, 64), (96, 64), (64, 96) })
            {
                FirstMatchComfort.LargeText = on;
                var h = FirstMatchHud.WithMapShape(FirstMatchHud.Compute(w, ht, new Rect(0, 0, w, ht)), mapW, mapH);
                int size = FirstMatchHud.FontUnits(h.CssScale);
                float Width(string text)
                {
                    font.RequestCharactersInTexture(text, size, FontStyle.Bold); float sum = 0f;
                    foreach (var ch in text) { True(font.GetCharacterInfo(ch, out var info, size, FontStyle.Bold), "online_menu: the font has " + ch); sum += info.advance; }
                    return sum;
                }
                foreach (var race in FirstMatchRaces.Races)
                foreach (int tick in new[] { 0, 38 * 20, 12000, 99 * 60 * 20 + 59 * 20 })
                {
                    var text = FirstMatchOnlineMenu.Identity(race, tick, FirstMatchOnlineMenu.IdentityRoom(h), Width);
                    var line = FirstMatchOnlineMenu.IdentityRect(h, Width(text));
                    var tag = "online_menu header " + w + "x" + ht + (on ? " large " : " ") + mapW + "x" + mapH + " '" + text + "'";
                    True(text.EndsWith(FirstMatchOnlineMenu.Clock(tick)) && text.Contains(FirstMatchSetup.Name(race)), tag + " names the race and the time");
                    True(line.xMax <= h.Width - h.InsetR && (h.MiniBig.width <= 0 || !line.Overlaps(h.MiniBig)), tag + " is not cut: " + line + " minimap " + h.MiniBig);
                }
            }
        }
        finally { FirstMatchComfort.LargeText = large; if (!had) PlayerPrefs.DeleteKey(FirstMatchComfort.TextKey); }
    }

    private static void OnlineMenuGeometry()
    {
        foreach (var c in new[] { (360f, 640f, 24f, 20f), (412f, 915f, 48f, 34f), (915f, 412f, 0f, 0f), (1280f, 720f, 0f, 0f) })
        {
            var h = FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3)); var tag = "online_menu " + c.Item1 + "x" + c.Item2 + " ";
            var l = FirstMatchOnlineMenu.Compute(h);
            foreach (var b in new[] { l.Top, l.Bottom }) True(b.height * h.Scale >= 47.99f && b.width * h.Scale >= 47.99f && b.xMin >= l.Panel.xMin && b.xMax <= l.Panel.xMax && b.yMax <= l.Panel.yMax, tag + "48 dp buttons inside the panel");
            True(!l.Top.Overlaps(l.Bottom) && !l.Body.Overlaps(l.Top) && !l.Clock.Overlaps(l.Body), tag + "no overlap");
            True(l.Panel.xMin >= h.InsetL && l.Panel.xMax <= h.Width - h.InsetR && l.Panel.yMin >= h.Top.yMax && l.Panel.yMax <= h.Height - h.InsetB, tag + "inside the screen, under the top bar (" + l.Panel + " of " + h.Height + ")");
            var line = FirstMatchOnlineMenu.IdentityRect(h, 190);
            True(line.yMin >= h.Top.yMax && (h.MiniBig.width == 0 || !line.Overlaps(h.MiniBig)), tag + "the opponent line clears the minimap");
            var r = FirstMatchResultScreen.Compute(h, true);
            True(r.Rows.Length == (h.Height > h.Width ? 8 : r.Rows.Length) && r.Menu.height * h.Scale >= 47.99f && r.Menu.yMax <= h.Height - h.InsetB && r.Menu.yMin >= (r.Rows.Length == 0 ? r.Detail.yMax : r.Rows[7].yMax), tag + "the online result fits");
        }
        Equal("02:05", FirstMatchOnlineMenu.Clock(2500), "online_menu: clock"); Equal("Opponent: Orc  ·  00:00", FirstMatchOnlineMenu.Identity("orc", 0), "online_menu: identity line");
    }
}
