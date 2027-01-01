using System;

namespace AshAndIron.Game.View
{
    // AI-481: where the unfinished-match record lives (the Runtime sets the two delegates; a fixture swaps them). Holds one UnfinishedMatch text, nothing else.
    public static class RejoinStore
    {
        public static Func<string> Load = () => "";
        public static Action<string> Save = _ => { };
        public static string Text => Load() ?? "";
        public static void Clear() { if (Text.Length > 0) Save(""); }
    }

    // AI-481: keeps the record of one running round: written only once the verified tick has advanced, then every RefreshSeconds while it advances.
    public sealed class RejoinKeeper
    {
        public const double RefreshSeconds = 5;
        int firstTick = -1, savedTick;
        double savedAt;
        bool saved;

        public void Running(int verifiedTick, double now, Func<string> encode)
        {
            if (verifiedTick < 0) return;
            if (firstTick < 0) firstTick = verifiedTick;
            if (verifiedTick <= (saved ? savedTick : firstTick) || saved && now - savedAt < RefreshSeconds) return;
            RejoinStore.Save(encode());
            saved = true; savedTick = verifiedTick; savedAt = now;
        }

        // A result, surrender or leave: the record goes, and a later round starts over.
        public void Final() { firstTick = -1; saved = false; RejoinStore.Clear(); }
    }

    // AI-481: the other player's seat as the one who stayed sees it. Away keeps one deadline until they are back AND synced; then the seat is gone for good.
    public sealed class PeerSeat
    {
        public const double AbsentSeconds = 1; // an actor the server removed (leave or expired seat); today's rule
        double deadline = -1, absentSince = -1;
        string stampAtDrop = "";
        public bool Forfeited { get; private set; }
        public int SecondsLeft { get; private set; } = -1; // -1 = not away

        // seated: the actor is still in the room; active: connected; stamp: the peer writes a new one each time it has synced again.
        public void Step(bool seated, bool active, string stamp, double now)
        {
            if (Forfeited) return;
            stamp = stamp ?? "";
            if (!seated)
            {
                if (absentSince < 0) absentSince = now;
                if (now - absentSince >= AbsentSeconds) Forfeit();
                return;
            }
            absentSince = -1;
            if (deadline >= 0 && active && stamp.Length != 0 && stamp != stampAtDrop && now < deadline) deadline = -1;
            else if (deadline < 0 && !active) { deadline = now + MatchRejoin.SeatReservationSeconds; stampAtDrop = stamp; }
            if (deadline >= 0 && now >= deadline) { Forfeit(); return; }
            SecondsLeft = deadline < 0 ? -1 : (int)Math.Ceiling(deadline - now);
        }

        void Forfeit() { Forfeited = true; SecondsLeft = -1; }
    }

    // What a room session says about rejoining.
    public interface IRejoinSession
    {
        RejoinPhase Rejoin { get; } // Playing = nothing to do; Interrupted, Joining, Syncing = this player is on the way back
        int PeerSecondsLeft { get; } // -1 = the other player is here
    }
}
