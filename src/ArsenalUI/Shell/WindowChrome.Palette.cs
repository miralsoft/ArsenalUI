using System.Numerics;
using ArsenalUI.Core.Search;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using ArsenalUI.Drawing;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // The visible rows of the palette list; more scroll, with a scrollbar.
    private const int PaletteVisibleRows = 8;

    // Grown to the number of commands when a window has more, never shrunk: no allocation per frame.
    private int[] paletteIndex = new int[32];
    private int[] paletteScore = new int[32];
    private int paletteScrollTo = -1;

    /// <summary>
    /// The commands' own shortcuts and the ? key, while the window or one of its children has focus.
    /// No key opens the palette: in the game Ctrl+K and the like belong to the game (Ctrl+K opens its
    /// command window); the search button in the title bar does.
    /// </summary>
    private static void PaletteKeys(ArsenalWindow window)
    {
        if (window.Commands.Count == 0 || !ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
        {
            return;
        }

        var io = ImGui.GetIO();
        if (!io.WantTextInput)
        {
            var queue = io.InputQueueCharacters;
            for (var i = 0; i < queue.Size; i++)
            {
                if (queue[i] == '?')
                {
                    window.ShortcutsOpen = !window.ShortcutsOpen;
                }
            }
        }

        if (window.ShortcutsOpen && (ImGui.IsKeyPressed(ImGuiKey.Escape, false) || ImGui.IsMouseClicked(ImGuiMouseButton.Left)))
        {
            window.ShortcutsOpen = false;
        }

        foreach (var command in window.Commands)
        {
            if (command.Shortcut is { } shortcut && shortcut.IsPressed())
            {
                command.Run();
            }
        }
    }

    /// <summary>
    /// The command palette: a search over the window's commands near the top of the window. While it
    /// is open the window, and only the window, is darkened underneath it; the list scrolls with a
    /// scrollbar when it has more entries than fit.
    /// </summary>
    private void DrawPalette(ArsenalWindow window, Vector2 pos, Vector2 size)
    {
        if (window.Commands.Count == 0)
        {
            return;
        }

        if (window.PaletteRequested)
        {
            window.PaletteRequested = false;
            window.PaletteQuery = string.Empty;
            window.PaletteSelected = 0;
            window.PaletteFocus = true;
            ImGui.OpenPopup("##palette");
        }

        if (!ImGui.IsPopupOpen("##palette"))
        {
            return;
        }

        var width = MathF.Min(Px(560f), size.X - Px(40f));
        var inner = width - Px(Style.SpaceUnit * 6f);
        ImGui.SetNextWindowPos(new Vector2(pos.X + (size.X * 0.5f), pos.Y + Px(Style.TitleBarHeight) + Px(24f)), ImGuiCond.Always, new Vector2(0.5f, 0f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        if (ImGui.BeginPopup("##palette", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize))
        {
            ScaleText();
            PaletteVeil(pos, size);
            FloatingFrame(ImGui.GetWindowDrawList(), ImGui.GetWindowPos(), ImGui.GetWindowPos() + ImGui.GetWindowSize());
            if (window.PaletteFocus)
            {
                ImGui.SetKeyboardFocusHere();
                window.PaletteFocus = false;
            }

            ImGui.PushItemWidth(inner);
            var query = window.PaletteQuery;
            if (SearchField("##palette-search", ref query, host.Texts.PaletteHint))
            {
                window.PaletteQuery = query;
                window.PaletteSelected = 0;
                paletteScrollTo = 0;
            }

            ImGui.PopItemWidth();
            var count = RankCommands(window.Commands, window.PaletteQuery);
            if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            {
                window.PaletteSelected = Math.Min(count - 1, window.PaletteSelected + 1);
                paletteScrollTo = window.PaletteSelected;
            }

            if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            {
                window.PaletteSelected = Math.Max(0, window.PaletteSelected - 1);
                paletteScrollTo = window.PaletteSelected;
            }

            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            PaletteCommand? run = null;
            if (count == 0)
            {
                Caption(host.Texts.PaletteNone);
            }
            else
            {
                // The list: as tall as its rows up to a limit, then it scrolls with a visible bar.
                var rowHeight = ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 3f);
                var listHeight = Math.Min(count, PaletteVisibleRows) * (rowHeight + ImGui.GetStyle().ItemSpacing.Y + Px(Style.SpaceUnit * 3f));
                ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
                if (ImGui.BeginChild("##palette-list", new Vector2(inner, listHeight), false, ImGuiWindowFlags.None))
                {
                    var rowWidth = count > PaletteVisibleRows ? inner - ImGui.GetStyle().ScrollbarSize - Px(Style.SpaceUnit) : inner;
                    for (var r = 0; r < count; r++)
                    {
                        var command = window.Commands[paletteIndex[r]];
                        if (DrawPaletteRow(command, r, r == window.PaletteSelected, rowWidth))
                        {
                            run = command;
                        }

                        if (r == paletteScrollTo)
                        {
                            ImGui.SetScrollHereY(0.5f);
                            paletteScrollTo = -1;
                        }
                    }
                }

                ImGui.EndChild();
                ImGui.PopStyleColor();
            }

            if (count > 0 && ImGui.IsKeyPressed(ImGuiKey.Enter))
            {
                run = window.Commands[paletteIndex[Math.Clamp(window.PaletteSelected, 0, count - 1)]];
            }

            if (run is not null || ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                ImGui.CloseCurrentPopup();
            }

            ImGui.EndPopup();
            run?.Run();
        }

        ImGui.PopStyleColor();
        ImGui.PopStyleVar(2);
    }

    /// <summary>
    /// Darkens the window around the open palette, never the game outside the window and never the
    /// palette itself: drawn from inside the palette, so it lies above the window's own panels, in
    /// four bands around the palette, each clipped to the window's shape.
    /// </summary>
    private void PaletteVeil(Vector2 pos, Vector2 size)
    {
        var drawList = ImGui.GetWindowDrawList();
        var paletteMin = ImGui.GetWindowPos();
        var paletteMax = paletteMin + ImGui.GetWindowSize();
        var max = pos + size;
        Span<Vector4> bands =
        [
            new(pos.X, pos.Y, max.X, paletteMin.Y),
            new(pos.X, paletteMax.Y, max.X, max.Y),
            new(pos.X, paletteMin.Y, paletteMin.X, paletteMax.Y),
            new(paletteMax.X, paletteMin.Y, max.X, paletteMax.Y),
        ];
        var corners = WindowCorners();
        foreach (var band in bands)
        {
            if (band.Z <= band.X || band.W <= band.Y)
            {
                continue;
            }

            drawList.PushClipRect(new Vector2(band.X, band.Y), new Vector2(band.Z, band.W), false);
            painter.Fill(drawList, pos, max, Style.Shape, corners, 0f, 0x8C000000u);
            drawList.PopClipRect();
        }
    }

    /// <summary>Ranks every command matching the query, best first, into the index array; returns how many.</summary>
    private int RankCommands(IList<PaletteCommand> commands, string query)
    {
        if (paletteIndex.Length < commands.Count)
        {
            paletteIndex = new int[commands.Count];
            paletteScore = new int[commands.Count];
        }

        var count = 0;
        for (var i = 0; i < commands.Count; i++)
        {
            if (FuzzyMatch.Score(query, commands[i].Title) is not { } score)
            {
                continue;
            }

            // Insertion into the sorted run: the list is short, and no allocation is needed.
            var slot = count++;
            while (slot > 0 && paletteScore[slot - 1] < score)
            {
                paletteIndex[slot] = paletteIndex[slot - 1];
                paletteScore[slot] = paletteScore[slot - 1];
                slot--;
            }

            paletteIndex[slot] = i;
            paletteScore[slot] = score;
        }

        return count;
    }

    private bool DrawPaletteRow(PaletteCommand command, int row, bool selected, float width)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        float hintHeight = 0f;
        if (command.Hint is not null)
        {
            using var font = Font(FontRole.Small);
            hintHeight = ImGui.GetTextLineHeight();
        }

        var height = lineHeight + hintHeight + Px(Style.SpaceUnit * 3f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(row);
        var clicked = Clickable("##command", new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        if (selected || hovered)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, selected ? Style.AccentSoft : RowHover);
        }

        if (selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), min + new Vector2(Px(3f), height * 0.8f), Style.Accent.Fill);
        }

        var x = min.X + Px(Style.SpaceUnit * 3f);
        var top = min.Y + Px(Style.SpaceUnit * 1.5f);
        DrawIcon(drawList, command.Icon ?? FontAwesomeIcon.ChevronRight, new Vector2(x + (lineHeight * 0.5f), top + (lineHeight * 0.5f)), selected ? Style.AccentText : Style.TextMuted);
        x += lineHeight + Px(Style.SpaceUnit * 3f);
        SafeText.Draw(drawList, new Vector2(x, top), selected ? Style.AccentText : Style.Text, command.Title);
        if (command.Hint is not null)
        {
            using var font = Font(FontRole.Small);
            SafeText.Draw(drawList, new Vector2(x, top + lineHeight), Style.TextMuted, command.Hint);
        }

        if (command.Shortcut is { } shortcut)
        {
            var after = ImGui.GetCursorScreenPos();
            // Flush right, by the width it had when drawn last time.
            ImGui.SetCursorScreenPos(new Vector2(min.X + width - Px(Style.SpaceUnit * 3f) - command.ShortcutWidth, top - Px(1f)));
            ImGui.PushClipRect(min, min + new Vector2(width, height), true);
            ImGui.BeginGroup();
            Keys(shortcut);
            ImGui.EndGroup();
            command.ShortcutWidth = ImGui.GetItemRectSize().X;
            ImGui.PopClipRect();
            ImGui.SetCursorScreenPos(after);
        }

        return clicked;
    }
}
