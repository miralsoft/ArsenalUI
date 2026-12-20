using System.Globalization;
using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>How a <see cref="ArFrame.StageTrack(string, IReadOnlyList{StageState}, StageTrackOptions)"/> is drawn.</summary>
public readonly struct StageTrackOptions
{
    /// <summary>The defaults: stages of 26 pixels, no names, never collapsed.</summary>
    public StageTrackOptions()
    {
    }

    /// <summary>The stages' names, shown on hover; null for none.</summary>
    public IReadOnlyList<string>? Names { get; init; }

    /// <summary>The side of a stage in unscaled pixels; it shrinks to 22 where the room is short.</summary>
    public float Size { get; init; } = 26f;

    /// <summary>
    /// Whether the leading run of done stages may collapse into one element ("1-10" with a tick)
    /// where the room is short; a click on it shows every stage of this track.
    /// </summary>
    public bool Collapse { get; init; }

    /// <summary>How many done stages a run needs at least before it collapses.</summary>
    public int CollapseFrom { get; init; } = 3;
}

public sealed partial class ArFrame
{
    // The tracks the player expanded, by their id.
    private readonly HashSet<uint> stageTracksExpanded = [];

    /// <summary>
    /// Numbered stages joined by a line, for example the steps of a relic: held is filled in the
    /// house colour, ticked is a ring with a tick, missing is a grey ring; the name on hover.
    /// </summary>
    /// <returns>The stage clicked this frame, or -1.</returns>
    public int StageTrack(string id, IReadOnlyList<StageState> stages, IReadOnlyList<string>? names = null, float size = 26f) =>
        StageTrack(id, stages, new StageTrackOptions { Names = names, Size = size });

    /// <summary>
    /// <see cref="StageTrack(string, IReadOnlyList{StageState}, IReadOnlyList{string}, float)"/> that
    /// keeps to the room it has. Where the stages do not fit it, in this order: the lines between
    /// them shorten; with <see cref="StageTrackOptions.Collapse"/> the leading done stages become one
    /// element (a click shows them all again); the stages shrink to 22 pixels; only then the track,
    /// never the page, scrolls sideways. It never wraps.
    /// </summary>
    /// <returns>The stage clicked this frame, or -1.</returns>
    public int StageTrack(string id, IReadOnlyList<StageState> stages, StageTrackOptions options)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(stages);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var room = AvailableWidth();
        var side = Px(options.Size);
        var gap = Px(Style.SpaceUnit * 3f);
        var minGap = Px(4f);
        var minSide = MathF.Min(side, Px(22f));
        var count = stages.Count;

        // The leading run of done stages, and the element it collapses into.
        var done = 0;
        while (done < count && stages[done] != StageState.Missing)
        {
            done++;
        }

        Span<char> label = stackalloc char[48];
        var labelLength = 0;
        float Width(int items, float s, float g, float lead) => lead + (items * s) + (Math.Max(0, items - 1 + (lead > 0f ? 1 : 0)) * g);

        // 1: shorten the lines.
        var collapsed = 0;
        var lead = 0f;
        if (Width(count, side, gap, 0f) > room)
        {
            gap = count > 1 ? Math.Clamp((room - (count * side)) / (count - 1), minGap, gap) : gap;
        }

        // 2: collapse the leading done stages, unless the player opened this track.
        if (Width(count, side, gap, 0f) > room && options.Collapse && done >= Math.Max(1, options.CollapseFrom) && !stageTracksExpanded.Contains(key))
        {
            collapsed = done;
            labelLength = StageRunLabel(done, count, label);
            lead = StageRunWidth(label[..labelLength], side);
            gap = Px(Style.SpaceUnit * 3f);
            var shown = count - collapsed;
            if (Width(shown, side, gap, lead) > room)
            {
                gap = Math.Clamp((room - lead - (shown * side)) / Math.Max(1, shown), minGap, gap);
            }
        }

        // 3: smaller stages, never below 22 pixels.
        var items = count - collapsed;
        if (Width(items, side, gap, lead) > room && items > 0)
        {
            var spare = room - lead - (Math.Max(0, items - 1 + (lead > 0f ? 1 : 0)) * gap);
            side = Math.Clamp(spare / items, minSide, side);
            if (lead > 0f)
            {
                lead = StageRunWidth(label[..labelLength], side);
            }
        }

        var lineHeight = MathF.Max(ControlHeight, side);
        CentreOnLine(lineHeight);
        var total = Width(items, side, gap, lead);
        ImGui.PushID(id);

        // 4: the track alone scrolls sideways, never the page.
        var scrolls = total > room + 0.5f;
        if (scrolls)
        {
            ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
            ImGui.BeginChild("##track", new Vector2(room, lineHeight + ImGui.GetStyle().ScrollbarSize + Px(2f)), false, ImGuiWindowFlags.HorizontalScrollbar);
            ImGui.PopStyleColor();
        }

        var clicked = DrawStageTrack(key, stages, options, collapsed, label[..labelLength], lead, side, gap, lineHeight, total);
        if (scrolls)
        {
            ImGui.EndChild();
        }

