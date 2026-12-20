using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A line of text led by the icon of a state, a tick, a clock, a cross, a half-filled diamond, in
    /// the state's colour, the text wrapping beneath itself rather than beneath the icon. For a
    /// sentence that has a state, where a marker with its fill would be too loud.
    /// </summary>
    /// <param name="state">The state, which picks icon and colour.</param>
    /// <param name="text">The text; it wraps at the available width.</param>
    public void StateLine(BadgeState state, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        var lineHeight = ImGui.GetTextLineHeight();
        var mark = lineHeight * 0.85f;
        var gap = Px(Style.SpaceUnit * 2f);

        // Wrapped at a readable width, and the whole block centred on a taller item before it on
        // the line, such as a game icon.
        var wrap = MathF.Max(Px(40f), MathF.Min(AvailableWidth(), ReadableLine) - mark - gap);
        var textSize = ImGui.CalcTextSize(text, false, wrap);
        CentreOnLine(MathF.Max(lineHeight, textSize.Y));
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var colors = StateColors(state);

        // The icon in the state's own text colour; "not yet" in the muted text colour, never red.
        var ink = state is BadgeState.Neutral or BadgeState.Best ? Style.TextMuted : colors.Text;
        var markMin = min + new Vector2(0f, (lineHeight - mark) * 0.5f);
        var thickness = MathF.Max(1f, Px(1.6f));
        Glyphs.State(drawList, state, markMin, mark, ink, thickness);

        ImGui.Dummy(new Vector2(mark + gap + textSize.X, MathF.Max(lineHeight, textSize.Y)));
        drawList.AddText(ImGui.GetFont(), ImGui.GetFontSize(), min + new Vector2(mark + gap, 0f), Style.Text, text, wrap);
    }
}
