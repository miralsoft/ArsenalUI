namespace ArsenalUI.Core.Colors;

/// <summary>Arithmetic on colours already packed for ImGui (ABGR), cheap enough for the draw path.</summary>
public static class PackedColor
{
    /// <summary>
    /// Blends from <paramref name="from"/> to <paramref name="to"/> per channel. Not perceptually
    /// even like <see cref="ColorMath.Mix"/>, which is why it is used only between two theme colours
    /// that are close, for hover and press transitions.
    /// </summary>
    public static uint Lerp(uint from, uint to, float t)
    {
        if (t <= 0f)
        {
            return from;
        }

        if (t >= 1f)
        {
            return to;
        }

        uint Channel(int shift)
        {
            var a = (from >> shift) & 0xFF;
            var b = (to >> shift) & 0xFF;
            return (uint)MathF.Round(a + ((b - (float)a) * t)) << shift;
        }

        return Channel(0) | Channel(8) | Channel(16) | Channel(24);
    }

    /// <summary>The colour with its alpha multiplied by <paramref name="factor"/>.</summary>
    public static uint Fade(uint abgr, float factor)
    {
        var alpha = (uint)MathF.Round((abgr >> 24) * Math.Clamp(factor, 0f, 1f));
        return (abgr & 0x00FFFFFFu) | (alpha << 24);
    }
}
