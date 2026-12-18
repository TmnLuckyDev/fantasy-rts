// AI-237: headless checks of the world start, seats, race loads, outcome from the living Hall and determinism (no session, no AppId). The P1 oracle parity is
// WorldParity (Tools/world-parity.ps1); this covers what a parity script cannot show: the start of every race pair, the outcome rule and the equal checksums of two clients.
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldEconomyTest.Run   -> AI237_WORLD_ECONOMY_OK checks=N or AI237_WORLD_ECONOMY_FAILED <what>
using System;
using System.IO;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldEconomyTest
    {
        static int checks;
        static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("check failed: " + what); }

        public static void Run()
        {
            try { Execute(); Debug.Log("AI237_WORLD_ECONOMY_OK checks=" + checks); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI237_WORLD_ECONOMY_FAILED " + e); EditorApplication.Exit(1); }
        }

        static SimScript Setup(string map, string a, string b, bool nocomputer, string stock = "0,0,0") =>
            SimScript.Parse($"AIREPLAY 1\nsetup {a} {b} normal{(nocomputer ? " nocomputer" : "")}\nsettings {map} 500 180,110,60 {stock} 0,0,0 0\nticks 100\nevery 10\n");

        static WorldUnit* Unit(Frame f, int id) { var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Id == id) return u; return null; }
        static int Count(Frame f) { int n = 0; var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out _)) n++; return n; }
        static OrderCommand Gather(int id, int res) => OrderCommand.Of(new SimOrder(SimKind.Issue, new[] { id }, res, 0, 0, "Gather"));

        static void Execute()
        {
            // 1. the start of First Land and of file maps for every race pair
            using (var e = WorldParity.Make(Setup("first-land", "human", "orc", false)))
            {
                var f = e.Frame;
                Check(Count(f) == 11 && f.Global->NextId == 12 && f.Global->WUsed[0] == 5 && f.Global->WUsed[1] == 4, "first-land roster, next id and population");
                Check(f.Global->Bank[0] == 180 && f.Global->Bank[1] == 110 && f.Global->Bank[2] == 60 && f.Global->Bank[3] == 180 && f.Global->Bank[5] == 60, "first-land bank 180/110/60 for both seats");
                Check(Unit(f, 1)->X == 5 && Unit(f, 7)->X == 30 && WorldSim.KindOf(f, Unit(f, 1)) == "Town Hall" && WorldSim.KindOf(f, Unit(f, 7)) == "Great Hall", "Halls of the two seats");
                Check(Unit(f, 8)->Hp == 55 && WorldSim.KindOf(f, Unit(f, 8)) == "Peon" && f.Global->WComputerSeat1 == 1, "Peon of seat 1, computer flag from the setup");
            }
            string[][] pairs = { new[] { "ashford-original", "dwarf", "undead" }, new[] { "pinewatch-vale", "elf", "orc" }, new[] { "twinmere-basin", "human", "elf" }, new[] { "ironbreak-pass", "orc", "dwarf" }, new[] { "ashford-expanded", "undead", "human" } };
            foreach (var p in pairs)
                using (var e = WorldParity.Make(Setup(p[0], p[1], p[2], true)))
                {
                    var f = e.Frame;
                    Check(Count(f) == 20 && f.Global->NextId == 21 && f.Global->WUsed[0] == 9 && f.Global->WUsed[1] == 9 && f.Global->WComputerSeat1 == 0, p[0] + ": 20 entities, next id 21, population 9 and 9, two human seats");
                    var h0 = Unit(f, 1); var h1 = Unit(f, 7);
                    Check(h0->Role == WorldRules.Headquarters && h1->Team == 1 && h0->Hp == WorldRules.SpawnHp(WorldRules.RaceIndex(p[1]), WorldRules.Headquarters), p[0] + ": Hall hp from the seat's race");
                    var nav = WorldNav.Get(f.Global->WMap);
                    for (int id = 1; id <= 20; id++) { var u = Unit(f, id); Check(u != null && nav.Passable(u->X, u->Y), p[0] + ": unit " + id + " stands on open ground"); }
                }
            Check(WorldRules.LoadAmount(WorldRules.Dwarf, WorldRules.Stone, 25) == 29 && WorldRules.LoadAmount(WorldRules.Dwarf, WorldRules.Gold, 25) == 25 && WorldRules.LoadAmount(WorldRules.Undead, WorldRules.Wood, 25) == 23
                && WorldRules.LoadAmount(WorldRules.Elf, WorldRules.Stone, 25) == 25 && WorldRules.LoadAmount(WorldRules.Orc, WorldRules.Gold, 25) == 25, "race load hooks: Dwarf stone 29, Undead 23, others 25");

            // 2. both seats act, a foreign id is refused, a Hall and a blade cannot gather
            using (var e = WorldParity.Make(Setup("first-land", "human", "orc", true)))
            {
                var f = e.Frame;
                e.AddCommand(0, Gather(2, 0)); e.AddCommand(1, Gather(8, 0)); e.AddCommand(1, Gather(2, 0)); e.AddCommand(0, Gather(1, 0)); e.AddCommand(0, Gather(5, 0));
                e.Step();
                Check(f.Global->Accepted == 2 && f.Global->Rejected == 3 && f.Global->ForeignRejected == 1, "two accepted, forged id, Hall and blade refused");
                Check(Unit(f, 2)->Order == WorldSim.Gather && Unit(f, 8)->Order == WorldSim.Gather && Unit(f, 5)->Order == WorldSim.Idle, "orders of both seats applied, blade untouched");
                for (int i = 0; i < 400; i++) e.Step();
                Check(f.Global->Bank[0] > 180 && f.Global->Bank[3] > 180, "both seats banked gold");
            }

            // 3. the outcome comes from the living Hall of each seat, and the match stops
            for (int mode = 0; mode < 3; mode++)
                using (var e = WorldParity.Make(Setup("first-land", "human", "orc", true)))
                {
                    var f = e.Frame; e.Step(); e.Step();
                    if (mode != 0) Unit(f, 1)->Hp = 0; // seat 0 loses its Hall
                    if (mode != 1) Unit(f, 7)->Hp = 0; // seat 1 loses its Hall
                    e.Step(); int tick = f.Global->Tick;
                    int want = mode == 0 ? 1 : mode == 1 ? 2 : 3; // Victory, Defeat, Draw
                    Check(f.Global->WOutcome == want, "outcome " + WorldSim.OutcomeNames[want]);
                    e.AddCommand(0, Gather(2, 0)); e.Step(); e.Step();
                    Check(f.Global->Tick == tick && f.Global->Accepted == 0 && f.Global->Rejected == 1, "after the outcome the tick stops and orders are refused");
                    Check(WorldSummary.Row(f, 9).Contains("\"outcome\":\"" + WorldSim.OutcomeNames[want] + "\",\"outcomeReason\":\"headquarters\",\"outcomeTick\":" + tick), "summary reports the outcome and its tick");
                }

            // 4. two clients, one script: equal checksums every tick; emptying the field cache every tick changes nothing
            var script = SimScript.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", "p1-economy-first-land.replay")));
            using (var A = WorldParity.Make(script)) using (var B = WorldParity.Make(script))
            {
                var sa = SimScript.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", "p1-economy-first-land.replay")));
                var sb = SimScript.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", "p1-economy-first-land.replay")));
                ulong last = 0;
                for (int t = 0; t < 600; t++)
                {
                    sa.Feed(t, (seat, o) => A.AddCommand(seat, OrderCommand.Of(o))); sb.Feed(t, (seat, o) => B.AddCommand(seat, OrderCommand.Of(o)));
                    NavWorld.FlushEveryTick = false; A.Step(); NavWorld.FlushEveryTick = true; B.Step();
                    Check(A.Frame.CalculateChecksum() == B.Frame.CalculateChecksum(), "checksums equal at tick " + (t + 1));
                    last = A.Frame.CalculateChecksum();
                }
                NavWorld.FlushEveryTick = false;
                Check(last != 0 && A.Frame.Global->Bank[0] > 180, "the run did real work");
            }
        }
    }
}
