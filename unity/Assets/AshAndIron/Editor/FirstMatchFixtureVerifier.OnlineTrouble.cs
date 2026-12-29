using System.Reflection;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using UnityEngine;

// AI-470: online_trouble. A stopped online match says so: the banner needs two quiet seconds and goes with the next tick, a long one offers LEAVE
// MATCH in the menu, two games that differ end with no result on both seats, the old room of a rematch has a time limit, and the banner clears the
// command block and the minimap on phones. Fake clock and stub room: no Photon connection, so a live room is not covered here.
public static partial class FirstMatchFixtureVerifier
{
    sealed class HealthRoom : IRoomSession, IRoomHealth
    {
        public IMatchView Seen; public int Stops;
        public int ConfirmedTick { get; set; } public bool Connected { get; set; } = true;
        public string Name => "health stub"; public IMatchView View => Seen; public IMatchCommandSink Sink => null;
        public bool Running => Stops == 0; public bool Paused { get; set; } public string Status => "running";
        public bool Start(MatchSessionRequest request) => true; public void Update(float deltaSeconds) { } public void Stop() => Stops++;
        public RoomPhase Phase => RoomPhase.Running; public string RoomCode => "QUIET"; public bool IsHost => true; public int Players => 2;
        public bool LocalReady => true; public bool OpponentReady => true; public RoomSetup Setup => null; public int Slot => 0;
        public string Error => ""; public bool OpponentLeft => false; public void SetReady(bool ready) { }
    }

    public static void RunOnlineTrouble() { var k = new System.Text.StringBuilder(); VerifyOnlineTrouble(k); Debug.Log("ONLINE_TROUBLE_OK" + k); }

    private static void VerifyOnlineTrouble(System.Text.StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // no pin lines; a failed check still throws
        try
        {
            TroubleWatch();
            TroubleInMatch();
            TroubleMismatch();
            TroubleHandoff();
            TroubleStart();
            TroubleHostGone();
            TroubleGeometry();
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" online_trouble=1 host_gone=1");
    }

    private static void TroubleWatch()
    {
        var w = new FirstMatchStallWatch(); int tick = -1;
        void Run(float seconds, bool advance, bool connected = true) { for (int i = 0; i < Mathf.RoundToInt(seconds * 20); i++) { if (advance) tick++; w.Step(true, tick, connected, .05f); } }
        Run(5, false); True(!w.Show, "online_trouble: a slow start shows nothing");
        Run(1, true);
        for (int i = 0; i < 5; i++) { Run(1.5f, false); True(!w.Show, "online_trouble: a small hiccup shows nothing"); Run(.1f, true); }
        w.Step(true, tick, true, 30f); True(!w.Show, "online_trouble: one long frame is not a stall");
        Run(2.1f, false); True(w.Show && !w.CanLeave, "online_trouble: two quiet seconds show the banner");
        w.Step(true, ++tick, true, .05f); True(!w.Show && !w.CanLeave, "online_trouble: the next tick takes it away at once");
        Run(6.5f, false); True(w.Show && w.CanLeave, "online_trouble: a long stall offers leaving");
        w.Step(false, tick, true, .05f); True(!w.Show, "online_trouble: no banner on a result");
        Run(1, true); Run(.1f, true, false); True(w.Show, "online_trouble: a client that says it is not connected shows at once");
        w.Reset(); Run(7.5f, false); True(!w.Show, "online_trouble: the start is given longer"); Run(1, false); True(w.Show, "online_trouble: a match that never starts is reported");
    }

