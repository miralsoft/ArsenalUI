using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using Xunit;

namespace ArsenalUI.Core.Tests.Themes;

public class DocumentTests
{
    private static (ThemeDocument? Doc, List<ThemeDiagnostic> Diagnostics) Parse(string json)
    {
        var diagnostics = new List<ThemeDiagnostic>();
        return (ThemeDocument.Parse(json, Fixtures.Schema, diagnostics), diagnostics);
    }

    [Fact]
    public void A_complete_document_reads_every_field()
    {
        var (doc, diagnostics) = Parse("""
            {
              "schemaVersion": 1, "id": "forge", "name": "Schmiede", "version": "1.2.0", "extends": "steel",
              "tokens": { "accent": "#FF8F3F", "size": 12, "kind": "round", "ornaments": ["rivets"], "glint": false, "line": "@text" }
            }
            """);

        Assert.Empty(diagnostics);
        Assert.NotNull(doc);
        Assert.Equal("forge", doc.Id);
        Assert.Equal("Schmiede", doc.Name);
        Assert.Equal("1.2.0", doc.Version);
        Assert.Equal("steel", doc.Extends);
        Assert.Equal(6, doc.Tokens.Count);
        Assert.Equal(new ReferenceRule("text"), doc.Tokens["line"]);
    }

    [Fact]
    public void Comments_and_trailing_commas_are_tolerated_because_people_edit_these_by_hand()
    {
        var (doc, _) = Parse("""
            { // a hand-written theme
              "id": "x", "tokens": { "size": 4, },
            }
            """);
        Assert.NotNull(doc);
    }

    [Fact]
    public void A_missing_parent_means_the_defaults()
    {
        var (doc, _) = Parse("""{ "id": "x" }""");
        Assert.Equal(ThemeDocument.BaseId, doc!.Extends);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[1, 2]")]
    [InlineData("""{ "name": "no id" }""")]
    public void An_unusable_document_returns_null_with_an_error_and_does_not_throw(string json)
    {
        var (doc, diagnostics) = Parse(json);
        Assert.Null(doc);
        Assert.Contains(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void An_unknown_token_is_ignored_with_an_info_so_newer_themes_still_load()
    {
        var (doc, diagnostics) = Parse("""{ "id": "x", "tokens": { "from.the.future": 1, "size": 4 } }""");
        Assert.Single(doc!.Tokens);
        var finding = Assert.Single(diagnostics);
        Assert.Equal(DiagnosticSeverity.Info, finding.Severity);
        Assert.Equal(DiagnosticCodes.UnknownToken, finding.Code);
    }

    [Theory]
    [InlineData("\"accent\": 5")]
    [InlineData("\"accent\": \"teal\"")]
    [InlineData("\"size\": 400")]
    [InlineData("\"size\": \"12\"")]
    [InlineData("\"kind\": \"wavy\"")]
    [InlineData("\"ornaments\": [1]")]
    [InlineData("\"glint\": \"yes\"")]
    public void An_invalid_value_is_dropped_with_a_warning_and_the_rest_kept(string bad)
    {
        var (doc, diagnostics) = Parse($$"""{ "id": "x", "tokens": { {{bad}}, "text": "#EEEEEE" } }""");
        Assert.Single(doc!.Tokens);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.InvalidValue);
    }

    [Fact]
    public void A_newer_schema_warns_but_reads_what_it_knows()
    {
        var (doc, diagnostics) = Parse("""{ "schemaVersion": 99, "id": "x", "tokens": { "size": 4 } }""");
        Assert.Single(doc!.Tokens);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.NewerSchema);
    }

    [Fact]
    public void Export_and_import_give_back_the_same_tokens()
    {
        var original = Fixtures.Doc("""
            { "id": "x", "name": "X", "extends": "y",
              "tokens": { "accent": "#FF8F3F80", "size": 12.5, "kind": "round", "ornaments": ["a", "b"], "glint": false, "line": "@text" } }
            """);

        var again = Fixtures.Doc(original.ToJson());

        Assert.Equal(original.Id, again.Id);
        Assert.Equal(original.Extends, again.Extends);
        Assert.Equal(original.Tokens.Keys.Order(), again.Tokens.Keys.Order());
        foreach (var key in original.Tokens.Keys.Where(k => k != "ornaments"))
        {
            Assert.Equal(original.Tokens[key], again.Tokens[key]);
        }

        var names = ((LiteralRule)again.Tokens["ornaments"]).Value.Names;
        Assert.Equal(["a", "b"], names!);
    }
}
