namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using AshAndIron.Game.View;
    using Photon.Client;
    using Photon.Realtime;
    using Quantum;

    public sealed partial class QuantumMatchDriver
    {
        const string KitRulesProperty = "kit-rules", KitOfferProperty = "kit", KitAckProperty = "kit-ok", KitStartProperty = "kit-start";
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
            ownKitOffer = ready ? previousKits?.RematchOffer(1 - LocalRoomSeat) ??
                RoomKitStart.Offer(localHero, RoundNumber == 0 ? kitFor?.Invoke(setup.RaceFor(LocalRoomSeat), localHero) : "") : null;
            guestKitAck = null;
            client.LocalPlayer.SetCustomProperties(new PhotonHashtable
            {
                { "rdy", ready ? 1 : 0 }, { KitOfferProperty, ownKitOffer ?? "" }, { KitAckProperty, "" }
            });
        }

        void AgreeAndStart()
        {
            var peer = RoomPeer();
            if (peer == null || !ReadyOf(client.LocalPlayer) || PlayerText(client.LocalPlayer, KitOfferProperty) != ownKitOffer) return;
            if (!ReadKitOffers(peer, isHost, out var candidate, out var why)) { AbandonStart(why); return; }
            int seat = LocalRoomSeat;
            if (!candidate.KeepsChoice(seat, ownKitOffer) ||
                (previousKits != null && (previousKits.RematchOffer(seat) is string old
                    ? !candidate.KeepsChoice(1 - seat, old) : candidate.Loadouts[1 - seat] != null)))
            { AbandonStart(KitChanged); return; }

            if (isHost)
            {
                if (PlayerText(peer, KitAckProperty) != candidate.Text) return;
            }
            else
            {
                if (guestKitAck != null && guestKitAck != candidate.Text) { AbandonStart(KitChanged); return; }
                if (guestKitAck == null)
                {
                    if (!client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { KitAckProperty, candidate.Text } })) return;
                    guestKitAck = candidate.Text;
                }
                if (!GoSeen) return;
                if (RoomText(KitStartProperty) != guestKitAck) { AbandonStart(KitChanged); return; }
            }

            kitStart = candidate;
            setup.Heroes = kitStart.Heroes;
            StartSim();
        }

        bool ReadRejoinKits(Player peer, bool host, out string why)
        {
            why = KitRulesMismatch;
            if (RoomText(KitRulesProperty) != kitRules) return false;
            if (!ReadKitOffers(peer, host, out var candidate, out why)) return false;
            if (RoomText(KitStartProperty) != candidate.Text || (kitStart != null && kitStart.Text != candidate.Text))
            { why = KitChanged; return false; }
            kitStart = candidate;
            setup.Heroes = kitStart.Heroes;
            return true;
        }

        bool AgreedConfig(RuntimeConfig cfg) => cfg != null && cfg.World && !cfg.WorldComputerSeat1 &&
            cfg.WorldMap == setup.Map && cfg.WorldRace0 == setup.Race0 && cfg.WorldRace1 == setup.Race1 &&
            cfg.WorldRuleset == "pvp1v1" &&
            kitStart.MatchesConfig(cfg.WorldHeroes, cfg.WorldLoadout0, cfg.WorldLoadout1, cfg.WorldStandardKit);
    }
}