    private static void TroubleInMatch()
    {
        var room = new HealthRoom { Seen = new RoomMatchView(new StubView(), 0, () => false) };
        var shadow = FirstMatchSimulation.NewMatch();
        using var probe = new InputProbe(shadow);
        True((bool)probe.Ret("AdoptRoom", room), "online_trouble: adopt");
        var watch = probe.Get<FirstMatchStallWatch>("stall");
        void Frames(int n, bool advance) { for (int i = 0; i < n; i++) { if (advance) room.ConfirmedTick++; probe.Ret("ConnectionFrame", .1f); } }
        Frames(20, true); Frames(30, false); True(watch.Show && !watch.CanLeave, "online_trouble: the match shows the banner");
        probe.Set("menuOpen", true); probe.Ret("OnlineMenuTap", 1); True(probe.Get<bool>("surrenderAsk") && room.Stops == 0, "online_trouble: a short stall keeps SURRENDER");
        Frames(40, false); True(watch.CanLeave, "online_trouble: later the menu can leave");
        probe.Ret("OnlineMenuTap", 0); True(!probe.Get<bool>("menuOpen") && !probe.Get<bool>("surrenderAsk") && shadow.outcome.Length == 0, "online_trouble: RESUME stays in the match");
        probe.Set("menuOpen", true); probe.Ret("OnlineMenuTap", 1);
        True(room.Stops == 1 && !watch.Show && !probe.Get<bool>("menuOpen"), "online_trouble: LEAVE MATCH leaves the room");
        Equal("Draw", shadow.outcome, "online_trouble: left outcome"); Equal("NO RESULT", FirstMatchResultScreen.Headline(shadow), "online_trouble: left headline");
        Equal("You left the match. It has no result.", FirstMatchResultScreen.Reason(shadow), "online_trouble: left words");
        using var solo = new InputProbe(FirstMatchSimulation.NewMatch());
        for (int i = 0; i < 200; i++) solo.Ret("ConnectionFrame", .1f);
        True(!solo.Get<FirstMatchStallWatch>("stall").Show, "online_trouble: a solo match has no banner");
    }

    private static void TroubleMismatch()
    {
        bool differs = false;
        for (int seat = 0; seat < 2; seat++)
        {
            var view = new RoomMatchView(new StubView(), seat, () => true, () => true, () => true); // the peer gone and the line cut as well
            Equal(ViewOutcome.Draw, view.Outcome, "online_trouble: a mismatch is never a win"); Equal("mismatch", view.OutcomeReason, "online_trouble: mismatch reason");
        }
        var room = new HealthRoom { Seen = new RoomMatchView(new StubView(), 0, () => false, () => false, () => differs) };
        var shadow = FirstMatchSimulation.NewMatch();
        using var probe = new InputProbe(shadow);
        True((bool)probe.Ret("AdoptRoom", room), "online_trouble: adopt");
        probe.Set("shadowTick", room.View.Tick); probe.Ret("SessionFrame"); Equal("", shadow.outcome, "online_trouble: running");
        differs = true; probe.Ret("SessionFrame");
        Equal("Draw", shadow.outcome, "online_trouble: mismatch ends the match"); Equal("NO RESULT", FirstMatchResultScreen.Headline(shadow), "online_trouble: mismatch headline");
        Equal("The two games no longer match. This match has no result.", FirstMatchResultScreen.Reason(shadow), "online_trouble: mismatch words");
        True(FirstMatchResultScreen.Untrusted(shadow), "online_trouble: no rematch after a mismatch");

        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
        var driver = new QuantumMatchDriver();
        typeof(QuantumMatchDriver).GetMethod("MarkMismatch", F).Invoke(driver, new object[] { "checksum" });
        True((bool)typeof(QuantumMatchDriver).GetField("mismatch", F).GetValue(driver), "online_trouble: the checksum report is kept");
    }

