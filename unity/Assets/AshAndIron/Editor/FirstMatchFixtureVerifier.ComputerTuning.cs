using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-353f: the computer difficulty curve and its determinism proof (offline sim only; the computer has no Quantum port).
// computer_tuning: Easy < Normal < Hard on the first wave tick, the hall-hit tick, the passive defeat tick and the army at minute 5 and minute 8.
// computer_determinism: two identical runs and a save at tick 2500 (scout out, memory written) end on one hash; Easy and Hard repeat it shorter.
public static partial class FirstMatchFixtureVerifier
{
    // Batch entry for the 353f measurement only (the full RunOpeningEconomy stays the gate). Prints the AI353F_ lines and the keys.
    public static void RunComputerTuning()
    {
        var keys = new System.Text.StringBuilder(); VerifyComputerTuning(keys); VerifyComputerDeterminism(keys); ElfMatrixProbe();
        Debug.Log("AI353F_TUNING_SUCCEEDED" + keys);
    }

    sealed class TuneRun { public int FirstWave = -1, HallHit = -1, Defeat = -1, Army5, Army8, FirstScout = -1, MemoryAt = -1; public List<int> Launch = new List<int>(); }

    static int ComputerArmy(MatchState s) => s.units.FindAll(u => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && FirstMatchSimulation.IsCombat(u)).Count;

    static bool IsLiveRaider(MatchUnit u) => u.team == FirstMatchRaces.ComputerTeam && u.hp > 0 && u.order == "Raid";

    // The tower checks and held tuning measures have the same passive player and heal the Hall on every tick.
    sealed class HeldTuning
    {
        public readonly MatchState State;
        public readonly TuneRun Result = new TuneRun();
        readonly MatchUnit home;
        bool raidInProgress;

        public HeldTuning(string difficulty)
        {
            State = Ai135Passive(MatchSetup.Human, difficulty);
            home = State.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        }

        public void Advance(int until)
        {
            var s = State;
            while (s.tick < until && s.outcome.Length == 0)
            {
                FirstMatchSimulation.Step(s);
                home.hp = FirstMatchProgression.MaxHp(s, home);
                bool raiders = s.units.Exists(IsLiveRaider);
                if (raiders && !raidInProgress) Result.Launch.Add(s.tick);
                raidInProgress = raiders;
                if (Result.FirstScout < 0 && s.computerMemory.scoutId != 0) Result.FirstScout = s.tick;
                if (Result.MemoryAt < 0 && s.computerMemory.version != 0) Result.MemoryAt = s.tick;
                if (s.tick == 6000) Result.Army5 = ComputerArmy(s);
                if (s.tick == 9600) Result.Army8 = ComputerArmy(s);
            }
        }
    }

    static TuneRun TuneMatchUntilFall(string difficulty)
    {
        var run = new TuneRun();
        var s = Ai135Passive(MatchSetup.Human, difficulty);
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        while (s.tick < 12000 && s.outcome.Length == 0)
        {
            FirstMatchSimulation.Step(s);
            if (run.HallHit < 0 && home.hp < FirstMatchProgression.MaxHp(s, home)) run.HallHit = s.tick;
            if (run.FirstWave < 0 && s.units.Exists(IsLiveRaider)) run.FirstWave = s.tick;
        }
        if (s.outcome.Length > 0) run.Defeat = s.tick;
        return run;
    }

    const int NaturalScoutWindow = 9600;

    static int NaturalFirstScout(string difficulty)
    {
        var s = DeterminismStart(difficulty);
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        while (s.tick < NaturalScoutWindow && s.outcome.Length == 0) { StepWithRaidsRepelled(s, home); if (s.computerMemory.scoutId != 0) return s.tick; }
        return -1;
    }

