using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using AshAndIron.QuantumSim.Driver;
using AshAndIron.QuantumSim.View;
using AshAndIron.QuantumSpike.Editor;
using Quantum;
using UnityEngine;

// AI-446 hidden_deposits / idle_explored: a gold mine or quarry is not drawn, answered or chosen before the seat has explored it,
// except the seat's own start mine and quarry, which it knows from the first frame.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunHiddenDeposits() { var k = new System.Text.StringBuilder(); VerifyHiddenDeposits(k); VerifyIdleExplored(k); Debug.Log("AI446_OK" + k); }

    static MatchState DepositMatch(string map, MatchSettings settings = null)
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup(), settings ?? (map == FirstMatchSettings.FirstLand ? null : FirstMatchSetup.SkirmishFor(map)));
        s.humanVisibility = FirstMatchTerrain.EnsureFog(s); FirstMatchTerrain.RecomputeFog(s);
        return s;
    }

    static List<(int x, int y, int r)> Sites(MatchState s)
    {
        var list = new List<(int, int, int)>();
        for (int y = 0; y < FirstMatchTerrain.Height(s); y++)
        for (int x = 0; x < FirstMatchTerrain.Width(s); x++)
        { int r = FirstMatchKnownDeposits.SiteAt(s, x, y); if (r >= 0) list.Add((x, y, r)); }
        return list;
    }

    // Open unexplored ground with nothing near it.
    static Vector2Int BlankCell(MatchState s)
    {
        var w = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
        for (int y = 3; y < FirstMatchTerrain.Height(s) - 3; y++)
        for (int x = 3; x < FirstMatchTerrain.Width(s) - 3; x++)
        {
            bool clear = FirstMatchTerrain.Distance(s, w.x, w.y, x, y) >= 0;
            for (int dy = -2; dy <= 3 && clear; dy++)
            for (int dx = -2; dx <= 2 && clear; dx++)
                clear = FirstMatchTerrain.Fog(s, x + dx, y + dy) == 0 && FirstMatchTerrain.IsPassable(s, x + dx, y + dy);
            if (clear) return new Vector2Int(x, y);
        }
        throw new Exception("hidden_deposits: no blank unexplored cell");
    }

    static void VerifyHiddenDeposits(System.Text.StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            foreach (var map in FirstMatchMaps.Selectable)
            {
                // one start mine and one start quarry a seat, the pair the rules work by default
                var two = DepositMatch(map); FirstMatchTwoSeats.Enable(two);
                for (int team = 0; team < 2; team++)
                    foreach (int r in new[] { 0, 2 })
                    {
                        True(FirstMatchWorkers.StartDeposit(two, team, r, out int x, out int y), "hidden_deposits " + map + ": a start deposit");
                        FirstMatchSimulation.DepositFor(two, team, r, out int dx, out int dy);
                        Equal(dx + "," + dy, x + "," + y, "hidden_deposits " + map + " seat " + team + ": start deposit " + r);
                        True(FirstMatchWorkers.Knows(two, team, team, x, y), "hidden_deposits " + map + " seat " + team + ": known from the first state");
                    }
                foreach (var d in Sites(two)) for (int team = 0; team < 2; team++)
                {
                    bool own = FirstMatchWorkers.StartDeposit(two, team, d.r, out int x, out int y) && x == d.x && y == d.y;
                    Equal(own || FirstMatchTerrain.Fog(two, team, d.x, d.y) > 0, FirstMatchWorkers.Knows(two, team, team, d.x, d.y), "hidden_deposits " + map + " seat " + team + ": nothing else is known " + d);
                }
                var fallen = DepositMatch(map); fallen.units.RemoveAll(u => u.team == 0);
                True(FirstMatchKnownDeposits.StartSites(fallen).All(c => FirstMatchKnownDeposits.Known(fallen, c.x, c.y)) && FirstMatchKnownDeposits.StartSites(fallen).Count == 2, "hidden_deposits " + map + ": still known without a Hall");
                for (int team = 0; team < 2; team++) // AI-078: workers find wood from the first frame
                {
                    var hall = two.units.Find(u => u.team == team && FirstMatchSimulation.IsHeadquarters(u));
                    True(FirstMatchWorkers.KnownDeposit(two, team, team, 1, hall) != 0 || FirstMatchTerrain.Of(two) == null, "hidden_deposits " + map + " seat " + team + ": a forest is known at the first frame");
                    FirstMatchSimulation.DepositFor(two, team, 1, out int wx, out int wy);
                    True(FirstMatchWorkers.Knows(two, team, team, wx, wy), "hidden_deposits " + map + " seat " + team + ": the start forest " + wx + "," + wy + " is explored");
                }
                HiddenOnMaps(map);
                HiddenFromTaps(map);
                HiddenOnLand(map);
            }
            HiddenOnline();
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" hidden_deposits=1");
    }

    // Both minimaps draw MapMarks.
    static void HiddenOnMaps(string map)
    {
        string at = "hidden_deposits " + map + ": ";
        var s = DepositMatch(map); var sites = Sites(s);
        var marks = FirstMatchKnownDeposits.MapMarks(s);
        foreach (var d in sites) Equal(FirstMatchTerrain.Fog(s, d.x, d.y) > 0 || FirstMatchKnownDeposits.StartSites(s).Contains(new Vector2Int(d.x, d.y)), marks.Exists(m => m.X == d.x && m.Y == d.y), at + "a mark only for a known deposit " + d);
        True(marks.Count < sites.Count, at + "some deposits are unmarked at the start");
        var far = sites.First(d => !FirstMatchKnownDeposits.Known(s, d.x, d.y));
        int cell = far.y * FirstMatchTerrain.Width(s) + far.x;
        s.humanVisibility[cell] = 2; True(FirstMatchKnownDeposits.MapMarks(s).Exists(m => m.X == far.x && m.Y == far.y), at + "seen, it is marked");
        s.humanVisibility[cell] = 1; True(FirstMatchKnownDeposits.MapMarks(s).Exists(m => m.X == far.x && m.Y == far.y), at + "it stays marked out of sight");
        True(FirstMatchKnownDeposits.MapMarks(JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s))).Exists(m => m.X == far.x && m.Y == far.y), at + "and after a save");
        var src = File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.Awareness.cs");
        True(src.Contains("foreach (var d in FirstMatchKnownDeposits.MapMarks(state))") && !src.Contains("DepositAt("), at + "the maps draw no other deposits");
    }

    // Everything a tap can answer, on a hidden mine and quarry and on blank unexplored ground.
    static void HiddenFromTaps(string map)
    {
        string at = "hidden_deposits " + map + ": ";
        var probeState = DepositMatch(map);
        var blank = BlankCell(probeState);
        var hidden = Sites(probeState).Where(d => !FirstMatchKnownDeposits.Known(probeState, d.x, d.y))
            .GroupBy(d => d.r).Select(g => g.First()).Select(d => new Vector2Int(d.x, d.y)).ToList();
        Equal(2, hidden.Count, at + "a hidden mine and a hidden quarry");
        // AI-078: unexplored forest, rock and water answer the same. Each cell has unexplored surroundings and open ground near it.
        var terrain = FirstMatchTerrain.Of(probeState);
        Vector2Int? Unexplored(Func<int, int, bool> tile)
        {
            for (int y = 2; y < FirstMatchTerrain.Height(probeState) - 2; y++)
            for (int x = 2; x < FirstMatchTerrain.Width(probeState) - 2; x++)
            {
                if (!tile(x, y) || FirstMatchTerrain.IsPassable(probeState, x, y)) continue;
                bool dark = true, open = false;
                for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
                { dark &= FirstMatchTerrain.Fog(probeState, x + dx, y + dy) == 0; open |= FirstMatchTerrain.IsPassable(probeState, x + dx, y + dy); }
                if (dark && open) return new Vector2Int(x, y);
            }
            return null;
        }
        var forest = terrain == null ? null : Unexplored((x, y) => terrain.Map.TileAt(x, y) == MapTile.Forest);
        var rock = Unexplored((x, y) => terrain == null || terrain.Map.TileAt(x, y) == MapTile.Rock);
        var water = terrain == null ? null : Unexplored((x, y) => terrain.Map.TileAt(x, y) == MapTile.Water);
        if (map == "ashford-original") True(forest != null && rock != null && water != null, at + "an unexplored forest, rock and water to tap");
        var same = hidden.Concat(new[] { forest, rock, water }.Where(c => c != null).Select(c => c.Value)).ToList();
        var workers = probeState.units.Where(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).Select(u => u.id).ToArray();

        string Answer(Vector2Int c, string how)
        {
            var s = DepositMatch(map);
            var soldier = FirstMatchSimulation.Add(s, 900, 0, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Blade), s.units.Find(u => u.id == workers[0]).x, s.units.Find(u => u.id == workers[0]).y, 100);
            var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
            using (var p = new InputProbe(s))
            {
                var ids = how.StartsWith("soldier") ? new[] { 900 } : how == "worker" ? new[] { workers[0] } : workers;
                if (how == "rally-hall") { p.Set("selected", hall.id); p.Call("RefreshCard"); p.Set("armed", FirstMatchCommandCard.ArmRally); }
                else if (how == "rally-army") p.Set("armed", FirstMatchCommandCard.ArmRallyHere);
                else if (how != "none") p.Select(ids);
                if (how == "soldier-advance") p.Set("armed", FirstMatchCommandCard.ArmAdvance);
                if (how == "soldier-right") p.Right(c.x, c.y); else p.Touch(c.x, c.y);
                var moved = ids.Select(i => FirstMatchSimulation.Find(s, i)).ToList();
                if (how.StartsWith("worker") || how.StartsWith("soldier"))
                {
                    True(moved.All(u => u.order == (how == "soldier-advance" ? "Advance" : "Move")), at + how + " at " + c + " walks, " + moved[0].order);
                    True(moved.All(u => FirstMatchTerrain.IsPassable(s, u.targetX, u.targetY) && Math.Abs(u.targetX - c.x) <= 4 && Math.Abs(u.targetY - c.y) <= 4), at + how + " walks to the tapped spot " + c);
                }
                return string.Join("|", p.Get<string>("notice").Replace("#" + hall.id, ""), p.Get<int>("orderSeq"), p.Get<int>("rejectSeq"), p.Get<float>("blockedUntil") > 0f, p.Get<int>("siteSel"), p.Get<int>("enemySel"), p.Get<string>("armed"),
                    s.armyRally.on, FirstMatchRally.TryGet(s, hall.id, out _, out _), string.Join(",", moved.Select(u => u.order)));
            }
        }

        foreach (var how in new[] { "none", "worker", "workers", "soldier", "soldier-advance", "soldier-right", "rally-hall", "rally-army" })
            foreach (var c in same) Equal(Answer(blank, how), Answer(c, how), at + how + ": unexplored " + c + " answers like blank ground at " + blank);
        True(Answer(blank, "rally-hall").Contains(FirstMatchKnownDeposits.Unexplored), at + "the Hall rally is refused alike on unexplored land: " + Answer(blank, "rally-hall"));
        foreach (var c in hidden)
        {
            Equal(-1, FirstMatchPointer.DepositAt(probeState, c.x, c.y), at + "no deposit is picked at " + c);
            Equal(-1, FirstMatchPointer.DepositAt(probeState, c.x, c.y - 2), at + "nor from the cell below it");
        }

        if (forest != null) Equal(-1, FirstMatchPointer.DepositAt(probeState, forest.Value.x, forest.Value.y), at + "an unexplored forest is not picked");

        // Explored, it answers as before: workers tapped on it gather that cell.
        if (map == FirstMatchSettings.FirstLand) return; // there only the own deposits gather
        foreach (var c in new[] { hidden[0], forest ?? hidden[1] })
        {
            var k = DepositMatch(map); k.humanVisibility[c.y * FirstMatchTerrain.Width(k) + c.x] = 1;
            using var p = new InputProbe(k);
            p.Select(workers[0]); p.Touch(c.x, c.y); var w = FirstMatchSimulation.Find(k, workers[0]);
            True(w.order == "Gather", at + "a tap on an explored deposit gathers, " + w.order + " at " + c);
        }
    }

    static List<SpriteRenderer> SiteProps() => UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .Where(r => r.name.EndsWith(" env prop") && (r.name.StartsWith("mine_") || r.name.StartsWith("quarry_"))).ToList();

    // The painted land: a deposit prop is drawn only on an explored cell, and keeps its full look when it is emptied out of sight.
    static void HiddenOnLand(string map)
    {
        string at = "hidden_deposits " + map + ": ";
        FirstMatchAtlasArt.Force(true);
        var cameraObject = new GameObject("hidden_deposits camera"); var camera = cameraObject.AddComponent<Camera>(); camera.orthographic = true; cameraObject.transform.rotation = Quaternion.Euler(68, 0, 0);
        try
        {
            var s = DepositMatch(map);
            var stocked = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s)); stocked.settings.stock = new[] { 100, 100, 100 };
            var start = FirstMatchKnownDeposits.StartSites(stocked); string grid = string.Join("", stocked.humanVisibility);
            var presentation = new AshAndIronPresentation(camera, new Dictionary<string, Material>());
            if (map == FirstMatchSettings.FirstLand) presentation.BuildWorld(); else presentation.BuildWorld(map);
            presentation.UpdateFog(stocked.humanVisibility, start);
            Equal(grid, string.Join("", stocked.humanVisibility), at + "the cells round a start deposit stay unexplored");
            var props = SiteProps(); var sites = Sites(stocked);
            Equal(sites.Count, props.Count, at + "a prop for every deposit");
            SpriteRenderer At(int x, int y) => props.Find(r => Mathf.RoundToInt(r.transform.position.x) == x && Mathf.RoundToInt(r.transform.position.z) == y);
            foreach (var d in sites) Equal(FirstMatchTerrain.Fog(stocked, d.x, d.y) > 0 || start.Contains(new Vector2Int(d.x, d.y)), At(d.x, d.y).enabled, at + "drawn only when known " + d);

            var far = sites.First(d => d.r == 0 && !FirstMatchKnownDeposits.Known(stocked, d.x, d.y));
            int cell = far.y * FirstMatchTerrain.Width(stocked) + far.x;
            stocked.humanVisibility[cell] = 1; presentation.UpdateFog(stocked.humanVisibility, start);
            True(At(far.x, far.y).enabled, at + "remembered land shows it");
            FirstMatchDeposits.Take(stocked, 0, far.x, far.y, 1000);
            for (int i = 0; i < 11; i++) presentation.ObserveCombat(stocked);
            True(!At(far.x, far.y).sprite.name.Contains("depleted"), at + "emptied out of sight it looks as before");
            stocked.humanVisibility[cell] = 2; presentation.UpdateFog(stocked.humanVisibility, start);
            for (int i = 0; i < 11; i++) presentation.ObserveCombat(stocked);
            True(At(far.x, far.y).sprite.name.Contains("depleted"), at + "seen again it is worked out");
            stocked.humanVisibility[cell] = 1; presentation.UpdateFog(stocked.humanVisibility, start);
            for (int i = 0; i < 11; i++) presentation.ObserveCombat(stocked);
            True(At(far.x, far.y).sprite.name.Contains("depleted"), at + "and is remembered so");
        }
        finally
        {
            foreach (var name in new[] { "world" }) { var w = GameObject.Find(name); if (w != null) UnityEngine.Object.DestroyImmediate(w); }
            foreach (var r in SiteProps()) if (r != null) UnityEngine.Object.DestroyImmediate(r.gameObject);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            FirstMatchAtlasArt.Force(false);
        }
    }

    // A room of each map through the real Quantum view, for both seats.
    static void HiddenOnline()
    {
        foreach (var map in FirstMatchMaps.Selectable)
            for (int seat = 0; seat < 2; seat++)
            {
                string at = "hidden_deposits online " + map + " seat " + seat + ": ";
                var script = SimScript.Parse(File.ReadAllText(Path.Combine(Application.dataPath, "../QuantumSim/Parity/p1-fog-scouting.replay")));
                script.Map = map; script.Spawns.Clear(); script.Rows.Clear();
                var rules = FirstMatchSettings.Defaults(); rules.map = map;
                using var emulator = WorldParity.Make(script);
                var view = new QuantumMatchView { LocalSeat = seat };
                var room = new FogRoom { Seat = seat, Seen = new RoomMatchView(view, seat, () => false) };
                var shadow = FirstMatchSimulation.NewMatch(new MatchSetup(), rules);
                using var p = new InputProbe(shadow);
                True((bool)p.Ret("AdoptRoom", room), at + "the room is adopted");
                Equal(2, FirstMatchKnownDeposits.MapMarks(shadow).Count, at + "only the own start mine and quarry are marked before the first frame");
                var frame = emulator.Frame; view.Update(frame, frame, 0f, true); p.Ret("SessionFrame");
                var marks = FirstMatchKnownDeposits.MapMarks(shadow); var sites = Sites(shadow);
                foreach (var d in sites) Equal(FirstMatchTerrain.Fog(shadow, d.x, d.y) > 0 || FirstMatchKnownDeposits.StartSites(shadow).Contains(new Vector2Int(d.x, d.y)), marks.Exists(m => m.X == d.x && m.Y == d.y), at + "marks follow what this seat knows " + d);
                Equal(seat, FirstMatchKnownDeposits.SeatOf(shadow), at + "the seat");
                foreach (int r in new[] { 0, 2 })
                {
                    FirstMatchSimulation.DepositFor(shadow, seat, r, out int sx, out int sy);
                    True(marks.Exists(m => m.X == sx && m.Y == sy), at + "the own start deposit " + r + " is marked from the first frame");
                    int tapped = FirstMatchPointer.DepositAt(shadow, sx, sy); True(tapped == r, at + "and tappable, " + tapped);
                }
                var mine = FirstMatchKnownDeposits.StartSites(shadow)[0];
                foreach (var u in shadow.units) if (u.team == 0 && FirstMatchSimulation.IsWorker(u)) u.order = "Idle";
                var plan = FirstMatchWorkers.PlanIdle(shadow, 0, 0, 0, seat);
                True(plan.Exists(o => o.Resource == 0), at + "SEND IDLE puts a worker on gold");
                if (FirstMatchTerrain.Of(shadow) != null) True(plan.All(o => o.Resource != 0 || o.Target == FirstMatchDeposits.Key(mine.x, mine.y) + 1), at + "on the own start mine");
                var far = sites.First(d => !FirstMatchKnownDeposits.Known(shadow, d.x, d.y));
                int picked = FirstMatchPointer.DepositAt(shadow, far.x, far.y); True(picked == -1 || picked == 1, at + "a hidden deposit is not picked, " + picked);
            }
    }

    static void VerifyIdleExplored(System.Text.StringBuilder keys)
    {
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            foreach (var map in FirstMatchMaps.Selectable)
            {
                string at = "idle_explored " + map + ": ";
                var rules = map == FirstMatchSettings.FirstLand ? FirstMatchSettings.Defaults() : FirstMatchSetup.SkirmishFor(map);
                rules.stock = new[] { 100, 100, 100 };
                MatchState Arena()
                {
                    var a = DepositMatch(map, JsonUtility.FromJson<MatchSettings>(JsonUtility.ToJson(rules))); a.bank[0] = 0; a.bank[1] = 500; a.bank[2] = 500;
                    foreach (var u in a.units) if (u.team == 0 && FirstMatchSimulation.IsWorker(u)) u.order = "Idle";
                    return a;
                }
                bool Known(MatchState a, FirstMatchWorkers.IdleOrder o)
                {
                    int x, y; if (o.Target > 0) FirstMatchDeposits.Decode(o.Target, out x, out y); else FirstMatchSimulation.DepositFor(a, 0, o.Resource, out x, out y);
                    return FirstMatchKnownDeposits.Known(a, x, y) && !FirstMatchDeposits.Exhausted(a, o.Resource, x, y);
                }

                var s = Arena(); var plan = FirstMatchWorkers.PlanIdle(s, 0);
                True(plan.Exists(o => o.Resource == 0) && plan.All(o => o.Resource == 1 || Known(s, o)), at + "SEND IDLE puts a worker on gold, on known deposits only");
                // the same on the first state of both seats, and the button itself
                var both = DepositMatch(map); FirstMatchTwoSeats.Enable(both);
                for (int team = 0; team < 2; team++)
                {
                    foreach (var u in both.units) if (u.team == team && FirstMatchSimulation.IsWorker(u)) u.order = "Idle";
                    True(FirstMatchWorkers.PlanIdle(both, team).Exists(o => o.Resource == 0), at + "seat " + team + " sends a worker to gold");
                }
                var opening = DepositMatch(map);
                foreach (var u in opening.units) if (u.team == 0 && FirstMatchSimulation.IsWorker(u)) u.order = "Idle";
                using (var p = new InputProbe(opening))
                {
                    p.Ret("SendIdleToWork"); p.Ret("Tick");
                    True(opening.units.Exists(u => u.team == 0 && u.order == "Gather" && u.resource == 0), at + "the button puts a worker on gold at the first frame");
                    var hall = opening.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
                    FirstMatchSimulation.DepositFor(opening, 0, 0, out int mx, out int my);
                    False(FirstMatchKnownDeposits.WorkerRallyRefused(opening, mx, my), at + "a rally on the own start mine is taken");
                    p.Set("selected", hall.id); p.Call("RefreshCard"); p.Set("armed", FirstMatchCommandCard.ArmRally); p.Touch(mx, my);
                    True(FirstMatchRally.TryGet(opening, hall.id, out int rx, out int ry) && rx == mx && ry == my, at + "and set on it");
                }
                FirstMatchSimulation.DepositFor(s, 0, 0, out int gx, out int gy);
                foreach (var d in Sites(s)) if (d.r == 0 && FirstMatchKnownDeposits.Known(s, d.x, d.y)) FirstMatchDeposits.Take(s, 0, d.x, d.y, 1000);
                using (var p = new InputProbe(s))
                {
                    var w0 = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
                    p.Select(w0.id); p.Ret("Issue", "Gather", 0, 1, 0);
                    if (FirstMatchTerrain.Of(s) != null) True(w0.order == "Idle" && p.Get<string>("notice") == FirstMatchKnownDeposits.NoGold, at + "GOLD is refused with no known gold left, " + w0.order);
                    w0.order = "Idle";
                }
                plan = FirstMatchWorkers.PlanIdle(s, 0);
                True(plan.Count > 0 && plan.All(o => o.Resource != 0), at + "with every known mine worked out nobody is sent to gold");

                if (FirstMatchTerrain.Of(s) == null) continue; // First Land has one mine a seat: nothing to walk on to
                // A gatherer of the worked-out start mine would walk on to an unexplored one: the HUD stops it.
                var worker = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u));
                worker.order = "Gather"; worker.resource = 0; worker.cooldown = 0; worker.cargo = 0; worker.work = 0; worker.targetX = worker.x; worker.targetY = worker.y;
                True(FirstMatchKnownDeposits.Strays(s).Contains(worker.id), at + "the gatherer is a stray");
                var free = Arena(); var other = free.units.Find(u => u.id == worker.id); other.order = "Gather"; other.resource = 0;
                Equal(0, FirstMatchKnownDeposits.Strays(free).Count, at + "the start mine with stock makes no stray");
                using (var p = new InputProbe(s))
                {
                    int x = worker.x, y = worker.y;
                    for (int i = 0; i < 40; i++) p.Ret("Tick");
                    True(worker.order != "Gather" && worker.x == x && worker.y == y, at + "stopped where it stood, " + worker.order + " " + worker.x + "," + worker.y);
                }

                // Once another mine is explored the next SEND IDLE may use it, and the rules' own choice is left alone.
                var next = FirstMatchTerrain.Of(s)?.DepositCells(0, 0);
                int w = FirstMatchTerrain.Width(s);
                foreach (int c in next) s.humanVisibility[c] = 1;
                worker.order = "Gather"; worker.resource = 0; worker.cooldown = 0;
                if (next.Any(c => !FirstMatchDeposits.Exhausted(s, 0, c % w, c / w))) Equal(0, FirstMatchKnownDeposits.Strays(s).Count, at + "an explored next mine is no stray");
            }
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" idle_explored=1");
    }
}
