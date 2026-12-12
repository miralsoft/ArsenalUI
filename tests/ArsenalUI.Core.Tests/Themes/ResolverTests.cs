using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Xunit;
using static ArsenalUI.Core.Tests.Fixtures;

namespace ArsenalUI.Core.Tests.Themes;

public class ResolverTests
{
    [Fact]
    public void Every_schema_token_has_a_value_even_with_no_layers()
    {
        var resolved = ThemeResolver.Resolve(Schema, []);
        Assert.All(Schema.Definitions, d => Assert.Equal(d.Kind, resolved[d.Key].Kind));
    }

    [Fact]
    public void Later_layers_win()
    {
        var resolved = ThemeResolver.Resolve(Schema,
        [
            Layer("a", ("size", new LiteralRule(TokenValue.FromNumber(4f)))),
            Layer("b", ("size", new LiteralRule(TokenValue.FromNumber(9f)))),
        ]);
        Assert.Equal(9f, resolved.Number("size"));
        Assert.Equal(["a", "b"], resolved.AppliedLayers);
    }

    [Fact]
    public void Derived_tokens_follow_a_changed_source()
    {
        var resolved = ThemeResolver.Resolve(Schema, [Layer("plugin", ("accent", Color("#FF8F3F")))]);

        var expected = ColorMath.Mix(Hex("#FF8F3F"), Hex("#101010"), 0.8f);
        Assert.Equal(expected, resolved.Color("accent.soft"));
        Assert.Equal(Hex("#FF8F3F"), resolved.Color("line"));
    }

    [Fact]
    public void An_explicit_value_beats_the_derivation()
    {
        var resolved = ThemeResolver.Resolve(Schema, [Layer("t", ("accent", Color("#FF8F3F")), ("accent.soft", Color("#222222")))]);
        Assert.Equal(Hex("#222222"), resolved.Color("accent.soft"));
    }

    [Fact]
    public void A_reference_takes_the_other_token_s_final_value()
    {
        var resolved = ThemeResolver.Resolve(Schema,
        [
            Layer("a", ("line", new ReferenceRule("text"))),
            Layer("b", ("text", Color("#DDDDDD"))),
        ]);
        Assert.Equal(Hex("#DDDDDD"), resolved.Color("line"));
    }

    [Fact]
    public void A_reference_cycle_falls_back_to_defaults_with_a_warning_and_terminates()
    {
        var resolved = ThemeResolver.Resolve(Schema,
            [Layer("t", ("accent", new ReferenceRule("line")), ("line", new ReferenceRule("accent")))]);

        Assert.Contains(resolved.Diagnostics, d => d.Code == DiagnosticCodes.ReferenceCycle);
        Assert.Equal(Hex("#3EC7B2"), resolved.Color("accent"));
    }

    [Fact]
    public void A_cycle_through_a_schema_default_is_broken_too()
    {
        // accent.soft derives from accent by default, so this points accent at itself.
        var resolved = ThemeResolver.Resolve(Schema, [Layer("t", ("accent", new ReferenceRule("accent.soft")))]);

        Assert.Contains(resolved.Diagnostics, d => d.Code == DiagnosticCodes.ReferenceCycle && d.Key == "accent");
        Assert.Equal(Hex("#3EC7B2"), resolved.Color("accent"));
        Assert.Equal(ColorMath.Mix(Hex("#3EC7B2"), Hex("#101010"), 0.8f), resolved.Color("accent.soft"));
    }

    [Fact]
    public void A_reference_to_a_token_of_another_kind_uses_the_default_with_a_warning()
    {
        var resolved = ThemeResolver.Resolve(Schema, [Layer("t", ("accent", new ReferenceRule("size")))]);
        Assert.Contains(resolved.Diagnostics, d => d.Code == DiagnosticCodes.BadReference);
        Assert.Equal(Hex("#3EC7B2"), resolved.Color("accent"));
    }

    [Fact]
    public void A_layer_that_makes_text_unreadable_is_rejected_whole_and_later_layers_still_apply()
    {
        var resolved = ThemeResolver.Resolve(Schema,
        [
            Layer("bad", ("text", Color("#1A1A1A")), ("size", new LiteralRule(TokenValue.FromNumber(20f)))),
            Layer("good", ("kind", new LiteralRule(TokenValue.FromChoice("round")))),
        ]);

        Assert.Equal(["good"], resolved.AppliedLayers);
        Assert.Equal(Hex("#F0F0F0"), resolved.Color("text"));
        Assert.Equal(8f, resolved.Number("size"));
        Assert.Equal("round", resolved.Text("kind"));
        Assert.Contains(resolved.Diagnostics, d => d.Code == DiagnosticCodes.ContrastRejected && d.Source == "bad");
    }

    [Fact]
    public void Contrast_between_floor_and_target_is_kept_with_a_warning()
    {
        // #707070 on #101010 lies between 3:1 and 4.5:1.
        var ratio = ColorMath.ContrastRatio(Hex("#707070"), Hex("#101010"));
        Assert.InRange(ratio, 3f, 4.5f);

        var resolved = ThemeResolver.Resolve(Schema, [Layer("dim", ("text", Color("#707070")))]);

        Assert.Equal(["dim"], resolved.AppliedLayers);
        Assert.Contains(resolved.Diagnostics, d => d.Code == DiagnosticCodes.ContrastLow && d.Severity == DiagnosticSeverity.Warning);
    }

    [Fact]
    public void Text_on_a_light_accent_turns_dark_without_anyone_choosing_it()
    {
        var resolved = ThemeResolver.Resolve(Schema, [Layer("t", ("accent", Color("#FFE680")))]);
        Assert.True(ColorMath.ContrastRatio(resolved.Color("on.accent"), resolved.Color("accent")) >= 4.5f);
        Assert.True(OkLab.FromRgba(resolved.Color("on.accent")).L < 0.5f);
    }

    [Fact]
    public void Asking_for_a_key_outside_the_schema_is_a_programming_error()
    {
        var resolved = ThemeResolver.Resolve(Schema, []);
        Assert.Throws<ArgumentException>(() => resolved["nope"]);
    }
}
