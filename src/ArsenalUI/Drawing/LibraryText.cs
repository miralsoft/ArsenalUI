using System.Globalization;
using ArsenalUI.Core.Localization;

namespace ArsenalUI.Drawing;

/// <summary>
/// The library's words in the current language, read once from the catalogue when the language
/// changes, so the draw path never looks a text up by key (UI-05).
/// </summary>
internal sealed class LibraryText
{
    public LibraryText(TextCatalog catalog, string hostLanguage)
    {
        Catalog = catalog;
        Close = catalog["window.close"];
        Options = catalog["window.options"];
        Pin = catalog["window.pin"];
        Opacity = catalog["window.opacity"];
        ClickThrough = catalog["window.clickThrough"];
        ClickThroughHint = catalog["window.clickThroughHint"];
        ClickThroughOff = catalog["window.clickThroughOff"];
        Compact = catalog["window.compact"];
        Expand = catalog["window.expand"];
        CloseContext = catalog["window.closeContext"];
        Cancel = catalog["dialog.cancel"];
        ClearFilters = catalog["filters.clear"];
        New = catalog["badge.new"];
        WhatsNewEmpty = catalog["whatsNew.empty"];
        LauncherHide = catalog["launcher.hide"];
        LauncherAnchor = catalog["launcher.anchor"];
        LauncherFree = catalog["launcher.free"];
        LauncherReset = catalog["launcher.reset"];
        LauncherHidden = catalog["launcher.hidden"];

        var hostName = catalog.Keys.Contains($"language.{hostLanguage}") ? catalog[$"language.{hostLanguage}"] : hostLanguage;
        LanguageChoices =
        [
            string.Format(CultureInfo.CurrentCulture, catalog["language.automatic"], hostName),
            .. TextCatalog.Languages.Select(code => catalog[$"language.{code}"]),
        ];
    }

    public TextCatalog Catalog { get; }

    public string Close { get; }

    public string Options { get; }

    public string Pin { get; }

    public string Opacity { get; }

    public string ClickThrough { get; }

    public string ClickThroughHint { get; }

    public string ClickThroughOff { get; }

    public string Compact { get; }

    public string Expand { get; }

    public string CloseContext { get; }

    public string Cancel { get; }

    public string ClearFilters { get; }

    public string New { get; }

    public string WhatsNewEmpty { get; }

    public string LauncherHide { get; }

    public string LauncherAnchor { get; }

    public string LauncherFree { get; }

    public string LauncherReset { get; }

    public string LauncherHidden { get; }

    /// <summary>"Follow Dalamud (…)", then one entry per shipped language, in the order of <see cref="TextCatalog.Languages"/>.</summary>
    public string[] LanguageChoices { get; }
}
