using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using AshAndIron.QuantumSim.View;
using AshAndIron.QuantumSpike.Editor;
using Quantum;
using UnityEngine;

// AI-251: online_fog. The two fog parity scripts are played through the offline rules and through the Quantum world (FrameEmulator, no session, no AppId). At every tick
// the grid of the Quantum view equals the offline grid for both seats (seat 1 through RoomMatchView). A real FirstMatchRuntime adopts a stub room holding that view:
// it starts unexplored, and every enemy unit and building is drawn, on the minimap, tappable and numbered exactly when the offline rules show it, concealed elves included.
public static partial class FirstMatchFixtureVerifier
{
    sealed class FogRoom : IRoomSession, IRejoinSession
    {
        public IMatchView Seen; public int Seat;
        public RejoinPhase Rejoin { get; set; } = RejoinPhase.Playing; public int PeerSecondsLeft => -1; // AI-482
        public IMatchCommandSink Orders; // AI-270
        public string Name => "fog stub"; public IMatchView View => Seen; public IMatchCommandSink Sink => Orders;
        public bool Running => true; public bool Paused { get; set; } public string Status => "running";
        public bool Start(MatchSessionRequest request) => true; public void Update(float deltaSeconds) { } public void Stop() { }
        public RoomPhase Phase => RoomPhase.Running; public string RoomCode => "FOGGY"; public bool IsHost => Seat == 0; public int Players => 2;
        public bool LocalReady => true; public bool OpponentReady => true; public RoomSetup Setup => null; public int Slot => Seat;
        public string Error => ""; public bool OpponentLeft => false; public void SetReady(bool ready) { }
    }

    // AI-251: the quick entry for this card alone (Unity -executeMethod FirstMatchFixtureVerifier.RunOnlineFog).
    public static void RunOnlineFog() { var k = new System.Text.StringBuilder(); VerifyOnlineFog(k); Debug.Log("ONLINE_FOG_OK" + k); }