    static void VerifyComputerTuning(System.Text.StringBuilder keys, IReadOnlyDictionary<string, int> naturalScoutTicks = null, IReadOnlyDictionary<string, HeldTuning> prepared = null)
    {
        var fall = new Dictionary<string, TuneRun>(); var held = new Dictionary<string, TuneRun>();
        foreach (var d in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            fall[d] = TuneMatchUntilFall(d);
            var hold = prepared != null && prepared.TryGetValue(d, out var prefix) ? prefix : new HeldTuning(d);
            hold.Advance(9600);
            held[d] = hold.Result;
            Debug.Log("AI353F_CURVE diff=" + d + " first_wave=" + fall[d].FirstWave + " hall_hit=" + fall[d].HallHit + " defeat=" + fall[d].Defeat + " army_5min=" + held[d].Army5 + " army_8min=" + held[d].Army8 +
                " launches=" + string.Join(",", held[d].Launch) + " first_scout=" + held[d].FirstScout + " memory_at=" + held[d].MemoryAt);
        }
        var e = fall[MatchSetup.Easy]; var n = fall[MatchSetup.Normal]; var h = fall[MatchSetup.Hard];
        True(e.FirstWave > n.FirstWave && n.FirstWave > h.FirstWave && h.FirstWave > 0, "AI-353f: the first wave is earlier on a harder level (" + e.FirstWave + ", " + n.FirstWave + ", " + h.FirstWave + ")");
        True(e.HallHit > n.HallHit && n.HallHit > h.HallHit && h.HallHit > 0, "AI-353f: the hall is hit earlier on a harder level (" + e.HallHit + ", " + n.HallHit + ", " + h.HallHit + ")");
        // AI-480: the 2000 HP hall that shoots beats the small Easy waves alone, so Easy may outlast the 12000 tick window (-1).
        True((e.Defeat < 0 || e.Defeat > n.Defeat) && n.Defeat > h.Defeat && h.Defeat > 0, "AI-353f: the passive player falls earlier on a harder level (" + e.Defeat + ", " + n.Defeat + ", " + h.Defeat + ")");
        var he = held[MatchSetup.Easy]; var hn = held[MatchSetup.Normal]; var hh = held[MatchSetup.Hard];
        True(he.Army5 < hn.Army5 && hn.Army5 < hh.Army5, "AI-353f: a bigger army at minute 5 on a harder level (" + he.Army5 + ", " + hn.Army5 + ", " + hh.Army5 + ")");
        True(he.Army8 < hn.Army8 && hn.Army8 < hh.Army8, "AI-353f: a bigger army at minute 8 on a harder level (" + he.Army8 + ", " + hn.Army8 + ", " + hh.Army8 + ")");
        // AI-353g: the scout now needs only one idle unit above Guard. Natural passive run on the AI-373 setup (invulnerable Hall, raiders beaten at its door, so no wave stays live): Easy never scouts, Normal and Hard send one.
        // The current-plan escalation matches already cover the same opening and scout window.
        var nat = naturalScoutTicks ?? new Dictionary<string, int>
        {
            [MatchSetup.Easy] = NaturalFirstScout(MatchSetup.Easy),
            [MatchSetup.Normal] = NaturalFirstScout(MatchSetup.Normal),
            [MatchSetup.Hard] = NaturalFirstScout(MatchSetup.Hard)
        };
        Debug.Log("AI353G_NATURAL_SCOUT natural_first easy=" + nat[MatchSetup.Easy] + " normal=" + nat[MatchSetup.Normal] + " hard=" + nat[MatchSetup.Hard]);
        True(nat[MatchSetup.Easy] < 0, "AI-353g: Easy never scouts (" + nat[MatchSetup.Easy] + ")");
        True(nat[MatchSetup.Normal] > 0 && nat[MatchSetup.Normal] < 9600, "AI-353g: a natural Normal scout leaves within 9600 ticks (natural_first=" + nat[MatchSetup.Normal] + ")");
        True(nat[MatchSetup.Hard] > 0 && nat[MatchSetup.Hard] < 9600, "AI-353g: a natural Hard scout leaves within 9600 ticks (natural_first=" + nat[MatchSetup.Hard] + ")");
        keys.Append(" computer_tuning=1");
    }

    // One passive-vs-computer run on an invulnerable Hall, raiders beaten at its door (the AI-373 setup, so waves keep coming and scouts can leave).
    static MatchState DeterminismStart(string difficulty) => Ai135Passive(MatchSetup.Human, difficulty);

    static void StepWithRaidsRepelled(MatchState s, MatchUnit home)
    {
        const int c = FirstMatchRaces.ComputerTeam;
        FirstMatchSimulation.Step(s); home.hp = FirstMatchProgression.MaxHp(s, home);
        s.units.RemoveAll(u => u.team == c && u.hp > 0 && u.order == "Raid" && (u.x - home.x) * (u.x - home.x) + (u.y - home.y) * (u.y - home.y) < 64);
    }

    static void SendScout(MatchState s)
    {
        const int c = FirstMatchRaces.ComputerTeam; MatchUnit pick = null; var army = s.units.FindAll(u => u.team == c && u.hp > 0 && FirstMatchSimulation.IsCombat(u)); army.Sort((x, y) => x.id.CompareTo(y.id));
        foreach (var u in army) if (u.order == "Idle" && !FirstMatchRaces.IsHero(u.kind) && FirstMatchRaces.RoleOf(u.kind) != Role.Siege) { pick = u; break; }
        if (s.computerMemory.scoutId != 0) return; // AI-353g: a natural scout may already be out; keep it
        if (pick == null || !FirstMatchComputerMemory.StalestApproach(s, c, out int sector, out _) || !FirstMatchComputerMemory.SectorCell(s, sector, out int x0, out int y0)) return;
        if (FirstMatchSimulation.Issue(s, c, pick.id, "Move", x0, y0, 0) != "") return; var m = FirstMatchComputerMemory.Writable(s); m.scoutId = pick.id; m.scoutAt = s.tick;
    }

    const int ScriptedScoutTick = 2500;

