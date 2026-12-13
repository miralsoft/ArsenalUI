namespace ArsenalUI.Core.Time;

/// <summary>
/// Eorzea time, the game's clock: 175 real seconds are one Eorzean hour, so an Eorzean day lasts
/// 70 real minutes. Computed from the real clock, the way the game does, without reading the game.
/// </summary>
public readonly record struct EorzeaTime(int Hour, int Minute)
{
    /// <summary>Real seconds per Eorzean hour.</summary>
    public const double RealSecondsPerHour = 175.0;

    /// <summary>The Eorzea time at a real moment.</summary>
    public static EorzeaTime At(DateTimeOffset real)
    {
        var eorzeaSeconds = real.ToUnixTimeMilliseconds() / 1000.0 * (3600.0 / RealSecondsPerHour);
        var minutesOfDay = (long)Math.Floor(eorzeaSeconds / 60.0) % (24 * 60);
        return new EorzeaTime((int)(minutesOfDay / 60), (int)(minutesOfDay % 60));
    }

    /// <summary>The share of the Eorzean day that has passed, 0 to 1.</summary>
    public float DayShare => ((Hour * 60) + Minute) / 1440f;

    /// <summary>How long in real time until the next time the Eorzean clock shows <paramref name="hour"/>:00.</summary>
    public static TimeSpan UntilHour(DateTimeOffset real, int hour)
    {
        hour = ((hour % 24) + 24) % 24;
        var eorzeaSeconds = real.ToUnixTimeMilliseconds() / 1000.0 * (3600.0 / RealSecondsPerHour);
        var secondsOfDay = eorzeaSeconds % 86400.0;
        var target = hour * 3600.0;
        var ahead = target - secondsOfDay;
        if (ahead <= 0)
        {
            ahead += 86400.0;
        }

        return TimeSpan.FromSeconds(ahead * RealSecondsPerHour / 3600.0);
    }

    /// <summary>Whether <paramref name="hour"/> lies in the window from <paramref name="start"/> up to, not including, <paramref name="end"/>; windows may cross midnight.</summary>
    public static bool InWindow(int hour, int start, int end) =>
        start == end || (start < end ? hour >= start && hour < end : hour >= start || hour < end);

    /// <inheritdoc />
    public override string ToString() => $"{Hour:00}:{Minute:00}";
}
