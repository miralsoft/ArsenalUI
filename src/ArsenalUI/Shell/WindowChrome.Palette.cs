using System.Numerics;
using ArsenalUI.Core.Search;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const int MaxPaletteRows = 10;

    private readonly int[] paletteIndex = new int[MaxPaletteRows];
    private readonly int[] paletteScore = new int[MaxPaletteRows];

    /// <summary>Ctrl+K and the commands' own shortcuts, while the window or one of its children has focus.</summary>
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

        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.K, false))
        {
            window.PaletteRequested = true;
        }

        foreach (var command in window.Commands)
        {
            if (command.Shortcut is { } shortcut && shortcut.IsPressed())
            {
                command.Run();
            }
        }
    }

    /// <summary>The command palette: a search over the window's commands near the top of the window.</summary>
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

        var width = MathF.Min(Px(560f), size.X - Px(40f));
        ImGui.SetNextWindowPos(new Vector2(pos.X + (size.X * 0.5f), pos.Y + Px(Style.TitleBarHeight) + Px(24f)), ImGuiCond.Always, new Vector2(0.5f, 0f));
        ImGui.SetNextWindowSize(new Vector2(width, 0f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, Px(Style.LineWidth));
        ImGui.PushStyleColor(ImGuiCol.Border, Style.AccentLine);
        ImGui.PushStyleColor(ImGuiCol.ModalWindowDimBg, 0x55000000u);
        if (ImGui.BeginPopupModal("##palette", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.AlwaysAutoResize))
        {
            if (window.PaletteFocus)
            {
                ImGui.SetKeyboardFocusHere();
                window.PaletteFocus = false;
            }

            ImGui.PushItemWidth(width - Px(Style.SpaceUnit * 6f));
            var query = window.PaletteQuery;
            if (SearchField("##palette-search", ref query, host.Texts.PaletteHint))
            {
                window.PaletteQuery = query;
                window.PaletteSelected = 0;
            }

            ImGui.PopItemWidth();
            var count = RankCommands(window.Commands, window.PaletteQuery);
            if (ImGui.IsKeyPressed(ImGuiKey.DownArrow))
            {
                window.PaletteSelected = Math.Min(count - 1, window.PaletteSelected + 1);
            }

            if (ImGui.IsKeyPressed(ImGuiKey.UpArrow))
            {
                window.PaletteSelected = Math.Max(0, window.PaletteSelected - 1);
            }

            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            PaletteCommand? run = null;
            if (count == 0)
            {
                Caption(host.Texts.PaletteNone);
            }

            for (var r = 0; r < count; r++)
            {
                var command = window.Commands[paletteIndex[r]];
                if (DrawPaletteRow(command, r, r == window.PaletteSelected, width - Px(Style.SpaceUnit * 6f)))
                {
                    run = command;
                }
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

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(2);
    }

    private int RankCommands(IList<PaletteCommand> commands, string query)
    {
        var count = 0;
        for (var i = 0; i < commands.Count; i++)
        {
            if (FuzzyMatch.Score(query, commands[i].Title) is not { } score)
            {
                continue;
            }

            var slot = count < MaxPaletteRows ? count++ : MaxPaletteRows;
            while (slot > 0 && paletteScore[slot - 1] < score)
            {
                if (slot < MaxPaletteRows)
                {
                    paletteIndex[slot] = paletteIndex[slot - 1];
                    paletteScore[slot] = paletteScore[slot - 1];
                }

                slot--;
            }

            if (slot < MaxPaletteRows)
            {
                paletteIndex[slot] = i;
                paletteScore[slot] = score;
            }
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
        var clicked = ImGui.InvisibleButton("##command", new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        if (selected || hovered)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, selected ? Style.AccentSoft : Style.Card);
        }

        if (selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), min + new Vector2(Px(3f), height * 0.8f), Style.Accent.Fill);
        }

        var x = min.X + Px(Style.SpaceUnit * 3f);
        var top = min.Y + Px(Style.SpaceUnit * 1.5f);
        DrawIcon(drawList, command.Icon ?? FontAwesomeIcon.ChevronRight, new Vector2(x + (lineHeight * 0.5f), top + (lineHeight * 0.5f)), selected ? Style.AccentText : Style.TextMuted);
        x += lineHeight + Px(Style.SpaceUnit * 3f);
        drawList.AddText(new Vector2(x, top), selected ? Style.AccentText : Style.Text, command.Title);
        if (command.Hint is not null)
        {
            using var font = Font(FontRole.Small);
            drawList.AddText(new Vector2(x, top + lineHeight), Style.TextMuted, command.Hint);
        }

        if (command.Shortcut is { } shortcut)
        {
            var after = ImGui.GetCursorScreenPos();
            ImGui.SetCursorScreenPos(new Vector2(min.X + width - Px(150f), top - Px(1f)));
            ImGui.PushClipRect(min, min + new Vector2(width, height), true);
            Keys(shortcut);
            ImGui.PopClipRect();
            ImGui.SetCursorScreenPos(after);
        }

        return clicked;
    }
}
