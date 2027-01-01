using System;
using System.Collections.Generic;
using System.Reflection;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

// AI-424 online_shots: a session match (Quantum frames read through the real view) hands the presentation the arrows in flight, and the combat effects
// draw them like the offline ones: none lost to skipped ticks, none doubled by a redone tick, none that shows a shooter in the fog.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunOnlineShots() { var k = new System.Text.StringBuilder(); VerifyOnlineShots(k); Debug.Log("AI424_OK" + k); }

    // One effects layer fed from its own state object, so it can be shown ticks late, twice or out of order.
    sealed class ShotFeed : IDisposable
    {
        public readonly FirstMatchCombatFx Fx; public readonly MatchState State = new MatchState(); readonly GameObject cameraObject = new GameObject("online_shots camera");
        public ShotFeed(bool viewFed)
        {
            var cam = cameraObject.AddComponent<Camera>(); cameraObject.transform.rotation = Quaternion.Euler(68, 0, 0);
            Fx = new FirstMatchCombatFx(cam, null, null) { ViewFed = viewFed };
        }
        public void See(string json, int[] fog = null)
        {
            JsonUtility.FromJsonOverwrite(json, State); if (fog != null) State.humanVisibility = fog;
            Fx.Observe(State, State.tick * FirstMatchCombatFx.TickSeconds);
        }
        public void Dispose() { Fx.Dispose(); UnityEngine.Object.DestroyImmediate(cameraObject); }
    }

    // The session battle: each tick's shadow as text, and the frame's arrow count.
    static List<string> ShotBattle(string spawns, int ticks, out int arrows, out int flipped)
    {
        var run = Type.GetType("AshAndIron.QuantumSpike.Editor.ViewShotTest, AshAndIron.QuantumSpike.Editor")?.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
        True(run != null, "online_shots: the Quantum side of the fixture is compiled (bootstrap Quantum)");
        var shadow = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, opponentRace = MatchSetup.Orc }, FirstMatchSettings.Defaults()); shadow.units.Clear(); shadow.buildings.Clear();
        var seen = new List<string>(); int total = 0, swapped = 0;
        run.Invoke(null, new object[] { spawns, ticks, (Action<IMatchView, int, IMatchView>)((view, count, second) =>
        {
            FirstMatchRuntime.FillShadow(shadow, view);
            Equal(count, shadow.missiles.list.Count, "online_shots: every arrow of the frame is in the shadow at tick " + shadow.tick);
            var mine = ((IMatchBlocksView)view).Blocks.Shots; var theirs = ((IMatchBlocksView)second).Blocks.Shots;
            for (var i = 0; i < mine.Count; i++) { True(mine[i].Seat + theirs[i].Seat == 1 && mine[i].Arrives == theirs[i].Arrives, "online_shots: the second player of a room sees the seats swapped"); swapped++; }
            total += count; seen.Add(JsonUtility.ToJson(shadow));
        }) });
        arrows = total; flipped = swapped;
        return seen;
    }

    private static void VerifyOnlineShots(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        var lines = new List<string>();
        try
        {
            // Two archers against two footmen, and in a second battle an enemy tower against one of ours.
            foreach (var (name, spawns) in new[] { ("archers", "spawn 0 Ranged 8 19\nspawn 0 Ranged 8 20\nspawn 1 Blade 12 19\nspawn 1 Blade 12 20\n"), ("tower", "spawn 0 Blade 8 19\nspawn 1 Tower 11 17\n") })
            {
                var ticks = ShotBattle(spawns, 60, out var arrows, out var flipped);
                True(arrows > 0 && flipped > 0, "online_shots: " + name + " shoot in the session battle");
                // The offline drawing path over every tick is the measure; the view-fed layer must draw the same from fewer and from repeated ticks.
                using var offline = new ShotFeed(false); using var every = new ShotFeed(true); using var skipping = new ShotFeed(true); using var redone = new ShotFeed(true);
                int trackedEvents = 0;
                for (var i = 0; i < ticks.Count; i++)
                {
                    offline.See(ticks[i]); every.See(ticks[i]);
                    trackedEvents = Math.Max(trackedEvents, every.Fx.RecentCombatEvents);
                    if (i % 3 != 2) skipping.See(ticks[i]);
                    redone.See(ticks[i]); if (i >= 3) { redone.See(ticks[i - 3]); redone.See(ticks[i]); }
                }
                int drawn = offline.Fx.ActiveArrows, hits = offline.Fx.ActiveFlashes;
                lines.Add(name + " arrow_ticks=" + arrows + " offline=" + drawn + "/" + hits + " view=" + every.Fx.ActiveArrows + "/" + every.Fx.ActiveFlashes + " skipping=" + skipping.Fx.ActiveArrows + "/" + skipping.Fx.ActiveFlashes + " redone=" + redone.Fx.ActiveArrows + "/" + redone.Fx.ActiveFlashes);
                True(drawn > 0 && hits > 0, "online_shots: " + name + " draws arrows and hits, " + lines[lines.Count - 1]);
                True(every.Fx.ActiveArrows == drawn && every.Fx.ActiveFlashes == hits, "online_shots: a session draws what the offline view draws, " + lines[lines.Count - 1]);
                True(skipping.Fx.ActiveArrows == drawn && skipping.Fx.ActiveFlashes == hits, "online_shots: skipped ticks lose no arrow and no hit, " + lines[lines.Count - 1]);
                True(redone.Fx.ActiveArrows == drawn && redone.Fx.ActiveFlashes == hits, "online_shots: a redone tick doubles nothing, " + lines[lines.Count - 1]);
                True(trackedEvents > 0, "online_shots: the dedupe cache tracked shots");
                every.State.missiles.list.Clear();
                for (int i = 0; i < 80; i++)
                {
                    every.State.tick++;
                    every.Fx.Observe(every.State, every.State.tick * FirstMatchCombatFx.TickSeconds);
                }
                Equal(0, every.Fx.RecentCombatEvents, "online_shots: old shots leave the dedupe cache");
                if (name != "tower") continue;
                // The tower in the fog: nothing flies out of it, our own man still flinches.
                using var blind = new ShotFeed(true);
                foreach (var json in ticks)
                {
                    var peek = JsonUtility.FromJson<MatchState>(json); var fog = (int[])peek.humanVisibility.Clone();
                    foreach (var t in peek.buildings) if (t.team == 1) fog[t.y * FirstMatchVisibility.Width + t.x] = 0;
                    blind.See(json, fog);
                }
                True(blind.Fx.ActiveArrows == 0 && blind.Fx.ActiveFlashes > 0, "online_shots: no arrow from a tower in the fog, hits kept; arrows " + blind.Fx.ActiveArrows + " flashes " + blind.Fx.ActiveFlashes);
            }
            // The coin sound reads the delivered count: a load that leaves a worker while the bank rises.
            var from = ArtMatch(MatchSetup.Human, MatchSetup.Orc); var man = from.units.Find(u => u.team == 0 && FirstMatchRaces.IsWorker(u.kind));
            var shown = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(from)); var carried = shown.units.Find(u => u.id == man.id); carried.cargo = 10; carried.cargoType = 0;
            from.bank[0] += 10; FirstMatchRuntime.FillShadow(shown, new OracleMatchView(() => from));
            Equal(10, shown.stats.gathered[0], "online_shots: a delivery is counted for the coin sound");
        }
        finally { Debug.unityLogger.logEnabled = logged; foreach (var line in lines) Debug.Log("ART424 " + line); }
        keys.Append(" online_shots=1");
    }
}
