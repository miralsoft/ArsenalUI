using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Xunit;

namespace ArsenalUI.Core.Tests.Themes;

public class PresetTests
{
    private static (ThemeRegistry Registry, List<ThemeDiagnostic> Diagnostics) Load()
    {
        var registry = new ThemeRegistry();
        var diagnostics = new List<ThemeDiagnostic>();
        BuiltinThemes.Register(registry, TokenSchema.Default, diagnostics);
        return (registry, diagnostics);
    }

    [Fact]
    public void Every_preset_is_embedded_and_reads_without_a_single_diagnostic()
    {
        var (registry, diagnostics) = Load();
        Assert.Empty(diagnostics);
        Assert.All(BuiltinThemes.Ids, id => Assert.True(registry.TryGet(id, out _), id));
    }

    [Theory]
    [InlineData(BuiltinThemes.Forge)]
    [InlineData(BuiltinThemes.Aetherite)]
    [InlineData(BuiltinThemes.Blueprint)]
    [InlineData(BuiltinThemes.Heraldry)]
    [InlineData(BuiltinThemes.Arsenal)]
    public void Every_preset_meets_every_contrast_target(string id)
    {
        var (registry, _) = Load();
        var diagnostics = new List<ThemeDiagnostic>();
        var layers = ThemeComposer.Compose(registry, new ThemeOptions(id), null, diagnostics);
        var resolved = ThemeResolver.Resolve(TokenSchema.Default, layers);

        Assert.Empty(diagnostics);
        Assert.Empty(resolved.Diagnostics);
    }

    [Theory]
    [InlineData(BuiltinThemes.Forge)]
    [InlineData(BuiltinThemes.Aetherite)]
    [InlineData(BuiltinThemes.Blueprint)]
    [InlineData(BuiltinThemes.Heraldry)]
    [InlineData(BuiltinThemes.Arsenal)]
    public void The_switch_marks_stand_out_from_their_knob_in_every_preset(string id)
    {
        // The switch draws its tick in `accent` on a knob in `on.accent`, and its cross in
        // `surface.field` on a knob in `text.muted`. Both marks carry the state where colour
        // cannot, so each must hold the 3:1 a non-text mark needs, in every preset.
        var (registry, _) = Load();
        var resolved = ThemeResolver.Resolve(TokenSchema.Default, ThemeComposer.Compose(registry, new ThemeOptions(id), null, []));

        var tick = ColorMath.ContrastRatio(resolved.Color("accent"), resolved.Color("on.accent"));
        var cross = ColorMath.ContrastRatio(resolved.Color("surface.field"), resolved.Color("text.muted"));

        Assert.True(tick >= 3f, $"tick {tick:0.00}:1");
        Assert.True(cross >= 3f, $"cross {cross:0.00}:1");
    }

    [Fact]
    public void A_style_reads_every_token_it_names_from_the_base_theme()
    {
        var style = ThemeStyle.From(ThemeResolver.Resolve(TokenSchema.Default, []));

        Assert.Equal(ShapeKind.Cut, style.Shape);
        Assert.Equal(34f, style.ButtonHeight);
        Assert.NotNull(style.Glint);
        Assert.False(style.DisplayUpper);
    }

    [Fact]
    public void A_style_has_a_faded_form_for_controls_that_cannot_be_used()
    {
        var style = ThemeStyle.From(ThemeResolver.Resolve(TokenSchema.Default, []));

        Assert.NotNull(style.Disabled);
        Assert.Equal(style.Text & 0x00FFFFFFu, style.Disabled.Text & 0x00FFFFFFu);
        Assert.InRange(style.Disabled.Text >> 24, 0x7Fu, 0x80u);
        Assert.Equal(style.ButtonHeight, style.Disabled.ButtonHeight);
        Assert.Null(style.Disabled.Disabled);
    }

    [Fact]
    public void A_style_carries_what_the_preset_sets()
    {
        var (registry, _) = Load();
        var layers = ThemeComposer.Compose(registry, new ThemeOptions(BuiltinThemes.Forge), null, []);
        var style = ThemeStyle.From(ThemeResolver.Resolve(TokenSchema.Default, layers));

        Assert.True(style.DisplayUpper);
        Assert.Equal(["rivets"], style.CardOrnaments);
        Assert.Equal(0xFF3F8FFFu, style.House.Fill);
    }
}
