namespace ArsenalUI.Core.Themes;

/// <summary>How serious a diagnostic is.</summary>
public enum DiagnosticSeverity
{
    /// <summary>Worth knowing, nothing went wrong (an unknown token was ignored).</summary>
    Info,

    /// <summary>Something was ignored or falls short of a target (an invalid value, low contrast).</summary>
    Warning,

    /// <summary>A whole document or layer was not used.</summary>
    Error,
}

/// <summary>
/// One finding while reading or resolving a theme. Nothing in the theme pipeline throws on bad
/// input: it records a diagnostic and degrades to the parent's value (S-12). The ImGui layer logs
/// these and the theme editor shows them.
/// </summary>
/// <param name="Severity">How serious.</param>
/// <param name="Code">A stable identifier, for tests and for filtering.</param>
/// <param name="Message">One sentence for a developer or theme author.</param>
/// <param name="Source">The document or layer it concerns.</param>
/// <param name="Key">The token it concerns, if any.</param>
public sealed record ThemeDiagnostic(DiagnosticSeverity Severity, string Code, string Message, string Source, string? Key = null);

/// <summary>The stable diagnostic codes.</summary>
public static class DiagnosticCodes
{
    public const string InvalidJson = "invalid-json";
    public const string MissingId = "missing-id";
    public const string NewerSchema = "newer-schema";
    public const string UnknownToken = "unknown-token";
    public const string InvalidValue = "invalid-value";
    public const string BadReference = "bad-reference";
    public const string ReferenceCycle = "reference-cycle";
    public const string MissingParent = "missing-parent";
    public const string ExtendsCycle = "extends-cycle";
    public const string DuplicateTheme = "duplicate-theme";
    public const string UnknownTheme = "unknown-theme";
    public const string ThemeNotAllowed = "theme-not-allowed";
    public const string ContrastRejected = "contrast-rejected";
    public const string ContrastLow = "contrast-low";
    public const string MissingPreset = "missing-preset";
}
