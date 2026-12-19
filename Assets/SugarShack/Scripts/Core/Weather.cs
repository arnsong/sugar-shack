namespace SugarShack.Core
{
    public enum WeatherKind
    {
        Frozen,
        Slow,
        Good,
        Great,
    }

    /// <summary>
    /// Daily sap-run weather. Deterministic per (year, day) so offline
    /// simulation and the live game always agree.
    /// </summary>
    public static class Weather
    {
        public static WeatherKind ForDay(int year, int day)
        {
            if (year == 1 && day <= 2) return WeatherKind.Good; // gentle start

            uint h = Hash((uint)(year * 7919 + day * 104729));
            int roll = (int)(h % 100);
            if (roll < 15) return WeatherKind.Frozen;
            if (roll < 40) return WeatherKind.Slow;
            if (roll < 80) return WeatherKind.Good;
            return WeatherKind.Great;
        }

        public static double SapMultiplier(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Frozen: return 0.0;
                case WeatherKind.Slow: return 0.5;
                case WeatherKind.Great: return 2.0;
                default: return 1.0;
            }
        }

        public static string Describe(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Frozen: return "Frozen solid, no sap today";
                case WeatherKind.Slow: return "Chilly, slow run";
                case WeatherKind.Great: return "Freeze-thaw! Great run";
                default: return "Sunny thaw, good run";
            }
        }

        static uint Hash(uint x)
        {
            x ^= x >> 16;
            x *= 0x7feb352d;
            x ^= x >> 15;
            x *= 0x846ca68b;
            x ^= x >> 16;
            return x;
        }
    }
}
