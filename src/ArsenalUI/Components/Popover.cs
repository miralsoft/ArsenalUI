using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // Hover popovers: their window names, made once, and whether the pointer was over the popover
    // itself last frame, which keeps it open while the pointer moves from the element into it.
    private readonly Dictionary<uint, string> hoverPopoverNames = [];
    private readonly HashSet<uint> hoverPopoverHovered = [];

    private Vector2 popoverItemMin;
    private Vector2 popoverItemMax;
    private bool popoverOnHover;
    private uint popoverKey;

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
        return onHover ? BeginHoverPopover(id) : BeginClickPopover(id);
    }

    /// <summary>Ends a popover that <see cref="BeginPopover"/> opened.</summary>
    public void EndPopover()
    {
        ThrowIfClosed();
        if (popoverOnHover)
        {
            // Still over the popover: it stays open next frame while the pointer is inside it.
            if (ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows))
            {
                hoverPopoverHovered.Add(popoverKey);
            }
            else
            {
                hoverPopoverHovered.Remove(popoverKey);
            }

            ImGui.End();
        }
        else
        {
            ImGui.EndPopup();
        }

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
    }

    private bool BeginClickPopover(string id)
    {
        if (!ImGui.IsPopupOpen(id) && ImGui.IsItemClicked())
        {
            ImGui.OpenPopup(id);
        }

        // A little below the element, with room for the pointer that leads to it.
        ImGui.SetNextWindowPos(new Vector2(popoverItemMin.X, popoverItemMax.Y + Px(10f)), ImGuiCond.Appearing);
        PopoverStyle();
        if (ImGui.BeginPopup(id))
        {
            PopoverFrame(new Vector2((popoverItemMin.X + popoverItemMax.X) * 0.5f, popoverItemMax.Y));
            return true;
        }

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
        return false;
    }

    /// <summary>
    /// A hover popover is a small window of its own rather than an ImGui popup: shown while the
    /// pointer is over the element or over the popover, gone as soon as it is over neither, and
    /// there again every time the pointer comes back.
    /// </summary>
    private bool BeginHoverPopover(string id)
    {
        var key = ImGui.GetID(id);
        popoverKey = key;
        var show = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem) || hoverPopoverHovered.Contains(key);
        if (!show)
        {
            return false;
        }

        if (!hoverPopoverNames.TryGetValue(key, out var name))
        {
            name = "##" + host.PluginId + ".popover." + key.ToString(System.Globalization.CultureInfo.InvariantCulture);
            hoverPopoverNames[key] = name;
        }

        // Placed just under the element, overlapping it by a pixel, so the pointer never crosses a
        // gap where neither is hovered on its way into the popover.
        ImGui.SetNextWindowPos(new Vector2(popoverItemMin.X, popoverItemMax.Y - Px(1f)), ImGuiCond.Always);
        PopoverStyle();
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav;
        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        var open = ImGui.Begin(name, flags);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        if (open)
        {
            PopoverFrame(null);
        }

        return true;
    }

    private void PopoverStyle()
    {
        ImGui.SetNextWindowSizeConstraints(new Vector2(Px(200f), 0f), new Vector2(Px(420f), Px(480f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 4f)));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
    }

    /// <summary>The floating frame of every panel over a window, with a pointer to the element when given.</summary>
    private void PopoverFrame(Vector2? pointTo)
    {
        var min = ImGui.GetWindowPos();
        FloatingFrame(ImGui.GetWindowDrawList(), min, min + ImGui.GetWindowSize(), pointTo);
    }
}
