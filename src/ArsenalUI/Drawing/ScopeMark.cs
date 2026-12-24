using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// Where a scope of the library was opened: its window and the ImGui table around it. A scope closed
/// by an exception finds the windows still open that were begun inside it; popping its item width or
/// its group there would pop another window's stack, and ImGui reads past an empty one, which ends
/// the game. So every scope returns to its own window first.
/// </summary>
internal readonly unsafe struct ScopeMark : IEquatable<ScopeMark>
{
    private readonly uint window;
    private readonly nint table;

    private ScopeMark(uint window, nint table)
    {
        this.window = window;
        this.table = table;
    }

    internal static ScopeMark Here() => new(CurrentWindow.Id(), (nint)ImGui.GetCurrentContext().CurrentTable.Handle);

    /// <summary>
    /// Ends what was begun inside the scope and is still open: windows, popups, tooltips, children
    /// and ImGui tables. False when the scope's own window has ended already, so that nothing of it
    /// is left to pop.
    /// </summary>
    internal bool Return()
    {
        if (Equals(Here()))
        {
            return true;
        }

        if (!StackHolds(window))
        {
            return false;
        }

        CloseWindowsAbove(window);
        var context = ImGui.GetCurrentContext();
        for (var guard = 0; guard < 32 && context.CurrentTable.Handle != null && (nint)context.CurrentTable.Handle != table; guard++)
        {
            ImGui.EndTable();
        }

        return CurrentWindow.Id() == window;
    }

    /// <summary>Whether the window is one of those begun and not ended.</summary>
    private static bool StackHolds(uint window)
    {
        var stack = ImGui.GetCurrentContext().CurrentWindowStack;
        for (var i = 0; i < stack.Size; i++)
        {
            var entry = stack[i].Window;
            if (entry != null && entry->ID == window)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Ends every window begun after <paramref name="window"/>, each with what it left open.</summary>
    internal static void CloseWindowsAbove(uint window)
    {
        if (!StackHolds(window))
        {
            return;
        }

        for (var guard = 0; guard < 64; guard++)
        {
            var current = CurrentWindow.Read();
            var id = current.ID;
            if (id == window)
            {
                return;
            }

            // Ends the window's tables as well, and with a scrolling table the window itself.
            ImGuiP.ErrorCheckEndWindowRecover(null);
            if (CurrentWindow.Id() != id)
            {
                continue;
            }

            if ((current.Flags & ImGuiWindowFlags.Popup) != 0)
            {
                ImGui.EndPopup();
            }
            else if ((current.Flags & ImGuiWindowFlags.ChildWindow) != 0)
            {
                ImGui.EndChild();
            }
            else
            {
                ImGui.End();
            }
        }
    }

    public bool Equals(ScopeMark other) => window == other.window && table == other.table;

    public override bool Equals(object? obj) => obj is ScopeMark other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(window, table);
}
