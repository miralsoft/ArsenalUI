using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>How a mitigation timeline is laid out.</summary>
public readonly struct MitTimelineOptions
{
    /// <summary>The defaults: horizontal, five pixels per second, no phases.</summary>
    public MitTimelineOptions()
    {
    }

    /// <summary>The length of a second along the time axis, in unscaled pixels.</summary>
    public float PixelsPerSecond { get; init; } = 5f;

    /// <summary>Time running down and one column per row of the plan, instead of time running right.</summary>
    public bool Vertical { get; init; }

    /// <summary>The phases of the fight, in time order, each drawn as a band with its name; null for none.</summary>
    public IReadOnlyList<MitPhase>? Phases { get; init; }

    /// <summary>
    /// The height of a vertical timeline's scrolling area in unscaled pixels; 0 to fill the room
    /// left in the window or card down to its bottom, never below 200 pixels.
    /// </summary>
    public float Height { get; init; } = 420f;

    /// <summary>
    /// Whether the times of mechanics and actions count from the start of their phase
    /// (<see cref="MitMechanic.Phase"/>, <see cref="MitAction.Phase"/>), as a server that times each
    /// phase on its own sends them. The phases then stand one after the other on one timeline, and
    /// its times read from each phase's start. Keep the lists between frames: they are converted once.
    /// </summary>
    public bool PhaseTimes { get; init; }
}

public sealed partial class ArFrame
{
    private const int MitLabelRows = 4;

    // The label row of each mechanic, grown to the longest list drawn, never shrunk (UI-05).
    private int[] mitRows = new int[32];

    // What the pointer is over in the timeline drawn now, shown as one tooltip at its end.
    private MitMechanic? mitTipMechanic;
    private MitAction? mitTipAction;
    private bool mitTipEarly;

    /// <summary>
    /// A mitigation plan over time, horizontal, five pixels per second; see the overload with
    /// <see cref="MitTimelineOptions"/>.
    /// </summary>
    public void MitigationTimeline(string id, IReadOnlyList<MitMechanic> mechanics, IReadOnlyList<MitLane> lanes, float duration, float pixelsPerSecond = 5f) =>
        MitigationTimeline(id, mechanics, lanes, duration, new MitTimelineOptions { PixelsPerSecond = pixelsPerSecond });

    /// <summary>
    /// A mitigation plan over time: the mechanics as lines in the colour of their kind with their
    /// names staggered so none overlaps another or the time scale, each name shortened with "..."
    /// where there is no room and shown in full on hover; the actions of each row as icons with
    /// their effect as a bar and their cooldown as a faint bar, a use before the cooldown has run
    /// in the danger colour; phases as bands with their names; times before the pull counted
    /// negative. Horizontal with a horizontal scrollbar, or vertical with one column per row.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="mechanics">The mechanics, in time order.</param>
    /// <param name="lanes">The rows of the plan, usually one per player or job.</param>
    /// <param name="duration">The length of the fight in seconds.</param>
    /// <param name="options">Orientation, scale and phases.</param>
    public void MitigationTimeline(string id, IReadOnlyList<MitMechanic> mechanics, IReadOnlyList<MitLane> lanes, float duration, MitTimelineOptions options)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(mechanics);
        ArgumentNullException.ThrowIfNull(lanes);
        ThrowIfClosed();
        mitPhaseCount = 0;
        if (options.PhaseTimes && options.Phases is { Count: > 0 } relative)
        {
            var converted = ToPullTimes(mechanics, lanes, relative);
            mechanics = converted.Mechanics;
            lanes = converted.Lanes;
            options = options with { Phases = converted.Phases };
            duration = MathF.Max(duration, converted.End);
            mitPhaseCount = converted.Phases.Length;
            mitPhaseStarts = converted.Starts;
        }

        // Times before the pull move the start left, to the next ten seconds below the earliest.
        var start = 0f;
        for (var m = 0; m < mechanics.Count; m++)
        {
            start = MathF.Min(start, mechanics[m].Time);
        }

