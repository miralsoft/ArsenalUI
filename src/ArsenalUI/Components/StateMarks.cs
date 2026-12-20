using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A state's mark as a state line draws it: its glyph in the state's text colour, "not yet" and
    /// "already the best" in the muted text colour, never red. Legends draw states through here too.
    /// </summary>
    internal void StateMark(ImDrawListPtr drawList, BadgeState state, Vector2 min, float size)
    {
        var ink = state is BadgeState.Neutral or BadgeState.Best ? Style.TextMuted : StateColors(state).Text;
        Glyphs.State(drawList, state, min, size, ink, MathF.Max(1f, Px(1.6f)));
    }

    /// <summary>A state's mark as the gear tiles draw it: the glyph on a disc in the state's fill, ringed in the window colour.</summary>
    internal void StateDisc(ImDrawListPtr drawList, BadgeState state, Vector2 min, float side)
    {
        var colors = StateColors(state);
        drawList.AddCircleFilled(min + new Vector2(side * 0.5f), side * 0.55f, colors.Fill);
        drawList.AddCircle(min + new Vector2(side * 0.5f), side * 0.55f, Style.Window, 0, Px(1.5f));
        Glyphs.State(drawList, state, min + new Vector2(side * 0.15f), side * 0.7f, colors.Text, MathF.Max(1f, Px(1.5f)));
    }

    /// <summary>A stage of a stage track: held filled in the house colour, ticked a ring with a tick, missing a grey ring.</summary>
    internal void StageMark(ImDrawListPtr drawList, StageState stage, Vector2 center, float radius)
    {
        switch (stage)
        {
            case StageState.Held:
                drawList.AddCircleFilled(center, radius, Style.House.Fill, 24);
                break;
            case StageState.Ticked:
                drawList.AddCircleFilled(center, radius, Style.Window, 24);
                drawList.AddCircle(center, radius, Style.House.Fill, 24, Px(2f));
                Glyphs.Check(drawList, center - new Vector2(radius * 0.5f), radius, Style.HouseText, Px(1.6f));
                break;
            default:
                drawList.AddCircleFilled(center, radius, Style.Field, 24);
                drawList.AddCircle(center, radius, Style.Edge, 24, Px(1.5f));
                break;
        }
    }
}
