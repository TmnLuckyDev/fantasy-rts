using System;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyAi301eRoomKits(System.Text.StringBuilder keys)
    {
        var setup = new RoomSetup();
        var warden = new HeroLoadout(1, new[] { 22, HeroTables.WarCry }, new[] { 1, 1 });
        var raider = new HeroLoadout(4, new[] { HeroTables.ArrowStorm, 39, 35 }, new[] { 1, 1, 1 });
        True(RoomHeroKits.TryEncode(1, warden, out var host, out _), "room_kits: host choice");
        True(RoomHeroKits.TryEncode(4, raider, out var guest, out _), "room_kits: guest choice");

        Equal(host, RoomHeroKits.Restore("human", 0, host), "room_kits: restore current choice");
        Equal("", RoomHeroKits.Restore("human", 1, host), "room_kits: stored choice keyed by hero");
        Equal("", RoomHeroKits.Restore("orc", 1, "damaged"), "room_kits: corrupt choice uses Standard");
        var previous = "1" + host.Substring(1);
        Equal(host, RoomHeroKits.Restore("human", 0, previous), "room_kits: previous save becomes a current offer");
        True(!RoomHeroKits.TryDecode("human", 0, previous, out _, out var reason), "room_kits: previous version cannot send its old offer");
        Equal("different_hero_rules", reason, "room_kits: previous version reason");
        var old = "0" + host.Substring(1);
        Equal("", RoomHeroKits.Restore("human", 0, old), "room_kits: stale choice uses Standard");
        True(!RoomHeroKits.TryDecode("human", 0, old, out _, out reason), "room_kits: refuse stale wire choice");
        Equal("different_hero_rules", reason, "room_kits: old rule reason");

        var unapproved = new HeroLoadout(1, new[] { HeroTables.WarCry, 24 }, new[] { 1, 1 });
        True(!RoomHeroKits.TryEncode(1, unapproved, out _, out reason), "room_kits: refuse unapproved skill");
        Equal("unapproved_rank_one_skill", reason, "room_kits: approval reason");
        True(HeroLoadoutRules.TryPack(unapproved, out var forged), "room_kits: pack illegal input directly");
        var illegal = "0:" + RoomHeroKits.RuleVersion + ":" + Convert.ToBase64String(forged) + "|1:" + guest;
        True(!RoomKitStart.TryRead(illegal, setup, RoomHeroKits.TryDecode, out _, out reason), "room_kits: refuse forged wire choice");
        Equal("Invalid host hero kit (unapproved_rank_one_skill).", reason, "room_kits: clear wire refusal");
        var forgedGuest = new HeroLoadout(4, new[] { HeroTables.ArrowStorm, 34 }, new[] { 1, 1 });
        True(HeroLoadoutRules.TryPack(forgedGuest, out forged), "room_kits: pack unapproved guest input directly");
        illegal = "0:" + host + "|1:" + RoomHeroKits.RuleVersion + ":" + Convert.ToBase64String(forged);
        True(!RoomKitStart.TryRead(illegal, setup, RoomHeroKits.TryDecode, out _, out reason), "room_kits: refuse forged guest choice");
        Equal("Invalid guest hero kit (not_in_pool).", reason, "room_kits: clear guest refusal");
        raider.Ranks[1] = 2;
        True(!RoomHeroKits.TryEncode(4, raider, out _, out reason), "room_kits: refuse rank two");
        Equal("rank_invalid", reason, "room_kits: rank reason");

        var mine = RoomKitStart.Offer(0, host);
        var theirs = RoomKitStart.Offer(1, guest);
        var text = mine + "|" + theirs;
        True(RoomKitStart.TryRead(text, setup, RoomHeroKits.TryDecode, out var agreed, out _), "room_kits: agree to both");
        True(agreed.KeepsChoice(0, mine) && agreed.KeepsChoice(1, theirs), "room_kits: both own choices present");
        Equal("4,2,35,39,0,1,1,1,0,0,0", string.Join(",", agreed.Loadouts[1]), "room_kits: canonical guest config");
        True(RoomKitStart.TryRead(mine + "|1:", setup, RoomHeroKits.TryDecode, out var replaced, out _), "room_kits: substituted kit is legal on its own");
        Equal("1:", replaced.RematchOffer(1), "room_kits: mixed rematch keeps the Standard hero");
        True(!replaced.KeepsChoice(1, theirs), "room_kits: guest declines substitution");
        True(!agreed.MatchesConfig(replaced.Heroes, replaced.Loadouts[0], replaced.Loadouts[1], true), "room_kits: decline changed runtime config");

        True(RoomKitStart.TryRead(agreed.RematchOffer(1) + "|" + agreed.RematchOffer(0),
            setup.SwapSeats(), RoomHeroKits.TryDecode, out var rematch, out _), "room_kits: rematch swaps offers");
        Equal(4, rematch.Loadouts[0][0], "room_kits: old guest now hosts");
        True(RoomKitStart.TryRead(text, setup, RoomHeroKits.TryDecode, out var rejoined, out _), "room_kits: recover frozen pair");
        True(agreed.MatchesConfig(rejoined.Heroes, rejoined.Loadouts[0], rejoined.Loadouts[1], true), "room_kits: rejoin config unchanged");
        True(RoomKitStart.TryRead("0:|1:", setup, RoomHeroKits.TryDecode, out var standard, out _), "room_kits: default pair");
        True(standard.MatchesConfig(new[] { 0, 1 }, null, null, true), "room_kits: default leaves both overrides null");
#if UNITY_EDITOR
        var baseline = new Quantum.RuntimeConfig
        {
            World = true, WorldMap = setup.Map, WorldRace0 = setup.Race0, WorldRace1 = setup.Race1,
            WorldComputerSeat1 = false, WorldNavRuleset = RoomSetup.Nav, WorldRuleset = "pvp1v1",
            WorldHeroes = new[] { 0, 1 }, WorldStandardKit = true
        };
        var current = AshAndIron.QuantumSim.Driver.QuantumMatchDriver.RoomConfig(setup, standard);
        current.Seed = baseline.Seed;
        Equal(UnityEngine.JsonUtility.ToJson(baseline), UnityEngine.JsonUtility.ToJson(current), "room_kits: default runtime config JSON bytes");
        // Online the config travels as JSON, which turns an absent kit into an empty list.
        var sent = UnityEngine.JsonUtility.FromJson<Quantum.RuntimeConfig>(UnityEngine.JsonUtility.ToJson(current));
        True(standard.MatchesConfig(sent.WorldHeroes, sent.WorldLoadout0, sent.WorldLoadout1, sent.WorldStandardKit), "room_kits: default pair survives the trip through the room");
        True(AshAndIron.QuantumSim.Driver.QuantumMatchDriver.MatchesRoomConfig(sent, setup, standard), "room_kits: room config survives the trip");
        sent.WorldStarting[0]++;
        True(!AshAndIron.QuantumSim.Driver.QuantumMatchDriver.MatchesRoomConfig(sent, setup, standard), "room_kits: a changed opening bank is refused");
        sent.WorldStarting[0]--;
        sent.WorldPopulationCap++;
        True(!AshAndIron.QuantumSim.Driver.QuantumMatchDriver.MatchesRoomConfig(sent, setup, standard), "room_kits: a changed cap is refused");
        sent.WorldPopulationCap--;
        sent.WorldNavRuleset = "oracle";
        True(!AshAndIron.QuantumSim.Driver.QuantumMatchDriver.MatchesRoomConfig(sent, setup, standard), "room_kits: a changed navigation ruleset is refused");
        True(!agreed.MatchesConfig(sent.WorldHeroes, sent.WorldLoadout0, sent.WorldLoadout1, sent.WorldStandardKit), "room_kits: a lost kit is noticed");
        var custom = AshAndIron.QuantumSim.Driver.QuantumMatchDriver.RoomConfig(setup, agreed);
        True(agreed.MatchesConfig(custom.WorldHeroes, custom.WorldLoadout0, custom.WorldLoadout1, custom.WorldStandardKit),
            "room_kits: both kits reach runtime config");
#endif
        keys.Append(" room_kits=1");
    }
}