        for (var l = 0; l < lanes.Count; l++)
        {
            for (var a = 0; a < lanes[l].Actions.Count; a++)
            {
                start = MathF.Min(start, lanes[l].Actions[a].Time);
            }
        }

        if (options.Phases is { } phases)
        {
            for (var p = 0; p < phases.Count; p++)
            {
                start = MathF.Min(start, phases[p].Start);
            }
        }

        start = MathF.Floor(start / 10f) * 10f;
        var end = MathF.Max(duration, start + 10f);
        if (mitRows.Length < mechanics.Count)
        {
            mitRows = new int[mechanics.Count];
        }

        ImGui.PushID(id);
        if (options.Vertical)
        {
            VerticalTimeline(mechanics, lanes, start, end, options);
        }
        else
        {
            HorizontalTimeline(mechanics, lanes, start, end, options);
        }

        ImGui.PopID();
    }

    private void HorizontalTimeline(IReadOnlyList<MitMechanic> mechanics, IReadOnlyList<MitLane> lanes, float start, float end, MitTimelineOptions options)
    {
        var width = AvailableWidth();
        Span<char> name = stackalloc char[MaxStackText];
        Span<char> label = stackalloc char[MaxStackText];
        var lineHeight = ImGui.GetTextLineHeight();
        float smallHeight;
        using (Font(FontRole.Small))
        {
            smallHeight = ImGui.GetTextLineHeight();
        }

        var scale = Px(options.PixelsPerSecond);
        var gap = Px(Style.SpaceUnit * 2f);

        // Each mechanic's name goes to the first label row where it fits after the one before.
        Span<float> rowEnds = stackalloc float[MitLabelRows];
        rowEnds.Fill(float.MinValue);
        var rows = 1;
        using (Font(FontRole.Small))
        {
            for (var m = 0; m < mechanics.Count; m++)
            {
                var at = (mechanics[m].Time - start) * scale;
                var row = PickLabelRow(rowEnds, at, gap);
                mitRows[m] = row;
                rowEnds[row] = MathF.Max(rowEnds[row], at + Px(3f) + SafeText.Size(mechanics[m].Name).X);
                rows = Math.Max(rows, row + 1);
            }
        }

        var hasPhases = options.Phases is { Count: > 0 };
        var phaseRow = hasPhases ? smallHeight + Px(Style.SpaceUnit * 2f) : 0f;
        var labelsTop = phaseRow;
        var timeTop = labelsTop + (rows * smallHeight) + Px(Style.SpaceUnit);
        var header = timeTop + smallHeight + Px(Style.SpaceUnit * 2f);
        var laneHeight = lineHeight + Px(14f);
        var labelWidth = MathF.Min(Px(150f), width * 0.3f);
        var scrollbar = ImGui.GetStyle().ScrollbarSize;
        var height = header + (lanes.Count * laneHeight) + scrollbar + Px(4f);
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();

        // The fixed column of row names.
        for (var l = 0; l < lanes.Count; l++)
        {
            var top = min.Y + header + (l * laneHeight);
            var x = min.X;
            if (lanes[l].IconId is { } icon)
            {
                DrawGameIcon(drawList, icon, new Vector2(x, top + ((laneHeight - lineHeight) * 0.5f)), lineHeight, null);
                x += lineHeight + Px(Style.SpaceUnit * 2f);
            }

            Ellipsize(lanes[l].Label, min.X + labelWidth - Px(6f) - x, name, out var shown);
            SafeText.Draw(drawList, new Vector2(x, top + ((laneHeight - lineHeight) * 0.5f)), Style.Text, shown);
        }

        ImGui.SetCursorScreenPos(new Vector2(min.X + labelWidth, min.Y));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        if (ImGui.BeginChild("##timeline", new Vector2(width - labelWidth, height), false, ImGuiWindowFlags.HorizontalScrollbar))
        {
            var origin = ImGui.GetCursorScreenPos();
            var span = (end - start) * scale;

            // Room for half an icon before the start and after the end, so an action there is whole.
            var iconSide = lineHeight + Px(2f);
            var lead = (iconSide * 0.5f) + Px(3f);
            var right = origin.X + lead + span;
            ImGui.Dummy(new Vector2(lead + span + MathF.Max(lead, Px(18f)), height - scrollbar - Px(4f)));
            var list = ImGui.GetWindowDrawList();
            var mouse = ImGui.GetIO().MousePos;
            var hovered = ImGui.IsWindowHovered();
            var bottom = origin.Y + header + (lanes.Count * laneHeight);
            float X(float seconds) => origin.X + lead + ((seconds - start) * scale);

            if (options.Phases is { } phases)
            {
                for (var p = 0; p < phases.Count; p++)
                {
                    var from = X(MathF.Max(start, phases[p].Start));
                    var to = p + 1 < phases.Count ? X(phases[p + 1].Start) : right;
                    PhaseBand(list, phases[p].Name, p, new Vector2(from, origin.Y), new Vector2(to, bottom), vertical: false);
                }
            }

            Span<char> time = stackalloc char[10];
            using (Font(FontRole.Small))
            {
                // The time scale, every ten seconds, labelled every thirty, in its own row under the names.
                Span<float> ticks = stackalloc float[MitMaxTicks];
                Span<bool> majors = stackalloc bool[MitMaxTicks];
                var tickCount = MitTicks(start, end, ticks, majors);
                for (var t = 0; t < tickCount; t++)
                {
                    var s = ticks[t];
                    var x = X(s);
                    var major = majors[t];
                    list.AddLine(new Vector2(x, origin.Y + header - Px(4f)), new Vector2(x, bottom), major ? Style.Rule : PackedColor.Fade(Style.Rule, 0.4f), 1f);
                    if (major)
                    {
                        var w = FormatSignedTime(LocalTime(s), time);
                        SafeText.Draw(list, new Vector2(x + Px(2f), origin.Y + timeTop), Style.TextMuted, time[..w]);
                    }
                }

                for (var m = 0; m < mechanics.Count; m++)
                {
                    var mechanic = mechanics[m];
                    var x = X(mechanic.Time);
                    var row = mitRows[m];
                    var labelY = origin.Y + labelsTop + (row * smallHeight);
                    var ink = MechanicColor(mechanic);
                    list.AddLine(new Vector2(x, labelY), new Vector2(x, bottom), ink, Px(mechanic.Heavy || mechanic.Kind != MechanicKind.Other ? 1.5f : 1f));

                    // The room to the next name in the same row, and never past the end of the scale.
                    var room = right - x - Px(3f);
                    for (var n = m + 1; n < mechanics.Count; n++)
                    {
                        if (mitRows[n] == row)
                        {
                            room = MathF.Min(room, X(mechanics[n].Time) - x - gap);
                            break;
                        }
                    }

                    var cut = Ellipsize(mechanic.Name, MathF.Max(Px(12f), room), label, out var shown);
                    var at = new Vector2(x + Px(3f), labelY);
                    SafeText.Draw(list, at, ink, shown);
                    var size = SafeText.Size(shown);
                    if (hovered && (cut || mechanic.Name.Length > 0) && mouse.X >= at.X - Px(3f) && mouse.X < at.X + size.X && mouse.Y >= at.Y && mouse.Y < at.Y + size.Y)
                    {
                        mitTipMechanic = mechanic;
                    }
                }
            }

            for (var l = 0; l < lanes.Count; l++)
            {
                var top = origin.Y + header + (l * laneHeight);
                list.AddLine(new Vector2(origin.X, top + laneHeight), new Vector2(right + Px(6f), top + laneHeight), Style.Rule, 1f);
                var actions = lanes[l].Actions;
                for (var a = 0; a < actions.Count; a++)
                {
                    var action = actions[a];
                    var tooEarly = UsedTooEarly(actions, a);
                    var x = X(action.Time);
                    var barY = top + laneHeight - Px(7f);
                    list.AddRectFilled(new Vector2(x, barY), new Vector2(X(action.Time + action.Cooldown), barY + Px(3f)), PackedColor.Fade(Style.TextFaint, 0.3f), Px(1.5f));
                    list.AddRectFilled(new Vector2(x, barY), new Vector2(X(action.Time + action.Duration), barY + Px(3f)), tooEarly ? Style.Danger.Fill : Style.House.Fill, Px(1.5f));
                    ActionIcon(list, action, tooEarly, new Vector2(x - (iconSide * 0.5f), top + Px(2f)), iconSide, hovered, mouse, time);
                }
            }

            MitTooltip(time);
        }

        ImGui.EndChild();
        ImGui.PopStyleColor();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, height));
    }

    private void VerticalTimeline(IReadOnlyList<MitMechanic> mechanics, IReadOnlyList<MitLane> lanes, float start, float end, MitTimelineOptions options)
    {
        var width = AvailableWidth();
        Span<char> name = stackalloc char[MaxStackText];
        Span<char> label = stackalloc char[MaxStackText];
        var lineHeight = ImGui.GetTextLineHeight();
        float smallHeight;
        using (Font(FontRole.Small))
        {
            smallHeight = ImGui.GetTextLineHeight();
        }

        var scale = Px(options.PixelsPerSecond);
        var gap = Px(Style.SpaceUnit);

        // Names of mechanics close in time go to the next column, as the rows do lying down.
        Span<float> columnEnds = stackalloc float[MitLabelRows];
        columnEnds.Fill(float.MinValue);
        var columns = 1;
        for (var m = 0; m < mechanics.Count; m++)
        {
            var at = ((mechanics[m].Time - start) * scale) - (smallHeight * 0.5f);
            var column = PickLabelRow(columnEnds, at, gap);
            mitRows[m] = column;
            columnEnds[column] = MathF.Max(columnEnds[column], at + smallHeight);
            columns = Math.Max(columns, column + 1);
        }

        // The time column holds the times and, under them, the phases' names; nothing crosses it.
        float timeColumn;
        using (Font(FontRole.Small))
        {
            timeColumn = SafeText.Size("-00:00").X;
            if (options.Phases is { } named)
            {
                for (var p = 0; p < named.Count; p++)
                {
                    timeColumn = MathF.Max(timeColumn, MathF.Min(SafeText.Size(named[p].Name).X, Px(110f)));
                }
            }

            timeColumn += Px(Style.SpaceUnit * 3f);
        }

        var labelColumn = MathF.Min(Px(130f), width * 0.22f);
        var lanesLeft = timeColumn + (columns * labelColumn);
        var laneWidth = MathF.Max(lineHeight + Px(16f), (width - lanesLeft - ImGui.GetStyle().ScrollbarSize) / MathF.Max(1, lanes.Count));
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();

        // The fixed row of column names above the scrolling time.
        var headerHeight = lineHeight + Px(Style.SpaceUnit * 3f);
        for (var l = 0; l < lanes.Count; l++)
        {
            var left = min.X + lanesLeft + (l * laneWidth);
            var x = left + Px(4f);
            if (lanes[l].IconId is { } icon)
            {
                DrawGameIcon(drawList, icon, new Vector2(x, min.Y + Px(Style.SpaceUnit)), lineHeight, null);
                x += lineHeight + Px(Style.SpaceUnit);
            }

            Ellipsize(lanes[l].Label, left + laneWidth - Px(4f) - x, name, out var shown);
            SafeText.Draw(drawList, new Vector2(x, min.Y + Px(Style.SpaceUnit)), Style.Text, shown);
        }

        drawList.AddLine(new Vector2(min.X, min.Y + headerHeight - Px(1f)), new Vector2(min.X + width, min.Y + headerHeight - Px(1f)), Style.Rule, 1f);
        ImGui.SetCursorScreenPos(min + new Vector2(0f, headerHeight));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        var downHeight = options.Height > 0f ? Px(options.Height) : MathF.Max(Px(200f), ImGui.GetContentRegionAvail().Y);
        if (ImGui.BeginChild("##timeline-down", new Vector2(width, downHeight), false, ImGuiWindowFlags.None))
        {
            var origin = ImGui.GetCursorScreenPos();
            var span = (end - start) * scale;

            // Room for half an icon, and for a name above its line, before the start; half an icon after the end.
            var iconSide = lineHeight + Px(2f);
            var half = (iconSide * 0.5f) + Px(3f);
            var lead = MathF.Max(half, smallHeight + Px(3f));
            var bottom = origin.Y + lead + span;
            ImGui.Dummy(new Vector2(1f, lead + span + MathF.Max(half, Px(18f))));
            var list = ImGui.GetWindowDrawList();
            var mouse = ImGui.GetIO().MousePos;
            var hovered = ImGui.IsWindowHovered();
            var right = origin.X + lanesLeft + (lanes.Count * laneWidth);
            float Y(float seconds) => origin.Y + lead + ((seconds - start) * scale);

            if (options.Phases is { } phases)
            {
                for (var p = 0; p < phases.Count; p++)
                {
                    var from = Y(MathF.Max(start, phases[p].Start));
                    var to = p + 1 < phases.Count ? Y(phases[p + 1].Start) : bottom;
                    // The band and its line start right of the time column; the name stands in that
                    // column under the phase's start, never across the lanes.
                    PhaseBand(list, phases[p].Name, p, new Vector2(origin.X + timeColumn, from), new Vector2(right, to), vertical: true);
                    using var small = Font(FontRole.Small);
                    Ellipsize(phases[p].Name, timeColumn - Px(Style.SpaceUnit * 2f), label, out var phaseName);
                    PhaseLabel(list, new Vector2(origin.X + Px(4f), from + (smallHeight * 0.6f)), phaseName);
                }
            }

            Span<char> time = stackalloc char[10];
            using (Font(FontRole.Small))
            {
                Span<float> ticks = stackalloc float[MitMaxTicks];
                Span<bool> majors = stackalloc bool[MitMaxTicks];
                var tickCount = MitTicks(start, end, ticks, majors);
                for (var t = 0; t < tickCount; t++)
                {
                    var s = ticks[t];
                    var y = Y(s);
                    var major = majors[t];
                    list.AddLine(new Vector2(origin.X + timeColumn, y), new Vector2(right, y), major ? Style.Rule : PackedColor.Fade(Style.Rule, 0.4f), 1f);
                    if (major)
                    {
                        var w = FormatSignedTime(LocalTime(s), time);
                        SafeText.Draw(list, new Vector2(origin.X, y - (smallHeight * 0.5f)), Style.TextMuted, time[..w]);
                    }
                }

                for (var m = 0; m < mechanics.Count; m++)
                {
                    var mechanic = mechanics[m];
                    var y = Y(mechanic.Time);
                    var columnLeft = origin.X + timeColumn + (mitRows[m] * labelColumn);
                    var ink = MechanicColor(mechanic);
                    list.AddLine(new Vector2(columnLeft, y), new Vector2(right, y), ink, Px(mechanic.Heavy || mechanic.Kind != MechanicKind.Other ? 1.5f : 1f));
                    var cut = Ellipsize(mechanic.Name, labelColumn - Px(6f), label, out var shown);
                    var at = new Vector2(columnLeft + Px(2f), y - smallHeight - Px(1f));
                    var size = SafeText.Size(shown);
                    list.AddRectFilled(at - new Vector2(Px(2f), 0f), at + size + new Vector2(Px(2f), 0f), Style.Window);
                    SafeText.Draw(list, at, ink, shown);
                    if (hovered && (cut || mechanic.Name.Length > 0) && mouse.X >= at.X && mouse.X < at.X + size.X && mouse.Y >= at.Y && mouse.Y < at.Y + size.Y)
                    {
                        mitTipMechanic = mechanic;
                    }
                }
            }

            for (var l = 0; l < lanes.Count; l++)
            {
                var left = origin.X + lanesLeft + (l * laneWidth);
                list.AddLine(new Vector2(left, origin.Y), new Vector2(left, bottom), Style.Rule, 1f);
                var actions = lanes[l].Actions;
                for (var a = 0; a < actions.Count; a++)
                {
                    var action = actions[a];
                    var tooEarly = UsedTooEarly(actions, a);
                    var y = Y(action.Time);

                    // The bars right beside the icon they belong to, however wide the lane is.
                    var barX = left + Px(4f) + iconSide + Px(3f);
                    list.AddRectFilled(new Vector2(barX, y), new Vector2(barX + Px(3f), Y(action.Time + action.Cooldown)), PackedColor.Fade(Style.TextFaint, 0.3f), Px(1.5f));
                    list.AddRectFilled(new Vector2(barX, y), new Vector2(barX + Px(3f), Y(action.Time + action.Duration)), tooEarly ? Style.Danger.Fill : Style.House.Fill, Px(1.5f));
                    ActionIcon(list, action, tooEarly, new Vector2(left + Px(4f), y - (iconSide * 0.5f)), iconSide, hovered, mouse, time);
                }
            }

            MitTooltip(time);
        }

        ImGui.EndChild();
        ImGui.PopStyleColor();
    }

    /// <summary>The first label row whose last name ends before <paramref name="at"/>; the least crowded where none does.</summary>
    private static int PickLabelRow(Span<float> rowEnds, float at, float gap)
    {
        var least = 0;
        for (var r = 0; r < rowEnds.Length; r++)
        {
            if (rowEnds[r] + gap <= at)
            {
                return r;
            }

            if (rowEnds[r] < rowEnds[least])
            {
                least = r;
            }
        }

        return least;
    }

    /// <summary>A phase: a band, every other one shaded, a line in the house colour at its start and its name.</summary>
    private void PhaseBand(ImDrawListPtr list, string name, int index, Vector2 min, Vector2 max, bool vertical)
    {
        if (index % 2 == 1)
        {
            list.AddRectFilled(min, max, PackedColor.Fade(Style.Card, 0.6f));
        }

        // The boundary: a strong line in the house colour with a soft edge on the phase's side, so two
        // phases one after the other never read as one.
        var line = Px(3f);
        var edge = PackedColor.Fade(Style.House.Fill, 0.25f);
        if (vertical)
        {
            list.AddRectFilled(min, new Vector2(max.X, min.Y + Px(8f)), edge);
            list.AddLine(min, new Vector2(max.X, min.Y), Style.House.Fill, line);
        }
        else
        {
            list.AddRectFilled(min, new Vector2(min.X + Px(8f), max.Y), edge);
            list.AddLine(min, new Vector2(min.X, max.Y), Style.House.Fill, line);
        }

        if (vertical)
        {
            // Lying down, the name is drawn by the caller in the time column.
            return;
        }

        using var font = Font(FontRole.Small);
        Span<char> label = stackalloc char[MaxStackText];
        var room = max.X - min.X - Px(8f);
        Ellipsize(name, MathF.Max(Px(12f), room), label, out var shown);
        var at = min + new Vector2(Px(6f), Px(2f));
        PhaseLabel(list, at, shown);
    }

    private uint MechanicColor(MitMechanic mechanic) => mechanic.Kind switch
    {
        MechanicKind.Raidwide => Style.Danger.Text,
        MechanicKind.TankBuster => Style.Wait.Text,
        MechanicKind.Spread => Style.AccentText,
        MechanicKind.Stack => Style.Ok.Text,
        _ => mechanic.Heavy ? Style.Danger.Text : Style.TextSecondary,
    };

    private void MechanicTooltip(MitMechanic mechanic, Span<char> time)
    {
        BeginThemedTooltip(360f);
        SafeText.Unformatted(mechanic.Name);
        var w = FormatSignedTime(LocalTime(mechanic.Time), time);
        ImGui.PushStyleColor(ImGuiCol.Text, Style.TextMuted);
        SafeText.Unformatted(time[..w]);
        ImGui.PopStyleColor();
        EndThemedTooltip();
    }

    private static bool UsedTooEarly(IReadOnlyList<MitAction> actions, int index)
    {
        var action = actions[index];
        for (var b = 0; b < actions.Count; b++)
        {
            if (b != index && actions[b].IconId == action.IconId && actions[b].Time < action.Time && action.Time < actions[b].Time + actions[b].Cooldown)
            {
                return true;
            }
        }

        return false;
    }

    private void ActionIcon(ImDrawListPtr list, MitAction action, bool tooEarly, Vector2 iconMin, float iconSide, bool hovered, Vector2 mouse, Span<char> time)
    {
        DrawGameIcon(list, action.IconId, iconMin, iconSide, null);
        if (tooEarly)
        {
            list.AddRect(iconMin, iconMin + new Vector2(iconSide), Style.Danger.Text, 0f, ImDrawFlags.None, Px(2f));
        }

        if (hovered && mouse.X >= iconMin.X && mouse.X < iconMin.X + iconSide && mouse.Y >= iconMin.Y && mouse.Y < iconMin.Y + iconSide)
        {
            mitTipAction = action;
            mitTipEarly = tooEarly;
        }
    }

    // The one tooltip of the timeline this frame: the action under the pointer before a mechanic's
    // name, so two never begin in one frame (ImGui puts both into one window).
    private void MitTooltip(Span<char> time)
    {
        var mechanic = mitTipMechanic;
        var action = mitTipAction;
        var tooEarly = mitTipEarly;
        mitTipMechanic = null;
        mitTipAction = null;
        mitTipEarly = false;
        if (action is null)
        {
            if (mechanic is not null)
            {
                MechanicTooltip(mechanic, time);
            }

            return;
        }

        {
            BeginThemedTooltip(360f);
            SafeText.Unformatted(action.Name);
            var w = FormatSignedTime(LocalTime(action.Time), time);
            ImGui.PushStyleColor(ImGuiCol.Text, Style.TextMuted);
            SafeText.Unformatted(time[..w]);
            ImGui.PopStyleColor();
            if (tooEarly)
            {
                ImGui.PushStyleColor(ImGuiCol.Text, Style.Danger.Text);
                SafeText.Unformatted(host.Texts.MitTooEarly);
                ImGui.PopStyleColor();
            }

            EndThemedTooltip();
        }
    }

    /// <summary>Seconds as "m:ss", with a minus before the pull; returns the length written.</summary>
    private static int FormatSignedTime(float seconds, Span<char> into)
    {
        var written = 0;
        var whole = (int)MathF.Round(seconds);
        if (whole < 0)
        {
            into[written++] = '-';
            whole = -whole;
        }

        (whole / 60).TryFormat(into[written..], out var w, provider: CultureInfo.InvariantCulture);
        written += w;
        into[written++] = ':';
        Two(into, written, whole % 60);
        return written + 2;
    }
}

public sealed partial class ArFrame
{
    /// <summary>A phase's name as a header on a small plate in the house colour, so it reads as the start of something.</summary>
    private void PhaseLabel(ImDrawListPtr list, Vector2 at, ReadOnlySpan<char> name)
    {
        var size = SafeText.Size(name);
        var pad = new Vector2(Px(4f), Px(1f));
        list.AddRectFilled(at - pad, at + size + pad, Style.House.Fill, Px(3f));
        SafeText.Draw(list, at, Style.House.Text, name);
    }
}
