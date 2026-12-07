namespace AshAndIron.Scale.Sim
{
    /// <summary>Fixed, tick-stamped scale-ford script (ai-150 2.16). No RNG: the only randomness is the seeded spawn jitter in ScaleWorld.Init.
    /// Called once per tick before ScaleWorld.Step; orders land on the next tick boundary.</summary>
    public static class ScaleScenario
    {
        public const int MassMoveTick = 600, WallTick = 1000, WallOpenTick = 1200, ClashTick = 1400, RetreatTick = 2600, PanTick = 3200, EndTick = 3600;
        public static readonly CellRect WestBridge = new(10, 34, 13, 37);

        public static void Apply(ScaleWorld w, int tick)
        {
            if (tick == MassMoveTick)
            {
                // W2 MASS-MOVE: every battalion attack-moves to the far bank (its mirrored deployment slot), sharing fields per quantized goal cell.
                for (var b = 0; b < w.BatCount; b++)
                    w.IssueOrder(b, ScaleWorld.OrderAttackMove, w.BGoalX[b], (w.Map.Height * 1000 - 1) - w.BGoalY[b]);
            }
            if (tick == WallTick) { w.Map.SetBlocker(WestBridge, true); w.Log.Add(tick, ScaleEventLog.Wall, 1, w.Map.Revision); }
            if (tick == WallOpenTick) { w.Map.SetBlocker(WestBridge, false); w.Log.Add(tick, ScaleEventLog.Wall, 0, w.Map.Revision); }
        }

        public static string WindowAt(int tick) =>
            tick < MassMoveTick ? "W1 HOLD" : tick < ClashTick ? "W2 MASS-MOVE" : tick < RetreatTick ? "W3 CLASH" : tick < PanTick ? "W4 RETREAT" : "W5 PAN";
    }
}