        ImGui.PopID();
        return clicked;
    }

    private int DrawStageTrack(uint key, IReadOnlyList<StageState> stages, StageTrackOptions options, int collapsed, ReadOnlySpan<char> runLabel, float lead, float side, float gap, float lineHeight, float total)
    {
        var origin = ImGui.GetCursorScreenPos();
        var min = origin + new Vector2(0f, MathF.Round((lineHeight - side) * 0.5f));
        var drawList = ImGui.GetWindowDrawList();
        var clicked = -1;
        Span<char> number = stackalloc char[4];
        var x = min.X;
        if (collapsed > 0)
        {
            // The done stages as one element: a pill in the house colour with a tick and "1-10".
            var pillMin = new Vector2(x, min.Y);
            var pillMax = pillMin + new Vector2(lead, side);
            ImGui.SetCursorScreenPos(pillMin);
            if (Clickable("##run", pillMax - pillMin))
            {
                stageTracksExpanded.Add(key);
            }

            var hovered = ImGui.IsItemHovered();
            drawList.AddRectFilled(pillMin, pillMax, Style.House.Fill, side * 0.5f);
            if (hovered)
            {
                drawList.AddRect(pillMin - new Vector2(Px(2f)), pillMax + new Vector2(Px(2f)), Style.HouseText, (side * 0.5f) + Px(2f), ImDrawFlags.None, Px(1.5f));
                ShowTooltip(StageRunHint(collapsed));
            }

            var tick = side * 0.45f;
            var pad = side * 0.35f;
            Glyphs.Check(drawList, new Vector2(pillMin.X + pad, pillMin.Y + ((side - tick) * 0.5f)), tick, Style.House.Text, Px(1.6f));
            using (Font(FontRole.Small))
            {
                var textSize = ImGui.CalcTextSize(runLabel);
                drawList.AddText(new Vector2(pillMin.X + pad + tick + Px(Style.SpaceUnit * 1.5f), pillMin.Y + ((side - textSize.Y) * 0.5f)), Style.House.Text, runLabel);
            }

            x = pillMax.X + gap;
        }

        for (var i = collapsed; i < stages.Count; i++)
        {
            var center = new Vector2(x + (side * 0.5f), min.Y + (side * 0.5f));
            if (i > collapsed || collapsed > 0)
            {
                var before = i > 0 ? stages[i - 1] : StageState.Missing;
                var joined = before != StageState.Missing && stages[i] != StageState.Missing;
                drawList.AddLine(new Vector2(x - gap, center.Y), new Vector2(x, center.Y), joined ? Style.House.Fill : Style.Edge, Px(2f));
            }

            ImGui.SetCursorScreenPos(center - new Vector2(side * 0.5f));
            ImGui.PushID(i);
            if (Clickable("##stage", new Vector2(side)))
            {
                clicked = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var r = (side * 0.5f) - Px(1f);
            StageMark(drawList, stages[i], center, r);
            if (hovered)
            {
                drawList.AddCircle(center, r + Px(2f), Style.HouseText, 24, Px(1.5f));
                if (options.Names is { } names && i < names.Count)
                {
                    ShowTooltip(names[i]);
                }
            }

            if (stages[i] != StageState.Ticked)
            {
                (i + 1).TryFormat(number, out var written, provider: CultureInfo.InvariantCulture);
                using var font = Font(FontRole.Small);
                var textSize = ImGui.CalcTextSize(number[..written]);
                drawList.AddText(center - (textSize * 0.5f), stages[i] == StageState.Held ? Style.House.Text : Style.TextMuted, number[..written]);
            }

            x += side + gap;
        }

        ImGui.SetCursorScreenPos(origin);
        ImGui.Dummy(new Vector2(MathF.Max(0f, total), lineHeight));
        return clicked;
    }

    /// <summary>"1-10", or "14 of 14" when every stage is done, written into <paramref name="into"/>.</summary>
    private int StageRunLabel(int done, int count, Span<char> into)
    {
        if (done >= count)
        {
            return FormatCount(done, count, into);
        }

        var w = 0;
        into[w++] = '1';
        into[w++] = '-';
        done.TryFormat(into[w..], out var n, provider: CultureInfo.InvariantCulture);
        return w + n;
    }

    /// <summary>The width of the collapsed element: padding, the tick, a gap and its label.</summary>
    private float StageRunWidth(ReadOnlySpan<char> label, float side)
    {
        using var font = Font(FontRole.Small);
        return (side * 0.35f * 2f) + (side * 0.45f) + Px(Style.SpaceUnit * 1.5f) + ImGui.CalcTextSize(label).X;
    }

    // "Stages 1 to 10 done. Click to show every stage.", per count, made once.
    private readonly Dictionary<(string Language, int Done), string> stageRunHints = [];

    private string StageRunHint(int done)
    {
        if (!stageRunHints.TryGetValue((host.Texts.Language, done), out var text))
        {
            text = string.Format(CultureInfo.CurrentCulture, host.Texts.StagesCollapsed, done);
            stageRunHints[(host.Texts.Language, done)] = text;
        }

        return text;
    }
}
