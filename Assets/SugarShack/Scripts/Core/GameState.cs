using System;
using System.Collections.Generic;

namespace SugarShack.Core
{
    [Serializable]
    public class TreeState
    {
        public bool tapped;
        public double bucketSap;
    }

    /// <summary>
    /// The whole saved game. Public fields only, so Unity's JsonUtility can serialize it.
    /// Bump <see cref="CurrentVersion"/> and migrate in SaveSystem when the shape changes.
    /// </summary>
    [Serializable]
    public class GameState
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        public double coins;
        public int spareTaps;
        public int tapsBought;
        public List<TreeState> trees = new List<TreeState>();

        public double tankSap;
        public int tankUpgrades;

        public int boilerTier;
        public double stokeTimer;
        public double syrupLiters;

        public bool hasCrew;
        public bool hasClerk;
        public int tubingKits;
        public int clearings;
        public double crewTimer;
        public double clerkTimer;

        public int year = 1;
        public int day = 1;
        public double dayTimer;

        public long lastSavedUtcTicks;

        public double lifetimeSyrupLiters;
        public double lifetimeCoins;
        public int lifetimeJarsSold;

        public static GameState NewGame()
        {
            var s = new GameState { spareTaps = GameBalance.StartingSpareTaps };
            for (int i = 0; i < GameBalance.StartingTrees; i++)
                s.trees.Add(new TreeState());
            return s;
        }

        public double TankCapacity =>
            GameBalance.BaseTankCapacityLiters + tankUpgrades * GameBalance.TankUpgradeLiters;

        public int Jars => (int)Math.Floor(syrupLiters / GameBalance.JarLiters + 1e-9);

        public int TappedCount
        {
            get
            {
                int n = 0;
                foreach (var t in trees) if (t.tapped) n++;
                return n;
            }
        }

        public int TubedTapCapacity => tubingKits * GameBalance.TubingTapsPerKit;

        public double CurrentBoilRate
        {
            get
            {
                int tier = Math.Max(0, Math.Min(boilerTier, GameBalance.BoilRatePerSecond.Length - 1));
                double rate = GameBalance.BoilRatePerSecond[tier];
                return stokeTimer > 0 ? rate * GameBalance.StokeMultiplier : rate;
            }
        }

        public string BoilerName =>
            GameBalance.BoilerNames[Math.Max(0, Math.Min(boilerTier, GameBalance.BoilerNames.Length - 1))];
    }
}
