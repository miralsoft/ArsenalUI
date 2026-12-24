using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // Hover popovers: whether the pointer was over the popover itself last frame, which keeps it
    // open while the pointer moves from the element into it.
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
        // The height it wants, not the one it was cut to: what scrolls below its element may fit above.
        popoverSizes[popoverKey] = ImGui.GetWindowSize() + new Vector2(0f, ImGui.GetScrollMaxY());
        if (ImGui.GetScrollMaxY() > 0f)
        {
            PopoverScrollbar();
        }

        if (popoverOnHover)
        {
            // Still over the popover: it stays open next frame while the pointer is inside it. A
            // tooltip takes no input, so the pointer is tested against its rectangle.
            var min = ImGui.GetWindowPos();
            if (ImGui.IsMouseHoveringRect(min, min + ImGui.GetWindowSize(), false))
            {
                hoverPopoverHovered.Add(popoverKey);
            }
            else
            {
                hoverPopoverHovered.Remove(popoverKey);
            }

            ImGui.EndTooltip();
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

        popoverKey = ImGui.GetID(id);
        var above = PlacePopover(Px(10f));
        PopoverStyle();
        if (ImGui.BeginPopup(id))
        {
            ScaleText();
            var middle = (popoverItemMin.X + popoverItemMax.X) * 0.5f;
            PopoverFrame(new Vector2(middle, above ? popoverItemMin.Y : popoverItemMax.Y));
            return true;
        }

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
        return false;
    }

    /// <summary>
    /// A hover popover is drawn as a tooltip rather than an ImGui popup: shown while the pointer is
    /// over the element or over the popover, gone as soon as it is over neither, there again every
    /// time the pointer comes back, and always on top. It shows; it takes no clicks: an action
    /// belongs in a click popover.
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

        // Placed just under the element, or over it where the screen ends, overlapping it by a pixel,
        // so the pointer never crosses a gap where neither is hovered on its way into the popover.
        PlacePopover(-Px(1f));
        PopoverStyle();
        // A tooltip window, which ImGui always keeps above every other window, so the popover never
        // ends up behind the window that was clicked last.
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.BeginTooltip();
        ScaleText();
        ImGui.PopStyleVar();
        PopoverFrame(null);

        return true;
    }

    /// <summary>
    /// Places the next popover at its element: below it where it fits, above it where the screen ends
    /// below, on whichever side has more room where neither fits, kept inside the screen to the
    /// right; never larger than that room, so a taller one scrolls instead of being cut off. Uses the
    /// size it had last frame. Returns true when it stands above the element.
    /// </summary>
    private bool PlacePopover(float gap)
    {
        var viewport = ImGui.GetMainViewport();
        var margin = Px(8f);
        var screenMin = viewport.WorkPos + new Vector2(margin);
        var screenMax = viewport.WorkPos + viewport.WorkSize - new Vector2(margin);
        var size = popoverSizes.GetValueOrDefault(popoverKey, new Vector2(Px(240f), Px(120f)));
        var roomBelow = screenMax.Y - (popoverItemMax.Y + gap);
        var roomAbove = (popoverItemMin.Y - gap) - screenMin.Y;
        var above = size.Y > roomBelow && roomAbove > roomBelow;
        var room = MathF.Max(Px(80f), above ? roomAbove : roomBelow);
        var height = MathF.Min(size.Y, room);
        var x = Math.Clamp(popoverItemMin.X, screenMin.X, MathF.Max(screenMin.X, screenMax.X - size.X));
        var y = above ? popoverItemMin.Y - gap - height : popoverItemMax.Y + gap;
        ImGui.SetNextWindowPos(new Vector2(x, y), ImGuiCond.Always);
        ImGui.SetNextWindowSizeConstraints(new Vector2(Px(200f), 0f), new Vector2(screenMax.X - screenMin.X, room));
        return above;
    }

    // The size each popover had last frame, by its id, to place it before it is drawn.
    private readonly Dictionary<uint, Vector2> popoverSizes = [];

    private void PopoverStyle()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, WindowPad(Style.SpaceUnit * 4f));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
    }

    /// <summary>The floating frame of every panel over a window, with a pointer to the element when given.</summary>
    /// <summary>
    /// The popover's scrollbar, drawn again over its frame: ImGui draws it as the window begins,
    /// and the frame painted after that covers it. Drawn where ImGui's own lies, which still takes
    /// the drag and the wheel, so the player sees that there is more and can grab it.
    /// </summary>
    private void PopoverScrollbar()
    {
        var pos = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var width = ImGui.GetStyle().ScrollbarSize;
        var inset = Px(Style.SpaceUnit * 2f);
        var trackMin = new Vector2(pos.X + size.X - width, pos.Y + inset);
        var trackMax = new Vector2(pos.X + size.X - Px(2f), pos.Y + size.Y - inset);
        var track = trackMax.Y - trackMin.Y;
        var scrollMax = ImGui.GetScrollMaxY();
        var grab = MathF.Max(ImGui.GetStyle().GrabMinSize, track * size.Y / (size.Y + scrollMax));
        var top = trackMin.Y + ((track - grab) * (ImGui.GetScrollY() / scrollMax));
        var over = ImGui.IsMouseHoveringRect(trackMin, trackMax, false);
        var drawList = ImGui.GetWindowDrawList();
        var middle = (trackMin.X + trackMax.X) * 0.5f;
        var thickness = trackMax.X - trackMin.X;
        // The window's clip rectangle ends where the scrollbar begins: drawn outside it.
        drawList.PushClipRect(pos, pos + size, false);
        drawList.AddRectFilled(trackMin, trackMax, Style.Field, thickness * 0.5f);
        drawList.AddRect(trackMin, trackMax, Style.Rule, thickness * 0.5f, ImDrawFlags.None, Px(1f));
        drawList.AddRectFilled(new Vector2(middle - (thickness * 0.32f), top + Px(2f)), new Vector2(middle + (thickness * 0.32f), top + grab - Px(2f)), over ? Style.Accent.Fill : Style.TextFaint, thickness * 0.32f);
        drawList.PopClipRect();
    }

    private void PopoverFrame(Vector2? pointTo)
    {
        var min = ImGui.GetWindowPos();
        FloatingFrame(ImGui.GetWindowDrawList(), min, min + ImGui.GetWindowSize(), pointTo);
    }
}
