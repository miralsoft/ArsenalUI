using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A command of the window's command palette.</summary>
/// <param name="Title">What it does, as the player would search for it.</param>
/// <param name="Run">What runs when it is chosen.</param>
/// <param name="Icon">An icon, or null.</param>
/// <param name="Hint">A short second line, or null.</param>
public sealed record PaletteCommand(string Title, Action Run, FontAwesomeIcon? Icon = null, string? Hint = null)
{
    /// <summary>A shortcut that runs the command while the window has focus, shown in the palette; null for none.</summary>
    public Hotkey? Shortcut { get; init; }

    /// <summary>The width of the shortcut as drawn last time, so it can be set flush right.</summary>
    internal float ShortcutWidth { get; set; }
}

public abstract partial class ArsenalWindow
{
    /// <summary>
    /// The commands of the command palette: the search button in the title bar opens a search over
    /// them (no key does: in the game Ctrl+K belongs to the game); Enter runs the best match. Empty for a window without a palette.
    /// </summary>
    public IList<PaletteCommand> Commands { get; } = new List<PaletteCommand>();

    internal bool PaletteRequested { get; set; }

    /// <summary>Shows or hides the list of this window's keyboard shortcuts; the ? key does the same.</summary>
    public void ToggleShortcuts() => ShortcutsOpen = !ShortcutsOpen;

    internal bool ShortcutsOpen { get; set; }

    internal string PaletteQuery { get; set; } = string.Empty;

    internal int PaletteSelected { get; set; }

    internal bool PaletteFocus { get; set; }

    /// <summary>Opens the command palette, as the search button in the title bar does.</summary>
    public void OpenPalette() => PaletteRequested = true;
}
