using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private Vector2 popoverItemMin;
    private Vector2 popoverItemMax;
    private bool popoverOnHover;

    /// <summary>
    /// A popover at the previous element: a small panel beneath it with any content, opened by a
    /// click on the element, or while the pointer is over it with <paramref name="onHover"/>.
    /// <c>if (ar.BeginPopover("details")) { ...; ar.EndPopover(); }</c>
    /// </summary>
    public bool BeginPopover(string id, bool onHover = false)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        popoverItemMin = ImGui.GetItemRectMin();
        popoverItemMax = ImGui.GetItemRectMax();
        popoverOnHover = onHover;
        var open = ImGui.IsPopupOpen(id);
        if (!open && (onHover ? ImGui.IsItemHovered() : ImGui.IsItemClicked()))
        {
            ImGui.OpenPopup(id);
        }

        ImGui.SetNextWindowPos(new Vector2(popoverItemMin.X, popoverItemMax.Y + Px(Style.SpaceUnit * 1.5f)), ImGuiCond.Appearing);
        ImGui.SetNextWindowSizeConstraints(new Vector2(Px(200f), 0f), new Vector2(Px(420f), Px(480f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 4f)));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, Px(Style.LineWidth));
        ImGui.PushStyleColor(ImGuiCol.Border, Style.AccentLine);
        var flags = onHover ? ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav : ImGuiWindowFlags.None;
        if (ImGui.BeginPopup(id, flags))
        {
            // The house seam along the top edge, as on an emphasised card.
            var min = ImGui.GetWindowPos();
            var width = ImGui.GetWindowSize().X;
            var solid = Style.House.Fill;
            ImGui.GetWindowDrawList().AddRectFilledMultiColor(min, min + new Vector2(width * 0.6f, Px(2f)), solid, solid & 0x00FFFFFFu, solid & 0x00FFFFFFu, solid);
            return true;
        }

        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
        return false;
    }

    /// <summary>Ends a popover that <see cref="BeginPopover"/> opened.</summary>
    public void EndPopover()
    {
        ThrowIfClosed();
        if (popoverOnHover
            && !ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByPopup)
            && !ImGui.IsMouseHoveringRect(popoverItemMin, popoverItemMax, false))
        {
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
    }
}
