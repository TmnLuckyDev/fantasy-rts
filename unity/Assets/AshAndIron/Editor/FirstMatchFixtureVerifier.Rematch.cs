using System;
using System.Text;
using AshAndIron.Game.View;
#if UNITY_EDITOR || AI272_MANAGED_RUNTIME
using AshAndIron.Game;
using UnityEngine;
#endif

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyRematch(StringBuilder keys)
    {
        var id = new Guid("682c3869-fcdc-4fa8-b6da-31dc00138262");
        void Check(bool ok)
        {
            if (!ok) throw new InvalidOperationException("AI-272 rematch transition failed.");
        }
        foreach (int first in new[] { 0, 1 })
        {
            int second = 1 - first;
            var round = RematchRound.Empty;
            Check(round.Status(first, false, true, true) == RematchStatus.Unavailable);
            Check(round.Vote(first, true, false, true, true) == round);
            Check(round.Status(first, true, true, true) == RematchStatus.Ready);
            var asked = round.Vote(first, true, true, true, true);
            Check(asked.Status(first, true, true, true) == RematchStatus.Waiting);
            Check(asked.Status(second, true, true, true) == RematchStatus.Requested);
            Check(asked.Vote(first, true, true, true, true) == asked);
            Check(asked.Commit(0, id, 42, true, true, true) == asked);
            Check(asked.Status(first, true, true, false) == RematchStatus.OpponentLeft);
            Check(asked.Status(first, true, false, false) == RematchStatus.ConnectionLost);
            Check(asked.Vote(second, true, true, false, false) == asked);
            Check(asked.Vote(second, true, true, true, false) == asked);

            var cancelled = asked.Vote(first, false, true, true, true);
            Check(cancelled.Votes == 0 && cancelled.Revision == asked.Revision + 1);
            Check(cancelled.Vote(second, true, true, true, true).Commit(0, id, 42, true, true, true).Votes == (1 << second));

            var both = asked.Vote(second, true, true, true, true);
            Check(both.Votes == 3 && both.Revision == 2);
            Check(both.Commit(1, id, 42, true, true, true) == both); // New Photon master never takes ownership.
            Check(both.Commit(0, id, 42, true, true, false) == both);
            Check(both.Commit(0, id, 42, true, false, true) == both);
            Check(both.Vote(first, false, true, true, true).Commit(0, id, 42, true, true, true).Votes == (1 << second));

            var start = both.Commit(0, id, 42, true, true, true);
            Check(start.Committed && start.Revision == 3 && start.MatchId == id && start.Seed == 42);
            Check(start.Status(first, true, true, true) == RematchStatus.Starting);
            Check(start.Status(first, true, true, false) == RematchStatus.Starting);
            Check(start.Status(first, true, false, false) == RematchStatus.Starting);
            Check(start.Vote(first, false, true, true, true) == start);
            Check(start.Commit(0, Guid.NewGuid(), 43, true, true, true) == start);
            Check(RematchRound.TryParse(start.Encode(), out var received) && received.Encode() == start.Encode());
            Check(RematchRound.Empty.Status(first, true, true, true) == RematchStatus.Ready);
        }
        Check(!RematchRound.TryParse("3|1|682c3869fcdc4fa8b6da31dc00138262|42", out _));
        Check(RoomCodes.RematchRoomName(id) == "ash-rematch-682c3869fcdc4fa8b6da31dc00138262");
        var setup = new RoomSetup { Map = "ashford-classic", Race0 = "elf", Race1 = "orc", Cap = 99, Gold = 12, Wood = 34, Stone = 56 };
        var swapped = setup.SwapSeats();
        Check(swapped.RaceFor(1) == setup.RaceFor(0) && swapped.RaceFor(0) == setup.RaceFor(1));
        Check(swapped.SwapSeats().Encode() == setup.Encode());
        // Explore every order of first requests, cancellation, repeat request, duplicate commits and departure.
        // Each event is applied to the latest shared snapshot. Stale CAS proposals must be recomputed by the transport.
        void Visit(int events, RematchRound current, bool connected, int commits)
        {
            if (events == 127) return;
            for (int i = 0; i < 7; i++)
            {
                if ((events & (1 << i)) != 0) continue;
                bool present = connected && i != 6;
                var next = i < 4 ? current.Vote(i == 1 ? 1 : 0, i != 2, true, present, present)
                    : i < 6 ? current.Commit(0, id, 42, true, present, present) : current;
                bool started = !current.Committed && next.Committed;
                Check(started == (i >= 4 && i < 6 && !current.Committed && present && current.Votes == 3));
                Check(commits + (started ? 1 : 0) <= 1);
                if (next.Committed) Check(next.Status(0, true, present, present) == RematchStatus.Starting);
                Visit(events | (1 << i), next, present, commits + (started ? 1 : 0));
            }
        }
        Visit(0, RematchRound.Empty, true, 0);
#if UNITY_EDITOR || AI272_MANAGED_RUNTIME
        VerifyRematchLayout();
#endif
        keys.Append(" rematch=1");
    }

#if UNITY_EDITOR || AI272_MANAGED_RUNTIME
    private static void VerifyRematchLayout()
    {
        foreach (var size in new[] { (Width: 360f, Height: 640f), (Width: 412f, Height: 915f), (Width: 915f, Height: 412f) })
        {
            var h = FirstMatchHud.Compute(size.Width, size.Height, new Rect(0, 0, size.Width, size.Height));
            foreach (var status in new[] { RematchStatus.Ready, RematchStatus.Requested, RematchStatus.Waiting, RematchStatus.OpponentLeft })
            {
                var layout = FirstMatchResultScreen.Compute(h, true, status);
                foreach (var control in new[] { layout.Menu, layout.Rematch, layout.CancelRematch })
                {
                    if (control.height == 0) continue;
                    if (control.height * h.Scale < 47.99f || control.width * h.Scale < 47.99f ||
                        control.xMin < 0 || control.xMax > h.Width || control.yMax > h.Height)
                        throw new InvalidOperationException("AI-272 result control is too small or outside the screen.");
                }
                if ((size.Width < size.Height && layout.Rows.Length != 8) ||
                    (layout.Rows.Length > 0 && layout.Menu.yMin < layout.Rows[7].yMax) ||
                    (size.Width > size.Height && status == RematchStatus.Waiting && layout.Rows.Length > 0))
                    throw new InvalidOperationException("AI-272 statistics table does not fit above the controls.");
                if (layout.Rematch.Overlaps(layout.Menu) || layout.CancelRematch.Overlaps(layout.RematchNote) ||
                    layout.RematchNote.Overlaps(layout.Menu) || layout.Bottom > h.Height ||
                    (layout.Rematch.height > 0) != FirstMatchResultScreen.OffersRematch(status) ||
                    (layout.CancelRematch.height > 0) != (status == RematchStatus.Waiting))
                    throw new InvalidOperationException("AI-272 result controls overlap or appear in the wrong state.");
            }
        }
    }
#endif
}
