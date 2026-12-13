using System.Numerics;
using ArsenalUI.Core.Charts;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;

namespace ArsenalUI;

/// <summary>The kinds of callout, each with its own icon and edge.</summary>
public enum CalloutKind
{
    /// <summary>Worth knowing.</summary>
    Info,

    /// <summary>Something went well.</summary>
    Success,

    /// <summary>Something needs attention.</summary>
    Warning,

    /// <summary>Something is wrong.</summary>
    Error,
}

/// <summary>An entry of a timeline.</summary>
/// <param name="When">The time or date, short.</param>
/// <param name="Title">What happened or happens.</param>
/// <param name="Text">A sentence more, or null.</param>
/// <param name="State">Its state, which picks the marker.</param>
public sealed record TimelineEntry(string When, string Title, string? Text = null, BadgeState State = BadgeState.Neutral);

public sealed partial class ArFrame
{
    private const int MaxChartPoints = 256;

    /// <summary>
    /// A game icon, for example an item or a job, framed in the theme's shape. Needs
    /// <see cref="ArsenalUi.Textures"/>; without it a placeholder is drawn.
    /// </summary>
    /// <param name="iconId">The game's icon id.</param>
    /// <param name="size">The size in unscaled pixels.</param>
    /// <param name="highQuality">Asks for the high-quality version of the icon.</param>
    public void GameIcon(uint iconId, float size = 40f, bool highQuality = false)
    {
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side));
        var max = min + new Vector2(side);
        var drawList = ImGui.GetWindowDrawList();
        var corners = CornersFor(Style.BadgeCorner);
        painter.Surface(drawList, min, max, Style.Shape, corners, Style.Field, Style.Edge, Px(Style.LineWidth));
        if (host.Textures is { } textures)
        {
            var wrap = textures.GetFromGameIcon(new GameIconLookup(iconId, highQuality)).GetWrapOrEmpty();
            var inset = new Vector2(Px(2f));
            drawList.AddImage(wrap.Handle, min + inset, max - inset);
            painter.Stroke(drawList, min, max, Style.Shape, corners, Px(Style.LineWidth) * 0.5f, Style.Edge, Px(Style.LineWidth));
        }
        else
        {
            Glyphs.Diamond(drawList, min + new Vector2(side * 0.3f), side * 0.4f, Style.TextFaint, filled: false, Px(Style.LineWidth));
        }
    }

    /// <summary>
    /// A row of a list: an icon or game icon, a title, a line beneath, and a short text on the right.
    /// Selected rows carry a fill and a bar on the left edge.
    /// </summary>
    /// <returns>True on the frame the row is clicked.</returns>
    public bool ListItem(string title, string? subtitle = null, FontAwesomeIcon? icon = null, uint? gameIcon = null, string? trailing = null, bool selected = false)
    {
        ArgumentNullException.ThrowIfNull(title);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        float smallHeight;
        using (Font(FontRole.Small))
        {
            smallHeight = ImGui.GetTextLineHeight();
        }

        var height = lineHeight + (subtitle is null ? 0f : smallHeight) + Px(Style.SpaceUnit * 4f);
        var width = ImGui.GetContentRegionAvail().X;
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(title, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var lit = Animate(ImGui.GetID(title), hovered || selected);
        var drawList = ImGui.GetWindowDrawList();
        if (lit > 0f)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), 0f, PackedColor.Fade(selected ? Style.AccentSoft : Style.Card, lit));
        }

        if (selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), min + new Vector2(Px(3f), height * 0.8f), Style.Accent.Fill);
        }

        var x = min.X + Px(Style.SpaceUnit * 3f);
        var lead = height - Px(Style.SpaceUnit * 3f);
        if (gameIcon is { } id)
        {
            var after = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos(new Vector2(x, min.Y + ((height - lead) * 0.5f)));
            GameIcon(id, lead / Scale);
            ImGui.SetCursorScreenPos(after);
            x += lead + Px(Style.SpaceUnit * 3f);
        }
        else if (icon is { } fa)
        {
            DrawIcon(drawList, fa, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), selected ? Style.AccentText : Style.TextMuted);
            x += lineHeight + Px(Style.SpaceUnit * 3f);
        }

        var top = min.Y + Px(Style.SpaceUnit * 2f);
        drawList.AddText(new Vector2(x, top), selected ? Style.AccentText : Style.Text, title);
        if (subtitle is not null)
        {
            using var font = Font(FontRole.Small);
            drawList.AddText(new Vector2(x, top + lineHeight), Style.TextMuted, subtitle);
        }

        if (trailing is not null)
        {
            using var font = Font(FontRole.Numeric);
            var size = ImGui.CalcTextSize(trailing);
            drawList.AddText(new Vector2(min.X + width - size.X - Px(Style.SpaceUnit * 3f), min.Y + ((height - size.Y) * 0.5f)), Style.TextSecondary, trailing);
        }

        return clicked;
    }

    /// <summary>
    /// A figure tile: a label, a big value, an optional change with an arrow, and an optional
    /// sparkline. Spans the available width; put several in a <see cref="Grid"/>.
    /// </summary>
    /// <param name="label">What the figure is.</param>
    /// <param name="value">The figure, formatted by the caller.</param>
    /// <param name="change">The change, for example "+12 today", or null.</param>
    /// <param name="changeIsGood">Whether the change is good news: an up arrow in the ok colour, else a down arrow in the danger colour.</param>
    /// <param name="series">Recent values for the sparkline, or empty for none.</param>
    public void StatTile(string label, string value, string? change = null, bool changeIsGood = true, ReadOnlySpan<float> series = default)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(value);
        ThrowIfClosed();
        using (Card())
        {
            Caption(label);
            using (Font(FontRole.Display))
            {
                ImGui.PushStyleColor(ImGuiCol.Text, Style.Title);
                ImGui.TextUnformatted(value);
                ImGui.PopStyleColor();
            }

            if (change is not null)
            {
                using var font = Font(FontRole.Small);
                var min = ImGui.GetCursorScreenPos();
                var lineHeight = ImGui.GetTextLineHeight();
                var ink = changeIsGood ? Style.Ok.Fill : Style.Danger.Fill;
                var text = changeIsGood ? Style.AccentText : Style.Danger.Text;
                var a = lineHeight * 0.32f;
                var c = min + new Vector2(a, lineHeight * 0.5f);
                if (changeIsGood)
                {
                    ImGui.GetWindowDrawList().AddTriangleFilled(c + new Vector2(-a, a * 0.6f), c + new Vector2(a, a * 0.6f), c + new Vector2(0f, -a * 0.8f), ink == 0 ? text : text);
                }
                else
                {
                    ImGui.GetWindowDrawList().AddTriangleFilled(c + new Vector2(-a, -a * 0.6f), c + new Vector2(0f, a * 0.8f), c + new Vector2(a, -a * 0.6f), text);
                }

                ImGui.GetWindowDrawList().AddText(min + new Vector2((a * 2f) + Px(Style.SpaceUnit * 1.5f), 0f), text, change);
                ImGui.Dummy(new Vector2(0f, lineHeight));
            }

            if (!series.IsEmpty)
            {
                ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
                Sparkline(series, 32f);
            }
        }
    }

    /// <summary>A small line chart without axes, the last value marked, an area beneath.</summary>
    /// <param name="values">The values, oldest first; at most 256 are drawn.</param>
    /// <param name="height">The height in unscaled pixels.</param>
    public void Sparkline(ReadOnlySpan<float> values, float height = 32f)
    {
        ThrowIfClosed();
        var min = ImGui.GetCursorScreenPos();
        var width = ImGui.CalcItemWidth();
        var h = Px(height);
        ImGui.Dummy(new Vector2(width, h));
        var count = Math.Min(values.Length, MaxChartPoints);
        if (count < 2)
        {
            return;
        }

        values = values[^count..];
        var range = ChartMath.Range(values);
        Span<Vector2> points = stackalloc Vector2[count];
        for (var i = 0; i < count; i++)
        {
            points[i] = new Vector2(min.X + (width * i / (count - 1)), min.Y + h - (h * range.Share(values[i])));
        }

        var drawList = ImGui.GetWindowDrawList();
        var bottom = min.Y + h;
        var area = PackedColor.Fade(Style.Accent.Fill, 0.18f);
        for (var i = 0; i < count - 1; i++)
        {
            drawList.AddQuadFilled(points[i], points[i + 1], new Vector2(points[i + 1].X, bottom), new Vector2(points[i].X, bottom), area);
        }

        drawList.AddPolyline(ref points[0], count, Style.Accent.Fill, ImDrawFlags.None, Px(1.6f));
        drawList.AddCircleFilled(points[count - 1], Px(3f), Style.AccentText);
    }

    /// <summary>A bar chart: one bar per value from zero, a label under each, the value on hover.</summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="values">The values; at most 256.</param>
    /// <param name="labels">One short label per bar, or null.</param>
    /// <param name="height">The height of the bars' area in unscaled pixels.</param>
    public void BarChart(string id, ReadOnlySpan<float> values, IReadOnlyList<string>? labels = null, float height = 120f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var count = Math.Min(values.Length, MaxChartPoints);
        var min = ImGui.GetCursorScreenPos();
        var width = ImGui.CalcItemWidth();
        var h = Px(height);
        var range = ChartMath.Range(values[..count], fromZero: true);
        var drawList = ImGui.GetWindowDrawList();
        var slot = count > 0 ? width / count : width;
        var bar = slot * 0.62f;
        var zero = min.Y + h - (h * range.Share(0f));
        Span<char> text = stackalloc char[24];
        ImGui.PushID(id);
        for (var i = 0; i < count; i++)
        {
            var x = min.X + (slot * i) + ((slot - bar) * 0.5f);
            var top = min.Y + h - (h * range.Share(values[i]));
            ImGui.SetCursorScreenPos(new Vector2(min.X + (slot * i), min.Y));
            ImGui.PushID(i);
            ImGui.InvisibleButton("##bar", new Vector2(MathF.Max(1f, slot), h));
            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var a = new Vector2(x, MathF.Min(top, zero));
            var b = new Vector2(x + bar, MathF.Max(top, zero));
            var cut = MathF.Min(Px(Style.BadgeCorner * 0.6f), bar * 0.3f);
            painter.Fill(drawList, a, b, Style.Shape, new Core.Geometry.Corners(cut, cut, 0f, 0f), 0f, hovered ? Style.AccentHover : Style.Accent.Fill);
            if (hovered)
            {
                if (values[i].TryFormat(text, out var written, "0.##", System.Globalization.CultureInfo.CurrentCulture))
                {
                    using var font = Font(FontRole.Numeric);
                    var size = ImGui.CalcTextSize(text[..written]);
                    drawList.AddText(new Vector2(x + ((bar - size.X) * 0.5f), a.Y - size.Y - Px(2f)), Style.Title, text[..written]);
                }
            }
        }

        ImGui.PopID();
        drawList.AddLine(new Vector2(min.X, zero), new Vector2(min.X + width, zero), Style.Rule, Px(Style.LineWidth));
        ImGui.SetCursorScreenPos(new Vector2(min.X, min.Y + h + Px(Style.SpaceUnit)));
        if (labels is not null)
        {
            using var font = Font(FontRole.Small);
            for (var i = 0; i < Math.Min(count, labels.Count); i++)
            {
                var size = ImGui.CalcTextSize(labels[i]);
                drawList.AddText(new Vector2(min.X + (slot * i) + ((slot - size.X) * 0.5f), min.Y + h + Px(Style.SpaceUnit)), Style.TextMuted, labels[i]);
            }

            ImGui.Dummy(new Vector2(width, ImGui.GetTextLineHeight()));
        }
        else
        {
            ImGui.Dummy(new Vector2(width, 0f));
        }
    }

    /// <summary>A half-circle gauge with the share written in its middle and a label beneath.</summary>
    /// <param name="fraction">The share, 0 to 1.</param>
    /// <param name="label">A label under the figure, or null.</param>
    /// <param name="diameter">The size in unscaled pixels.</param>
    public void Gauge(float fraction, string? label = null, float diameter = 140f)
    {
        ThrowIfClosed();
        fraction = Math.Clamp(float.IsNaN(fraction) ? 0f : fraction, 0f, 1f);
        var size = Px(diameter);
        var min = ImGui.GetCursorScreenPos();
        var height = (size * 0.5f) + Px(Style.SpaceUnit * 6f);
        ImGui.Dummy(new Vector2(size, height));
        var drawList = ImGui.GetWindowDrawList();
        var thickness = MathF.Max(Px(6f), size * 0.08f);
        var center = min + new Vector2(size * 0.5f, size * 0.5f);
        var radius = (size - thickness) * 0.5f;
        drawList.PathClear();
        drawList.PathArcTo(center, radius, MathF.PI, MathF.Tau, 48);
        drawList.PathStroke(Style.Field, ImDrawFlags.None, thickness);
        if (fraction > 0f)
        {
            drawList.PathClear();
            drawList.PathArcTo(center, radius, MathF.PI, MathF.PI + (MathF.PI * fraction), Math.Max(6, (int)(48 * fraction)));
            drawList.PathStroke(Style.Accent.Fill, ImDrawFlags.None, thickness);
        }

        Span<char> text = stackalloc char[16];
        if (fraction.TryFormat(text, out var written, "P0", System.Globalization.CultureInfo.CurrentCulture))
        {
            using var font = Font(FontRole.Display);
            var textSize = ImGui.CalcTextSize(text[..written]);
            drawList.AddText(new Vector2(center.X - (textSize.X * 0.5f), center.Y - textSize.Y), Style.Title, text[..written]);
        }

        if (label is not null)
        {
            using var font = Font(FontRole.Small);
            var labelSize = ImGui.CalcTextSize(label);
            drawList.AddText(new Vector2(center.X - (labelSize.X * 0.5f), center.Y + Px(Style.SpaceUnit)), Style.TextMuted, label);
        }
    }

    /// <summary>A vertical timeline: a line with a state marker per entry, its time, title and text.</summary>
    public void Timeline(IReadOnlyList<TimelineEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ThrowIfClosed();
        var drawList = ImGui.GetWindowDrawList();
        var lineHeight = ImGui.GetTextLineHeight();
        var marker = lineHeight * 0.85f;
        var rail = Px(Style.LineWidth) * 2f;
        float whenWidth = 0f;
        using (Font(FontRole.Numeric))
        {
            foreach (var entry in entries)
            {
                whenWidth = MathF.Max(whenWidth, ImGui.CalcTextSize(entry.When).X);
            }
        }

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var min = ImGui.GetCursorScreenPos();
            using (Font(FontRole.Numeric))
            {
                drawList.AddText(min, Style.TextMuted, entry.When);
            }

            var railX = min.X + whenWidth + Px(Style.SpaceUnit * 4f) + (marker * 0.5f);
            var textX = railX + (marker * 0.5f) + Px(Style.SpaceUnit * 3f);
            ImGui.SetCursorScreenPos(new Vector2(textX, min.Y));
            ImGui.BeginGroup();
            ImGui.PushStyleColor(ImGuiCol.Text, Style.Title);
            ImGui.TextUnformatted(entry.Title);
            ImGui.PopStyleColor();
            if (entry.Text is not null)
            {
                Paragraph(entry.Text, Style.TextSecondary);
            }

            ImGui.EndGroup();
            var bottom = ImGui.GetItemRectMax().Y + Px(Style.SpaceUnit * 3f);
            if (i < entries.Count - 1)
            {
                drawList.AddLine(new Vector2(railX, min.Y + marker), new Vector2(railX, bottom + Px(2f)), Style.Rule, rail);
            }

            var (fill, filled) = entry.State switch
            {
                BadgeState.Ok => (Style.Ok.Fill, true),
                BadgeState.Wait => (Style.Wait.Fill, true),
                BadgeState.Danger => (Style.Danger.Fill, true),
                BadgeState.Miss => (Style.Miss.Fill, true),
                _ => (Style.TextMuted, false),
            };
            Glyphs.Diamond(drawList, new Vector2(railX - (marker * 0.5f), min.Y + ((lineHeight - marker) * 0.5f)), marker, fill, filled, Px(1.5f));
            ImGui.SetCursorScreenPos(new Vector2(min.X, bottom));
            ImGui.Dummy(Vector2.Zero);
        }
    }

    /// <summary>
    /// A countdown: the time left in big figures, a label beneath; in the house colour in its last
    /// minute. Nothing below zero.
    /// </summary>
    public void Countdown(TimeSpan remaining, string? label = null)
    {
        ThrowIfClosed();
        Span<char> text = stackalloc char[16];
        var written = Durations.Format(remaining, text);
        using (Font(FontRole.Display))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, remaining.TotalSeconds < 60 ? Style.HouseText : Style.Title);
            var min = ImGui.GetCursorScreenPos();
            var size = ImGui.CalcTextSize(text[..written]);
            ImGui.Dummy(size);
            ImGui.GetWindowDrawList().AddText(min, ImGui.GetColorU32(ImGuiCol.Text), text[..written]);
            ImGui.PopStyleColor();
        }

        if (label is not null)
        {
            Caption(label);
        }
    }

    /// <summary>
    /// A heat map: a grid of cells whose fill grows with their value, for example the weather
    /// forecast per zone and time or activity per day. Values outside 0 to 1 are clamped.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="columns">Cells per row.</param>
    /// <param name="values">The values, row by row, 0 to 1.</param>
    /// <param name="columnLabels">A label above each column, or null.</param>
    /// <param name="rowLabels">A label before each row, or null.</param>
    public void Heatmap(string id, int columns, ReadOnlySpan<float> values, IReadOnlyList<string>? columnLabels = null, IReadOnlyList<string>? rowLabels = null)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        if (columns <= 0 || values.IsEmpty)
        {
            return;
        }

        var rows = (values.Length + columns - 1) / columns;
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        float labelWidth = 0f;
        float smallHeight;
        using (Font(FontRole.Small))
        {
            smallHeight = ImGui.GetTextLineHeight();
            if (rowLabels is not null)
            {
                foreach (var label in rowLabels)
                {
                    labelWidth = MathF.Max(labelWidth, ImGui.CalcTextSize(label).X);
                }

                labelWidth += Px(Style.SpaceUnit * 2f);
            }
        }

        var width = ImGui.CalcItemWidth() - labelWidth;
        var cell = MathF.Min(width / columns, Px(28f));
        var gap = Px(2f);
        var top = min.Y + (columnLabels is null ? 0f : smallHeight + Px(2f));
        using (Font(FontRole.Small))
        {
            if (columnLabels is not null)
            {
                for (var c = 0; c < Math.Min(columns, columnLabels.Count); c++)
                {
                    var size = ImGui.CalcTextSize(columnLabels[c]);
                    drawList.AddText(new Vector2(min.X + labelWidth + (c * cell) + ((cell - size.X) * 0.5f), min.Y), Style.TextMuted, columnLabels[c]);
                }
            }

            for (var r = 0; r < rows; r++)
            {
                if (rowLabels is not null && r < rowLabels.Count)
                {
                    drawList.AddText(new Vector2(min.X, top + (r * cell) + ((cell - smallHeight) * 0.5f)), Style.TextMuted, rowLabels[r]);
                }
            }
        }

        ImGui.PushID(id);
        for (var i = 0; i < values.Length; i++)
        {
            var r = i / columns;
            var c = i % columns;
            var cellMin = new Vector2(min.X + labelWidth + (c * cell), top + (r * cell));
            var value = Math.Clamp(float.IsNaN(values[i]) ? 0f : values[i], 0f, 1f);
            drawList.AddRectFilled(cellMin, cellMin + new Vector2(cell - gap), PackedColor.Lerp(Style.Field, Style.Accent.Fill, value));
            if (ImGui.IsMouseHoveringRect(cellMin, cellMin + new Vector2(cell - gap)))
            {
                drawList.AddRect(cellMin, cellMin + new Vector2(cell - gap), Style.Title, 0f, ImDrawFlags.None, Px(1.5f));
            }
        }

        ImGui.PopID();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(labelWidth + (columns * cell), top - min.Y + (rows * cell)));
    }

    /// <summary>
    /// A placeholder while content loads: blocks in the card colour with a band of light passing
    /// over them; still under reduced motion.
    /// </summary>
    /// <param name="lines">How many text lines to suggest.</param>
    public void Skeleton(int lines = 3)
    {
        ThrowIfClosed();
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var band = ReducedMotion ? -1f : (float)((Now * 0.6) % 1.6) - 0.3f;
        for (var i = 0; i < Math.Max(1, lines); i++)
        {
            var share = i == lines - 1 ? 0.6f : 1f - (i * 0.08f);
            var a = new Vector2(min.X, min.Y + (i * (lineHeight + Px(Style.SpaceUnit * 2f))));
            var b = a + new Vector2(width * share, lineHeight);
            painter.Fill(drawList, a, b, Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, Style.Card);
            if (band > -0.3f)
            {
                var x = a.X + ((b.X - a.X) * band);
                var w = Px(60f);
                var light = PackedColor.Fade(Style.Text, 0.07f);
                var clear = light & 0x00FFFFFFu;
                drawList.PushClipRect(a, b, true);
                drawList.AddRectFilledMultiColor(new Vector2(x - w, a.Y), new Vector2(x, b.Y), clear, light, light, clear);
                drawList.AddRectFilledMultiColor(new Vector2(x, a.Y), new Vector2(x + w, b.Y), light, clear, clear, light);
                drawList.PopClipRect();
            }
        }

        ImGui.Dummy(new Vector2(width, (lines * (lineHeight + Px(Style.SpaceUnit * 2f))) - Px(Style.SpaceUnit * 2f)));
    }

    /// <summary>A spinner for work in progress: an arc turning around a ring; three still dots under reduced motion.</summary>
    /// <param name="size">The size in unscaled pixels.</param>
    public void Spinner(float size = 22f)
    {
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side));
        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(side * 0.5f);
        if (ReducedMotion)
        {
            for (var d = -1; d <= 1; d++)
            {
                drawList.AddCircleFilled(center + new Vector2(d * side * 0.3f, 0f), side * 0.09f, Style.Accent.Fill);
            }

            return;
        }

        var thickness = MathF.Max(Px(2f), side * 0.12f);
        var radius = (side - thickness) * 0.5f;
        drawList.AddCircle(center, radius, Style.Field, 32, thickness);
        var start = (float)(Now * 5.0 % MathF.Tau);
        drawList.PathClear();
        drawList.PathArcTo(center, radius, start, start + (MathF.PI * 0.6f), 12);
        drawList.PathStroke(Style.Accent.Fill, ImDrawFlags.None, thickness);
    }

    /// <summary>
    /// A callout in the content: a bar on the left in the kind's colour, an icon, a title and a
    /// sentence or two. For notices that belong to a place in a view rather than to a moment.
    /// </summary>
    public void Callout(string title, string text, CalloutKind kind = CalloutKind.Info)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        var (edge, ink) = kind switch
        {
            CalloutKind.Success => (Style.Ok.Fill, Style.Ok.Text),
            CalloutKind.Warning => (Style.Wait.Fill, Style.Wait.Text),
            CalloutKind.Error => (Style.Danger.Fill, Style.Danger.Text),
            _ => (Style.AccentLine, Style.AccentText),
        };

        var width = ImGui.GetContentRegionAvail().X;
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var pad = Px(Style.SpaceUnit * 3f);
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight;

        // Measured first and the background drawn before the text: a callout may sit inside a
        // card, whose channels are in use, so it cannot draw behind itself afterwards.
        var textLeft = min.X + pad + Px(3f) + icon + Px(Style.SpaceUnit * 3f);
        var wrap = MathF.Max(Px(40f), min.X + width - pad - textLeft);
        var textHeight = ImGui.CalcTextSize(title, false, wrap).Y + ImGui.GetStyle().ItemSpacing.Y + ImGui.CalcTextSize(text, false, wrap).Y;
        var max = new Vector2(min.X + width, min.Y + textHeight + (pad * 2f));
        painter.Fill(drawList, min, max, Style.Shape, CornersFor(Style.ChipCorner), 0f, PackedColor.Fade(edge, 0.14f));
        drawList.AddRectFilled(min, new Vector2(min.X + Px(3f), max.Y), edge);
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        var iconMin = min + new Vector2(pad + Px(3f), pad);
        switch (kind)
        {
            case CalloutKind.Success:
                Glyphs.Check(drawList, iconMin, icon, ink, thickness);
                break;
            case CalloutKind.Warning:
                Glyphs.Clock(drawList, iconMin, icon, ink, thickness);
                break;
            case CalloutKind.Error:
                Glyphs.Exclamation(drawList, iconMin, icon, ink, thickness);
                break;
            default:
                Glyphs.Diamond(drawList, iconMin, icon, ink, filled: false, thickness);
                break;
        }

        ImGui.SetCursorScreenPos(new Vector2(iconMin.X + icon + Px(Style.SpaceUnit * 3f), min.Y + pad));
        ImGui.BeginGroup();
        ImGui.PushTextWrapPos(min.X + width - pad - ImGui.GetWindowPos().X);
        ImGui.PushStyleColor(ImGuiCol.Text, ink);
        ImGui.TextUnformatted(title);
        ImGui.PopStyleColor();
        ImGui.PushStyleColor(ImGuiCol.Text, Style.TextSecondary);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
        ImGui.PopTextWrapPos();
        ImGui.EndGroup();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);
    }
}
