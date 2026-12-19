using System;

namespace SugarShack.Core
{
    /// <summary>What changed while the player was away.</summary>
    public struct OfflineReport
    {
        public double secondsSimulated;
        public double secondsAway;
        public double sapCollected;
        public double syrupMade;
        public double coinsEarned;
        public int jarsSold;
        public int daysPassed;
    }

    /// <summary>
    /// The game rules. Pure functions over <see cref="GameState"/> with no Unity
    /// dependency, so the same code runs live, offline and in tests.
    /// </summary>
    public static class Simulation
    {
        const double MaxStep = 1.0;

        /// <summary>Advance automated systems (sap flow, helpers, boiling) by dt seconds.</summary>
        public static void Tick(GameState s, double dt)
        {
            if (dt <= 0) return;
            while (dt > 0)
            {
                double step = Math.Min(dt, MaxStep);
                Step(s, step);
                dt -= step;
            }
        }

        static void Step(GameState s, double dt)
        {
            AdvanceCalendar(s, dt);

            // Sap flows into buckets on tapped trees.
            double fill = GameBalance.BucketFillPerSecond * Weather.SapMultiplier(Weather.ForDay(s.year, s.day)) * dt;
            if (fill > 0)
            {
                foreach (var t in s.trees)
                {
                    if (!t.tapped) continue;
                    t.bucketSap = Math.Min(GameBalance.BucketCapacityLiters, t.bucketSap + fill);
                }
            }

            // Tubing carries sap from the first N tapped trees straight to the tank.
            int tubed = s.TubedTapCapacity;
            if (tubed > 0)
            {
                for (int i = 0; i < s.trees.Count && tubed > 0; i++)
                {
                    if (!s.trees[i].tapped) continue;
                    CollectBucket(s, i);
                    tubed--;
                }
            }

            // Tapping crew taps new trees when spare taps exist.
            if (s.hasCrew)
            {
                s.crewTimer += dt;
                while (s.crewTimer >= GameBalance.CrewIntervalSeconds)
                {
                    if (!TryTapNext(s))
                    {
                        s.crewTimer = Math.Min(s.crewTimer, GameBalance.CrewIntervalSeconds);
                        break;
                    }
                    s.crewTimer -= GameBalance.CrewIntervalSeconds;
                }
            }

            // The fire boils sap from the tank into syrup.
            double boiled = Math.Min(s.tankSap, s.CurrentBoilRate * dt);
            if (boiled > 0)
            {
                s.tankSap -= boiled;
                double syrup = boiled / GameBalance.SapPerSyrupLiter;
                s.syrupLiters += syrup;
                s.lifetimeSyrupLiters += syrup;
            }
            s.stokeTimer = Math.Max(0, s.stokeTimer - dt);

            // The shop clerk sells jars.
            if (s.hasClerk)
            {
                s.clerkTimer += dt;
                while (s.clerkTimer >= GameBalance.ClerkIntervalSeconds)
                {
                    if (!TrySellJar(s))
                    {
                        s.clerkTimer = Math.Min(s.clerkTimer, GameBalance.ClerkIntervalSeconds);
                        break;
                    }
                    s.clerkTimer -= GameBalance.ClerkIntervalSeconds;
                }
            }
        }

        static void AdvanceCalendar(GameState s, double dt)
        {
            s.dayTimer += dt;
            while (s.dayTimer >= GameBalance.DayLengthSeconds)
            {
                s.dayTimer -= GameBalance.DayLengthSeconds;
                s.day++;
                if (s.day > GameBalance.DaysPerSeason)
                {
                    s.day = 1;
                    s.year++;
                }
            }
        }

        // ---- Player actions -------------------------------------------------

        /// <summary>Hang a tap and bucket on tree i. Needs a spare tap.</summary>
        public static bool TryTap(GameState s, int i)
        {
            if (i < 0 || i >= s.trees.Count) return false;
            var t = s.trees[i];
            if (t.tapped || s.spareTaps <= 0) return false;
            t.tapped = true;
            t.bucketSap = 0;
            s.spareTaps--;
            return true;
        }

        public static bool TryTapNext(GameState s)
        {
            if (s.spareTaps <= 0) return false;
            for (int i = 0; i < s.trees.Count; i++)
                if (!s.trees[i].tapped) return TryTap(s, i);
            return false;
        }

        /// <summary>Empty tree i's bucket into the tank. Returns liters moved.</summary>
        public static double CollectBucket(GameState s, int i)
        {
            if (i < 0 || i >= s.trees.Count) return 0;
            var t = s.trees[i];
            if (!t.tapped) return 0;
            double room = Math.Max(0, s.TankCapacity - s.tankSap);
            double moved = Math.Min(t.bucketSap, room);
            t.bucketSap -= moved;
            s.tankSap += moved;
            return moved;
        }

        public static void Stoke(GameState s)
        {
            s.stokeTimer = GameBalance.StokeDurationSeconds;
        }

        public static bool TrySellJar(GameState s)
        {
            if (s.Jars < 1) return false;
            s.syrupLiters = Math.Max(0, s.syrupLiters - GameBalance.JarLiters);
            s.coins += GameBalance.JarPrice;
            s.lifetimeCoins += GameBalance.JarPrice;
            s.lifetimeJarsSold++;
            return true;
        }

        // ---- Offline progress -----------------------------------------------

        /// <summary>Simulate time away, capped at the offline limit.</summary>
        public static OfflineReport ApplyOffline(GameState s, double secondsAway)
        {
            var report = new OfflineReport { secondsAway = Math.Max(0, secondsAway) };
            double seconds = Math.Min(report.secondsAway, GameBalance.OfflineCapSeconds);
            if (seconds <= 0) return report;

            double coins0 = s.lifetimeCoins;
            double syrup0 = s.lifetimeSyrupLiters;
            int jars0 = s.lifetimeJarsSold;
            int days0 = (s.year - 1) * GameBalance.DaysPerSeason + s.day;
            double sapInSystem0 = TotalSap(s);

            Tick(s, seconds);

            report.secondsSimulated = seconds;
            report.coinsEarned = s.lifetimeCoins - coins0;
            report.syrupMade = s.lifetimeSyrupLiters - syrup0;
            report.jarsSold = s.lifetimeJarsSold - jars0;
            report.daysPassed = (s.year - 1) * GameBalance.DaysPerSeason + s.day - days0;
            // Sap gathered = what is in buckets/tank now, plus what was boiled, minus what was there before.
            report.sapCollected = Math.Max(0, TotalSap(s) + report.syrupMade * GameBalance.SapPerSyrupLiter - sapInSystem0);
            return report;
        }

        static double TotalSap(GameState s)
        {
            double total = s.tankSap;
            foreach (var t in s.trees) total += t.bucketSap;
            return total;
        }
    }
}
