namespace ArsenalUI.Core.Motion;

/// <summary>
/// When the glint runs. Every <see cref="IntervalSeconds"/> a light reflex crosses an edge in
/// <see cref="DurationSeconds"/>; in between nothing is drawn. A pure function of time, so two
/// windows with different offsets never flash together and nothing is counted per frame (UI-06).
/// </summary>
/// <param name="IntervalSeconds">Time from the start of one glint to the start of the next.</param>
/// <param name="DurationSeconds">Time one glint takes to cross.</param>
/// <param name="OffsetSeconds">Shifts this schedule against others.</param>
public readonly record struct GlintSchedule(float IntervalSeconds, float DurationSeconds, float OffsetSeconds = 0f)
{
    /// <summary>
    /// Where the glint is at <paramref name="nowSeconds"/>: 0..1 across the edge, eased, or null
    /// while none is running. Always null when motion is reduced.
    /// </summary>
    public float? Position(double nowSeconds, bool reducedMotion)
    {
        if (reducedMotion || IntervalSeconds <= 0f || DurationSeconds <= 0f)
        {
            return null;
        }

        var duration = MathF.Min(DurationSeconds, IntervalSeconds);
        var phase = (nowSeconds - OffsetSeconds) % IntervalSeconds;
        if (phase < 0)
        {
            phase += IntervalSeconds;
        }

        return phase < duration ? Easing.Apply(EasingKind.InOutSine, (float)(phase / duration)) : null;
    }
}
