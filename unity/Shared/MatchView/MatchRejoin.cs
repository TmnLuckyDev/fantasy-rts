using System;
using System.Globalization;

namespace AshAndIron.Game.View
{
    public enum RejoinRecordStatus { Missing, Invalid, Incompatible, Expired, Usable }

    // An origin-local routing hint. A matching record grants neither a seat nor a result.
    public sealed class UnfinishedMatch
    {
        public const int RecordLifetimeSeconds = 90;
        const string Schema = "1";

        public string Room { get; }
        public Guid RoundId { get; }
        public Guid AnonymousUserId { get; }
        public string Region { get; }
        public string AppVersion { get; }
        public long ExpiresAtUnixSeconds { get; }

        UnfinishedMatch(string room, Guid roundId, Guid anonymousUserId, string region, string appVersion, long expires)
        {
            Room = room;
            RoundId = roundId;
            AnonymousUserId = anonymousUserId;
            Region = region;
            AppVersion = appVersion;
            ExpiresAtUnixSeconds = expires;
        }

        // Call after verified play has advanced. Joining and retrying must never refresh the hint.
        public static UnfinishedMatch FromVerifiedPlay(string room, Guid roundId, Guid anonymousUserId,
            string region, string appVersion, DateTimeOffset now)
        {
            if (!ValidRoom(room, roundId, out _) || region != "eu" || !IsLabel(appVersion) ||
                roundId == Guid.Empty || anonymousUserId == Guid.Empty)
                throw new ArgumentException("Rejoin requires a room, round, anonymous player, region and app version.");

            return new UnfinishedMatch(room, roundId, anonymousUserId, region, appVersion,
                now.ToUnixTimeSeconds() + RecordLifetimeSeconds);
        }

        public string Encode() => string.Join("|", Schema, RoomSetup.Version, AppVersion, Region, Room,
            RoundId.ToString("N"), AnonymousUserId.ToString("N"), ExpiresAtUnixSeconds.ToString(CultureInfo.InvariantCulture));

        public static RejoinRecordStatus Read(string encoded, string appVersion, DateTimeOffset now,
            out UnfinishedMatch match)
        {
            match = null;
            if (string.IsNullOrEmpty(encoded)) return RejoinRecordStatus.Missing;
            if (encoded.Length > 400) return RejoinRecordStatus.Invalid;
            var fields = encoded.Split('|');
            if (fields[0] != Schema) return RejoinRecordStatus.Incompatible;
            if (fields.Length != 8 || !IsLabel(fields[1]) || !IsLabel(fields[2]) ||
                fields[3] != "eu" ||
                !Guid.TryParseExact(fields[5], "N", out var round) || round == Guid.Empty || !ValidRoom(fields[4], round, out _) ||
                !Guid.TryParseExact(fields[6], "N", out var user) || user == Guid.Empty ||
                !long.TryParse(fields[7], NumberStyles.None, CultureInfo.InvariantCulture, out var expires))
                return RejoinRecordStatus.Invalid;

            if (fields[1] != RoomSetup.Version || fields[2] != appVersion)
                return RejoinRecordStatus.Incompatible;
            var seconds = now.ToUnixTimeSeconds();
            if (expires <= seconds) return RejoinRecordStatus.Expired;
            if (expires > seconds + RecordLifetimeSeconds) return RejoinRecordStatus.Invalid;

            match = new UnfinishedMatch(fields[4], round, user, fields[3], fields[2], expires);
            return RejoinRecordStatus.Usable;
        }

        // AI-482: seconds since the verified play that wrote this record; 0 when there is none to read. It works on an expired record too.
        public static long SecondsSinceVerified(string encoded, DateTimeOffset now)
        {
            if (string.IsNullOrEmpty(encoded) || encoded.Length > 400) return 0;
            var fields = encoded.Split('|');
            return fields.Length == 8 && long.TryParse(fields[7], NumberStyles.None, CultureInfo.InvariantCulture, out var expires)
                ? Math.Max(0, now.ToUnixTimeSeconds() - (expires - RecordLifetimeSeconds)) : 0;
        }

