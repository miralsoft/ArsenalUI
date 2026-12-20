using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Motion;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A status a status dot shows; each has its own shape as well as its colour.</summary>
public enum StatusKind
{
    /// <summary>Working: a filled dot that pulses.</summary>
    Online,

    /// <summary>Busy or waiting: a half-filled dot.</summary>
    Busy,

    /// <summary>Failed: a filled diamond.</summary>
    Error,

    /// <summary>Off: a hollow ring.</summary>
    Offline,
}

public sealed partial class ArFrame
{
    private const int MaxSlices = 12;

    private readonly Dictionary<uint, DateOnly> calendarMonths = [];
    private readonly Dictionary<uint, (DateOnly? First, DateOnly? Last)> calendarRanges = [];

    /// <summary>
    /// A ring chart, or a pie chart with <paramref name="pie"/>, with a legend beside it: one slice
    /// per value in the theme's colours, its share written in the legend; a slice lifts under the
    /// pointer. Text in the middle of the ring, or null.
    /// </summary>
    public void DonutChart(string id, ReadOnlySpan<float> values, IReadOnlyList<string> labels, string? center = null, float diameter = 140f, bool pie = false)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(labels);
        ThrowIfClosed();
        var count = Math.Min(values.Length, MaxSlices);
        var total = 0f;
        for (var i = 0; i < count; i++)
        {
            total += MathF.Max(0f, values[i]);
        }

        var size = Px(diameter);
        var min = ImGui.GetCursorScreenPos();
        var lineHeight = ImGui.GetTextLineHeight();
        var legendWidth = 0f;
        for (var i = 0; i < Math.Min(count, labels.Count); i++)
        {
            legendWidth = MathF.Max(legendWidth, SafeText.Size(labels[i]).X);
        }

        legendWidth += lineHeight + Px(70f);
        var legendHeight = count * (lineHeight + Px(Style.SpaceUnit * 1.5f));
        ImGui.Dummy(new Vector2(size + Px(Style.Gap) + legendWidth, MathF.Max(size, legendHeight)));
        var drawList = ImGui.GetWindowDrawList();
        var middle = min + new Vector2(size * 0.5f);
        var radius = size * 0.5f;
        var thickness = pie ? radius : MathF.Max(Px(10f), size * 0.16f);
        var mouse = ImGui.GetIO().MousePos - middle;
        var mouseAngle = MathF.Atan2(mouse.Y, mouse.X);
        var mouseShare = (((mouseAngle + (MathF.PI / 2f)) / MathF.Tau) + 1f) % 1f;
        var mouseInside = mouse.Length() <= radius + Px(4f) && mouse.Length() >= radius - thickness;

        if (total <= 0f)
        {
            drawList.AddCircle(middle, radius - (thickness * 0.5f), Style.Field, 48, thickness);
        }

        var start = 0f;
        var hovered = -1;
        for (var i = 0; i < count; i++)
        {
            var share = total > 0f ? MathF.Max(0f, values[i]) / total : 0f;
            if (share <= 0f)
            {
                continue;
            }

            var lifted = mouseInside && mouseShare >= start && mouseShare < start + share;
            if (lifted)
            {
                hovered = i;
            }

            var a0 = (-MathF.PI / 2f) + (start * MathF.Tau);
            var a1 = a0 + (share * MathF.Tau);
            var color = SliceColor(i);
            var grow = lifted ? Px(4f) : 0f;
            var segments = Math.Max(4, (int)(48 * share));
            if (pie)
            {
                // A pie slice over half the circle is not convex, so it is filled in two halves.
                var mid = share > 0.5f ? a0 + ((a1 - a0) * 0.5f) : a1;
                FillSlice(drawList, middle, radius + grow, a0, mid, color, segments);
                if (share > 0.5f)
                {
                    FillSlice(drawList, middle, radius + grow, mid, a1, color, segments);
                }
            }
            else
            {
                drawList.PathClear();
                drawList.PathArcTo(middle, radius - (thickness * 0.5f) + (grow * 0.5f), a0 + 0.01f, a1 - 0.01f, segments);
                drawList.PathStroke(color, ImDrawFlags.None, thickness + grow);
            }

            start += share;
        }

