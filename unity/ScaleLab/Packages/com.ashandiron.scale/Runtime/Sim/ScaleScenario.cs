namespace AshAndIron.Scale.Sim
{
    /// <summary>Fixed, tick-stamped scale-ford script W1..W5 (ai-150 2.16). No RNG: the only randomness is the seeded spawn jitter in ScaleWorld.Init.
    /// Called once per tick before ScaleWorld.Step; orders land at the start of that step.</summary>
    public static class ScaleScenario
    {
        public const int MassMoveTick = 600, WallTick = 1000, WallOpenTick = 1200, ClashTick = 1400, RetreatTick = 2600, PanTick = 3200, EndTick = 3600;
        public static readonly CellRect WestBridge = new(10, 34, 13, 37);
        /// <summary>Retreat goal south of the ridge gap (x 23-24, row 50).</summary>
        public const int RetreatGoalX = 24000, RetreatGoalY = 58500;
        /// <summary>Far-bank goal rows for W2 (river rows 34-37): north lands on rows 40-43 (key row 42), south on rows 28-31 (key row 30).
        /// W3 issues no new order: the attack-moving armies already meet at both bridges and the banks.</summary>
        public const int NorthBankY = 40200, SouthBankY = 31800;

        public static void Apply(ScaleWorld w, int tick)
        {
            switch (tick)
            {
                case MassMoveTick:
                    // W2 MASS-MOVE: every battalion attack-moves to the far bank at its own column. Rows of a column step back 0.9 cell from the bank
                    // but stay inside one 4x4 key block, so a column shares one field: 10 keys at L1000, inside the 16-slot cache.
                    for (var b = 0; b < w.BatCount; b++)
                    {
                        var row = 0;
                        for (var o = 0; o < w.BatCount; o++)
                            if (w.BTeam[o] == w.BTeam[b] && w.BGoalX[o] == w.BGoalX[b] && (w.BTeam[b] == 0 ? w.BGoalY[o] > w.BGoalY[b] : w.BGoalY[o] < w.BGoalY[b])) row++;
                        w.IssueOrder(b, ScaleWorld.OrderAttackMove, w.BGoalX[b], w.BTeam[b] == 0 ? NorthBankY + row * 900 : SouthBankY - row * 900);
                    }
                    break;
                case WallTick:
                    w.Map.SetBlocker(WestBridge, true); w.Log.Add(tick, ScaleEventLog.Wall, 1, w.Map.Revision);
                    break;
                case WallOpenTick:
                    w.Map.SetBlocker(WestBridge, false); w.Log.Add(tick, ScaleEventLog.Wall, 0, w.Map.Revision);
                    break;
                case RetreatTick:
                    // W4: two south battalions retreat through the ridge gap while the rest fight; one north battalion switches Line -> Compact.
                    RetreatingBattalions(w, out var r0, out var r1);
                    if (r0 >= 0) w.IssueOrder(r0, ScaleWorld.OrderRetreat, RetreatGoalX, RetreatGoalY);
                    if (r1 >= 0) w.IssueOrder(r1, ScaleWorld.OrderRetreat, RetreatGoalX, RetreatGoalY);
                    var f = FormationBattalion(w);
                    if (f >= 0) w.SetFormation(f, ScaleWorld.FormCompact);
                    break;
            }
        }

        /// <summary>The two south battalions whose home column is nearest the ridge gap (lowest index on ties).</summary>
        public static void RetreatingBattalions(ScaleWorld w, out int r0, out int r1)
        {
            r0 = -1; r1 = -1; int d0 = int.MaxValue, d1 = int.MaxValue;
            for (var b = 0; b < w.BatCount; b++)
            {
                if (w.BTeam[b] != 1) continue;
                var hx = w.SlotHomeX[b * ScaleWorld.MaxBattalionSize];
                var d = System.Math.Abs(hx - RetreatGoalX);
                if (d < d0) { r1 = r0; d1 = d0; r0 = b; d0 = d; }
                else if (d < d1) { r1 = b; d1 = d; }
            }
        }

        /// <summary>The first north battalion.</summary>
        public static int FormationBattalion(ScaleWorld w)
        {
            for (var b = 0; b < w.BatCount; b++) if (w.BTeam[b] == 0) return b;
            return -1;
        }

        public static string WindowAt(int tick) =>
            tick < MassMoveTick ? "W1 HOLD" : tick < ClashTick ? "W2 MASS-MOVE" : tick < RetreatTick ? "W3 CLASH" : tick < PanTick ? "W4 RETREAT" : "W5 PAN";
    }
}
