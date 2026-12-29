using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using UnityEngine;

// AI-253a: online_lobby. The pure parts of the room-code match: the code alphabet and normalisation, the creator's setup text and its version handshake, the lobby
// geometry (48 dp targets, inside the safe area and the panel, portrait and landscape, every step), the PLAY ONLINE row in the setup panel, the status words,
// and the seat-relative view of the second player (seats swapped, outcome flipped, an opponent who left is a victory).
public static partial class FirstMatchFixtureVerifier
{
    sealed class StubView : IMatchView
    {
        public ViewOutcome Out; public List<ViewEvent> Ev = new List<ViewEvent>();
        public int Tick => 5; public ViewOutcome Outcome => Out; public string OutcomeReason => Out != ViewOutcome.None ? "headquarters" : "";
        public int Bank(int seat, int r) => seat * 100 + r; public int Used(int seat) => 10 + seat; public int Reserved(int seat) => 20 + seat;
        public int UnitCount => 2; public int BuildingCount => 1;
        public ViewUnit Unit(int i) => new ViewUnit { Id = i + 1, Seat = i, X = 3, Y = 4 };
        public ViewBuilding Building(int i) => new ViewBuilding { Id = 9, Seat = 1 };
        public IReadOnlyList<ViewEvent> Events => Ev;
        public bool Supports(int k, string e = "") => true; public int[] Visibility => null; public bool SmoothedPositions => true;
    }

    // AI-253a: the quick entry for this card alone (Unity -executeMethod FirstMatchFixtureVerifier.RunOnlineLobby).
    public static void RunOnlineLobby() { var k = new System.Text.StringBuilder(); VerifyOnlineLobby(k); Debug.Log("ONLINE_LOBBY_OK" + k); }

