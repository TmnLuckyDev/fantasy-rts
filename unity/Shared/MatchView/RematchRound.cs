using System;
using System.Globalization;

namespace AshAndIron.Game.View
{
    public enum RematchStatus { Unavailable, Ready, Waiting, Requested, Starting, Failed, OpponentLeft, ConnectionLost }

    // One finished match's votes. The transport applies proposals in revision order and
    // publishes only the accepted snapshot. The launch authority is always the old seat 0.
    public sealed class RematchRound
    {
        public static readonly RematchRound Empty = new RematchRound(0, 0, Guid.Empty, 0);

        public int Revision { get; }
        public int Votes { get; }
        public Guid MatchId { get; }
        public int Seed { get; }
        public bool Committed => MatchId != Guid.Empty;

        RematchRound(int revision, int votes, Guid matchId, int seed)
        {
            Revision = revision;
            Votes = votes;
            MatchId = matchId;
            Seed = seed;
        }

        public bool Voted(int seat) => (seat == 0 || seat == 1) && (Votes & (1 << seat)) != 0;

        public RematchStatus Status(int seat, bool ended, bool connected, bool opponentPresent)
        {
            if (!ended) return RematchStatus.Unavailable;
            if (!connected) return RematchStatus.ConnectionLost;
            if (!opponentPresent) return RematchStatus.OpponentLeft;
            if (Committed) return RematchStatus.Starting;
            if (Voted(seat)) return RematchStatus.Waiting;
            return Voted(1 - seat) ? RematchStatus.Requested : RematchStatus.Ready;
        }

        public RematchRound Vote(int seat, bool vote, bool ended, bool connected, bool opponentPresent)
        {
            if (seat < 0 || seat > 1 || !ended || !connected || !opponentPresent || Committed || vote == Voted(seat)) return this;
            var bit = 1 << seat;
            return new RematchRound(Revision + 1, vote ? Votes | bit : Votes & ~bit, Guid.Empty, 0);
        }

        public RematchRound Commit(int seat, Guid matchId, int seed, bool ended, bool connected, bool opponentPresent)
        {
            if (seat != 0 || Votes != 3 || Committed || !ended || !connected || !opponentPresent || matchId == Guid.Empty || seed <= 0) return this;
            return new RematchRound(Revision + 1, Votes, matchId, seed);
        }

        public string Encode() => FormattableString.Invariant($"{Revision}|{Votes}|{MatchId:N}|{Seed}");

        public static bool TryParse(string text, out RematchRound round)
        {
            round = null;
            var p = (text ?? "").Split('|');
            if (p.Length != 4 ||
                !int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out int revision) ||
                !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int votes) || votes > 3 ||
                !Guid.TryParseExact(p[2], "N", out var id) ||
                !int.TryParse(p[3], NumberStyles.None, CultureInfo.InvariantCulture, out int seed)) return false;
            if (id == Guid.Empty ? seed != 0 : votes != 3 || seed == 0) return false;
            round = new RematchRound(revision, votes, id, seed);
            return true;
        }
    }

    public interface IRematchSession
    {
        RematchStatus RematchStatus { get; }
        int RoundNumber { get; }
        Guid MatchId { get; }
        int Seed { get; }
        int ResultTick { get; }
        void VoteRematch(bool vote);
        IRoomSession TakeRematch();
    }
}
