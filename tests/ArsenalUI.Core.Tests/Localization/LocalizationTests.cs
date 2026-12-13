using ArsenalUI.Core.Localization;
using ArsenalUI.Core.Notes;
using Xunit;

namespace ArsenalUI.Core.Tests.Localization;

public class LocalizationTests
{
    private static readonly string[] Supported = ["en", "de"];

    [Theory]
    [InlineData(null, "de", "de")]
    [InlineData("auto", "de", "de")]
    [InlineData("AUTO", "en", "en")]
    [InlineData("en", "de", "en")]
    [InlineData("de", "en", "de")]
    [InlineData(null, "fr", "en")]
    [InlineData("fr", "de", "de")]
    [InlineData(null, "de-DE", "de")]
    [InlineData(null, null, "en")]
    public void The_explicit_choice_wins_then_Dalamud_then_the_fallback(string? setting, string? host, string expected)
    {
        Assert.Equal(expected, LanguageResolver.Resolve(setting, host, Supported));
    }

    [Fact]
    public void Every_shipped_language_has_every_English_key()
    {
        var english = TextCatalog.Read("en")!;
        foreach (var language in TextCatalog.Languages)
        {
            var texts = TextCatalog.Read(language);
            Assert.NotNull(texts);
            Assert.All(english.Keys, key => Assert.True(texts.ContainsKey(key), $"{language} lacks {key}"));
            Assert.All(texts.Values, text => Assert.False(string.IsNullOrWhiteSpace(text)));
        }
    }

    [Fact]
    public void A_missing_language_falls_back_to_English_and_a_missing_key_shows_itself()
    {
        var catalog = TextCatalog.Load("xx");
        Assert.Equal("en", catalog.Language);
        Assert.Equal("Close", catalog["window.close"]);
        Assert.Equal("no.such.key", catalog["no.such.key"]);
        Assert.Equal("Schließen", TextCatalog.Load("de")["window.close"]);
    }

    [Theory]
    [InlineData("1.2.0", null, true)]
    [InlineData("1.2.0", "1.1.9", true)]
    [InlineData("1.2.0", "1.2.0", false)]
    [InlineData("1.2.0", "2.0.0", false)]
    [InlineData("1.2.0", "garbage", true)]
    [InlineData("garbage", null, false)]
    public void A_version_is_new_when_it_is_above_the_last_one_seen(string version, string? seen, bool expected)
    {
        Assert.Equal(expected, ReleaseNote.IsNewer(version, seen));
    }
}
