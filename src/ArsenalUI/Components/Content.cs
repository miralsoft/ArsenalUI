using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Charts;
using ArsenalUI.Core.Text;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Utility;

namespace ArsenalUI;

/// <summary>A line of <see cref="ArFrame.LineChart"/>.</summary>
/// <param name="Name">The name, in the legend and the tooltip.</param>
/// <param name="Values">One value per point along the x axis.</param>
public sealed record ChartSeries(string Name, IReadOnlyList<float> Values);

public sealed partial class ArFrame
{
    private const int MaxTicks = 12;

    // Parsed Markdown by its text, so a page parses once, not every frame. Small and cleared when
    // full: a plugin shows a handful of texts.
    private readonly Dictionary<string, IReadOnlyList<MarkdownBlock>> markdownCache = new(StringComparer.Ordinal);

    /// <summary>
    /// A line chart with axes: round ticks on the left, labels along the bottom, a legend on top,
    /// one line per series in the theme's colours; under the pointer a guide line, the points and
    /// a tooltip with every series' value.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="series">The lines.</param>
    /// <param name="labels">A label per point along the x axis, or null; thinned out to fit.</param>
    /// <param name="height">The plot's height, unscaled.</param>
    /// <param name="format">The number format of ticks and values.</param>
    public void LineChart(string id, IReadOnlyList<ChartSeries> series, IReadOnlyList<string>? labels = null, float height = 180f, string format = "N0")
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(series);
        ThrowIfClosed();
        var points = 0;
        var low = float.MaxValue;
        var high = float.MinValue;
        foreach (var s in series)
        {
            points = Math.Max(points, s.Values.Count);
            foreach (var v in s.Values)
            {
                low = MathF.Min(low, v);
                high = MathF.Max(high, v);
            }
        }

        if (points == 0)
        {
            low = 0f;
            high = 1f;
        }

        Span<float> ticks = stackalloc float[MaxTicks];
        var tickCount = ChartMath.NiceTicks(new ChartRange(low, high), 4, ticks, out var range);
        var lineHeight = ImGui.GetTextLineHeight();
        Span<char> text = stackalloc char[24];

        // The legend.
        var legendX = 0f;
        var start = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        for (var i = 0; i < series.Count; i++)
        {
            var mark = lineHeight * 0.6f;
            var at = start + new Vector2(legendX, 0f);
            drawList.AddLine(at + new Vector2(0f, lineHeight * 0.5f), at + new Vector2(mark * 1.6f, lineHeight * 0.5f), SliceColor(i), Px(2.5f));
            drawList.AddText(at + new Vector2((mark * 1.6f) + Px(4f), 0f), Style.TextSecondary, series[i].Name);
            legendX += (mark * 1.6f) + Px(4f) + ImGui.CalcTextSize(series[i].Name).X + Px(Style.Gap);
        }

