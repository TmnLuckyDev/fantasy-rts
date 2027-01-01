using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-070: presentation-only selection rules (Phaser parity). A selection is a sorted id set: none, one unit
    // (`selected`) or two or more (`selectedGroup`). Nothing here is serialized or changes Simulation rules.
    public static class FirstMatchSelection
    {
        public const string IdleLabel = "IDLE", SelectLabel = "SELECT", SelectOnLabel = "SELECT ON", DeselectLabel = "DESELECT", WorkersLabel = "WORKERS";
        public const string NoIdleNotice = "No idle workers. Every worker has a job.", NoWorkersNotice = "No workers yet.", NoWorkersInGroupNotice = "No workers in the selection. Select Peasants to gather.";
        // AI-093 step 4: the same text with the player's worker kind ("Select Peons to gather.").
        public static string NoWorkersInGroup(MatchState s) => "No workers in the selection. Select " + Plural(FirstMatchPlacement.WorkerName(s)) + " to gather.";
        public const string SelectOnNotice = "Tap a unit or drag a box. SELECT ends after you add units.";
        public const string EmptyBoxNotice = "No units in the box. Selection kept.";
        public static bool ModeAfterGesture(bool active, int chosen) => active && chosen == 0;
        public const string SelectOffNotice = "SELECT off. Tap selects or orders; hold then drag to box.";
        // AI-110 (AI-087c): with ATTACK armed a visible enemy this many cells from the tap is the target (about 70 CSS px at the
        // default zoom against a 20 px Grunt); friendly units keep the 1.6-cell pick.
        public const float AttackTapCells = 2.5f;

        // AI-110 double-tap: every own living unit of the picked kind that is in view, plus the picked unit itself.
        public static int[] SameKind(MatchState s, MatchUnit picked, Func<MatchUnit, bool> inView) =>
            Sorted(s, u => u.team == 0 && picked.team == 0 && u.hp > 0 && u.kind == picked.kind && (u.id == picked.id || inView(u)));

        // Own living worker with no job. A stopped worker holds still, so it counts as idle (Phaser: entity.idle).
        public static bool IsIdleWorker(MatchUnit u) => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u) && (u.order == "Idle" || u.order == "Stop");

        public static int[] IdleWorkers(MatchState s) => Sorted(s, IsIdleWorker);
        public static int[] Workers(MatchState s) => Sorted(s, u => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u));
        public static int[] Own(MatchState s) => Sorted(s, u => u.team == 0 && u.hp > 0 && (FirstMatchSimulation.IsWorker(u) || FirstMatchGroup.InArmy(u) || FirstMatchRaces.IsShip(u.kind)));

        static int[] Sorted(MatchState s, Func<MatchUnit, bool> keep)
        {
            var ids = new List<int>();
            foreach (var u in s.units) if (keep(u)) ids.Add(u.id);
            ids.Sort();
            return ids.ToArray();
        }

        // Cycle by id: the next idle id above the last one picked, else wrap to the lowest. -1 when none.
        public static int NextIdle(int[] idle, int last)
        {
            foreach (var id in idle) if (id > last) return id;
            return idle.Length > 0 ? idle[0] : -1;
        }

        // Own units whose screen point lies inside the box (pixels, origin bottom-left).
        public static int[] InBox(MatchState s, Rect box, Func<MatchUnit, Vector2> screenPoint)
        {
            var ids = new List<int>();
            foreach (var u in s.units)
                if (u.team == 0 && u.hp > 0 && (FirstMatchSimulation.IsWorker(u) || FirstMatchGroup.InArmy(u) || FirstMatchRaces.IsShip(u.kind)) && box.Contains(screenPoint(u))) ids.Add(u.id);
            ids.Sort();
            return ids.ToArray();
        }

        public static List<int> Current(List<int> group, int selected)
        {
            if (FirstMatchGroup.IsGroup(group)) return new List<int>(group);
            return selected > 0 ? new List<int> { selected } : new List<int>();
        }

        // Adds the id, or removes it when already selected.
        public static List<int> Toggle(List<int> current, int id)
        {
            var next = new List<int>(current);
            if (!next.Remove(id)) next.Add(id);
            return next;
        }

        public static List<int> Union(List<int> a, int[] b)
        {
            var next = new List<int>(a);
            foreach (var id in b) if (!next.Contains(id)) next.Add(id);
            return next;
        }

        // Stores a selection: none clears both, one sets `selected`, two or more fill the group.
        public static void Commit(List<int> ids, ref int selected, List<int> group)
        {
            var sorted = new List<int>(ids); sorted.Sort();
            group.Clear();
            if (sorted.Count == 0) { selected = -1; return; }
            selected = sorted[0];
            if (sorted.Count > 1) group.AddRange(sorted);
        }

        public static bool Has(MatchState s, List<int> group, int selected)
        {
            if (FirstMatchGroup.IsGroup(group)) return true;
            if (selected <= 0) return false;
            foreach (var unit in s.units) if (unit.id == selected) return true;
            return false;
        }

        // Which selected units take a HUD order. Gather goes to the workers of a group only; Attack and Stop go to every
        // selected unit (the simulation rejects the ones that cannot attack); a single selected unit is always passed on
        // so its own rejection text shows. Group Move and Retreat use FirstMatchGroup.OrderIds with IssueGroup.
        public static int[] OrderIds(MatchState s, string order, List<int> group, int selected)
        {
            if (!FirstMatchGroup.IsGroup(group)) return selected > 0 ? new[] { selected } : new int[0];
            if (order != "Gather") return group.ToArray();
            var ids = new List<int>();
            foreach (var id in group) { var u = FirstMatchSimulation.Find(s, id); if (u != null && FirstMatchSimulation.IsWorker(u)) ids.Add(id); }
            return ids.ToArray();
        }

        // "3 Footmen · 2 Peasants": combat first, then workers.
        public static string Counts(MatchState s, IEnumerable<int> ids) => Counts(s, ids, null);

        // AI-087: the panel splits a group into combat kinds (line 1) and the rest (line 2) with a filter.
        public static string Counts(MatchState s, IEnumerable<int> ids, Func<MatchUnit, bool> keep)
        {
            var kinds = new Dictionary<string, int>();
            foreach (var id in ids) { var u = FirstMatchSimulation.Find(s, id); if (u != null && (keep == null || keep(u))) kinds[u.kind] = (kinds.TryGetValue(u.kind, out var n) ? n : 0) + 1; }
            var text = new StringBuilder();
            foreach (var kind in CountOrder)
                if (kinds.TryGetValue(kind, out var n)) { if (text.Length > 0) text.Append(" · "); text.Append(n).Append(' ').Append(n == 1 ? kind : Plural(kind)); }
            return text.ToString();
        }

        // AI-093 step 4: every race's combat kinds (Blade, Polearm, Ranged), then the workers, then the Scout. For the two races
        // this is Footman, Pikeman, Archer, Grunt, Cleaver, Spearman, Peasant, Peon, Scout (the AI-070 order plus Cleaver and Spearman).
        static readonly string[] CountOrder = BuildCountOrder();
        static string[] BuildCountOrder()
        {
            var order = new List<string>();
            foreach (var race in FirstMatchRaces.Races) foreach (var role in new[] { Role.Blade, Role.Polearm, Role.Ranged, Role.Marksman }) order.Add(FirstMatchRaces.Kind(race, role));
            foreach (var race in FirstMatchRaces.Races) order.Add(FirstMatchRaces.Kind(race, Role.Worker));
            foreach (var race in FirstMatchRaces.Races) { var scout = FirstMatchRaces.Kind(race, Role.Scout); if (!order.Contains(scout)) order.Add(scout); } // AI-161p: each race's Scout kind once ("Scout" for Human and Orc)
            return order.ToArray();
        }

        // "Footmen", "Pikemen", "Spearmen", "Grunts", "Peons".
        public static string Plural(string kind) => kind.EndsWith("man") ? kind.Substring(0, kind.Length - 3) + "men" : kind + "s";

        public static string BoxNotice(int count, string counts) => counts + " selected" + (count > 1 ? ". Tap the ground to move." : ".");
    }
}
