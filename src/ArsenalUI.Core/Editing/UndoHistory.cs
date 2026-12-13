namespace ArsenalUI.Core.Editing;

/// <summary>
/// An undo and redo history of states with a name each: record a state after every change, step
/// back and forward. Bounded, so a long session does not grow it without end. Pure, so it is
/// tested without drawing.
/// </summary>
/// <typeparam name="T">The state, best an immutable value or record.</typeparam>
public sealed class UndoHistory<T>
{
    private readonly List<(string Label, T State)> entries = [];
    private readonly int capacity;
    private int position = -1;

    /// <summary>Starts a history with the first state.</summary>
    public UndoHistory(T initial, string label = "Start", int capacity = 100)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 2);
        this.capacity = capacity;
        Record(label, initial);
    }

    /// <summary>The current state.</summary>
    public T Current => entries[position].State;

    /// <summary>Whether there is a state to go back to.</summary>
    public bool CanUndo => position > 0;

    /// <summary>Whether there is a state to go forward to.</summary>
    public bool CanRedo => position < entries.Count - 1;

    /// <summary>Every recorded step, oldest first.</summary>
    public IReadOnlyList<(string Label, T State)> Entries => entries;

    /// <summary>The index of the current step in <see cref="Entries"/>.</summary>
    public int Position => position;

    /// <summary>Records a new state after a change; anything that was undone is dropped.</summary>
    public void Record(string label, T state)
    {
        ArgumentNullException.ThrowIfNull(label);
        if (position < entries.Count - 1)
        {
            entries.RemoveRange(position + 1, entries.Count - position - 1);
        }

        entries.Add((label, state));
        if (entries.Count > capacity)
        {
            entries.RemoveAt(0);
        }

        position = entries.Count - 1;
    }

    /// <summary>Goes one step back and returns the state there; stays put at the start.</summary>
    public T Undo()
    {
        if (CanUndo)
        {
            position--;
        }

        return Current;
    }

    /// <summary>Goes one step forward and returns the state there; stays put at the end.</summary>
    public T Redo()
    {
        if (CanRedo)
        {
            position++;
        }

        return Current;
    }

    /// <summary>Jumps to a step of the history.</summary>
    public T JumpTo(int index)
    {
        position = Math.Clamp(index, 0, entries.Count - 1);
        return Current;
    }
}
