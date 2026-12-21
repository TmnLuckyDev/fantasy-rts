using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        const float NoticeHoldSeconds = 2.5f, TrainingFixSeconds = 5f;
        const int HistoryLimit = 5;
        int trainingBatch = 1;
        string trainingFixReason = "", trainingFixText = "", trainingFixKind = "";
        float trainingFixUntil;
        readonly List<string> noticeHistory = new List<string>(HistoryLimit);
        bool noticeHistoryOpen;
        string priorityNotice = "";
        int noticePriority;
        float priorityNoticeUntil;

        void ResetMatchFeedback()
        {
            notice = FirstMatchHud.StartNotice;
            noticeHistory.Clear();
            noticeHistoryOpen = false;
            priorityNotice = "";
            priorityNoticeUntil = 0f;
            noticePriority = 0;
            trainingBatch = 1;
            ClearTrainingFix();
            toast.Clear();
            attackAlert.Reset();
            lastRejectTick = -1;
        }

        void ObserveSimulationNotice(string message)
        {
            if (message == "Resource delivered.") return;
            notice = message;
            ShowPriorityNotice(message, 1);
        }

        void RememberNotice(string message)
        {
            if (string.IsNullOrEmpty(message) || (noticeHistory.Count > 0 && noticeHistory[0] == message)) return;
            if (noticeHistory.Count == HistoryLimit) noticeHistory.RemoveAt(HistoryLimit - 1);
            noticeHistory.Insert(0, message);
        }

        void ShowPriorityNotice(string message, int priority)
        {
            RememberNotice(message);
            float now = Time.unscaledTime;
            if (now < priorityNoticeUntil && priority < noticePriority) return;
            priorityNotice = message;
            noticePriority = priority;
            priorityNoticeUntil = now + NoticeHoldSeconds;
        }

        bool DrawStatusLine(Rect rect)
        {
            string message = Time.unscaledTime < priorityNoticeUntil ? priorityNotice : notice;
            if (Event.current.type == EventType.Repaint) RememberNotice(message);
            if (!menuOpen && sheet == SheetKind.None && GUI.Button(rect, GUIContent.none, GUIStyle.none))
                noticeHistoryOpen = !noticeHistoryOpen;
            if (message == notice) return false;
            GUI.Label(rect, Say(message), noticeStyle);
            return true;
        }

        bool NoticeHistoryVisible => noticeHistoryOpen && !menuOpen && sheet == SheetKind.None && !attackAlert.Top.HasValue;

        static Rect NoticeHistoryRect(HudLayout h)
        {
            float width = h.UpperRow.width;
            return new Rect(h.UpperRow.x, h.Top.yMax + FirstMatchHud.Gap, width, HistoryLimit * (h.ControlH + FirstMatchHud.Gap));
        }

        void DrawNoticeHistory(HudLayout h)
        {
            if (!NoticeHistoryVisible) return;
            var panel = NoticeHistoryRect(h);
            DrawPiece(panel);
            for (int i = 0; i < noticeHistory.Count; i++)
            {
                var row = new Rect(panel.x + 8, panel.y + 2 + i * (h.ControlH + FirstMatchHud.Gap), panel.width - 16, h.ControlH);
                GUI.Label(row, Say(noticeHistory[i]), noticeStyle);
            }
        }

        void SubmitTraining(int producer, string kind)
        {
            int amount = FirstMatchRaces.IsHero(kind) ? 1 : trainingBatch;
            var commands = new MatchCommand[amount];
            var order = FirstMatchOrders.Of(MatchCommandKind.Train, new[] { producer }, 0, 0, 0, kind);
            for (int i = 0; i < commands.Length; i++) commands[i] = order;
            Sink.SubmitBatch(commands, results =>
            {
                int queued = 0, sent = 0;
                OrderResult failure = default;
                foreach (var result in results)
                {
                    Debug.Log("AI087_TRAIN kind=" + kind + " producer=" + producer + " reason=" + (result.Reason.Length > 0 ? result.Reason : "ok") + " tick=" + state.tick);
                    if (result.Text.Length > 0)
                    {
                        if (failure.Text == null) failure = result;
                    }
                    else if (result.Reason == "sent") sent++;
                    else queued++;
                }

                if (queued > 0 || sent > 0)
                {
                    string result = queued > 0 ? queued + " Ã— " + kind + " queued." : "Training requested Ã—" + sent + ".";
                    notice = result;
                    ShowPriorityNotice(result, 1);
                    orderSeq += queued + sent;
                    telemetry?.Intent("hud", true, "order=Train kind=" + kind);
                    Save();
                }
                if (failure.Text != null) ShowTrainingRejection(kind, failure.Reason, failure.Text, queued);
            });
        }

        bool ShowTrainingViewRejection()
        {
            var events = MatchView.Events;
            if (events == null) return false;
            for (int i = events.Count - 1; i >= 0; i--)
            {
                var e = events[i];
                if (e.Kind != ViewEventKind.OrderRejected || e.Seat != queue.LocalSeat) continue;
                if (e.Amount != (int)MatchCommandKind.Train && e.Amount != (int)MatchCommandKind.CancelNewest) return false;
                string text = e.Label == FirstMatchTroops.TrainWrongProducer
                    ? "Select the right production building."
                    : FirstMatchTroops.TrainNotice(e.Label, "");
                ShowTrainingRejection("", e.Label, text.Length > 0 ? text : FirstMatchViewBridge.ReasonText(e.Label), 0);
                return true;
            }
            return false;
        }

        void ShowTrainingRejection(string kind, string reason, string fallback, int queued)
        {
            string message = reason switch
            {
                FirstMatchTroops.TrainPopulation => "Population full.",
                FirstMatchTroops.TrainGold => MissingTrainingResource(kind, 0),
                FirstMatchTroops.TrainWood => MissingTrainingResource(kind, 1),
                "send_failed" => "Could not send the order.",
                _ => fallback
            };
            if (queued > 0) message = queued + " queued. " + message;
            Reject(message, 0, 0, false);
            toast.Show(message, Time.unscaledTime);
            trainingFixReason = reason;
            trainingFixText = message;
            trainingFixKind = kind;
            trainingFixUntil = Time.unscaledTime + TrainingFixSeconds;
        }

        string MissingTrainingResource(string kind, int resource)
        {
            string name = resource == 0 ? "gold" : "wood";
            int cost = resource == 0 ? FirstMatchTroops.GoldCost(kind) : FirstMatchTroops.UnitWood(kind);
            int missing = cost - MatchView.Bank(0, resource);
            return kind.Length > 0 && missing > 0 ? "Need " + missing + " more " + name + "." : "Need more " + name + ".";
        }

        void ClearTrainingFix()
        {
            trainingFixReason = "";
            trainingFixKind = "";
            trainingFixUntil = 0f;
        }

        MatchUnit TrainingFixWorker()
        {
            var idle = FirstMatchViewBridge.IdleWorkers(MatchView);
            return idle.Length > 0 ? Find(idle[0]) : state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && IsWorker(u));
        }

        string TrainingFixBuilding(string reason, string trainKind)
        {
            if (reason == FirstMatchTroops.TrainPopulation && PopulationLimit(0) < FirstMatchSettings.Cap(state))
                return OwnKind(Role.Farm);
            if (reason != FirstMatchTroops.TrainWrongProducer || trainKind.Length == 0) return "";
            var producer = FirstMatchRaces.Of(trainKind).Producer;
            if (producer.HasValue && producer.Value != Role.Headquarters &&
                FirstMatchRaces.OwnerRace(trainKind) == FirstMatchRaces.RaceOf(state, FirstMatchRaces.PlayerTeam))
                return OwnKind(producer.Value);
            return "";
        }

        string TrainingFixLabel()
        {
            if (Time.unscaledTime >= trainingFixUntil || paused || state == null || state.outcome.Length > 0 ||
                menuOpen || sheet != SheetKind.None || placing.Active) return "";
            if (trainingFixReason == FirstMatchTroops.TrainTier &&
                MatchView.Supports((int)MatchCommandKind.UpgradeHall) && card != null && card.Has(FirstMatchCommandCard.Upgrade))
                return "Upgrade Hall";
            if (TrainingFixWorker() == null) return "";
            string build = TrainingFixBuilding(trainingFixReason, trainingFixKind);
            if (build.Length > 0 && MatchView.Supports((int)MatchCommandKind.Build, build))
                return "Build " + build;
            switch (trainingFixReason)
            {
                case FirstMatchTroops.TrainGold: return "Gather gold";
                case FirstMatchTroops.TrainWood: return "Gather wood";
            }
            return "";
        }

        void ApplyTrainingFix()
        {
            string reason = trainingFixReason;
            string build = TrainingFixBuilding(reason, trainingFixKind);
            ClearTrainingFix();
            toast.Clear();
            priorityNoticeUntil = 0f;
            if (reason == FirstMatchTroops.TrainTier) { CardTap(FirstMatchCommandCard.Upgrade); return; }
            var worker = TrainingFixWorker();
            if (worker == null) return;
            Disarm();
            SelectUnit(worker);
            if (build.Length > 0)
            {
                OpenSheet(SheetKind.Build, -1);
                buildInfoKind = build;
                notice = "Tap " + buildInfoKind + " to place it.";
            }
            else Issue("Gather", reason == FirstMatchTroops.TrainGold ? 0 : 1, 1, 0);
            RefreshCard();
        }

        static Rect TrainingStripRect(HudLayout h) =>
            new Rect(h.UpperRow.x, h.Bottom.y - h.ControlH - FirstMatchHud.Gap, h.UpperRow.width, h.ControlH);

        Rect TrainingFixRect(HudLayout h)
        {
            var rect = h.Toast;
            rect.height = h.ControlH;
            rect.y = (TrainingStripVisible ? TrainingStripRect(h).y : h.Bottom.y) - h.ControlH - FirstMatchHud.Gap;
            return rect;
        }

        bool DrawTrainingFix(HudLayout h)
        {
            string label = TrainingFixLabel();
            if (label.Length == 0) return false;
            var rect = TrainingFixRect(h);
            float actionW = Mathf.Min(rect.width * .55f, Mathf.Max(rect.width * .38f, buttonStyle.CalcSize(new GUIContent(label)).x + 12));
            var action = new Rect(rect.xMax - actionW, rect.y, actionW, rect.height);
            rect.xMax = action.x - FirstMatchHud.Gap;
            GUI.Box(rect, trainingFixText, toastStyle);
            if (Btn(action, label, p2Style)) ApplyTrainingFix();
            return true;
        }

        bool TrainingStripVisible
        {
            get
            {
                if (state == null || paused || menuOpen || sheet != SheetKind.None || card == null || card.Producer <= 0 ||
                    !MatchView.Supports((int)MatchCommandKind.Train)) return false;
                foreach (var id in card.Slots) if (FirstMatchCommandCard.IsTrainId(id)) return true;
                return false;
            }
        }

        bool TrainingHudContains(Vector2 point)
        {
            var h = Hud();
            return (TrainingStripVisible && h.ToPixels(TrainingStripRect(h)).Contains(point)) ||
                (NoticeHistoryVisible && h.ToPixels(NoticeHistoryRect(h)).Contains(point)) ||
                (TrainingFixLabel().Length > 0 && h.ToPixels(TrainingFixRect(h)).Contains(point));
        }

        ViewBuilding TrainingBuilding(int id)
        {
            var view = MatchView;
            for (int i = 0; i < view.BuildingCount; i++)
            {
                var building = view.Building(i);
                if (building.Id == id && building.Seat == FirstMatchRaces.PlayerTeam) return building;
            }
            return default;
        }

        string TrainingButtonText(string id)
        {
            string kind = FirstMatchCommandCard.TrainKind(id);
            if (kind.Length == 0) return null;
            var p = CardProducer();
            var view = MatchView;
            string reason = null;
            if (p == null) reason = "Producer";
            else if (!view.Supports((int)MatchCommandKind.Train, kind)) reason = "Unavailable";
            else if (view.Bank(0, 0) < FirstMatchTroops.GoldCost(kind)) reason = "Gold";
            else if (view.Bank(0, 1) < FirstMatchTroops.UnitWood(kind)) reason = "Wood";
            else if (view.Used(0) + view.Reserved(0) + FirstMatchTroops.Pop(kind) > PopulationLimit(0)) reason = "Pop";
            return reason == null ? null : FirstMatchCommandCard.ShortName(kind) + "\n" + reason;
        }

        void DrawTrainingStrip(HudLayout h)
        {
            if (!TrainingStripVisible) return;
            var producer = CardProducer();
            if (producer == null) return;
            var row = TrainingStripRect(h);
            var batch = new Rect(row.x, row.y, row.height * 1.5f, row.height);
            DrawPiece(row);
            if (Btn(batch, "Train Ã—" + trainingBatch, p2Style)) trainingBatch = trainingBatch == 1 ? 5 : 1;

            var projected = session != null ? TrainingBuilding(producer.id) : default;
            int count = session == null ? producer.queued : projected.TrainingKinds?.Count ?? 0;
            float queueX = batch.xMax + FirstMatchHud.Gap;
            if (count == 0)
            {
                GUI.Label(Rect.MinMaxRect(queueX + 6, row.y + 2, row.xMax, row.yMax), "Queue empty", noticeStyle);
                return;
            }

            int slots = Mathf.Min(5, Mathf.FloorToInt((row.xMax - queueX + FirstMatchHud.Gap) / (row.height + FirstMatchHud.Gap)));
            slots = Mathf.Max(1, slots);
            int shown = Mathf.Min(slots, count);
            float width = (row.xMax - queueX - (shown - 1) * FirstMatchHud.Gap) / shown;
            for (int i = 0; i < shown; i++)
            {
                var rect = new Rect(queueX + i * (width + FirstMatchHud.Gap), row.y, width, row.height);
                bool last = i == shown - 1;
                if (!last && i == shown - 2 && count > shown)
                {
                    GUI.Box(rect, "+" + (count - shown + 1), systemButtonStyle);
                    continue;
                }
                int index = last ? count - 1 : i;
                string kind = session == null ? FirstMatchTroops.KindAt(state, producer, index) : projected.TrainingKinds[index];
                bool canCancel = last && MatchView.Supports((int)MatchCommandKind.CancelNewest);
                if (canCancel)
                {
                    if (Btn(rect, "", stopButtonStyle)) { CancelQueue(); return; }
                    GUI.Label(new Rect(rect.xMax - 13, rect.y + 1, 12, 18), "Ã—", resourceStyle);
                }
                else DrawPiece(rect);

                DrawTrainingPortrait(rect, kind);
                if (index != 0) continue;
                int total = session == null ? FirstMatchTroops.TrainTicks(kind) : projected.TrainingTotal;
                int work = session == null ? producer.cooldown : projected.TrainingWork;
                var progress = new Rect(rect.x + 4, rect.yMax - 6, rect.width - 8, 3);
                GUI.DrawTexture(progress, blackTexture);
                progress.width *= Mathf.Clamp01(work / (float)Mathf.Max(1, total));
                GUI.DrawTexture(progress, greenTexture);
            }
        }

        readonly Dictionary<string, MatchUnit> trainingPortraits = new Dictionary<string, MatchUnit>();

        void DrawTrainingPortrait(Rect rect, string kind)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(kind)) return;
            if (!trainingPortraits.TryGetValue(kind, out var item))
                trainingPortraits[kind] = item = new MatchUnit { kind = kind, team = FirstMatchRaces.PlayerTeam };
            var icon = presentation?.Portrait(item);
            if (icon == null)
            {
                FitFixed(rect, statusStyle, FirstMatchCommandCard.ShortName(kind));
                return;
            }
            float size = Mathf.Min(32, rect.height - 12);
            GUI.DrawTexture(new Rect(rect.center.x - size * .5f, rect.y + 4, size, size), icon, ScaleMode.ScaleToFit, true);
        }
    }
}
