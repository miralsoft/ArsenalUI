namespace ArsenalUI.Core.Colors;

/// <summary>
/// Colour derivation and measurement. Derived shades (hover, soft, line) are computed in OKLab,
/// where a step in lightness looks like the same step for every hue; doing it in sRGB makes a
/// lightened yellow and a lightened blue look like two different amounts.
/// </summary>
public static class ColorMath
{
    /// <summary>Mixes two colours in OKLab. <paramref name="amount"/> 0 gives <paramref name="a"/>, 1 gives <paramref name="b"/>.</summary>
    public static Rgba Mix(Rgba a, Rgba b, float amount)
    {
        var t = Math.Clamp(amount, 0f, 1f);
        var la = OkLab.FromRgba(a);
        var lb = OkLab.FromRgba(b);
        var mixed = new OkLab(
            la.L + ((lb.L - la.L) * t),
            la.A + ((lb.A - la.A) * t),
            la.B + ((lb.B - la.B) * t));
        return mixed.ToRgba(a.A + ((b.A - a.A) * t));
    }

    /// <summary>
    /// Shifts perceived lightness by <paramref name="delta"/> (OKLab L, roughly -1..1), keeping
    /// hue and chroma. Negative darkens.
    /// </summary>
    public static Rgba Lighten(Rgba color, float delta)
    {
        var lab = OkLab.FromRgba(color);
        return (lab with { L = Math.Clamp(lab.L + delta, 0f, 1f) }).ToRgba(color.A);
    }

    /// <summary>Composites a translucent colour over an opaque background (straight alpha).</summary>
    public static Rgba Over(Rgba foreground, Rgba background)
    {
        var a = foreground.A;
        return new Rgba(
            (foreground.R * a) + (background.R * (1f - a)),
            (foreground.G * a) + (background.G * (1f - a)),
            (foreground.B * a) + (background.B * (1f - a)));
    }

    /// <summary>WCAG 2 relative luminance of the opaque colour.</summary>
    public static float RelativeLuminance(Rgba color) =>
        (0.2126f * Linear(color.R)) + (0.7152f * Linear(color.G)) + (0.0722f * Linear(color.B));

    /// <summary>
    /// WCAG 2 contrast ratio between a foreground and the background it sits on, 1..21. A
    /// translucent foreground is composited over the background first, because that is what the
    /// eye sees.
    /// </summary>
    public static float ContrastRatio(Rgba foreground, Rgba background)
    {
        var bg = background.A < 1f ? Over(background, Rgba.Black) : background;
        var fg = foreground.A < 1f ? Over(foreground, bg) : foreground;
        var l1 = RelativeLuminance(fg);
        var l2 = RelativeLuminance(bg);
        var (hi, lo) = l1 >= l2 ? (l1, l2) : (l2, l1);
        return (hi + 0.05f) / (lo + 0.05f);
    }

    /// <summary>
    /// Picks whichever of the two candidates reads better on <paramref name="background"/>. Used
    /// for text on a filled accent, so a light accent gets dark text without anyone choosing it.
    /// </summary>
    public static Rgba MostReadable(Rgba background, Rgba light, Rgba dark) =>
        ContrastRatio(light, background) >= ContrastRatio(dark, background) ? light : dark;

    internal static float Linear(float channel) =>
        channel <= 0.04045f ? channel / 12.92f : MathF.Pow((channel + 0.055f) / 1.055f, 2.4f);

    internal static float Gamma(float linear) =>
        linear <= 0.0031308f ? linear * 12.92f : (1.055f * MathF.Pow(linear, 1f / 2.4f)) - 0.055f;
}
