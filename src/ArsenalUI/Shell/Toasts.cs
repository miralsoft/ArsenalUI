namespace ArsenalUI;

/// <summary>The kinds of toast, each with its own icon and edge.</summary>
public enum ToastKind
{
    /// <summary>Something worked.</summary>
    Success,

    /// <summary>Worth knowing; nothing went wrong.</summary>
    Info,

    /// <summary>Something needs attention.</summary>
    Warning,

    /// <summary>Something failed.</summary>
    Error,
}

/// <summary>A short message shown at the bottom right of an <see cref="ArsenalWindow"/> for a few seconds.</summary>
internal struct Toast
{
    public string Text;
    public ToastKind Kind;
    public float Elapsed;
    public float Seconds;
    public string? ActionLabel;
    public Action? Action;
    public string? Key;
    public bool HasProgress;
    public float Progress;
}

/// <summary>A past toast, kept for the notification history.</summary>
/// <param name="Text">What it said.</param>
/// <param name="Kind">Its kind.</param>
/// <param name="At">When it was shown.</param>
public sealed record Notification(string Text, ToastKind Kind, DateTimeOffset At);
