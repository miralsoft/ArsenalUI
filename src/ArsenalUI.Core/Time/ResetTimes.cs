namespace ArsenalUI.Core.Time;

/// <summary>
/// The game's recurring resets, all in UTC: the daily reset at 15:00 (roulettes, beast tribes),
/// the weekly reset on Tuesday at 08:00 (tomestone cap, raids, Wondrous Tails), and the Grand
/// Company supply and provisioning reset at 20:00.
/// </summary>
public static class ResetTimes
{
    /// <summary>The hour of the daily reset, UTC.</summary>
    public const int DailyHour = 15;

    /// <summary>The hour of the weekly reset on Tuesday, UTC.</summary>
    public const int WeeklyHour = 8;

    /// <summary>The hour of the Grand Company reset, UTC.</summary>
    public const int GrandCompanyHour = 20;

    /// <summary>The next daily reset after <paramref name="now"/>.</summary>
    public static DateTimeOffset NextDaily(DateTimeOffset now) => NextAt(now, DailyHour);

    /// <summary>The next Grand Company reset after <paramref name="now"/>.</summary>
    public static DateTimeOffset NextGrandCompany(DateTimeOffset now) => NextAt(now, GrandCompanyHour);

    /// <summary>The next weekly reset, Tuesday 08:00 UTC, after <paramref name="now"/>.</summary>
    public static DateTimeOffset NextWeekly(DateTimeOffset now)
    {
        var utc = now.ToUniversalTime();
        var today = new DateTimeOffset(utc.Year, utc.Month, utc.Day, WeeklyHour, 0, 0, TimeSpan.Zero);
        var days = ((int)DayOfWeek.Tuesday - (int)utc.DayOfWeek + 7) % 7;
        var next = today.AddDays(days);
        return next > utc ? next : next.AddDays(7);
    }

    private static DateTimeOffset NextAt(DateTimeOffset now, int hour)
    {
        var utc = now.ToUniversalTime();
        var today = new DateTimeOffset(utc.Year, utc.Month, utc.Day, hour, 0, 0, TimeSpan.Zero);
        return today > utc ? today : today.AddDays(1);
    }
}
