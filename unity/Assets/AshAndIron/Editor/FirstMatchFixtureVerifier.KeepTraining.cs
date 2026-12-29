using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-502 keep_training: turns between two soldiers, paid when training starts, quiet waiting (population, wood, saved gold), the
    // computer never using it, what switches it off, saves, and the 48 px switch at three phone sizes.
    static void VerifyKeepTraining(StringBuilder keys)
    {
        var large = FirstMatchComfort.LargeText;
        try { KeepRules(); KeepGeometry(); }
        finally { FirstMatchComfort.LargeText = large; }
        keys.Append(" keep_training=1");
    }

    static void KeepRules()
    {
        var s = FirstMatchSimulation.NewMatch();
        string footman = FirstMatchRaces.Footman, pikeman = FirstMatchRaces.Pikeman, barracks = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Barracks);
        string Set(string kind, bool on) => FirstMatchCommands.Apply(s, new MatchCommand(0, s.tick, MatchCommandKind.KeepTraining, target: on ? 1 : 0, extra: kind));
        void Step() => FirstMatchSimulation.Step(s, _ => { });
        ulong before = MatchHash.Compute(s);
        True(Set(footman, true).Length > 0, "keep_training: refused without a finished Barracks");
        True(Set(FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Vanguard), true).Length > 0, "keep_training: never a hero");
        True(Set(FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Blade), true).Length > 0, "keep_training: another race's soldier");
        Equal(before, MatchHash.Compute(s), "keep_training: refused and unused leave the state");

        var home = FirstMatchSimulation.Add(s, s.nextId++, 0, barracks, 9, 9, 500); s.units.Remove(home); home.order = "Ready"; s.buildings.Add(home);
        s.bank[0] = 1000; s.bank[1] = 500;
        Equal("", Set(footman, true), "keep_training: on"); Equal("", Set(pikeman, true), "keep_training: a second soldier");
        Equal("", Set(pikeman, true), "keep_training: on twice is once"); Equal(2, s.keep.Count, "keep_training: two entries");
        True(MatchHash.Compute(s) != before, "keep_training: the choice is in the hash");
        Step();
        Equal(1, home.queued, "keep_training: one at a time"); Equal(footman, FirstMatchTroops.HeadKind(s, home), "keep_training: the first switched on starts");
        Equal(1000 - FirstMatchTroops.GoldCost(footman), s.bank[0], "keep_training: paid when training starts");
        var saved = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s));
        Equal(MatchHash.Compute(s), MatchHash.Compute(saved), "keep_training: saved with the match");
        Equal(0, JsonUtility.FromJson<MatchState>("{}").keep.Count, "keep_training: an older save has none");
        Equal(0, FirstMatchSimulation.NewMatch().keep.Count, "keep_training: a new match starts with none");
        home.queued = 0; s.reserved[0] = 0; Step();
        Equal(pikeman, FirstMatchTroops.HeadKind(s, home), "keep_training: they take turns");

        // gold is saved for the soldier whose turn it is (Footman), though the cheaper order would fit a later one
        home.queued = 0; s.reserved[0] = 0; s.keep.Clear(); Set(pikeman, true); Set(footman, true);
        s.bank[0] = FirstMatchTroops.GoldCost(footman); Step();
        Equal(0, home.queued, "keep_training: saving for the Pikeman"); Equal(FirstMatchTroops.GoldCost(footman), s.bank[0], "keep_training: nothing spent");
        s.bank[0] = FirstMatchTroops.GoldCost(pikeman); Step();
        Equal(pikeman, FirstMatchTroops.HeadKind(s, home), "keep_training: starts when the gold is there");

        // no room: waits without spending
        home.queued = 0; s.reserved[0] = 0; s.bank[0] = 1000; int used = s.used[0]; s.used[0] = FirstMatchSimulation.PopulationLimit(s, 0); Step();
        Equal(0, home.queued, "keep_training: waits for population"); Equal(1000, s.bank[0], "keep_training: without paying"); s.used[0] = used;

        // a manual order goes first
        Equal("", FirstMatchTroops.Train(s, 0, home.id, footman, out _), "keep_training: a normal order"); Step();
        Equal(1, home.queued, "keep_training: nothing added behind a queued order");

        // the seat is the sender's: the other seat can neither switch this one off nor switch on for it
        FirstMatchCommands.Apply(s, new MatchCommand(1, s.tick, MatchCommandKind.KeepTraining, target: 0, extra: footman));
        FirstMatchCommands.Apply(s, new MatchCommand(1, s.tick, MatchCommandKind.KeepTraining, target: 1, extra: footman));
        True(FirstMatchKeepTraining.IsOn(s, 0, footman) && !s.keep.Exists(e => e / 100 == 1), "keep_training: a seat switches only its own");

        // cancelling a chosen soldier switches that soldier off
        int gold = s.bank[0], wood = s.bank[1];
        FirstMatchTroops.CancelNewest(s, 0, home.id, out _);
        True(s.bank[0] == gold + FirstMatchTroops.GoldCost(footman) && s.bank[1] == wood + FirstMatchTroops.UnitWood(footman), "keep_training: cancel pays back what was paid");
        Step(); Equal(gold + FirstMatchTroops.GoldCost(footman) - FirstMatchTroops.GoldCost(pikeman), s.bank[0], "keep_training: only the soldier still on starts again");
        FirstMatchTroops.CancelNewest(s, 0, home.id, out _); Set(pikeman, true);
        True(!FirstMatchKeepTraining.IsOn(s, 0, footman) && FirstMatchKeepTraining.IsOn(s, 0, pikeman), "keep_training: cancel switches that one off");
        Equal("", Set(pikeman, false), "keep_training: off"); Equal(0, s.keep.Count, "keep_training: empty again");

        // the last Barracks gone: off, and it stays off when a new one stands
        Set(footman, true); home.hp = 0; Step(); Equal(0, s.keep.Count, "keep_training: off with the building");

        // Workers: the Town Hall, a player's new worker stays idle
        var peasant = FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Worker);
        s.bank[0] = 1000; s.used[0] = 0; var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u)); Equal("", Set(peasant, true), "keep_training: workers");
        var had = s.units.Select(u => u.id).ToHashSet();
        for (int i = 0; i < FirstMatchTroops.TrainTicks(peasant) + 2; i++) Step();
        var made = s.units.Where(u => !had.Contains(u.id) && u.team == 0).ToList();
        Equal(1, made.Count, "keep_training: a worker came out"); Equal("Idle", made[0].order, "keep_training: and stays idle"); Equal(1, hall.queued, "keep_training: the next one started");

        // the computer never switches it on
        var c = FirstMatchSimulation.NewMatch();
        for (int i = 0; i < 2000; i++) FirstMatchSimulation.Step(c);
        Equal(0, c.keep.Count, "keep_training: the computer does not use it");
    }

    static void KeepGeometry()
    {
        foreach (var big in new[] { false, true })
        {
            FirstMatchComfort.LargeText = big;
            foreach (var px in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
            {
                var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
                string at = "keep_training: " + px + (big ? " large" : "");
                var row = FirstMatchRecruit.Row(h, 0, 0);
                var on = FirstMatchRecruit.Switch(h, row);
                var target = h.ToPixels(on);
                True(target.width >= FirstMatchGesture.MinTargetDp - .01f && target.height >= FirstMatchGesture.MinTargetDp - .01f, at + ": a 48 px switch");
                True(on.x >= row.x && on.yMax <= row.yMax + .01f && on.y >= row.y - .01f, at + ": inside the row");
                True(!on.Overlaps(FirstMatchRecruit.Plus(h, row, false)), at + ": clear of +1");
            }
        }
    }
}
