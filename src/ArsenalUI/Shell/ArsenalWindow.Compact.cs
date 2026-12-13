using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>Where a window is in folding into its compact bar or unfolding from it.</summary>
internal enum FoldState
{
    None,
    Folding,
    Unfolding,
}

public abstract partial class ArsenalWindow
{
    private const ImGuiWindowFlags CompactFlags = ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoResize;
    private const int MaxToasts = 4;

    private readonly Toast[] toasts = new Toast[MaxToasts];
    private Vector2 expandedSize;
    private bool restoreSize;
    private Dalamud.Interface.Windowing.WindowSizeConstraints? savedConstraints;
    private bool constraintsSuspended;

    /// <summary>
    /// Whether the title bar offers the compact mode: the whole window folds into a small bar with
    /// the title, the window options, a button to unfold it and the close button.
    /// </summary>
    public bool AllowCompact { get; set; } = true;

    /// <summary>Whether the window is folded into its compact bar.</summary>
    public bool IsCompact { get; private set; }

    internal FoldState Fold { get; private set; }

    internal double FoldStart { get; set; } = -1;

    internal Vector2 FoldFrom { get; set; }

    internal Vector2 ExpandedSize => expandedSize;

    internal Span<Toast> Toasts => toasts;

    /// <summary>
    /// Folds the window into its compact bar, or unfolds it to the size it had. The change runs as
    /// a short animation, or at once where Dalamud asks for reduced motion.
    /// </summary>
    public void SetCompact(bool compact)
    {
        if (compact && !IsCompact && Fold == FoldState.None)
        {
            SuspendConstraints();
            Fold = FoldState.Folding;
            FoldStart = -1;
            Flags |= ImGuiWindowFlags.NoResize;
        }
        else if (!compact && IsCompact)
        {
            IsCompact = false;
            Flags &= ~CompactFlags;
            Flags |= ImGuiWindowFlags.NoResize;
            Fold = FoldState.Unfolding;
            FoldStart = -1;
        }
    }

    /// <summary>
    /// Shows a short message at the bottom right of the content for <paramref name="seconds"/>,
    /// with a bar that runs down. At most four at a time; a fifth replaces the oldest.
    /// </summary>
    public void ShowToast(string text, ToastKind kind = ToastKind.Success, float seconds = 4f) => ShowToast(text, kind, seconds, null, null);

    /// <summary>
    /// Shows a toast with an action on its right, for example "Undo". Choosing the action runs it
    /// and closes the toast. The toast waits while the pointer is over it.
    /// </summary>
    public void ShowToast(string text, ToastKind kind, float seconds, string? actionLabel, Action? action)
    {
        ArgumentNullException.ThrowIfNull(text);
        var slot = 0;
        var oldest = -1f;
        for (var i = 0; i < MaxToasts; i++)
        {
            if (toasts[i].Text is null)
            {
                slot = i;
                break;
            }

            if (toasts[i].Elapsed > oldest)
            {
                oldest = toasts[i].Elapsed;
                slot = i;
            }
        }

        toasts[slot] = new Toast { Text = text, Kind = kind, Seconds = MathF.Max(0.5f, seconds), ActionLabel = actionLabel, Action = action };
        Remember(new Notification(text, kind, DateTimeOffset.Now));
    }

    /// <summary>Ends a fold or unfold: the window becomes the compact bar, or a normal window again.</summary>
    internal void FinishFold()
    {
        if (Fold == FoldState.Folding)
        {
            IsCompact = true;
            Flags |= CompactFlags;
        }
        else if (Fold == FoldState.Unfolding)
        {
            Flags &= ~ImGuiWindowFlags.NoResize;
            ResumeConstraints();
            restoreSize = expandedSize.X > 0f;
        }

        Fold = FoldState.None;
        FoldStart = -1;
        NotifyStateChanged();
    }

    /// <summary>
    /// Lifts the window's minimum size while it is folded or folding. Otherwise ImGui keeps the
    /// window at its minimum size behind the small bar, and that invisible area still takes the
    /// player's clicks away from the game and can be dragged.
    /// </summary>
    internal void SuspendConstraints()
    {
        if (constraintsSuspended)
        {
            return;
        }

        savedConstraints = SizeConstraints;
        SizeConstraints = null;
        constraintsSuspended = true;
    }

    private void ResumeConstraints()
    {
        if (!constraintsSuspended)
        {
            return;
        }

        SizeConstraints = savedConstraints;
        constraintsSuspended = false;
    }

    /// <summary>Called by the shell while the window is expanded: remembers its size, restores it after unfolding.</summary>
    internal void TrackExpandedSize()
    {
        if (restoreSize)
        {
            ImGui.SetWindowSize(expandedSize);
            restoreSize = false;
            return;
        }

        expandedSize = ImGui.GetWindowSize();
        ReportSizeWhenSettled();
    }
}
