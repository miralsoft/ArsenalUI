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
    public double Start;
    public float Seconds;
}
