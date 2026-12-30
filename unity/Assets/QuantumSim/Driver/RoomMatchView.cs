// AI-253a: the view of a room match from the local seat. The presentation treats seat 0 as "mine" everywhere (HUD, selection, bank, outcome), so the player who sits in
// slot 1 reads the Quantum view with the seats swapped: seat 1 becomes 0 and the other way round (units, buildings, bank, population, events, outcome). Ids and cells are
// untouched, and nothing is written back: orders carry unit ids and the rules decide the owner from the sender's slot. Presentation only.
// AI-270: a lost connection turns it into a draw with reason "connection_lost" (this client cannot know the result).
// AI-470: two simulations that differ turn it into a draw with reason "mismatch", whatever this one says.
// An opponent who left a running match turns a still open outcome into a victory for the local player (reason "opponent_left"); this is local, not part of the simulation.
namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.Game.View;

    public sealed class RoomMatchView : IMatchView, IMatchHallView, IMatchBlocksView, IMatchStatsView
    {
        readonly IMatchView inner;
        readonly bool flip;
        readonly Func<bool> opponentLeft, connectionLost, mismatch;
        readonly Func<string> lostAs; // AI-482: what a lost connection is called
        readonly List<ViewEvent> events = new List<ViewEvent>();

        public RoomMatchView(IMatchView inner, int slot, Func<bool> opponentLeft, Func<bool> connectionLost = null, Func<bool> mismatch = null, Func<string> lostAs = null) { this.lostAs = lostAs; this.inner = inner; flip = slot == 1; this.opponentLeft = opponentLeft; this.connectionLost = connectionLost; this.mismatch = mismatch; }

        bool Lost => connectionLost != null && connectionLost();
        bool Differs => mismatch != null && mismatch();

        int S(int seat) => flip && (seat == 0 || seat == 1) ? 1 - seat : seat;

        public int Tick => inner.Tick;
        public ViewOutcome Outcome
        {
            get
            {
                if (Differs) return ViewOutcome.Draw;
                var o = inner.Outcome;
                if (o == ViewOutcome.None) return Lost ? ViewOutcome.Draw : opponentLeft() ? ViewOutcome.Victory : ViewOutcome.None;
                if (flip) return o == ViewOutcome.Victory ? ViewOutcome.Defeat : o == ViewOutcome.Defeat ? ViewOutcome.Victory : o;
                return o;
            }
        }
        public string OutcomeReason => Differs ? "mismatch" : inner.Outcome != ViewOutcome.None ? inner.OutcomeReason : Lost ? lostAs?.Invoke() ?? "connection_lost" : opponentLeft() ? "opponent_left" : inner.OutcomeReason;
        public int Bank(int seat, int resource) => inner.Bank(S(seat), resource);
        public int Used(int seat) => inner.Used(S(seat));
        public int Reserved(int seat) => inner.Reserved(S(seat));
        public ViewHall Hall(int seat) => inner is IMatchHallView hall ? hall.Hall(S(seat)) : default;
        public ViewMatchStats Stats(int seat) => inner is IMatchStatsView stats ? stats.Stats(S(seat)) : default;
        readonly ViewBlocks blocks = new ViewBlocks();
        public ViewBlocks Blocks
        {
            get
            {
                var from = inner is IMatchBlocksView b ? b.Blocks : null;
                if (!flip || from == null) return from;
                blocks.Clear();
                foreach (int entry in from.Keep) blocks.Keep.Add(S(entry / 100) * 100 + entry % 100); // AI-502
                foreach (var shot in from.Shots) { var f = shot; f.Seat = S(f.Seat); blocks.Shots.Add(f); }
                blocks.Corpses.AddRange(from.Corpses); blocks.Summons.AddRange(from.Summons); blocks.Jobs.AddRange(from.Jobs); blocks.TakenKeys.AddRange(from.TakenKeys); blocks.Taken.AddRange(from.Taken);
                for (int seat = 0; seat < 2; seat++)
                {
                    Array.Copy(from.Research, seat * ViewBlocks.Lines, blocks.Research, S(seat) * ViewBlocks.Lines, ViewBlocks.Lines);
                    Array.Copy(from.HeroXp, seat * 2, blocks.HeroXp, S(seat) * 2, 2);
                    blocks.FallenHeroes |= ((from.FallenHeroes >> (seat * 2)) & 3) << (S(seat) * 2);
                    blocks.KitHero[S(seat)] = from.KitHero[seat]; blocks.KitLearned[S(seat)] = from.KitLearned[seat];
                    foreach (var (src, dst) in new[] { (from.KitSkill, blocks.KitSkill), (from.KitReady, blocks.KitReady), (from.KitUntil, blocks.KitUntil), (from.KitData, blocks.KitData) })
                        Array.Copy(src, seat * ViewBlocks.KitSlots, dst, S(seat) * ViewBlocks.KitSlots, ViewBlocks.KitSlots);
                    Array.Copy(from.KitBurn, seat * 4, blocks.KitBurn, S(seat) * 4, 4);
                }
                return blocks;
            }
        }
        public int UnitCount => inner.UnitCount;
        public int BuildingCount => inner.BuildingCount;
        public ViewUnit Unit(int index) { var u = inner.Unit(index); u.Seat = S(u.Seat); return u; }
        public ViewBuilding Building(int index) { var b = inner.Building(index); b.Seat = S(b.Seat); return b; }
        public IReadOnlyList<ViewEvent> Events
        {
            get
            {
                if (!flip) return inner.Events;
                events.Clear();
                foreach (var e in inner.Events) { var f = e; f.Seat = S(f.Seat); events.Add(f); }
                return events;
            }
        }
        public bool Supports(int orderKind, string extra = "") => inner.Supports(orderKind, extra);
        public int[] Visibility => inner.Visibility;
        public bool SmoothedPositions => inner.SmoothedPositions;
    }
}
