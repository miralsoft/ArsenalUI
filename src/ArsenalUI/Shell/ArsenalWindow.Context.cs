namespace ArsenalUI;

public abstract partial class ArsenalWindow
{
    private bool contextOpen = true;

    /// <summary>
    /// Whether this window has a context column on its right, for details of what is selected in
    /// the content. Evaluated every frame, so it may depend on the current page.
    /// </summary>
    protected virtual bool HasContextColumn => false;

    /// <summary>
    /// Whether the context column is open. It slides in and out over the theme's transition time,
    /// at once under reduced motion. A plugin that lets the player close it also offers a way to
    /// open it again, for example a title bar button.
    /// </summary>
    public bool ContextOpen
    {
        get => contextOpen;
        set
        {
            if (value == contextOpen)
            {
                return;
            }

            contextOpen = value;
            ContextFrom = ContextShown;
            ContextChange = -1;
            NotifyStateChanged();
        }
    }

    /// <summary>The heading of the context column, or null for none.</summary>
    public string? ContextTitle { get; set; }

    internal bool ContextColumn => HasContextColumn;

    internal float ContextShown { get; set; } = 1f;

    internal float ContextFrom { get; set; } = 1f;

    internal double ContextChange { get; set; } = -1;

    /// <summary>Draws the context column's content below its heading.</summary>
    protected internal virtual void DrawContext(ArFrame ar)
    {
    }
}
