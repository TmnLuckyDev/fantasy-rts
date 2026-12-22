using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-353b computer_memory_section: the optional last-seen memory save section. Old saves load as version 0 with the same hash, a written section round-trips
// with a stable hash that differs from the empty one, and a wrong sectors length is an invalid save.
public static partial class FirstMatchFixtureVerifier
{
    private const string Ai353bDefaultMemory = ",\"computerMemory\":{\"version\":0,\"sectors\":[],\"scoutId\":0,\"scoutAt\":0}"; // AI-353b: the empty block, just before twoSeats

    static void VerifyComputerMemorySection(System.Text.StringBuilder keys)
    {
        // 1. An old save (no key) loads unchanged: version 0, empty section, identical hash.
        var s = FirstMatchSimulation.NewMatch(); for (int t = 0; t < 60; t++) FirstMatchSimulation.Step(s);
        string json = JsonUtility.ToJson(s); True(json.Contains(Ai353bDefaultMemory), "computer_memory_section: the default JSON carries the empty block");
        var old = JsonUtility.FromJson<MatchState>(json.Replace(Ai353bDefaultMemory, ""));
        True(old.computerMemory != null && old.computerMemory.version == 0 && old.computerMemory.sectors.Length == 0 && old.computerMemory.scoutId == 0, "computer_memory_section: an old save loads with an empty version-0 section");
        ulong empty = MatchHash.Compute(s);
        Equal(empty, MatchHash.Compute(old), "computer_memory_section: the old save hashes the same");
        True(MatchSaveStore.IsValid(old), "computer_memory_section: the old save is valid");
        Equal(30, FirstMatchComputerMemory.SectorCount(s), "computer_memory_section: first-land has 6 x 5 sectors");

        // 2. A hand-built version-1 section round-trips with a stable hash that differs from the empty one.
        var w = JsonUtility.FromJson<MatchState>(json); w.computerMemory.version = 1; w.computerMemory.sectors = new int[90]; w.computerMemory.scoutId = 5;
        for (int i = 0; i < 90; i++) w.computerMemory.sectors[i] = i % 3 == 1 ? 40 + i : i * 7;
        True(MatchSaveStore.IsValid(w), "computer_memory_section: the written section is valid");
        ulong hw = MatchHash.Compute(w);
        var back = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(w));
        Equal(1, back.computerMemory.version, "computer_memory_section: version survives"); Equal(90, back.computerMemory.sectors.Length, "computer_memory_section: sectors survive"); Equal(5, back.computerMemory.scoutId, "computer_memory_section: scoutId survives");
        Equal(hw, MatchHash.Compute(back), "computer_memory_section: the round trip hashes the same");
        Equal(hw, MatchHash.Compute(w), "computer_memory_section: the hash is stable");
        True(hw != empty, "computer_memory_section: the written section changes the hash");
        w.computerMemory.sectors[4]++; True(MatchHash.Compute(w) != hw, "computer_memory_section: a sector value is hashed");

