namespace ArsenalUI.Core.Charts;

/// <summary>The value range a chart draws, worked out once from the values.</summary>
/// <param name="Min">The value at the bottom.</param>
/// <param name="Max">The value at the top.</param>
public readonly record struct ChartRange(float Min, float Max)
{
    /// <summary>Where <paramref name="value"/> sits between bottom (0) and top (1).</summary>
    public float Share(float value) => Max > Min ? Math.Clamp((value - Min) / (Max - Min), 0f, 1f) : 0.5f;
}

/// <summary>Range finding for the small charts; pure, so it is tested without drawing.</summary>
public static class ChartMath
{
    /// <summary>
    /// The range of <paramref name="values"/>, ignoring values that are not numbers. With
    /// <paramref name="fromZero"/>, the bottom is zero (or the lowest value if that is negative),
    /// as bars need. A flat series gets a range around its value so it draws in the middle.
    /// </summary>
    public static ChartRange Range(ReadOnlySpan<float> values, bool fromZero = false)
    {
        var min = float.PositiveInfinity;
        var max = float.NegativeInfinity;
        foreach (var v in values)
        {
            if (float.IsFinite(v))
            {
                min = MathF.Min(min, v);
                max = MathF.Max(max, v);
            }
        }

        if (float.IsInfinity(min))
        {
            return new ChartRange(0f, 1f);
        }

        if (fromZero)
        {
            min = MathF.Min(0f, min);
            max = MathF.Max(0f, max);
        }

        if (max - min < 1e-6f)
        {
            var pad = MathF.Max(1f, MathF.Abs(max) * 0.1f);
            return new ChartRange(min - pad, max + pad);
        }

        return new ChartRange(min, max);
    }

    /// <summary>
    /// Axis ticks at round steps (1, 2 or 5 times a power of ten) that cover <paramref name="range"/>
    /// with about <paramref name="wanted"/> marks; written into <paramref name="ticks"/>, the
    /// count returned. The range's ends are widened to the outer ticks.
    /// </summary>
    public static int NiceTicks(ChartRange range, int wanted, Span<float> ticks, out ChartRange nice)
    {
        var span = MathF.Max(1e-6f, range.Max - range.Min);
        var raw = span / Math.Max(1, wanted);
        var power = MathF.Pow(10f, MathF.Floor(MathF.Log10(raw)));
        var fraction = raw / power;
        var step = (fraction <= 1f ? 1f : fraction <= 2f ? 2f : fraction <= 5f ? 5f : 10f) * power;
        var low = MathF.Floor(range.Min / step) * step;
        var high = MathF.Ceiling(range.Max / step) * step;
        nice = new ChartRange(low, high);
        var count = 0;
        for (var v = low; v <= high + (step * 0.5f) && count < ticks.Length; v += step)
        {
            ticks[count++] = MathF.Abs(v) < step * 1e-4f ? 0f : v;
        }

        return count;
    }
}
