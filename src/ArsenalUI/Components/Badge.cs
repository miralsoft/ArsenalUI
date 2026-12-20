using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The states a marker shows. Each has its own icon as well as its own colour (UI-03).</summary>
public enum BadgeState
{
    /// <summary>Not yet: grey by design, with a hollow diamond.</summary>
    Neutral,

    /// <summary>Done or available, with a tick.</summary>
    Ok,

    /// <summary>Waiting for something, with a clock.</summary>
    Wait,

    /// <summary>Missing, with a cross.</summary>
    Miss,

    /// <summary>An error, with an exclamation mark.</summary>
    Danger,

    /// <summary>Partly there, for example the right item with other materia: a half-filled diamond.</summary>
    Partly,

    /// <summary>Owned but not in use, for example an item you have that is not equipped: a box.</summary>
    Owned,

    /// <summary>Already the best there is, nothing to do: a dash, in the neutral colours.</summary>
    Best,
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A state marker: an icon and a short text on the state's fill. Markers share a minimum width
    /// from the theme so a column of them lines up; pass <paramref name="compact"/> to size it to
    /// its text instead.
    /// </summary>
    /// <param name="text">The text, for example "ready" or "2 missing".</param>
    /// <param name="state">The state, which picks icon and colours.</param>
    /// <param name="compact">Size to the text rather than to the theme's minimum width.</param>
    public void Badge(string text, BadgeState state, bool compact = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }


        var textSize = SafeText.Size(text);
        var pad = Px(Style.SpaceUnit * 2f);
        var icon = textSize.Y * 0.85f;
        var gap = Px(Style.SpaceUnit * 1.5f);
        var height = textSize.Y + Px(Style.SpaceUnit * 1.5f);
        var width = pad + icon + gap + textSize.X + pad;
        if (!compact)
        {
            width = MathF.Max(width, Px(Style.BadgeMinWidth));
        }

        // A line as high as a control, the badge on its centre: text, a "?" or a control beside it
        // share one centre line whether the badge comes first or after them.
        var size = new Vector2(width, height);
        var min = LineBox(size);

        var colors = StateColors(state);

        var drawList = ImGui.GetWindowDrawList();
        painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner), 0f, colors.Fill);

        var iconMin = new Vector2(min.X + pad, min.Y + ((height - icon) * 0.5f));
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        Glyphs.State(drawList, state, iconMin, icon, colors.Text, thickness);

        SafeText.Draw(drawList, new Vector2(iconMin.X + icon + gap, min.Y + ((height - textSize.Y) * 0.5f)), colors.Text, text);
    }
}

public sealed partial class ArFrame
{
    /// <summary>The colours of a state, the same in every component that shows one.</summary>
    private Core.Themes.ColorPair StateColors(BadgeState state) => state switch
    {
        BadgeState.Ok or BadgeState.Owned => Style.Ok,
        BadgeState.Wait or BadgeState.Partly => Style.Wait,
        BadgeState.Miss => Style.Miss,
        BadgeState.Danger => Style.Danger,
        _ => Style.Neutral,
    };
}
