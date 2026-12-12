namespace ArsenalUI.Core.Colors;

/// <summary>
/// A colour in the OKLab space (Björn Ottosson, 2020). L is perceived lightness 0..1; A and B are
/// the green-red and blue-yellow axes.
/// </summary>
public readonly record struct OkLab(float L, float A, float B)
{
    /// <summary>Converts from gamma-encoded sRGB. Alpha is not part of OKLab and is dropped.</summary>
    public static OkLab FromRgba(Rgba color)
    {
        var r = ColorMath.Linear(color.R);
        var g = ColorMath.Linear(color.G);
        var b = ColorMath.Linear(color.B);

        var l = MathF.Cbrt((0.4122214708f * r) + (0.5363325363f * g) + (0.0514459929f * b));
        var m = MathF.Cbrt((0.2119034982f * r) + (0.6806995451f * g) + (0.1073969566f * b));
        var s = MathF.Cbrt((0.0883024619f * r) + (0.2817188376f * g) + (0.6299787005f * b));

        return new OkLab(
            (0.2104542553f * l) + (0.7936177850f * m) - (0.0040720468f * s),
            (1.9779984951f * l) - (2.4285922050f * m) + (0.4505937099f * s),
            (0.0259040371f * l) + (0.7827717662f * m) - (0.8086757660f * s));
    }

    /// <summary>Converts back to sRGB, clamping out-of-gamut channels.</summary>
    public Rgba ToRgba(float alpha = 1f)
    {
        var l = L + (0.3963377774f * A) + (0.2158037573f * B);
        var m = L - (0.1055613458f * A) - (0.0638541728f * B);
        var s = L - (0.0894841775f * A) - (1.2914855480f * B);

        l *= l * l;
        m *= m * m;
        s *= s * s;

        var r = (4.0767416621f * l) - (3.3077115913f * m) + (0.2309699292f * s);
        var g = (-1.2684380046f * l) + (2.6097574011f * m) - (0.3413193965f * s);
        var b = (-0.0041960863f * l) - (0.7034186147f * m) + (1.7076147010f * s);

        return new Rgba(
            Math.Clamp(ColorMath.Gamma(r), 0f, 1f),
            Math.Clamp(ColorMath.Gamma(g), 0f, 1f),
            Math.Clamp(ColorMath.Gamma(b), 0f, 1f),
            Math.Clamp(alpha, 0f, 1f));
    }
}