    private static void VerifyOnlineLobby(System.Text.StringBuilder keys)
    {
        var rnd = new System.Random(7); int checks = 0;
        for (int i = 0; i < 300; i++) { var c = RoomCodes.New(rnd); True(RoomCodes.Valid(c) && c.Length == 5 && c.IndexOfAny("ILO01".ToCharArray()) < 0, "online_lobby: a generated code is valid and unambiguous " + c); checks++; }
        Equal("ABCD2", RoomCodes.Normalize("ab c-d2e"), "online_lobby: normalise"); Equal("", RoomCodes.Normalize("0O1Il"), "online_lobby: ambiguous characters are dropped"); True(!RoomCodes.Valid("ABCD") && !RoomCodes.Valid("abcde") && RoomCodes.Valid("K7MQ2"), "online_lobby: valid codes");
        Equal(31, RoomCodes.Alphabet.Length, "online_lobby: 31 characters"); Equal("ash-K7MQ2", RoomCodes.RoomName("K7MQ2"), "online_lobby: room name");
        var s = new RoomSetup { Map = "twinmere-basin", Race0 = "dwarf", Race1 = "elf", Cap = 40, Gold = 500, Wood = 200, Stone = 100 };
        True(RoomSetup.TryParse(s.Encode(), out var r, out _) && r.Map == s.Map && r.Race0 == "dwarf" && r.Race1 == "elf" && r.Cap == 40 && r.Gold == 500 && r.Wood == 200 && r.Stone == 100, "online_lobby: the setup round-trips");
        Equal("elf", r.RaceFor(1), "online_lobby: seat 1 race"); Equal("dwarf", r.OtherRaceFor(1), "online_lobby: the other race"); Equal("dwarf", r.RaceFor(0), "online_lobby: seat 0 race");
        True(!RoomSetup.TryParse(s.Encode().Replace(RoomSetup.Version, "old"), out _, out var why1) && why1.Length > 0, "online_lobby: a different version is refused");
        True(!RoomSetup.TryParse(s.Encode().Replace("|skirmish", "|oracle"), out _, out _) && !RoomSetup.TryParse("", out _, out _) && !RoomSetup.TryParse("a|b", out _, out _), "online_lobby: other rules and garbage are refused");
        // geometry
        foreach (var c in new[] { (360f, 640f, 24f, 20f), (412f, 915f, 48f, 34f), (915f, 412f, 0f, 0f), (1280f, 720f, 0f, 0f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3); var h = FirstMatchHud.Compute(c.Item1, c.Item2, safe); var tag = "online " + c.Item1 + "x" + c.Item2 + " ";
            foreach (var step in new[] { OnlineStep.Menu, OnlineStep.Join, OnlineStep.Room })
            {
                var l = FirstMatchOnlineScreen.Compute(h, step); var t = new List<Rect>();
                if (step == OnlineStep.Menu) t.AddRange(new[] { l.Primary, l.Secondary, l.Tertiary });
                else if (step == OnlineStep.Join) { t.AddRange(l.Keys); t.AddRange(new[] { l.Cancel, l.Del, l.Go }); True(l.Keys.Length == 31, tag + "31 keys"); }
                else t.AddRange(new[] { l.Primary, l.Secondary, l.Copy });
                for (int i = 0; i < t.Count; i++)
                {
                    var q = t[i]; checks++;
                    True(q.height * h.Scale >= 47.99f && q.width * h.Scale >= 47.99f, tag + step + " target " + i + " >= 48 dp (" + q.width * h.Scale + "x" + q.height * h.Scale + ")");
                    True(q.x >= l.Panel.x && q.xMax <= l.Panel.xMax + .01f && q.y >= l.Panel.y && q.yMax <= l.Panel.yMax, tag + step + " target " + i + " inside the panel");
                    for (int j = i + 1; j < t.Count; j++) True(!q.Overlaps(t[j]), tag + step + " targets " + i + " and " + j + " do not overlap");
                }
                True(l.Panel.x >= h.InsetL - .01f && l.Panel.xMax <= h.Width - h.InsetR + .01f && l.Panel.y >= h.InsetT - .01f && l.Panel.yMax <= h.Height - h.InsetB + .01f, tag + step + " the panel is inside the safe area");
            }
            foreach (var save in new[] { false, true }) foreach (var back in new[] { false, true })
            {
                var su = FirstMatchSetupScreen.Compute(h, save, back, 5, true); var su0 = FirstMatchSetupScreen.Compute(h, save, back, 5, false); var tg = tag + "save=" + save + " back=" + back + " ";
                True(su.Online.height * h.Scale >= 47.99f && su.Online.width * h.Scale >= 47.99f && su.Online.yMax <= su.Panel.yMax && su.Online.x >= su.Panel.x && su.Online.xMax <= su.Panel.xMax, tg + "PLAY ONLINE sits inside the panel");
                True(!su.Online.Overlaps(su.Opponent) && !su.Online.Overlaps(su.Info) && (!back || !su.Online.Overlaps(su.Back)), tg + "PLAY ONLINE overlaps nothing");
                bool fits0 = su0.Bottom <= h.Height - h.InsetB + .01f && su0.Panel.y >= h.InsetT - .01f; // the layout without the row, as before
                True(!fits0 || (su.Bottom <= h.Height - h.InsetB + .01f && su.Panel.y >= h.InsetT - .01f), tg + "a setup that fits still fits with PLAY ONLINE (compact " + su.Compact + ", row shared " + (su.Online.y < su.Opponent.yMax) + ", bottom " + su.Bottom + " of " + (h.Height - h.InsetB) + ")");
                True(su.Online.y < su.Opponent.yMax ? (su.Online.xMin >= su.Opponent.xMax && Mathf.Approximately(su.Online.y, su.Opponent.y)) : su.Online.y >= su.Opponent.yMax, tg + "PLAY ONLINE is under or beside OPPONENT");
                True(su0.Online.width == 0 && su0.Online.height == 0, tg + "without online there is no row"); checks++;
            }
        }
        // words
        Equal("Waiting for your opponent. Send them the link or the code.", FirstMatchOnlineScreen.StatusLine(RoomPhase.Waiting, true, 1, false, false, ""), "online_lobby: waiting words");
        True(FirstMatchOnlineScreen.StatusLine(RoomPhase.Lobby, true, 2, true, false, "").Contains("ready") && FirstMatchOnlineScreen.StatusLine(RoomPhase.Failed, false, 0, false, false, "No room with that code.") == "No room with that code.", "online_lobby: lobby and failure words");
        Equal("K 7 _ _ _", FirstMatchOnlineScreen.Spaced("K7", 5), "online_lobby: spaced code");
        // seat-relative view
        var inner = new StubView(); inner.Ev.Add(new ViewEvent { Kind = ViewEventKind.OrderRejected, Seat = 1, Id = 3 });
        bool left = false; var v0 = new RoomMatchView(inner, 0, () => left); var v1 = new RoomMatchView(inner, 1, () => left);
        Equal(1, v1.Unit(0).Seat, "online_lobby: slot 1 sees seat 0 as the opponent"); Equal(0, v1.Unit(1).Seat, "online_lobby: slot 1 sees its own units as seat 0"); Equal(0, v1.Building(0).Seat, "online_lobby: building seats swap");
        Equal(0, v0.Unit(0).Seat, "online_lobby: slot 0 is unchanged"); Equal(100, v1.Bank(0, 0), "online_lobby: slot 1 bank is seat 1's"); Equal(0, v1.Bank(1, 0), "online_lobby: and the opponent's"); Equal(11, v1.Used(0), "online_lobby: population swaps");
        Equal(0, v1.Events[0].Seat, "online_lobby: events swap"); Equal(1, v0.Events[0].Seat, "online_lobby: events of slot 0 are unchanged");
        inner.Out = ViewOutcome.Victory; Equal(ViewOutcome.Defeat, v1.Outcome, "online_lobby: seat 0 won, slot 1 lost"); Equal(ViewOutcome.Victory, v0.Outcome, "online_lobby: seat 0 won, slot 0 won");
        inner.Out = ViewOutcome.Draw; Equal(ViewOutcome.Draw, v1.Outcome, "online_lobby: a draw stays a draw");
        inner.Out = ViewOutcome.None; left = true; Equal(ViewOutcome.Victory, v1.Outcome, "online_lobby: an opponent who left is a win"); Equal("opponent_left", v0.OutcomeReason, "online_lobby: the reason");
        inner.Out = ViewOutcome.Defeat; Equal(ViewOutcome.Defeat, v0.Outcome, "online_lobby: a lost match stays lost when the winner leaves later"); Equal("headquarters", v0.OutcomeReason, "online_lobby: the reason of a decided match");
        Debug.Log("ONLINE_LOBBY checks=" + checks);
        keys.Append(" online_lobby=1");
    }
}
