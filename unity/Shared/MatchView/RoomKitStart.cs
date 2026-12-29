using System;

namespace AshAndIron.Game.View
{
    // One ready offer is owned by each seat. An acknowledgement covers the exact pair,
    // including the hero picks, in host/guest order.
    public sealed class RoomKitStart
    {
        public delegate bool Decoder(string race, int heroPick, string code, out int[] packed, out string error);
        public string Text { get; }
        public string[] Offers { get; }
        public int[] Heroes { get; }
        public int[][] Loadouts { get; }

        RoomKitStart(string text, string[] offers, int[] heroes, int[][] loadouts)
        { Text = text; Offers = offers; Heroes = heroes; Loadouts = loadouts; }

        public static string Offer(int hero, string code) => (hero == 1 ? "1:" : "0:") + code;

        public static bool TryRead(string text, RoomSetup setup, Decoder decode, out RoomKitStart start, out string error)
        {
            start = null;
            error = "The room has an unreadable hero kit agreement.";
            if (text == null || text.Length > 96) return false;
            var offers = text.Split('|');
            if (offers.Length != 2) return false;
            var heroes = new int[2];
            var loadouts = new int[2][];
            for (int seat = 0; seat < 2; seat++)
            {
                var offer = offers[seat];
                string who = seat == 0 ? "host" : "guest";
                if (offer.Length < 2 || (offer[0] != '0' && offer[0] != '1') || offer[1] != ':')
                { error = "Invalid " + who + " hero kit (malformed_offer)."; return false; }
                heroes[seat] = offer[0] - '0';
                if (!decode(setup.RaceFor(seat), heroes[seat], offer.Substring(2), out loadouts[seat], out var reason))
                { error = "Invalid " + who + " hero kit (" + reason + ")."; return false; }
            }
            start = new RoomKitStart(text, offers, heroes, loadouts);
            error = "";
            return true;
        }

        public bool KeepsChoice(int seat, string ownOffer) => Offers[seat] == ownOffer;

        // If either player chose a kit, preserve both offers. Standard-only rooms keep the existing hero roll.
        public string RematchOffer(int oldSeat) => Loadouts[0] == null && Loadouts[1] == null ? null : Offers[oldSeat];

        public bool MatchesConfig(int[] heroes, int[] loadout0, int[] loadout1, bool standard) =>
            standard && Same(Heroes, heroes) && Same(Loadouts[0], loadout0) && Same(Loadouts[1], loadout1);

        static bool Same(int[] expected, int[] actual)
        {
            if (expected == null) return actual == null || actual.Length == 0; // the config travels as JSON, where null arrives as an empty list
            if (actual == null) return false;
            return expected.AsSpan().SequenceEqual(actual);
        }
    }
}
