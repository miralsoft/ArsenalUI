using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// Scrolls the navigation rail when its pages do not fit: the mouse wheel over the rail, a thin
    /// bar on its right edge whose thumb can be dragged, and the current page brought into view when
    /// it changes. Returns the scroll offset and the width the bar takes from the rows.
    /// </summary>
    private float NavRailScroll(ArsenalWindow window, Vector2 min, Vector2 max, float contentHeight, float step, out float barWidth)
    {
        var view = MathF.Max(1f, max.Y - min.Y);
        var maxScroll = MathF.Max(0f, contentHeight - view);
        barWidth = 0f;
        if (maxScroll <= 0f)
        {
            window.NavScroll = 0f;
            return 0f;
        }

        var scroll = window.NavScroll;

        // Bring a page chosen elsewhere, for example from the palette, into view.
        if (window.NavScrolledTo != window.Page)
        {
            window.NavScrolledTo = window.Page;
            var rowTop = window.Page * step;
            if (rowTop < scroll)
            {
                scroll = rowTop;
            }
            else if (rowTop + step > scroll + view)
            {
                scroll = rowTop + step - view;
            }
        }

        var io = ImGui.GetIO();
        if (io.MouseWheel != 0f && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max, false))
        {
            scroll -= io.MouseWheel * step * 1.5f;
        }

        // The bar: a track and a thumb sized to the share that is visible.
        barWidth = Px(6f);
        var trackMin = new Vector2(max.X - barWidth - Px(2f), min.Y + Px(2f));
        var trackMax = new Vector2(max.X - Px(2f), max.Y - Px(2f));
        var trackHeight = trackMax.Y - trackMin.Y;
        var thumbHeight = MathF.Max(Px(24f), trackHeight * view / contentHeight);
        ImGui.SetCursorScreenPos(trackMin);
        ImGui.InvisibleButton("##rail-scroll", trackMax - trackMin);
        var hovered = ImGui.IsItemHovered();
        if (ImGui.IsItemActive())
        {
            if (ImGui.IsItemActivated())
            {
                // A click on the track jumps the thumb's middle to the pointer.
                var share = (io.MousePos.Y - trackMin.Y - (thumbHeight * 0.5f)) / MathF.Max(1f, trackHeight - thumbHeight);
                var thumbTop = trackMin.Y + ((trackHeight - thumbHeight) * scroll / maxScroll);
                if (io.MousePos.Y < thumbTop || io.MousePos.Y > thumbTop + thumbHeight)
                {
                    scroll = share * maxScroll;
                }
            }
            else
            {
                scroll += io.MouseDelta.Y * maxScroll / MathF.Max(1f, trackHeight - thumbHeight);
            }
        }

        scroll = Math.Clamp(scroll, 0f, maxScroll);
        window.NavScroll = scroll;

        var drawList = ImGui.GetWindowDrawList();
        var thumbMin = new Vector2(trackMin.X, trackMin.Y + ((trackHeight - thumbHeight) * scroll / maxScroll));
        drawList.AddRectFilled(trackMin, trackMax, Style.Field, barWidth * 0.5f);
        drawList.AddRectFilled(thumbMin, thumbMin + new Vector2(barWidth, thumbHeight), hovered || ImGui.IsItemActive() ? Style.TextMuted : Style.Edge, barWidth * 0.5f);

        return scroll;
    }

    /// <summary>A fade at each edge of the rail's list with more pages beyond it; drawn over the rows.</summary>
    private void NavRailFades(ArsenalWindow window, Vector2 min, Vector2 max, float contentHeight, float barWidth)
    {
        var maxScroll = MathF.Max(0f, contentHeight - (max.Y - min.Y));
        if (maxScroll <= 0f)
        {
            return;
        }

        var drawList = ImGui.GetWindowDrawList();
        var fade = Px(14f);
        var right = max.X - barWidth - Px(4f);
        var clear = Style.Nav & 0x00FFFFFFu;
        if (window.NavScroll > 0f)
        {
            drawList.AddRectFilledMultiColor(min, new Vector2(right, min.Y + fade), Style.Nav, Style.Nav, clear, clear);
        }

        if (window.NavScroll < maxScroll)
        {
            drawList.AddRectFilledMultiColor(new Vector2(min.X, max.Y - fade), new Vector2(right, max.Y), clear, clear, Style.Nav, Style.Nav);
        }
    }
}
