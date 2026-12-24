using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>A checkbox: a box in the theme's shape with a tick when on, its label beside it and clickable.</summary>
    /// <returns>True on the frame it changed.</returns>
    public bool Checkbox(string label, ref bool value)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        var text = Label.Visible(label);
        var textSize = SafeText.Size(text);
        var box = MathF.Max(Px(18f), textSize.Y);
        var gap = text.IsEmpty ? 0f : Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        var changed = Clickable(label, new Vector2(box + gap + textSize.X, box));
        if (changed)
        {
            value = !value;
        }

        var on = Animate(ImGui.GetID(label), value);
        var hover = Animate(ImGui.GetID(label) + 1, ImGui.IsItemHovered());
        var drawList = ImGui.GetWindowDrawList();
        var fill = PackedColor.Lerp(Style.Field, Style.Accent.Fill, on);
        var edge = PackedColor.Fade(PackedColor.Lerp(Style.Edge, Style.AccentLine, hover), 1f - on);
        painter.Surface(drawList, min, min + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.7f), fill, edge, Px(Style.LineWidth) * 1.5f);
        if (on > 0.05f)
        {
            var mark = box * 0.72f;
            Glyphs.Check(drawList, min + new Vector2((box - mark) * 0.5f), mark, PackedColor.Fade(Style.Accent.Text, on), MathF.Max(1f, Px(Style.LineWidth) * 1.8f));
        }

        SafeText.Draw(drawList, new Vector2(min.X + box + gap, min.Y + ((box - textSize.Y) * 0.5f)), Style.Text, text);
        return changed;
    }

    /// <summary>
    /// A radio group: one of several, each marked with the Arsenal diamond, filled when chosen.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="index">The chosen entry.</param>
    /// <param name="items">The entries.</param>
    /// <param name="horizontal">Lays the entries out in a row instead of a column.</param>
    /// <returns>True on the frame the choice changed.</returns>
    public bool RadioGroup(string id, ref int index, IReadOnlyList<string> items, bool horizontal = false)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();

        var changed = false;
        ImGui.PushID(id);
        for (var i = 0; i < items.Count; i++)
        {
            if (i > 0 && horizontal)
            {
                ImGui.SameLine(0f, Px(Style.Gap));
            }

            var textSize = SafeText.Size(items[i]);
            var mark = MathF.Max(Px(18f), textSize.Y);
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            var itemId = ImGui.GetID("##radio");
            if (Clickable("##radio", new Vector2(mark + Px(Style.SpaceUnit * 2f) + textSize.X, mark)) && i != index)
            {
                index = i;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var on = Animate(itemId, i == index);
            var drawList = ImGui.GetWindowDrawList();
            var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
            Glyphs.Diamond(drawList, min, mark, hovered || on > 0.5f ? Style.Accent.Fill : Style.Edge, filled: false, thickness);
            if (on > 0.05f)
            {
                var inner = mark * 0.5f * on;
                Glyphs.Diamond(drawList, min + new Vector2((mark - inner) * 0.5f), inner, Style.Accent.Fill, filled: true, thickness);
            }

            SafeText.Draw(drawList, new Vector2(min.X + mark + Px(Style.SpaceUnit * 2f), min.Y + ((mark - textSize.Y) * 0.5f)), i == index ? Style.Text : Style.TextSecondary, items[i]);
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// A slider with two knobs for a range, for example a level range. The range is written above
    /// the track; the knobs cannot pass each other.
    /// </summary>
    /// <returns>True on every frame either end changed.</returns>
    public bool RangeSlider(string label, ref float low, ref float high, float min, float max, string format = "0")
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(format);
        ThrowIfClosed();
        if (!(max > min))
        {
            throw new ArgumentException("The upper end must be above the lower end.", nameof(max));
        }

        var width = MathF.Max(Px(80f), ImGui.CalcItemWidth());
        var rowStart = ImGui.GetCursorScreenPos();
        FieldLabel(label);
        Span<char> text = stackalloc char[48];
        var written = 0;
        if (low.TryFormat(text, out var a, format, InterfaceCulture()))
        {
            written = a;
            var to = host.Texts.RangeTo.AsSpan(0, Math.Min(host.Texts.RangeTo.Length, 8));
            text[written++] = ' ';
            to.CopyTo(text[written..]);
            written += to.Length;
            text[written++] = ' ';
            if (high.TryFormat(text[written..], out var b, format, InterfaceCulture()))
            {
                written += b;
            }
        }

        using (Font(FontRole.Numeric))
        {
            var valueSize = SafeText.Size(text[..written]);
            SafeText.Draw(ImGui.GetWindowDrawList(), new Vector2(rowStart.X + width - valueSize.X, fieldLabelTop), Style.AccentText, text[..written]);
        }

        var height = Px(Style.FieldHeight) * 0.7f;
        var start = ImGui.GetCursorScreenPos();
        var knob = Px(16f);
        var trackMin = start.X + (knob * 0.5f);
        var trackMax = start.X + width - (knob * 0.5f);
        float X(float v) => trackMin + ((trackMax - trackMin) * ((Math.Clamp(v, min, max) - min) / (max - min)));
        float V(float x) => min + ((max - min) * Math.Clamp((x - trackMin) / MathF.Max(1f, trackMax - trackMin), 0f, 1f));

        var oldLow = low;
        var oldHigh = high;
        var centerY = start.Y + (height * 0.5f);
        ImGui.PushID(label);
        for (var end = 0; end < 2; end++)
        {
            var x = end == 0 ? X(low) : X(high);
            ImGui.SetCursorScreenPos(new Vector2(x - knob, start.Y));
            ImGui.PushID(end);
            ImGui.InvisibleButton("##knob", new Vector2(knob * 2f, height));
            if (ImGui.IsItemActive())
            {
                var value = V(ImGui.GetIO().MousePos.X);
                if (end == 0)
                {
                    low = MathF.Min(value, high);
                }
                else
                {
                    high = MathF.Max(value, low);
                }
            }

            ImGui.PopID();
        }

        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        var rail = Px(4f);
        drawList.AddRectFilled(new Vector2(trackMin, centerY - (rail * 0.5f)), new Vector2(trackMax, centerY + (rail * 0.5f)), Style.Field);
        drawList.AddRectFilled(new Vector2(X(low), centerY - (rail * 0.5f)), new Vector2(X(high), centerY + (rail * 0.5f)), Style.Accent.Fill);
        foreach (var v in (ReadOnlySpan<float>)[low, high])
        {
            var knobMin = new Vector2(X(v) - (knob * 0.5f), centerY - (knob * 0.5f));
            painter.Surface(drawList, knobMin, knobMin + new Vector2(knob), Style.Shape, Core.Geometry.Corners.All(Px(Style.KnobCorner + 2f)), Style.Accent.Text, Style.Accent.Fill, Px(Style.LineWidth) * 2f);
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(width, height));
        return low != oldLow || high != oldHigh;
    }
}
