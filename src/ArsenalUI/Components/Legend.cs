using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>The symbol of a legend entry: the same marks the components draw, never a colour named in words.</summary>
public enum LegendSymbol
{
    /// <summary>A tick: done, ready, owned.</summary>
    Check,

    /// <summary>A clock: waiting, later.</summary>
    Clock,

    /// <summary>A cross: missing, failed.</summary>
    Cross,

    /// <summary>A filled step or diamond: reached.</summary>
    Filled,

    /// <summary>An outlined step or diamond: not yet.</summary>
    Outlined,

    /// <summary>A round dot in the entry's colour, as calendar marks are.</summary>
    Dot,

    /// <summary>A small square in the entry's colour, as bars and areas of a chart are.</summary>
    Swatch,

    /// <summary>A box: owned, not in use, as <see cref="BadgeState.Owned"/>.</summary>
    Owned,

    /// <summary>A dash: already the best, as <see cref="BadgeState.Best"/>.</summary>
    Best,

    /// <summary>A filled circle, as a held stage of a stage track.</summary>
    StageHeld,

    /// <summary>A ring with a tick, as a ticked stage of a stage track.</summary>
    StageTicked,

    /// <summary>A grey ring, as a missing stage of a stage track.</summary>
    StageMissing,
}

/// <summary>One entry of a <see cref="ArFrame.Legend"/>.</summary>
/// <param name="Symbol">The symbol.</param>
/// <param name="Label">What it means.</param>
/// <param name="Color">The symbol's colour, or null for the colour its symbol has in the components.</param>
/// <remarks>
/// A state the components draw (a <see cref="BadgeState"/>, a stage of a stage track) is explained
/// with <see cref="FromState"/> or <see cref="FromStage"/>, which draw it through the components' own
/// code, so the legend and the line never differ; never redrawn with <see cref="FromDrawing"/>.
/// The other factories are for what is not a state.
/// </remarks>
public readonly record struct LegendEntry(LegendSymbol Symbol, string Label, uint? Color = null)
{
    /// <summary>The state whose mark the entry shows, or null.</summary>
    public BadgeState? State { get; init; }

    /// <summary>How the state's mark is drawn: as in a state line, or on a disc as on the gear tiles.</summary>
    public StateMarkStyle StateStyle { get; init; }

    /// <summary>The stage of a stage track the entry shows, or null.</summary>
    public StageState? Stage { get; init; }

    /// <summary>A FontAwesome icon as the symbol, or null.</summary>
    public FontAwesomeIcon? Icon { get; init; }

    /// <summary>A game icon as the symbol, by id, or null.</summary>
    public uint? GameIcon { get; init; }

    /// <summary>The plugin's own drawing of the symbol, or null.</summary>
    public LegendDrawing? Drawing { get; init; }

    /// <summary>An entry for a state, drawn exactly as the components draw it.</summary>
    public static LegendEntry FromState(BadgeState state, string label, StateMarkStyle style = StateMarkStyle.Line) =>
        new(LegendSymbol.Check, label) { State = state, StateStyle = style };

    /// <summary>An entry for a stage of a stage track, drawn as the track draws it.</summary>
    public static LegendEntry FromStage(StageState stage, string label) => new(LegendSymbol.Check, label) { Stage = stage };

    /// <summary>An entry with a FontAwesome icon, in <paramref name="color"/> or the muted text colour.</summary>
    public static LegendEntry FromIcon(FontAwesomeIcon icon, string label, uint? color = null) => new(LegendSymbol.Check, label, color) { Icon = icon };

    /// <summary>An entry with a game icon.</summary>
    public static LegendEntry FromGameIcon(uint iconId, string label) => new(LegendSymbol.Check, label) { GameIcon = iconId };

    /// <summary>An entry the plugin draws itself, for a symbol that is neither a state nor an icon.</summary>
    public static LegendEntry FromDrawing(LegendDrawing drawing, string label, uint? color = null) => new(LegendSymbol.Check, label, color) { Drawing = drawing };
}

