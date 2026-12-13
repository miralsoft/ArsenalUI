namespace ArsenalUI.Core.Time;

/// <summary>The unit of a relative time.</summary>
public enum RelativeUnit
{
    /// <summary>Under a minute: "just now".</summary>
    Now,

    /// <summary>Minutes.</summary>
    Minutes,

    /// <summary>Hours.</summary>
    Hours,

    /// <summary>Days.</summary>
    Days,

    /// <summary>Months of 30 days.</summary>
    Months,

    /// <summary>Years of 365 days.</summary>
    Years,
}

/// <summary>A span said the way people say it: "5 minutes ago", "in 3 days".</summary>
/// <param name="Unit">The unit.</param>
/// <param name="Value">How many of it, at least 1 except for <see cref="RelativeUnit.Now"/>.</param>
/// <param name="Future">Whether it lies ahead.</param>
public readonly record struct RelativeTime(RelativeUnit Unit, int Value, bool Future)
{
    /// <summary>The relative time of <paramref name="moment"/> seen from <paramref name="now"/>, rounded down to the largest fitting unit.</summary>
    public static RelativeTime Between(DateTimeOffset moment, DateTimeOffset now)
    {
        var span = moment - now;
        var future = span > TimeSpan.Zero;
        var length = span.Duration();
        return length.TotalSeconds < 60 ? new RelativeTime(RelativeUnit.Now, 0, future)
            : length.TotalMinutes < 60 ? new RelativeTime(RelativeUnit.Minutes, (int)length.TotalMinutes, future)
            : length.TotalHours < 24 ? new RelativeTime(RelativeUnit.Hours, (int)length.TotalHours, future)
            : length.TotalDays < 30 ? new RelativeTime(RelativeUnit.Days, (int)length.TotalDays, future)
            : length.TotalDays < 365 ? new RelativeTime(RelativeUnit.Months, (int)(length.TotalDays / 30), future)
            : new RelativeTime(RelativeUnit.Years, (int)(length.TotalDays / 365), future);
    }
}
