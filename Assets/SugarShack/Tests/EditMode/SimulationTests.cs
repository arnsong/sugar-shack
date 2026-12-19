using NUnit.Framework;
using SugarShack.Core;

namespace SugarShack.Tests
{
    public class SimulationTests
    {
        [Test]
        public void NewGame_StartsWithTreesAndOneSpareTap()
        {
            var s = GameState.NewGame();
            Assert.AreEqual(GameBalance.StartingTrees, s.trees.Count);
            Assert.AreEqual(GameBalance.StartingSpareTaps, s.spareTaps);
            Assert.AreEqual(0, s.TappedCount);
        }

        [Test]
        public void Tap_UsesSpareTap_AndFailsWithoutOne()
        {
            var s = GameState.NewGame();
            Assert.IsTrue(Simulation.TryTap(s, 0));
            Assert.AreEqual(0, s.spareTaps);
            Assert.IsFalse(Simulation.TryTap(s, 1));
            Assert.IsFalse(Simulation.TryTap(s, 0));
        }

        [Test]
        public void Bucket_FillsAtBaseRate_OnAGoodDay_AndCaps()
        {
            var s = GameState.NewGame();
            Simulation.TryTap(s, 0);
            Simulation.Tick(s, 20); // year 1 day 1 is always Good (1x)
            Assert.AreEqual(1.0, s.trees[0].bucketSap, 1e-6);

            Simulation.Tick(s, 1000);
            Assert.LessOrEqual(s.trees[0].bucketSap, GameBalance.BucketCapacityLiters + 1e-9);
        }

        [Test]
        public void Collect_RespectsTankCapacity()
        {
            var s = GameState.NewGame();
            Simulation.TryTap(s, 0);
            s.trees[0].bucketSap = 5;
            s.tankSap = s.TankCapacity - 2;
            double moved = Simulation.CollectBucket(s, 0);
            Assert.AreEqual(2, moved, 1e-9);
            Assert.AreEqual(3, s.trees[0].bucketSap, 1e-9);
            Assert.AreEqual(s.TankCapacity, s.tankSap, 1e-9);
        }

        [Test]
        public void Boiling_Makes1LiterOfSyrupFrom40LitersOfSap()
        {
            var s = GameState.NewGame();
            s.tankSap = 40;
            Simulation.Tick(s, 1000);
            Assert.AreEqual(0, s.tankSap, 1e-9);
            Assert.AreEqual(1.0, s.syrupLiters, 1e-9);
            Assert.AreEqual(4, s.Jars);
        }

        [Test]
        public void Stoking_BoilsFaster()
        {
            var a = GameState.NewGame();
            var b = GameState.NewGame();
            a.tankSap = b.tankSap = 50;
            Simulation.Stoke(b);
            Simulation.Tick(a, 5);
            Simulation.Tick(b, 5);
            Assert.Greater(b.syrupLiters, a.syrupLiters);
        }

        [Test]
        public void SellJar_AddsCoins_AndNeedsAFullJar()
        {
            var s = GameState.NewGame();
            s.syrupLiters = 0.2;
            Assert.IsFalse(Simulation.TrySellJar(s));
            s.syrupLiters = 0.25;
            Assert.IsTrue(Simulation.TrySellJar(s));
            Assert.AreEqual(GameBalance.JarPrice, s.coins, 1e-9);
        }

        [Test]
        public void TapCost_GrowsWithEachPurchase()
        {
            var s = GameState.NewGame();
            s.coins = 1000;
            double first = Upgrades.Cost(s, UpgradeId.Tap);
            Assert.IsTrue(Upgrades.TryBuy(s, UpgradeId.Tap));
            Assert.Greater(Upgrades.Cost(s, UpgradeId.Tap), first);
            Assert.AreEqual(2, s.spareTaps);
        }

        [Test]
        public void Boiler_UpgradesInOrder()
        {
            var s = GameState.NewGame();
            s.coins = 10000;
            Assert.IsFalse(Upgrades.IsAvailable(s, UpgradeId.Evaporator));
            Assert.IsTrue(Upgrades.TryBuy(s, UpgradeId.FlatPan));
            Assert.IsFalse(Upgrades.IsAvailable(s, UpgradeId.FlatPan));
            Assert.IsTrue(Upgrades.TryBuy(s, UpgradeId.Evaporator));
            Assert.AreEqual(2, s.boilerTier);
        }

        [Test]
        public void ClearWoodlot_StopsAtMaxTrees()
        {
            var s = GameState.NewGame();
            s.coins = 1e9;
            while (Upgrades.TryBuy(s, UpgradeId.ClearWoodlot)) { }
            Assert.AreEqual(GameBalance.MaxTrees, s.trees.Count);
        }

        [Test]
        public void Helpers_RunTheWholeLoopUnattended()
        {
            var s = GameState.NewGame();
            s.spareTaps = 5;
            s.hasCrew = true;
            s.tubingKits = 1;
            s.hasClerk = true;
            Simulation.Tick(s, 600);
            Assert.AreEqual(5, s.TappedCount);
            Assert.Greater(s.lifetimeJarsSold, 0);
            Assert.Greater(s.coins, 0);
        }

        [Test]
        public void Offline_IsCappedAndReportsEarnings()
        {
            var s = GameState.NewGame();
            s.spareTaps = 10;
            s.hasCrew = true;
            s.tubingKits = 1;
            s.hasClerk = true;
            var report = Simulation.ApplyOffline(s, 24 * 3600);
            Assert.AreEqual(GameBalance.OfflineCapSeconds, report.secondsSimulated, 1e-6);
            Assert.Greater(report.coinsEarned, 0);
            Assert.Greater(report.jarsSold, 0);
        }

        [Test]
        public void Offline_NegativeTimeDoesNothing()
        {
            var s = GameState.NewGame();
            var report = Simulation.ApplyOffline(s, -500);
            Assert.AreEqual(0, report.secondsSimulated);
        }

        [Test]
        public void Weather_IsDeterministic()
        {
            for (int d = 1; d <= GameBalance.DaysPerSeason; d++)
                Assert.AreEqual(Weather.ForDay(3, d), Weather.ForDay(3, d));
            Assert.AreEqual(WeatherKind.Good, Weather.ForDay(1, 1));
        }
    }
}
