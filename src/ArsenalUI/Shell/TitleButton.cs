using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>
/// A button a plugin adds to the title bar of an <see cref="ArsenalWindow"/>, for example a
/// settings gear or a notes star. Shown left of Dalamud's own title bar buttons.
/// </summary>
public sealed class TitleButton
{
    /// <summary>Creates a button.</summary>
    /// <param name="icon">The icon, from Dalamud's FontAwesome set.</param>
    /// <param name="tooltip">What it does, shown on hover; also the button's identifier.</param>
    /// <param name="click">Called when it is clicked.</param>
    public TitleButton(FontAwesomeIcon icon, string tooltip, Action click)
    {
        ArgumentNullException.ThrowIfNull(tooltip);
        ArgumentNullException.ThrowIfNull(click);
        Icon = icon;
        Tooltip = tooltip;
        Click = click;
    }

    /// <summary>The icon.</summary>
    public FontAwesomeIcon Icon { get; set; }

    /// <summary>What it does.</summary>
    public string Tooltip { get; set; }

    /// <summary>Called on click.</summary>
    public Action Click { get; set; }

    /// <summary>
    /// Marks the button as having something new, for example unread notes. Shown as a dot in the
    /// house colour and as a filled icon, so it does not rest on colour alone.
    /// </summary>
    public bool Attention { get; set; }

    /// <summary>
    /// Whether the button is also drawn in the compact bar, so the plugin's main switch stays
    /// reachable while the window is folded. Off by default.
    /// </summary>
    public bool ShowWhenCompact { get; set; }
}

/// <summary>An entry of the navigation rail.</summary>
/// <param name="Label">The text.</param>
/// <param name="Icon">An icon from Dalamud's FontAwesome set, or null for none.</param>
public sealed record NavItem(string Label, FontAwesomeIcon? Icon = null)
{
    /// <summary>A count shown at the right end, for example open entries; null for none.</summary>
    public int? Count { get; set; }

    /// <summary>
    /// The group the entry belongs to, shown as a small heading above the first entry of each group,
    /// like a website sidebar; a thin rule while the rail is folded. Null for an entry outside any
    /// group, such as a first overview page. Entries of one group follow each other.
    /// </summary>
    public string? Group { get; init; }

    /// <summary>
    /// What the entry does instead of choosing a page, for example opening a window to report a
    /// problem; the chosen page stays as it is and the entry is never lit. Null for a page entry.
    /// </summary>
    public Action? Action { get; init; }
}

/// <summary>
/// An entry the plugin adds to the window options menu of an <see cref="ArsenalWindow"/>. With
/// <see cref="IsChecked"/> set it is drawn as a switch that shows the state; otherwise as a menu row
/// that runs <see cref="Click"/> and closes the menu.
/// </summary>
public sealed class WindowMenuItem
{
    /// <summary>Creates an entry.</summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="click">Called when it is chosen; for a switch, when it is flipped.</param>
    public WindowMenuItem(string label, Action click)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(click);
        Label = label;
        Click = click;
    }

    /// <summary>The text.</summary>
    public string Label { get; set; }

    /// <summary>Called when it is chosen.</summary>
    public Action Click { get; set; }

    /// <summary>The current state for an on/off entry, read every frame; null for a plain action.</summary>
    public Func<bool>? IsChecked { get; set; }

    /// <summary>An icon for a plain action, from Dalamud's FontAwesome set, or null.</summary>
    public FontAwesomeIcon? Icon { get; set; }
}
