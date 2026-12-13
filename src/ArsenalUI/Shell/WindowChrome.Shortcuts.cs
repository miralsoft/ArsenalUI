using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private static readonly Hotkey PaletteHotkey = new(ImGuiKey.K, Ctrl: true);

    /// <summary>
    /// The list of the window's keyboard shortcuts, made from its palette commands: a panel in the
    /// middle of the window over a dimmed content. The ? key, Escape or a click closes it.
    /// </summary>
    private void DrawShortcuts(ArsenalWindow window, Vector2 pos, Vector2 max)
    {
        if (!window.ShortcutsOpen)
        {
            return;
        }

        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 3f);
        var rows = 1;
        foreach (var command in window.Commands)
        {
            rows += command.Shortcut is null ? 0 : 1;
        }

        var drawList = ImGui.GetForegroundDrawList();
        drawList.PushClipRect(pos, max, true);
        drawList.AddRectFilled(pos, max, 0x99000000u);
        var pad = Px(Style.CardPadding);
        var width = MathF.Min(Px(420f), max.X - pos.X - (pad * 2f));
        var height = pad + (lineHeight * 2.4f) + (rows * rowHeight) + pad;
        var min = new Vector2((pos.X + max.X - width) * 0.5f, MathF.Max(pos.Y + pad, (pos.Y + max.Y - height) * 0.5f));
        var panelMax = min + new Vector2(width, height);
        painter.Surface(drawList, min, panelMax, Style.Shape, CornersFor(Style.CardCorner), Style.Popup, Style.House.Fill, Px(Style.LineWidth));

        using (Font(FontRole.Heading))
        {
            drawList.AddText(min + new Vector2(pad), Style.Title, host.Texts.ShortcutsTitle);
        }

        using (Font(FontRole.Small))
        {
            var hint = ImGui.CalcTextSize(host.Texts.ShortcutsHint);
            drawList.AddText(new Vector2(panelMax.X - pad - hint.X, min.Y + pad + Px(3f)), Style.TextMuted, host.Texts.ShortcutsHint);
        }

        var y = min.Y + pad + (lineHeight * 2.4f);
        ShortcutRow(drawList, host.Texts.ShortcutsPalette, PaletteHotkey, min.X + pad, panelMax.X - pad, y, rowHeight);
        foreach (var command in window.Commands)
        {
            if (command.Shortcut is { } shortcut)
            {
                y += rowHeight;
                ShortcutRow(drawList, command.Title, shortcut, min.X + pad, panelMax.X - pad, y, rowHeight);
            }
        }

        drawList.PopClipRect();
    }

    private void ShortcutRow(ImDrawListPtr drawList, string title, Hotkey hotkey, float left, float right, float top, float rowHeight)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var textY = top + ((rowHeight - lineHeight) * 0.5f);
        drawList.AddText(new Vector2(left, textY), Style.Text, title);
        drawList.AddLine(new Vector2(left, top + rowHeight), new Vector2(right, top + rowHeight), Style.Rule, Px(1f));

        // Key caps from the right: the key, then the modifiers before it.
        var x = right;
        using var font = Font(FontRole.Small);
        var capHeight = ImGui.GetTextLineHeight() + Px(4f);
        var capY = top + ((rowHeight - capHeight) * 0.5f);
        void Cap(string text)
        {
            var size = ImGui.CalcTextSize(text);
            var capWidth = MathF.Max(capHeight, size.X + Px(10f));
            var capMin = new Vector2(x - capWidth, capY);
            painter.Surface(drawList, capMin, capMin + new Vector2(capWidth, capHeight), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), Style.Field, Style.Edge, Px(1f));
            drawList.AddText(capMin + new Vector2((capWidth - size.X) * 0.5f, Px(2f)), Style.Text, text);
            x = capMin.X - Px(Style.SpaceUnit);
        }

        if (hotkey.Key != ImGuiKey.None)
        {
            Cap(KeyName(hotkey.Key));
        }

        if (hotkey.Alt)
        {
            Cap("Alt");
        }

        if (hotkey.Shift)
        {
            Cap("Shift");
        }

        if (hotkey.Ctrl)
        {
            Cap("Ctrl");
        }
    }
}
