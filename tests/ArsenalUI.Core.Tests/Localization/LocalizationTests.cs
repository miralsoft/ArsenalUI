using ArsenalUI.Core.Localization;
using ArsenalUI.Core.Notes;
using Xunit;

namespace ArsenalUI.Core.Tests.Localization;

public class LocalizationTests
{
    private static readonly string[] Supported = ["en", "de"];
    private static readonly string[] LibraryProjects = ["ArsenalUI", "ArsenalUI.Core", "ArsenalUI.GameUi"];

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
    public void Every_English_key_is_used_somewhere_in_the_library()
    {
        // Blueprint section 6: a declared key that nothing reads is a text nobody sees, and a sign
        // that a feature lost its text without the catalogue noticing. Searched as the quoted key in
        // the library's own sources, so it cannot see a key built from parts at run time.
        var root = AppContext.BaseDirectory;
        while (root is not null && !File.Exists(Path.Combine(root, "ArsenalUI.slnx")))
        {
            root = Path.GetDirectoryName(root);
        }

        Assert.NotNull(root);
        var obj = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";
        var sources = string.Concat(LibraryProjects
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains(obj, StringComparison.Ordinal))
            .Select(File.ReadAllText));

        // A key read as an interpolated family, such as $"language.{code}", counts through its prefix.
        var unused = TextCatalog.Read("en")!.Keys
            .Where(key => !sources.Contains($"\"{key}\"", StringComparison.Ordinal)
                && !(key.LastIndexOf('.') is > 0 and var dot && sources.Contains($"\"{key[..(dot + 1)]}{{", StringComparison.Ordinal)))
            .ToList();
        Assert.True(unused.Count == 0, "Declared but never read: " + string.Join(", ", unused));
    }

    [Fact]
    public void Every_library_text_is_drawn_somewhere()
    {
        // The test above sees a key as used once LibraryText reads it; this one asks whether the
        // property LibraryText reads it into is used by anything outside LibraryText itself.
        var root = AppContext.BaseDirectory;
        while (root is not null && !File.Exists(Path.Combine(root, "ArsenalUI.slnx")))
        {
            root = Path.GetDirectoryName(root);
        }

        Assert.NotNull(root);
        var texts = Path.Combine(root, "src", "ArsenalUI", "Drawing", "LibraryText.cs");
        var obj = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";
        var others = string.Concat(LibraryProjects
            .SelectMany(project => Directory.EnumerateFiles(Path.Combine(root, "src", project), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains(obj, StringComparison.Ordinal) && !string.Equals(path, texts, StringComparison.OrdinalIgnoreCase))
            .Select(File.ReadAllText));

        var unused = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(texts), @"public (?:string|string\[\]|IReadOnlyList<string>) (\w+) \{ get; \}")
            .Select(match => match.Groups[1].Value)
            .Where(name => !System.Text.RegularExpressions.Regex.IsMatch(others, @"\." + name + @"\b"))
            .ToList();
        Assert.True(unused.Count == 0, "Read but never drawn: " + string.Join(", ", unused));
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
