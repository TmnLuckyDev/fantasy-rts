using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-250b: quantum_shadow. The Runtime's shadow MatchState (a Quantum match reads units, bank and population from the view) is a field-by-field copy of what the view
// reports, refilled every tick and never stepped: a 300-tick oracle match is read through OracleMatchView into a second, untouched state, and the oracle's own
// hash-relevant fields (ids, teams, kinds, cells, hp, orders, bank, population) must match at every 25th tick. The default backend request is the oracle.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyQuantumShadow(System.Text.StringBuilder keys)
    {
        var setup = new MatchSetup(); var set = FirstMatchSettings.Defaults();
        var live = FirstMatchSimulation.NewMatch(setup, set); var shadow = FirstMatchSimulation.NewMatch(setup, set);
        shadow.units.Clear(); shadow.buildings.Clear();
        var view = new OracleMatchView(() => live);
        int checks = 0;
        for (int t = 0; t < 300; t++)
        {
            FirstMatchSimulation.Step(live, null, null, null);
            if (t % 25 != 24) continue;
            view.Invalidate(); FirstMatchRuntime.FillShadow(shadow, view); checks++;
            Equal(live.tick, shadow.tick, "quantum_shadow: tick at " + t);
            var lu = live.units.FindAll(u => u.hp > 0); lu.Sort((x, y) => x.id.CompareTo(y.id)); var lb = live.buildings.FindAll(u => u.hp > 0); lb.Sort((x, y) => x.id.CompareTo(y.id));
            Equal(lu.Count, shadow.units.Count, "quantum_shadow: unit count at " + t);
            Equal(lb.Count, shadow.buildings.Count, "quantum_shadow: building count at " + t);
            for (int i = 0; i < lu.Count; i++)
            {
                var a = lu[i]; var b = shadow.units[i];
                True(a.id == b.id && a.team == b.team && a.kind == b.kind && a.x == b.x && a.y == b.y && a.hp == b.hp && a.order == b.order && a.cargo == b.cargo, "quantum_shadow: unit " + a.id + " at " + t);
            }
            for (int i = 0; i < lb.Count; i++)
            {
                var a = lb[i]; var b = shadow.buildings[i];
                True(a.id == b.id && a.team == b.team && a.kind == b.kind && a.hp == b.hp && a.work == b.work, "quantum_shadow: building " + a.id + " at " + t);
            }
            for (int r = 0; r < 6; r++) Equal(live.bank[r], shadow.bank[r], "quantum_shadow: bank " + r + " at " + t);
            Equal(live.used[0], shadow.used[0], "quantum_shadow: used at " + t);
        }
        True(checks == 12 && live.units.Count > 0, "quantum_shadow: the match ran and was compared");
        True(FirstMatchRuntime.RequestedBackend().Length == 0, "quantum_shadow: no backend is requested by default");
        Debug.Log("QUANTUM_SHADOW ticks=300 checks=" + checks);
        keys.Append(" quantum_shadow=1");
    }
}
