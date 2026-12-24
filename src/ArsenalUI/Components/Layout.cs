using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>Closes a card grid at the end of its <c>using</c> block.</summary>
public readonly struct GridScope : IDisposable
{
    private readonly bool open;
    private readonly ScopeMark mark;

    internal GridScope(bool open)
    {
        this.open = open;
        mark = ScopeMark.Here();
    }

    /// <summary>Moves to the next cell; call it before drawing each cell's content.</summary>
    public void Cell()
    {
        if (open)
        {
            ImGui.TableNextColumn();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (open && mark.Return() && mark.Equals(ScopeMark.Here()))
        {
            ImGui.EndTable();
        }
    }
}

/// <summary>The two halves of a split pane; <see cref="Next"/> moves to the second.</summary>
public readonly struct SplitScope : IDisposable
{
    private readonly ArFrame? frame;

    internal SplitScope(ArFrame frame) => this.frame = frame;

    /// <summary>Ends the first half and starts the second, after the divider.</summary>
    public void Next() => frame?.SplitNext();

    /// <inheritdoc />
    public void Dispose() => frame?.EndSplit();
}

public sealed partial class ArFrame
{
    private readonly Dictionary<uint, bool> sections = [];
    private readonly Dictionary<uint, float> splitRatios = [];
    private uint splitId;
    private Vector2 splitMin;
    private Vector2 splitSize;
    private int splitStage;
    private ScopeMark splitMark;

    /// <summary>
    /// A collapsible section: a heading row with a chevron that turns as it opens. Returns whether
    /// it is open; draw its content only then. Its state is kept with the host.
    /// </summary>
    /// <param name="title">The heading; anything after "##" is identifier only, as in ImGui, and the whole string keeps the open state.</param>
    /// <param name="defaultOpen">Whether it starts open.</param>
    /// <param name="badge">A short text at the right end of the row, for example a count; null for none.</param>
    public bool Section(string title, bool defaultOpen = true, string? badge = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ThrowIfClosed();
        if (LeftOutBySearch())
        {
            // While the settings are searched every section is open, so its rows can match, and
            // its heading stays away: the matching rows stand without empty headings between them.
            return true;
        }


        var id = ImGui.GetID(title);
        if (!sections.TryGetValue(id, out var open))
        {
            open = defaultOpen;
            sections[id] = open;
        }

        SpaceBeforeSection();
        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        float height;
        using (Font(FontRole.Heading))
        {
            height = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 4f);
        }

        if (Clickable(title, new Vector2(width, height)))
        {
            open = !open;
            sections[id] = open;
        }

        var hovered = ImGui.IsItemHovered();
        var turn = Animate(id, open);
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), 0f, RowHover);
        }

        // The chevron points right when closed and down when open, turning in between.
        var size = height * 0.28f;
        var c = min + new Vector2(Px(Style.SpaceUnit * 3f) + (size * 0.5f), height * 0.5f);
        FoldChevron(drawList, c, size, turn, hovered ? Style.Text : Style.TextSecondary);

        Vector2 titleSize;
        var titleLeft = c.X + size + Px(Style.SpaceUnit * 3f);
        using (Font(FontRole.Heading))
        {
            var lineHeight = ImGui.GetTextLineHeight();
            ImGui.SetCursorScreenPos(new Vector2(titleLeft, min.Y + ((height - lineHeight) * 0.5f)));
            titleSize = Styled(Label.Visible(title), open ? Style.Title : Style.TextSecondary, Style.DisplayUpper);
        }

        if (badge is not null)
        {
            // Right after the title, where it is read with it, not lost at the far right.
            FoldBadge(drawList, new Vector2(titleLeft + titleSize.X + Px(Style.SpaceUnit * 3f), min.Y + (height * 0.5f)), badge);
        }

        drawList.AddLine(new Vector2(min.X, min.Y + height), new Vector2(min.X + width, min.Y + height), open ? Style.Rule : Core.Colors.PackedColor.Fade(Style.Rule, 0.5f), Px(Style.LineWidth));
        ImGui.SetCursorScreenPos(min + new Vector2(0f, height + Px(Style.SpaceUnit * 2f)));
        ImGui.Dummy(Vector2.Zero);
        return open;
    }

    /// <summary>
    /// A grid of cells as many columns wide as fit, each at least <paramref name="minCellWidth"/>.
    /// Call <see cref="GridScope.Cell"/> before each cell; cards inside fill their cell.
    /// </summary>
    /// <example><code>using (var grid = ar.Grid("stats", 220)) { foreach (var s in stats) { grid.Cell(); ar.StatTile(...); } }</code></example>
    public GridScope Grid(string id, float minCellWidth = 240f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var width = AvailableWidth();
        var gap = Px(Style.Gap);
        var columns = Math.Clamp((int)((width + gap) / (Px(minCellWidth) + gap)), 1, 12);
        ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new Vector2(gap * 0.5f));
        var open = ImGui.BeginTable(id, columns, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.NoPadOuterX);
        ImGui.PopStyleVar();
        return new GridScope(open);
    }

    /// <summary>
    /// Two panes side by side with a divider the player drags; the share of the first pane is kept
    /// with the host. Draw the first pane, call <see cref="SplitScope.Next"/>, draw the second.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="initialShare">The first pane's share of the width until the player drags.</param>
    /// <param name="height">The panes' height in unscaled pixels; 0 fills the remaining height.</param>
    public SplitScope Split(string id, float initialShare = 0.4f, float height = 0f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        if (splitStage != 0)
        {
            throw new InvalidOperationException("Split panes do not nest.");
        }

        splitId = ImGui.GetID(id);
        splitRatios.TryAdd(splitId, Math.Clamp(initialShare, 0.1f, 0.9f));

        splitMin = ImGui.GetCursorScreenPos();
        var avail = ImGui.GetContentRegionAvail();
        splitSize = new Vector2(avail.X, height > 0f ? Px(height) : MathF.Max(Px(120f), avail.Y));
        var first = new Vector2((splitSize.X * splitRatios[splitId]) - Px(4f), splitSize.Y);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.BeginChild(id, first, false, ImGuiWindowFlags.None);
        splitStage = 1;
        splitMark = ScopeMark.Here();
        return new SplitScope(this);
    }

    internal void SplitNext()
    {
        if (splitStage != 1)
        {
            return;
        }

        ImGui.EndChild();
        var share = splitRatios[splitId];
        var dividerX = splitMin.X + (splitSize.X * share);
        var grip = Px(8f);
        ImGui.SetCursorScreenPos(new Vector2(dividerX - (grip * 0.5f), splitMin.Y));
        ImGui.PushID((int)splitId);
        ImGui.InvisibleButton("##divider", new Vector2(grip, splitSize.Y));
        var hovered = ImGui.IsItemHovered();
        var active = ImGui.IsItemActive();
        ImGui.PopID();
        if (active)
        {
            share = Math.Clamp((ImGui.GetIO().MousePos.X - splitMin.X) / MathF.Max(1f, splitSize.X), 0.1f, 0.9f);
            splitRatios[splitId] = share;
        }

        if (hovered || active)
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeEw);
        }

        var drawList = ImGui.GetWindowDrawList();
        drawList.AddLine(new Vector2(dividerX, splitMin.Y), new Vector2(dividerX, splitMin.Y + splitSize.Y), active ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.Rule, Px(Style.LineWidth) * (hovered || active ? 2f : 1f));
        var knobCenter = new Vector2(dividerX, splitMin.Y + (splitSize.Y * 0.5f));
        Glyphs.Diamond(drawList, knobCenter - new Vector2(Px(5f)), Px(10f), hovered || active ? Style.Accent.Fill : Style.Edge, filled: true, 1f);

        ImGui.SetCursorScreenPos(new Vector2(dividerX + Px(4f), splitMin.Y));
        ImGui.BeginChild("##second", new Vector2(splitMin.X + splitSize.X - dividerX - Px(4f), splitSize.Y), false, ImGuiWindowFlags.None);
        splitStage = 2;
        splitMark = ScopeMark.Here();
    }

    internal void EndSplit()
    {
        if (splitStage != 0 && !splitMark.Return())
        {
            splitStage = 0;
            return;
        }

        if (splitStage == 1)
        {
            SplitNext();
        }

        if (splitStage == 2)
        {
            ImGui.EndChild();
            ImGui.PopStyleColor();
            ImGui.SetCursorScreenPos(splitMin);
            ImGui.Dummy(splitSize);
        }

        splitStage = 0;
    }

    /// <summary>A divider line across the available width, with an optional label in its middle.</summary>
    public void Divider(string? label = null)
    {
        ThrowIfClosed();
        if (LeftOutBySearch())
        {
            return;
        }

        var min = ImGui.GetCursorScreenPos();

        // In a tooltip a line is as wide as the content around it and does not widen it.
        var narrow = tooltipDepth > 0;
        var width = narrow
            ? MathF.Max(1f, ImGui.GetWindowPos().X + ImGui.GetWindowSize().X - ImGui.GetStyle().WindowPadding.X - min.X)
            : AvailableWidth();
        var drawList = ImGui.GetWindowDrawList();
        var line = Px(Style.LineWidth);
        if (label is null)
        {
            var y = min.Y + Px(Style.SpaceUnit * 2f);
            drawList.AddLine(new Vector2(min.X, y), new Vector2(min.X + width, y), Style.Rule, line);
            ImGui.Dummy(new Vector2(narrow ? 1f : width, Px(Style.SpaceUnit * 4f)));
            return;
        }

        using var font = Font(FontRole.Small);
        Span<char> upper = stackalloc char[Math.Min(label.Length, MaxStackText)];
        label.AsSpan(0, upper.Length).ToUpperInvariant(upper);
        var size = SafeText.Size(upper);
        var gap = Px(Style.SpaceUnit * 3f);
        var mid = min.Y + Px(Style.SpaceUnit) + (size.Y * 0.5f);
        var textX = min.X + ((width - size.X) * 0.5f);
        drawList.AddLine(new Vector2(min.X, mid), new Vector2(textX - gap, mid), Style.Rule, line);
        drawList.AddLine(new Vector2(textX + size.X + gap, mid), new Vector2(min.X + width, mid), Style.Rule, line);
        SafeText.Draw(drawList, new Vector2(textX, mid - (size.Y * 0.5f)), Style.TextMuted, upper);
        ImGui.Dummy(new Vector2(narrow ? size.X + (gap * 2f) : width, size.Y + Px(Style.SpaceUnit * 2f)));
    }

    /// <summary>
    /// Breadcrumbs: where the player is, as a path. Every step but the last is clickable.
    /// </summary>
    /// <returns>The index of the step clicked this frame, or -1.</returns>
    public int Breadcrumbs(string id, IReadOnlyList<string> path)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(path);
        ThrowIfClosed();

        var clicked = -1;
        var drawList = ImGui.GetWindowDrawList();
        var lineHeight = ImGui.GetTextLineHeight();
        ImGui.PushID(id);
        for (var i = 0; i < path.Count; i++)
        {
            if (i > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
                var at = ImGui.GetCursorScreenPos();
                var s = lineHeight * 0.3f;
                var c = at + new Vector2(s * 0.5f, lineHeight * 0.5f);
                drawList.AddLine(c + new Vector2(-s * 0.4f, -s), c + new Vector2(s * 0.4f, 0f), Style.TextFaint, Px(1.4f));
                drawList.AddLine(c + new Vector2(s * 0.4f, 0f), c + new Vector2(-s * 0.4f, s), Style.TextFaint, Px(1.4f));
                ImGui.Dummy(new Vector2(s, lineHeight));
                ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            }

            var last = i == path.Count - 1;
            var size = SafeText.Size(path[i]);
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            if (!last && Clickable("##crumb", size))
            {
                clicked = i;
            }
            else if (last)
            {
                ImGui.Dummy(size);
            }

            var hovered = !last && ImGui.IsItemHovered();
            ImGui.PopID();
            SafeText.Draw(drawList, min, last ? Style.Title : hovered ? Style.AccentText : Style.TextMuted, path[i]);
            if (hovered)
            {
                drawList.AddLine(new Vector2(min.X, min.Y + size.Y), new Vector2(min.X + size.X, min.Y + size.Y), Style.AccentText, Px(Style.LineWidth));
            }
        }

        ImGui.PopID();
        return clicked;
    }

    /// <summary>
    /// Page numbers with previous and next; long runs fold into an ellipsis around the current page.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="page">The current page, from 0.</param>
    /// <param name="pageCount">How many pages there are.</param>
    /// <returns>True on the frame the page changed.</returns>
    public bool Pagination(string id, ref int page, int pageCount)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        if (pageCount <= 1)
        {
            return false;
        }

        page = Math.Clamp(page, 0, pageCount - 1);
        var old = page;
        ImGui.PushID(id);
        var slot = 0;
        if (PageStep(slot++, page - 1, 1, page, pageCount))
        {
            page--;
        }

        var lastShown = -1;
        var chosen = page;
        for (var p = 0; p < pageCount; p++)
        {
            if (p != 0 && p != pageCount - 1 && Math.Abs(p - page) > 1)
            {
                continue;
            }

            if (lastShown >= 0 && p - lastShown > 1)
            {
                PageStep(slot++, -1, 3, page, pageCount);
            }

            if (PageStep(slot++, p, 0, page, pageCount))
            {
                chosen = p;
            }

            lastShown = p;
        }

        if (PageStep(slot, page + 1, 2, page, pageCount))
        {
            chosen = page + 1;
        }

        page = chosen;
        ImGui.PopID();
        return page != old;
    }

    /// <summary>One step of the pagination: 0 a page number, 1 previous, 2 next, 3 an ellipsis.</summary>
    private bool PageStep(int index, int target, int kind, int page, int pageCount)
    {
        var size = new Vector2(Px(Style.ChipHeight));
        var drawList = ImGui.GetWindowDrawList();
        Span<char> digits = stackalloc char[8];
        {
            if (index > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
            }

            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(index);
            var enabled = kind != 3 && target >= 0 && target < pageCount && (kind != 0 || target != page);
            var pressed = Clickable("##page", size) && enabled;
            var hovered = enabled && ImGui.IsItemHovered();
            ImGui.PopID();
            var current = kind == 0 && target == page;
            if (current || hovered)
            {
                painter.Fill(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner * 0.7f), 0f, current ? Style.Accent.Fill : Style.Card);
            }

            var ink = current ? Style.Accent.Text : enabled ? Style.TextSecondary : Style.TextFaint;
            var center = min + (size * 0.5f);
            if (kind == 0)
            {
                (target + 1).TryFormat(digits, out var written);
                using var font = Font(FontRole.Numeric);
                var textSize = SafeText.Size(digits[..written]);
                SafeText.Draw(drawList, center - (textSize * 0.5f), ink, digits[..written]);
            }
            else if (kind == 3)
            {
                var dot = Px(1.6f);
                for (var d = -1; d <= 1; d++)
                {
                    drawList.AddCircleFilled(center + new Vector2(d * dot * 3f, 0f), dot, ink);
                }
            }
            else
            {
                var s = size.X * 0.14f;
                var dir = kind == 1 ? -1f : 1f;
                drawList.AddLine(center + new Vector2(-s * dir, -s * 1.5f), center + new Vector2(s * dir, 0f), ink, Px(1.6f));
                drawList.AddLine(center + new Vector2(s * dir, 0f), center + new Vector2(-s * dir, s * 1.5f), ink, Px(1.6f));
            }

            return pressed;
        }
    }
}

