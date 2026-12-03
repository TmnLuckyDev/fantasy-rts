namespace AshAndIron.Game.Rules
{
    public static class FirstMatchRecruitment
    {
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
