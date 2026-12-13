using System.Globalization;
using System.Numerics;
using System.Text.Json;
using ArsenalUI.Core.Charts;
using ArsenalUI.Core.Text;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private readonly Dictionary<uint, LogViewState> logViews = [];
    private readonly Dictionary<string, JsonTree> jsonCache = new(StringComparer.Ordinal);
    private readonly Dictionary<uint, double> holdStart = [];
    private readonly Dictionary<uint, double> cooldownUntil = [];

    /// <summary>
    /// A log: a toggle per level, a search, and the lines with time and level in a scrolling area
    /// that follows new lines while it is at the bottom. Only the visible lines are drawn.
    /// </summary>
    public void LogView(string id, LogBuffer log, float height = 220f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(log);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        if (!logViews.TryGetValue(key, out var state))
        {
            state = new LogViewState();
            logViews[key] = state;
        }

        ImGui.PushID(id);
        for (var level = 0; level < 4; level++)
        {
            if (level > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
            }

            var on = state.Levels[level];
            if (LevelToggle(level, on))
            {
                state.Levels[level] = !on;
            }
        }

        ImGui.SameLine(0f, Px(Style.Gap));
        var search = state.Search;
        ImGui.PushItemWidth(MathF.Max(Px(120f), AvailableWidth()));
        if (SearchField("##search", ref search))
        {
            state.Search = search;
        }

        ImGui.PopItemWidth();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(2f);
        var drawList = ImGui.GetWindowDrawList();
        var boxMin = ImGui.GetCursorScreenPos();
        painter.Surface(drawList, boxMin, boxMin + new Vector2(width, Px(height)), Style.Shape, CornersFor(Style.FieldCorner), Style.Field, Style.Edge, Px(1f));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 2f)));
        if (ImGui.BeginChild("##lines", new Vector2(width, Px(height)), false, ImGuiWindowFlags.AlwaysUseWindowPadding))
        {
            var atBottom = ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 2f;
            var scrollTop = ImGui.GetScrollY();
            var viewHeight = ImGui.GetWindowHeight();
            var origin = ImGui.GetCursorScreenPos();
            var childList = ImGui.GetWindowDrawList();
            var shown = 0;
            Span<char> time = stackalloc char[8];
            var query = state.Search.Trim();
            float timeWidth;
            using (Font(FontRole.Numeric))
            {
                timeWidth = ImGui.CalcTextSize("00:00:00").X + Px(Style.SpaceUnit * 3f);
            }

            for (var i = 0; i < log.Count; i++)
            {
                var entry = log[i];
                if (!state.Levels[(int)entry.Level] || (query.Length > 0 && !entry.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)))
                {
                    continue;
                }

                // Only the lines in view are drawn; the rest only take their place.
                var y = shown * rowHeight;
                shown++;
                if (y + rowHeight < scrollTop || y > scrollTop + viewHeight)
                {
                    continue;
                }

                var at = origin + new Vector2(0f, y);
                var local = entry.At.ToLocalTime();
                Two(time, 0, local.Hour);
                time[2] = ':';
                Two(time, 3, local.Minute);
                time[5] = ':';
                Two(time, 6, local.Second);
                var ink = LevelColor(entry.Level);
                using (Font(FontRole.Numeric))
                {
                    childList.AddText(at, Style.TextFaint, time);
                }

                childList.AddRectFilled(at + new Vector2(timeWidth - Px(8f), lineHeight * 0.3f), at + new Vector2(timeWidth - Px(5f), lineHeight * 0.75f), ink);
                childList.AddText(at + new Vector2(timeWidth, 0f), entry.Level == LogLevel.Debug ? Style.TextMuted : entry.Level == LogLevel.Info ? Style.Text : ink, entry.Text);
            }

            ImGui.Dummy(new Vector2(1f, MathF.Max(1f, shown * rowHeight)));
            if (state.Version != log.Version)
            {
                if (atBottom || state.Version < 0)
                {
                    ImGui.SetScrollHereY(1f);
                }

                state.Version = log.Version;
            }
        }

        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        ImGui.PopID();
    }

    /// <summary>
    /// Structured data from JSON as a tree: objects and arrays open and close, keys in the house
    /// colour, strings, numbers and other values each in their own colour. Parsed once per text;
    /// text that is not JSON shows the reason.
    /// </summary>
    public void JsonView(string id, string json)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(json);
        ThrowIfClosed();
        if (!jsonCache.TryGetValue(json, out var tree))
        {
            if (jsonCache.Count >= 16)
            {
                jsonCache.Clear();
            }

            tree = JsonTree.Parse(json);
            jsonCache[json] = tree;
        }

        if (tree.Error is not null)
        {
            Callout(host.Texts.JsonInvalid, tree.Error, CalloutKind.Error);
            return;
        }

        ImGui.PushID(id);
        using (Font(FontRole.Numeric))
        {
            JsonNodeRow(tree.Root!, true);
        }

        ImGui.PopID();
    }

    /// <summary>
    /// A button that acts only when held: it fills while pressed and returns true once the hold
    /// reaches <paramref name="seconds"/>; letting go earlier does nothing. Faster than a dialog for
    /// a destructive action, and still safe.
    /// </summary>
    public bool HoldButton(string label, float seconds = 1.2f, ButtonKind kind = ButtonKind.Fill)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        ButtonCore(label, kind, true, 0f, out var min, out var max);
        var key = ImGui.GetID(label);
        var active = ImGui.IsItemActive();
        var done = false;
        if (active)
        {
            if (!holdStart.TryGetValue(key, out var start))
            {
                start = Now;
                holdStart[key] = start;
            }

            var share = start < 0 ? 1f : (float)Math.Clamp((Now - start) / seconds, 0.0, 1.0);
            var drawList = ImGui.GetWindowDrawList();
            drawList.PushClipRect(min, new Vector2(min.X + ((max.X - min.X) * share), max.Y), true);
            painter.Fill(drawList, min, max, Style.Shape, CornersFor(Style.ButtonCorner), 0f, (Style.Danger.Fill & 0x00FFFFFFu) | 0x90000000u);
            drawList.PopClipRect();
            if (share >= 1f && start >= 0)
            {
                done = true;
                holdStart[key] = -1;
            }
        }
        else
        {
            holdStart.Remove(key);
        }

        if (ImGui.IsItemHovered() && !active)
        {
            ShowTooltip(host.Texts.HoldToConfirm);
        }

        return done;
    }

    /// <summary>
    /// A button that rests after each click for <paramref name="seconds"/>, showing the time left,
    /// so a request cannot be sent twice in a row.
    /// </summary>
    public bool CooldownButton(string label, float seconds, ButtonKind kind = ButtonKind.Fill)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var key = ImGui.GetID(label);
        var until = cooldownUntil.TryGetValue(key, out var u) ? u : 0.0;
        var resting = Now < until;
        float extra;
        using (Font(FontRole.Numeric))
        {
            extra = ImGui.CalcTextSize("00s").X + Px(Style.SpaceUnit * 2f);
        }

        var clicked = ButtonCore(label, kind, !resting, extra, out var min, out var max);
        if (clicked)
        {
            cooldownUntil[key] = Now + seconds;
        }

        if (resting)
        {
            Span<char> text = stackalloc char[8];
            var left = (int)Math.Ceiling(until - Now);
            left.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
            text[written++] = 's';
            var drawList = ImGui.GetWindowDrawList();
            using var font = Font(FontRole.Numeric);
            var size = ImGui.CalcTextSize(text[..written]);
            drawList.AddText(new Vector2(max.X - Px(Style.ButtonPaddingX) - size.X, min.Y + ((max.Y - min.Y - size.Y) * 0.5f)), Style.TextMuted, text[..written]);
            var share = (float)Math.Clamp((until - Now) / seconds, 0.0, 1.0);
            drawList.AddRectFilled(new Vector2(min.X, max.Y - Px(2f)), new Vector2(min.X + ((max.X - min.X) * share), max.Y), Style.Accent.Fill);
        }

        return clicked;
    }

    /// <summary>
    /// A date field: the date written out with a calendar mark; a click opens the calendar below
    /// it, and choosing a day closes it. A cross clears it.
    /// </summary>
    /// <returns>True on the frame the date changed.</returns>
    public bool DateField(string label, ref DateOnly? value)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        FieldLabel(label);
        ImGui.PushID(label);
        var width = AvailableWidth();
        var height = Px(Style.FieldHeight);
        var lineHeight = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var changed = false;
        var clearWidth = value is null ? 0f : height;
        if (ImGui.InvisibleButton("##date", new Vector2(width - clearWidth, height)))
        {
            ImGui.OpenPopup("##calendar");
        }

        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.FieldCorner), Style.Field, hovered ? Style.HouseText : Style.Edge, Px(1f));
        DrawIcon(drawList, FontAwesomeIcon.CalendarAlt, min + new Vector2(Px(Style.SpaceUnit * 3f) + (lineHeight * 0.5f), height * 0.5f), Style.TextMuted);
        var textAt = min + new Vector2(Px(Style.SpaceUnit * 5f) + lineHeight, (height - lineHeight) * 0.5f);
        if (value is { } date)
        {
            Span<char> text = stackalloc char[40];
            date.Day.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
            text[written++] = ' ';
            var month = host.Texts.Months[date.Month - 1];
            var length = Math.Min(month.Length, 24);
            month.AsSpan(0, length).CopyTo(text[written..]);
            written += length;
            text[written++] = ' ';
            date.Year.TryFormat(text[written..], out var y, provider: CultureInfo.InvariantCulture);
            written += y;
            drawList.AddText(textAt, Style.Text, text[..written]);

            ImGui.SetCursorScreenPos(min + new Vector2(width - clearWidth, 0f));
            if (ImGui.InvisibleButton("##clear", new Vector2(clearWidth, height)))
            {
                value = null;
                changed = true;
            }

            var clearHovered = ImGui.IsItemHovered();
            var c = min + new Vector2(width - (clearWidth * 0.5f), height * 0.5f);
            var s = height * 0.14f;
            var ink = clearHovered ? Style.Text : Style.TextMuted;
            drawList.AddLine(c - new Vector2(s), c + new Vector2(s), ink, Px(1.5f));
            drawList.AddLine(c + new Vector2(-s, s), c + new Vector2(s, -s), ink, Px(1.5f));
        }
        else
        {
            drawList.AddText(textAt, Style.TextFaint, host.Texts.NoDate);
        }

        ImGui.SetNextWindowPos(min + new Vector2(0f, height + Px(4f)));
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Style.Popup);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        if (ImGui.BeginPopup("##calendar"))
        {
            ImGui.Dummy(new Vector2(Px(300f), 0f));
            if (Calendar("##days", ref value))
            {
                changed = true;
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(new Vector2(width, height));
        ImGui.PopID();
        return changed;
    }

    /// <summary>
    /// Covers the previous element, for example a card, while <paramref name="busy"/>: dimmed, a
    /// spinner and a line in the middle, and its controls cannot be clicked. Call it right after
    /// the element; it takes no space.
    /// </summary>
    public void BusyOverlay(bool busy, string? text = null)
    {
        ThrowIfClosed();
        if (!busy)
        {
            return;
        }

        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var after = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, max, (Style.Window & 0x00FFFFFFu) | 0xC0000000u, Px(Style.CardCorner));

        // Catches the pointer over the element, so nothing under it reacts.
        ImGui.SetCursorScreenPos(min);
        ImGui.InvisibleButton("##busy", Vector2.Max(max - min, Vector2.One));
        ImGui.SetCursorScreenPos(after);

        var label = text ?? host.Texts.Loading;
        var size = ImGui.CalcTextSize(label);
        var side = Px(26f);
        var center = (min + max) * 0.5f;
        var spinnerCenter = center - new Vector2(0f, (size.Y * 0.5f) + Px(4f));
        if (ReducedMotion)
        {
            for (var d = -1; d <= 1; d++)
            {
                drawList.AddCircleFilled(spinnerCenter + new Vector2(d * side * 0.3f, 0f), side * 0.09f, Style.Accent.Fill);
            }
        }
        else
        {
            var thickness = MathF.Max(Px(2f), side * 0.12f);
            var radius = (side - thickness) * 0.5f;
            drawList.AddCircle(spinnerCenter, radius, Style.Field, 32, thickness);
            var start = (float)(Now * 5.0 % MathF.Tau);
            drawList.PathClear();
            drawList.PathArcTo(spinnerCenter, radius, start, start + (MathF.PI * 0.6f), 12);
            drawList.PathStroke(Style.Accent.Fill, ImDrawFlags.None, thickness);
        }

        drawList.AddText(new Vector2(center.X - (size.X * 0.5f), spinnerCenter.Y + (side * 0.5f) + Px(4f)), Style.TextSecondary, label);
    }

    /// <summary>
    /// An area chart with a band: the range from low to high as a filled band, the middle value as
    /// a line, axes with round ticks, and low, middle and high under the pointer. For a price
    /// history, for example.
    /// </summary>
    public void AreaChart(string id, IReadOnlyList<float> low, IReadOnlyList<float> high, IReadOnlyList<float>? middle = null, IReadOnlyList<string>? labels = null, float height = 180f, string format = "N0")
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(low);
        ArgumentNullException.ThrowIfNull(high);
        ThrowIfClosed();
        var points = Math.Min(low.Count, high.Count);
        var bottom = float.MaxValue;
        var top = float.MinValue;
        for (var i = 0; i < points; i++)
        {
            bottom = MathF.Min(bottom, MathF.Min(low[i], high[i]));
            top = MathF.Max(top, MathF.Max(low[i], high[i]));
        }

        if (points == 0)
        {
            bottom = 0f;
            top = 1f;
        }

        Span<float> ticks = stackalloc float[MaxTicks];
        var tickCount = ChartMath.NiceTicks(new ChartRange(bottom, top), 4, ticks, out var range);
        Span<char> text = stackalloc char[24];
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
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var start = ImGui.GetCursorScreenPos();
        var plotMin = start + new Vector2(axisWidth, Px(6f));
        var plotMax = new Vector2(start.X + width - Px(4f), plotMin.Y + Px(height));
        ImGui.InvisibleButton(id, new Vector2(width, (plotMax.Y - start.Y) + lineHeight + Px(Style.SpaceUnit)));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        float X(int index) => points <= 1 ? (plotMin.X + plotMax.X) * 0.5f : plotMin.X + ((plotMax.X - plotMin.X) * index / (points - 1));
        float Y(float value) => plotMax.Y - ((plotMax.Y - plotMin.Y) * (value - range.Min) / MathF.Max(1e-6f, range.Max - range.Min));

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

            if (labels is not null)
            {
                var every = Math.Max(1, (int)MathF.Ceiling(Px(70f) / MathF.Max(1f, (plotMax.X - plotMin.X) / Math.Max(1, points - 1))));
                for (var i = 0; i < Math.Min(points, labels.Count); i += every)
                {
                    var size = ImGui.CalcTextSize(labels[i]);
                    drawList.AddText(new Vector2(Math.Clamp(X(i) - (size.X * 0.5f), plotMin.X - axisWidth, plotMax.X - size.X), plotMax.Y + Px(Style.SpaceUnit)), Style.TextMuted, labels[i]);
                }
            }
        }

        // The band: one convex quad per step, low to high.
        var band = (Style.Accent.Fill & 0x00FFFFFFu) | 0x50000000u;
        for (var i = 1; i < points; i++)
        {
            drawList.AddQuadFilled(
                new Vector2(X(i - 1), Y(MathF.Min(low[i - 1], high[i - 1]))),
                new Vector2(X(i - 1), Y(MathF.Max(low[i - 1], high[i - 1]))),
                new Vector2(X(i), Y(MathF.Max(low[i], high[i]))),
                new Vector2(X(i), Y(MathF.Min(low[i], high[i]))),
                band);
            drawList.AddLine(new Vector2(X(i - 1), Y(high[i - 1])), new Vector2(X(i), Y(high[i])), (Style.Accent.Fill & 0x00FFFFFFu) | 0xA0000000u, Px(1f));
            drawList.AddLine(new Vector2(X(i - 1), Y(low[i - 1])), new Vector2(X(i), Y(low[i])), (Style.Accent.Fill & 0x00FFFFFFu) | 0xA0000000u, Px(1f));
            if (middle is not null && i < middle.Count)
            {
                drawList.AddLine(new Vector2(X(i - 1), Y(middle[i - 1])), new Vector2(X(i), Y(middle[i])), Style.House.Fill, Px(2f));
            }
        }

        var mouse = ImGui.GetIO().MousePos;
        if (hovered && points > 0 && mouse.X >= plotMin.X - Px(8f) && mouse.X <= plotMax.X + Px(8f))
        {
            var index = points <= 1 ? 0 : Math.Clamp((int)MathF.Round((mouse.X - plotMin.X) / (plotMax.X - plotMin.X) * (points - 1)), 0, points - 1);
            var x = X(index);
            drawList.AddLine(new Vector2(x, plotMin.Y), new Vector2(x, plotMax.Y), Style.TextFaint, Px(1f));
            ImGui.BeginTooltip();
            if (labels is not null && index < labels.Count)
            {
                ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextMuted), labels[index]);
            }

            ChartTooltipLine(host.Texts.ChartHigh, high[index], format, text);
            if (middle is not null && index < middle.Count)
            {
                ChartTooltipLine(host.Texts.ChartMiddle, middle[index], format, text);
            }

            ChartTooltipLine(host.Texts.ChartLow, low[index], format, text);
            ImGui.EndTooltip();
        }
    }

    private static void Two(Span<char> into, int at, int value)
    {
        into[at] = (char)('0' + (value / 10 % 10));
        into[at + 1] = (char)('0' + (value % 10));
    }

    private void ChartTooltipLine(string label, float value, string format, Span<char> text)
    {
        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextSecondary), label);
        ImGui.SameLine();
        if (value.TryFormat(text, out var written, format, CultureInfo.CurrentCulture))
        {
            ImGui.TextUnformatted(text[..written]);
        }
    }

    private uint LevelColor(LogLevel level) => level switch
    {
        LogLevel.Debug => Style.TextFaint,
        LogLevel.Info => Style.Accent.Fill,
        LogLevel.Warning => Style.Wait.Text,
        _ => Style.Danger.Text,
    };

    private bool LevelToggle(int level, bool on)
    {
        var name = level switch
        {
            0 => host.Texts.LogDebug,
            1 => host.Texts.LogInfo,
            2 => host.Texts.LogWarning,
            _ => host.Texts.LogError,
        };
        var lineHeight = ImGui.GetTextLineHeight();
        var size = new Vector2(ImGui.CalcTextSize(name).X + lineHeight + Px(Style.SpaceUnit * 3f), ImGui.GetFrameHeight());
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(level);
        var clicked = ImGui.InvisibleButton("##level", size);
        ImGui.PopID();
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        var ink = LevelColor((LogLevel)level);
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), on ? Style.Card : Style.Field, on ? ink : (hovered ? Style.Edge : Style.Rule), Px(1f));
        var dot = lineHeight * 0.35f;
        var dotCenter = min + new Vector2(Px(Style.SpaceUnit * 2f) + (dot * 0.5f), size.Y * 0.5f);
        if (on)
        {
            drawList.AddCircleFilled(dotCenter, dot * 0.5f, ink);
        }
        else
        {
            drawList.AddCircle(dotCenter, dot * 0.5f, Style.TextFaint, 12, Px(1f));
        }

        drawList.AddText(min + new Vector2(Px(Style.SpaceUnit * 2f) + lineHeight, (size.Y - lineHeight) * 0.5f), on ? Style.Text : Style.TextMuted, name);
        return clicked;
    }

    private void JsonNodeRow(JsonTree.Node node, bool root)
    {
        if (node.Children is { } children)
        {
            var flags = root ? ImGuiTreeNodeFlags.DefaultOpen | ImGuiTreeNodeFlags.SpanAvailWidth : ImGuiTreeNodeFlags.SpanAvailWidth;
            ImGui.PushStyleColor(ImGuiCol.Text, Style.HouseText);
            var open = ImGui.TreeNodeEx(node.Label, flags);
            ImGui.PopStyleColor();
            ImGui.SameLine();
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.TextFaint), node.Summary);
            if (open)
            {
                foreach (var child in children)
                {
                    JsonNodeRow(child, false);
                }

                ImGui.TreePop();
            }

            return;
        }

        ImGui.Indent(ImGui.GetTreeNodeToLabelSpacing());
        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.HouseText), node.Label);
        ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
        var ink = node.Kind switch
        {
            JsonValueKind.String => Style.Ok.Text,
            JsonValueKind.Number => Style.AccentText,
            _ => Style.Wait.Text,
        };
        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(ink), node.Summary);
        ImGui.Unindent(ImGui.GetTreeNodeToLabelSpacing());
    }

    private sealed class LogViewState
    {
        public bool[] Levels { get; } = [true, true, true, true];

        public string Search { get; set; } = string.Empty;

        public long Version { get; set; } = -1;
    }

    /// <summary>A JSON text read once into rows with their labels ready, so drawing allocates nothing.</summary>
    private sealed class JsonTree
    {
        private const int MaxNodes = 5000;

        public Node? Root { get; private init; }

        public string? Error { get; private init; }

        public static JsonTree Parse(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                var count = 0;
                return new JsonTree { Root = Build("root", "$", document.RootElement, ref count) };
            }
            catch (JsonException exception)
            {
                return new JsonTree { Error = exception.Message };
            }
        }

        private static Node Build(string key, string path, JsonElement element, ref int count)
        {
            count++;
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    {
                        var children = new List<Node>();
                        foreach (var property in element.EnumerateObject())
                        {
                            if (count >= MaxNodes)
                            {
                                break;
                            }

                            children.Add(Build(property.Name, path + "." + property.Name, property.Value, ref count));
                        }

                        return new Node($"{key}##{path}", $"{{{children.Count}}}", JsonValueKind.Object, children);
                    }

                case JsonValueKind.Array:
                    {
                        var children = new List<Node>();
                        var index = 0;
                        foreach (var item in element.EnumerateArray())
                        {
                            if (count >= MaxNodes)
                            {
                                break;
                            }

                            var name = index.ToString(CultureInfo.InvariantCulture);
                            children.Add(Build(name, path + "[" + name + "]", item, ref count));
                            index++;
                        }

                        return new Node($"{key}##{path}", $"[{children.Count}]", JsonValueKind.Array, children);
                    }

                case JsonValueKind.String:
                    return new Node(key, "\"" + element.GetString() + "\"", JsonValueKind.String, null);

                default:
                    return new Node(key, element.GetRawText(), element.ValueKind, null);
            }
        }

        public sealed record Node(string Label, string Summary, JsonValueKind Kind, IReadOnlyList<Node>? Children);
    }
}
