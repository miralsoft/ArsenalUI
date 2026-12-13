namespace ArsenalUI.Core.Time;

/// <summary>A stretch of the Eorzean day in hours, 0 to 24.</summary>
/// <param name="From">Where it starts.</param>
/// <param name="To">Where it ends, after <paramref name="From"/>.</param>
public readonly record struct DaySegment(float From, float To);

/// <summary>Lays Eorzean time windows out on a 24-hour line, for a schedule of nodes or fish.</summary>
public static class DaySchedule
{
    /// <summary>
    /// The stretches a window from <paramref name="start"/> up to <paramref name="end"/> covers on
    /// one day: one, or two when it crosses midnight (22 to 2 is 22-24 and 0-2); a window with the
    /// same start and end is open all day. Written into <paramref name="segments"/>, which needs
    /// room for two; the count is returned.
    /// </summary>
    public static int Segments(float start, float end, Span<DaySegment> segments)
    {
        start = Wrap(start);
        end = Wrap(end);
        if (start == end)
        {
            segments[0] = new DaySegment(0f, 24f);
            return 1;
        }

        if (start < end)
        {
            segments[0] = new DaySegment(start, end);
            return 1;
        }

        var count = 0;
        segments[count++] = new DaySegment(start, 24f);
        if (end > 0f)
        {
            segments[count++] = new DaySegment(0f, end);
        }

        return count;
    }

    /// <summary>
    /// Eorzean hours from <paramref name="now"/> until the window next opens: 0 while it is open.
    /// </summary>
    public static float HoursUntilOpen(float now, float start, float end)
    {
        now = Wrap(now);
        start = Wrap(start);
        end = Wrap(end);
        var open = start == end || (start < end ? now >= start && now < end : now >= start || now < end);
        if (open)
        {
            return 0f;
        }

        var ahead = start - now;
        return ahead < 0f ? ahead + 24f : ahead;
    }

    private static float Wrap(float hour) => ((hour % 24f) + 24f) % 24f;
}