        var axisWidth = 0f;
        using (Font(FontRole.Small))
        {
            for (var t = 0; t < tickCount; t++)
            {
                if (ticks[t].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
                {
                    axisWidth = MathF.Max(axisWidth, ImGui.CalcTextSize(text[..written]).X);
                }
            }
        }

        axisWidth += Px(Style.SpaceUnit * 2f);
        var width = ImGui.GetContentRegionAvail().X;
        var plotMin = start + new Vector2(axisWidth, lineHeight + Px(Style.SpaceUnit * 2f));
        var plotMax = new Vector2(start.X + width - Px(4f), plotMin.Y + Px(height));
        var total = (plotMax.Y - start.Y) + lineHeight + Px(Style.SpaceUnit);
        ImGui.InvisibleButton(id, new Vector2(width, total));
        var hovered = ImGui.IsItemHovered();

        float X(int index) => points <= 1 ? (plotMin.X + plotMax.X) * 0.5f : plotMin.X + ((plotMax.X - plotMin.X) * index / (points - 1));
        float Y(float value) => plotMax.Y - ((plotMax.Y - plotMin.Y) * (value - range.Min) / MathF.Max(1e-6f, range.Max - range.Min));

        // Grid and ticks.
        using (Font(FontRole.Small))
        {
            var smallHeight = ImGui.GetTextLineHeight();
            for (var t = 0; t < tickCount; t++)
            {
                var y = Y(ticks[t]);
                drawList.AddLine(new Vector2(plotMin.X, y), new Vector2(plotMax.X, y), t == 0 ? Style.Edge : Style.Rule, Px(1f));
                if (ticks[t].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
                {
                    var size = ImGui.CalcTextSize(text[..written]);
                    drawList.AddText(new Vector2(plotMin.X - Px(Style.SpaceUnit * 2f) - size.X, y - (smallHeight * 0.5f)), Style.TextMuted, text[..written]);
                }
            }

            // X labels, thinned so they do not overlap.
            if (labels is not null && points > 0)
            {
                var widest = Px(8f);
                for (var i = 0; i < Math.Min(points, labels.Count); i++)
                {
                    widest = MathF.Max(widest, ImGui.CalcTextSize(labels[i]).X);
                }

                var every = Math.Max(1, (int)MathF.Ceiling((widest + Px(Style.Gap)) / MathF.Max(1f, (plotMax.X - plotMin.X) / Math.Max(1, points - 1))));
                for (var i = 0; i < Math.Min(points, labels.Count); i += every)
                {
                    var size = ImGui.CalcTextSize(labels[i]);
                    var x = Math.Clamp(X(i) - (size.X * 0.5f), plotMin.X - axisWidth, plotMax.X - size.X);
                    drawList.AddText(new Vector2(x, plotMax.Y + Px(Style.SpaceUnit)), Style.TextMuted, labels[i]);
                }
            }
        }

        // The lines.
        drawList.PushClipRect(plotMin - new Vector2(Px(4f)), plotMax + new Vector2(Px(4f)), true);
        for (var s = 0; s < series.Count; s++)
        {
            var values = series[s].Values;
            for (var i = 1; i < values.Count; i++)
            {
                drawList.AddLine(new Vector2(X(i - 1), Y(values[i - 1])), new Vector2(X(i), Y(values[i])), SliceColor(s), Px(2f));
            }

            if (values.Count == 1)
            {
                drawList.AddCircleFilled(new Vector2(X(0), Y(values[0])), Px(3f), SliceColor(s));
            }
        }

        // The point under the pointer.
        var mouse = ImGui.GetIO().MousePos;
        if (hovered && points > 0 && mouse.X >= plotMin.X - Px(8f) && mouse.X <= plotMax.X + Px(8f))
        {
            var index = points <= 1 ? 0 : (int)MathF.Round((mouse.X - plotMin.X) / (plotMax.X - plotMin.X) * (points - 1));
            index = Math.Clamp(index, 0, points - 1);
            var x = X(index);
            drawList.AddLine(new Vector2(x, plotMin.Y), new Vector2(x, plotMax.Y), Style.TextFaint, Px(1f));
            for (var s = 0; s < series.Count; s++)
            {
                if (index < series[s].Values.Count)
                {
                    var at = new Vector2(x, Y(series[s].Values[index]));
                    drawList.AddCircleFilled(at, Px(4.5f), Style.Window);
                    drawList.AddCircleFilled(at, Px(3f), SliceColor(s));
                }
            }

            drawList.PopClipRect();
            ImGui.BeginTooltip();
            if (labels is not null && index < labels.Count)
            {
                ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), labels[index]);
            }

            for (var s = 0; s < series.Count; s++)
            {
                if (index < series[s].Values.Count && series[s].Values[index].TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
                {
                    ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(SliceColor(s)), series[s].Name);
                    ImGui.SameLine();
                    ImGui.TextUnformatted(text[..written]);
                }
            }

            ImGui.EndTooltip();
            return;
        }

