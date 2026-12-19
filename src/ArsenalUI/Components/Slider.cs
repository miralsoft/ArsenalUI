using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A slider with its label and current value above the track. Drag the knob or click the
    /// track; with keyboard focus, the arrow keys move it by a hundredth of the range.
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="value">The value, kept within the range.</param>
    /// <param name="min">The lower end.</param>
    /// <param name="max">The upper end.</param>
    /// <param name="format">A .NET numeric format for the value shown, for example "0.00" or "P0".</param>
    /// <returns>True on every frame the value changed.</returns>
    public bool Slider(string label, ref float value, float min, float max, string format = "0.00")
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(format);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }

        if (!(max > min))
        {
            throw new ArgumentException("The upper end must be above the lower end.", nameof(max));
        }

        var width = MathF.Max(Px(60f), ImGui.CalcItemWidth());
        var rowStart = ImGui.GetCursorScreenPos();

        // The value on the right of the label row, formatted into a stack buffer (UI-05).
        Span<char> text = stackalloc char[32];
        if (!value.TryFormat(text, out var written, format, System.Globalization.CultureInfo.CurrentCulture))
        {
            written = 0;
        }

        FieldLabel(label);
        if (!Label.Visible(label).IsEmpty)
        {
            using var font = Font(FontRole.Numeric);
            var valueText = text[..written];
            var valueSize = ImGui.CalcTextSize(valueText);
            ImGui.GetWindowDrawList().AddText(new Vector2(rowStart.X + width - valueSize.X, rowStart.Y), Style.AccentText, valueText);
        }

        var height = Px(Style.FieldHeight) * 0.7f;

        // Without a visible label, in a setting row for one, the value stands right of the track
        // on the same line, in a column as wide as the largest value, so the track never jumps.
        var valueColumn = 0f;
        if (Label.Visible(label).IsEmpty)
        {
            using var font = Font(FontRole.Numeric);
            Span<char> largest = stackalloc char[32];
            var largestWidth = max.TryFormat(largest, out var largestWritten, format, System.Globalization.CultureInfo.CurrentCulture)
                ? ImGui.CalcTextSize(largest[..largestWritten]).X
                : 0f;
            valueColumn = MathF.Max(largestWidth, ImGui.CalcTextSize(text[..written]).X) + Px(Style.SpaceUnit * 3f);
            height = ControlHeight;
            width = MathF.Max(Px(40f), width - valueColumn);
            ImGui.AlignTextToFramePadding();
        }

        var start = ImGui.GetCursorScreenPos();
        if (valueColumn > 0f)
        {
            using var font = Font(FontRole.Numeric);
            var valueText = text[..written];
            var valueSize = ImGui.CalcTextSize(valueText);
            ImGui.GetWindowDrawList().AddText(new Vector2(start.X + width + valueColumn - valueSize.X, start.Y + ((height - valueSize.Y) * 0.5f)), Style.AccentText, valueText);
        }
        ImGui.InvisibleButton(label, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        var focused = ImGui.IsItemFocused();

        var knob = Px(16f);
        var trackMin = start.X + (knob * 0.5f);
        var trackMax = start.X + width - (knob * 0.5f);
        var old = value;
        if (active)
        {
            var t = Math.Clamp((ImGui.GetIO().MousePos.X - trackMin) / MathF.Max(1f, trackMax - trackMin), 0f, 1f);
            value = min + ((max - min) * t);
        }
        else if (focused)
        {
            var step = (max - min) / 100f;
            if (ImGui.IsKeyPressed(ImGuiKey.LeftArrow))
            {
                value -= step;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.RightArrow))
            {
                value += step;
            }
        }

        value = Math.Clamp(value, min, max);
        var share = (value - min) / (max - min);
        var x = trackMin + ((trackMax - trackMin) * share);
        var centerY = start.Y + (height * 0.5f);
        var rail = Px(4f);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(new Vector2(trackMin, centerY - (rail * 0.5f)), new Vector2(trackMax, centerY + (rail * 0.5f)), Style.Field);
        drawList.AddRectFilled(new Vector2(trackMin, centerY - (rail * 0.5f)), new Vector2(x, centerY + (rail * 0.5f)), Style.Accent.Fill);

        var knobMin = new Vector2(x - (knob * 0.5f), centerY - (knob * 0.5f));
        var edge = active || hovered || focused ? Style.Accent.Fill : Style.AccentLine;
        painter.Surface(drawList, knobMin, knobMin + new Vector2(knob), Style.Shape, Corners.All(Px(Style.KnobCorner + 2f)), Style.Accent.Text, edge, Px(Style.LineWidth) * 2f);

        return value != old;
    }
}
