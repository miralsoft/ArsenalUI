using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public abstract partial class ArsenalWindow
{
    private const ImGuiWindowFlags ClickThroughFlags = ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoFocusOnAppearing;

    private int page;
    private bool clickThrough;
    private bool navFolded;
    private Vector2 reportedSize;
    private bool settleDirty;

    /// <summary>
    /// Raised when something the player changed should be saved: folding, the side column, the
    /// page, pin, opacity, click-through, and the size once a resize has ended.
    /// </summary>
    public event EventHandler? StateChanged;

    /// <summary>
    /// The chosen entry of the navigation rail, or -1 for a page without an entry, for example a log
    /// reached from the title bar: then no entry is lit and the rail stays where it is scrolled.
    /// </summary>
    public int Page
    {
        get => page;
        set
        {
            if (value != page)
            {
                page = value;
                PageSwitchStart = -1;
                NotifyStateChanged();
            }
        }
    }

    /// <summary>Whether the navigation rail is folded to a strip of icons; the player toggles it at the rail's foot.</summary>
    // How far the navigation rail is scrolled, in pixels, and the page it last scrolled to.
    internal float NavScroll { get; set; }

    internal int NavScrolledTo { get; set; } = -1;

    public bool NavFolded
    {
        get => navFolded;
        set
        {
            if (value != navFolded)
            {
                navFolded = value;
                NotifyStateChanged();
            }
        }
    }

    /// <summary>
    /// Whether the title bar shows the window's title text; off, only its mark (the plugin's
    /// icon or the diamond) stands there, in the full bar, the folded bar and the compact bar.
    /// The title stays the window's name for Dalamud. Part of <see cref="WindowState"/>.
    /// </summary>
    public bool ShowTitleText
    {
        get => showTitleText;
        set
        {
            if (value != showTitleText)
            {
                showTitleText = value;
                NotifyStateChanged();
            }
        }
    }

    private bool showTitleText = true;

    /// <summary>
    /// Whether clicks pass through the window to the game. Offered in the window options where
    /// <c>AllowClickthrough</c> is set. While it is on, a small handle stays
    /// clickable on the title bar, so the player always has a way back.
    /// </summary>
    public bool ClickThrough
    {
        get => clickThrough;
        set
        {
            if (value == clickThrough)
            {
                return;
            }

            clickThrough = value;
            if (value)
            {
                Flags |= ClickThroughFlags;
            }
            else
            {
                Flags &= ~ClickThroughFlags;
            }

            NotifyStateChanged();
        }
    }

    /// <summary>The state to save in the plugin's configuration.</summary>
    public WindowState CaptureState() => new()
    {
        Compact = IsCompact || Fold == FoldState.Folding,
        Width = expandedSize.X,
        Height = expandedSize.Y,
        ContextOpen = ContextOpen,
        Page = Page,
        Pinned = IsPinned,
        Opacity = BgAlpha,
        ClickThrough = ClickThrough,
        NavFolded = NavFolded,
        TitleTextHidden = !ShowTitleText,
    };

    /// <summary>Restores a saved state, without animation. Call it once, before the window is first drawn.</summary>
    public void RestoreState(WindowState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        page = Math.Max(0, state.Page);
        navFolded = state.NavFolded;
        showTitleText = !state.TitleTextHidden;
        ContextOpen = state.ContextOpen;
        ContextShown = ContextFrom = state.ContextOpen ? 1f : 0f;
        IsPinned = state.Pinned;
        BgAlpha = state.Opacity is { } opacity ? Math.Clamp(opacity, 0.2f, 1f) : null;
        ClickThrough = state.ClickThrough;
        if (state.Width > 0f && state.Height > 0f)
        {
            expandedSize = new Vector2(state.Width, state.Height);
            reportedSize = expandedSize;
            Size = expandedSize;
            SizeCondition = ImGuiCond.FirstUseEver;
        }

        if (state.Compact)
        {
            SuspendConstraints();
            IsCompact = true;
            Flags |= CompactFlags;
        }
    }

    /// <summary>When the page last changed: -2 for never, -1 for "at the next draw", else the time.</summary>
    internal double PageSwitchStart { get; set; } = -2;

    /// <summary>Raises <see cref="StateChanged"/>; a plugin calls it for settings of its own that it saves alongside the window.</summary>
    public void NotifyStateChanged() => StateChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Marks a change made by dragging, reported once the mouse is let go.</summary>
    internal void NotifyWhenSettled() => settleDirty = true;

    /// <summary>Reports a new size once the player has let go of the mouse, not on every frame of a drag.</summary>
    internal void ReportSizeWhenSettled()
    {
        if ((expandedSize != reportedSize || settleDirty) && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            reportedSize = expandedSize;
            settleDirty = false;
            NotifyStateChanged();
        }
    }
}
