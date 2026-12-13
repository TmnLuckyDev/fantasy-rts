namespace AshAndIron.Game.Rules
{
    public static class FirstMatchRecruitment
    {
        // AI-141: cancel with a population weight and a wood refund (the Siege Engine: 2 population, 95 wood).
        public static bool TryCancelNewest(ref int queued, ref int headWorkTicks, ref int gold, ref int reservedPopulation, int goldCost, int population, ref int wood, int woodCost)
        {
            if (queued <= 0 || reservedPopulation < population || goldCost < 0) return false;
            queued--; reservedPopulation -= population; gold += goldCost; wood += woodCost;
            if (queued == 0) headWorkTicks = 0;
            return true;
        }

        public static bool TryCancelNewest(
            ref int queued,
            ref int headWorkTicks,
            ref int gold,
            ref int reservedPopulation,
            int goldCost)
        {
            if (queued <= 0 || reservedPopulation <= 0 || goldCost < 0)
                return false;

            queued--;
            reservedPopulation--;
            gold += goldCost;
            if (queued == 0)
                headWorkTicks = 0;
            return true;
        }
    }
}