        public static bool TryReadRoomIdentity(string room, object round, object number, out Guid id, out int roundNumber)
        {
            id = Guid.Empty;
            roundNumber = -1;
            if (!(number is int n) || n < 0 || !(round is string text) || text.Length != 32 ||
                !Guid.TryParseExact(text, "N", out var parsed) || parsed == Guid.Empty || parsed.ToString("N") != text ||
                !ValidRoom(room, parsed, out bool rematch) || rematch != (n > 0)) return false;
            id = parsed;
            roundNumber = n;
            return true;
        }

        public static bool ValidRoom(string room, Guid round, out bool rematch)
        {
            rematch = room != null && room.Length == 44 && room == RoomCodes.RematchRoomName(round) && round != Guid.Empty;
            return rematch || (room != null && room.Length == 9 && room.StartsWith("ash-", StringComparison.Ordinal) &&
                RoomCodes.Valid(room.AsSpan(4)));
        }

        static bool IsLabel(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > 64) return false;
            foreach (char ch in value)
            {
                if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') ||
                    (ch >= '0' && ch <= '9') || ch == '-' || ch == '_' || ch == '.') continue;
                return false;
            }
            return true;
        }
    }

    public enum RejoinPhase { Menu, Requested, Interrupted, Joining, Syncing, Playing }
    public enum RejoinTerminal { None, Result, NoResult, Unavailable }

    public enum RejoinAction
    {
        ShowMenu, ClearAndShowMenu, OfferRejoin, StartRejoin, WaitToRetry, ShowReconnecting, ShowSyncing,
        Play, PlayWithOpponentAway, ClearAndShowResult, ClearAndShowNoResult, ClearAndShowUnavailable
    }

    public static class MatchRejoin
    {
        public const int SeatReservationSeconds = 60;

        // AI-482: why a player who could not get back has no result. The server may take 10 s to notice a drop, so the clock alone speaks only after that.
        public const int AwayTooLongSeconds = SeatReservationSeconds + 10;
        public const string Lost = "connection_lost", Missed = "missed", Away = "away";
        public const string MissedText = "You were away too long. The match went on without you.";
        public const string AwayText = "You were away too long to get back in. The result is not known here.";

        // seatRefused: the room itself says the seat is gone (no such returning player, or the other side has claimed the forfeit).
        public static string LostReason(bool seatRefused, double secondsAway) => seatRefused ? Missed : secondsAway >= AwayTooLongSeconds ? Away : Lost;

        // The adapter supplies the verified terminal outcome and peer presence. The retry gate
        // represents visibility, connectivity and backoff. Enter Joining before dispatching StartRejoin.
        public static RejoinAction Decide(RejoinPhase phase, RejoinRecordStatus record,
            RejoinTerminal terminal = RejoinTerminal.None, bool opponentAway = false, bool mayRetry = true)
        {
            switch (terminal)
            {
                case RejoinTerminal.Result: return RejoinAction.ClearAndShowResult;
                case RejoinTerminal.NoResult: return RejoinAction.ClearAndShowNoResult;
                case RejoinTerminal.Unavailable: return RejoinAction.ClearAndShowUnavailable;
            }

            if (phase == RejoinPhase.Playing)
                return opponentAway ? RejoinAction.PlayWithOpponentAway : RejoinAction.Play;
            if (phase == RejoinPhase.Menu)
            {
                if (record == RejoinRecordStatus.Usable) return RejoinAction.OfferRejoin;
                return record == RejoinRecordStatus.Missing ? RejoinAction.ShowMenu : RejoinAction.ClearAndShowMenu;
            }
            if (record != RejoinRecordStatus.Usable) return RejoinAction.ClearAndShowUnavailable;

            switch (phase)
            {
                case RejoinPhase.Requested:
                case RejoinPhase.Interrupted:
                    return mayRetry ? RejoinAction.StartRejoin : RejoinAction.WaitToRetry;
                case RejoinPhase.Joining: return RejoinAction.ShowReconnecting;
                case RejoinPhase.Syncing: return RejoinAction.ShowSyncing;
                default: throw new ArgumentOutOfRangeException(nameof(phase));
            }
        }
    }
}
