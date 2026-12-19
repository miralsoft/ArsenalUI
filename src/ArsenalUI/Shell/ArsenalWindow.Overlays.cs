namespace ArsenalUI;

/// <summary>A step of a guided tour.</summary>
/// <param name="Target">The id given to <c>ar.TourTarget</c> after the element the step points at.</param>
/// <param name="Title">The step's heading.</param>
/// <param name="Text">One or two sentences.</param>
public sealed record TourStep(string Target, string Title, string Text);

public abstract partial class ArsenalWindow
{
    private const int MaxNotifications = 30;

    private readonly List<Notification> notifications = [];
    private Action<ArFrame>? drawer;

    /// <summary>
    /// Whether the title bar has a bell that opens the history of this window's toasts, with a dot
    /// while there are ones the player has not looked at.
    /// </summary>
    public bool ShowNotificationCenter { get; set; }

    /// <summary>The last toasts, newest first, at most thirty.</summary>
    public IReadOnlyList<Notification> Notifications => notifications;

    /// <summary>How many notifications came since the player last opened the history.</summary>
    public int UnreadNotifications { get; internal set; }

    /// <summary>Clears the notification history.</summary>
    /// <summary>
    /// Shows a strip across the top of the content, for example maintenance, a new version or a
    /// server problem; it stays until <see cref="HideBanner"/> or, when dismissible, the player
    /// closes it. One at a time: a new banner replaces the old.
    /// </summary>
    public void ShowBanner(string text, ToastKind kind = ToastKind.Info, string? actionLabel = null, Action? action = null, bool dismissible = true)
    {
        ArgumentNullException.ThrowIfNull(text);
        Banner = new BannerState(text, kind, actionLabel, action, dismissible);
    }

    /// <summary>Takes the banner away.</summary>
    public void HideBanner() => Banner = null;

    internal BannerState? Banner { get; private set; }

    public void ClearNotifications()
    {
        notifications.Clear();
        UnreadNotifications = 0;
    }

    /// <summary>
    /// Opens a drawer: a panel that slides in from the right over the content, the content dimmed
    /// behind it. A click on the dimmed content, Escape or its close button closes it.
    /// </summary>
    /// <param name="title">The drawer's heading.</param>
    /// <param name="draw">Draws the drawer's content.</param>
    public void OpenDrawer(string title, Action<ArFrame> draw)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(draw);
        DrawerTitle = title;
        drawer = draw;
        DrawerOpen = true;
        DrawerChange = -1;
    }

    /// <summary>Closes the drawer.</summary>
    public void CloseDrawer()
    {
        if (DrawerOpen)
        {
            DrawerOpen = false;
            DrawerChange = -1;
        }
    }

    /// <summary>Starts a guided tour over elements marked with <c>ar.TourTarget</c>.</summary>
    public void StartTour(IReadOnlyList<TourStep> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        Tour = steps.Count > 0 ? steps : null;
        TourIndex = 0;
    }

    /// <summary>
    /// Shows the action bar for a multiple selection at the bottom of the content for this frame:
    /// how many are selected, the actions, and a cross that clears the selection. Call it while
    /// drawing the content whenever something is selected; it slides away once it is not called.
    /// </summary>
    public void ShowBulkBar(int count, IReadOnlyList<PaletteCommand> actions, Action clear)
    {
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(clear);
        BulkRequested = count > 0;
        if (count > 0)
        {
            BulkCount = count;
            BulkActions = actions;
            BulkClear = clear;
        }
    }

    /// <summary>A confetti burst over the window, for a milestone. Nothing happens under reduced motion.</summary>
    public void Celebrate() => CelebrateRequested = true;

    /// <summary>Whether a guided tour is running.</summary>
    public bool TourRunning => Tour is not null;

    internal Action<ArFrame>? Drawer => drawer;

    internal bool BulkRequested { get; set; }

    internal bool CelebrateRequested { get; set; }

    internal double CelebrateStart { get; set; } = -1;

    internal int BulkCount { get; private set; }

    internal IReadOnlyList<PaletteCommand>? BulkActions { get; private set; }

    internal Action? BulkClear { get; private set; }

    internal string DrawerTitle { get; private set; } = string.Empty;

    internal bool DrawerOpen { get; private set; }

    internal float DrawerShown { get; set; }

    internal double DrawerChange { get; set; } = -1;

    internal IReadOnlyList<TourStep>? Tour { get; set; }

    internal int TourIndex { get; set; }

    /// <summary>The height the tour's card needed when drawn last; its card grows to its content.</summary>
    internal float TourCardHeight { get; set; }

    /// <summary>Ends a running tour when the window closes, so it does not wait there on reopening.</summary>
    /// <remarks>Call the base when overriding.</remarks>
    public override void OnClose()
    {
        Tour = null;
        base.OnClose();
    }

    internal Dictionary<string, (System.Numerics.Vector2 Min, System.Numerics.Vector2 Max)> TourTargets { get; } = new(StringComparer.Ordinal);

    internal void ForgetDrawer()
    {
        if (!DrawerOpen && DrawerShown <= 0f)
        {
            drawer = null;
        }
    }

    private void Remember(Notification notification)
    {
        notifications.Insert(0, notification);
        if (notifications.Count > MaxNotifications)
        {
            notifications.RemoveAt(notifications.Count - 1);
        }

        UnreadNotifications++;
    }
}

/// <summary>The banner of a window.</summary>
internal sealed record BannerState(string Text, ToastKind Kind, string? ActionLabel, Action? Action, bool Dismissible);
