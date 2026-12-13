using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Xunit;

namespace ArsenalUI.Core.Tests.Themes;

public class ThemeEditTests
{
    [Fact]
    public void Changes_are_checked_against_the_schema()
    {
        var edit = new ThemeEdit(TokenSchema.Default);
        Assert.True(edit.Set("accent", TokenValue.FromColor(Rgba.White)));
        Assert.False(edit.Set("no.such.token", TokenValue.FromNumber(1f)));
        Assert.False(edit.Set("accent", TokenValue.FromNumber(1f)));
        Assert.False(edit.Set("button.height", TokenValue.FromNumber(500f)));
        Assert.False(edit.Set("shape.kind", TokenValue.FromChoice("hexagon")));
        Assert.Equal(1, edit.Count);
        Assert.True(edit.IsChanged("accent"));
    }

    [Fact]
    public void A_document_round_trips_through_JSON_and_back_into_an_edit()
    {
        var edit = new ThemeEdit(TokenSchema.Default);
        edit.Set("shape.kind", TokenValue.FromChoice("round"));
        edit.Set("card.ornaments", TokenValue.FromNames(["crest"]));
        var json = edit.ToDocument("mine", "Mine", BuiltinThemes.Forge).ToJson();

        var diagnostics = new List<ThemeDiagnostic>();
        var parsed = ThemeDocument.Parse(json, TokenSchema.Default, diagnostics);
        Assert.Empty(diagnostics);
        Assert.Equal(BuiltinThemes.Forge, parsed!.Extends);

        var again = new ThemeEdit(TokenSchema.Default);
        Assert.Equal(2, again.Import(parsed));
        // Names are lists, compared by what they hold rather than by reference.
        Assert.Equal(
            edit.Changes.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key}={c.Value}"),
            again.Changes.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key}={c.Value}"));
    }

    [Fact]
    public void Starting_from_an_override_keeps_only_known_tokens_and_reset_takes_changes_back()
    {
        var start = new Dictionary<string, TokenRule>(StringComparer.Ordinal)
        {
            ["accent"] = new LiteralRule(TokenValue.FromColor(Rgba.Black)),
            ["gone.token"] = new LiteralRule(TokenValue.FromNumber(1f)),
        };
        var edit = new ThemeEdit(TokenSchema.Default, start);
        Assert.Equal(1, edit.Count);
        Assert.True(edit.Reset("accent"));
        Assert.False(edit.Reset("accent"));
        edit.Set("glint.enabled", TokenValue.FromFlag(false));
        edit.ResetAll();
        Assert.Equal(0, edit.Count);
    }
}