        drawList.PopClipRect();
    }

    /// <summary>
    /// Formatted text from a little Markdown: headings, paragraphs, bulleted and numbered lists,
    /// quotes, rules, and inside text <c>**bold**</c>, <c>*emphasis*</c>, <c>`code`</c> and
    /// <c>[links](target)</c>, wrapped to the width. Parsed once per text. A link runs
    /// <paramref name="onLink"/>, or opens a web address in the browser when there is none.
    /// </summary>
    public void MarkdownText(string markdown, Action<string>? onLink = null)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        ThrowIfClosed();
        if (!markdownCache.TryGetValue(markdown, out var blocks))
        {
            if (markdownCache.Count >= 32)
            {
                markdownCache.Clear();
            }

            blocks = Markdown.Parse(markdown);
            markdownCache[markdown] = blocks;
        }

        MarkdownText(blocks, onLink);
    }

    /// <summary>Formatted text from blocks already parsed with <see cref="Markdown.Parse"/>.</summary>
    public void MarkdownText(IReadOnlyList<MarkdownBlock> blocks, Action<string>? onLink = null)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        ThrowIfClosed();
        var min = ImGui.GetCursorScreenPos();
        var right = min.X + ImGui.GetContentRegionAvail().X;
        var drawList = ImGui.GetWindowDrawList();
        var y = min.Y;
        var gap = Px(Style.SpaceUnit * 2f);
        Span<char> number = stackalloc char[8];
        for (var b = 0; b < blocks.Count; b++)
        {
            var block = blocks[b];
            switch (block.Kind)
            {
                case BlockKind.Heading:
                    {
                        if (b > 0)
                        {
                            y += gap;
                        }

                        using var font = Font(block.Level == 1 ? FontRole.Title : FontRole.Heading);
                        y = FlowSpans(drawList, block.Spans, min.X, y, right, block.Level == 1 ? Style.Title : Style.HouseText, onLink);
                        if (block.Level == 1)
                        {
                            drawList.AddLine(new Vector2(min.X, y + Px(2f)), new Vector2(right, y + Px(2f)), Style.Rule, Px(Style.LineWidth));
                            y += Px(4f);
                        }

                        break;
                    }

                case BlockKind.Bullet:
                case BlockKind.Numbered:
                    {
                        var lineHeight = ImGui.GetTextLineHeight();
                        var indent = min.X + (block.Level * lineHeight * 1.2f);
                        if (block.Kind == BlockKind.Bullet)
                        {
                            var dot = lineHeight * 0.32f;
                            Glyphs.Diamond(drawList, new Vector2(indent + (lineHeight * 0.3f), y + ((lineHeight - dot) * 0.5f)), dot, block.Level == 0 ? Style.House.Fill : Style.TextMuted, filled: block.Level == 0, Px(1f));
                        }
                        else
                        {
                            block.Number.TryFormat(number, out var written, provider: CultureInfo.InvariantCulture);
                            number[written++] = '.';
                            drawList.AddText(new Vector2(indent, y), Style.HouseText, number[..written]);
                        }

                        y = FlowSpans(drawList, block.Spans, indent + (lineHeight * 1.2f), y, right, Style.Text, onLink);
                        break;
                    }

                case BlockKind.Quote:
                    {
                        var top = y;
                        var lineHeight = ImGui.GetTextLineHeight();
                        y = FlowSpans(drawList, block.Spans, min.X + lineHeight, y, right, Style.TextSecondary, onLink);
                        drawList.AddRectFilled(new Vector2(min.X + Px(2f), top), new Vector2(min.X + Px(5f), y), Style.House.Fill);
                        break;
                    }

                case BlockKind.Rule:
                    y += gap;
                    drawList.AddLine(new Vector2(min.X, y), new Vector2(right, y), Style.Rule, Px(Style.LineWidth));
                    y += gap;
                    break;

                default:
                    y = FlowSpans(drawList, block.Spans, min.X, y, right, Style.Text, onLink);
                    break;
            }

            y += Px(Style.SpaceUnit * 1.5f);
        }

        ImGui.Dummy(new Vector2(right - min.X, y - min.Y));
    }

    /// <summary>
    /// A checklist with its progress: "3 of 5 done" over a bar, then one row per item; a click
    /// ticks it, a done item is struck through.
    /// </summary>
    /// <returns>True on the frame an item changed.</returns>
    public bool Checklist(string id, IReadOnlyList<string> items, bool[] done)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(done);
        ThrowIfClosed();
        var count = Math.Min(items.Count, done.Length);
        var finished = 0;
        for (var i = 0; i < count; i++)
        {
            finished += done[i] ? 1 : 0;
        }

        Span<char> text = stackalloc char[64];
        var written = 0;
        void Append(ReadOnlySpan<char> part, Span<char> into)
        {
            var length = Math.Min(part.Length, into.Length - written);
            part[..length].CopyTo(into[written..]);
            written += length;
        }

        finished.TryFormat(text, out var w1, provider: CultureInfo.InvariantCulture);
        written = w1;
        Append(" ", text);
        Append(host.Texts.ChecklistOf, text);
        Append(" ", text);
        count.TryFormat(text[written..], out var w2, provider: CultureInfo.InvariantCulture);
        written += w2;
        Append(" ", text);
        Append(host.Texts.ChecklistDone, text);
        var all = count > 0 && finished == count;
        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(all ? Style.Ok.Text : Style.TextSecondary), text[..written]);
        ProgressMeter(count == 0 ? 0f : (float)finished / count);

        var changed = false;
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 2f);
        var width = ImGui.GetContentRegionAvail().X;
        var drawList = ImGui.GetWindowDrawList();
        ImGui.PushID(id);
        for (var i = 0; i < count; i++)
        {
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(i);
            if (ImGui.InvisibleButton("##item", new Vector2(width, rowHeight)))
            {
                done[i] = !done[i];
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            if (hovered)
            {
                painter.Fill(drawList, min, min + new Vector2(width, rowHeight), Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Card);
            }

            var box = lineHeight * 0.8f;
            var boxMin = min + new Vector2(Px(Style.SpaceUnit), (rowHeight - box) * 0.5f);
            if (done[i])
            {
                painter.Fill(drawList, boxMin, boxMin + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, Style.Ok.Fill);
                Glyphs.Check(drawList, boxMin + new Vector2(box * 0.15f), box * 0.7f, Style.Ok.Text, Px(1.8f));
            }
            else
            {
                painter.Stroke(drawList, boxMin, boxMin + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), Px(0.5f), hovered ? Style.HouseText : Style.Edge, Px(1.5f));
            }

            var textAt = new Vector2(boxMin.X + box + Px(Style.SpaceUnit * 3f), min.Y + ((rowHeight - lineHeight) * 0.5f));
            drawList.AddText(textAt, done[i] ? Style.TextMuted : Style.Text, items[i]);
            if (done[i])
            {
                var textWidth = ImGui.CalcTextSize(items[i]).X;
                drawList.AddLine(textAt + new Vector2(0f, lineHeight * 0.55f), textAt + new Vector2(textWidth, lineHeight * 0.55f), Style.TextMuted, Px(1f));
            }
        }

        ImGui.PopID();
        return changed;
    }

    /// <summary>Lays text runs out word by word, wrapping at <paramref name="right"/>; returns the y below the last line.</summary>
    private float FlowSpans(ImDrawListPtr drawList, IReadOnlyList<MarkdownSpan> spans, float left, float top, float right, uint color, Action<string>? onLink)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var space = ImGui.CalcTextSize(" ").X;
        var x = left;
        var y = top;
        var mouse = ImGui.GetIO().MousePos;
        var windowHovered = ImGui.IsWindowHovered();
        foreach (var span in spans)
        {
            var text = span.Text.AsSpan();
            var first = true;
            while (true)
            {
                var cut = text.IndexOf(' ');
                var word = cut < 0 ? text : text[..cut];
                if (!first && x > left)
                {
                    x += space;
                }

                first = false;
                if (!word.IsEmpty)
                {
                    using var font = span.Style.HasFlag(SpanStyle.Code) ? Font(FontRole.Numeric) : default;
                    var size = ImGui.CalcTextSize(word);
                    if (x + size.X > right && x > left)
                    {
                        x = left;
                        y += lineHeight;
                    }

                    var at = new Vector2(x, y + ((lineHeight - size.Y) * 0.5f));
                    var ink = color;
                    if (span.Style.HasFlag(SpanStyle.Code))
                    {
                        painter.Fill(drawList, at - new Vector2(Px(2f), 0f), at + size + new Vector2(Px(2f), 0f), Style.Shape, CornersFor(Style.BadgeCorner * 0.4f), 0f, Style.Field);
                        ink = Style.Text;
                    }
                    else if (span.Style.HasFlag(SpanStyle.Link))
                    {
                        var over = windowHovered && mouse.X >= at.X && mouse.X < at.X + size.X && mouse.Y >= at.Y && mouse.Y < at.Y + size.Y;
                        ink = over ? Style.AccentHover : Style.AccentText;
                        drawList.AddLine(at + new Vector2(0f, size.Y), at + size, ink, Px(1f));
                        if (over)
                        {
                            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                            if (span.Target is { } target)
                            {
                                ShowTooltip(target);
                                if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                                {
                                    OpenLink(target, onLink);
                                }
                            }
                        }
                    }
                    else if (span.Style.HasFlag(SpanStyle.Italic))
                    {
                        // ImGui has no slanted face here; emphasis is set in the house text colour.
                        ink = Style.HouseText;
                    }

                    drawList.AddText(at, ink, word);
                    if (span.Style.HasFlag(SpanStyle.Bold))
                    {
                        // Bold by a second pass a hair to the right: the faces have one weight each.
                        drawList.AddText(at + new Vector2(MathF.Max(1f, Px(0.6f)), 0f), ink, word);
                    }

                    x += size.X;
                }

                if (cut < 0)
                {
                    break;
                }

                text = text[(cut + 1)..];
            }
        }

        return y + lineHeight;
    }

    private static void OpenLink(string target, Action<string>? onLink)
    {
        if (onLink is not null)
        {
            onLink(target);
        }
        else if (target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            Util.OpenLink(target);
        }
    }
}
