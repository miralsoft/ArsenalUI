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
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var colors = state switch
        {
            BadgeState.Ok => Style.Ok,
            BadgeState.Wait or BadgeState.Partly => Style.Wait,
            BadgeState.Miss => Style.Miss,
            BadgeState.Danger => Style.Danger,
            _ => Style.Neutral,
        };

        // The icon in the state's own text colour; "not yet" in the muted text colour, never red.
        var ink = state == BadgeState.Neutral ? Style.TextMuted : colors.Text;
        var markMin = min + new Vector2(0f, (lineHeight - mark) * 0.5f);
        var thickness = MathF.Max(1f, Px(1.6f));
        switch (state)
        {
            case BadgeState.Ok:
                Glyphs.Check(drawList, markMin, mark, ink, thickness);
                break;
            case BadgeState.Wait:
                Glyphs.Clock(drawList, markMin, mark, ink, thickness * 0.85f);
                break;
            case BadgeState.Partly:
                Glyphs.HalfDiamond(drawList, markMin, mark, ink, thickness);
                break;
            case BadgeState.Miss:
                Glyphs.Cross(drawList, markMin, mark, ink, thickness);
                break;
            case BadgeState.Danger:
                Glyphs.Exclamation(drawList, markMin, mark, ink, thickness);
                break;
            default:
                Glyphs.Diamond(drawList, markMin, mark, ink, filled: false, thickness);
                break;
        }

        ImGui.SetCursorScreenPos(min + new Vector2(mark + gap, 0f));
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + MathF.Min(AvailableWidth(), ReadableLine));
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
    }
}
