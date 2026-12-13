namespace ArsenalUI.Core.Time;

/// <summary>A month laid out on a grid of weeks that start on Monday.</summary>
/// <param name="First">The first day of the month.</param>
/// <param name="Offset">Empty cells before the first day, 0 to 6.</param>
/// <param name="Days">Days in the month.</param>
/// <param name="Weeks">Rows the month takes, 4 to 6.</param>
public readonly record struct MonthGrid(DateOnly First, int Offset, int Days, int Weeks)
{
    /// <summary>The date in cell <paramref name="index"/> (row by row), or null for a cell outside the month.</summary>
    public DateOnly? DateAt(int index)
    {
        var day = index - Offset;
        return day >= 0 && day < Days ? First.AddDays(day) : null;
    }
}

/// <summary>Calendar layout; pure, so it is tested without drawing.</summary>
public static class CalendarMath
{
    /// <summary>The grid of the month that contains <paramref name="date"/>, weeks from Monday.</summary>
    public static MonthGrid Month(DateOnly date)
    {
        var first = new DateOnly(date.Year, date.Month, 1);
        var offset = ((int)first.DayOfWeek + 6) % 7;
        var days = DateTime.DaysInMonth(date.Year, date.Month);
        return new MonthGrid(first, offset, days, (offset + days + 6) / 7);
    }
}
