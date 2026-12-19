using System;

namespace SugarShack.Core
{
    public enum UpgradeId
    {
        Tap,
        FlatPan,
        Evaporator,
        StorageTank,
        TappingCrew,
        TubingKit,
        ShopClerk,
        ClearWoodlot,
    }

    /// <summary>The shop: what can be bought, what it costs, and what it does.</summary>
    public static class Upgrades
    {
        public static readonly UpgradeId[] All = (UpgradeId[])Enum.GetValues(typeof(UpgradeId));

        public static string Name(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Tap: return "Spile and bucket";
                case UpgradeId.FlatPan: return "Flat pan";
                case UpgradeId.Evaporator: return "Wood-fired evaporator";
                case UpgradeId.StorageTank: return "Bigger sap tank";
                case UpgradeId.TappingCrew: return "Tapping crew";
                case UpgradeId.TubingKit: return "Tubing line";
                case UpgradeId.ShopClerk: return "Farm stand clerk";
                case UpgradeId.ClearWoodlot: return "Clear more woodlot";
                default: return id.ToString();
            }
        }

        public static string Description(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Tap: return "One more tap to hang on a maple.";
                case UpgradeId.FlatPan: return "Boils 3x faster than the pot.";
                case UpgradeId.Evaporator: return "Boils 3x faster than the flat pan.";
                case UpgradeId.StorageTank: return $"+{GameBalance.TankUpgradeLiters:0} L of sap storage.";
                case UpgradeId.TappingCrew: return "Hangs your spare taps for you.";
                case UpgradeId.TubingKit: return $"Carries sap from {GameBalance.TubingTapsPerKit} taps straight to the tank.";
                case UpgradeId.ShopClerk: return "Sells a jar every few seconds.";
                case UpgradeId.ClearWoodlot: return $"{GameBalance.TreesPerClearing} more maples to tap.";
                default: return "";
            }
        }

        /// <summary>False when the upgrade is maxed out or not unlocked yet.</summary>
        public static bool IsAvailable(GameState s, UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.FlatPan: return s.boilerTier == 0;
                case UpgradeId.Evaporator: return s.boilerTier == 1;
                case UpgradeId.TappingCrew: return !s.hasCrew;
                case UpgradeId.ShopClerk: return !s.hasClerk;
                case UpgradeId.ClearWoodlot: return s.trees.Count < GameBalance.MaxTrees;
                case UpgradeId.TubingKit: return s.TubedTapCapacity < GameBalance.MaxTrees;
                default: return true;
            }
        }

        public static double Cost(GameState s, UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.Tap: return Math.Round(GameBalance.TapBaseCost * Math.Pow(GameBalance.CostGrowth, s.tapsBought));
                case UpgradeId.FlatPan: return GameBalance.FlatPanCost;
                case UpgradeId.Evaporator: return GameBalance.EvaporatorCost;
                case UpgradeId.StorageTank: return Math.Round(GameBalance.TankBaseCost * Math.Pow(GameBalance.TankCostGrowth, s.tankUpgrades));
                case UpgradeId.TappingCrew: return GameBalance.CrewCost;
                case UpgradeId.TubingKit: return Math.Round(GameBalance.TubingBaseCost * Math.Pow(GameBalance.CostGrowth, s.tubingKits));
                case UpgradeId.ShopClerk: return GameBalance.ClerkCost;
                case UpgradeId.ClearWoodlot: return Math.Round(GameBalance.ClearingBaseCost * Math.Pow(GameBalance.ClearingCostGrowth, s.clearings));
                default: return double.MaxValue;
            }
        }

        public static bool CanBuy(GameState s, UpgradeId id) =>
            IsAvailable(s, id) && s.coins >= Cost(s, id);

        public static bool TryBuy(GameState s, UpgradeId id)
        {
            if (!CanBuy(s, id)) return false;
            s.coins -= Cost(s, id);
            switch (id)
            {
                case UpgradeId.Tap: s.tapsBought++; s.spareTaps++; break;
                case UpgradeId.FlatPan: s.boilerTier = 1; break;
                case UpgradeId.Evaporator: s.boilerTier = 2; break;
                case UpgradeId.StorageTank: s.tankUpgrades++; break;
                case UpgradeId.TappingCrew: s.hasCrew = true; break;
                case UpgradeId.TubingKit: s.tubingKits++; break;
                case UpgradeId.ShopClerk: s.hasClerk = true; break;
                case UpgradeId.ClearWoodlot:
                    s.clearings++;
                    int add = Math.Min(GameBalance.TreesPerClearing, GameBalance.MaxTrees - s.trees.Count);
                    for (int i = 0; i < add; i++) s.trees.Add(new TreeState());
                    break;
            }
            return true;
        }
    }
}
