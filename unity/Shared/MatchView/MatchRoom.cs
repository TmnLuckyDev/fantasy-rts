using System;

namespace AshAndIron.Game.View
{
    // AI-253a: the room-code match (D-256-01, friend match, unranked). Pure data and text, no Photon types: the Runtime's lobby and the Quantum driver meet here.
    public enum RoomPhase { None = 0, Connecting = 1, Waiting = 2, Lobby = 3, Starting = 4, Running = 5, Failed = 6 }
    // Waiting: in the room alone. Lobby: both players are in, not both ready. Starting: both ready, the simulation is being started. Running: the session runs and the local slot is known.

    // AI-470: when a first round that both players readied for is given up. Rematches have their own limits.
    public static class OpeningStart
    {
        public const float Seconds = 40f; // a slow phone still builds the world; CANCEL is there all the time
        public const string PeerLeft = "The other player left before the match started.", TooLong = "The match did not start. Please try again.";
        // null = keep waiting
        public static string Failure(int players, float now, float deadline) => players < 2 ? PeerLeft : now >= deadline ? TooLong : null;
    }

    // AI-478: only the creator can start a first round, so a room the creator has left is over for whoever is in it or joins it afterwards.
    public static class RoomHost
    {
        public const string Property = "by";      // a room property written at creation: the creator's actor number
        public const int CreatorActor = 1;        // the server numbers the players of a new room from 1, so the creator is always 1
        public const string Left = "The host left. Cancel and ask for a new code.";
        // Only for a guest of a first round that is not running: a rematch is a new room with swapped seats, and a running match has its own rule.
        // `seated` says whether an actor is still in the room, away for a moment or not.
        public static bool Gone(bool host, int round, RoomPhase phase, bool hasCreator, bool seated) =>
            !host && round == 0 && phase != RoomPhase.Running && hasCreator && !seated;
    }

    // A room code: 5 characters from an alphabet without the ambiguous ones (no I, L, O, 0, 1), typed on a keypad or read aloud.
    public static class RoomCodes
    {
        public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        public const int Length = 5;
        public static string New(Random r = null)
        {
            r = r ?? new Random(Guid.NewGuid().GetHashCode() ^ Environment.TickCount);
            var c = new char[Length]; for (int i = 0; i < Length; i++) c[i] = Alphabet[r.Next(Alphabet.Length)];
            return new string(c);
        }
        // Upper case, characters outside the alphabet dropped, cut at Length. "ab c-d2e" -> "ABCD2".
        public static string Normalize(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var b = new System.Text.StringBuilder();
            foreach (var ch in s.ToUpperInvariant()) if (Alphabet.IndexOf(ch) >= 0 && b.Length < Length) b.Append(ch);
            return b.ToString();
        }
        public static bool Valid(string s) => s != null && s.Length == Length && Normalize(s) == s;
        // A short, many-to-one diagnostic tag lets both seats correlate room events.
        public static string LogTag(string code)
        {
            if (!Valid(code)) return "-";
            int tag = 0;
            foreach (char ch in code) tag = (tag * 31 + Alphabet.IndexOf(ch)) & 255;
            return tag.ToString("x2", System.Globalization.CultureInfo.InvariantCulture);
        }

        public static string RoomName(string code) => "ash-" + code; // the Photon room name; the prefix keeps a code apart from the spike rooms
        public static string RematchRoomName(Guid matchId) => "ash-rematch-" + matchId.ToString("N");
    }

    // What the room creator decides once: the map, both races, the economy numbers and the nav ruleset. It travels as one text in the room's custom properties; the joiner reads it.
    public sealed class RoomSetup
    {
        public const string Version = "b7-1", Nav = "skirmish"; // PvP rooms always play Skirmish (AI-278 decision 4); the version is a handshake: a different build refuses the room
        public string Map = "first-land", Race0 = "human", Race1 = "orc";
        public int Cap, Gold, Wood, Stone; // 0 = the rule default
        // AI-459: the starting heroes by seat, filled by the session when the match starts (each player sends their own as a player property; not in the text).
        public int[] Heroes;

        public string Encode(string rulesFingerprint = "") => string.Join("|", new[] { Version, Map, Race0, Race1, Cap.ToString(), Gold.ToString(), Wood.ToString(), Stone.ToString(), Nav, rulesFingerprint });
        public static bool TryParse(string text, out RoomSetup s, out string error, string rulesFingerprint = "")
        {
            s = null; error = "";
            var p = (text ?? "").Split('|');
            if (p.Length < 9) { error = "This room has no match setup."; return false; }
            if (p[0] != Version) { error = "This room was made by a different version of the game."; return false; }
            var r = new RoomSetup { Map = p[1], Race0 = p[2], Race1 = p[3] };
            if (!int.TryParse(p[4], out r.Cap) || !int.TryParse(p[5], out r.Gold) || !int.TryParse(p[6], out r.Wood) || !int.TryParse(p[7], out r.Stone)) { error = "This room has an unreadable match setup."; return false; }
            if (p[8] != Nav || p.Length != 10 || p[9] != rulesFingerprint) { error = "This room uses other rules."; return false; }
            s = r; return true;
        }
        public string RaceFor(int slot) => slot == 1 ? Race1 : Race0;
        public string OtherRaceFor(int slot) => slot == 1 ? Race0 : Race1;
        public RoomSetup SwapSeats() => new RoomSetup { Map = Map, Race0 = Race1, Race1 = Race0, Cap = Cap, Gold = Gold, Wood = Wood, Stone = Stone };
    }

    // AI-515: each player chooses their own race in the room, until they are ready. The setup's two races are only the ones both were ready with.
    public interface IRoomChoice
    {
        string LocalRace { get; }     // null = not known yet
        string OpponentRace { get; }  // null = nobody else is here
        void SetRace(string race);    // ignored while ready, starting or running
    }

    // A session that lives in a room. The Quantum driver implements it next to IMatchSession; the lobby drives it before the match and the Runtime adopts it when Phase is Running.
    public interface IRoomSession : IMatchSession
    {
        RoomPhase Phase { get; }
        string RoomCode { get; }
        bool IsHost { get; }
        int Players { get; }
        bool LocalReady { get; }
        bool OpponentReady { get; }
        RoomSetup Setup { get; }   // null until the room is joined (the creator's own setup from the start)
        int Slot { get; }          // the player slot the session assigned (= the seat), -1 until known
        string Error { get; }      // the failure text when Phase is Failed
        bool OpponentLeft { get; } // the other player left a running match
        void SetReady(bool ready);
    }
}
