using System;
using System.Globalization;
using System.Linq;
using System.Text;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using Photon.Deterministic;
using Quantum;

static class Program
{
    static int checks;
    static readonly string Long = new string('|', 100_000);

    static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }

    static int Run(string[] args)
    {
        Invite();
        Setup();
        Config();
        Kits();
        Rejoin();
        Rematch();
        Commands();
        Console.WriteLine($"AI569_ROOM_INPUT_OK checks={checks}");
        return 0;
    }

    static void Check(bool ok, string description)
    {
        if (!ok) throw new InvalidOperationException(description);
        checks++;
    }

    static void Invite()
    {
        const string page = "https://example.test/play";
        const string fixtureCode = "K7MQ2";
        var address = RoomInvite.Build(page + "?private=1#old", fixtureCode);
        Check(RoomInvite.Parse(address, out var code) == InviteKind.Good && code == fixtureCode, "built invite round trip");
        Check(RoomInvite.Parse("#room=" + fixtureCode, out code) == InviteKind.Good && code == fixtureCode, "browser fragment");
        foreach (string input in new[] { null, "", "#", "#r", "#room", "?room=" + fixtureCode })
            Check(RoomInvite.Parse(input, out code) == InviteKind.None && code == "", "missing or unrelated invite");
        foreach (string input in new[] { "", "ABCD", "ABCD0", "abcde", "ABCDK", "ABC%44E", "ABC\nE", "<script>", fixtureCode + "&x=y", Long })
            Check(RoomInvite.Parse("#room=" + input, out code) == InviteKind.Bad && code == "", "malformed invite");
        foreach (string input in new[] { null, "http://", "javascript:alert(1)", "https://name@example.test", "https://example.test/\n", Long })
            Check(RoomInvite.Build(input, fixtureCode) == "", "unshareable page");
        Check(RoomCodes.Normalize("ab c-d2e" + Long) == "ABCD2", "keypad normalization");
    }

    static void Setup()
    {
        var setup = new RoomSetup { Map = "twinmere-basin", Race0 = "dwarf", Race1 = "undead", Cap = 2000, Gold = 100000 };
        string encoded = setup.Encode("test-rules");
        var prior = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "en-US", "ar-SA", "th-TH" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Check(RoomSetup.TryParse(encoded, out var result, out _, "test-rules") && result.Encode("test-rules") == encoded,
                    "setup is culture independent");
                foreach (string input in new[] { null, "", Long, encoded + "|extra", encoded.Replace(RoomSetup.Version, "b7-2"),
                    encoded.Replace("twinmere-basin", "unknown"), encoded.Replace("dwarf", "<tag>"), encoded.Replace("|2000|", "|2001|"),
                    encoded.Replace("|2000|", "|9|"), encoded.Replace("|2000|", "|+2000|"), encoded.Replace("|2000|", "|02000|"),
                    encoded.Replace("|2000|", "|2\0|"), encoded.Replace("|100000|", "|-1|"), encoded.Replace("|100000|", "|2147483648|"),
                    encoded.Replace("|100000|", "|100001|"), encoded.Replace("|skirmish|", "|oracle|") })
                    Check(!RoomSetup.TryParse(input, out var rejected, out _, "test-rules") && rejected == null, "malformed or unsupported setup");
                Check(!RoomSetup.TryParse(encoded, out _, out _, "old-rules"), "old rules fingerprint");
            }
        }
        finally { CultureInfo.CurrentCulture = prior; }
        Check(FirstMatchRaces.AllRaceIds.All(RoomSetup.KnownRace), "all game races are accepted");
    }

    static void Config()
    {
        var expected = new RuntimeConfig { World = true, WorldComputerSeat1 = false, WorldRuleset = "pvp1v1", WorldNavRuleset = "skirmish", Seed = 42 };
        RuntimeConfig Candidate() => new RuntimeConfig { World = true, WorldComputerSeat1 = false, WorldRuleset = "pvp1v1", WorldNavRuleset = "skirmish", Seed = 42 };
        Check(Candidate().MatchesRoomWorld(expected, 42), "both clients accept the approved config");
        Check(!Candidate().MatchesRoomWorld(null, 42), "missing approved config");
        foreach (Action<RuntimeConfig> change in new Action<RuntimeConfig>[]
        {
            c => c.World = false, c => c.WorldComputerSeat1 = true, c => c.WorldProgression = true,
            c => c.WorldMap = Long, c => c.WorldRace0 = null, c => c.WorldRace1 = "unknown", c => c.WorldRuleset = null,
            c => c.WorldDifficulty = "easy", c => c.WorldNavRuleset = "oracle", c => c.WorldNavGroupCap = int.MaxValue,
            c => c.WorldPopulationCap = 0, c => c.Seed = 43, c => c.WorldStarting = null,
            c => c.WorldStarting = new[] { -1, 0, 0 }, c => c.WorldStock = new[] { 1, 0, 0 }, c => c.WorldWorkers = new[] { 100 }
        })
        {
            var candidate = Candidate();
            change(candidate);
            Check(!candidate.MatchesRoomWorld(expected, 42), "runtime config cannot override agreed room settings");
        }
    }

    static void Kits()
    {
        var setup = new RoomSetup();
        foreach (string input in new[] { null, "", Long, "0:", "2:|1:", "0:@<tag>|1:", "0:@human@orc|1:", "0:|1:|0:", "0:|1:invalid" })
            Check(!RoomKitStart.TryRead(input, setup, RoomHeroKits.TryDecode, out var rejected, out _) && rejected == null,
                "malformed or unauthorized hero offer");
        Check(!RoomKitStart.TryRead("0:|1:", null, RoomHeroKits.TryDecode, out _, out _), "missing setup");
        Check(!RoomKitStart.TryRead("0:|1:", setup, null, out _, out _), "missing decoder");
        Check(RoomHeroKits.Restore("human", 0, "1" + RoomHeroKits.RuleVersion.Substring(1) + ":" + Long) == "", "oversized old kit save");
        var keys = new StringBuilder();
        FirstMatchFixtureVerifier.RunKits(keys);
        Check(keys.ToString().Contains("room_kits=1"), "existing custom kit and approval fixture");
    }

    static void Rejoin()
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1760000000);
        var round = Guid.ParseExact("11111111111111111111111111111111", "N");
        var user = Guid.ParseExact("22222222222222222222222222222222", "N");
        const string version = "1.2.3";
        string room = RoomCodes.RoomName("K7MQ2");
        string record = UnfinishedMatch.FromVerifiedPlay(room, round, user, "eu", version, now).Encode();
        Check(UnfinishedMatch.Read(record, version, now, out _) == RejoinRecordStatus.Usable, "current record");
        Check(UnfinishedMatch.Read(record.Replace(room, RoomCodes.RematchRoomName(round)), version, now, out _) == RejoinRecordStatus.Usable, "rematch record");
        Check(UnfinishedMatch.Read(null, version, now, out _) == RejoinRecordStatus.Missing, "missing record");
        Check(UnfinishedMatch.Read(record, version, now.AddSeconds(90), out _) == RejoinRecordStatus.Expired, "expired record");
        Check(UnfinishedMatch.Read(record.Replace(RoomSetup.Version, "b7-2"), version, now, out _) == RejoinRecordStatus.Incompatible, "older room record");
        foreach (string input in new[] { Long, record + "|extra", record.Replace("|eu|", "|other|"), record.Replace(room, "unrelated-room"),
            record.Replace(room, RoomCodes.RematchRoomName(user)), record.Replace(room, "ash-invalid"),
            record.Replace(user.ToString("N"), Guid.Empty.ToString("N")), record.Substring(0, record.LastIndexOf('|') + 1) + long.MaxValue })
            Check(UnfinishedMatch.Read(input, version, now, out var loaded) == RejoinRecordStatus.Invalid && loaded == null, "bad record");
        Check(UnfinishedMatch.SecondsSinceVerified(Long, now) == 0, "bounded stale-record lookup");
        string roundText = round.ToString("N");
        Check(UnfinishedMatch.TryReadRoomIdentity(room, roundText, 0, out var actual, out int number) &&
            actual == round && number == 0, "opening room identity");
        Check(UnfinishedMatch.TryReadRoomIdentity(RoomCodes.RematchRoomName(round), roundText, 1, out _, out _), "rematch room identity");
        foreach (var (badRoom, badRound, badNumber) in new (string, object, object)[]
        {
            (room, Long, 0), (room, null, 0), (room, round, 0), (room, roundText, null), (room, roundText, "0"),
            (room, roundText, -1), (room, roundText, 1), (RoomCodes.RematchRoomName(user), roundText, 1), (null, roundText, 0)
        }) Check(!UnfinishedMatch.TryReadRoomIdentity(badRoom, badRound, badNumber, out _, out _), "invalid room identity");
        var seat = new PeerSeat();
        seat.Step(true, false, "original", 0);
        seat.Step(true, true, null, 2);
        Check(seat.SecondsLeft == 58, "missing sync cannot reset a seat");
        seat.Step(true, true, "new", 3);
        Check(seat.SecondsLeft == -1, "new sync recovers a live seat");
    }

    static void Rematch()
    {
        var id = Guid.ParseExact("33333333333333333333333333333333", "N");
        string valid = RematchRound.Empty.Vote(0, true, true, true, true).Vote(1, true, true, true, true)
            .Commit(0, id, 42, true, true, true).Encode();
        foreach (string input in new[] { null, "", Long, valid + "|extra", "0|3|" + id.ToString("N") + "|42",
            "4|3|" + id.ToString("N") + "|42", "2147483647|3|" + id.ToString("N") + "|42", valid.Replace("|42", "|0") })
            Check(!RematchRound.TryParse(input, out _), "malformed rematch");
        Check(RematchRound.TryParse(valid, out var commit), "normal rematch commit");
        var round = Guid.ParseExact("44444444444444444444444444444444", "N");
        string proposal = commit.EncodeFor(round);
        bool Read(string text, bool ended = true, bool vote = true, string sent = null, int seed = 0) =>
            RematchRound.TryReadCommit(text, round, seed, ended, vote, sent, out _);
        Check(!Read(proposal, ended: false), "commit during active match");
        Check(!Read(proposal, vote: false), "commit without own vote");
        Check(!Read(proposal, sent: "different"), "commit disagrees with host's proposal");
        Check(!Read(commit.EncodeFor(id)), "commit from a stale round");
        Check(!Read(proposal.Replace(id.ToString("N"), round.ToString("N"))), "reused round");
        Check(!Read(proposal, seed: 42), "reused seed");
        Check(!Read(proposal.Replace("|3|3|", "|5|3|")), "forged revision");
        Check(!Read(Long), "oversized proposal");
        Check(Read(proposal, sent: proposal) && Read(proposal), "both seats accept the authorized commit");
        var keys = new StringBuilder();
        FirstMatchFixtureVerifier.RunRematchRules(keys);
        Check(keys.ToString().Contains("rematch=1"), "existing rematch transitions");
    }

    static void Commands()
    {
        static OrderCommand Read(byte[] bytes)
        {
            var stream = new BitStream(bytes);
            stream.Reading = true;
            var order = new OrderCommand();
            order.Serialize(stream);
            return order;
        }

        static byte[] Write(OrderCommand order)
        {
            var stream = new BitStream(order.WireBytes()) { Writing = true };
            order.Serialize(stream);
            return stream.ToArray();
        }

        var valid = OrderCommand.Of(new SimOrder(SimKind.IssueGroup, new[] { 4, 5, 6, 2, 1 }, 16, -1, 0, "Move"));
        byte[] wire = Write(valid);
        byte[] original = { 99, 1, 32, 1, 4, 77, 111, 118, 101, 10, 8, 4, 9, 0, 3, 0 };
        Check(wire.SequenceEqual(original), "valid wire bytes match existing format");
        var result = Read(wire);
        Check(!result.Bad && result.Ids.SequenceEqual(valid.Ids) && result.X == 16 && result.Y == -1 && result.Extra == "Move", "valid order round trip");
        for (int n = 0; n < wire.Length; n++)
            Check(Read(wire.Take(n).ToArray()).Bad, "truncated order");
        foreach (byte[] forged in new byte[][]
        {
            new byte[] { 128, 21 },                           // unknown flag
            new byte[] { 1, 21, 128, 128, 128, 128, 16 },      // high bits of int32
            new byte[] { 1, 21, 128, 128, 128, 128, 128 },     // unterminated varint
            new byte[] { 1, 21, 128, 0 },                     // overlong zero
            new byte[] { 32, 1, 41 },                         // oversized extra
            new byte[] { 32, 1, 1, 255 },                     // non-ASCII extra
            new byte[] { 64, 1, 226, 18 },                    // 1201 actors
            new byte[] { 64, 1, 2, 2, 254, 255, 255, 255, 15 }, // int.MaxValue run length
            new byte[] { 64, 1, 4, 254, 255, 255, 255, 15, 2 }, // end outside int32
            new byte[] { 64, 1, 2, 1, 0 },                    // negative actor
            new byte[] { 64, 1, 4, 2, 0, 0 }                  // missing later run length
        })
        {
            var a = Read(forged);
            var b = Read(forged);
            Check(a.Bad && b.Bad && a.Ids.Length == 0 && b.Ids.Length == 0, "both readers reject malformed packet");
        }

        var random = new Random(569);
        for (int i = 0; i < 2048; i++)
        {
            var packet = new byte[random.Next(80)];
            random.NextBytes(packet);
            var a = Read(packet);
            var b = Read(packet);
            Check(a.Bad == b.Bad && a.Kind == b.Kind && a.X == b.X && a.Y == b.Y && a.X2 == b.X2 && a.Y2 == b.Y2 &&
                a.Target == b.Target && a.Extra == b.Extra && a.Ids.SequenceEqual(b.Ids), "room command decoding agrees across readers");
        }

        var large = OrderCommand.Of(new SimOrder(SimKind.IssueGroup, Enumerable.Range(1, 1200).ToArray(), int.MinValue, int.MaxValue, extra: "Move"));
        var roundTrip = Read(Write(large));
        Check(!roundTrip.Bad && roundTrip.X == int.MinValue && roundTrip.Y == int.MaxValue && roundTrip.Ids.Length == 1200, "bounds survive decoding");
        var badWriter = Read(Write(new OrderCommand { Kind = 277, Extra = new string('A', 41) }));
        Check(badWriter.Kind >= SimKind.Count, "writer cannot truncate invalid kind into Surrender");
    }
}

public static partial class FirstMatchFixtureVerifier
{
    public static void RunKits(StringBuilder keys) => VerifyAi301eRoomKits(keys);
    public static void RunRematchRules(StringBuilder keys) => VerifyRematch(keys);
    static void True(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }
    static void Equal<T>(T expected, T actual, string description) => True(Equals(expected, actual), description);
}

// The Unity SDK's partial supplies Seed. The lab compiles the actual room config checks without loading Unity.
namespace Quantum
{
    public partial class RuntimeConfig { public int Seed; }
}
