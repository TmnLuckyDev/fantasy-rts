using System;
using System.Globalization;

namespace AshAndIron.Game.View
{
    public enum RematchStatus { Unavailable, Ready, Waiting, Requested, Starting, Failed, OpponentLeft, ConnectionLost }

    // One finished match's votes. The transport applies proposals in revision order and
    // publishes only the accepted snapshot. The launch authority is always the old seat 0.
    public sealed class RematchRound
    {
        public const int MaxRevision = 4096;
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
            if (Committed) return RematchStatus.Starting;
            return StatusFor(Voted(seat), Voted(1 - seat), ended, connected, opponentPresent);
        }

        public static RematchStatus StatusFor(bool localVote, bool peerVote, bool ended, bool connected, bool opponentPresent)
        {
            if (!ended) return RematchStatus.Unavailable;
            if (!connected) return RematchStatus.ConnectionLost;
            if (!opponentPresent) return RematchStatus.OpponentLeft;
            if (localVote) return RematchStatus.Waiting;
            return peerVote ? RematchStatus.Requested : RematchStatus.Ready;
        }

        public RematchRound Vote(int seat, bool vote, bool ended, bool connected, bool opponentPresent)
        {
            if (seat < 0 || seat > 1 || !ended || !connected || !opponentPresent || Committed || Revision >= MaxRevision - 1 || vote == Voted(seat)) return this;
            var bit = 1 << seat;
            return new RematchRound(Revision + 1, vote ? Votes | bit : Votes & ~bit, Guid.Empty, 0);
        }

        public RematchRound Commit(int seat, Guid matchId, int seed, bool ended, bool connected, bool opponentPresent)
        {
            if (seat != 0 || Votes != 3 || Committed || Revision >= MaxRevision || !ended || !connected || !opponentPresent || matchId == Guid.Empty || seed <= 0) return this;
            return new RematchRound(Revision + 1, Votes, matchId, seed);
        }

        public string Encode() => FormattableString.Invariant($"{Revision}|{Votes}|{MatchId:N}|{Seed}");

        public string EncodeFor(Guid roundId) => roundId.ToString("N") + "|" + Encode();

        public static bool TryReadCommit(string text, Guid roundId, int seed, bool ended,
            bool localVote, string proposedCommit, out RematchRound commit)
        {
            commit = null;
            if (!ended || !localVote || roundId == Guid.Empty || text == null || text.Length > 93 ||
                !text.StartsWith(roundId.ToString("N") + "|", StringComparison.Ordinal) ||
                (proposedCommit != null && text != proposedCommit) || !TryParse(text.Substring(33), out var parsed) ||
                !parsed.Committed || parsed.Revision != 3 || parsed.MatchId == roundId || parsed.Seed == seed) return false;
            commit = parsed;
            return true;
        }

        public static bool TryParse(string text, out RematchRound round)
        {
            round = null;
            if (string.IsNullOrEmpty(text) || text.Length > 60) return false;
            var p = text.Split('|');
            if (p.Length != 4 ||
                !int.TryParse(p[0], NumberStyles.None, CultureInfo.InvariantCulture, out int revision) ||
                !int.TryParse(p[1], NumberStyles.None, CultureInfo.InvariantCulture, out int votes) || votes > 3 ||
                !Guid.TryParseExact(p[2], "N", out var id) ||
                !int.TryParse(p[3], NumberStyles.None, CultureInfo.InvariantCulture, out int seed)) return false;
            int voteCount = (votes & 1) + (votes >> 1);
            if (revision > MaxRevision ||
                (id == Guid.Empty ? seed != 0 || revision == MaxRevision : votes != 3 || seed == 0)) return false;
            int votesRevision = id == Guid.Empty ? revision : revision - 1;
            if (votesRevision < voteCount || (votesRevision - voteCount) % 2 != 0) return false;
            var parsed = new RematchRound(revision, votes, id, seed);
            if (parsed.Encode() != text) return false;
            round = parsed;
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
