namespace LeftBehind.Core
{
    public enum CalendarSeason { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    // Canonical P6 calendar definition shared across P8 seasons and P17 chronicle.
    public static class CalendarRules
    {
        public const int DaysPerMonth = 10;
        public const int DaysPerSeason = 30;
        public const int DaysPerYear = 120;

        public static CalendarSeason GetSeason(int day)
        {
            int d = day < 1 ? 0 : (day - 1);
            return (CalendarSeason)((d / DaysPerSeason) % 4);
        }

        public static int GetYear(int day)
        {
            int d = day < 1 ? 0 : (day - 1);
            return (d / DaysPerYear) + 1;
        }

        public static int GetDayOfSeason(int day)
        {
            int d = day < 1 ? 0 : (day - 1);
            return (d % DaysPerSeason) + 1;
        }
    }
}
