using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// ImGui's current window, read and never touched. <c>ImGuiP.GetCurrentWindow()</c> marks the window
/// as written to; outside of every window that is ImGui's fallback window, which ImGui then shows as
/// an empty "Debug" window. The library asks here instead, wherever a frame scope may stand outside
/// of a window.
/// </summary>
internal static class CurrentWindow
{
    /// <summary>The current window; null between ImGui's frames.</summary>
    internal static ImGuiWindowPtr Read() => ImGui.GetCurrentContext().CurrentWindow;

    /// <summary>The id of the current window; ImGui's fallback window's outside of every window.</summary>
    internal static uint Id()
    {
        var window = Read();
        return window.IsNull ? 0u : window.ID;
    }

    /// <summary>Whether the cursor stands behind the item before, after <c>SameLine</c>.</summary>
    internal static bool OnSameLine()
    {
        var window = Read();
        return !window.IsNull && window.DC.IsSameLine != 0;
    }
}
