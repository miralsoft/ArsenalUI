using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A segmented control: a few mutually exclusive choices side by side, for example a view
    /// switch. The chosen segment is filled, the others are not, so the choice is told by shape.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="index">The chosen segment.</param>
    /// <param name="items">The segments' texts.</param>
    /// <returns>True on the frame the choice changed.</returns>
    public bool SegmentedControl(string id, ref int index, IReadOnlyList<string> items)
    {
        var clicked = SegmentedCore(id, index, items);
        if (clicked < 0 || clicked == index)
        {
            return false;
        }

        index = clicked;
        return true;
    }

    /// <summary>
    /// A segmented control whose answer can be taken back, for example yes / maybe / no: null while
    /// none is chosen, and a click on the chosen segment clears it again.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="index">The chosen segment, or null for none.</param>
    /// <param name="items">The segments' texts.</param>
    /// <returns>True on the frame the choice changed, also when it was cleared.</returns>
    public bool SegmentedControl(string id, ref int? index, IReadOnlyList<string> items)
    {
        var clicked = SegmentedCore(id, index ?? -1, items);
        if (clicked < 0)
        {
            return false;
        }

        index = clicked == index ? null : clicked;
        return true;
    }

    // Draws the control with segment index chosen (-1 for none); returns the segment clicked, or -1.
    private int SegmentedCore(string id, int index, IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();

        var pad = Px(Style.SpaceUnit * 4f);
        var height = ControlHeight;
        var inset = Px(3f);
        var segment = 0f;
        for (var i = 0; i < items.Count; i++)
        {
            segment = MathF.Max(segment, SafeText.Size(items[i]).X + (pad * 2f));
        }

        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();
        var size = new Vector2((segment * items.Count) + (inset * 2f), height);
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), Style.Field, Style.CardLine, Px(Style.LineWidth));

        var clicked = -1;
        ImGui.PushID(id);
        for (var i = 0; i < items.Count; i++)
        {
            var segMin = new Vector2(min.X + inset + (segment * i), min.Y + inset);
            var segMax = segMin + new Vector2(segment, height - (inset * 2f));
            ImGui.SetCursorScreenPos(segMin);
            ImGui.PushID(i);
            if (Clickable("##segment", segMax - segMin))
            {
                clicked = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();

            var chosen = i == index;
            if (chosen)
            {
                painter.Fill(drawList, segMin, segMax, Style.Shape, CornersFor(MathF.Max(0f, Style.ChipCorner - 2f)), 0f, Style.Accent.Fill);
            }
            else if (hovered)
            {
                painter.Fill(drawList, segMin, segMax, Style.Shape, CornersFor(MathF.Max(0f, Style.ChipCorner - 2f)), 0f, Style.Card);
            }

            var textSize = SafeText.Size(items[i]);
            SafeText.Draw(drawList, segMin + (((segMax - segMin) - textSize) * 0.5f), chosen ? Style.Accent.Text : (hovered ? Style.Text : Style.TextSecondary), items[i]);
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(size);
        return clicked;
    }

    /// <summary>
    /// Tabs: texts on a rule, the current one in the accent with a bar beneath it.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="index">The current tab.</param>
    /// <param name="items">The tabs' texts.</param>
    /// <returns>True on the frame the tab changed.</returns>
    public bool Tabs(string id, ref int index, IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();

        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 4f);
        var pad = Px(Style.SpaceUnit * 3f);
        var drawList = ImGui.GetWindowDrawList();
        var line = Px(Style.LineWidth);
        drawList.AddLine(new Vector2(min.X, min.Y + height - line * 0.5f), new Vector2(min.X + width, min.Y + height - line * 0.5f), Style.Rule, line);

        // Tabs that do not fit on one line, more of them or longer in another language, wrap to
        // another row of tabs with its own rule rather than running out of the window.
        var changed = false;
        var x = min.X;
        var rowTop = min.Y;
        ImGui.PushID(id);
        for (var i = 0; i < items.Count; i++)
        {
            var textSize = SafeText.Size(items[i]);
            var tabSize = new Vector2(textSize.X + (pad * 2f), height);
            if (x > min.X && x + tabSize.X > min.X + width)
            {
                x = min.X;
                rowTop += height;
                drawList.AddLine(new Vector2(min.X, rowTop + height - (line * 0.5f)), new Vector2(min.X + width, rowTop + height - (line * 0.5f)), Style.Rule, line);
            }

            ImGui.SetCursorScreenPos(new Vector2(x, rowTop));
            ImGui.PushID(i);
            if (Clickable("##tab", tabSize) && i != index)
            {
                index = i;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var chosen = i == index;
            var ink = chosen ? Style.AccentText : (hovered ? Style.Text : Style.TextMuted);
            SafeText.Draw(drawList, new Vector2(x + pad, rowTop + ((height - lineHeight) * 0.5f) - Px(1f)), ink, items[i]);
            if (chosen)
            {
                drawList.AddRectFilled(new Vector2(x + (pad * 0.5f), rowTop + height - Px(2.5f)), new Vector2(x + tabSize.X - (pad * 0.5f), rowTop + height), Style.Accent.Fill);
            }
            else if (hovered)
            {
                drawList.AddRectFilled(new Vector2(x + (pad * 0.5f), rowTop + height - Px(1.5f)), new Vector2(x + tabSize.X - (pad * 0.5f), rowTop + height), Style.AccentLine);
            }

            x += tabSize.X;
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, (rowTop - min.Y) + height + Px(Style.SpaceUnit * 2f)));
        return changed;
    }

    /// <summary>
    /// Steps of a process in a row: done steps carry a filled diamond with a tick, the current one
    /// a ring in the accent, later ones a hollow diamond, so progress reads without colour.
    /// </summary>
    /// <param name="steps">The steps' names.</param>
    /// <param name="current">The current step; steps before it are done.</param>
    public void Steps(IReadOnlyList<string> steps, int current)
    {
        ArgumentNullException.ThrowIfNull(steps);
        ThrowIfClosed();
        if (steps.Count == 0)
        {
            return;
        }

        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var marker = Px(22f);
        var slot = width / steps.Count;
        var line = Px(Style.LineWidth) * 2f;
        var centerY = min.Y + (marker * 0.5f);
        var drawList = ImGui.GetWindowDrawList();

        float smallLine;
        using (Font(FontRole.Small))
        {
            smallLine = ImGui.GetTextLineHeight();
        }

        for (var i = 0; i < steps.Count - 1; i++)
        {
            var a = min.X + (slot * (i + 0.5f)) + (marker * 0.7f);
            var b = min.X + (slot * (i + 1.5f)) - (marker * 0.7f);
            drawList.AddLine(new Vector2(a, centerY), new Vector2(b, centerY), i < current ? Style.Accent.Fill : Style.Rule, line);
        }

        for (var i = 0; i < steps.Count; i++)
        {
            var cx = min.X + (slot * (i + 0.5f));
            var markerMin = new Vector2(cx - (marker * 0.5f), min.Y);
            var thin = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
            if (i < current)
            {
                Glyphs.Diamond(drawList, markerMin, marker, Style.Accent.Fill, filled: true, thin);
                var tick = marker * 0.46f;
                Glyphs.Check(drawList, markerMin + new Vector2((marker - tick) * 0.5f), tick, Style.Accent.Text, thin);
            }
            else if (i == current)
            {
                Glyphs.Diamond(drawList, markerMin, marker, Style.AccentSoft, filled: true, thin);
                Glyphs.Diamond(drawList, markerMin, marker, Style.Accent.Fill, filled: false, thin * 1.4f);
            }
            else
            {
                Glyphs.Diamond(drawList, markerMin, marker, Style.TextFaint, filled: false, thin);
            }

            using (Font(FontRole.Small))
            {
                var textSize = SafeText.Size(steps[i]);
                var ink = i == current ? Style.AccentText : (i < current ? Style.TextSecondary : Style.TextMuted);
                SafeText.Draw(drawList, new Vector2(cx - (textSize.X * 0.5f), min.Y + marker + Px(Style.SpaceUnit * 1.5f)), ink, steps[i]);
            }
        }

        ImGui.Dummy(new Vector2(width, marker + Px(Style.SpaceUnit * 1.5f) + smallLine));
    }
}
