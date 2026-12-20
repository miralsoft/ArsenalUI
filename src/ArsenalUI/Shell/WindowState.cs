namespace ArsenalUI;

/// <summary>
/// What an <see cref="ArsenalWindow"/> remembers between sessions: folded or not, its size, the
/// side column, the page, pin, opacity and click-through. The library stores nothing itself; a
/// plugin keeps this object in its own configuration and saves it when
/// <see cref="ArsenalWindow.StateChanged"/> fires.
/// </summary>
public sealed class WindowState
{
    /// <summary>Whether the window was folded into its compact bar.</summary>
    public bool Compact { get; set; }

    /// <summary>The width of the unfolded window, in pixels; 0 when unknown.</summary>
    public float Width { get; set; }

    /// <summary>The height of the unfolded window, in pixels; 0 when unknown.</summary>
    public float Height { get; set; }

    /// <summary>Whether the context column was open.</summary>
    public bool ContextOpen { get; set; } = true;

    /// <summary>The page of the navigation rail.</summary>
    public int Page { get; set; }

    /// <summary>Whether the window was pinned.</summary>
    public bool Pinned { get; set; }

    /// <summary>The window's opacity, or null for fully opaque.</summary>
    public float? Opacity { get; set; }

    /// <summary>Whether the navigation rail was folded.</summary>
    public bool NavFolded { get; set; }

    /// <summary>Whether the title bar showed only the window's mark, without its title text.</summary>
    public bool TitleTextHidden { get; set; }

    /// <summary>Whether clicks passed through the window.</summary>
    public bool ClickThrough { get; set; }
}
