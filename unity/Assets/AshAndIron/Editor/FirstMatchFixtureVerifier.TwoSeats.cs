using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-222 (Q-P5) two_seats: seat 1 is a second human (MatchSetup.computerSeat1 = false). Same rules for both seats through their own fog, no computer think for
// seat 1, the HQs of the outcome come from the state, and the AI-221 script plays both seats with builds, a ferry and a hero cast, replayed twice to equal hashes.
public static partial class FirstMatchFixtureVerifier
{
    private const string Ai222DefaultTwoSeats = ",\"twoSeats\":{\"version\":0,\"humanSeat1\":0,\"fog1\":[]}"; // AI-222: the unused block, last member

    static void VerifyTwoSeats(System.Text.StringBuilder keys)
    {
        // 1. The scripted two-human match: seat 1 builds, researches, casts, boards and unloads; replays equal twice.
        var r = MatchReplayBatch.Script(true);
        int Acc(string k) => r.accepted.TryGetValue(k, out int n) ? n : 0;
        string sum = MatchReplayBatch.Summary(r);
        foreach (string k in new[] { "farm1", "barracks", "smithy", "farm2", "range", "tower", "harbor", "ship", "board", "unload", "approach", "r1", "hall3", "hero", "cast" })
            True(Acc("1:" + k) == 1, "two_seats: seat 1 " + k + " accepted (" + sum + ")");
        True(Acc("0:board") == 1 && Acc("0:unload") == 1 && Acc("0:harbor") == 1, "two_seats: seat 0 still plays the same script");
        True(r.text.Split('\n')[1].EndsWith(" nocomputer"), "two_seats: the replay header records the no-computer mode");
        True(!MatchReplayBatch.Script().text.Split('\n')[1].EndsWith("nocomputer"), "two_seats: the computer-seat header is unchanged");
        var a = new List<string>(); Equal("", MatchReplayer.Run(r.text, a, out int acc, out int rej), "two_seats: the file parses");
        Equal(string.Join("\n", r.live), string.Join("\n", a), "two_seats: every hash@tick equals the live run");
        var b = new List<string>(); MatchReplayer.Run(r.text, b, out _, out _);
        Equal(string.Join("\n", a), string.Join("\n", b), "two_seats: a second replay is byte-identical");
        Equal(r.total - r.rejected, acc, "two_seats: the replayer accepts exactly what the live run accepted");
        True(a.Count == 31, "two_seats: 30 checkpoints and a final line");
        var f = r.state; int explored0 = 0, explored1 = 0, differ = 0;
        for (int i = 0; i < f.humanVisibility.Length; i++) { if (f.humanVisibility[i] > 0) explored0++; if (f.twoSeats.fog1[i] > 0) explored1++; if (f.humanVisibility[i] != f.twoSeats.fog1[i]) differ++; }
        True(explored0 > 0 && explored1 > 0 && differ > 0, "two_seats: the two fogs are separate arrays (" + explored0 + "/" + explored1 + "/" + differ + ")");
        ulong chain = 14695981039346656037UL; foreach (var l in a) foreach (char ch in l) { chain ^= ch; chain *= 1099511628211UL; }

        // 2. Counter-check: with no commands seat 1 never receives an order. The think delegate is never called and nothing of seat 1 changes; the default mode is the contrast.
        string Seat1(MatchState s) { var sb = new System.Text.StringBuilder(); foreach (var u in s.units) if (u.team == 1) sb.Append(u.id).Append(',').Append(u.x).Append(',').Append(u.y).Append(',').Append(u.order).Append(',').Append(u.hp).Append(';'); return sb + "|" + s.bank[3] + "," + s.bank[4] + "," + s.bank[5] + "|" + s.buildings.FindAll(x => x.team == 1).Count + "|" + s.nextId + "|" + s.used[1]; }
        var idle = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }); string start = Seat1(idle); int thinks = 0;
        for (int t = 0; t < 1200; t++) FirstMatchSimulation.Step(idle, _ => thinks++);
        Equal(0, thinks, "two_seats: Step never calls the think delegate for a human seat 1");
        Equal(start, Seat1(idle), "two_seats: seat 1 is untouched by 1,200 ticks without commands");
        var idle2 = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }); for (int t = 0; t < 1200; t++) FirstMatchSimulation.Step(idle2);
        Equal(start, Seat1(idle2), "two_seats: the default think (null) is skipped too");
        var comp = FirstMatchSimulation.NewMatch(); thinks = 0; string cstart = Seat1(comp); for (int t = 0; t < 1200; t++) FirstMatchSimulation.Step(comp, s2 => { thinks++; FirstMatchSimulation.ThinkComputer(s2); });
        True(thinks > 0 && cstart != Seat1(comp), "two_seats: the computer seat does act in the default mode (contrast)");
        Equal("{\"version\":0,\"humanSeat1\":0,\"fog1\":[]}", JsonUtility.ToJson(FirstMatchSimulation.NewMatch().twoSeats), "two_seats: the default block is unset");
        True(JsonUtility.ToJson(FirstMatchSimulation.NewMatch()).EndsWith(Ai222DefaultTwoSeats + "}"), "two_seats: the default JSON ends with the unset block");

        // 3. Identical rules, own fog: mirrored builds on first-land (human vs human) cost the same and each seat sees only its own ground.
        var m = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, opponentRace = MatchSetup.Human, computerSeat1 = false });
        Equal(2, FirstMatchTerrain.Fog(m, 0, 5, 13), "two_seats: seat 0 sees its hall"); Equal(0, FirstMatchTerrain.Fog(m, 0, 30, 13), "two_seats: seat 0 does not see the other hall");
        Equal(2, FirstMatchTerrain.Fog(m, 1, 30, 13), "two_seats: seat 1 sees its hall"); Equal(0, FirstMatchTerrain.Fog(m, 1, 5, 13), "two_seats: seat 1 does not see the other hall");
        int g0 = m.bank[1], g1 = m.bank[4], s0 = m.bank[2], s1 = m.bank[5];
        Equal("", FirstMatchSimulation.TryBuild(m, 0, 2, "Barracks", 9, 9, out string w0), "two_seats: seat 0 builds " + w0);
        Equal("", FirstMatchSimulation.TryBuild(m, 1, 8, "Barracks", 26, 9, out string w1), "two_seats: seat 1 builds the mirrored site " + w1);
        Equal(g0 - m.bank[1], g1 - m.bank[4], "two_seats: the same wood cost"); Equal(s0 - m.bank[2], s1 - m.bank[5], "two_seats: the same stone cost");
        Equal(FirstMatchSimulation.BuildUnexplored, TryReason(m, 0, 2, "Barracks", 26, 9), "two_seats: seat 0 cannot build on ground only seat 1 explored");
        Equal(FirstMatchSimulation.BuildUnexplored, TryReason(m, 1, 8, "Barracks", 9, 16), "two_seats: seat 1 cannot build on ground only seat 0 explored");
        Equal("", FirstMatchSimulation.PlacementError(m, 1, "Farm", 26, 16), "two_seats: PlacementError(team 1) reads the seat-1 fog");
        Equal(FirstMatchSimulation.BuildUnexplored, FirstMatchSimulation.PlacementError(m, "Farm", 26, 16), "two_seats: the old overload is still seat 0");
        m.bank[2] = 500; m.bank[5] = 500; int bc = m.bank[2];
        Equal("", FirstMatchWalls.TryBuildWallLine(m, 0, 2, 7, 17, 8, 17, out _, out int p0), "two_seats: seat 0 walls"); int d0 = bc - m.bank[2]; bc = m.bank[5];
        Equal("", FirstMatchWalls.TryBuildWallLine(m, 1, 8, 28, 17, 27, 17, out _, out int p1), "two_seats: seat 1 walls"); Equal(p0, p1, "two_seats: the same segments"); Equal(d0, bc - m.bank[5], "two_seats: the same wall cost");
        // the computer-seat mode still refuses seat 1 (AI-009 / AI-216 behavior)
        var dm = FirstMatchSimulation.NewMatch();
        Equal(FirstMatchSimulation.PlacementNotice(FirstMatchSimulation.BuildTeam, FirstMatchRaces.Human), FirstMatchSimulation.TryBuild(dm, 1, 8, "War Barracks", 26, 9, out string dr), "two_seats: the computer seat still cannot build by command"); Equal(FirstMatchSimulation.BuildTeam, dr, "two_seats: reason team");
        // scouting and gathering read seat 1's own fog
        var sc = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, opponentRace = MatchSetup.Human, computerSeat1 = false });
        Equal("", FirstMatchScout.Train(sc, 1), "two_seats: seat 1 trains a Scout"); for (int t = 0; t < 900 && !sc.units.Exists(u => u.team == 1 && FirstMatchScout.IsScout(u)); t++) FirstMatchSimulation.Step(sc, NoThink);
        var scout = sc.units.Find(u => u.team == 1 && FirstMatchScout.IsScout(u)); True(scout != null, "two_seats: the Scout is out");
        Equal("", FirstMatchSimulation.Issue(sc, 1, scout.id, FirstMatchScout.ExploreOrder, 0, 0, 0), "two_seats: seat 1 explores"); int before1 = Count(sc.twoSeats.fog1), before0 = Count(sc.humanVisibility);
        for (int t = 0; t < 40; t++) FirstMatchSimulation.Step(sc, NoThink);
        True(scout.order == FirstMatchScout.ExploreOrder && Count(sc.twoSeats.fog1) > before1 + 10 && Count(sc.humanVisibility) == before0, "two_seats: the Scout of seat 1 explores seat 1's fog only (" + scout.order + " " + before1 + "->" + Count(sc.twoSeats.fog1) + ", seat 0 " + before0 + "->" + Count(sc.humanVisibility) + ")");

        // 4. The HQs come from the state, not from ids 1 and 7.
        var h = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }); h.units.Find(u => u.id == 7).id = 77; h.units.Find(u => u.id == 1).id = 91;
        FirstMatchSimulation.Step(h); Equal("", h.outcome, "two_seats: renumbered HQs keep the match running");
        h.units.Find(u => u.id == 77).hp = 0; FirstMatchSimulation.Step(h); Equal("Victory", h.outcome, "two_seats: the seat-1 HQ dying ends it for seat 0");
        var h2 = FirstMatchSimulation.NewMatch(); h2.units.Find(u => u.id == 1).id = 91; h2.units.Find(u => u.id == 91).hp = 0; FirstMatchSimulation.Step(h2, NoThink); Equal("Defeat", h2.outcome, "two_seats: the seat-0 HQ dying ends it for seat 1");

        // 5. Saves: an old save without the block loads as the computer mode; the no-computer state survives a save and continues like the straight run.
        var old = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(FirstMatchSimulation.NewMatch()).Replace(Ai222DefaultTwoSeats, ""));
        True(!FirstMatchTwoSeats.Human1(old) && old.twoSeats != null, "two_seats: an old save loads as the computer mode");
        var straight = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }); for (int t = 0; t < 100; t++) FirstMatchSimulation.Step(straight);
        var back = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(straight)); Equal(MatchHash.Compute(straight), MatchHash.Compute(back), "two_seats: the saved state hashes the same");
        for (int t = 0; t < 100; t++) { FirstMatchSimulation.Step(straight); FirstMatchSimulation.Step(back); }
        Equal(MatchHash.Compute(straight), MatchHash.Compute(back), "two_seats: the loaded no-computer state continues like the straight run");
        var c0 = FirstMatchSimulation.NewMatch(); var c1 = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false });
        True(MatchHash.Compute(c0) != MatchHash.Compute(c1), "two_seats: the mode is part of the hash only when on");

        Debug.Log("AI222_TWO_SEATS commands=" + r.total + " accepted=" + acc + " rejected=" + rej + " hashes=" + a.Count + " bytes=" + r.text.Length + " chain=" + chain.ToString("x16") + " final=" + a[a.Count - 1]
            + " seat1_accepted=" + Acc("1:barracks") + Acc("1:farm1") + Acc("1:harbor") + Acc("1:board") + Acc("1:unload") + " fog=" + explored0 + "/" + explored1 + " idle_thinks=0");
        keys.Append(" two_seats=1");
    }

    // Batch entry for a quick rerun of this card alone: -executeMethod FirstMatchFixtureVerifier.RunTwoSeats.
    public static void RunTwoSeats()
    {
        try { VerifyTwoSeats(new System.Text.StringBuilder()); Debug.Log("AI222_ONLY_OK"); UnityEditor.EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogError(e); UnityEditor.EditorApplication.Exit(1); }
    }

    static string TryReason(MatchState s, int team, int worker, string kind, int x, int y) { FirstMatchSimulation.TryBuild(s, team, worker, kind, x, y, out string reason); return reason; }
    static int Count(int[] cells) { int n = 0; foreach (int c in cells) if (c > 0) n++; return n; }
}
