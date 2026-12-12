using ArsenalUI.Core.Colors;

namespace ArsenalUI.Core.Tokens;

/// <summary>What kind of value a token holds.</summary>
public enum TokenKind
{
    /// <summary>A colour, written as <c>#RRGGBB</c> or <c>#RRGGBBAA</c>.</summary>
    Color,

    /// <summary>A number: a size in unscaled pixels, a duration in seconds, a factor.</summary>
    Number,

    /// <summary>On or off.</summary>
    Flag,

    /// <summary>One word out of a fixed set, for example a shape kind.</summary>
    Choice,

    /// <summary>Free text, for example a font face name.</summary>
    Text,

    /// <summary>A list of names, for example the ornaments drawn on a card.</summary>
    Names,
}

/// <summary>
/// One resolved token value. A small tagged value rather than a class hierarchy, because the
/// resolver produces a few hundred of these once per theme change and components read them into
/// typed structs; nothing here is touched per frame.
/// </summary>
public readonly record struct TokenValue
{
    private TokenValue(TokenKind kind, Rgba color, float number, string? text, IReadOnlyList<string>? names)
    {
        Kind = kind;
        Color = color;
        Number = number;
        Text = text;
        Names = names;
    }

    /// <summary>The kind of value held.</summary>
    public TokenKind Kind { get; }

    /// <summary>The colour, when <see cref="Kind"/> is <see cref="TokenKind.Color"/>.</summary>
    public Rgba Color { get; }

    /// <summary>The number, when the kind is a number; 1 or 0 for a flag.</summary>
    public float Number { get; }

    /// <summary>The text, when the kind is a choice or text.</summary>
    public string? Text { get; }

    /// <summary>The names, when the kind is a name list.</summary>
    public IReadOnlyList<string>? Names { get; }

    /// <summary>The flag, when the kind is a flag.</summary>
    public bool Flag => Number != 0f;

    /// <summary>Creates a colour value.</summary>
    public static TokenValue FromColor(Rgba color) => new(TokenKind.Color, color, 0f, null, null);

    /// <summary>Creates a number value.</summary>
    public static TokenValue FromNumber(float number) => new(TokenKind.Number, default, number, null, null);

    /// <summary>Creates a flag value.</summary>
    public static TokenValue FromFlag(bool flag) => new(TokenKind.Flag, default, flag ? 1f : 0f, null, null);

    /// <summary>Creates a choice value.</summary>
    public static TokenValue FromChoice(string choice) => new(TokenKind.Choice, default, 0f, choice, null);

    /// <summary>Creates a text value.</summary>
    public static TokenValue FromText(string text) => new(TokenKind.Text, default, 0f, text, null);

    /// <summary>Creates a name-list value.</summary>
    public static TokenValue FromNames(IReadOnlyList<string> names) => new(TokenKind.Names, default, 0f, null, names);

    /// <inheritdoc/>
    public override string ToString() => Kind switch
    {
        TokenKind.Color => Color.ToHex(),
        TokenKind.Number => Number.ToString(System.Globalization.CultureInfo.InvariantCulture),
        TokenKind.Flag => Flag ? "true" : "false",
        TokenKind.Names => "[" + string.Join(", ", Names ?? []) + "]",
        _ => Text ?? string.Empty,
    };
}
