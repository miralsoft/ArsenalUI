using ArsenalUI.Core.Themes;
using Xunit;

namespace ArsenalUI.Core.Tests.Themes;

public class RegistryAndComposerTests
{
    private static ThemeRegistry Registry(params string[] documents)
    {
        var registry = new ThemeRegistry();
        var diagnostics = new List<ThemeDiagnostic>();
        foreach (var json in documents)
        {
            registry.Add(Fixtures.Doc(json), diagnostics);
        }

        return registry;
    }

    private static readonly string Steel = """{ "id": "steel", "tokens": { "size": 4 } }""";
    private static readonly string Forge = """{ "id": "forge", "extends": "steel", "tokens": { "size": 12 } }""";
    private static readonly string Crystal = """{ "id": "crystal", "tokens": { "kind": "round" } }""";

    [Fact]
    public void A_chain_runs_from_the_outermost_ancestor_to_the_theme()
    {
        var chain = Registry(Steel, Forge).Chain("forge", []);
        Assert.Equal(["steel", "forge"], chain.Select(d => d.Id));
    }

    [Fact]
    public void A_missing_parent_ends_the_chain_with_an_error_but_keeps_what_exists()
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var chain = Registry(Forge).Chain("forge", diagnostics);
        Assert.Equal(["forge"], chain.Select(d => d.Id));
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.MissingParent);
    }

    [Fact]
    public void A_cycle_in_extends_ends_the_chain_instead_of_looping()
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var registry = Registry("""{ "id": "a", "extends": "b" }""", """{ "id": "b", "extends": "a" }""");
        var chain = registry.Chain("a", diagnostics);
        Assert.Equal(2, chain.Count);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.ExtendsCycle);
    }

    [Fact]
    public void The_base_id_cannot_be_registered()
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var registry = new ThemeRegistry();
        registry.Add(Fixtures.Doc("""{ "id": "base" }"""), diagnostics);
        Assert.Empty(registry.Ids);
        Assert.Contains(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void Registering_an_id_again_replaces_it_and_says_so()
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var registry = new ThemeRegistry();
        registry.Add(Fixtures.Doc(Steel), diagnostics);
        registry.Add(Fixtures.Doc("""{ "id": "steel", "tokens": { "size": 9 } }"""), diagnostics);
        Assert.Single(registry.Ids);
        Assert.True(registry.TryGet("steel", out var doc));
        Assert.Single(doc.Tokens);
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.DuplicateTheme);
    }

    [Fact]
    public void A_player_choice_the_plugin_does_not_offer_falls_back_to_the_default()
    {
        var diagnostics = new List<ThemeDiagnostic>();
        var options = new ThemeOptions("forge") { AllowPlayerChoice = true, AllowedThemeIds = ["forge"] };
        var layers = ThemeComposer.Compose(Registry(Steel, Forge, Crystal), options, new ThemeSelection { ThemeId = "crystal" }, diagnostics);
        Assert.Equal(["steel", "forge"], layers.Select(l => l.Source));
        Assert.Contains(diagnostics, d => d.Code == DiagnosticCodes.ThemeNotAllowed);
    }

    [Fact]
    public void Without_player_choice_a_stored_selection_is_ignored()
    {
        var options = new ThemeOptions("forge");
        var layers = ThemeComposer.Compose(Registry(Steel, Forge, Crystal), options, new ThemeSelection { ThemeId = "crystal" }, []);
        Assert.Equal(["steel", "forge"], layers.Select(l => l.Source));
    }

    [Fact]
    public void An_offered_choice_replaces_the_preset_and_keeps_only_the_plugin_accent()
    {
        var options = new ThemeOptions("forge")
        {
            AllowPlayerChoice = true,
            PluginOverride = Fixtures.Doc("""{ "id": "plugin", "tokens": { "accent": "#FF0000", "on.accent": "#FFFFFF", "size": 30 } }"""),
        };

        var layers = ThemeComposer.Compose(Registry(Steel, Forge, Crystal), options, new ThemeSelection { ThemeId = "crystal" }, []);

        Assert.Equal(["crystal", "plugin accent"], layers.Select(l => l.Source));
        Assert.Equal(["accent", "on.accent"], layers[1].Tokens.Keys.Order());
    }

    [Fact]
    public void With_keep_accent_off_the_plugin_override_is_left_out_on_another_theme()
    {
        var options = new ThemeOptions("forge")
        {
            AllowPlayerChoice = true,
            PluginOverride = Fixtures.Doc("""{ "id": "plugin", "tokens": { "accent": "#FF0000" } }"""),
        };

        var layers = ThemeComposer.Compose(Registry(Steel, Forge, Crystal), options, new ThemeSelection { ThemeId = "crystal", KeepAccent = false }, []);
        Assert.Equal(["crystal"], layers.Select(l => l.Source));
    }

    [Fact]
    public void On_the_default_theme_the_whole_plugin_override_applies_and_player_edits_come_last()
    {
        var options = new ThemeOptions("forge")
        {
            AllowPlayerChoice = true,
            PluginOverride = Fixtures.Doc("""{ "id": "plugin", "tokens": { "accent": "#FF0000", "size": 30 } }"""),
        };
        var selection = new ThemeSelection { PlayerOverride = Fixtures.Doc("""{ "id": "mine", "tokens": { "size": 2 } }""") };

        var layers = ThemeComposer.Compose(Registry(Steel, Forge), options, selection, []);

        Assert.Equal(["steel", "forge", "plugin", "player"], layers.Select(l => l.Source));
        Assert.Equal(2, layers[2].Tokens.Count);
    }
}
