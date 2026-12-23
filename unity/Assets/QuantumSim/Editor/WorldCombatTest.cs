// AI-241: headless checks of the combat core that a parity script cannot show by itself: the Attack order's validation, an arrow in flight (launch, flight ticks, landing damage, the
// missile list), population release and removal of a dead unit, CallDefenders (Defend, anchor, attacker id), an outcome from a Hall killed by a strike, and equal checksums of two
// clients over the combat scripts with the flow-field cache flushed every tick on one of them (the target grids and the occupancy are scratch rebuilt each step, so a second client,
// a rollback or a flush must not change a byte).
// The oracle parity itself is WorldParity (Tools/world-parity.ps1, p1-combat-*.replay).
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldCombatTest.Run   -> AI241_WORLD_COMBAT_OK checks=N or AI241_WORLD_COMBAT_FAILED <what>
using System;
using System.IO;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldCombatTest
    {
        static int checks;
        static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("check failed: " + what); }

        public static void Run()
        {
            try { Execute(); Debug.Log("AI241_WORLD_COMBAT_OK checks=" + checks); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI241_WORLD_COMBAT_FAILED " + e); EditorApplication.Exit(1); }
        }

        static SimScript Setup(string spawns) =>
            SimScript.Parse($"AIREPLAY 1\nsetup human orc normal\nsettings first-land 500 180,110,60 0,0,0 0,0,0 0\nticks 100\nevery 10\n{spawns}");
        // AI-240: the first fog is computed before the script's spawns; give the added units their sight before the first order or step.
        static FrameEmulator Make(string spawns) { var e = WorldParity.Make(Setup(spawns)); WorldFog.Recompute(e.Frame); return e; }
        static WorldUnit* Unit(Frame f, int id) { var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Id == id) return u; return null; }
        static string Apply(Frame f, int seat, int kind, string ids, int target, string extra)
        {
            var p = ids.Split(','); var a = new int[p.Length]; for (int i = 0; i < p.Length; i++) a[i] = int.Parse(p[i]);
            return SimCommands.Apply(f, seat, new SimOrder(kind, a, 0, 0, target, extra));
        }
        static string Text(string name) => File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", name));

        static void Execute()
        {
            // 1. Attack validation: own unit, worker, group Attack (the oracle has none), missing id, a hostile entity
            using (var e = Make("spawn 0 Blade 27 10\n"))
            {
                var f = e.Frame;
                Check(Apply(f, 0, SimKind.Issue, "5", 6, "Attack") == "bad_target", "Attack on an own unit is refused");
                Check(Apply(f, 0, SimKind.Issue, "5", 99, "Attack") == "bad_target", "Attack on a missing id is refused");
                Check(Apply(f, 0, SimKind.Issue, "2", 11, "Attack") == "" && Unit(f, 2)->Order == WorldSim.Attack, "a worker can Attack (AI-320)");
                Check(Apply(f, 0, SimKind.IssueGroup, "5,6", 11, "Attack") == "unknown_order", "there is no group Attack");
                Check(Apply(f, 0, SimKind.Issue, "5", 11, "Attack") == "" && Unit(f, 5)->Order == WorldSim.Attack && Unit(f, 5)->Work == 11 && Unit(f, 5)->TargetX == 27, "Attack on a hostile unit is accepted and keeps its id and cell");
                Check(Apply(f, 0, SimKind.Issue, "6", 7, "Attack") == "" && Unit(f, 6)->Work == 7, "Attack on the enemy Hall (a structure) is accepted");
            }

            // 2. an arrow: launched at tick 1 (distance 4 cells: d2 16 -> flight 6), no damage before it lands, 13 - 3 armor = 10 when it does; the victim then answers with Defend
            using (var e = Make("spawn 0 Ranged 8 19\nspawn 1 Blade 12 19\n"))
            {
                var f = e.Frame; var list = f.ResolveList(f.Global->WMissiles); int hp0 = Unit(f, 13)->Hp;
                e.Step(); Check(list.Count == 1 && list[0].Attacker == 12 && list[0].Target == 13 && list[0].Arrives == 7, "the Archer launched one arrow at tick 1, arriving at tick 7");
                for (int i = 0; i < 5; i++) e.Step();
                Check(Unit(f, 13)->Hp == hp0 && list.Count == 1, "no damage while the arrow flies");
                e.Step(); Check(list.Count == 0 && Unit(f, 13)->Hp == hp0 - 10, "the arrow landed for 13 - 3");
                Check(Unit(f, 13)->Order == WorldSim.Defend && Unit(f, 13)->Work == 12 && Unit(f, 13)->Cargo == 19 * 64 + 12, "CallDefenders: the victim takes Defend on the shooter, anchor = its own cell (y * 64 + x)");
            }

            // 3. a strike that kills: population released, entity removed, the defenders of the victim's seat answer
            using (var e = Make("spawn 0 Blade 27 15\n"))
            {
                var f = e.Frame; int used = f.Global->WUsed[1]; Unit(f, 10)->Hp = 1;
                e.Step();
                Check(Unit(f, 10) == null && f.Global->WUsed[1] == used - 1, "the dead Peon is removed and its population released");
                Check(Unit(f, 11)->Order == WorldSim.Defend && Unit(f, 11)->Work == 12 && Unit(f, 11)->Cargo == 15 * 64 + 28 && Unit(f, 11)->Queued == 1 + WorldSim.DefenseTicks, "the Grunt within 8 cells took Defend (anchor, attacker id, expiry tick + 80)");
            }

            // 4. a Hall killed by a strike ends the match: Victory for seat 0, the tick stops, orders are refused.
            // AI-296: a Peon in the middle of the actor array dies on the same tick; everything living before, between and after stays.
            using (var e = Make("spawn 0 Blade 29 13\nspawn 0 Blade 27 15\n"))
            {
                var f = e.Frame; Unit(f, 7)->Hp = 1; Unit(f, 10)->Hp = 1; e.Step();
                Check(f.Global->WOutcome == 1 && f.Global->WOutcomeTick == 1 && Unit(f, 7) == null && Unit(f, 10) == null, "the Hall and the Peon are removed and the Hall gives Victory on that tick");
                foreach (int id in new[] { 1, 6, 8, 9, 11, 12, 13 }) Check(Unit(f, id) != null && Unit(f, id)->Hp > 0, "living unit " + id + " survives the removals");
                int t = f.Global->Tick; e.Step(); Check(f.Global->Tick == t, "no step after the outcome");
                Check(Apply(f, 0, SimKind.Issue, "5", 11, "Attack") == "match_ended", "orders are refused after the outcome");
            }

            // AI-296 (N-3): a match start forgets exploration.
            using (var e = WorldParity.Make(Setup("")))
            {
                var f = e.Frame; int far = 17 * WorldSim.Nav(f).W + 30;
                f.Global->WFogExplored[far / 64] |= 1UL << (far % 64);
                Check(WorldFog.At(f, 0, 30, 17) == 1, "the planted exploration bit reads as explored");
                WorldFog.Initialize(f);
                Check(WorldFog.At(f, 0, 30, 17) == 0, "WorldFog.Initialize clears exploration");
            }

            // 5. two clients per combat script: equal checksums every tick, the second with the field cache emptied every tick (first 700 ticks of each: contact, arrows, defenders, deaths)
            foreach (var name in new[] { "p1-combat-first-land.replay", "p1-combat-ashford.replay", "p1-combat-pinewatch.replay" })
            {
                var s1 = SimScript.Parse(Text(name)); var s2 = SimScript.Parse(Text(name));
                using (var A = WorldParity.Make(s1)) using (var B = WorldParity.Make(s2))
                {
                    int start = 0; var it0 = A.Frame.Filter<WorldUnit>(); while (it0.NextUnsafe(out _, out _)) start++;
                    for (int t = 0; t < 700; t++)
                    {
                        s1.Feed(t, (seat, o) => A.AddCommand(seat, OrderCommand.Of(o))); s2.Feed(t, (seat, o) => B.AddCommand(seat, OrderCommand.Of(o)));
                        NavWorld.FlushEveryTick = false; A.Step(); NavWorld.FlushEveryTick = true; B.Step();
                        Check(A.Frame.CalculateChecksum() == B.Frame.CalculateChecksum(), name + ": checksums equal at tick " + (t + 1));
                    }
                    NavWorld.FlushEveryTick = false;
                    int alive = 0; var it = A.Frame.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out _)) alive++;
                    Check(A.Frame.Global->Accepted > 0 && alive < start, name + ": orders accepted and units fell");
                }
            }
        }
    }
}