    private static void VerifyOnlineFog(System.Text.StringBuilder keys)
    {
        int ticks = 0, shown = 0, hidden = 0, concealed = 0, buildingsHidden = 0;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // the thousands of probe taps must not add pin lines; a failed check still throws
        try
        {
            foreach (var name in new[] { "p1-fog-scouting", "p1-fog-elf-ambush" })
                for (int seat = 0; seat < 2; seat++)
                    OnlineFogRun(name, seat, ref ticks, ref shown, ref hidden, ref concealed, ref buildingsHidden);
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        True(shown > 0 && hidden > 0 && concealed > 0 && buildingsHidden > 0, "online_fog: the scripts show and hide enemies, one of them concealed in sight, and hide buildings (" + shown + "/" + hidden + "/" + concealed + "/" + buildingsHidden + ")");
        Debug.Log("ONLINE_FOG ticks=" + ticks + " shown=" + shown + " hidden=" + hidden + " concealed=" + concealed + " hidden_buildings=" + buildingsHidden);
        keys.Append(" online_fog=1");
    }

    private static void OnlineFogRun(string name, int seat, ref int ticks, ref int shown, ref int hidden, ref int concealed, ref int buildingsHidden)
    {
        var script = SimScript.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../QuantumSim/Parity/" + name + ".replay")));
        var rules = FirstMatchSettings.Defaults();
        rules.map = script.Map; rules.populationCap = script.PopulationCap; rules.starting = script.Starting; rules.stock = script.Stock; rules.workers = script.Workers; rules.progression = script.Progression;
        var choice = new MatchSetup { playerRace = script.PlayerRace, opponentRace = script.OpponentRace, difficulty = script.Difficulty, computerSeat1 = !script.NoComputer };
        True(script.NoComputer, "online_fog: the script seats two players " + name);
        var oracle = FirstMatchSimulation.NewMatch(choice, rules);
        foreach (var sp in script.Spawns) { var kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(oracle, sp.Seat), (Role)Enum.Parse(typeof(Role), WorldSim.RoleNames[sp.Role])); FirstMatchSimulation.Add(oracle, oracle.nextId++, sp.Seat, kind, sp.X, sp.Y, FirstMatchRaces.SpawnHp(kind)); }

        using var emulator = WorldParity.Make(script);
        var view = new QuantumMatchView { LocalSeat = seat };
        var room = new FogRoom { Seat = seat, Seen = new RoomMatchView(view, seat, () => false) };
        var mine = new MatchSetup { playerRace = seat == 0 ? script.PlayerRace : script.OpponentRace, opponentRace = seat == 0 ? script.OpponentRace : script.PlayerRace, difficulty = script.Difficulty };
        var cameraObject = new GameObject("online_fog camera"); var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true; cameraObject.transform.rotation = Quaternion.Euler(68, 0, 0);
        InputProbe probe = null;
        try
        {
            var presentation = new AshAndIronPresentation(camera, new Dictionary<string, Material>()); presentation.BuildWorld(script.Map);
            var shadow = FirstMatchSimulation.NewMatch(mine, rules);
            probe = new InputProbe(shadow); probe.Set("gameCamera", camera); probe.Set("presentation", presentation);
            True((bool)probe.Ret("AdoptRoom", room), "online_fog: the room is adopted");
            True(shadow.units.Count == 0 && shadow.buildings.Count == 0 && Array.TrueForAll(shadow.humanVisibility, c => c == 0), "online_fog: an adopted room starts unexplored");
            True(room.View.Visibility == null, "online_fog: no grid before the first frame");
            var views = probe.Get<Dictionary<int, GameObject>>("views");
            for (int t = 0; t <= script.Ticks; t++)
            {
                if (t > 0)
                {
                    foreach (var row in script.Rows)
                    {
                        if (row.Tick != t - 1) continue;
                        var o = row.Order;
                        FirstMatchCommands.Apply(oracle, new MatchCommand(row.Seat, row.Tick, (MatchCommandKind)o.Kind, o.Ids, o.X, o.Y, o.Target, o.Extra, o.X2, o.Y2));
                        emulator.AddCommand(row.Seat, OrderCommand.Of(o));
                    }
                    FirstMatchSimulation.Step(oracle, _ => { }); emulator.Step();
                }
                var frame = emulator.Frame; view.Update(frame, frame, 0f, t == 0);
                probe.Ret("SessionFrame"); probe.Ret("RenderUnits");
                var tag = "online_fog " + name + " seat " + seat + " tick " + t + ": ";
                var want = seat == 0 ? oracle.humanVisibility : oracle.twoSeats.fog1;
                var got = room.View.Visibility;
                True(got != null && got.Length == want.Length, tag + "the view has a grid of the map's size");
                for (int i = 0; i < want.Length; i++) if (want[i] != got[i] || want[i] != shadow.humanVisibility[i]) True(false, tag + "cell " + i + " offline " + want[i] + " view " + got[i] + " shadow " + shadow.humanVisibility[i]);
                if (t == 0) True(Array.Exists(want, c => c == 0) && Array.Exists(want, c => c == 2) && !Array.Exists(want, c => c == 1), tag + "only the own base's sight is known");
                ticks++;
                foreach (var live in new[] { oracle.units, oracle.buildings })
                    foreach (var enemy in live)
                    {
                        if (enemy.team == seat || enemy.hp <= 0) continue;
                        bool building = live == oracle.buildings;
                        bool cell = FirstMatchTerrain.Fog(oracle, seat, enemy.x, enemy.y) == 2;
                        bool sees = building ? cell : FirstMatchSimulation.TeamSees(oracle, seat, enemy);
                        var u = (building ? shadow.buildings : shadow.units).Find(e => e.id == enemy.id);
                        True(u != null, tag + "enemy " + enemy.id + " is in the view-fed state");
                        True(views.TryGetValue(u.id, out var drawn) && drawn.activeSelf == sees, tag + "enemy " + u.kind + " #" + u.id + " drawn=" + (drawn != null && drawn.activeSelf) + " offline=" + sees);
                        True((bool)probe.Ret("AwarenessVisible", u) == (building ? FirstMatchSimulation.TeamSees(oracle, seat, enemy) : sees), tag + "enemy #" + u.id + " minimap");
                        True((bool)probe.Ret("NumberVisible", new ViewEvent { Seat = 1, X = u.x, Y = u.y }) == cell, tag + "enemy #" + u.id + " damage number");
                        if (sees) { shown++; continue; }
                        if (building) buildingsHidden++; else { hidden++; if (cell) concealed++; }
                        if (building) True(FirstMatchPointer.EnemyBuildingAt(shadow, u.x, u.y)?.id != u.id, tag + "hidden building #" + u.id + " is not pickable");
                        var args = new object[] { u.x, u.y, 0f, true, null };
                        var nearest = probe.Ret("NearestAt", args) as MatchUnit;
                        True(nearest == null || nearest.id != u.id, tag + "hidden enemy #" + u.id + " is not pickable");
                        probe.Touch(u.x, u.y);
                        True(probe.Get<int>("enemySel") != u.id && probe.Get<int>("siteSel") != u.id, tag + "a tap does not select hidden enemy #" + u.id);
                    }
            }
        }
        finally
        {
            if (probe != null) { foreach (var v in probe.Get<Dictionary<int, GameObject>>("views").Values) if (v != null) UnityEngine.Object.DestroyImmediate(v); probe.Dispose(); }
            var world = GameObject.Find("world"); if (world != null) UnityEngine.Object.DestroyImmediate(world);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }
}
