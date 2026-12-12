using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Tests;

/// <summary>
/// A small schema owned by the tests (T-05): the verdicts below depend on these values, not on
/// whatever the shipped defaults happen to be.
/// </summary>
internal static class Fixtures
{
    public static Rgba Hex(string hex) => Rgba.TryParse(hex, out var c) ? c : throw new ArgumentException(hex);

    public static TokenSchema Schema { get; } = TokenSchema.Create(
        [
            new("surface", TokenKind.Color, TokenLayer.Semantic, new LiteralRule(TokenValue.FromColor(Hex("#101010"))), "surface"),
            new("text", TokenKind.Color, TokenLayer.Semantic, new LiteralRule(TokenValue.FromColor(Hex("#F0F0F0"))), "text"),
            new("accent", TokenKind.Color, TokenLayer.Semantic, new LiteralRule(TokenValue.FromColor(Hex("#3EC7B2"))), "accent"),
            new("accent.soft", TokenKind.Color, TokenLayer.Semantic, new DerivedRule("accent", ColorOperation.Mix, 0.8f, "surface"), "soft"),
            new("on.accent", TokenKind.Color, TokenLayer.Semantic, new DerivedRule("accent", ColorOperation.Readable), "on accent"),
            new("line", TokenKind.Color, TokenLayer.Semantic, new ReferenceRule("accent"), "line"),
            new("size", TokenKind.Number, TokenLayer.Shape, new LiteralRule(TokenValue.FromNumber(8f)), "size") { Min = 0f, Max = 40f },
            new("kind", TokenKind.Choice, TokenLayer.Shape, new LiteralRule(TokenValue.FromChoice("cut")), "kind") { Choices = ["cut", "round"] },
            new("ornaments", TokenKind.Names, TokenLayer.Component, new LiteralRule(TokenValue.FromNames([])), "ornaments"),
            new("glint", TokenKind.Flag, TokenLayer.Effect, new LiteralRule(TokenValue.FromFlag(true)), "glint"),
        ],
        [new ContrastRequirement("text", "surface", 3f, 4.5f)]);

    public static ThemeDocument Doc(string json)
    {
        var diagnostics = new List<ThemeDiagnostic>();
        return ThemeDocument.Parse(json, Schema, diagnostics)
            ?? throw new InvalidOperationException(string.Join("; ", diagnostics.Select(d => d.Message)));
    }

    public static ThemeLayer Layer(string source, params (string Key, TokenRule Rule)[] tokens) =>
        new(source, tokens.ToDictionary(t => t.Key, t => t.Rule, StringComparer.Ordinal));

    public static LiteralRule Color(string hex) => new(TokenValue.FromColor(Hex(hex)));
}
