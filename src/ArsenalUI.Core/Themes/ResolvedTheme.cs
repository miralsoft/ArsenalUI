using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Themes;

/// <summary>
/// The outcome of resolution: a value for every token in the schema, which layers were applied,
/// and what was found on the way. Immutable. The ImGui layer reads it once per theme change into
/// typed structs; components never look tokens up by string while drawing (UI-05).
/// </summary>
public sealed class ResolvedTheme
{
    private readonly IReadOnlyDictionary<string, TokenValue> values;

    internal ResolvedTheme(
        TokenSchema schema,
        IReadOnlyDictionary<string, TokenValue> values,
        IReadOnlyList<string> appliedLayers,
        IReadOnlyList<ThemeDiagnostic> diagnostics)
    {
        Schema = schema;
        this.values = values;
        AppliedLayers = appliedLayers;
        Diagnostics = diagnostics;
    }

    /// <summary>The schema it was resolved against.</summary>
    public TokenSchema Schema { get; }

    /// <summary>The layers that were applied, in order. A layer missing here was rejected.</summary>
    public IReadOnlyList<string> AppliedLayers { get; }

    /// <summary>Everything noticed while resolving.</summary>
    public IReadOnlyList<ThemeDiagnostic> Diagnostics { get; }

    /// <summary>The value of a token. Every schema key has one.</summary>
    /// <exception cref="ArgumentException">The key is not in the schema, which is a programming error.</exception>
    public TokenValue this[string key] =>
        values.TryGetValue(key, out var value) ? value : throw new ArgumentException($"Unknown token '{key}'.", nameof(key));

    /// <summary>A colour token.</summary>
    public Rgba Color(string key) => this[key].Color;

    /// <summary>A number token.</summary>
    public float Number(string key) => this[key].Number;

    /// <summary>A flag token.</summary>
    public bool Flag(string key) => this[key].Flag;

    /// <summary>A choice or text token.</summary>
    public string Text(string key) => this[key].Text ?? string.Empty;

    /// <summary>A name-list token.</summary>
    public IReadOnlyList<string> Names(string key) => this[key].Names ?? [];
}
