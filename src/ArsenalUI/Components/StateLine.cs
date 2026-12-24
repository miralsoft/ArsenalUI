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
        var textSize = WrappedSize(text, wrap);
        CellItemNeeds(mark + gap + MathF.Min(SafeText.Size(text).X, ReadableLine));
        var min = ShortBox(new Vector2(mark + gap + textSize.X, MathF.Max(lineHeight, textSize.Y)));
        CellItemDrawn();
        var drawList = ImGui.GetWindowDrawList();
        StateMark(drawList, state, min + new Vector2(0f, (lineHeight - mark) * 0.5f), mark);

        DrawWrapped(drawList, min + new Vector2(mark + gap, 0f), Style.Text, text, wrap, text);
    }
}
