using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        FirstMatchWorkerPlan workerSheetPlan;
        int[] workerSheetIncome;
        float workerSheetRefresh;

        FirstMatchWorkerPlan WorkerPlan() =>
            new FirstMatchWorkerPlan(MatchView, state, placing.Active ? placing.Kind : "", PopulationLimit(0));

        void ToggleWorkerSheet()
        {
            if (sheet == SheetKind.Workers)
            {
                CloseSheet();
                return;
            }
            if (!SelectGate()) return;
            workerSheetPlan = null;
            OpenSheet(SheetKind.Workers, -1);
        }

        void DrawWorkerSheet(HudLayout hud, SheetLayout layout)
        {
            if (workerSheetPlan == null || Time.unscaledTime >= workerSheetRefresh)
            {
                workerSheetPlan = WorkerPlan();
                workerSheetIncome = workerSheetPlan.IncomePerMinute();
                workerSheetRefresh = Time.unscaledTime + .5f;
            }

            DrawFrame(layout.Panel);
            GUI.Label(layout.Title, $"WORKERS  ·  {workerSheetPlan.IdleCount} IDLE", titleStyle);
            for (int resource = 0; resource < FirstMatchWorkerPlan.ResourceNames.Length; resource++)
            {
                var row = layout.Rows[resource];
                var minus = new Rect(row.xMax - 2 * hud.ControlH - FirstMatchHud.Gap, row.y, hud.ControlH, row.height);
                var plus = new Rect(row.xMax - hud.ControlH, row.y, hud.ControlH, row.height);
                var text = Rect.MinMaxRect(row.x, row.y, minus.x - FirstMatchHud.Gap, row.yMax);
                string name = FirstMatchWorkerPlan.ResourceNames[resource].ToUpperInvariant();
                GUI.Label(text, $"{name}  {workerSheetPlan.Counts[resource]}\nEst. {workerSheetIncome[resource]}/min", hintStyle);
                if (Btn(minus, "−", systemButtonStyle)) SendWorkerChange(resource, false);
                if (Btn(plus, "+", systemButtonStyle)) SendWorkerChange(resource, true);
            }

            if (Btn(layout.Confirm, "ALL IDLE TO WORK", modeOnStyle))
            {
                if (SelectGate())
                {
                    var plan = WorkerPlan();
                    SubmitWorkerOrders(plan.AllIdle(), plan.IdleCount == 0 ? FirstMatchSelection.NoIdleNotice : "No known deposit near an owned drop-off.");
                }
            }
            if (Btn(layout.Close, "CLOSE", stopButtonStyle)) CloseSheet();
        }

        void SendWorkerChange(int resource, bool add)
        {
            if (!SelectGate()) return;
            SubmitWorkerOrders(WorkerPlan().Change(resource, add), "No worker can switch to a known deposit.");
        }

        void SubmitWorkerOrders(MatchOrder[] orders, string emptyNotice)
        {
            if (orders.Length == 0)
            {
                notice = emptyNotice;
                toast.Show(notice, Time.unscaledTime);
                return;
            }

            var match = state;
            Sink.SubmitBatch(orders, results =>
            {
                if (state != match) return;
                var counts = new int[FirstMatchWorkerPlan.ResourceNames.Length];
                int total = 0;
                bool sent = false;
                string failure = "";
                for (int i = 0; i < results.Length; i++)
                {
                    if (!string.IsNullOrEmpty(results[i].Text))
                    {
                        if (failure.Length == 0) failure = results[i].Text;
                        continue;
                    }
                    counts[orders[i].X]++;
                    total++;
                    sent |= results[i].Reason == "sent";
                }
                if (total > 0)
                {
                    var split = new List<string>();
                    for (int i = 0; i < counts.Length; i++)
                        if (counts[i] > 0) split.Add($"{counts[i]} {FirstMatchWorkerPlan.ResourceNames[i]}");
                    notice = $"{(sent ? "Sent " : "")}{total} {(total == 1 ? "worker" : "workers")}: {string.Join(", ", split)}";
                    orderSeq++;
                    Save();
                }
                else notice = failure.Length == 0 ? emptyNotice : failure;
                workerSheetPlan = null;
                toast.Show(notice, Time.unscaledTime);
                Debug.Log($"AI304_WORKERS assigned={total} gold={counts[0]} wood={counts[1]} stone={counts[2]} tick={state.tick}");
            });
        }
    }
}
