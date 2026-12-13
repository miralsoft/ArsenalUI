namespace ArsenalUI.Core.Time;

/// <summary>Durations written for a countdown, into a caller's buffer so the draw path allocates nothing.</summary>
public static class Durations
{
    /// <summary>
    /// Writes <paramref name="duration"/> as <c>h:mm:ss</c> from one hour on, <c>m:ss</c> below it;
    /// negative durations count as zero. Returns the characters written.
    /// </summary>
    public static int Format(TimeSpan duration, Span<char> destination)
    {
        if (destination.Length < 12)
        {
            throw new ArgumentException("The destination needs room for 12 characters.", nameof(destination));
        }

        var total = (long)Math.Max(0, Math.Floor(duration.TotalSeconds));
        var hours = total / 3600;
        var minutes = (total / 60) % 60;
        var seconds = total % 60;
        var written = 0;
        if (hours > 0)
        {
            hours.TryFormat(destination, out written);
            destination[written++] = ':';
            minutes.TryFormat(destination[written..], out var m, "00");
            written += m;
        }
        else
        {
            minutes.TryFormat(destination, out written);
        }

        destination[written++] = ':';
        seconds.TryFormat(destination[written..], out var s, "00");
        return written + s;
    }
}
