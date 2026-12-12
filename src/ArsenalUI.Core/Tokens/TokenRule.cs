namespace ArsenalUI.Core.Tokens;

/// <summary>
/// How a token gets its value: written out, taken from another token, or derived from another
/// token's colour. Used both for the defaults in the schema and for what a theme document says.
/// </summary>
public abstract record TokenRule
{
    private protected TokenRule()
    {
    }
}

/// <summary>A value written out.</summary>
public sealed record LiteralRule(TokenValue Value) : TokenRule;

/// <summary>
/// The value of another token. In a theme document this is written <c>"@key"</c>, so a theme can
/// say "the card edge is the house colour" and keep saying it when the house colour changes.
/// </summary>
public sealed record ReferenceRule(string Key) : TokenRule;

/// <summary>How a colour is derived from another.</summary>
public enum ColorOperation
{
    /// <summary>Mix the source with <see cref="DerivedRule.OtherKey"/> by <see cref="DerivedRule.Amount"/> (OKLab).</summary>
    Mix,

    /// <summary>Shift the source's lightness by <see cref="DerivedRule.Amount"/> (OKLab L).</summary>
    Lighten,

    /// <summary>Set the source's alpha to <see cref="DerivedRule.Amount"/>.</summary>
    Alpha,

    /// <summary>Whichever of white and near-black reads better on the source.</summary>
    Readable,
}

/// <summary>
/// A colour derived from another token. Only the schema uses these: they are what lets a theme set
/// one accent and get a matching hover, soft fill and line without naming them.
/// </summary>
public sealed record DerivedRule(string SourceKey, ColorOperation Operation, float Amount = 0f, string? OtherKey = null) : TokenRule;
