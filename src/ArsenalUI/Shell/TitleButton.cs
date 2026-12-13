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
}

/// <summary>An entry of the navigation rail.</summary>
/// <param name="Label">The text.</param>
/// <param name="Icon">An icon from Dalamud's FontAwesome set, or null for none.</param>
public sealed record NavItem(string Label, FontAwesomeIcon? Icon = null)
{
    /// <summary>A count shown at the right end, for example open entries; null for none.</summary>
    public int? Count { get; set; }
}
