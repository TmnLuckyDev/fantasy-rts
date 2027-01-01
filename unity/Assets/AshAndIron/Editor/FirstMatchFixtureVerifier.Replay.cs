using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-221 (Q-P3) replay: a recorded scripted 3,000-tick two-seat match replays through MatchReplayer to the same hash at every checkpoint, twice;
// one command removed changes the hash from its tick on. The second-process half of the gate runs in MatchReplayBatch (two Unity launches).
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHeroBuyback()
    {
        var path = System.IO.Path.Combine(Application.dataPath, "..", "QuantumSim", "Parity", "ai-586-hero-buy-back.replay");
        var lines = new List<string>();
        Equal("", MatchReplayer.Run(System.IO.File.ReadAllText(path), lines, out int accepted, out int rejected), "hero_buyback: replay parses");
        Equal(2, accepted, "hero_buyback: march and buyback accepted");
        Equal(1, rejected, "hero_buyback: other hero remains locked");
        Equal("final:831:0062ba4d403cec5b", lines[lines.Count - 1], "hero_buyback: defeated hero returns in the recorded match");

        var settings = FirstMatchSettings.Defaults();
        settings.progression = true;
        settings.heroes = new[] { 0, 0 };
        settings.starting = new[] { 1000, 500, 100 };
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { standardKit = true }, settings);
        var hero = FirstMatchHeroes.LivingHero(s, 0);
        var hall = FirstMatchScout.Hall(s, 0);
        FirstMatchHeroes.RaiseTo(s, hero, 4);
        const int skill = FirstMatchKits.RallyingHorn;
        Equal("", FirstMatchKits.TryLearn(s, 0, skill, out _), "hero_buyback: learn before falling");
        Equal("", FirstMatchKits.TryLearn(s, 0, skill + FirstMatchKits.Rank2Order, out _), "hero_buyback: rank before falling");
        hero.hp = 0;
        s.used[0]--;
        FirstMatchSimulation.Step(s, NoThink);
        Equal("The hero has fallen.", FirstMatchKits.TryLearn(s, 0, FirstMatchKits.Brace, out _), "hero_buyback: ranks stay fixed while dead");
        int gold = s.bank[0], wood = s.bank[1];
        Equal("", FirstMatchTroops.Train(s, 0, hall.id, hero.kind, out _), "hero_buyback: Hall 1 accepts");
        Equal(gold - 460, s.bank[0], "hero_buyback: full gold");
        Equal(wood - 80, s.bank[1], "hero_buyback: full wood");
        FirstMatchTroops.Train(s, 0, hall.id, hero.kind, out var why);
        Equal(FirstMatchTroops.TrainHeroLimit, why, "hero_buyback: single queued hero");
        int ticks = FirstMatchTroops.TrainTicks(hero.kind);
        for (int i = 1; i < ticks; i++) FirstMatchSimulation.Step(s, NoThink);
        True(FirstMatchHeroes.LivingHero(s, 0) == null, "hero_buyback: full training time");
        FirstMatchSimulation.Step(s, NoThink);
        var returned = FirstMatchHeroes.LivingHero(s, 0);
        True(returned != null && returned.id != hero.id && returned.kind == hero.kind, "hero_buyback: same kind returns");
        Equal(240, FirstMatchHeroes.Xp(s, 0, returned.kind), "hero_buyback: XP");
        Equal(4, FirstMatchHeroes.LevelOf(s, 0, returned.kind), "hero_buyback: level");
        Equal(2, FirstMatchKits.Rank(s, 0, skill), "hero_buyback: learned skill and rank");
    }

    static void VerifyReplay(System.Text.StringBuilder keys)
    {
        var r = MatchReplayBatch.Script();
        int Acc(string k) => r.accepted.TryGetValue(k, out int n) ? n : 0;
        True(Acc("Research") >= 1 && Acc("UpgradeHall") >= 2 && Acc("HeroCast") >= 1 && Acc("Train") >= 8, "replay: the script has accepted research, hall upgrades, a hero cast and training (" + MatchReplayBatch.Summary(r) + ")");
        True(Acc("0:board") == 1 && Acc("0:unload") == 1, "replay: seat 0 boards and unloads a ferry (" + MatchReplayBatch.Summary(r) + ")");
        True(Acc("0:hero") == 1 && Acc("1:cast") == 1 && Acc("0:r1") == 1 && Acc("1:r1") == 1, "replay: both seats research and cast, seat 0 trains a hero");
        True(r.lateIndex >= 0 && r.live.Count == 31, "replay: 30 checkpoints and a final line");
        var a = new List<string>(); string e = MatchReplayer.Run(r.text, a, out int acc, out int rej);
        Equal("", e, "replay: the file parses"); Equal(string.Join("\n", r.live), string.Join("\n", a), "replay: every hash@tick equals the live run");
        var b = new List<string>(); MatchReplayer.Run(r.text, b, out _, out _);
        Equal(string.Join("\n", a), string.Join("\n", b), "replay: a second replay is byte-identical");
        Equal(r.total - r.rejected, acc, "replay: the replayer accepts exactly what the live run accepted");
        var rows = new List<string>(r.text.Split('\n')); int line = 5 + r.lateIndex; True(rows[line].StartsWith("cmd " + r.lateTick + " "), "replay: tamper target " + rows[line]);
        rows.RemoveAt(line); var c = new List<string>(); Equal("", MatchReplayer.Run(string.Join("\n", rows), c, out _, out _), "replay: tampered file parses");
        int first = -1; for (int i = 0; i < a.Count; i++) if (a[i] != c[i]) { first = i; break; }
        True(first >= 0, "replay: the tampered command changes a hash");
        int expect = (r.lateTick / MatchReplayBatch.Every + 1) * MatchReplayBatch.Every; if (expect > MatchReplayBatch.Ticks) expect = MatchReplayBatch.Ticks;
        True(first >= 0 && first <= (expect / MatchReplayBatch.Every) - 1 && a[first].Split(':')[0] == c[first].Split(':')[0], "replay: hashes before tick " + r.lateTick + " are equal and the first difference is at the next checkpoint (index " + first + ")");
        True(first >= 0 && a[a.Count - 1] != c[c.Count - 1], "replay: the final hash differs too");
        ulong chain = 14695981039346656037UL; foreach (var l in a) foreach (char ch in l) { chain ^= ch; chain *= 1099511628211UL; }
        Debug.Log("AI221_REPLAY commands=" + r.total + " accepted=" + acc + " rejected=" + rej + " hashes=" + a.Count + " bytes=" + r.text.Length + " chain=" + chain.ToString("x16") + " final=" + a[a.Count - 1] + " tamper_tick=" + r.lateTick + " first_diff=" + a[first].Split(':')[0]);
        keys.Append(" replay=1");
        VerifyHeroBuyback();
        keys.Append(" hero_buyback=1");
    }
}
