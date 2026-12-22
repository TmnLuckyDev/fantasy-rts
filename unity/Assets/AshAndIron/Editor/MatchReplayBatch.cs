using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEditor;
using UnityEngine;

// AI-221 (Q-P3): the scripted two-seat match, and the two batch entry points of the gate. `Record` plays the script live, writes the replay file
// and the live hash lines; `Replay` is a separate Unity launch that reads only the file and prints the hash lines. The verifier calls Script directly.
public static class MatchReplayBatch
{
    public const int Ticks = 3000, Every = 100;
    public sealed class Result { public string text; public List<string> live = new List<string>(); public Dictionary<string, int> accepted = new Dictionary<string, int>(); public int total, rejected, lateIndex = -1, lateTick; public List<string> notes = new List<string>(); public MatchState state; }

    public static MatchSetup Setup(bool noComputer = false) => new MatchSetup { playerRace = FirstMatchRaces.Human, opponentRace = FirstMatchRaces.Orc, difficulty = MatchSetup.Normal, computerSeat1 = !noComputer }; // AI-222: noComputer = seat 1 is a second human
    public static MatchSettings Settings() { var m = FirstMatchSettings.SkirmishDefaults(); m.map = FirstMatchSettings.TwinmereBasin; m.starting = new[] { 30000, 30000, 30000 }; m.progression = true; return m; }

    public static Result Script(bool noComputer = false)
    {
        var setup = Setup(noComputer); var set = Settings(); var s = FirstMatchSimulation.NewMatch(setup, set);
        var rec = new MatchRecorder(setup, set, Every); var res = new Result();
        done = new HashSet<string>[] { new HashSet<string>(), new HashSet<string>() }; boarders = new int[2][]; var next = new Dictionary<string, int>(); var tries = new Dictionary<string, int>();
        for (int t = 0; t < Ticks; t++)
        {
            for (int seat = 0; seat < 2; seat++)
            {
                int sd = seat;
                void Do(string key, MatchCommandKind kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0)
                {
                    string k = sd + key; if (done[sd].Contains(key)) return;
                    if (next.TryGetValue(k, out int due) && t < due) return; if (tries.TryGetValue(k, out int n) && n >= 40) return;
                    var c = new MatchCommand(sd, t, kind, ids, x, y, target, extra, x2, y2); rec.Record(c);
                    string r = FirstMatchCommands.Apply(s, c); res.total++; tries[k] = (tries.TryGetValue(k, out int m) ? m : 0) + 1; next[k] = t + 20;
                    if (r.Length == 0) { done[sd].Add(key); if (kind == MatchCommandKind.UpgradeHall || kind == MatchCommandKind.Build || n == 0 && key.StartsWith("hero")) res.notes.Add(sd + ":" + key + "@" + t + " accepted"); if (res.lateIndex < 0 && t >= 1000 && (kind == MatchCommandKind.Train || kind == MatchCommandKind.Build || kind == MatchCommandKind.Research || kind == MatchCommandKind.UpgradeHall)) { /* AI-361: the tamper target must be a command that always changes state (a late no-op command left every hash equal) */ res.lateIndex = rec.Count - 1; res.lateTick = t; } res.accepted[sd + ":" + key] = 1; res.accepted[kind.ToString()] = (res.accepted.TryGetValue(kind.ToString(), out int a) ? a : 0) + 1; } else { res.rejected++; if (n < 2) res.notes.Add(sd + ":" + key + "@" + t + "=" + r); }
                }
                Plan(s, t, seat, Do);
            }
            FirstMatchSimulation.Step(s);
            if ((t + 1) % Every == 0) res.live.Add((t + 1) + ":" + MatchHash.Compute(s).ToString("x16"));
        }
        res.live.Add("final:" + s.tick + ":" + MatchHash.Compute(s).ToString("x16"));
        res.text = rec.ToText(Ticks); res.state = s; return res;
    }

    static HashSet<string>[] done; static int[][] boarders = new int[2][];

    static int Dist2(MatchUnit a, MatchUnit b) => (a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y);

    // The land cell (not water, passable) nearest to the ship, ties by y then x: where seat 1's Blades wait to board.
    static bool ShoreCell(MatchState s, MatchUnit ship, out int bx, out int by)
    {
        int best = int.MaxValue; bx = by = 0;
        for (int y = ship.y - 4; y <= ship.y + 4; y++) for (int x = ship.x - 4; x <= ship.x + 4; x++)
        {
            if (!FirstMatchTerrain.IsPassable(s, x, y) || FirstMatchTerrain.IsWater(s, x, y)) continue;
            int d = (x - ship.x) * (x - ship.x) + (y - ship.y) * (y - ship.y); if (d >= best) continue;
            best = d; bx = x; by = y;
        }
        return best != int.MaxValue;
    }
    delegate void DoFn(string key, MatchCommandKind kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0);

