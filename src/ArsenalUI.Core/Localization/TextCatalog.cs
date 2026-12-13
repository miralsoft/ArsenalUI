using System.Text.Json;

namespace ArsenalUI.Core.Localization;

/// <summary>
/// The library's own words (window buttons, dialogs, picker, editor), per language, from JSON
/// catalogues embedded in the assembly. A key missing in a language falls back to English, and a
/// key missing in English shows the key itself, so a gap is visible rather than empty.
/// </summary>
public sealed class TextCatalog
{
    /// <summary>The languages the library ships texts for.</summary>
    public static IReadOnlyList<string> Languages { get; } = ["en", "de"];

    private readonly Dictionary<string, string> texts;
    private readonly Dictionary<string, string> english;

    private TextCatalog(string language, Dictionary<string, string> texts, Dictionary<string, string> english)
    {
        Language = language;
        this.texts = texts;
        this.english = english;
    }

    /// <summary>The language of this catalogue.</summary>
    public string Language { get; }

    /// <summary>The text for <paramref name="key"/> in this language.</summary>
    public string this[string key] =>
        texts.TryGetValue(key, out var text) ? text : english.TryGetValue(key, out var en) ? en : key;

    /// <summary>Every key the English catalogue defines.</summary>
    public IEnumerable<string> Keys => english.Keys;

    /// <summary>Loads the catalogue for a language; an unknown language gets English.</summary>
    public static TextCatalog Load(string language)
    {
        var english = Read("en") ?? new Dictionary<string, string>(StringComparer.Ordinal);
        var texts = Read(language);
        return texts is null ? new TextCatalog("en", english, english) : new TextCatalog(language, texts, english);
    }

    internal static Dictionary<string, string>? Read(string language)
    {
        using var stream = typeof(TextCatalog).Assembly.GetManifestResourceStream($"ArsenalUI.Core.Catalogs.{language}.json");
        if (stream is null)
        {
            return null;
        }

        var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
        return parsed is null ? null : new Dictionary<string, string>(parsed, StringComparer.Ordinal);
    }
}
