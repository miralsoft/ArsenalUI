using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Drawing;

/// <summary>
/// How high ImGui's stacks stand at one point, to bring them back there after a page threw. ImGui's
/// own recovery goes by what stood when the window began, which includes what is pushed around the
/// beginning of a window and popped right after it, and it leaves widths, wrapping and fonts alone.
/// </summary>
internal readonly struct StackLevels
{
    private readonly uint window;
    private readonly int vars;
    private readonly int colors;
    private readonly int fonts;
    private readonly int itemFlags;
    private readonly int groups;
    private readonly int disabled;
    private readonly int ids;
    private readonly int widths;
    private readonly int wraps;
    private readonly int clips;

    private StackLevels(ImGuiContextPtr context, ImGuiWindowPtr current)
    {
        window = current.ID;
        vars = context.StyleVarStack.Size;
        colors = context.ColorStack.Size;
        fonts = context.FontStack.Size;
        itemFlags = context.ItemFlagsStack.Size;
        groups = context.GroupStack.Size;
        disabled = context.DisabledStackSize;
        ids = current.IDStack.Size;
        widths = current.DC.ItemWidthStack.Size;
        wraps = current.DC.TextWrapPosStack.Size;
        clips = current.DrawList.ClipRectStack.Size;
    }

    internal static StackLevels Here() => new(ImGui.GetCurrentContext(), CurrentWindow.Read());

    /// <summary>
    /// Closes every window begun since, then takes each stack back to where it stood. Never below: a
    /// page that popped a style too many gets it pushed again, so the frame's own pops never meet an
    /// empty stack.
    /// </summary>
    internal void Restore()
    {
        ScopeMark.CloseWindowsAbove(window);
        var context = ImGui.GetCurrentContext();
        var current = CurrentWindow.Read();
        if (current.ID != window)
        {
            return;
        }

        ImGuiP.ErrorCheckEndWindowRecover(null);
        while (context.DisabledStackSize > disabled)
        {
            ImGui.EndDisabled();
        }

        while (context.GroupStack.Size > groups)
        {
            ImGui.EndGroup();
        }

        while (current.IDStack.Size > ids)
        {
            ImGui.PopID();
        }

        while (current.DC.ItemWidthStack.Size > widths)
        {
            ImGui.PopItemWidth();
        }

        while (current.DC.TextWrapPosStack.Size > wraps)
        {
            ImGui.PopTextWrapPos();
        }

        while (current.DrawList.ClipRectStack.Size > clips)
        {
            ImGui.PopClipRect();
        }

        while (context.ItemFlagsStack.Size > itemFlags)
        {
            ImGuiP.PopItemFlag();
        }

        while (context.FontStack.Size > fonts)
        {
            ImGui.PopFont();
        }

        ImGui.PopStyleColor(Math.Max(0, context.ColorStack.Size - colors));
        ImGui.PopStyleVar(Math.Max(0, context.StyleVarStack.Size - vars));
        while (context.ColorStack.Size < colors)
        {
            ImGui.PushStyleColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.Text));
        }

        while (context.StyleVarStack.Size < vars)
        {
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha);
        }
    }
}
