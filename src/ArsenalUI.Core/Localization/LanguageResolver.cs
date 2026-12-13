namespace ArsenalUI.Core.Localization;

/// <summary>
/// Picks the language to show: the player's explicit choice if the plugin supports it, otherwise
/// Dalamud's interface language if supported, otherwise the fallback. "auto" or nothing means
/// follow Dalamud, so a later change in Dalamud is followed and an explicit choice never is
/// overwritten (blueprint section 6).
/// </summary>
public static class LanguageResolver
{
    /// <summary>The setting value that means "follow Dalamud".</summary>
    public const string Automatic = "auto";

    /// <summary>Resolves the language code to use.</summary>
    /// <param name="setting">The player's setting: a code such as "de", or "auto", or null.</param>
    /// <param name="hostLanguage">Dalamud's interface language, for example "de" or "en".</param>
    /// <param name="supported">The codes the plugin has texts for.</param>
    /// <param name="fallback">Used when nothing else fits.</param>
    public static string Resolve(string? setting, string? hostLanguage, IReadOnlyCollection<string> supported, string fallback = "en")
    {
        ArgumentNullException.ThrowIfNull(supported);
        if (!string.IsNullOrWhiteSpace(setting) && !string.Equals(setting, Automatic, StringComparison.OrdinalIgnoreCase)
            && Find(setting, supported) is { } chosen)
        {
            return chosen;
        }

        return Find(hostLanguage, supported) ?? fallback;
    }

    private static string? Find(string? code, IReadOnlyCollection<string> supported)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        // "de-DE" counts as "de".
        var language = code.Split('-', '_')[0];
        foreach (var candidate in supported)
        {
            if (string.Equals(candidate, language, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }
}
