namespace ArsenalUI.Core.Text;

/// <summary>How serious a log line is.</summary>
public enum LogLevel
{
    /// <summary>Detail for finding faults.</summary>
    Debug,

    /// <summary>Something happened.</summary>
    Info,

    /// <summary>Something may be wrong.</summary>
    Warning,

    /// <summary>Something failed.</summary>
    Error,
}

/// <summary>A line of a log.</summary>
/// <param name="At">When it was written.</param>
/// <param name="Level">How serious it is.</param>
/// <param name="Text">What it says.</param>
public readonly record struct LogEntry(DateTimeOffset At, LogLevel Level, string Text);

/// <summary>
/// The last lines of a log in a ring: adding past the capacity drops the oldest, so a plugin can
/// log for hours without the buffer growing. Lines are read oldest first. Not thread-safe: add from
/// the framework thread, or lock around it.
/// </summary>
public sealed class LogBuffer
{
    private readonly LogEntry[] entries;
    private int start;

    /// <summary>A buffer for <paramref name="capacity"/> lines.</summary>
    public LogBuffer(int capacity = 500)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        entries = new LogEntry[capacity];
    }

    /// <summary>How many lines it holds.</summary>
    public int Count { get; private set; }

    /// <summary>How many lines it can hold.</summary>
    public int Capacity => entries.Length;

    /// <summary>Goes up with every change, so a view knows when to look again.</summary>
    public long Version { get; private set; }

    /// <summary>The line at <paramref name="index"/>, 0 the oldest.</summary>
    public LogEntry this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);
            return entries[(start + index) % entries.Length];
        }
    }

    /// <summary>Adds a line now.</summary>
    public void Add(LogLevel level, string text) => Add(new LogEntry(DateTimeOffset.Now, level, text ?? string.Empty));

    /// <summary>Adds a line; the oldest goes when the buffer is full.</summary>
    public void Add(LogEntry entry)
    {
        if (Count < entries.Length)
        {
            entries[(start + Count) % entries.Length] = entry;
            Count++;
        }
        else
        {
            entries[start] = entry;
            start = (start + 1) % entries.Length;
        }

        Version++;
    }

    /// <summary>Removes every line.</summary>
    public void Clear()
    {
        Array.Clear(entries);
        start = 0;
        Count = 0;
        Version++;
    }
}
