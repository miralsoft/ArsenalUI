using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Themes;

/// <summary>
/// The preset themes that ship with the library. They are data, embedded as JSON documents and
/// read through the same parser as a theme a plugin or a player writes (UI-02), so a preset can
/// do nothing a theme author could not.
/// </summary>
public static class BuiltinThemes
{
    /// <summary>Schmiede: dark iron and the glow of the forge.</summary>
    public const string Forge = "forge";

    /// <summary>Ätherit: deep violet crystal and light along the facets.</summary>
    public const string Aetherite = "aetherite";

    /// <summary>Blaupause: a technical drawing in white on blue.</summary>
    public const string Blueprint = "blueprint";

    /// <summary>Wappen: gold on dark wine-red, like a coat of arms.</summary>
    public const string Heraldry = "heraldry";

    /// <summary>Arsenal: the owner's own theme, polished steel on gunmetal. A first draft.</summary>
    public const string Arsenal = "arsenal";

    /// <summary>The preset ids in the order a picker shows them.</summary>
    public static IReadOnlyList<string> Ids { get; } = [Forge, Aetherite, Blueprint, Heraldry, Arsenal];

    /// <summary>
    /// Parses every preset against <paramref name="schema"/> and adds it to
    /// <paramref name="registry"/>. Never throws; a preset that cannot be read becomes a diagnostic.
    /// </summary>
    public static void Register(ThemeRegistry registry, TokenSchema schema, ICollection<ThemeDiagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(diagnostics);

        foreach (var id in Ids)
        {
            var json = ReadResource(id);
            if (json is null)
            {
                diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.MissingPreset,
                    $"The preset '{id}' is missing from the assembly.", id));
                continue;
            }

            if (ThemeDocument.Parse(json, schema, diagnostics, $"preset {id}") is { } document)
            {
                registry.Add(document, diagnostics);
            }
        }
    }

    internal static string? ReadResource(string id)
    {
        var assembly = typeof(BuiltinThemes).Assembly;
        using var stream = assembly.GetManifestResourceStream($"ArsenalUI.Core.Presets.{id}.json");
        if (stream is null)
        {
            return null;
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