        if (!pie)
        {
            Span<char> text = stackalloc char[16];
            scoped ReadOnlySpan<char> shown = center;
            if (hovered >= 0 && (values[hovered] / total).TryFormat(text, out var written, "P0", CultureInfo.CurrentCulture))
            {
                shown = text[..written];
            }

            if (!shown.IsEmpty)
            {
                using var font = Font(FontRole.Heading);
                var textSize = SafeText.Size(shown);
                SafeText.Draw(drawList, middle - (textSize * 0.5f), Style.Title, shown);
            }
        }

        // The legend: a square in the slice's colour, the label, the share.
        var legendX = min.X + size + Px(Style.Gap);
        var legendY = min.Y + MathF.Max(0f, (size - legendHeight) * 0.5f);
        Span<char> percent = stackalloc char[16];
        for (var i = 0; i < Math.Min(count, labels.Count); i++)
        {
            var y = legendY + (i * (lineHeight + Px(Style.SpaceUnit * 1.5f)));
            var mark = lineHeight * 0.7f;
            painter.Fill(drawList, new Vector2(legendX, y + ((lineHeight - mark) * 0.5f)), new Vector2(legendX + mark, y + ((lineHeight + mark) * 0.5f)), Style.Shape, CornersFor(Style.BadgeCorner * 0.4f), 0f, SliceColor(i));
            SafeText.Draw(drawList, new Vector2(legendX + lineHeight, y), i == hovered ? Style.Title : Style.TextSecondary, labels[i]);
            var share = total > 0f ? MathF.Max(0f, values[i]) / total : 0f;
            if (share.TryFormat(percent, out var written, "P0", CultureInfo.CurrentCulture))
            {
                using var font = Font(FontRole.Numeric);
                var w = SafeText.Size(percent[..written]).X;
                SafeText.Draw(drawList, new Vector2(min.X + size + Px(Style.Gap) + legendWidth - w, y), Style.TextMuted, percent[..written]);
            }
        }