/// <summary>How a state's mark is drawn in a legend.</summary>
public enum StateMarkStyle
{
    /// <summary>As in a state line: the glyph in the state's colour.</summary>
    Line,

    /// <summary>As on the gear tiles: the glyph on a disc in the state's fill.</summary>
    Disc,
}

/// <summary>Draws a legend symbol of the plugin's own into the square at <paramref name="min"/>.</summary>
/// <param name="drawList">Where to draw.</param>
/// <param name="min">The top left of the symbol's square.</param>
/// <param name="size">The side of the square.</param>
/// <param name="color">The entry's colour, or the muted text colour when it has none.</param>
public delegate void LegendDrawing(ImDrawListPtr drawList, Vector2 min, float size, uint color);

public sealed partial class ArFrame
{
    /// <summary>
    /// A legend: symbol and label pairs in a quiet frame sized to its content, wrapping at the
    /// available width. It never reacts to the pointer, so nothing in it looks clickable.
    /// </summary>
    /// <param name="entries">The symbols and what they mean.</param>
    public void Legend(IReadOnlyList<LegendEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ThrowIfClosed();
        if (SuppressedBySearch || entries.Count == 0)
        {
            return;
        }

        using var font = Font(FontRole.Small);
        var lineHeight = ImGui.GetTextLineHeight();
        var pad = new Vector2(Px(Style.SpaceUnit * 3f), Px(Style.SpaceUnit * 1.5f));
        var gap = Px(Style.SpaceUnit * 4f);
        var mark = lineHeight * 0.8f;
        var limit = AvailableWidth() - (pad.X * 2f);

        // Lay out first, so the frame can be drawn behind the entries at its real size.
        var min = ImGui.GetCursorScreenPos();
        var x = 0f;
        var rows = 1;
        var widest = 0f;
        for (var i = 0; i < entries.Count; i++)
        {
            var width = mark + Px(Style.SpaceUnit * 1.5f) + ImGui.CalcTextSize(entries[i].Label).X;
            if (x > 0f && x + gap + width > limit)
            {
                widest = MathF.Max(widest, x);
                x = 0f;
                rows++;
            }

            x += (x > 0f ? gap : 0f) + width;
        }

        widest = MathF.Max(widest, x);
        var rowHeight = lineHeight + Px(Style.SpaceUnit);
        var size = new Vector2(widest + (pad.X * 2f), (rows * rowHeight) - Px(Style.SpaceUnit) + (pad.Y * 2f));
        ImGui.Dummy(size);
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner), Style.Field, Style.Rule, Px(Style.LineWidth));

        x = 0f;
        var y = 0f;
        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var width = mark + Px(Style.SpaceUnit * 1.5f) + ImGui.CalcTextSize(entry.Label).X;
            if (x > 0f && x + gap + width > limit)
            {
                x = 0f;
                y += rowHeight;
            }

            x += x > 0f ? gap : 0f;
            var at = min + pad + new Vector2(x, y);
            LegendMark(drawList, entry, at + new Vector2(0f, (lineHeight - mark) * 0.5f), mark);
            drawList.AddText(at + new Vector2(mark + Px(Style.SpaceUnit * 1.5f), 0f), Style.TextSecondary, entry.Label);
            x += width;
        }
    }

    private void LegendMark(ImDrawListPtr drawList, LegendEntry entry, Vector2 min, float size)
    {
        var thickness = MathF.Max(1f, Px(1.6f));
        var center = min + new Vector2(size * 0.5f);
        if (entry.State is { } state)
        {
            if (entry.StateStyle == StateMarkStyle.Disc)
            {
                StateDisc(drawList, state, min + new Vector2(size * 0.05f), size * 0.8f);
            }
            else
            {
                StateMark(drawList, state, min, size);
            }

            return;
        }

        if (entry.Stage is { } stage)
        {
            StageMark(drawList, stage, center, size * 0.45f);
            return;
        }

        if (entry.Icon is { } icon)
        {
            DrawIcon(drawList, icon, center, entry.Color ?? Style.TextMuted);
            return;
        }

        if (entry.GameIcon is { } gameIcon)
        {
            DrawGameIcon(drawList, gameIcon, min, size, null);
            return;
        }

        if (entry.Drawing is { } drawing)
        {
            drawing(drawList, min, size, entry.Color ?? Style.TextMuted);
            return;
        }

        // The fixed symbols; those a state or stage also has are drawn through its code.
        if (entry.Color is null)
        {
            switch (entry.Symbol)
            {
                case LegendSymbol.Owned:
                    StateMark(drawList, BadgeState.Owned, min, size);
                    return;
                case LegendSymbol.Best:
                    StateMark(drawList, BadgeState.Best, min, size);
                    return;
                case LegendSymbol.StageHeld:
                    StageMark(drawList, StageState.Held, center, size * 0.45f);
                    return;
                case LegendSymbol.StageTicked:
                    StageMark(drawList, StageState.Ticked, center, size * 0.45f);
                    return;
                case LegendSymbol.StageMissing:
                    StageMark(drawList, StageState.Missing, center, size * 0.45f);
                    return;
            }
        }

        switch (entry.Symbol)
        {
            case LegendSymbol.Check:
                Glyphs.Check(drawList, min, size, entry.Color ?? Style.Ok.Text, thickness);
                break;
            case LegendSymbol.Clock:
                Glyphs.Clock(drawList, min, size, entry.Color ?? Style.Wait.Text, thickness * 0.8f);
                break;
            case LegendSymbol.Cross:
                Glyphs.Cross(drawList, min, size, entry.Color ?? Style.Danger.Text, thickness);
                break;
            case LegendSymbol.Filled:
                Glyphs.Diamond(drawList, min, size, entry.Color ?? Style.Accent.Fill, filled: true, thickness);
                break;
            case LegendSymbol.Outlined:
                Glyphs.Diamond(drawList, min, size, entry.Color ?? Style.TextMuted, filled: false, thickness);
                break;
            case LegendSymbol.Owned:
                Glyphs.Box(drawList, min, size, entry.Color ?? Style.Ok.Text, thickness);
                break;
            case LegendSymbol.Best:
                Glyphs.Dash(drawList, min, size, entry.Color ?? Style.TextMuted, thickness);
                break;
            case LegendSymbol.StageHeld:
                drawList.AddCircleFilled(min + new Vector2(size * 0.5f), size * 0.45f, entry.Color ?? Style.House.Fill, 20);
                break;
            case LegendSymbol.StageTicked:
                drawList.AddCircleFilled(min + new Vector2(size * 0.5f), size * 0.45f, Style.Window, 20);
                drawList.AddCircle(min + new Vector2(size * 0.5f), size * 0.45f, entry.Color ?? Style.House.Fill, 20, MathF.Max(1f, Px(1.5f)));
                Glyphs.Check(drawList, min + new Vector2(size * 0.25f), size * 0.5f, Style.HouseText, MathF.Max(1f, Px(1.3f)));
                break;
            case LegendSymbol.StageMissing:
                drawList.AddCircleFilled(min + new Vector2(size * 0.5f), size * 0.45f, Style.Field, 20);
                drawList.AddCircle(min + new Vector2(size * 0.5f), size * 0.45f, entry.Color ?? Style.Edge, 20, MathF.Max(1f, Px(1.2f)));
                break;
            case LegendSymbol.Swatch:
                drawList.AddRectFilled(min + new Vector2(size * 0.15f), min + new Vector2(size * 0.85f), entry.Color ?? Style.Accent.Fill, Px(1.5f));
                break;
            default:
                drawList.AddCircleFilled(min + new Vector2(size * 0.5f), size * 0.3f, entry.Color ?? Style.Accent.Fill);
                break;
        }
    }
}
