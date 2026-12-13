using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// An on/off switch with its label to the right; the label is part of the click target. On is
    /// told apart from off by the knob's side and a tick in the knob, not only by the fill (UI-03).
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="value">The setting; flipped on click.</param>
    /// <returns>True on the frame the value changed.</returns>
    public bool Switch(string label, ref bool value)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        var text = Label.Visible(label);
        var textSize = ImGui.CalcTextSize(text);
        var track = new Vector2(Px(Style.SwitchWidth), Px(Style.SwitchHeight));
        var gap = text.IsEmpty ? 0f : Px(Style.SpaceUnit * 2f);
        var height = MathF.Max(track.Y, textSize.Y);
        var min = ImGui.GetCursorScreenPos();

        var changed = ImGui.InvisibleButton(label, new Vector2(track.X + gap + textSize.X, height));
        if (changed)
        {
            value = !value;
        }

        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        var trackMin = min + new Vector2(0f, (height - track.Y) * 0.5f);
        var trackMax = trackMin + track;
        var line = Px(Style.LineWidth);

        var fill = value ? Style.Accent.Fill : Style.Field;
        var edge = value ? 0u : (hovered ? Style.AccentLine : Style.Edge);
        painter.Surface(drawList, trackMin, trackMax, Style.Shape, Corners.All(Px(Style.SwitchCorner)), fill, edge, line);

        var pad = Px(3f);
        var knob = track.Y - (pad * 2f);
        var knobMin = value
            ? new Vector2(trackMax.X - pad - knob, trackMin.Y + pad)
            : new Vector2(trackMin.X + pad, trackMin.Y + pad);
        var knobMax = knobMin + new Vector2(knob);
        var knobColor = value ? Style.Accent.Text : Style.TextMuted;
        painter.Fill(drawList, knobMin, knobMax, Style.Shape, Corners.All(Px(Style.KnobCorner)), 0f, knobColor);

        if (value)
        {
            var mark = knob * 0.7f;
            Glyphs.Check(drawList, knobMin + new Vector2((knob - mark) * 0.5f), mark, Style.Accent.Fill, MathF.Max(1f, line * 1.6f));
        }

        if (!text.IsEmpty)
        {
            drawList.AddText(new Vector2(trackMax.X + gap, min.Y + ((height - textSize.Y) * 0.5f)), Style.Text, text);
        }

        return changed;
    }
}