        if (hovered >= 0 && hovered < labels.Count)
        {
            ShowTooltip(labels[hovered]);
        }
    }

    /// <summary>
    /// A month calendar: the month with previous and next, weekday names, today outlined, a dot per
    /// marked day (up to three), the selected day filled. Weeks start on Monday.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="selected">The selected day, or null; set on a click.</param>
    /// <param name="marks">How many marks a day carries, for example events; null for none.</param>
    /// <returns>True on the frame a day was clicked.</returns>
    public bool Calendar(string id, ref DateOnly? selected, Func<DateOnly, int>? marks = null) => CalendarCore(id, ref selected, marks, null);

    /// <summary>
    /// A month calendar with coloured marks, for example one colour per team: up to three dots per
    /// day in the colours given, and "+N" when there are more. Pair it with <see cref="CalendarLegend"/>.
    /// </summary>
    /// <returns>True on the frame a day was clicked.</returns>
    public bool Calendar(string id, ref DateOnly? selected, Func<DateOnly, IReadOnlyList<uint>> coloredMarks)
    {
        ArgumentNullException.ThrowIfNull(coloredMarks);
        return CalendarCore(id, ref selected, null, coloredMarks);
    }

    /// <summary>
    /// <see cref="Calendar(string, ref DateOnly?, Func{DateOnly, int})"/> with options, for example
    /// the days before today dimmed.
    /// </summary>
    /// <returns>True on the frame a day was clicked.</returns>
    public bool Calendar(string id, ref DateOnly? selected, Func<DateOnly, int>? marks, CalendarOptions options)
    {
        calendarDimPast = options.DimPast;
        try
        {
            return CalendarCore(id, ref selected, marks, null);
        }
        finally
        {
            calendarDimPast = false;
        }
    }

    /// <summary>The calendar with coloured marks and options, for example the days before today dimmed.</summary>
    /// <returns>True on the frame a day was clicked.</returns>
    public bool Calendar(string id, ref DateOnly? selected, Func<DateOnly, IReadOnlyList<uint>> coloredMarks, CalendarOptions options)
    {
        ArgumentNullException.ThrowIfNull(coloredMarks);
        calendarDimPast = options.DimPast;
        try
        {
            return CalendarCore(id, ref selected, null, coloredMarks);
        }
        finally
        {
            calendarDimPast = false;
        }
    }

    // Whether the calendar drawn now dims the days before today.
    private bool calendarDimPast;

    /// <summary>The legend of a calendar's colours: a dot and a name each, on one line, wrapping.</summary>
    public void CalendarLegend(IReadOnlyList<(string Name, uint Color)> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        using var font = Font(FontRole.Small);
        for (var i = 0; i < entries.Count; i++)
        {
            var (name, color) = entries[i];
            var size = new Vector2(lineHeight + SafeText.Size(name).X, lineHeight);
            if (i > 0)
            {
                ImGui.SameLine(0f, Px(Style.Gap));
            }

            WrapIfNeeded(size.X);
            var at = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            var drawList = ImGui.GetWindowDrawList();
            drawList.AddCircleFilled(at + new Vector2(lineHeight * 0.35f, lineHeight * 0.5f), lineHeight * 0.22f, color);
            SafeText.Draw(drawList, at + new Vector2(lineHeight * 0.8f, 0f), Style.TextSecondary, name);
        }
    }

    private bool CalendarCore(string id, ref DateOnly? selected, Func<DateOnly, int>? marks, Func<DateOnly, IReadOnlyList<uint>>? coloredMarks)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var today = DateOnly.FromDateTime(DateTime.Now);
        if (!calendarMonths.TryGetValue(key, out var shown))
        {
            shown = selected ?? today;
            calendarMonths[key] = shown;
        }

        // Kept inside the range the plugin set: months outside it are not shown.
        var range = calendarRanges.GetValueOrDefault(key);
        shown = ClampMonth(shown, range);
        calendarMonths[key] = shown;

        var grid = CalendarMath.Month(shown);

        // As wide as the page allows, up to a size where a month still reads as one; on a panel of its
        // own, sized by last frame, so the days and marks do not sink into a dark page. Not in the
        // date field's popover, which is a panel already.
        var panel = !calendarPlain;
        var pad = panel ? Px(Style.SpaceUnit * 3f) : 0f;
        var outer = MathF.Min(AvailableWidth(), Px(840f));
        var width = outer - (pad * 2f);
        var cell = width / 7f;
        var lineHeight = ImGui.GetTextLineHeight();
        var panelMin = ImGui.GetCursorScreenPos();
        var min = panelMin + new Vector2(pad);
        var drawList = ImGui.GetWindowDrawList();
        if (panel && calendarHeights.TryGetValue(key, out var lastHeight))
        {
            painter.Surface(drawList, panelMin, panelMin + new Vector2(outer, lastHeight), Style.Shape, CornersFor(Style.CardCorner), Style.Card, Style.CardLine, Px(Style.LineWidth));
        }
        var changed = false;
        ImGui.PushID(id);

        // The heading: month and year between previous and next.
        Span<char> heading = stackalloc char[40];
        var monthName = host.Texts.Months[grid.First.Month - 1];
        var headingLength = Math.Min(monthName.Length, 30);
        monthName.AsSpan(0, headingLength).CopyTo(heading);
        heading[headingLength++] = ' ';
        grid.First.Year.TryFormat(heading[headingLength..], out var yearLength);
        headingLength += yearLength;
        using (Font(FontRole.Heading))
        {
            var headingSize = SafeText.Size(heading[..headingLength]);
            SafeText.Draw(drawList, new Vector2(min.X + ((width - headingSize.X) * 0.5f), min.Y + Px(2f)), Style.Title, heading[..headingLength]);
        }

        var arrow = lineHeight + Px(Style.SpaceUnit * 2f);
        for (var side = 0; side < 2; side++)
        {
            var at = new Vector2(side == 0 ? min.X : min.X + width - arrow, min.Y);
            var target = shown.AddMonths(side == 0 ? -1 : 1);
            var open = ClampMonth(target, range) == target;
            if (!open)
            {
                continue;
            }

            if (TitleBarButton(side == 0 ? "##previous" : "##next", at, arrow, null, out var arrowHovered))
            {
                shown = target;
                calendarMonths[key] = shown;
            }

            var c = at + new Vector2(arrow * 0.5f);
            var s = arrow * 0.14f;
            var dir = side == 0 ? -1f : 1f;
            var ink = arrowHovered ? Style.Text : Style.TextMuted;
            drawList.AddLine(c + new Vector2(-s * dir, -s * 1.5f), c + new Vector2(s * dir, 0f), ink, Px(1.6f));
            drawList.AddLine(c + new Vector2(s * dir, 0f), c + new Vector2(-s * dir, s * 1.5f), ink, Px(1.6f));
        }

        var y = min.Y + arrow + Px(Style.SpaceUnit);
        using (Font(FontRole.Small))
        {
            for (var d = 0; d < 7; d++)
            {
                var name = host.Texts.Weekdays[d];
                var size = SafeText.Size(name);
                SafeText.Draw(drawList, new Vector2(min.X + (d * cell) + ((cell - size.X) * 0.5f), y), d >= 5 ? Style.HouseText : Style.TextMuted, name);
            }

            y += ImGui.GetTextLineHeight() + Px(Style.SpaceUnit);
        }

        Span<char> digits = stackalloc char[4];
        var cellHeight = MathF.Min(cell * 0.8f, Px(96f));
        var dotRadius = MathF.Max(Px(2.2f), MathF.Min(Px(3.5f), cell * 0.045f));
        var dotStep = dotRadius * 2.8f;
        for (var index = 0; index < grid.Weeks * 7; index++)
        {
            if (grid.DateAt(index) is not { } date)
            {
                continue;
            }

            var cellMin = new Vector2(min.X + ((index % 7) * cell), y + ((index / 7) * cellHeight));
            var cellSize = new Vector2(cell - Px(2f), cellHeight - Px(2f));
            ImGui.SetCursorScreenPos(cellMin);
            ImGui.PushID(index);
            if (Clickable("##day", cellSize))
            {
                selected = date;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var isSelected = selected == date;
            var isToday = date == today;

            // With DimPast, the days before today in the muted colour, marks faded; still clickable.
            var past = calendarDimPast && date < today && !isSelected;
            if (isSelected || hovered)
            {
                painter.Fill(drawList, cellMin, cellMin + cellSize, Style.Shape, CornersFor(Style.BadgeCorner), 0f, isSelected ? Style.Accent.Fill : Style.Card);
            }

            if (isToday && !isSelected)
            {
                painter.Stroke(drawList, cellMin, cellMin + cellSize, Style.Shape, CornersFor(Style.BadgeCorner), Px(0.5f), Style.House.Fill, Px(1.5f));
            }

            date.Day.TryFormat(digits, out var written);
            var numberBottom = 0f;
            using (Font(FontRole.Numeric))
            {
                var size = SafeText.Size(digits[..written]);
                numberBottom = ((cellSize.Y - size.Y) * 0.4f) + size.Y;
                SafeText.Draw(drawList, cellMin + new Vector2((cellSize.X - size.X) * 0.5f, (cellSize.Y - size.Y) * 0.4f), isSelected ? Style.Accent.Text : past ? Style.TextFaint : Style.Text, digits[..written]);
            }

            var colors = coloredMarks?.Invoke(date);
            var total = colors?.Count ?? marks?.Invoke(date) ?? 0;
            // A wide day holds more marks; what does not fit is counted as "+N".
            var fit = Math.Clamp((int)((cellSize.X - Px(8f)) / dotStep), 3, 8);
            var count = Math.Min(fit, total);

            // Between the number and the bottom edge, clear of the outline round today.
            var dotY = MathF.Min(numberBottom + ((cellSize.Y - numberBottom) * 0.45f), cellSize.Y - dotRadius - Px(Style.SpaceUnit * 2f));
            for (var m = 0; m < count; m++)
            {
                var dot = new Vector2(cellMin.X + (cellSize.X * 0.5f) + ((m - ((count - 1) * 0.5f)) * dotStep), cellMin.Y + dotY);
                var dotColor = colors is not null ? colors[m] : isSelected ? Style.Accent.Text : Style.House.Fill;
                drawList.AddCircleFilled(dot, dotRadius, past ? PackedColor.Fade(dotColor, 0.45f) : dotColor);
            }

            if (total > fit)
            {
                // More than fit: "+N" in the top right corner of the day.
                var more = digits;
                more[0] = '+';
                (total - fit).TryFormat(more[1..], out var w, provider: CultureInfo.InvariantCulture);
                using var small = Font(FontRole.Small);
                var moreSize = SafeText.Size(more[..(w + 1)]);
                SafeText.Draw(drawList, new Vector2(cellMin.X + cellSize.X - moreSize.X - Px(2f), cellMin.Y + Px(1f)), isSelected ? Style.Accent.Text : Style.TextMuted, more[..(w + 1)]);
            }
        }

        ImGui.PopID();
        var height = (y - min.Y) + (grid.Weeks * cellHeight) + (pad * 2f);
        calendarHeights[key] = height;
        ImGui.SetCursorScreenPos(panelMin);
        ImGui.Dummy(new Vector2(outer, height));
        return changed;
    }

    // Each calendar's height last frame, for its panel; whether the calendar is drawn without one.
    private readonly Dictionary<uint, float> calendarHeights = [];
    private bool calendarPlain;

    /// <summary>
    /// A comparison: a label, the value before, an arrow, the value after, and the change with a
    /// triangle, in the ok colour when it is better, in the danger colour when it is worse.
    /// </summary>
    public void Compare(string label, string before, string after, float change, bool higherIsBetter = true)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ThrowIfClosed();
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var height = lineHeight + Px(Style.SpaceUnit * 3f);
        ImGui.Dummy(new Vector2(width, height));
        var drawList = ImGui.GetWindowDrawList();
        var y = min.Y + ((height - lineHeight) * 0.5f);
        SafeText.Draw(drawList, new Vector2(min.X, y), Style.TextMuted, label);

        var better = change == 0f ? (bool?)null : (change > 0f) == higherIsBetter;
        var ink = better is null ? Style.TextMuted : better.Value ? Style.AccentText : Style.Danger.Text;
        Span<char> delta = stackalloc char[24];
        var written = 0;
        if (change > 0f)
        {
            delta[written++] = '+';
        }

        change.TryFormat(delta[written..], out var w, "0.##", CultureInfo.CurrentCulture);
        written += w;

        using var font = Font(FontRole.Numeric);
        var deltaSize = SafeText.Size(delta[..written]);
        var afterSize = SafeText.Size(after);
        var beforeSize = SafeText.Size(before);
        var right = min.X + width;
        var tri = lineHeight * 0.32f;
        SafeText.Draw(drawList, new Vector2(right - deltaSize.X, y), ink, delta[..written]);
        var triCenter = new Vector2(right - deltaSize.X - Px(Style.SpaceUnit * 2f) - tri, y + (lineHeight * 0.5f));
        if (change > 0f)
        {
            drawList.AddTriangleFilled(triCenter + new Vector2(-tri, tri * 0.6f), triCenter + new Vector2(tri, tri * 0.6f), triCenter + new Vector2(0f, -tri * 0.8f), ink);
        }
        else if (change < 0f)
        {
            drawList.AddTriangleFilled(triCenter + new Vector2(-tri, -tri * 0.6f), triCenter + new Vector2(0f, tri * 0.8f), triCenter + new Vector2(tri, -tri * 0.6f), ink);
        }

        var afterX = triCenter.X - tri - Px(Style.SpaceUnit * 4f) - afterSize.X;
        SafeText.Draw(drawList, new Vector2(afterX, y), Style.Title, after);
        var arrowX = afterX - Px(Style.SpaceUnit * 2f);
        drawList.AddLine(new Vector2(arrowX - Px(12f), y + (lineHeight * 0.5f)), new Vector2(arrowX, y + (lineHeight * 0.5f)), Style.TextFaint, Px(1.4f));
        drawList.AddLine(new Vector2(arrowX - Px(4f), y + (lineHeight * 0.5f) - Px(4f)), new Vector2(arrowX, y + (lineHeight * 0.5f)), Style.TextFaint, Px(1.4f));
        drawList.AddLine(new Vector2(arrowX - Px(4f), y + (lineHeight * 0.5f) + Px(4f)), new Vector2(arrowX, y + (lineHeight * 0.5f)), Style.TextFaint, Px(1.4f));
        SafeText.Draw(drawList, new Vector2(arrowX - Px(12f) - Px(Style.SpaceUnit * 2f) - beforeSize.X, y), Style.TextMuted, before);
        drawList.AddLine(new Vector2(min.X, min.Y + height), new Vector2(right, min.Y + height), Style.Rule, Px(Style.LineWidth));
    }

    /// <summary>
    /// An achievement: an icon in a house-colour frame, a title and a line. Locked ones are dimmed
    /// with a lock; one unlocked in the last ten seconds shines.
    /// </summary>
    public void Achievement(string title, string text, bool unlocked, FontAwesomeIcon icon = FontAwesomeIcon.Trophy, uint? gameIcon = null, DateTimeOffset? unlockedAt = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var badge = (lineHeight * 2f) + Px(Style.SpaceUnit * 2f);
        var height = badge + Px(Style.SpaceUnit * 3f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, height));
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), unlocked ? Style.Card : Style.Field, unlocked ? Style.House.Fill & 0x99FFFFFFu : Style.Rule, Px(Style.LineWidth));

        var badgeMin = min + new Vector2(Px(Style.SpaceUnit * 1.5f));
        var badgeMax = badgeMin + new Vector2(badge);
        painter.Surface(drawList, badgeMin, badgeMax, Style.Shape, CornersFor(Style.BadgeCorner * 1.5f), unlocked ? Style.HouseSoft : Style.Card, unlocked ? Style.House.Fill : Style.Edge, Px(2f));
        if (gameIcon is { } id)
        {
            DrawGameIcon(drawList, id, badgeMin + new Vector2(Px(4f)), badge - Px(8f), null, unlocked ? 0xFFFFFFFFu : 0x55FFFFFFu);
        }
        else
        {
            DrawIcon(drawList, unlocked ? icon : FontAwesomeIcon.Lock, badgeMin + new Vector2(badge * 0.5f), unlocked ? Style.HouseText : Style.TextFaint);
        }

        // A fresh unlock: a band of light passes over the badge, time-based, still under reduced motion.
        if (unlocked && unlockedAt is { } at && !ReducedMotion)
        {
            var age = (float)(DateTimeOffset.Now - at).TotalSeconds;
            if (age is >= 0f and < 10f)
            {
                var pass = (age % 2f) / 2f;
                var x = badgeMin.X + ((badge + Px(30f)) * pass) - Px(15f);
                drawList.PushClipRect(badgeMin, badgeMax, true);
                var light = PackedColor.Fade(0xFFFFFFFFu, 0.45f);
                var clear = light & 0x00FFFFFFu;
                drawList.AddRectFilledMultiColor(new Vector2(x - Px(12f), badgeMin.Y), new Vector2(x, badgeMax.Y), clear, light, light, clear);
                drawList.AddRectFilledMultiColor(new Vector2(x, badgeMin.Y), new Vector2(x + Px(12f), badgeMax.Y), light, clear, clear, light);
                drawList.PopClipRect();
            }
        }

        var textX = badgeMax.X + Px(Style.SpaceUnit * 3f);
        SafeText.Draw(drawList, new Vector2(textX, min.Y + Px(Style.SpaceUnit * 2f)), unlocked ? Style.Title : Style.TextMuted, title);
        using var font = Font(FontRole.Small);
        SafeText.Draw(drawList, new Vector2(textX, min.Y + Px(Style.SpaceUnit * 2f) + lineHeight), Style.TextMuted, unlocked ? text : host.Texts.AchievementLocked);
    }

    /// <summary>
    /// A status dot with a label: online fills and pulses, busy is half filled, an error is a
    /// diamond, offline a hollow ring, so the status reads without colour.
    /// </summary>
    public void StatusDot(StatusKind kind, string? label = null)
    {
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var dot = lineHeight * 0.55f;
        var labelWidth = label is null ? 0f : SafeText.Size(label).X + Px(Style.SpaceUnit * 2f);
        var min = LineBox(new Vector2(dot + Px(4f) + labelWidth, lineHeight));
        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2((dot * 0.5f) + Px(2f), lineHeight * 0.5f);
        var r = dot * 0.5f;
        switch (kind)
        {
            case StatusKind.Online:
                if (!ReducedMotion)
                {
                    var pulse = (float)(Now % 1.6) / 1.6f;
                    drawList.AddCircle(center, r + (r * 1.4f * pulse), PackedColor.Fade(Style.Ok.Fill, 1f - pulse), 24, Px(1.5f));
                }

                drawList.AddCircleFilled(center, r, PackedColor.Lerp(Style.Ok.Fill, Style.Ok.Text, 0.3f), 24);
                break;
            case StatusKind.Busy:
                drawList.AddCircle(center, r, Style.Wait.Text, 24, Px(1.5f));
                drawList.PathClear();
                drawList.PathArcTo(center, r, MathF.PI / 2f, MathF.PI * 1.5f, 12);
                drawList.PathFillConvex(Style.Wait.Text);
                break;
            case StatusKind.Error:
                Glyphs.Diamond(drawList, center - new Vector2(r * 1.2f), r * 2.4f, Style.Danger.Text, filled: true, 1f);
                break;
            default:
                drawList.AddCircle(center, r, Style.TextMuted, 24, Px(1.5f));
                break;
        }

        if (label is not null)
        {
            SafeText.Draw(drawList, new Vector2(min.X + dot + Px(4f) + Px(Style.SpaceUnit * 2f), min.Y), Style.TextSecondary, label);
        }
    }

    /// <summary>The confetti burst of <see cref="ArsenalWindow.Celebrate"/>, on top of the window, clipped to it.</summary>
    private void DrawCelebration(ArsenalWindow window, Vector2 pos, Vector2 max)
    {
        if (window.CelebrateRequested)
        {
            window.CelebrateRequested = false;
            window.CelebrateStart = ReducedMotion ? -1 : Now;
        }

        if (window.CelebrateStart < 0)
        {
            return;
        }

        var seconds = (float)(Now - window.CelebrateStart);
        if (seconds >= Confetti.Duration)
        {
            window.CelebrateStart = -1;
            return;
        }

        var drawList = ImGui.GetForegroundDrawList();
        drawList.PushClipRect(pos, max, true);
        var origin = new Vector2((pos.X + max.X) * 0.5f, pos.Y + ((max.Y - pos.Y) * 0.6f));
        var size = Px(5f);
        for (var i = 0; i < Confetti.Count; i++)
        {
            if (Confetti.Sample(i, seconds) is not { } piece)
            {
                continue;
            }

            var color = piece.Tint switch
            {
                0 => Style.House.Fill,
                1 => Style.Accent.Fill,
                2 => Style.HouseText,
                _ => Style.Ok.Text,
            };
            var at = origin + (piece.Offset * Scale);
            var dir = new Vector2(MathF.Cos(piece.Rotation), MathF.Sin(piece.Rotation)) * size;
            var side = new Vector2(-dir.Y, dir.X) * 0.5f;
            drawList.AddQuadFilled(at + dir, at + side, at - dir, at - side, PackedColor.Fade(color, piece.Alpha));
        }

        drawList.PopClipRect();
    }

    /// <summary>
    /// The theme's colour sequence for series, slices and calendar marks: eight colours from the
    /// theme's semantic colours, repeating. Use it for one colour per team or category, so marks and
    /// the legend that explains them agree.
    /// </summary>
    /// <param name="index">The place in the sequence, from 0.</param>
    public uint SeriesColor(int index) => SliceColor(Math.Abs(index));

    /// <summary>Shows month <paramref name="month"/> in the calendar <paramref name="id"/>, for example "back to today".</summary>
    public void SetCalendarMonth(string id, DateOnly month)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        calendarMonths[ImGui.GetID(id)] = month;
    }

    /// <summary>
    /// Limits the calendar <paramref name="id"/> to the months from <paramref name="first"/> to
    /// <paramref name="last"/>; the arrows stop there. Null for no limit on that side.
    /// </summary>
    public void SetCalendarRange(string id, DateOnly? first, DateOnly? last)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        calendarRanges[ImGui.GetID(id)] = (first, last);
    }

    private static DateOnly ClampMonth(DateOnly month, (DateOnly? First, DateOnly? Last) range)
    {
        var start = new DateOnly(month.Year, month.Month, 1);
        if (range.First is { } first && start < new DateOnly(first.Year, first.Month, 1))
        {
            return new DateOnly(first.Year, first.Month, 1);
        }

        if (range.Last is { } last && start > new DateOnly(last.Year, last.Month, 1))
        {
            return new DateOnly(last.Year, last.Month, 1);
        }

        return month;
    }

    private uint SliceColor(int index) => (index % 8) switch
    {
        0 => Style.Accent.Fill,
        1 => Style.House.Fill,
        2 => Style.Ok.Fill,
        3 => Style.Wait.Fill,
        4 => Style.Miss.Fill,
        5 => Style.AccentLine,
        6 => Style.Danger.Fill,
        _ => Style.HouseText,
    };

    private static void FillSlice(ImDrawListPtr drawList, Vector2 center, float radius, float a0, float a1, uint color, int segments)
    {
        drawList.PathClear();
        drawList.PathLineTo(center);
        drawList.PathArcTo(center, radius, a0, a1, segments);
        drawList.PathFillConvex(color);
    }
}

/// <summary>How a <see cref="ArFrame.Calendar(string, ref DateOnly?, Func{DateOnly, int}, CalendarOptions)"/> is drawn.</summary>
public readonly struct CalendarOptions
{
    /// <summary>Whether the days before today are dimmed: their numbers and marks muted, still clickable.</summary>
    public bool DimPast { get; init; }
}
