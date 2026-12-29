using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyPrivateRooms(StringBuilder keys)
    {
        var source = File.ReadAllText("Assets/QuantumSim/Driver/QuantumMatchDriver.cs");
        // Both connect paths must receive the private options before sending matchmaking.
        const string connection = @"a\.CustomRoomOptions = RoomOptionsFor\(RoundNumber > 0, a\.CustomProperties\);[^\r\n]*\s+" +
            @"if \(RoundNumber > 0\) ConfigureRematchConnection\(ref a\);\s+" +
            @"var c = RoundNumber == 0 \? await MatchmakingExtensions\.ConnectToRoomAsync\(a\)\s+" +
            @": await MatchmakingExtensions\.ConnectToRoomAsync\(a, client\);";
        const string options = @"RoomOptionsFor\(bool rematch, PhotonHashtable properties\) => new RoomOptions\s*\{\s*IsVisible = false,";
        if (!Regex.IsMatch(source, connection) || !Regex.IsMatch(source, options))
            throw new InvalidOperationException("private_rooms: opening and rematch rooms must be invisible at creation");

        keys.Append(" private_rooms=1");
    }
}
