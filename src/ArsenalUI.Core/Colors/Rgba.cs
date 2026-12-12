using System.Globalization;

namespace ArsenalUI.Core.Colors;

/// <summary>
/// A colour in gamma-encoded sRGB with straight alpha, each channel in 0..1. This is the form a
/// theme author writes (#RRGGBB) and the form ImGui draws with.
/// </summary>
public readonly record struct Rgba(float R, float G, float B, float A = 1f)
{
    /// <summary>Opaque black.</summary>
    public static Rgba Black { get; } = new(0f, 0f, 0f);

    /// <summary>Opaque white.</summary>
    public static Rgba White { get; } = new(1f, 1f, 1f);

    /// <summary>
    /// Parses <c>#RGB</c>, <c>#RRGGBB</c> or <c>#RRGGBBAA</c>, with or without the hash. Never
    /// throws: theme documents arrive from files people edit by hand.
    /// </summary>
    public static bool TryParse(string? text, out Rgba color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var span = text.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#')
        {
            span = span[1..];
        }

        if (span.Length == 3)
        {
            if (!TryHexDigit(span[0], out var r) || !TryHexDigit(span[1], out var g) || !TryHexDigit(span[2], out var b))
            {
                return false;
            }

            color = new Rgba(r * 17 / 255f, g * 17 / 255f, b * 17 / 255f);
            return true;
        }

        if (span.Length is not (6 or 8))
        {
            return false;
        }

        if (!uint.TryParse(span, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            return false;
        }

        if (span.Length == 6)
        {
            value = (value << 8) | 0xFF;
        }

        color = new Rgba(
            ((value >> 24) & 0xFF) / 255f,
            ((value >> 16) & 0xFF) / 255f,
            ((value >> 8) & 0xFF) / 255f,
            (value & 0xFF) / 255f);
        return true;
    }

    /// <summary>Writes <c>#RRGGBB</c>, or <c>#RRGGBBAA</c> when the colour is not opaque.</summary>
    public string ToHex()
    {
        var r = ToByte(R);
        var g = ToByte(G);
        var b = ToByte(B);
        var a = ToByte(A);
        return a == 255
            ? string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}")
            : string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}{a:X2}");
    }

    /// <summary>The same colour with a different alpha.</summary>
    public Rgba WithAlpha(float alpha) => this with { A = Math.Clamp(alpha, 0f, 1f) };

    /// <summary>
    /// Packs into ImGui's 32-bit ABGR layout (red in the lowest byte), which is what the draw
    /// list takes.
    /// </summary>
    public uint ToAbgr() =>
        ((uint)ToByte(A) << 24) | ((uint)ToByte(B) << 16) | ((uint)ToByte(G) << 8) | ToByte(R);

    /// <inheritdoc/>
    public override string ToString() => ToHex();

    private static byte ToByte(float channel) => (byte)MathF.Round(Math.Clamp(channel, 0f, 1f) * 255f);

    private static bool TryHexDigit(char c, out int value)
    {
        value = c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'a' and <= 'f' => c - 'a' + 10,
            >= 'A' and <= 'F' => c - 'A' + 10,
            _ => -1,
        };
        return value >= 0;
    }
}
