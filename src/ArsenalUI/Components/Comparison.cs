using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Charts;
using ArsenalUI.Core.Text;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const int MaxAxes = 16;

    // The query of SettingsSearch, for the setting rows after it in this frame; reset each frame.
    private string settingsQuery = string.Empty;
    private int settingsShown;

    // How many setting rows each card of the page showed during the search, by its place in the
    // frame, so a card with none is left out the next frame.
    private readonly Dictionary<int, int> cardMatches = [];
    private int cardOrdinal;

    /// <summary>
    /// Whether the settings are being searched: between <see cref="SettingsSearch"/> and
    /// <see cref="SettingsSearchEnd"/> with a query. Only matching setting rows and
    /// <see cref="SettingsBlock"/>s show then; ArsenalUI's own text, buttons, fields and notices
    /// outside them stay away. Guard a plugin's own ImGui drawing with it as well.
    /// </summary>
    public bool IsSearchingSettings => settingsQuery.Length > 0;

    // Whether a component outside a setting row or block is left out by the settings search.
    // Only in the window the search runs in: a dialog, menu or tooltip opened from it is never cut.
    private bool SuppressedBySearch => settingsQuery.Length > 0 && !settingOpen && settingsBlockDepth == 0 && ImGui.GetWindowPos() == settingsSearchWindow;

    private System.Numerics.Vector2 settingsSearchWindow;

    private int settingsBlockDepth;

    /// <summary>
    /// A radar chart: one spoke per axis with its name outside, rings at quarters, one filled shape
    /// per series, for example two gear sets' stats over each other. Values are shares of
    /// <paramref name="max"/>, or of the largest value when it is 0.
    /// </summary>
    public void RadarChart(string id, IReadOnlyList<string> axes, IReadOnlyList<ChartSeries> series, float diameter = 220f, float max = 0f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(axes);
        ArgumentNullException.ThrowIfNull(series);
        ThrowIfClosed();
        var count = Math.Min(axes.Count, MaxAxes);
        if (count < 3)
        {
            return;
        }

        if (max <= 0f)
        {
            foreach (var s in series)
            {
                foreach (var v in s.Values)
                {
                    max = MathF.Max(max, v);
                }
            }

            max = MathF.Max(max, 1e-6f);
        }

        var lineHeight = ImGui.GetTextLineHeight();
        var size = Px(diameter);
        var margin = lineHeight * 1.6f;
        var width = MathF.Max(size + (margin * 4f), AvailableWidth() * 0.5f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, size + (margin * 2f) + lineHeight));
        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(width * 0.5f, margin + (size * 0.5f));
        var radius = size * 0.5f;
        Span<Vector2> directions = stackalloc Vector2[count];
        for (var a = 0; a < count; a++)
        {
            var angle = (-MathF.PI / 2f) + (a * MathF.Tau / count);
            directions[a] = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        }

        // Rings and spokes.
        for (var ring = 1; ring <= 4; ring++)
        {
            var r = radius * ring / 4f;
            for (var a = 0; a < count; a++)
            {
                drawList.AddLine(center + (directions[a] * r), center + (directions[(a + 1) % count] * r), ring == 4 ? Style.Edge : Style.Rule, Px(1f));
            }
        }

        using (Font(FontRole.Small))
        {
            for (var a = 0; a < count; a++)
            {
                drawList.AddLine(center, center + (directions[a] * radius), Style.Rule, Px(1f));
                var textSize = SafeText.Size(axes[a]);
                var at = center + (directions[a] * (radius + (lineHeight * 0.6f)));
                var offset = new Vector2((directions[a].X - 1f) * 0.5f * textSize.X, (directions[a].Y - 1f) * 0.5f * textSize.Y);
                SafeText.Draw(drawList, at + offset, Style.TextSecondary, axes[a]);
            }
        }

        // The series: a fan of triangles from the middle, which fills any shape seen from it.
        Span<Vector2> points = stackalloc Vector2[count];
        for (var s = 0; s < series.Count; s++)
        {
            var color = SliceColor(s);
            for (var a = 0; a < count; a++)
            {
                var value = a < series[s].Values.Count ? Math.Clamp(series[s].Values[a] / max, 0f, 1f) : 0f;
                points[a] = center + (directions[a] * radius * value);
            }

            var fill = (color & 0x00FFFFFFu) | 0x40000000u;
            for (var a = 0; a < count; a++)
            {
                drawList.AddTriangleFilled(center, points[a], points[(a + 1) % count], fill);
            }

            for (var a = 0; a < count; a++)
            {
                drawList.AddLine(points[a], points[(a + 1) % count], color, Px(2f));
                drawList.AddCircleFilled(points[a], Px(2.5f), color);
            }
        }

        // The legend under it.
        var legendX = min.X;
        var legendY = min.Y + size + (margin * 2f);
        for (var s = 0; s < series.Count; s++)
        {
            var mark = lineHeight * 0.6f;
            drawList.AddRectFilled(new Vector2(legendX, legendY + ((lineHeight - mark) * 0.5f)), new Vector2(legendX + mark, legendY + ((lineHeight + mark) * 0.5f)), SliceColor(s), Px(1f));
            SafeText.Draw(drawList, new Vector2(legendX + lineHeight, legendY), Style.TextSecondary, series[s].Name);
            legendX += lineHeight + SafeText.Size(series[s].Name).X + Px(Style.Gap);
        }
    }

    /// <summary>
    /// A bar chart with axes: per category one bar for each series side by side, round ticks on
    /// the left, the category under its group, a legend on top, the values on hover.
    /// </summary>
    public void GroupedBarChart(string id, IReadOnlyList<string> categories, IReadOnlyList<ChartSeries> series, float height = 180f, string format = "N0")
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(series);
        ThrowIfClosed();
        var high = 0f;
        foreach (var s in series)
        {
            foreach (var v in s.Values)
            {
                high = MathF.Max(high, v);
            }
        }

        Span<float> ticks = stackalloc float[MaxTicks];
        var tickCount = ChartMath.NiceTicks(new ChartRange(0f, MathF.Max(high, 1f)), 4, ticks, out var range);
        var lineHeight = ImGui.GetTextLineHeight();
        Span<char> text = stackalloc char[24];
        var start = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();

        var legendX = start.X;
        for (var s = 0; s < series.Count; s++)
        {
            var mark = lineHeight * 0.6f;
            drawList.AddRectFilled(new Vector2(legendX, start.Y + ((lineHeight - mark) * 0.5f)), new Vector2(legendX + mark, start.Y + ((lineHeight + mark) * 0.5f)), SliceColor(s), Px(1f));
            SafeText.Draw(drawList, new Vector2(legendX + lineHeight, start.Y), Style.TextSecondary, series[s].Name);
            legendX += lineHeight + SafeText.Size(series[s].Name).X + Px(Style.Gap);
        }

        var axisWidth = 0f;
        using (Font(FontRole.Small))
        {
            for (var t = 0; t < tickCount; t++)
            {
                if (ticks[t].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
                {
                    axisWidth = MathF.Max(axisWidth, SafeText.Size(text[..written]).X);
                }
            }
        }

        axisWidth += Px(Style.SpaceUnit * 2f);
        var width = AvailableWidth();
        var plotMin = start + new Vector2(axisWidth, lineHeight + Px(Style.SpaceUnit * 2f));
        var plotMax = new Vector2(start.X + width, plotMin.Y + Px(height));
        ImGui.InvisibleButton(id, new Vector2(width, (plotMax.Y - start.Y) + lineHeight + Px(Style.SpaceUnit)));
        var hovered = ImGui.IsItemHovered();
        var mouse = ImGui.GetIO().MousePos;
        float Y(float value) => plotMax.Y - ((plotMax.Y - plotMin.Y) * value / MathF.Max(1e-6f, range.Max));

        using (Font(FontRole.Small))
        {
            var smallHeight = ImGui.GetTextLineHeight();
            for (var t = 0; t < tickCount; t++)
            {
                var y = Y(ticks[t]);
                drawList.AddLine(new Vector2(plotMin.X, y), new Vector2(plotMax.X, y), t == 0 ? Style.Edge : Style.Rule, Px(1f));
                if (ticks[t].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
                {
                    var size = SafeText.Size(text[..written]);
                    SafeText.Draw(drawList, new Vector2(plotMin.X - Px(Style.SpaceUnit * 2f) - size.X, y - (smallHeight * 0.5f)), Style.TextMuted, text[..written]);
                }
            }
        }

        var groups = Math.Max(1, categories.Count);
        var groupWidth = (plotMax.X - plotMin.X) / groups;
        var barWidth = groupWidth * 0.8f / Math.Max(1, series.Count);
        var hoveredGroup = hovered && mouse.X >= plotMin.X && mouse.X < plotMax.X ? (int)((mouse.X - plotMin.X) / groupWidth) : -1;
        for (var g = 0; g < categories.Count; g++)
        {
            var groupLeft = plotMin.X + (g * groupWidth) + (groupWidth * 0.1f);
            if (g == hoveredGroup)
            {
                drawList.AddRectFilled(new Vector2(plotMin.X + (g * groupWidth), plotMin.Y), new Vector2(plotMin.X + ((g + 1) * groupWidth), plotMax.Y), Style.Card);
            }

            for (var s = 0; s < series.Count; s++)
            {
                if (g >= series[s].Values.Count)
                {
                    continue;
                }

                var x = groupLeft + (s * barWidth);
                drawList.AddRectFilled(new Vector2(x + Px(1f), Y(MathF.Max(0f, series[s].Values[g]))), new Vector2(x + barWidth - Px(1f), plotMax.Y), SliceColor(s), Px(2f), ImDrawFlags.RoundCornersTop);
            }

            using var font = Font(FontRole.Small);
            var labelSize = SafeText.Size(categories[g]);
            drawList.PushClipRect(new Vector2(plotMin.X + (g * groupWidth), plotMax.Y), new Vector2(plotMin.X + ((g + 1) * groupWidth), plotMax.Y + lineHeight * 2f), true);
            SafeText.Draw(drawList, new Vector2(plotMin.X + (g * groupWidth) + ((groupWidth - labelSize.X) * 0.5f), plotMax.Y + Px(Style.SpaceUnit)), Style.TextMuted, categories[g]);
            drawList.PopClipRect();
        }

        if (hoveredGroup >= 0 && hoveredGroup < categories.Count)
        {
            BeginThemedTooltip(360f);
            SafeText.Colored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), categories[hoveredGroup]);
            for (var s = 0; s < series.Count; s++)
            {
                if (hoveredGroup < series[s].Values.Count && series[s].Values[hoveredGroup].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
                {
                    SafeText.Colored(ImGui.ColorConvertU32ToFloat4(SliceColor(s)), series[s].Name);
                    ImGui.SameLine();
                    SafeText.Unformatted(text[..written]);
                }
            }

            EndThemedTooltip();
        }
    }

    /// <summary>
    /// Horizontal bars: the label on the left, the bar from zero, the value at its end; good for
    /// rankings with long names.
    /// </summary>
    public void HorizontalBars(ReadOnlySpan<float> values, IReadOnlyList<string> labels, string format = "N0")
    {
        ArgumentNullException.ThrowIfNull(labels);
        ThrowIfClosed();
        var count = Math.Min(values.Length, labels.Count);
        var high = 1e-6f;
        var labelWidth = 0f;
        for (var i = 0; i < count; i++)
        {
            high = MathF.Max(high, values[i]);
            labelWidth = MathF.Max(labelWidth, SafeText.Size(labels[i]).X);
        }

        var width = AvailableWidth();
        labelWidth = MathF.Min(labelWidth, width * 0.4f) + Px(Style.SpaceUnit * 3f);
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, count * rowHeight));
        var drawList = ImGui.GetWindowDrawList();
        Span<char> text = stackalloc char[24];
        var valueWidth = Px(70f);
        for (var i = 0; i < count; i++)
        {
            var top = min.Y + (i * rowHeight);
            drawList.PushClipRect(new Vector2(min.X, top), new Vector2(min.X + labelWidth - Px(4f), top + rowHeight), true);
            SafeText.Draw(drawList, new Vector2(min.X, top + ((rowHeight - lineHeight) * 0.5f)), Style.TextSecondary, labels[i]);
            drawList.PopClipRect();
            var barLeft = min.X + labelWidth;
            var barRight = barLeft + ((width - labelWidth - valueWidth) * MathF.Max(0f, values[i]) / high);
            drawList.AddRectFilled(new Vector2(barLeft, top + (rowHeight * 0.2f)), new Vector2(MathF.Max(barLeft + Px(2f), barRight), top + (rowHeight * 0.8f)), i == 0 ? Style.House.Fill : Style.Accent.Fill, Px(2f));
            if (values[i].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
            {
                using var font = Font(FontRole.Numeric);
                SafeText.Draw(drawList, new Vector2(barRight + Px(Style.SpaceUnit * 2f), top + ((rowHeight - lineHeight) * 0.5f)), Style.Title, text[..written]);
            }
        }
    }

    /// <summary>
    /// Two versions side by side, for example two gear sets or settings before and after: lines in
    /// both on one row, removed ones on the left in the danger colour, added ones on the right in
    /// the ok colour, a change on one row. Compute the lines once with <see cref="LineDiff.Compare"/>.
    /// </summary>
    public void CompareView(IReadOnlyList<DiffLine> lines, string? beforeTitle = null, string? afterTitle = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ThrowIfClosed();
        var width = AvailableWidth();
        var half = (width - Px(Style.Gap)) * 0.5f;
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 2f);
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        using (Font(FontRole.Heading))
        {
            SafeText.Draw(drawList, min, Style.Title, beforeTitle ?? host.Texts.CompareBefore);
            SafeText.Draw(drawList, min + new Vector2(half + Px(Style.Gap), 0f), Style.Title, afterTitle ?? host.Texts.CompareAfter);
            min.Y += ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 2f);
        }

        var right = min.X + half + Px(Style.Gap);
        var row = 0;
        var i = 0;
        while (i < lines.Count)
        {
            // A run of removals followed by additions is a change: paired up row by row.
            var removedStart = i;
            while (i < lines.Count && lines[i].Kind == DiffKind.Removed)
            {
                i++;
            }

            var addedStart = i;
            while (i < lines.Count && lines[i].Kind == DiffKind.Added)
            {
                i++;
            }

            var removed = addedStart - removedStart;
            var added = i - addedStart;
            for (var k = 0; k < Math.Max(removed, added); k++)
            {
                var top = min.Y + (row * rowHeight);
                if (k < removed)
                {
                    CompareCell(drawList, new Vector2(min.X, top), half, rowHeight, lines[removedStart + k].Text, Style.Danger, '-');
                }

                if (k < added)
                {
                    CompareCell(drawList, new Vector2(right, top), half, rowHeight, lines[addedStart + k].Text, Style.Ok, '+');
                }

                row++;
            }

            if (i < lines.Count && lines[i].Kind == DiffKind.Same)
            {
                var top = min.Y + (row * rowHeight);
                var textY = top + ((rowHeight - lineHeight) * 0.5f);
                SafeText.Draw(drawList, new Vector2(min.X + Px(Style.SpaceUnit * 4f), textY), Style.TextSecondary, lines[i].Text);
                SafeText.Draw(drawList, new Vector2(right + Px(Style.SpaceUnit * 4f), textY), Style.TextSecondary, lines[i].Text);
                row++;
                i++;
            }
        }

        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, row * rowHeight));
    }

    /// <summary>
    /// A search over the setting rows that follow it in this frame: rows whose name or description
    /// do not contain the words are left out, and a line says when none matches.
    /// </summary>
    /// <returns>True on the frame the query changed.</returns>
    public bool SettingsSearch(string id, ref string query, string? hint = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(query);
        ThrowIfClosed();
        // Always the full width, whatever the settings around it set as the item width.
        ImGui.PushItemWidth(AvailableWidth());
        var changed = SearchField(id, ref query, hint);
        ImGui.PopItemWidth();
        settingsQuery = query.Trim();
        settingsSearchWindow = ImGui.GetWindowPos();
        settingsShown = 0;
        return changed;
    }

    /// <summary>
    /// After the rows of a <see cref="SettingsSearch"/>: says that no setting matches when the
    /// search left every row out, and ends the search for this frame.
    /// </summary>
    public void SettingsSearchEnd()
    {
        ThrowIfClosed();
        var query = settingsQuery;
        settingsQuery = string.Empty;
        if (query.Length > 0 && settingsShown == 0)
        {
            EmptyState(host.Texts.SettingsNone, query, Dalamud.Interface.FontAwesomeIcon.Search);
        }
    }

    /// <summary>Whether a setting row matches the current settings search: every word in the name or description.</summary>
    private bool SettingMatches(string label, string? description)
    {
        if (settingsQuery.Length == 0)
        {
            return true;
        }

        foreach (var range in settingsQuery.AsSpan().Split(' '))
        {
            var word = settingsQuery.AsSpan()[range];
            if (word.IsEmpty)
            {
                continue;
            }

            if (!label.AsSpan().Contains(word, StringComparison.CurrentCultureIgnoreCase)
                && (description is null || !description.AsSpan().Contains(word, StringComparison.CurrentCultureIgnoreCase)))
            {
                return false;
            }
        }

        return true;
    }

    private void CompareCell(ImDrawListPtr drawList, Vector2 min, float width, float height, string text, Core.Themes.ColorPair tone, char sign)
    {
        drawList.AddRectFilled(min, min + new Vector2(width, height - Px(1f)), (tone.Fill & 0x00FFFFFFu) | 0x38000000u, Px(2f));
        drawList.AddRectFilled(min, min + new Vector2(Px(3f), height - Px(1f)), tone.Text);
        var lineHeight = ImGui.GetTextLineHeight();
        Span<char> mark = [sign];
        SafeText.Draw(drawList, min + new Vector2(Px(Style.SpaceUnit * 1.5f), (height - lineHeight) * 0.5f), tone.Text, mark);
        drawList.PushClipRect(min, min + new Vector2(width, height), true);
        SafeText.Draw(drawList, min + new Vector2(Px(Style.SpaceUnit * 4f), (height - lineHeight) * 0.5f), Style.Text, text);
        drawList.PopClipRect();
    }
}