    static ulong DeterminismRun(MatchState s, int ticks, int saveAt, out string save, out string note)
    {
        save = null; note = "";
        var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        // A save taken at the scout tick already contains the order.
        bool scoutPending = s.tick < ScriptedScoutTick;
        while (s.tick < ticks)
        {
            if (scoutPending && s.tick == ScriptedScoutTick) SendScout(s);
            if (s.tick == saveAt)
            {
                note = "scout=" + s.computerMemory.scoutId + " scoutAt=" + s.computerMemory.scoutAt + " memory=" + s.computerMemory.version;
                save = JsonUtility.ToJson(s);
            }
            StepWithRaidsRepelled(s, home);
        }
        return MatchHash.Compute(s);
    }

    static ulong DeterminismResume(string difficulty, int ticks, string save)
    {
        var loaded = JsonUtility.FromJson<MatchState>(save);
        True(MatchSaveStore.IsValid(loaded), "AI-353f: the " + difficulty + " mid-run save is valid");
        return DeterminismRun(loaded, ticks, -1, out _, out _);
    }

    static void VerifyComputerDeterminism(System.Text.StringBuilder keys)
    {
        // Measured (AI-353f): in a passive run the computer never has a surplus unit while a wave is near due, so its scout never leaves by itself. At tick 2500 the fixture sends the lowest-id idle fighter
        // on the computer's own scout order (a plain Move to the stalest approach sector, scoutId and scoutAt written), identically in every run; the save is taken right after.
        const int saveAt = ScriptedScoutTick;
        ulong a = DeterminismRun(DeterminismStart(MatchSetup.Normal), 6000, saveAt, out string save, out string note);
        ulong b = DeterminismRun(DeterminismStart(MatchSetup.Normal), 6000, -1, out _, out _);
        Equal(a, b, "AI-353f: two Normal runs of 6000 ticks end on one hash");
        ulong c = DeterminismResume(MatchSetup.Normal, 6000, save); Equal(a, c, "AI-353f: a save and load at tick " + saveAt + " ends on the uninterrupted hash (" + note + ")");
        True(note.Contains("memory=1") && !note.Contains("scout=0 "), "AI-353f: the save carried a scout and written memory (" + note + ")");
        string line = "AI353F_DETERMINISM normal=" + a.ToString("x16") + " resumed=" + c.ToString("x16") + " save_at=" + saveAt + " " + note;
        foreach (var d in new[] { MatchSetup.Easy, MatchSetup.Hard })
        {
            int ticks = d == MatchSetup.Hard ? 3000 : 3600;
            ulong x = DeterminismRun(DeterminismStart(d), ticks, ticks / 2, out save, out _);
            ulong y = DeterminismResume(d, ticks, save);
            Equal(x, y, "AI-353f: a " + d + " save and load at tick " + ticks / 2 + " ends on the uninterrupted hash"); line += " " + d + "=" + x.ToString("x16");
        }
        Debug.Log(line);
        keys.Append(" computer_determinism=1");
    }

    // Diagnostic only (no assertion, not in RunOpeningEconomy): why the Elf computer needs far longer than the Orc to end a passive match after AI-378.
    // Every 300 ticks: the computer's combat units by order (Idle / Move / Raid / Attack / other) and how far the Raid units are from the player Hall.
    static void ElfMatrixProbe()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        foreach (var comp in new[] { FirstMatchRaces.Orc, FirstMatchRaces.Elf })
        {
            var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Human, opponentRace = comp, difficulty = MatchSetup.Normal }, FirstMatchSettings.SkirmishDefaults());
            Equal("", FirstMatchSimulation.IssueGroup(s, 0, s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).ConvertAll(u => u.id).ToArray(), "Gather", 0, 0, out _), "probe workers");
            var home = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)); int prev = 0, hit = -1; var launches = new List<string>(); var rows = new List<string>();
            while (s.tick < 8000 && s.outcome.Length == 0)
            {
                FirstMatchSimulation.Step(s); if (hit < 0 && home.hp < FirstMatchProgression.MaxHp(s, home)) hit = s.tick;
                int raiders = s.units.FindAll(u => u.team == c && u.hp > 0 && u.order == "Raid").Count; if (raiders > 0 && prev == 0) launches.Add(s.tick + ":" + raiders); prev = raiders;
                if (s.tick % 600 == 0)
                {
                    var army = s.units.FindAll(u => u.team == c && u.hp > 0 && FirstMatchSimulation.IsCombat(u)); int idle = 0, mv = 0, raid = 0, atk = 0, other = 0, far = 0;
                    foreach (var u in army) { if (u.order == "Idle") idle++; else if (u.order == "Move") mv++; else if (u.order == "Raid") { raid++; if ((u.x - home.x) * (u.x - home.x) + (u.y - home.y) * (u.y - home.y) > 400) far++; } else if (u.order == "Attack") atk++; else other++; }
                    rows.Add(s.tick + "[n=" + army.Count + " idle=" + idle + " move=" + mv + " raid=" + raid + "/far" + far + " atk=" + atk + " other=" + other + " hall=" + home.hp + "]");
                }
            }
            Debug.Log("AI353F_ELF_PROBE computer=" + comp + " end=" + s.tick + " " + s.outcome + " hall_hit=" + hit + " launches=" + string.Join(",", launches) + " " + string.Join(" ", rows));
        }
    }
}