        // 3. A wrong sectors length (or a negative value) is an invalid save.
        var bad = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(back)); bad.computerMemory.sectors = new int[87];
        True(!MatchSaveStore.IsValid(bad), "computer_memory_section: a wrong sectors length is invalid");
        var neg = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(back)); neg.computerMemory.sectors[0] = -1;
        True(!MatchSaveStore.IsValid(neg), "computer_memory_section: a negative value is invalid");

        Debug.Log("AI353B_COMPUTER_MEMORY empty=" + empty.ToString("x16") + " written=" + hw.ToString("x16"));
        keys.Append(" computer_memory_section=1");
    }

    // AI-353c computer_memory: the computer records what it sees, the memory decays when read and waves are gated on it.
    // A sector whose centre the computer cannot see, holding cells it does see (7+ cells from its base, so no home defence): an army shown there is remembered after it walks out of sight.
    static bool MemorySpot(MatchState s, out List<int> cells, out int sector)
    {
        const int c = FirstMatchRaces.ComputerTeam; int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s), cols = (w + 5) / 6; cells = new List<int>(); sector = -1;
        var hall = FirstMatchComputer.Hall(s);
        for (int sy = 0; sy * 6 < h; sy++) for (int sx = 0; sx * 6 < w; sx++)
        {
            if (FirstMatchSimulation.TeamSees(s, c, new MatchUnit { x = System.Math.Min(w - 1, sx * 6 + 3), y = System.Math.Min(h - 1, sy * 6 + 3), hp = 1, team = 0 })) continue;
            var list = new List<int>();
            for (int y = sy * 6; y < System.Math.Min(h, sy * 6 + 6); y++) for (int x = sx * 6; x < System.Math.Min(w, sx * 6 + 6); x++)
            {
                if (!FirstMatchTerrain.IsPassable(s, x, y) || !FirstMatchSimulation.TeamSees(s, c, new MatchUnit { x = x, y = y, hp = 1, team = 0 })) continue;
                bool far = (x - hall.x) * (x - hall.x) + (y - hall.y) * (y - hall.y) >= 49;
                foreach (var b in s.buildings) if (b.team == c && b.hp > 0 && (x - b.x) * (x - b.x) + (y - b.y) * (y - b.y) < 49) far = false;
                if (far) list.Add(y * w + x);
            }
            if (list.Count > 0) { cells = list; sector = sy * cols + sx; return true; }
        }
        return false;
    }

    static List<MatchUnit> ShowArmy(MatchState s, List<int> cells, int count)
    {
        int w = FirstMatchTerrain.Width(s); var army = new List<MatchUnit>();
        for (int i = 0; i < count; i++) army.Add(FirstMatchSimulation.Add(s, s.nextId++, 0, "Footman", cells[i % cells.Count] % w, cells[i % cells.Count] / w, FirstMatchRaces.SpawnHp("Footman")));
        return army;
    }

    static void WalkOut(List<MatchUnit> army) { for (int i = 0; i < army.Count; i++) { army[i].x = 40 + i / 6; army[i].y = 26 + i % 6; } } // far out of every computer sight (as the hidden AI-350 army)

    static void VerifyComputerMemory(System.Text.StringBuilder keys)
    {
        long foot = (long)FirstMatchRaces.SpawnHp("Footman") * FirstMatchRaces.Of("Footman").Damage, shown = 12 * foot;
        Equal("600,1800,3600", FirstMatchComputerMemory.MemoryTicks(WaveSetup(MatchSetup.Easy, 0)) + "," + FirstMatchComputerMemory.MemoryTicks(WaveSetup(MatchSetup.Normal, 0)) + "," + FirstMatchComputerMemory.MemoryTicks(WaveSetup(MatchSetup.Hard, 0)), "AI-353c: MemoryTicks per difficulty");
        Equal("1000,500,0,0,0", FirstMatchComputerMemory.Aged(1000, 0, 1800) + "," + FirstMatchComputerMemory.Aged(1000, 900, 1800) + "," + FirstMatchComputerMemory.Aged(1000, 1800, 1800) + "," + FirstMatchComputerMemory.Aged(1000, 5000, 1800) + "," + FirstMatchComputerMemory.Aged(0, 3, 1800), "AI-353c: decay is linear in integers and ends at MemoryTicks");

        // Normal walk-out: the army is shown (the wave holds), then walks out of sight. The memory keeps the hold until it has faded below the margin, or HoldTicks.
        var n = WaveSetup(MatchSetup.Normal, 0); True(MemorySpot(n, out var cells, out int sector), "AI-353c: a sector the computer sees only partly");
        True(n.computerMemory.version == 0 && MatchHash.Compute(n) == MatchHash.Compute(JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(n))), "AI-353c: no write, no section (version 0)");
        var army = ShowArmy(n, cells, 12); Equal(shown, FirstMatchComputer.SeenDefence(n, 1), "AI-353c: the shown army is live defence");
        FirstMatchComputer.Think(n); Equal(0, RaidCount(n), "AI-353c: the wave holds against the shown army");
        Equal("1," + shown + ",1500", n.computerMemory.version + "," + n.computerMemory.sectors[3 * sector] + "," + n.computerMemory.sectors[3 * sector + 1], "AI-353c: the sighting is written (version 1 on the first non-zero write)");
        int quiet = 0; for (int i = 0; i < n.computerMemory.sectors.Length; i += 3) if (n.computerMemory.sectors[i] == 0 && i != 3 * sector) quiet++;
        True(quiet >= 1, "AI-353c: sectors without an army are written too (0 defence)");
        WalkOut(army); int walkTick = n.tick; Equal(shown, FirstMatchComputer.SeenDefence(n, 1), "AI-353c: just out of sight the memory is still whole");
        n.tick = walkTick + 900; Equal(shown / 2, FirstMatchComputer.SeenDefence(n, 1), "AI-353c: half the memory time, half the defence"); n.tick = walkTick;
        ulong before = MatchHash.Compute(n); n.tick = walkTick + 900; FirstMatchComputer.SeenDefence(n, 1); n.tick = walkTick; Equal(before, MatchHash.Compute(n), "AI-353c: reading the memory never writes it back");
        int launch = -1; var cold = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(n)); // the same state, read once without ever having seen the army (the old live-only gate)
        cold.computerMemory = new MatchComputerMemory(); FirstMatchComputer.Think(cold); int oldLaunch = RaidCount(cold) > 0 ? cold.tick : -1;
        while (launch < 0 && n.tick < walkTick + 4000) { n.tick += 20; FirstMatchComputer.Think(n); if (RaidCount(n) > 0) launch = n.tick; }
        int hold = 1500 + FirstMatchComputer.Normal.HoldTicks;
        True(oldLaunch == walkTick, "AI-353c: without memory the wave leaves at once (tick " + oldLaunch + ")");
        True(launch > walkTick + 1000 && launch < hold, "AI-353c: with memory the wave waits for the fade, before HoldTicks (tick " + launch + ", hold " + hold + ")");
        Equal(shown + ",1500", n.computerMemory.sectors[3 * sector] + "," + n.computerMemory.sectors[3 * sector + 1], "AI-353c: the stored sector never changed while unseen");

        // Easy forgets after 600 ticks: whole at 0, a little left at 580, nothing at 600.
        var e = WaveSetup(MatchSetup.Easy, 0); e.tick = FirstMatchComputer.Easy.FirstWaveTick; True(MemorySpot(e, out var ecells, out int esector), "AI-353c: an Easy sector");
        var earmy = ShowArmy(e, ecells, 12); FirstMatchComputer.Think(e); Equal(0, RaidCount(e), "AI-353c: Easy holds against the shown army"); WalkOut(earmy); int ewalk = e.tick;
        e.tick = ewalk + 580; long left580 = FirstMatchComputer.SeenDefence(e, 1); e.tick = ewalk + 600; long left600 = FirstMatchComputer.SeenDefence(e, 1); e.tick = ewalk;
        True(left580 > 0 && left580 == shown * 20 / 600, "AI-353c: Easy still remembers a little at 580 ticks (" + left580 + ")"); Equal(0L, left600, "AI-353c: Easy has forgotten at 600 ticks");
        int elaunch = -1; while (elaunch < 0 && e.tick < ewalk + 1000) { e.tick += 20; FirstMatchComputer.Think(e); if (RaidCount(e) > 0) elaunch = e.tick; }
        True(elaunch > ewalk && elaunch <= ewalk + 600, "AI-353c: the Easy wave leaves within 600 ticks of the walk-out (tick " + elaunch + ")");

        // Seen empty overwrites: footmen standing in a sector whose centre the computer sees are written, and removed they leave 0 defence at once (it learns they left).
        var q = WaveSetup(MatchSetup.Normal, 4); int qsector = 26 / 6 * ((FirstMatchTerrain.Width(q) + 5) / 6) + 73 / 6; var qarmy = q.units.FindAll(u => u.team == 0 && u.kind == "Footman"); FirstMatchComputer.Think(q);
        Equal(4 * foot, (long)q.computerMemory.sectors[3 * qsector], "AI-353c: seen defence is written");
        q.units.RemoveAll(u => qarmy.Contains(u)); q.tick += 20; FirstMatchComputer.Think(q);
        Equal(0, q.computerMemory.sectors[3 * qsector], "AI-353c: a sector seen empty is overwritten with 0");
        // Save at N/2, load, run to N: the same hash as an uninterrupted run.
        var g = WaveSetup(MatchSetup.Normal, 0); MemorySpot(g, out var gcells, out _); var garmy = ShowArmy(g, gcells, 12); FirstMatchComputer.Think(g); WalkOut(garmy);
        string start = JsonUtility.ToJson(g); var a = JsonUtility.FromJson<MatchState>(start); var b = JsonUtility.FromJson<MatchState>(start);
        for (int i = 0; i < 1200; i++) FirstMatchSimulation.Step(a);
        for (int i = 0; i < 600; i++) FirstMatchSimulation.Step(b);
        b = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(b)); True(MatchSaveStore.IsValid(b), "AI-353c: the half-way save is valid");
        for (int i = 0; i < 600; i++) FirstMatchSimulation.Step(b);
        Equal(MatchHash.Compute(a), MatchHash.Compute(b), "AI-353c: save at N/2, load, run to N hashes as the uninterrupted run");
        True(a.computerMemory.version == 1 && a.tick == 2700, "AI-353c: the run wrote memory (version " + a.computerMemory.version + ", tick " + a.tick + ")");
        Debug.Log("AI353C_COMPUTER_MEMORY shown=" + shown + " old_launch=" + oldLaunch + " normal_launch=" + launch + " normal_hold=" + hold + " easy_walk=" + ewalk + " easy_launch=" + elaunch + " easy_580=" + left580 + " easy_600=" + left600 + " memory_ticks=600,1800,3600 hash=" + MatchHash.Compute(a).ToString("x16"));
        keys.Append(" computer_memory=1");
    }
}