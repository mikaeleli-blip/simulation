using System;

namespace Simulation
{
    public enum Season { Winter, Spring, Summer, Autumn }

    /// <summary>
    /// Hour-by-hour world time. Hour 0 is midnight on day 1 of year 1 BE ("Beginning Era").
    /// 365-day year, 12 months (names are placeholders until the setting is named).
    /// </summary>
    public sealed class WorldClock
    {
        public const int HoursPerDay = 24;
        public const int DaysPerYear = 365;
        public const int HoursPerYear = HoursPerDay * DaysPerYear;
        public static readonly int[] DaysInMonth = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
        public static readonly string[] MonthNames =
            { "Month 1", "Month 2", "Month 3", "Month 4", "Month 5", "Month 6", "Month 7", "Month 8", "Month 9", "Month 10", "Month 11", "Month 12" };
        public const string EraName = "BE";

        /// <summary>Simulated hours per real second for each speed setting (index 0 = paused).</summary>
        public static readonly double[] SpeedHoursPerSecond = { 0, 1, 6, 24, 24 * 7, 24 * 30 };
        public static readonly string[] SpeedLabels = { "Paused", "1 hour/s", "6 hours/s", "1 day/s", "1 week/s", "1 month/s" };

        public long Hour { get; private set; }
        public int Speed { get; private set; }
        public bool Paused => Speed == 0;

        double fraction;
        int lastSpeed = 1;

        /// <summary>Raised once for every simulated hour that passes (the simulation hooks in here).</summary>
        public event Action<long> HourTick;

        public WorldClock(long startHour = 0) { Hour = startHour; }

        public void SetSpeed(int s)
        {
            s = Math.Max(0, Math.Min(SpeedHoursPerSecond.Length - 1, s));
            if (s > 0) lastSpeed = s;
            Speed = s;
        }

        public void TogglePause() => SetSpeed(Paused ? lastSpeed : 0);

        /// <summary>
        /// Advance by real time. Returns hours advanced this frame. A long frame (the simulation is busy) advances at
        /// most 1/15 s worth of hours, so the game slows down instead of falling further and further behind.
        /// </summary>
        public int Advance(double realSeconds)
        {
            if (Paused) return 0;
            realSeconds = Math.Min(realSeconds, 1.0 / 15.0);
            fraction += realSeconds * SpeedHoursPerSecond[Speed];
            int whole = (int)Math.Floor(fraction);
            fraction -= whole;
            for (int i = 0; i < whole; i++)
            {
                Hour++;
                HourTick?.Invoke(Hour);
            }
            return whole;
        }

        /// <summary>Continuous time in hours, including the part of the current hour (for smooth visuals).</summary>
        public double SmoothHour => Hour + fraction;

        public int Year => (int)(Hour / HoursPerYear) + 1;
        public int DayOfYear => (int)(Hour % HoursPerYear / HoursPerDay);       // 0..364
        public int HourOfDay => (int)(Hour % HoursPerDay);

        /// <summary>Fractional day of year 0..365 (for seasonal visuals).</summary>
        public float DayOfYearSmooth => (float)(SmoothHour % HoursPerYear / HoursPerDay);

        public (int month, int day) MonthDay
        {
            get
            {
                int d = DayOfYear;
                for (int m = 0; m < 12; m++)
                {
                    if (d < DaysInMonth[m]) return (m, d + 1);
                    d -= DaysInMonth[m];
                }
                return (11, 31);
            }
        }

        public Season Season
        {
            get
            {
                int m = MonthDay.month;          // 0-based
                if (m == 11 || m <= 1) return Season.Winter;
                if (m <= 4) return Season.Spring;
                if (m <= 7) return Season.Summer;
                return Season.Autumn;
            }
        }

        public override string ToString()
        {
            var (m, d) = MonthDay;
            return $"Year {Year} {EraName} · {MonthNames[m]}, day {d} · {HourOfDay:00}:00";
        }

        /// <summary>
        /// Seasonal temperature factor: -1 at the coldest point of the year (mid month 1), +1 at the warmest (mid month 7).
        /// Local temperature = annual mean + amplitude × this.
        /// </summary>
        public static float SeasonalFactor(float dayOfYear) =>
            -(float)Math.Cos(2.0 * Math.PI * (dayOfYear - 15.0) / DaysPerYear);
    }
}
