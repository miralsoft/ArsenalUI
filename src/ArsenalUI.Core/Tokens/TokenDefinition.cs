namespace ArsenalUI.Core.Tokens;

/// <summary>The layer a token belongs to (architecture.md, "Token layers").</summary>
public enum TokenLayer
{
    /// <summary>Spacing, type scale, durations.</summary>
    Primitive,

    /// <summary>Surfaces, text, lines, house, accent, states.</summary>
    Semantic,

    /// <summary>Per-component settings.</summary>
    Component,

    /// <summary>Shape kind and corner sizes.</summary>
    Shape,

    /// <summary>Motion and particles.</summary>
    Effect,

    /// <summary>Font faces, sizes, case.</summary>
    Typography,
}

/// <summary>
/// The definition of one token: its key, kind, default and limits. The schema is the single
/// source for what a theme may set, for validation, for the theme editor's controls and for the
/// generated token reference in the guide (C-12).
/// </summary>
/// <param name="Key">Dotted key, for example <c>button.cut</c>.</param>
/// <param name="Kind">The kind of value.</param>
/// <param name="Layer">The layer, used for grouping in the editor and the reference.</param>
/// <param name="Default">The value when no layer sets one; must not form a cycle.</param>
/// <param name="Description">One sentence for the reference and the editor.</param>
public sealed record TokenDefinition(string Key, TokenKind Kind, TokenLayer Layer, TokenRule Default, string Description)
{
    /// <summary>Smallest allowed number, when the kind is a number.</summary>
    public float Min { get; init; } = float.MinValue;

    /// <summary>Largest allowed number, when the kind is a number.</summary>
    public float Max { get; init; } = float.MaxValue;

    /// <summary>The allowed words, when the kind is a choice.</summary>
    public IReadOnlyList<string> Choices { get; init; } = [];

    /// <summary>True when <paramref name="value"/> fits this definition's kind and limits.</summary>
    public bool Accepts(TokenValue value)
    {
        if (value.Kind != Kind)
        {
            return false;
        }

        return Kind switch
        {
            TokenKind.Number => !float.IsNaN(value.Number) && value.Number >= Min && value.Number <= Max,
            TokenKind.Choice => value.Text is not null && Choices.Contains(value.Text, StringComparer.Ordinal),
            TokenKind.Text => value.Text is not null,
            TokenKind.Names => value.Names is not null,
            _ => true,
        };
    }
}

/// <summary>
/// A pair of tokens whose contrast is guarded: a foreground drawn on a background.
/// </summary>
/// <param name="ForegroundKey">The text or icon colour.</param>
/// <param name="BackgroundKey">The surface it sits on.</param>
/// <param name="Floor">Below this the layer that caused it is rejected.</param>
/// <param name="Target">Below this the theme loads with a warning.</param>
public sealed record ContrastRequirement(string ForegroundKey, string BackgroundKey, float Floor, float Target);
