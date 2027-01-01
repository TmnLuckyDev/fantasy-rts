namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using System.Linq;
    using AshAndIron.Game.View;
    using Photon.Client;
    using Photon.Realtime;
    using Quantum;

    public sealed partial class QuantumMatchDriver
    {
        const string KitRulesProperty = "kit-rules", KitOfferProperty = "kit", KitAckProperty = "kit-ok", KitStartProperty = "kit-start", RaceProperty = "race";
        const string KitRulesMismatch = "This room uses a different version of the hero kit rules.";
        const string KitChanged = "The hero kit agreement changed before the match started.";

        string kitRules, ownKitOffer, guestKitAck;
        Func<string, int, string> kitFor;
        RoomKitStart.Decoder decodeKit;
        RoomKitStart kitStart, previousKits;

        int LocalRoomSeat => isHost ? 0 : 1;

        static string PlayerText(Player player, string key)
        {
            var props = player?.CustomProperties;
            return props != null && props.ContainsKey(key) ? props[key] as string : null;
        }

        Player RoomPeer()
        {
            foreach (var player in client.CurrentRoom.Players.Values)
                if (!player.IsLocal && !player.IsInactive) return player;
            return null;
        }

        bool ReadKitOffers(Player peer, bool host, out RoomKitStart start, out string why)
        {
            var mine = PlayerText(client.LocalPlayer, KitOfferProperty);
            var theirs = PlayerText(peer, KitOfferProperty);
            var text = host ? mine + "|" + theirs : theirs + "|" + mine;
            return RoomKitStart.TryRead(text, setup, decodeKit, out start, out why);
        }

        void SetKitReady(bool ready)
        {
            ownKitOffer = ready ? previousKits?.RematchOffer(1 - LocalRoomSeat) ?? NewOffer() : null;
            guestKitAck = null;
            client.LocalPlayer.SetCustomProperties(new PhotonHashtable
            {
                { "rdy", ready ? 1 : 0 }, { KitOfferProperty, ownKitOffer ?? "" }, { KitAckProperty, "" }
            });
        }

        // AI-515: the race and hero as they are at the moment of READY.
        string NewOffer()
        {
            int hero = heroFor?.Invoke(localRace) == 1 ? 1 : 0;
            return RoomKitStart.Offer(hero, RoundNumber == 0 ? kitFor?.Invoke(localRace, hero) : "", localRace);
        }

        // The agreed races become the setup's, so the config, the colours and a returning player all read the same two.
        void TakeAgreed(RoomKitStart agreed)
        {
            kitStart = agreed; setup.Race0 = agreed.Races[0]; setup.Race1 = agreed.Races[1]; setup.Heroes = agreed.Heroes;
        }

        void AgreeAndStart()
        {
            var peer = RoomPeer();
            if (peer == null || !ReadyOf(client.LocalPlayer) || PlayerText(client.LocalPlayer, KitOfferProperty) != ownKitOffer) return;
            if (!ReadKitOffers(peer, isHost, out var candidate, out var why)) { AbandonStart(why); return; }
            int seat = LocalRoomSeat;
            if (!candidate.KeepsChoice(seat, ownKitOffer) || (RoundNumber > 0 && (candidate.Races[0] != setup.Race0 || candidate.Races[1] != setup.Race1)) ||
                (previousKits != null && (previousKits.RematchOffer(seat) is string old
                    ? !candidate.KeepsChoice(1 - seat, old) : candidate.Loadouts[1 - seat] != null)))
            { AbandonStart(KitChanged); return; }

            if (isHost)
            {
                if (PlayerText(peer, KitAckProperty) != candidate.Text) return;
            }
            else
            {
                if (!GoSeen)
                {
                    if (guestKitAck != candidate.Text &&
                        client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { KitAckProperty, candidate.Text } }))
                        guestKitAck = candidate.Text;
                    return;
                }
                if (guestKitAck != candidate.Text || RoomText(KitStartProperty) != candidate.Text)
                { AbandonStart(KitChanged); return; }
            }

            TakeAgreed(candidate);
            StartSim();
        }

        bool ReadRejoinKits(Player peer, bool host, out string why)
        {
            why = KitRulesMismatch;
            if (RoomText(KitRulesProperty) != kitRules) return false;
            if (!ReadKitOffers(peer, host, out var candidate, out why)) return false;
            if (RoomText(KitStartProperty) != candidate.Text || (kitStart != null && kitStart.Text != candidate.Text))
            { why = KitChanged; return false; }
            TakeAgreed(candidate);
            return true;
        }

        bool AgreedConfig(RuntimeConfig cfg) => MatchesRoomConfig(cfg, setup, kitStart);

        public static bool MatchesRoomConfig(RuntimeConfig cfg, RoomSetup setup, RoomKitStart kits)
        {
            if (cfg == null) return false;
            var expected = RoomConfig(setup, kits);
            return cfg.World == expected.World && cfg.WorldComputerSeat1 == expected.WorldComputerSeat1 &&
                cfg.WorldMap == expected.WorldMap && cfg.WorldRace0 == expected.WorldRace0 && cfg.WorldRace1 == expected.WorldRace1 &&
                cfg.WorldRuleset == expected.WorldRuleset && cfg.WorldNavRuleset == expected.WorldNavRuleset &&
                cfg.WorldNavGroupCap == expected.WorldNavGroupCap && cfg.WorldPopulationCap == expected.WorldPopulationCap &&
                cfg.WorldDifficulty == expected.WorldDifficulty && cfg.WorldProgression == expected.WorldProgression &&
                SameRoomValues(cfg.WorldStarting, expected.WorldStarting) && SameRoomValues(cfg.WorldStock, expected.WorldStock) &&
                SameRoomValues(cfg.WorldWorkers, expected.WorldWorkers) &&
                kits.MatchesConfig(cfg.WorldHeroes, cfg.WorldLoadout0, cfg.WorldLoadout1, cfg.WorldStandardKit);
        }

        static bool SameRoomValues(int[] values, int[] expected) => values != null && values.SequenceEqual(expected);
    }
}
