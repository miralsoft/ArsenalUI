using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using ArsenalUI.Core.Typography;
using Xunit;

namespace ArsenalUI.Core.Tests.Themes;

public class FontTests
{
    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ArsenalUI.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }

    [Fact]
    public void Every_embedded_face_has_its_file_and_its_licence_in_the_library()
    {
        var fonts = Path.Combine(RepositoryRoot(), "src", "ArsenalUI", "Fonts");
        foreach (var face in FontFaces.All.Where(f => f.Source == FontSource.Embedded))
        {
            Assert.True(File.Exists(Path.Combine(fonts, face.File!)), face.File);
            var family = face.File!.Split('-', '.')[0];
            Assert.True(File.Exists(Path.Combine(fonts, "licences", $"{family}-OFL.txt")), $"licence of {family}");
        }
    }

    [Fact]
    public void Ids_are_unique_unknown_ids_read_as_Dalamuds_font_and_game_faces_name_a_family()
    {
        Assert.Equal(FontFaces.Ids.Length, FontFaces.Ids.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(FontFaces.Default, FontFaces.Find("comic-sans").Id);
        Assert.All(FontFaces.All.Where(f => f.Source == FontSource.Game), f => Assert.False(string.IsNullOrEmpty(f.GameFamily)));
    }

    [Fact]
    public void The_font_tokens_accept_only_known_faces()
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var document = ThemeDocument.Parse("""{ "id": "x", "tokens": { "font.display": "comic-sans", "font.body": "inter" } }""", TokenSchema.Default, diagnostics);
        Assert.NotNull(document);
        Assert.Single(diagnostics, d => d.Code == DiagnosticCodes.InvalidValue && d.Key == "font.display");
        Assert.True(document.Tokens.ContainsKey("font.body"));
    }

    [Theory]
    [InlineData(BuiltinThemes.Forge, "rajdhani")]
    [InlineData(BuiltinThemes.Arsenal, "oxanium")]
    [InlineData(BuiltinThemes.Heraldry, "cinzel")]
    public void Presets_name_their_display_face(string id, string face)
    {
        var registry = new ThemeRegistry();
        BuiltinThemes.Register(registry, TokenSchema.Default, []);
        var style = ThemeStyle.From(ThemeResolver.Resolve(TokenSchema.Default, ThemeComposer.Compose(registry, new ThemeOptions(id), null, [])));
        Assert.Equal(face, style.FontDisplay);
    }
}
