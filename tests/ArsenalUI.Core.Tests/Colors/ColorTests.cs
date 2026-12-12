using ArsenalUI.Core.Colors;
using Xunit;

namespace ArsenalUI.Core.Tests.Colors;

public class ColorTests
{
    [Theory]
    [InlineData("#FF8F3F", 255, 143, 63, 255)]
    [InlineData("ff8f3f", 255, 143, 63, 255)]
    [InlineData("#F80", 255, 136, 0, 255)]
    [InlineData("#11223380", 17, 34, 51, 128)]
    [InlineData("  #000000  ", 0, 0, 0, 255)]
    public void Parse_accepts_the_written_forms(string text, int r, int g, int b, int a)
    {
        Assert.True(Rgba.TryParse(text, out var color));
        Assert.Equal(new Rgba(r / 255f, g / 255f, b / 255f, a / 255f), color);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#12")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("red")]
    public void Parse_refuses_anything_else_without_throwing(string? text)
    {
        Assert.False(Rgba.TryParse(text, out _));
    }

    [Theory]
    [InlineData("#3EC7B2")]
    [InlineData("#00000080")]
    public void Hex_round_trips(string hex)
    {
        Assert.True(Rgba.TryParse(hex, out var color));
        Assert.Equal(hex, color.ToHex());
    }

    [Fact]
    public void Abgr_puts_red_in_the_lowest_byte_as_imgui_expects()
    {
        Assert.Equal(0x80332211u, new Rgba(0x11 / 255f, 0x22 / 255f, 0x33 / 255f, 0x80 / 255f).ToAbgr());
    }

    // Reference values from the WCAG 2 definition: black on white is the maximum, 21:1, and
    // #767676 on white is the commonly cited lightest grey that reaches 4.5:1 (4.54:1).
    [Fact]
    public void Contrast_matches_the_wcag_reference_values()
    {
        Assert.Equal(21f, ColorMath.ContrastRatio(Rgba.Black, Rgba.White), 2);
        Assert.Equal(1f, ColorMath.ContrastRatio(Rgba.White, Rgba.White), 3);
        Assert.True(Rgba.TryParse("#767676", out var grey));
        Assert.Equal(4.54f, ColorMath.ContrastRatio(grey, Rgba.White), 2);
    }

    [Fact]
    public void Contrast_is_symmetric()
    {
        var a = new Rgba(0.2f, 0.6f, 0.5f);
        var b = new Rgba(0.9f, 0.85f, 0.7f);
        Assert.Equal(ColorMath.ContrastRatio(a, b), ColorMath.ContrastRatio(b, a), 4);
    }

    [Fact]
    public void A_translucent_foreground_counts_as_what_the_eye_sees()
    {
        var halfWhite = Rgba.White.WithAlpha(0.5f);
        Assert.True(ColorMath.ContrastRatio(halfWhite, Rgba.Black) < ColorMath.ContrastRatio(Rgba.White, Rgba.Black));
    }

    [Fact]
    public void OkLab_round_trips_within_a_rounding_step()
    {
        var color = new Rgba(0.21f, 0.76f, 0.69f);
        var back = OkLab.FromRgba(color).ToRgba();
        Assert.Equal(color.R, back.R, 3);
        Assert.Equal(color.G, back.G, 3);
        Assert.Equal(color.B, back.B, 3);
    }

    [Fact]
    public void Mix_ends_at_its_two_inputs()
    {
        var a = new Rgba(1f, 0.5f, 0.25f);
        var b = new Rgba(0.1f, 0.2f, 0.3f);
        Assert.Equal(a.ToHex(), ColorMath.Mix(a, b, 0f).ToHex());
        Assert.Equal(b.ToHex(), ColorMath.Mix(a, b, 1f).ToHex());
    }

    [Fact]
    public void Lighten_raises_perceived_lightness_and_darken_lowers_it()
    {
        var color = new Rgba(0.21f, 0.76f, 0.69f);
        var l = OkLab.FromRgba(color).L;
        Assert.True(OkLab.FromRgba(ColorMath.Lighten(color, 0.1f)).L > l);
        Assert.True(OkLab.FromRgba(ColorMath.Lighten(color, -0.1f)).L < l);
    }

    [Fact]
    public void Most_readable_picks_dark_text_on_a_light_fill_and_light_text_on_a_dark_one()
    {
        var dark = new Rgba(0.05f, 0.05f, 0.05f);
        Assert.Equal(dark, ColorMath.MostReadable(new Rgba(0.95f, 0.85f, 0.4f), Rgba.White, dark));
        Assert.Equal(Rgba.White, ColorMath.MostReadable(new Rgba(0.1f, 0.1f, 0.3f), Rgba.White, dark));
    }
}
