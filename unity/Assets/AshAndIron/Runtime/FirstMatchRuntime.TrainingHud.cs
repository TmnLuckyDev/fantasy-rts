using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-303: the pure texts and strip contents of the training HUD. Ported from the Codex checkpoint 6a86c92a. No rule is decided here.
    public static class FirstMatchTraining
    {
        public const int BatchSize = 5, MaxIcons = 6;
        public const string DeliveryNotice = "Resource delivered.";

        public static int Amount(string kind, int batch) => FirstMatchRaces.IsHero(kind) ? 1 : batch;
        public static string Plural(string kind) => kind.EndsWith("man") ? kind.Substring(0, kind.Length - 3) + "men" : kind + "s";

        // The reason on its own, with the exact shortage. Gold and wood are the bank at the moment of the refused order.
        public static string Refusal(string reason, string kind, int gold, int wood, string fallback)
        {
            switch (reason)
            {
                case FirstMatchTroops.TrainGold: { int need = kind.Length > 0 ? FirstMatchTroops.GoldCost(kind) - gold : 0; return need > 0 ? "Need " + need + " gold" : "Not enough gold"; }
                case FirstMatchTroops.TrainWood: { int need = kind.Length > 0 ? FirstMatchTroops.UnitWood(kind) - wood : 0; return need > 0 ? "Need " + need + " wood" : "Not enough wood"; }
                case FirstMatchTroops.TrainPopulation: return "Population full";
                case "send_failed": return "Could not send the order";
                default: return fallback;
            }
        }

        static string Cause(string reason, string refusal) =>
            reason == FirstMatchTroops.TrainGold ? "not enough gold" : reason == FirstMatchTroops.TrainWood ? "not enough wood" :
            reason == FirstMatchTroops.TrainPopulation ? "population full" : reason == FirstMatchTroops.TrainQueueFull ? "queue full" : refusal.TrimEnd('.');

        // The line for a tap that was refused in part or whole.
        public static string Result(string kind, int accepted, int requested, string reason, string refusal) =>
            accepted <= 0 ? refusal : accepted + " of " + requested + " " + Plural(kind) + " queued: " + Cause(reason, refusal);

        // Queue index per icon, head first and newest last. A negative entry is a "+N" tile standing for N hidden recruits.
        public static int[] Icons(int count, int capacity)
        {
            int shown = Mathf.Clamp(count, 0, Mathf.Max(3, capacity));
            var icons = new int[shown];
            for (int i = 0; i < shown; i++) icons[i] = i;
            if (count > shown) { icons[shown - 2] = -(count - shown + 1); icons[shown - 1] = count - 1; }
            return icons;
        }

        public static Rect Toggle(HudLayout h) { var row = FirstMatchHud.TrainStrip(h); return new Rect(row.x, row.y, h.ControlH * 1.3f, row.height); }
        public static int Capacity(HudLayout h) => Mathf.Min(MaxIcons, Mathf.FloorToInt((FirstMatchHud.TrainStrip(h).xMax - Toggle(h).xMax) / (h.ControlH + FirstMatchHud.Gap)));
        public static Rect Icon(HudLayout h, int n) { var t = Toggle(h); return new Rect(t.xMax + FirstMatchHud.Gap + n * (h.ControlH + FirstMatchHud.Gap), t.y, h.ControlH, t.height); }
    }

    public sealed partial class FirstMatchRuntime
    {
        int trainBatch = 1;
        string sentKind = ""; int sentAmount; // a session's last train tap: its refusals arrive later as events
        readonly Dictionary<string, MatchUnit> queuePortraits = new Dictionary<string, MatchUnit>();

        // A new or loaded match starts with a clean status line, x1 and no pending purchase or old alert.
        void ResetMatchFeedback()
        {
            notice = FirstMatchHud.StartNotice;
            toast.Clear();
            attackAlert.Reset();
            lastRejectTick = -1;
            trainBatch = 1;
            buyPending = ""; buyUntil = -1f;
            sentKind = ""; sentAmount = 0;
        }

        void ObserveSimulationNotice(string message) { if (message != FirstMatchTraining.DeliveryNotice) notice = message; }

        // x5 is five ordinary Train orders in one batch: the rule charges and checks each, so an affordable prefix is accepted.
        void SubmitTraining(MatchUnit producer, int id, string kind, int amount)
        {
            var ids = new int[amount];
            for (int i = 0; i < amount; i++) ids[i] = id;
            SubmitTraining(ids, kind);
        }

        // AI-125: one Train order per id; a spread batch names each order's producer.
        void SubmitTraining(int[] ids, string kind)
        {
            int amount = ids.Length;
            if (amount == 0) return;
            var producer = RecruitProducer(ids[0]);
            var commands = new MatchCommand[amount];
            for (int i = 0; i < amount; i++) commands[i] = FirstMatchOrders.Of(MatchCommandKind.Train, new[] { ids[i] }, 0, 0, 0, kind);
            Sink.SubmitBatch(commands, results =>
            {
                int accepted = 0; bool sent = false; OrderResult failure = default;
                for (int n = 0; n < results.Length; n++)
                {
                    var r = results[n];
                    Debug.Log("AI087_TRAIN kind=" + kind + " producer=" + ids[n] + " reason=" + (r.Reason.Length > 0 ? r.Reason : "ok") + " tick=" + state.tick);
                    if (r.Text.Length == 0) { accepted++; sent |= r.Reason == "sent"; }
                    else if (failure.Text == null) failure = r;
                }
                sentKind = sent ? kind : ""; sentAmount = sent ? accepted : 0;
                if (accepted > 0)
                {
                    notice = sent ? (amount == 1 ? kind + " ordered." : accepted + " " + FirstMatchTraining.Plural(kind) + " ordered.")
                        : amount == 1 && producer != null ? kind + " queued at " + producer.kind + " #" + producer.id + ". Queue " + producer.queued + "."
                        : accepted + " " + FirstMatchTraining.Plural(kind) + " queued.";
                    orderSeq++; telemetry?.Intent("hud", true, "order=Train kind=" + kind); Save();
                }
                if (failure.Text == null) return;
                string refusal = FirstMatchTraining.Refusal(failure.Reason, kind, failure.Gold, failure.Wood, failure.Text);
                RefuseTraining(FirstMatchTraining.Result(kind, accepted, amount, failure.Reason, refusal));
            });
        }

        const string PartMark = " queued: "; // FirstMatchTraining.Result: "3 of 5 Footmen queued: not enough gold"
        void RefuseTraining(string message)
        {
            Reject(message, 0, 0, false);
            int cut = message.IndexOf(PartMark, System.StringComparison.Ordinal), why = cut + PartMark.Length;
            if (cut < 0 || why >= message.Length) { toast.Show(message, Time.unscaledTime); return; }
            toast.Mixed(message, message.Substring(0, cut) + " queued", char.ToUpperInvariant(message[why]) + message.Substring(why + 1), Time.unscaledTime); // AI-405
        }

        // Session rule sets: the refused Train orders of this tick as one line. False = no train refusal, the caller shows the others.
        bool ShowTrainingRejections()
        {
            var events = MatchView.Events;
            if (events == null) return false;
            int refused = 0; string reason = "";
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (e.Kind != ViewEventKind.OrderRejected || e.Seat != queue.LocalSeat || e.Amount != (int)MatchCommandKind.Train) continue;
                if (refused++ == 0) reason = e.Label;
            }
            if (refused == 0) return false;
            string refusal = FirstMatchTraining.Refusal(reason, sentKind, MatchView.Bank(0, 0), MatchView.Bank(0, 1), FirstMatchViewBridge.ReasonText(reason));
            RefuseTraining(sentKind.Length == 0 ? refusal : FirstMatchTraining.Result(sentKind, sentAmount - refused, sentAmount, reason, refusal));
            return true;
        }

        bool TrainStripVisible
        {
            get
            {
                if (state == null || card == null || card.Producer <= 0 || paused || menuOpen || sheet != SheetKind.None || placing.Active || overviewOpen || state.outcome.Length > 0) return false;
                foreach (var id in card.Slots) if (FirstMatchCommandCard.IsTrainId(id)) return MatchView.Supports((int)MatchCommandKind.Train);
                return false;
            }
        }

        bool TrainStripHit(Vector2 pixel) { if (!TrainStripVisible) return false; var h = Hud(); return h.ToPixels(FirstMatchHud.TrainStrip(h)).Contains(pixel); }

        // The selected producer's queue: kinds head first, and the head's progress. A session's comes from the view (own seat only).
        string[] QueueOf(MatchUnit producer, out float progress)
        {
            progress = 0f;
            if (session == null)
            {
                var own = new string[Mathf.Max(0, producer.queued)];
                for (int i = 0; i < own.Length; i++) own[i] = FirstMatchTroops.KindAt(state, producer, i);
                if (own.Length > 0) progress = Mathf.Clamp01(producer.cooldown / (float)Mathf.Max(1, FirstMatchTroops.TrainTicks(own[0])));
                return own;
            }
            var view = MatchView;
            for (int i = 0; i < view.BuildingCount; i++)
            {
                var b = view.Building(i);
                if (b.Id != producer.id || b.Seat != FirstMatchRaces.PlayerTeam || b.TrainingKinds == null) continue;
                progress = Mathf.Clamp01(b.TrainingWork / (float)Mathf.Max(1, b.TrainingTotal));
                var kinds = new string[b.TrainingKinds.Count];
                for (int k = 0; k < kinds.Length; k++) kinds[k] = b.TrainingKinds[k];
                return kinds;
            }
            return new string[0];
        }

        void DrawTrainStrip(HudLayout h)
        {
            if (!TrainStripVisible) return;
            var producer = CardProducer();
            if (producer == null) return;
            var row = FirstMatchHud.TrainStrip(h);
            DrawPiece(row);
            if (Btn(FirstMatchTraining.Toggle(h), "TRAIN\nx" + trainBatch, trainBatch == 1 ? p2Style : modeOnStyle)) { trainBatch = trainBatch == 1 ? FirstMatchTraining.BatchSize : 1; buyPending = ""; }
            var kinds = QueueOf(producer, out float progress);
            if (kinds.Length == 0) { var first = FirstMatchTraining.Icon(h, 0); GUI.Label(Rect.MinMaxRect(first.x + 6, first.y, row.xMax, first.yMax), "Queue empty", noticeStyle); return; }
            var icons = FirstMatchTraining.Icons(kinds.Length, FirstMatchTraining.Capacity(h));
            bool canCancel = MatchView.Supports((int)MatchCommandKind.CancelNewest);
            for (int i = 0; i < icons.Length; i++)
            {
                var rect = FirstMatchTraining.Icon(h, i);
                int index = icons[i];
                if (index < 0) { GUI.Box(rect, "+" + -index, systemButtonStyle); continue; }
                bool newest = index == kinds.Length - 1;
                if (newest && canCancel) { if (Btn(rect, "", stopButtonStyle)) { CancelQueue(); return; } }
                else DrawPiece(rect);
                DrawQueuePortrait(rect, kinds[index]);
                if (newest && canCancel) GUI.Label(new Rect(rect.xMax - 14, rect.y, 14, 18), "×", resourceStyle);
                if (index != 0) continue;
                var bar = new Rect(rect.x + 4, rect.yMax - 7, rect.width - 8, 4);
                GUI.DrawTexture(bar, blackTexture); bar.width *= progress; GUI.DrawTexture(bar, greenTexture);
            }
        }

        void DrawQueuePortrait(Rect rect, string kind)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!queuePortraits.TryGetValue(kind, out var item))
                queuePortraits[kind] = item = new MatchUnit { kind = kind, team = FirstMatchRaces.PlayerTeam };
            var icon = presentation?.Portrait(item);
            if (icon == null) { FitFixed(rect, statusStyle, FirstMatchCommandCard.ShortName(kind)); return; }
            float size = rect.height - 12;
            GUI.DrawTexture(new Rect(rect.center.x - size * .5f, rect.y + 3, size, size), icon, ScaleMode.ScaleToFit, true);
        }
    }
}
