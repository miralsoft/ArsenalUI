using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// An on/off switch with its label to the right; the label is part of the click target. On is
    /// told apart from off by the knob's side and by the mark in the knob, a tick when on and a cross
    /// when off, not only by the fill (UI-03).
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="value">The setting; flipped on click.</param>
    /// <returns>True on the frame the value changed.</returns>
    public bool Switch(string label, ref bool value)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }


        var text = Label.Visible(label);
        var textSize = SafeText.Size(text);
        var track = new Vector2(Px(Style.SwitchWidth), Px(Style.SwitchHeight));
        var gap = text.IsEmpty ? 0f : Px(Style.SpaceUnit * 2f);
        var height = MathF.Max(ControlHeight, textSize.Y);
        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();

        var changed = Clickable(label, new Vector2(track.X + gap + textSize.X, height));
        if (changed)
        {
            value = !value;
        }

        var hovered = ImGui.IsItemHovered();
        var id = ImGui.GetID(label);
        var on = Animate(id, value, 1.4f);
        var hover = Animate(id + 1, hovered);
        var drawList = ImGui.GetWindowDrawList();
        var trackMin = min + new Vector2(0f, (height - track.Y) * 0.5f);
        var trackMax = trackMin + track;
        var line = Px(Style.LineWidth);

        var fill = PackedColor.Lerp(Style.Field, Style.Accent.Fill, on);
        var edge = PackedColor.Fade(PackedColor.Lerp(Style.Edge, Style.AccentLine, hover), 1f - on);
        painter.Surface(drawList, trackMin, trackMax, Style.Shape, Corners.All(Px(Style.SwitchCorner)), fill, edge, line);

        var pad = Px(3f);
        var knob = track.Y - (pad * 2f);
        // The knob slides between its two ends over the transition time.
        var knobMin = new Vector2(trackMin.X + pad + ((track.X - knob - (pad * 2f)) * on), trackMin.Y + pad);
        var knobMax = knobMin + new Vector2(knob);
        var knobColor = PackedColor.Lerp(Style.TextMuted, Style.Accent.Text, on);
        painter.Fill(drawList, knobMin, knobMax, Style.Shape, Corners.All(Px(Style.KnobCorner)), 0f, knobColor);

        // The knob always carries a mark, so a single switch reads without a second one to compare
        // against: a tick when on, a cross when off, crossing over at the middle of the slide. The
        // ink is the colour the knob's fill is guarded against (UI-03); no token can remove it.
        var markThickness = MathF.Max(1f, line * 1.6f);
        if (on > 0.5f)
        {
            var mark = knob * 0.7f;
            Glyphs.Check(drawList, knobMin + new Vector2((knob - mark) * 0.5f), mark, PackedColor.Fade(Style.Accent.Fill, (on - 0.5f) * 2f), markThickness);
        }
        else
        {
            var mark = knob * 0.6f;
            Glyphs.Cross(drawList, knobMin + new Vector2((knob - mark) * 0.5f), mark, PackedColor.Fade(Style.Field, (0.5f - on) * 2f), markThickness);
        }

        if (!text.IsEmpty)
        {
            SafeText.Draw(drawList, new Vector2(trackMax.X + gap, min.Y + ((height - textSize.Y) * 0.5f)), Style.Text, text);
        }

        return changed;
    }
}
