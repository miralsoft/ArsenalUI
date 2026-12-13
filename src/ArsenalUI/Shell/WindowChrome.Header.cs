using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// The header region: a strip above the content that does not scroll with it, for search,
    /// filters and a view switch. Its height is what the plugin drew last frame, so it grows and
    /// shrinks with its content, one frame behind.
    /// </summary>
    /// <returns>The top of the content below it.</returns>
    private Vector2 DrawHeaderRegion(ArsenalWindow window, Vector2 min, float right)
    {
        var height = window.HeaderHeight > 0f ? window.HeaderHeight : Px(Style.FieldHeight + (Style.Gap * 1.5f));
        var padding = new Vector2(Px(Style.Gap * 1.5f), Px(Style.Gap * 0.75f));
        ImGui.SetCursorScreenPos(min);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padding);
        var open = ImGui.BeginChild("##header", new Vector2(MathF.Max(1f, right - min.X), height), false,
            ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        if (open)
        {
            ImGui.PushItemWidth(-1f);
            window.DrawHeader(this);
            ImGui.PopItemWidth();
            var used = ImGui.GetCursorScreenPos().Y - ImGui.GetWindowPos().Y - ImGui.GetStyle().ItemSpacing.Y + padding.Y;
            window.HeaderHeight = MathF.Max(Px(Style.SpaceUnit * 4f), used);
        }

        ImGui.EndChild();
        var bottom = min.Y + height;
        ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, bottom), new Vector2(right, bottom), Style.Rule, Px(Style.LineWidth));
        return new Vector2(min.X, bottom);
    }

    /// <summary>
    /// The toolbar: a band across the whole window under the title bar, above the navigation rail
    /// and the content, for what belongs to the window on every page, such as its progress and its
    /// main switch. Its height follows what the plugin drew last frame, like the header's.
    /// </summary>
    /// <returns>The top of the body below it.</returns>
    private float DrawToolbarRegion(ArsenalWindow window, Vector2 min, float right)
    {
        var height = window.ToolbarHeight > 0f ? window.ToolbarHeight : Px(Style.FieldHeight + (Style.Gap * 1.5f));
        var padding = new Vector2(Px(Style.Gap * 1.5f), Px(Style.Gap * 0.75f));
        ImGui.SetCursorScreenPos(min);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padding);
        var open = ImGui.BeginChild("##toolbar", new Vector2(MathF.Max(1f, right - min.X), height), false,
            ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        if (open)
        {
            ImGui.PushItemWidth(-1f);
            window.DrawToolbar(this);
            ImGui.PopItemWidth();
            var used = ImGui.GetCursorScreenPos().Y - ImGui.GetWindowPos().Y - ImGui.GetStyle().ItemSpacing.Y + padding.Y;
            window.ToolbarHeight = MathF.Max(Px(Style.SpaceUnit * 4f), used);
        }

        ImGui.EndChild();
        var bottom = min.Y + height;
        ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, bottom), new Vector2(right, bottom), Style.Rule, Px(Style.LineWidth));
        return bottom;
    }
}
