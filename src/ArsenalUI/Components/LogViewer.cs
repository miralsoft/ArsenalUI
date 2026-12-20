using System.Globalization;
using System.Numerics;
using System.Text;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Text;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>How a <see cref="ArFrame.LogView(string, LogBuffer, LogViewOptions)"/> shows its log.</summary>
public readonly struct LogViewOptions
{
    /// <summary>The defaults: 220 pixels high, oldest first, lines wrapped, no clear button.</summary>
    public LogViewOptions()
    {
    }

    /// <summary>The height of the lines' area in unscaled pixels.</summary>
    public float Height { get; init; } = 220f;

    /// <summary>The newest line at the top; it then stays at the top as lines arrive.</summary>
    public bool NewestFirst { get; init; }

    /// <summary>Long lines wrap at the view's width; off, they stand on one line and the view scrolls sideways.</summary>
    public bool Wrap { get; init; } = true;

    /// <summary>Offers a clear button that asks a second click before it empties the log.</summary>
    public bool AllowClear { get; init; }
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A log: a toggle per level, a search, and the lines with time and level in a scrolling area
    /// that follows new lines. Only the visible lines are drawn.
    /// </summary>
    public void LogView(string id, LogBuffer log, float height = 220f) => LogView(id, log, new LogViewOptions { Height = height });

    /// <summary>
    /// A log with a toggle per level that shows its state by a tick, a search with a hint, lines that
    /// wrap, warnings and errors set apart by a tinted row, and lines that can be selected (click,
    /// Ctrl and click, Shift and click, drag) and copied with Ctrl+C or the copy buttons; optionally newest first and
    /// with a clear button that asks a second click.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="log">The lines.</param>
    /// <param name="options">How the log is shown.</param>
    public void LogView(string id, LogBuffer log, LogViewOptions options)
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

        // A full log moves every line one place on each new one, so a selection by place is gone.
        if (state.Selected.Length < log.Capacity)
        {
            state.Selected = new bool[log.Capacity];
        }

        if (state.SelectionVersion != log.Version && log.Count == log.Capacity)
        {
            ClearLogSelection(state);
            state.Anchor = -1;
        }

        state.SelectionVersion = log.Version;

        ImGui.PushID(id);
        for (var level = 0; level < 4; level++)
        {
            if (level > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
            }

            if (LevelToggle(level, state.Levels[level]))
            {
                state.Levels[level] = !state.Levels[level];
            }
        }

        using (AlignEnd("##log-actions"))
        {
            var hasSelection = AnyLogSelected(log, state);
            if (Button(host.Texts.LogCopySelection, ButtonKind.Tonal, hasSelection))
            {
                CopyLog(log, state, selectionOnly: true);
            }

            ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
            if (Button(host.Texts.LogCopyAll, ButtonKind.Tonal, log.Count > 0))
            {
                CopyLog(log, state, selectionOnly: false);
            }

            if (options.AllowClear)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit * 2f));
                if (ArmButton(host.Texts.LogClear, 4f, ButtonKind.Danger))
                {
                    log.Clear();
                    ClearLogSelection(state);
                    state.Anchor = -1;
                }
            }
        }

        var search = state.Search;
        ImGui.PushItemWidth(AvailableWidth());
        if (SearchField("##search", ref search, host.Texts.LogSearch))
        {
            state.Search = search;
        }

        ImGui.PopItemWidth();
        DrawLogLines(log, state, options);
        ImGui.PopID();
    }

    private void DrawLogLines(LogBuffer log, LogViewState state, LogViewOptions options)
    {
        var width = AvailableWidth();
        var viewHeight = Px(options.Height);
        var lineHeight = ImGui.GetTextLineHeight();
        var drawList = ImGui.GetWindowDrawList();
        var boxMin = ImGui.GetCursorScreenPos();
        painter.Surface(drawList, boxMin, boxMin + new Vector2(width, viewHeight), Style.Shape, CornersFor(Style.FieldCorner), Style.Field, Style.Edge, Px(1f));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 2f)));
        var flags = ImGuiWindowFlags.AlwaysUseWindowPadding | (options.Wrap ? ImGuiWindowFlags.None : ImGuiWindowFlags.HorizontalScrollbar);
        if (ImGui.BeginChild("##lines", new Vector2(width, viewHeight), false, flags))
        {
            float timeWidth;
            using (Font(FontRole.Numeric))
            {
                timeWidth = SafeText.Size("00:00:00").X + Px(Style.SpaceUnit * 4f);
            }

            var inner = ImGui.GetContentRegionAvail().X;
            var textWrap = MathF.Max(Px(60f), inner - timeWidth);
            MeasureLogLines(log, state, options.Wrap ? textWrap : -1f, lineHeight);

            var atEnd = options.NewestFirst ? ImGui.GetScrollY() <= 2f : ImGui.GetScrollY() >= ImGui.GetScrollMaxY() - 2f;
            var scrollTop = ImGui.GetScrollY();
            var view = ImGui.GetWindowHeight();
            var origin = ImGui.GetCursorScreenPos();
            var childList = ImGui.GetWindowDrawList();
            var mouse = ImGui.GetIO().MousePos;
            var hoveredChild = ImGui.IsWindowHovered();
            var hoveredRow = -1;
            var query = state.Search.Trim();
            Span<char> time = stackalloc char[8];
            var y = 0f;
            var widest = 0f;
            for (var k = 0; k < log.Count; k++)
            {
                var i = options.NewestFirst ? log.Count - 1 - k : k;
                var entry = log[i];
                if (!state.Levels[(int)entry.Level] || (query.Length > 0 && !entry.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)))
                {
                    continue;
                }

                var rowHeight = state.Heights[i];
                var top = y;
                y += rowHeight;
                if (y < scrollTop || top > scrollTop + view)
                {
                    continue;
                }

                var at = origin + new Vector2(0f, top);
                var rowMax = at + new Vector2(inner, rowHeight);
                if (hoveredChild && mouse.Y >= at.Y && mouse.Y < rowMax.Y)
                {
                    hoveredRow = i;
                }

                // Warnings and errors stand out by a tinted row as well as by their colour and marker.
                if (entry.Level >= LogLevel.Warning)
                {
                    childList.AddRectFilled(at, rowMax, PackedColor.Fade(entry.Level == LogLevel.Warning ? Style.Wait.Fill : Style.Danger.Fill, 0.35f));
                }

                if (state.Selected[i])
                {
                    childList.AddRectFilled(at, rowMax, Style.AccentSoft);
                    childList.AddRectFilled(at, new Vector2(at.X + Px(2f), rowMax.Y), Style.Accent.Fill);
                }

                var local = entry.At.ToLocalTime();
                Two(time, 0, local.Hour);
                time[2] = ':';
                Two(time, 3, local.Minute);
                time[5] = ':';
                Two(time, 6, local.Second);
                var ink = LevelColor(entry.Level);
                using (Font(FontRole.Numeric))
                {
                    SafeText.Draw(childList, at + new Vector2(Px(Style.SpaceUnit), 0f), Style.TextMuted, time);
                }

                childList.AddRectFilled(at + new Vector2(timeWidth - Px(9f), lineHeight * 0.25f), at + new Vector2(timeWidth - Px(5f), lineHeight * 0.8f), ink);
                var textInk = entry.Level switch
                {
                    LogLevel.Debug => Style.TextMuted,
                    LogLevel.Info => Style.Text,
                    _ => ink,
                };
                SafeText.Draw(childList, ImGui.GetFont(), ImGui.GetFontSize(), at + new Vector2(timeWidth, 0f), textInk, entry.Text, options.Wrap ? textWrap : 0f);
                if (!options.Wrap)
                {
                    widest = MathF.Max(widest, SafeText.Size(entry.Text).X);
                }
            }

            ImGui.Dummy(new Vector2(options.Wrap ? 1f : timeWidth + widest, MathF.Max(1f, y)));
            SelectLogLines(log, state, hoveredRow, hoveredChild);

            if (state.Version != log.Version)
            {
                if (atEnd || state.Version < 0)
                {
                    ImGui.SetScrollY(options.NewestFirst ? 0f : ImGui.GetScrollMaxY() + y);
                }

                state.Version = log.Version;
            }
        }

        ImGui.EndChild();
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
    }

    /// <summary>The height of every line, measured again only when the log or the width changed.</summary>
    private static void MeasureLogLines(LogBuffer log, LogViewState state, float wrap, float lineHeight)
    {
        if (state.Heights.Length < log.Capacity)
        {
            state.Heights = new float[log.Capacity];
        }

        if (state.HeightsVersion == log.Version && MathF.Abs(state.HeightsWidth - wrap) < 0.5f)
        {
            return;
        }

        for (var i = 0; i < log.Count; i++)
        {
            var height = wrap > 0f ? SafeText.Size(log[i].Text, false, wrap).Y : lineHeight;
            state.Heights[i] = MathF.Max(lineHeight, height) + 2f;
        }

        state.HeightsVersion = log.Version;
        state.HeightsWidth = wrap;
    }

    private void SelectLogLines(LogBuffer log, LogViewState state, int hoveredRow, bool hoveredChild)
    {
        // As in a file list: a click selects one line, Ctrl and a click adds or removes one, Shift
        // and a click selects from the last clicked line, a drag selects the lines it passes.
        var io = ImGui.GetIO();
        if (hoveredChild && hoveredRow >= 0 && ImGui.IsMouseClicked(ImGuiMouseButton.Left))
        {
            if (io.KeyShift && state.Anchor >= 0)
            {
                if (!io.KeyCtrl)
                {
                    ClearLogSelection(state);
                }

                SelectLogRange(state, state.Anchor, hoveredRow);
                state.Dragging = false;
            }
            else if (io.KeyCtrl)
            {
                state.Selected[hoveredRow] = !state.Selected[hoveredRow];
                state.Anchor = hoveredRow;
                state.Dragging = false;
            }
            else
            {
                ClearLogSelection(state);
                state.Selected[hoveredRow] = true;
                state.Anchor = hoveredRow;
                state.Dragging = true;
            }
        }

        if (state.Dragging && ImGui.IsMouseDown(ImGuiMouseButton.Left) && hoveredRow >= 0)
        {
            ClearLogSelection(state);
            SelectLogRange(state, state.Anchor, hoveredRow);
        }

        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            state.Dragging = false;
        }

        if (AnyLogSelected(log, state) && ImGui.IsWindowFocused() && io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.C, false))
        {
            CopyLog(log, state, selectionOnly: true);
        }
    }

    private static void ClearLogSelection(LogViewState state) => Array.Clear(state.Selected);

    private static void SelectLogRange(LogViewState state, int from, int to)
    {
        for (var i = Math.Min(from, to); i <= Math.Max(from, to); i++)
        {
            state.Selected[i] = true;
        }
    }

    private static bool AnyLogSelected(LogBuffer log, LogViewState state)
    {
        for (var i = 0; i < log.Count && i < state.Selected.Length; i++)
        {
            if (state.Selected[i])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Copies the lines shown, or the selected ones among them, as "time level text" lines.</summary>
    private void CopyLog(LogBuffer log, LogViewState state, bool selectionOnly)
    {
        var query = state.Search.Trim();
        var text = new StringBuilder();
        for (var i = 0; i < log.Count; i++)
        {
            if (selectionOnly && !state.Selected[i])
            {
                continue;
            }

            var entry = log[i];
            if (!state.Levels[(int)entry.Level] || (query.Length > 0 && !entry.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase)))
            {
                continue;
            }

            text.Append(entry.At.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(' ').Append(entry.Level).Append(' ').AppendLine(entry.Text);
        }

        ImGui.SetClipboardText(text.ToString());
        currentWindow?.ShowToast(host.Texts.Copied, ToastKind.Success);
    }

    /// <summary>A level toggle whose state reads by shape: a tick in a filled box when shown, an empty box when hidden.</summary>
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
        var box = lineHeight * 0.75f;
        var pad = Px(Style.SpaceUnit * 2.5f);
        var size = new Vector2(pad + box + Px(Style.SpaceUnit * 2f) + SafeText.Size(name).X + pad, ControlHeight);
        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(level);
        var clicked = Clickable("##level", size);
        ImGui.PopID();
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        var ink = LevelColor((LogLevel)level);
        var fill = on ? PackedColor.Fade(ink, 0.18f) : Style.Field;
        var edge = on ? ink : (hovered ? Style.Edge : Style.Rule);
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), fill, edge, Px(1f));
        var boxMin = min + new Vector2(pad, (size.Y - box) * 0.5f);
        if (on)
        {
            painter.Fill(drawList, boxMin, boxMin + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, ink);
            Glyphs.Check(drawList, boxMin + new Vector2(box * 0.15f), box * 0.7f, Style.Field, Px(1.8f));
        }
        else
        {
            painter.Stroke(drawList, boxMin, boxMin + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), Px(0.5f), Style.TextFaint, Px(1.2f));
        }

        SafeText.Draw(drawList, new Vector2(boxMin.X + box + Px(Style.SpaceUnit * 2f), min.Y + ((size.Y - lineHeight) * 0.5f)), on ? Style.Text : Style.TextMuted, name);
        return clicked;
    }

    private sealed class LogViewState
    {
        public bool[] Levels { get; } = [true, true, true, true];

        public string Search { get; set; } = string.Empty;

        public long Version { get; set; } = -1;

        public float[] Heights { get; set; } = [];

        public long HeightsVersion { get; set; } = -1;

        public float HeightsWidth { get; set; } = -2f;

        public int Anchor { get; set; } = -1;

        public bool[] Selected { get; set; } = [];

        public bool Dragging { get; set; }

        public long SelectionVersion { get; set; } = -1;
    }
}
