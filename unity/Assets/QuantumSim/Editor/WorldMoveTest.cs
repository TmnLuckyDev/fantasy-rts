// AI-239: headless checks of movement and group orders that a parity script cannot show: NavAgent on every walker, dynamic blockers rejecting orders and slots, the Raid route
// walk (no command sets Raid: the computer does, AI-247), the families that stay "not_yet", and equal checksums of two clients with the flow-field cache flushed every tick.
// The oracle parity itself is WorldParity (Tools/world-parity.ps1, p1-movement-*.replay).
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldMoveTest.Run   -> AI239_WORLD_MOVE_OK checks=N or AI239_WORLD_MOVE_FAILED <what>
using System;
using System.IO;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldMoveTest
    {
        static int checks;
        static void Check(bool ok, string what) { checks++; if (!ok) throw new Exception("check failed: " + what); }

        public static void Run()
        {
            try { Execute(); Debug.Log("AI239_WORLD_MOVE_OK checks=" + checks); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI239_WORLD_MOVE_FAILED " + e); EditorApplication.Exit(1); }
        }

        static SimScript Setup(string map, string a, string b, string spawns = "") =>
            SimScript.Parse($"AIREPLAY 1\nsetup {a} {b} normal nocomputer\nsettings {map} 500 180,110,60 0,0,0 0,0,0 0\nticks 100\nevery 10\n{spawns}");
        static WorldUnit* Unit(Frame f, int id) { var it = f.Filter<WorldUnit>(); while (it.NextUnsafe(out _, out var u)) if (u->Id == id) return u; return null; }
        static OrderCommand Cmd(int kind, string ids, int x, int y, string extra) { var p = ids.Split(','); var a = new int[p.Length]; for (int i = 0; i < p.Length; i++) a[i] = int.Parse(p[i]); return OrderCommand.Of(new SimOrder(kind, a, x, y, 0, extra)); }
        static string Text(string name) => File.ReadAllText(Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", name));

        static void WorkerWallPlacement()
        {
            // AI-567 seed 1 reduced to two commands. The first drag cell contains the gathering worker.
            var script = SimScript.Parse(
                "AIREPLAY 1\nsetup human human normal nocomputer\nsettings ashford-original 500 374,270,201 81,74,59 2,3,1 0\n" +
                "ticks 57\nevery 1\nheroes 0,0\ncmd 0 1 Issue 10 0 0 0 0 0 Gather\ncmd 56 1 BuildWallLine 8 83 22 82 21 0 -\n");
            using var emulator = WorldParity.Make(script);
            var frame = emulator.Frame;
            for (int tick = 0; tick < script.Ticks; tick++)
            {
                if (tick == 56)
                {
                    var worker = Unit(frame, 10);
                    Check(worker != null && worker->X == 83 && worker->Y == 22, "AI-567 worker on first drag cell");
                }
                script.Feed(tick, (seat, order) => emulator.AddCommand(seat, OrderCommand.Of(order)));
                emulator.Step();
            }
            int walls = 0;
            var actors = frame.Filter<WorldUnit>();
            while (actors.NextUnsafe(out _, out var actor))
            {
                if (actor->Role != WorldRules.Wall) continue;
                walls++;
                Check(actor->X != 83 || actor->Y != 22, "AI-567 wall line skipped its occupied cell");
            }
            Check(frame.Global->Accepted == 2 && walls > 0, "AI-567 the wall line still placed its legal segments");
        }

        static void WorkerWallRoutes()
        {
            using var emulator = WorldParity.Make(Setup("first-land", "human", "orc"));
            var frame = emulator.Frame;
            var worker = Unit(frame, 2);
            worker->X = 12;
            worker->Y = 6;
            AddBuilding(WorldRules.Wall, 13, 6);
            emulator.AddCommand(0, Cmd(SimKind.Issue, "2", 14, 6, "Move"));
            for (int tick = 0; tick < 40; tick++)
            {
                emulator.Step();
                worker = Unit(frame, 2);
                Check(worker->X != 13 || worker->Y != 6, "AI-567 walker stays out of its own wall");
            }
            Check(worker->X == 14 && worker->Y == 6, "AI-567 walker reaches the far side");

            worker->X = 12;
            worker->Y = 6;
            worker->Order = WorldSim.Idle;
            AddBuilding(WorldRules.Farm, 12, 6);
            for (int y = 5; y <= 7; y++)
                for (int x = 11; x <= 13; x++)
                    if ((x != 12 || y != 6) && (x != 13 || y != 6)) AddBuilding(WorldRules.Wall, x, y);
            for (int tick = 0; tick < 12; tick++)
            {
                emulator.Step();
                worker = Unit(frame, 2);
                Check(worker->X == 12 && worker->Y == 6, "AI-567 the exit from the farm cannot use wall cells");
            }

            void AddBuilding(int role, int x, int y)
            {
                int id = frame.Global->NextId++;
                WorldSim.Spawn(frame, id, 0, role, x, y);
                Unit(frame, id)->Order = WorldSim.Ready;
            }
        }

        static void Execute()
        {
            WorkerWallPlacement();
            WorkerWallRoutes();
            // 1. NavAgent on walkers (not on the Hall), its goal follows the order, a Move into a dynamic blocker is refused, group slots avoid it
            using (var e = WorldParity.Make(Setup("first-land", "human", "orc")))
            {
                var f = e.Frame; var w = WorldNav.Get(f.Global->WMap);
                var agents = 0; var it = f.Filter<WorldUnit, NavAgent>(); while (it.NextUnsafe(out _, out _, out _)) agents++;
                Check(agents == 9, "NavAgent on the 9 walkers, none on the 2 Halls");
                e.AddCommand(0, Cmd(SimKind.Issue, "2", 12, 12, "Move")); e.Step();
                Check(Unit(f, 2)->Order == WorldSim.Move && Unit(f, 2)->TargetX == 12, "Move accepted");
                for (int i = 0; i < 20; i++) e.Step();
                NavAgent* agent = null; var it2 = f.Filter<WorldUnit, NavAgent>(); while (it2.NextUnsafe(out _, out var wu, out var ag)) if (wu->Id == 2) agent = ag;
                Check(agent->GoalX == 12 && agent->GoalY == 12 && agent->Class == NavWorld.Land, "the agent carries the goal cell and the land class");
                NavWorld.SetMask(f, w.W, 14, 12, 0); // a dynamic blocker on open ground
                int rej = f.Global->Rejected;
                e.AddCommand(0, Cmd(SimKind.Issue, "3", 14, 12, "Move")); e.AddCommand(0, Cmd(SimKind.IssueGroup, "3,4", 14, 12, "Move")); e.AddCommand(0, Cmd(SimKind.IssueGroup, "3,4", 14, 12, "Advance")); e.Step();
                Check(f.Global->Rejected == rej + 3 && Unit(f, 3)->Order != WorldSim.Move, "a Move, group Move and Advance into a blocked cell are refused");
                e.AddCommand(0, Cmd(SimKind.IssueGroup, "3,4,5,6", 13, 12, "Move")); e.Step();
                bool any = false; foreach (var id in new[] { 3, 4, 5, 6 }) if (Unit(f, id)->TargetX == 14 && Unit(f, id)->TargetY == 12) any = true;
                Check(!any && Unit(f, 6)->Order == WorldSim.Move, "no slot is the blocked cell");
                NavWorld.SetMask(f, w.W, 14, 12, 1);
            }

            // 2. An invalid boarding target and the invalid movement orders are rejected.
            using (var e = WorldParity.Make(Setup("first-land", "human", "orc")))
            {
                var f = e.Frame;
                e.AddCommand(0, Cmd(SimKind.IssueGroup, "2,3", 0, 0, "Explore")); e.AddCommand(0, Cmd(SimKind.IssueGroup, "2,3", 0, 0, "Board")); e.AddCommand(0, Cmd(SimKind.Issue, "2", 9, 9, "Retreat"));
                e.AddCommand(0, Cmd(SimKind.Issue, "2", 9, 9, "Advance")); e.AddCommand(0, Cmd(SimKind.IssueGroup, "2,1", 9, 9, "Move")); e.Step();
                Check(f.Global->Accepted == 0 && f.Global->Rejected == 5 && f.Global->NotYetRejected == 0, "Board requires an own Transport; workers cannot Explore or Advance singly, Retreat singly is unknown, Hall id refused");
                e.AddCommand(0, Cmd(SimKind.IssueGroup, "2,3", 0, 0, "Retreat")); e.AddCommand(0, Cmd(SimKind.IssueGroup, "2,3", 10, 10, "Advance")); e.Step();
                Check(f.Global->Accepted == 2 && Unit(f, 2)->Order == WorldSim.Move && Unit(f, 3)->Order == WorldSim.Move, "a group Retreat and a group Advance of workers walk as Move");
            }

            // 3. Raid with no target walks its route: First Land y = 13 through x 24, 19, 14, 9; a file map to the enemy Hall (Work 4 = route done). AI-241: with the route done a Raid takes
            // the enemy Hall as its target once it is seen (RaidTarget), so the check is "reached Work 4 at the route's end, then the Hall took damage". The defenders are removed first.
            using (var e = WorldParity.Make(Setup("first-land", "human", "orc")))
            {
                var f = e.Frame; foreach (var id in new[] { 5, 6 }) Unit(f, id)->Hp = 0; // the Footmen would meet the raider (hostile combat units within 3 cells are targets)
                var u = Unit(f, 11); u->Order = WorldSim.Raid; u->Work = 0; bool seen24 = false, seen14 = false, reached = false; int hall0 = Unit(f, 1)->Hp;
                for (int i = 0; i < 900; i++)
                {
                    e.Step(); u = Unit(f, 11); Check(u != null, "the raider lives");
                    if (u->X == 24 && u->Y == 13) seen24 = true; if (u->X == 14 && u->Y == 13) seen14 = true; if (u->Work == 4) reached = true;
                }
                Check(seen24 && seen14 && reached && u->Order == WorldSim.Raid && Unit(f, 1)->Hp < hall0, "raid walks 24, 19, 14, 9 on y 13 (Work 4), then strikes the enemy Hall it sees");
            }
            using (var e = WorldParity.Make(Setup("ashford-original", "dwarf", "undead")))
            {
                var f = e.Frame; var w = WorldNav.Get(f.Global->WMap); w.Base(1, out int bx, out int by);
                var it0 = f.Filter<WorldUnit>(); while (it0.NextUnsafe(out _, out var v)) if (v->Team == 1 && WorldRules.IsCombat(v->Role)) v->Hp = 0; // the Hall's own defenders
                var u = Unit(f, 5); u->Order = WorldSim.Raid; u->Work = 0; bool reached = false;
                for (int i = 0; i < 1500; i++)
                {
                    e.Step(); u = Unit(f, 5); Check(u != null, "the file-map raider lives");
                    if (u->Work == 4 && (u->X - bx) * (u->X - bx) + (u->Y - by) * (u->Y - by) <= 16) reached = true; // within 3 cells when the route ended (it may close on the Hall afterwards)
                }
                Check(reached && u->Order == WorldSim.Raid, "file-map raid ends its route within 3 cells of the enemy Hall (Work 4)");
            }

            // 4. two clients per movement script: equal checksums every tick, the second with the field cache emptied every tick (first 700 ticks each)
            foreach (var name in new[] { "p1-movement-first-land.replay", "p1-movement-ashford.replay", "p1-movement-pinewatch.replay" })
            {
                var s1 = SimScript.Parse(Text(name)); var s2 = SimScript.Parse(Text(name));
                using (var A = WorldParity.Make(s1)) using (var B = WorldParity.Make(s2))
                {
                    for (int t = 0; t < 700; t++)
                    {
                        s1.Feed(t, (seat, o) => A.AddCommand(seat, OrderCommand.Of(o))); s2.Feed(t, (seat, o) => B.AddCommand(seat, OrderCommand.Of(o)));
                        NavWorld.FlushEveryTick = false; A.Step(); NavWorld.FlushEveryTick = true; B.Step();
                        Check(A.Frame.CalculateChecksum() == B.Frame.CalculateChecksum(), name + ": checksums equal at tick " + (t + 1));
                    }
                    NavWorld.FlushEveryTick = false;
                    Check(A.Frame.Global->Accepted > 0, name + ": orders were accepted");
                }
            }
        }
    }
}
