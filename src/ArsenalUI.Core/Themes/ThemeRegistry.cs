namespace ArsenalUI.Core.Themes;

/// <summary>
/// The themes a plugin knows: the library's presets plus whatever the plugin registers. One
/// instance per host object, never static (UI-01).
/// </summary>
public sealed class ThemeRegistry
{
    private readonly Dictionary<string, ThemeDocument> themes = new(StringComparer.Ordinal);
    private readonly List<string> order = [];

    /// <summary>The registered ids in registration order.</summary>
    public IReadOnlyList<string> Ids => order;

    /// <summary>
    /// Adds a theme. Registering an id again replaces the earlier document, which is how a plugin
    /// ships an adjusted copy of a preset; the replacement is reported so it is never silent.
    /// The reserved base id cannot be registered.
    /// </summary>
    public void Add(ThemeDocument document, ICollection<ThemeDiagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(diagnostics);

        if (string.Equals(document.Id, ThemeDocument.BaseId, StringComparison.Ordinal))
        {
            diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.DuplicateTheme,
                $"'{ThemeDocument.BaseId}' is reserved for the schema defaults and cannot be registered.", document.Id));
            return;
        }

        if (themes.ContainsKey(document.Id))
        {
            diagnostics.Add(new(DiagnosticSeverity.Info, DiagnosticCodes.DuplicateTheme,
                $"Theme '{document.Id}' was registered again; the later document replaces the earlier.", document.Id));
        }
        else
        {
            order.Add(document.Id);
        }

        themes[document.Id] = document;
    }

    /// <summary>Looks up a theme by id.</summary>
    public bool TryGet(string id, out ThemeDocument document) => themes.TryGetValue(id, out document!);

    /// <summary>
    /// The chain from the outermost ancestor down to <paramref name="id"/>, base excluded. A missing
    /// parent or a cycle ends the chain where it breaks, with a diagnostic, so the theme still
    /// resolves on whatever part of its ancestry exists.
    /// </summary>
    public IReadOnlyList<ThemeDocument> Chain(string id, ICollection<ThemeDiagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);

        var chain = new List<ThemeDocument>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var current = id;

        while (!string.Equals(current, ThemeDocument.BaseId, StringComparison.Ordinal))
        {
            if (!seen.Add(current))
            {
                diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.ExtendsCycle,
                    $"'{current}' extends itself through its ancestors; the chain stops there.", id));
                break;
            }

            if (!themes.TryGetValue(current, out var document))
            {
                diagnostics.Add(new(DiagnosticSeverity.Error,
                    chain.Count == 0 ? DiagnosticCodes.UnknownTheme : DiagnosticCodes.MissingParent,
                    $"Theme '{current}' is not registered.", id));
                break;
            }

            chain.Add(document);
            current = document.Extends;
        }

        chain.Reverse();
        return chain;
    }
}
