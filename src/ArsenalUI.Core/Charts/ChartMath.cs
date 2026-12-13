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
}