    private static void TroubleHandoff()
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
        var driver = new QuantumMatchDriver();
        void Set(string name, object value) => typeof(QuantumMatchDriver).GetField(name, F).SetValue(driver, value);
        Set("room", true); Set("startingRematch", true); Set("handoffDeadline", Time.realtimeSinceStartup + 1000f);
        driver.Update(.1f); True(driver.RematchStatus != RematchStatus.Failed, "online_trouble: the old room has time to close");
        Set("handoffDeadline", Time.realtimeSinceStartup);
        driver.Update(.1f); Equal(RematchStatus.Failed, driver.RematchStatus, "online_trouble: a shutdown that never returns fails the rematch");
        var h = FirstMatchHud.Compute(360, 640, new Rect(0, 0, 360, 640));
        True(FirstMatchResultScreen.Compute(h, true, RematchStatus.Failed).Menu.height > 0, "online_trouble: with the menu exit");
    }

    // The opening start: the rule on a fake clock, and what the lobby shows after it. A real two-seat start needs Photon and is not covered here.
    private static void TroubleStart()
    {
        float began = 100f, deadline = began + OpeningStart.Seconds;
        Equal(null, OpeningStart.Failure(2, began + 19.9f, deadline), "online_trouble: both seated, the start is given time");
        Equal(OpeningStart.TooLong, OpeningStart.Failure(2, deadline, deadline), "online_trouble: a start that never finishes is given up");
        Equal(OpeningStart.PeerLeft, OpeningStart.Failure(1, began, deadline), "online_trouble: the other player gone is given up at once");
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
        var driver = new QuantumMatchDriver();
        typeof(QuantumMatchDriver).GetField("room", F).SetValue(driver, true);
        typeof(QuantumMatchDriver).GetMethod("AbandonStart", F).Invoke(driver, new object[] { OpeningStart.PeerLeft });
        Equal(RoomPhase.Failed, driver.Phase, "online_trouble: the lobby shows the failed room");
        Equal(OpeningStart.PeerLeft, FirstMatchOnlineScreen.StatusLine(driver.Phase, true, driver.Players, false, false, driver.Error), "online_trouble: with its one sentence");
        driver.Update(.1f); True(driver.Phase == RoomPhase.Failed && !driver.Running && driver.View.Outcome == ViewOutcome.None, "online_trouble: and nobody has won");
    }

    // AI-478: a room the creator has left is over for a guest at once. The lobby call itself needs Photon and is not covered here.
    private static void TroubleHostGone()
    {
        True(RoomHost.Gone(false, 0, RoomPhase.Waiting, true, false) && RoomHost.Gone(false, 0, RoomPhase.Lobby, true, false), "host_gone: a guest of a left room is told at once");
        True(!RoomHost.Gone(false, 0, RoomPhase.Lobby, true, true), "host_gone: a creator still seated, away for a moment or not, keeps the room");
        True(!RoomHost.Gone(true, 0, RoomPhase.Lobby, true, false) && !RoomHost.Gone(false, 1, RoomPhase.Lobby, true, false) && !RoomHost.Gone(false, 0, RoomPhase.Running, true, false), "host_gone: not the creator, a rematch or a running match");
        True(!RoomHost.Gone(false, 0, RoomPhase.Lobby, false, false), "host_gone: a room with no record is left alone");
        Equal(RoomHost.Left, FirstMatchOnlineScreen.StatusLine(RoomPhase.Waiting, false, 1, false, false, ""), "host_gone: the sentence of a guest alone");
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
        var driver = new QuantumMatchDriver();
        typeof(QuantumMatchDriver).GetField("room", F).SetValue(driver, true);
        typeof(QuantumMatchDriver).GetMethod("AbandonStart", F).Invoke(driver, new object[] { RoomHost.Left });
        True(driver.Phase == RoomPhase.Failed && !driver.IsHost, "host_gone: the guest's room has failed, so the lobby offers EDIT CODE");
        Equal(RoomHost.Left, FirstMatchOnlineScreen.StatusLine(driver.Phase, false, driver.Players, false, false, driver.Error), "host_gone: with that sentence");
    }

    private static void TroubleGeometry()
    {
        foreach (var c in new[] { (320f, 568f, 0f, 0f), (360f, 640f, 24f, 20f), (412f, 915f, 48f, 34f) })
        {
            var full = FirstMatchHud.Compute(c.Item1, c.Item2, new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3));
            var order = FirstMatchHud.WithOrderMap(full, 64, 48, FirstMatchGoal.SlotTop(full, true) + FirstMatchHud.Gap - 2);
            foreach (var h in new[] { full, FirstMatchHud.WithMapShape(full, 64, 48), FirstMatchHud.WithMapShape(full, 48, 48), FirstMatchHud.Shrunk(full, false), order })
                foreach (bool leave in new[] { false, true })
                {
                    var tag = "online_trouble " + c.Item1 + "x" + c.Item2 + " leave=" + leave + " ";
                    var r = FirstMatchOnlineMenu.TroubleRect(h, leave);
                    True(r.xMin >= h.InsetL && r.xMax <= h.Width - h.InsetR && r.yMin >= h.Top.yMax && r.yMax <= h.Bottom.y, tag + "on the land (" + r + ")");
                    True(h.MiniBig.width == 0 || !r.Overlaps(h.MiniBig), tag + "clear of the minimap (" + r + " / " + h.MiniBig + ")");
                    True((FirstMatchHud.FontUnits(h.CssScale) + 1) * h.Scale >= 12f && r.width * h.Scale >= 280f, tag + "large enough to read");
                }
        }
    }
}