public sealed partial class ArFrame
{
    /// <summary>The fold chevron of sections and tree nodes: right when closed, down when open, turning by <paramref name="turn"/>.</summary>
    private void FoldChevron(ImDrawListPtr drawList, Vector2 centre, float size, float turn, uint ink)
    {
        var angle = turn * MathF.PI * 0.5f;
        var cos = MathF.Cos(angle);
        var sin = MathF.Sin(angle);
        Vector2 Rotate(Vector2 v) => new((v.X * cos) - (v.Y * sin), (v.X * sin) + (v.Y * cos));
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.6f);
        drawList.AddLine(centre + Rotate(new Vector2(-size * 0.3f, -size * 0.6f)), centre + Rotate(new Vector2(size * 0.4f, 0f)), ink, thickness);
        drawList.AddLine(centre + Rotate(new Vector2(size * 0.4f, 0f)), centre + Rotate(new Vector2(-size * 0.3f, size * 0.6f)), ink, thickness);
    }

    /// <summary>A count or short summary of a fold header, as a small badge whose left edge and vertical middle are <paramref name="leftMiddle"/>.</summary>
    private void FoldBadge(ImDrawListPtr drawList, Vector2 leftMiddle, ReadOnlySpan<char> text)
    {
        using var font = Font(FontRole.Small);
        var textSize = SafeText.Size(text);
        var pad = new Vector2(Px(Style.SpaceUnit * 2f), Px(Style.SpaceUnit * 0.5f));
        var min = new Vector2(leftMiddle.X, leftMiddle.Y - (textSize.Y * 0.5f) - pad.Y);
        var max = min + textSize + (pad * 2f);
        painter.Fill(drawList, min, max, Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Field);
        SafeText.Draw(drawList, min + pad, Style.TextSecondary, text);
    }
}
