using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Xunit;

namespace ArsenalUI.Core.Tests.Tokens;

public class SchemaTests
{
    private static TokenDefinition Color(string key, string hex) =>
        new(key, TokenKind.Color, TokenLayer.Semantic, new LiteralRule(TokenValue.FromColor(Parse(hex))), "test");

    private static Rgba Parse(string hex) => Rgba.TryParse(hex, out var c) ? c : throw new ArgumentException(hex);

    [Fact]
    public void The_shipped_schema_is_valid()
    {
        Assert.NotEmpty(TokenSchema.Default.Definitions);
    }

    [Fact]
    public void The_shipped_defaults_meet_every_contrast_target_on_their_own()
    {
        // The base theme is what every preset builds on; if it warns, every theme warns.
        var resolved = ThemeResolver.Resolve(TokenSchema.Default, []);
        Assert.Empty(resolved.Diagnostics);
    }

    [Fact]
    public void Every_definition_has_a_description_for_the_reference()
    {
        Assert.All(TokenSchema.Default.Definitions, d => Assert.False(string.IsNullOrWhiteSpace(d.Description)));
    }

    [Fact]
    public void A_key_defined_twice_is_refused()
    {
        Assert.Throws<ArgumentException>(() => TokenSchema.Create([Color("a", "#000"), Color("a", "#FFF")], []));
    }

    [Fact]
    public void A_cycle_among_defaults_is_refused()
    {
        var a = new TokenDefinition("a", TokenKind.Color, TokenLayer.Semantic, new ReferenceRule("b"), "test");
        var b = new TokenDefinition("b", TokenKind.Color, TokenLayer.Semantic, new ReferenceRule("a"), "test");
        Assert.Throws<ArgumentException>(() => TokenSchema.Create([a, b], []));
    }

    [Fact]
    public void A_default_referring_to_a_token_of_another_kind_is_refused()
    {
        var n = new TokenDefinition("n", TokenKind.Number, TokenLayer.Primitive, new LiteralRule(TokenValue.FromNumber(1f)), "test");
        var c = new TokenDefinition("c", TokenKind.Color, TokenLayer.Semantic, new ReferenceRule("n"), "test");
        Assert.Throws<ArgumentException>(() => TokenSchema.Create([n, c], []));
    }

    [Fact]
    public void A_contrast_pair_on_a_non_colour_is_refused()
    {
        var n = new TokenDefinition("n", TokenKind.Number, TokenLayer.Primitive, new LiteralRule(TokenValue.FromNumber(1f)), "test");
        Assert.Throws<ArgumentException>(() => TokenSchema.Create([n, Color("c", "#000")], [new ContrastRequirement("n", "c", 3f, 4.5f)]));
    }

    [Fact]
    public void A_number_outside_its_limits_is_not_accepted()
    {
        var d = new TokenDefinition("n", TokenKind.Number, TokenLayer.Primitive, new LiteralRule(TokenValue.FromNumber(1f)), "test") { Min = 0f, Max = 10f };
        Assert.True(d.Accepts(TokenValue.FromNumber(10f)));
        Assert.False(d.Accepts(TokenValue.FromNumber(10.5f)));
        Assert.False(d.Accepts(TokenValue.FromNumber(float.NaN)));
        Assert.False(d.Accepts(TokenValue.FromColor(Rgba.White)));
    }
}
