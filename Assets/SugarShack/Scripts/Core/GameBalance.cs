namespace SugarShack.Core
{
    /// <summary>
    /// Every tunable number in one place. First-pass values from the design doc;
    /// expect these to change during playtesting.
    /// </summary>
    public static class GameBalance
    {
        // Sap and syrup
        public const double SapPerSyrupLiter = 40.0;   // real-world ratio
        public const double JarLiters = 0.25;          // one jar = 250 mL
        public const double JarPrice = 8.0;

        // Trees and buckets
        public const int StartingTrees = 12;
        public const int MaxTrees = 30;
        public const int TreesPerClearing = 6;
        public const int StartingSpareTaps = 1;
        public const double BucketCapacityLiters = 5.0;
        public const double BucketFillPerSecond = 1.0 / 20.0; // 1 L every 20 s on a normal day

        // Storage
        public const double BaseTankCapacityLiters = 100.0;
        public const double TankUpgradeLiters = 200.0;

        // Boiling (liters of sap per second, indexed by boiler tier)
        public static readonly double[] BoilRatePerSecond = { 10.0 / 60.0, 30.0 / 60.0, 90.0 / 60.0 };
        public static readonly string[] BoilerNames = { "Pot over a fire", "Flat pan", "Wood-fired evaporator" };
        public const double StokeMultiplier = 1.5;
        public const double StokeDurationSeconds = 10.0;

        // Helpers
        public const double CrewIntervalSeconds = 4.0;
        public const double ClerkIntervalSeconds = 4.0;
        public const int TubingTapsPerKit = 10;

        // Calendar
        public const double DayLengthSeconds = 60.0;
        public const int DaysPerSeason = 20;

        // Offline progress
        public const double OfflineCapSeconds = 8 * 3600.0;
        public const double OfflineSummaryMinSeconds = 60.0;

        // Costs
        public const double CostGrowth = 1.15;
        public const double TapBaseCost = 15;
        public const double FlatPanCost = 120;
        public const double EvaporatorCost = 900;
        public const double TankBaseCost = 200;
        public const double TankCostGrowth = 1.6;
        public const double CrewCost = 250;
        public const double TubingBaseCost = 400;
        public const double ClerkCost = 300;
        public const double ClearingBaseCost = 500;
        public const double ClearingCostGrowth = 1.5;
    }
}
