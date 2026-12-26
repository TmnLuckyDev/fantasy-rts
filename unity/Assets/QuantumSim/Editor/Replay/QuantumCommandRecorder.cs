using System;
using System.Globalization;
using System.Linq;
using System.Text;
using Quantum;

namespace AshAndIron.QuantumSpike.Editor
{
    // Capture the same verified OrderCommands that CommandSystem sees, in seat order and then send order.
    public sealed class QuantumCommandRecorder
    {
        readonly StringBuilder text = new StringBuilder();
        readonly int firstFrame;
        readonly int ticks;
        int nextTick;

        public int CommandCount { get; private set; }

        public QuantumCommandRecorder(SimScript setup, int initialFrame)
        {
            firstFrame = initialFrame;
            ticks = setup.Ticks;
            text.Append("AIREPLAY 1\n");
            Append($"setup {Dash(setup.PlayerRace)} {Dash(setup.OpponentRace)} {Dash(setup.Difficulty)}{(setup.NoComputer ? " nocomputer" : "")}\n");
            Append($"settings {Dash(setup.Map)} {setup.PopulationCap} {Join(setup.Starting)} {Join(setup.Stock)} {Join(setup.Workers)} {(setup.Progression ? 1 : 0)}\n");
            Append($"ticks {ticks}\nevery {setup.Every}\n");
            // AI-301c: the loadouts of the session config, in the oracle's row form.
            if (setup.Heroes != null && setup.Heroes.Length == 2) Append($"heroes {Join(setup.Heroes)}\n"); // AI-459
            var kits = new[] { setup.Loadout0, setup.Loadout1 };
            for (int seat = 0; seat < kits.Length; seat++)
                if (kits[seat] != null) Append($"loadout {seat} {kits[seat][0]} {kits[seat][1]},{kits[seat][2]},{kits[seat][3]},{kits[seat][4]} {kits[seat][5]},{kits[seat][6]},{kits[seat][7]},{kits[seat][8]}\n");
            foreach (var spawn in setup.Spawns)
                Append($"spawn {spawn.Seat} {WorldSim.RoleNames[spawn.Role]} {spawn.X} {spawn.Y}\n");
        }

        public void RecordFrame(Frame frame)
        {
            // AI-221 schedules orders just before the step whose result is the next checksum row.
            int tick = frame.Number - firstFrame - 1;
            if (!frame.IsVerified || tick != nextTick || tick >= ticks)
                throw new InvalidOperationException("Record each verified frame once, starting after the first step.");

            for (int seat = 0; seat < frame.MaxPlayerCount; ++seat)
            {
                int count = frame.GetPlayerCommandCount(seat);
                for (int i = 0; i < count; ++i)
                {
                    if (!(frame.GetPlayerCommand(seat, i) is OrderCommand command))
                        throw new FormatException($"Unsupported command at tick {tick}, seat {seat}.");
                    var order = command.Order;
                    if (command.Bad || order.Kind < 0 || order.Kind >= SimKind.Count || order.Extra.Contains('\r') || order.Extra.Contains('\n'))
                        throw new FormatException($"Order at tick {tick}, seat {seat} cannot be represented in AIREPLAY 1.");

                    var ids = order.Ids.Length == 0 ? "-" : Join(order.Ids);
                    Append($"cmd {tick} {seat} {SimKind.Names[order.Kind]} {ids} {order.X} {order.Y} {order.X2} {order.Y2} {order.Target} {order.Extra}\n");
                    CommandCount++;
                }
            }
            nextTick++;
        }

        public string Complete()
        {
            if (nextTick != ticks) throw new InvalidOperationException($"Recorded {nextTick} of {ticks} steps.");
            return text.ToString();
        }

        void Append(FormattableString line) => text.Append(line.ToString(CultureInfo.InvariantCulture));

        static string Dash(string value) => string.IsNullOrEmpty(value) ? "-" : value;

        static string Join(int[] values) => string.Join(",", values.Select(value => value.ToString(CultureInfo.InvariantCulture)));
    }
}
