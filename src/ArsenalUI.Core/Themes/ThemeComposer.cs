using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Themes;

/// <summary>
/// What the plugin decides about themes. The library offers switching; whether a player may use
/// it, and which themes are on offer, is the plugin's call.
/// </summary>
/// <param name="DefaultThemeId">The theme the plugin is designed for.</param>
public sealed record ThemeOptions(string DefaultThemeId)
{
    /// <summary>The ids a player may choose from; empty means every registered theme.</summary>
    public IReadOnlyList<string> AllowedThemeIds { get; init; } = [];

    /// <summary>Whether a player's choice is honoured at all.</summary>
    public bool AllowPlayerChoice { get; init; }

    /// <summary>The plugin's own adjustments on top of its default theme, usually just the accent.</summary>
    public ThemeDocument? PluginOverride { get; init; }

    /// <summary>True when <paramref name="id"/> is on offer to the player.</summary>
    public bool Allows(string id) =>
        AllowPlayerChoice && (AllowedThemeIds.Count == 0 || AllowedThemeIds.Contains(id, StringComparer.Ordinal));
}

/// <summary>
/// What the player chose. The plugin stores this in its own configuration; the library never
/// writes a file of its own.
/// </summary>
public sealed record ThemeSelection
{
    /// <summary>The chosen theme, or null for the plugin's default.</summary>
    public string? ThemeId { get; init; }

    /// <summary>Keep the plugin's accent when switching to another theme.</summary>
    public bool KeepAccent { get; init; } = true;

    /// <summary>The player's own edits from the theme editor, applied last.</summary>
    public ThemeDocument? PlayerOverride { get; init; }
}

/// <summary>One layer of the resolution chain.</summary>
/// <param name="Source">Where it came from, for diagnostics.</param>
/// <param name="Tokens">What it sets.</param>
public sealed record ThemeLayer(string Source, IReadOnlyDictionary<string, TokenRule> Tokens);

/// <summary>
/// Turns registry, options and selection into the ordered layers the resolver applies:
/// preset chain, then the plugin override, then the player's edits (architecture.md, "Resolution
/// order").
/// </summary>
public static class ThemeComposer
{
    /// <summary>The token keys that make up "the plugin's accent" for <see cref="ThemeSelection.KeepAccent"/>.</summary>
    public static bool IsAccentKey(string key) =>
        string.Equals(key, "accent", StringComparison.Ordinal)
        || key.StartsWith("accent.", StringComparison.Ordinal)
        || string.Equals(key, "on.accent", StringComparison.Ordinal);

    /// <summary>Builds the layers. Never throws; refusals become diagnostics.</summary>
    public static IReadOnlyList<ThemeLayer> Compose(
        ThemeRegistry registry,
        ThemeOptions options,
        ThemeSelection? selection,
        ICollection<ThemeDiagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(diagnostics);

        var themeId = options.DefaultThemeId;
        var requested = selection?.ThemeId;
        if (requested is not null && !string.Equals(requested, themeId, StringComparison.Ordinal))
        {
            if (!options.Allows(requested))
            {
                diagnostics.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.ThemeNotAllowed,
                    $"Theme '{requested}' is not offered by this plugin; its default is used.", requested));
            }
            else if (!registry.TryGet(requested, out _))
            {
                diagnostics.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.UnknownTheme,
                    $"Theme '{requested}' is not registered; the plugin's default is used.", requested));
            }
            else
            {
                themeId = requested;
            }
        }

        var layers = registry.Chain(themeId, diagnostics)
            .Select(d => new ThemeLayer(d.Id, d.Tokens))
            .ToList();

        if (options.PluginOverride is { } pluginOverride)
        {
            var onDefault = string.Equals(themeId, options.DefaultThemeId, StringComparison.Ordinal);
            if (onDefault)
            {
                layers.Add(new ThemeLayer("plugin", pluginOverride.Tokens));
            }
            else if (selection?.KeepAccent ?? true)
            {
                var accentOnly = pluginOverride.Tokens
                    .Where(t => IsAccentKey(t.Key))
                    .ToDictionary(t => t.Key, t => t.Value, StringComparer.Ordinal);
                layers.Add(new ThemeLayer("plugin accent", accentOnly));
            }
        }

        if (options.AllowPlayerChoice && selection?.PlayerOverride is { } playerOverride)
        {
            layers.Add(new ThemeLayer("player", playerOverride.Tokens));
        }

        return layers;
    }
}