    static void Plan(MatchState s, int t, int seat, DoFn Do)
    {
        var hall = FirstMatchScout.Hall(s, seat); if (hall == null || (t != 1 && t % 10 != seat * 5)) return;
        string race = FirstMatchRaces.RaceOf(s, seat); int pt = FirstMatchTwoSeats.Human1(s) ? seat : 0; // AI-222: a human seat 1 reads its own fog; the computer-seat script keeps the seat-0 reads
        var workers = s.units.FindAll(u => u.team == seat && u.hp > 0 && FirstMatchSimulation.IsWorker(u)); workers.Sort((a, b) => a.id.CompareTo(b.id));
        if (workers.Count < 3) return;
        bool Ready(Role r) => s.buildings.Exists(b => b.team == seat && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == r);
        MatchUnit Bld(Role r) => s.buildings.Find(b => b.team == seat && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == r);
        int W(int i) => workers[i % workers.Count].id;
        if (t == 1) { Do("g0", MatchCommandKind.Issue, new[] { W(0) }, 0, 0, 0, "Gather"); Do("g1", MatchCommandKind.Issue, new[] { W(1) }, 1, 0, 0, "Gather"); Do("g2", MatchCommandKind.Issue, new[] { W(2) }, 2, 0, 0, "Gather"); }
        string peasant = FirstMatchRaces.Kind(race, Role.Worker);
        if (t >= 2) { Do("w1", MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, peasant); Do("w2", MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, peasant); }
        if (t >= 30) { Do("w3", MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, peasant); Do("scout", MatchCommandKind.ScoutTrain); }
        var plan = new (string key, Role role, int at)[] { ("farm1", Role.Farm, 10), ("barracks", Role.Barracks, 12), ("smithy", Role.Smithy, 14), ("farm2", Role.Farm, 60), ("range", Role.Range, 120), ("tower", Role.Tower, 130) };
        foreach (var p in plan) if (t >= p.at && !done[seat].Contains(p.key) && FindSite(s, pt, FirstMatchRaces.Kind(race, p.role), hall, out int bx, out int by)) Do(p.key, MatchCommandKind.Build, new[] { W(p.at % 7) }, bx, by, 0, FirstMatchRaces.Kind(race, p.role));
        if (done[seat].Contains("smithy") && Ready(Role.Barracks) && Ready(Role.Smithy)) Do("hall2", MatchCommandKind.UpgradeHall);
        if (done[seat].Contains("hall2") && FirstMatchProgression.HallLevel(s, seat) >= 2 && Ready(Role.Range) && Ready(Role.Tower)) Do("hall3", MatchCommandKind.UpgradeHall);
        var scout = s.units.Find(u => u.team == seat && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Scout); if (scout != null && t >= 200) Do("explore", MatchCommandKind.Issue, new[] { scout.id }, 0, 0, 0, FirstMatchScout.ExploreOrder);
        var smithy = Bld(Role.Smithy);
        if (smithy != null) { Do("r1", MatchCommandKind.Research, new[] { smithy.id }, 0, 0, 0, FirstMatchProgression.LineIds[0]); if (done[seat].Contains("r1") && FirstMatchProgression.Level(s, seat, FirstMatchProgression.LineIds[0]) >= 1) Do("r2", MatchCommandKind.Research, new[] { smithy.id }, 0, 0, 0, FirstMatchProgression.LineIds[1]); }
        var barracks = Bld(Role.Barracks);
        if (barracks != null)
        {
            Do("rally", MatchCommandKind.RallySet, new[] { barracks.id }, hall.x + (seat == 0 ? 4 : -4), hall.y + 3);
            for (int i = 1; i <= 4; i++) Do("foot" + i, MatchCommandKind.Train, new[] { barracks.id }, 0, 0, 0, FirstMatchRaces.Kind(race, Role.Blade));
        }
        if (FirstMatchProgression.HallLevel(s, seat) >= 3)
        {
            string hero = race == FirstMatchRaces.Orc ? FirstMatchRaces.GorakIronhand : FirstMatchRaces.AldrenTheWarden;
            Do("hero", MatchCommandKind.Train, new[] { hall.id }, 0, 0, 0, hero);
            if (FindCoast(s, pt, hall, out int cx, out int cy)) Do("harbor", MatchCommandKind.Build, new[] { W(2) }, cx, cy, 0, FirstMatchRaces.Kind(race, Role.Port));
            var port = Bld(Role.Port); if (port != null) { Do("ship", MatchCommandKind.Train, new[] { port.id }, 0, 0, 0, FirstMatchRaces.TransportShip); Do("ship2", MatchCommandKind.Train, new[] { port.id }, 0, 0, 0, FirstMatchRaces.WarshipKind); }
        }
        var ship = s.units.Find(u => u.team == seat && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Transport);
        var foot = s.units.FindAll(u => u.team == seat && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Blade); foot.Sort((a, b) => a.id.CompareTo(b.id));
        if (ship != null && pt != 0 && foot.Count >= 2) // AI-222: seat 1 walks two Blades to the shore beside its ship first (seat 0 keeps the AI-221 pick)
        {
            if (boarders[seat] == null) { foot.Sort((a, b) => Dist2(a, ship).CompareTo(Dist2(b, ship)) != 0 ? Dist2(a, ship).CompareTo(Dist2(b, ship)) : a.id.CompareTo(b.id)); boarders[seat] = new[] { foot[0].id, foot[1].id }; }
            if (ShoreCell(s, ship, out int sx, out int sy)) Do("approach", MatchCommandKind.IssueGroup, boarders[seat], sx, sy, 0, "Move");
            if (done[seat].Contains("approach")) Do("board", MatchCommandKind.IssueGroup, boarders[seat], 0, 0, ship.id, FirstMatchFerry.BoardOrder);
        }
        else if (ship != null && foot.Count >= 2) Do("board", MatchCommandKind.IssueGroup, new[] { foot[0].id, foot[1].id }, 0, 0, ship.id, FirstMatchFerry.BoardOrder);
        if (ship != null && done[seat].Contains("board") && FirstMatchFerry.Aboard(s, ship.id) > 0) Do("unload", MatchCommandKind.IssueGroup, new[] { ship.id }, 0, 0, 0, FirstMatchFerry.UnloadOrder);
        var hu = s.units.Find(u => u.team == seat && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));
        if (hu != null) { Do("cast", MatchCommandKind.HeroCast, new[] { hu.id }, hu.x, hu.y); if (t > 2500) Do("cast2", MatchCommandKind.AbilityCast, new[] { hu.id }); }
        if (t == 2000 && foot.Count > 2) Do("advance", MatchCommandKind.IssueGroup, foot.ConvertAll(u => u.id).ToArray(), seat == 0 ? 20 : 12, 13, 0, "Advance");
    }

    static bool FindSite(MatchState s, int pt, string kind, MatchUnit hall, out int bx, out int by)
    {
        for (int r = 4; r <= 24; r += 1) for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++)
        {
            if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || ((dx + 100) % 4 != 0) || ((dy + 100) % 4 != 0)) continue;
            if (FirstMatchSimulation.PlacementError(s, pt, kind, hall.x + dx, hall.y + dy) == "") { bx = hall.x + dx; by = hall.y + dy; return true; }
        }
        bx = by = 0; return false;
    }

    static bool FindCoast(MatchState s, int pt, MatchUnit hall, out int bx, out int by)
    {
        var tr = FirstMatchTerrain.Of(s); int best = int.MaxValue; bx = by = 0;
        for (int y = 0; y < tr.Height; y++) for (int x = 0; x < tr.Width; x++)
        {
            int d = (x - hall.x) * (x - hall.x) + (y - hall.y) * (y - hall.y); if (d >= best) continue;
            if (FirstMatchSimulation.PlacementError(s, pt, FirstMatchRaces.Harbor, x, y) == "") { best = d; bx = x; by = y; }
        }
        return best != int.MaxValue;
    }

    static string Arg(string name) { var a = Environment.GetCommandLineArgs(); for (int i = 0; i + 1 < a.Length; i++) if (a[i] == name) return a[i + 1]; return ""; }

    public static void Record()
    {
        string path = Arg("-replayOut"); var r = Script(Arg("-replayNoComputer") == "1");
        File.WriteAllText(path, r.text, new UTF8Encoding(false)); File.WriteAllText(path + ".live", string.Join("\n", r.live) + "\n", new UTF8Encoding(false));
        Debug.Log("AI221_RECORDED path=" + path + " commands=" + r.total + " accepted=" + Summary(r) + " last=" + r.live[r.live.Count - 1]); foreach (var n in r.notes) Debug.Log("AI221_NOTE " + n);
        EditorApplication.Exit(0);
    }

    public static void Replay()
    {
        string path = Arg("-replayIn"), outPath = Arg("-replayHashes"); var lines = new List<string>();
        string err = MatchReplayer.Run(File.ReadAllText(path), lines, out int acc, out int rej);
        if (err.Length > 0) { Debug.LogError("AI221_REPLAY_FAILED " + err); EditorApplication.Exit(1); return; }
        File.WriteAllText(outPath, string.Join("\n", lines) + "\n", new UTF8Encoding(false));
        Debug.Log("AI221_REPLAYED hashes=" + lines.Count + " accepted=" + acc + " rejected=" + rej + " last=" + lines[lines.Count - 1]);
        EditorApplication.Exit(0);
    }

    public static string Summary(Result r) { var b = new StringBuilder(); var keys = new List<string>(r.accepted.Keys); keys.Sort(StringComparer.Ordinal); foreach (var k in keys) b.Append(k).Append('=').Append(r.accepted[k]).Append(','); return b.ToString().TrimEnd(','); }
}
