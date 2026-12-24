// AI-424: a headless world battle read through QuantumMatchView, for the fixture that checks what a session hands the presentation
// (FirstMatchFixtureVerifier.OnlineShots calls it by reflection, so the main verifier needs no Quantum reference).
using System;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using AshAndIron.QuantumSim.View;
using Quantum;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class ViewShotTest
    {
        // `spawns` are SimScript spawn rows of a Human / Orc first-land match with no computer. `each` gets the seat-0 view and the frame's missile count, and
        // the same match seen from seat 1 (the second player of a room), after every tick.
        public static void Run(string spawns, int ticks, Action<IMatchView, int, IMatchView> each)
        {
            var script = SimScript.Parse("AIREPLAY 1\nsetup human orc normal nocomputer\nsettings first-land 500 180,110,60 0,0,0 0,0,0 0\nticks " + ticks + "\nevery 10\n" + spawns);
            using var emulator = WorldParity.Make(script);
            var towers = emulator.Frame.Filter<WorldUnit>(); // a spawn row leaves a tower unfinished; only a Ready one fires
            while (towers.NextUnsafe(out _, out var u)) if (u->Role == WorldRules.Tower) u->Order = WorldSim.Ready;
            WorldFog.Recompute(emulator.Frame);
            var view = new QuantumMatchView(); var second = new RoomMatchView(view, 1, () => false);
            for (int t = 0; t < ticks; t++)
            {
                emulator.Step(); var f = emulator.Frame; view.Update(f, f, 0f, true);
                each(view, f.ResolveList(f.Global->WMissiles).Count, second);
            }
        }
    }
}
