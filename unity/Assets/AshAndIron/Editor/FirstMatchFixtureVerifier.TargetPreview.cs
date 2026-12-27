using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    sealed class PreviewSink : IMatchCommandSink
    {
        public int LocalSeat { get; set; }
        public List<MatchOrder> Sent { get; } = new List<MatchOrder>();
        public int Pending => Sent.Count;
        public void Submit(MatchOrder order, Action<string, string> done = null) => Sent.Add(order);
        public void SubmitBatch(MatchOrder[] orders, Action<OrderResult[]> done = null) => Sent.AddRange(orders);
    }

    private static void VerifyTargetPreview(StringBuilder autoKeys)
    {
        foreach (int seat in new[] { -1, 0, 1 }) // offline, then both local-seat shadows
        {
            var s = CardArena();
            Unit(s, 59, 1, "Grunt", 10, 10, "Stop");
            var enemy = Producer(s, 61, 1, "Barracks", 12, 11);
            var damaged = Producer(s, 62, 0, "Farm", 14, 15);
            damaged.hp -= 40;
            var foundation = Producer(s, 63, 0, "Farm", 12, 9, "Building");
            Array.Fill(s.humanVisibility, 2);
            if (seat == 1) // seat 1 starts on the other side: its Hall stands by the mirrored deposits, the enemy start units across the map
                foreach (var u in s.units.FindAll(u => u.id < 50 && (u.team == 1 || FirstMatchSimulation.IsHeadquarters(u)))) u.x = FirstMatchVisibility.Width - 1 - u.x;
            using var p = new InputProbe(s);
            var sink = new PreviewSink { LocalSeat = Math.Max(seat, 0) };
            p.Set("sink", sink);
            if (seat >= 0)
            {
                var view = new OracleMatchView(() => s);
                p.Set("matchView", view);
                p.Set("session", new FogRoom { Seat = seat, Seen = view, Orders = sink });
                FirstMatchKnownDeposits.SetSeat(s, seat);
            }

            void Check(int unit, int x, int y, string mark, string order, int target = 0, int resource = -1)
            {
                p.Select(unit);
                sink.Sent.Clear();
                var preview = ReadTargetPreview(p, x, y);
                Equal((mark, x, y, target), preview, $"target_preview seat {seat}: {mark} at {x},{y}");
                Equal(0, sink.Sent.Count, "target_preview: a press queues nothing");
                p.Touch(x, y);
                Equal(order == "" ? 0 : 1, sink.Sent.Count, $"target_preview: release command count for {mark}");
                if (order == "") return;
                var sent = sink.Sent[0];
                if (order == "Build")
                {
                    Equal((int)MatchCommandKind.QueueBuild, sent.Kind, "target_preview: a foundation queues the builder");
                    True(sent.Ids.Length == 2 && sent.Ids[0] == unit && sent.Ids[1] == target, "target_preview: the queue contains the previewed foundation");
                    return;
                }
                Equal(order, sent.Extra, "target_preview: release matches the preview action");
                Equal(unit, sent.Ids[0], "target_preview: release uses the selected actor");
                Equal(target, sent.Target, "target_preview: release matches the previewed target");
                if (resource >= 0) Equal(resource, sent.X, "target_preview: release gathers the previewed resource");
                else Equal((x, y), (sent.X, sent.Y), "target_preview: release matches the previewed cell");
            }

            Check(5, 14, 11, "Move", "Move");
            Check(5, 10, 10, "Attack", "Attack", 59);
            Check(5, enemy.x, enemy.y, "Attack", "Attack", enemy.id);
            foreach (int resource in new[] { 0, 1, 2 })
            {
                var cell = FirstMatchPointer.OwnDeposit(resource);
                int x = seat == 1 ? FirstMatchVisibility.Width - 1 - cell.x : cell.x;
                Check(2, x, cell.y, new[] { "Gold", "Wood", "Stone" }[resource], "Gather", resource: resource);
            }
            Check(5, 2, 9, "Move", "Move");
            Check(2, damaged.x, damaged.y, "Build", FirstMatchSimulation.RepairOrder, damaged.id);
            Check(2, foundation.x, foundation.y, "Build", "Build", foundation.id);

            // With another worker on the foundation, the ordinary tap inspects it.
            var builder = FirstMatchSimulation.Find(s, 3);
            builder.order = "Build"; builder.work = foundation.id;
            p.Select(2); sink.Sent.Clear();
            Equal("None", ReadTargetPreview(p, foundation.x, foundation.y).mark, "target_preview: an occupied foundation has no order mark");
            p.Touch(foundation.x, foundation.y);
            Equal(0, sink.Sent.Count, "target_preview: inspecting a foundation sends no order");

            var headquarters = s.units.Find(u => u.team == 1 && FirstMatchSimulation.IsHeadquarters(u));
            // The same neutral mark is anchored to the finger's cell for any unexplored contents.
            Array.Clear(s.humanVisibility, 0, s.humanVisibility.Length);
            p.Select(2);
            foreach (var cell in new[] { (14, 11), (10, 10), (enemy.x, enemy.y), (headquarters.x, headquarters.y), (2, 9), (33, 9), (2, 17), (33, 17), (9, 18), (26, 18) })
            {
                // the own start mine and quarry are drawn on black land and a tap gathers from them, so the mark says so; nothing else does
                string own = cell == (seat == 1 ? 33 : 2, 9) ? "Gold" : cell == (seat == 1 ? 26 : 9, 18) ? "Stone" : "Move";
                Equal((own, cell.Item1, cell.Item2, 0), ReadTargetPreview(p, cell.Item1, cell.Item2), $"target_preview seat {seat}: only the own start mine and quarry change the mark on unexplored land, {cell}");
                sink.Sent.Clear(); p.Touch(cell.Item1, cell.Item2);
                Equal(own == "Move" ? "Move" : "Gather", sink.Sent.Count == 1 ? sink.Sent[0].Extra : "none", $"target_preview seat {seat}: release on unexplored land does what the mark says, {cell}"); p.Select(2);
            }
            p.Select(5); sink.Sent.Clear(); p.Touch(enemy.x, enemy.y);
            Equal("Move", sink.Sent[0].Extra, "target_preview: a hidden enemy is ground on release");
        }

        VerifyTargetPreviewCancel();
        autoKeys.Append(" target_preview=1");
    }

    private static (string mark, int x, int y, int target) ReadTargetPreview(InputProbe p, int x, int y)
    {
        object preview = p.Ret("DescribeTargetPreview", x, y, Vector2.zero, p.Clock + 1f, 24f, 0f);
        object Field(string field) => preview.GetType().GetField(field).GetValue(preview);
        return (Field("Mark").ToString(), (int)Field("X"), (int)Field("Y"), (int)Field("Target"));
    }

    private static void VerifyTargetPreviewCancel()
    {
        var down = new TouchSample(1, TouchPhase.Began, new Vector2(100, 300));
        var still = new TouchSample(1, TouchPhase.Stationary, down.Pos);
        var drag = new TouchSample(1, TouchPhase.Moved, down.Pos + new Vector2(40, 0));
        var other = new TouchSample(2, TouchPhase.Began, down.Pos + new Vector2(50, 0));
        var end = new TouchSample(1, TouchPhase.Ended, down.Pos);
        var cancel = new TouchSample(1, TouchPhase.Canceled, down.Pos);
        var contact = typeof(FirstMatchRuntime).GetMethod("TargetPreviewContact", BindingFlags.Static | BindingFlags.NonPublic);

        var touch = new FirstMatchTouch();
        bool Shows(float time, TouchSample finger, int count) => (bool)contact.Invoke(null, new object[] { touch, count, finger, time });
        void Start(bool box = false, bool hud = false)
        {
            touch.Cancel();
            touch.Frame(new[] { down }, 0f, _ => hud, _ => box);
        }
        void Frame(params TouchSample[] fingers) => touch.Frame(fingers, .1f, NoHud);
        Start(); True(Shows(0f, down, 1), "target_preview: shown on finger down before release");
        False(Shows(.7f, still, 1), "target_preview: expires when the gesture can no longer tap");
        Frame(drag);
        True(touch.PanPixels != Vector2.zero && !Shows(.1f, drag, 1), "target_preview: camera drag cancels immediately");
        Start(box: true); Frame(drag);
        True(touch.BoxDragging && !Shows(.1f, drag, 1), "target_preview: box drag cancels immediately");
        Start(); Frame(still, other);
        False(Shows(.1f, still, 2), "target_preview: second finger cancels immediately");
        Frame(new TouchSample(2, TouchPhase.Ended, other.Pos), still);
        False(Shows(.1f, still, 1), "target_preview: no restart after lifting the second finger");
        Start(); Frame(end);
        True(touch.Tapped && !Shows(.1f, end, 1), "target_preview: release clears the mark and still taps");
        Start(); Frame(cancel);
        False(Shows(.1f, cancel, 1), "target_preview: system cancellation clears the mark");
        Start(hud: true);
        False(Shows(0f, down, 1), "target_preview: a HUD press never previews");

        using var p = new InputProbe(CardArena());
        p.Select(2);
        bool Blocked() => (bool)p.Ret("TargetPreviewBlocked");
        False(Blocked(), "target_preview: a normal map touch can show the mark");
        foreach (string flag in new[] { "menuOpen", "overviewOpen", "selectMode", "pausedState" })
        {
            p.Set(flag, true); True(Blocked(), $"target_preview: {flag} suppresses the mark"); p.Set(flag, false);
        }
        p.Set("sheet", SheetKind.Build); True(Blocked(), "target_preview: a menu sheet suppresses the mark"); p.Set("sheet", SheetKind.None);
        var placing = p.Get<FirstMatchPlacement>("placing");
        foreach (string kind in new[] { FirstMatchRaces.Farm, FirstMatchRaces.Wall })
        {
            placing.Begin(kind, 12, 9); True(Blocked(), $"target_preview: placing {kind} suppresses the mark"); placing.Cancel();
        }
    }
}
