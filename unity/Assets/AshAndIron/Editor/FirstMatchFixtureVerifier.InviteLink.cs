using System;
using System.Collections;
using System.Reflection;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.View;
using UnityEngine;

// AI-509: invite_link. The fragment parser against good and hostile addresses, the link the host sends, the link page at three phone sizes,
// and on a real FirstMatchFlow: the rejoin offer goes first, a saved match is left alone, BACK and JOIN spend the link.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyInviteLink(StringBuilder keys)
    {
        const string page = "https://example.test/play/index.html";
        var parsed = new[]
        {
            (page + "#room=K7MQ2", InviteKind.Good), (page + "?art=classic#room=ABCDE", InviteKind.Good),
            (page, InviteKind.None), ("", InviteKind.None), ((string)null, InviteKind.None), (page + "#", InviteKind.None), (page + "#top", InviteKind.None),
            (page + "#room", InviteKind.None), (page + "?room=K7MQ2", InviteKind.None), (page + "#x&room=K7MQ2", InviteKind.None),
            (page + "#room=", InviteKind.Bad), (page + "#room=ABCD", InviteKind.Bad), (page + "#room=ABCDEF", InviteKind.Bad), (page + "#room=abcde", InviteKind.Bad),
            (page + "#room=ABCDI", InviteKind.Bad), (page + "#room=ABCD0", InviteKind.Bad), (page + "#room=ABC%41", InviteKind.Bad), (page + "#room=ABCDE&x=1", InviteKind.Bad),
            (page + "#room=ABCDE ", InviteKind.Bad), (page + "#room=<script>", InviteKind.Bad), (page + "#room=AB CD", InviteKind.Bad),
        };
        foreach (var (url, kind) in parsed)
        {
            Equal(kind, InviteLink.Parse(url, out var code), "invite_link: parse " + url);
            True((kind == InviteKind.Good) == RoomCodes.Valid(code) && (kind == InviteKind.Good || code.Length == 0), "invite_link: only a good link gives a code " + url);
        }
        Equal(page + "#room=K7MQ2", InviteLink.Build(page, "K7MQ2"), "invite_link: the link");
        Equal(page + "#room=K7MQ2", InviteLink.Build(page + "?backend=quantum&bshow=2#room=ABCDE", "K7MQ2"), "invite_link: the host's options and old fragment stay behind");
        Equal("http://127.0.0.1:4291/#room=K7MQ2", InviteLink.Build("http://127.0.0.1:4291/?art=classic", "K7MQ2"), "invite_link: local server");
        True(InviteLink.Build("", "K7MQ2") == "" && InviteLink.Build("file:///x/index.html", "K7MQ2") == "" && InviteLink.Build(page, "") == "", "invite_link: no link without a web page and a code");

        foreach (var (w, height) in new[] { (320f, 568f), (360f, 640f), (412f, 915f) })
        {
            var h = FirstMatchHud.Compute(w * 2, height * 2, new Rect(0, 0, w * 2, height * 2), 2f); var l = FirstMatchOnlineScreen.Compute(h, OnlineStep.Join, true); var at = " at " + w + "x" + height;
            True(l.Keys == null && l.Go.height * h.Scale / 2 >= 47.99f && l.Cancel.height * h.Scale / 2 >= 47.99f && l.Go.width * h.Scale / 2 >= 47.99f, "invite_link: JOIN and MAIN MENU are 48 px targets" + at);
            True(l.Title.yMax <= l.Code.y && l.Code.yMax <= l.Info.y && l.Info.yMax <= l.Go.y && l.Go.yMax <= l.Cancel.y && l.Cancel.yMax <= l.Panel.yMax, "invite_link: one column inside the panel" + at);
            True(l.Panel.x >= 0 && l.Panel.xMax <= h.Width && l.Panel.y >= h.InsetT && l.Panel.yMax <= h.Height - h.InsetB + .01f, "invite_link: the panel is on the screen" + at);
            var room = FirstMatchOnlineScreen.Compute(h, OnlineStep.Room);
            True(room.Copy.height * h.Scale / 2 >= 47.99f && room.Copy.width * h.Scale / 2 >= 47.99f, "invite_link: the share button is a 48 px target" + at);
        }

        var backends = (IDictionary)typeof(MatchBackends).GetField("factories", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        var oldBackend = backends[FirstMatchFlow.OnlineBackend]; bool logged = Debug.unityLogger.logEnabled;
        var load = RejoinStore.Load; var save = RejoinStore.Save;
        try
        {
            Debug.unityLogger.logEnabled = false;
            MatchBackends.Register(FirstMatchFlow.OnlineBackend, () => null); // no real room from a fixture
            var record = UnfinishedMatch.FromVerifiedPlay("ash-ABCDE", Guid.NewGuid(), Guid.NewGuid(), "eu", Application.version, DateTimeOffset.UtcNow).Encode();
            RejoinStore.Load = () => record; RejoinStore.Save = t => record = t;
            int starts = 0;
            FirstMatchFlow Saved() => new FirstMatchFlow(new MemorySetupStore(), new FakeProbe { Info = new SaveInfo { Valid = true, Tick = 100 } }, () => starts++, () => starts++, () => null);

            var f = Saved(); f.OfferInvite(page + "#room=K7MQ2");
            True(f.RejoinShown && !f.TakeInvite() && !f.OnlineVisible, "invite_link: the unfinished match is asked about first");
            typeof(FirstMatchFlow).GetField("rejoinOffer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, false); // NO THANKS
            True(f.TakeInvite() && f.OnlineVisible && f.LinkPage && f.Step == OnlineStep.Join && f.JoinCode == "K7MQ2" && f.Room == null, "invite_link: then the join page, filled in and not joined");
            int cleared = InviteLink.Cleared;
            True(f.Back(10f) && !f.OnlineVisible && f.SetupVisible, "invite_link: BACK is the main menu");
            True(InviteLink.Cleared == cleared + 1 && !f.TakeInvite(), "invite_link: BACK spends the link");
            True(f.HasSave && !f.ConfirmVisible && starts == 0, "invite_link: the saved match is untouched");

            record = "";
            f = Saved(); f.OfferInvite(page + "#room=K7MQ2"); True(f.TakeInvite(), "invite_link: with no unfinished match it opens at once");
            cleared = InviteLink.Cleared;
            True(!f.JoinRoom(20f) && InviteLink.Cleared == cleared + 1 && starts == 0 && f.HasSave, "invite_link: JOIN takes the code out of the address even when joining fails");

            f = Saved(); f.OfferInvite(page + "#room=abc<b>"); cleared = InviteLink.Cleared;
            True(f.TakeInvite() && !f.LinkPage && f.Step == OnlineStep.Join && f.JoinCode == "" && InviteLink.Cleared == cleared + 1, "invite_link: a bad link gives the empty keypad and nothing of its text");
            True(f.Back(30f) && !f.OnlineVisible, "invite_link: BACK from a bad link is the main menu");
        }
        finally
        {
            RejoinStore.Load = load; RejoinStore.Save = save; Debug.unityLogger.logEnabled = logged;
            if (oldBackend == null) backends.Remove(FirstMatchFlow.OnlineBackend); else backends[FirstMatchFlow.OnlineBackend] = oldBackend;
        }
        keys.Append(" invite_link=1");
    }
}
