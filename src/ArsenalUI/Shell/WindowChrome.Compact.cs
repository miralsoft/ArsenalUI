using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{

    /// <summary>The compact bar: diamond, title, then window options, unfold and close.</summary>
    private void DrawCompact(ArsenalWindow window)
    {
        var pos = ImGui.GetWindowPos();
        var drawList = ImGui.GetWindowDrawList();
        var line = Px(Style.LineWidth);
        var height = Px(Style.TitleBarHeight) * 0.8f;
        var pad = Px(Style.SpaceUnit * 3.5f);
        var gap = Px(Style.SpaceUnit);
        var button = height * 0.72f;
        var diamond = TitleMarkSize(window, Px(10f));
        var compactButtons = 0;
        for (var i = 0; i < window.Buttons.Count; i++)
        {
            if (window.Buttons[i].ShowWhenCompact)
            {
                compactButtons++;
            }
        }

        var hasOptions = window.HasWindowOptions;
        var buttons = ((hasOptions ? 3 : 2) + compactButtons) * (button + gap);
        var status = window.CompactStatusWidth;
        var statusSpace = status > 0f ? status + pad : 0f;

        Vector2 titleSize;
        using (Font(FontRole.Heading))
        {
            titleSize = Measure(ShownTitle(window), TitleUpper(window));
        }

        var separator = pad;
        var width = pad + diamond + Px(Style.SpaceUnit * 2.5f) + titleSize.X + separator + statusSpace + buttons + (pad * 0.5f);
        var max = pos + new Vector2(width, height);
        var corner = Px(Style.WindowCorner * 0.6f);
        var corners = Style.Shape switch
        {
            ShapeKind.Cut => Corners.Diagonal(corner),
            ShapeKind.Round => Corners.All(height * 0.5f),
            _ => default,
        };
        var alpha = Math.Clamp(window.BgAlpha ?? 1f, 0f, 1f);
        painter.Surface(drawList, pos, max, Style.Shape, corners, Faded(Style.TitleBar, alpha), Style.Edge, line);

        var solid = Style.House.Fill;
        var clear = solid & 0x00FFFFFFu;
        var seamStart = pos.X + MathF.Max(corners.BottomLeft, line);
        drawList.AddRectFilledMultiColor(new Vector2(seamStart, max.Y - Px(1.5f) - line), new Vector2(pos.X + (width * 0.6f), max.Y - line), solid, clear, clear, solid);

        var x = pos.X + pad;
        TitleMark(window, drawList, new Vector2(x, pos.Y + ((height - diamond) * 0.5f)), diamond, line);
        x += diamond + Px(Style.SpaceUnit * 2.5f);
        using (Font(FontRole.Heading))
        {
            ImGui.SetCursorScreenPos(new Vector2(x, pos.Y + ((height - titleSize.Y) * 0.5f)));
            Styled(ShownTitle(window), Style.Title, TitleUpper(window));
        }

        x += titleSize.X + (separator * 0.5f);
        drawList.AddLine(new Vector2(x, pos.Y + (height * 0.25f)), new Vector2(x, pos.Y + (height * 0.75f)), Style.Rule, line);
        x += separator * 0.5f;

        // The plugin's state: measured as it is drawn, and the bar takes that width from the next frame.
        ImGui.SetCursorScreenPos(new Vector2(x, pos.Y + ((height - ImGui.GetFrameHeight()) * 0.5f)));
        ImGui.BeginGroup();
        ImGui.PushID("##compact-status");
        window.InvokeCompactStatus(this);
        ImGui.PopID();
        ImGui.EndGroup();
        var drawn = ImGui.GetItemRectSize().X;
        window.CompactStatusWidth = drawn > 0.5f ? drawn : 0f;
        x += statusSpace;

        var by = pos.Y + ((height - button) * 0.5f);
        bool hovered;
        for (var i = 0; i < window.Buttons.Count; i++)
        {
            if (window.Buttons[i].ShowWhenCompact)
            {
                OwnTitleButton(window.Buttons[i], i, drawList, new Vector2(x, by), button);
                x += button + gap;
            }
        }

        if (hasOptions)
        {
            if (TitleBarButton("##options", new Vector2(x, by), button, host.Texts.Options, out hovered))
            {
                ImGui.OpenPopup("##window-options");
            }

            DrawIcon(drawList, FontAwesomeIcon.EllipsisV, new Vector2(x, by) + new Vector2(button * 0.5f), window.IsPinned ? Style.AccentText : (hovered ? Style.Text : Style.TextMuted));
            DrawWindowOptions(window);
            x += button + gap;
        }

        if (TitleBarButton("##expand", new Vector2(x, by), button, host.Texts.Expand, out hovered))
        {
            window.SetCompact(false);
        }

        // A chevron pointing down, the mirror of the fold button's, never a play triangle that reads as "start".
        var c = new Vector2(x, by) + new Vector2(button * 0.5f);
        var w = button * 0.2f;
        var chevron = hovered ? Style.Text : Style.TextMuted;
        var stroke = MathF.Max(1f, line * 1.5f);
        drawList.AddLine(c + new Vector2(-w, -w * 0.5f), c + new Vector2(0f, w * 0.5f), chevron, stroke);
        drawList.AddLine(c + new Vector2(0f, w * 0.5f), c + new Vector2(w, -w * 0.5f), chevron, stroke);
        x += button + gap;

        window.CloseButtonMin = new Vector2(x, by);
        window.CloseButtonSize = button;
        if (TitleBarButton("##close", new Vector2(x, by), button, host.Texts.Close, out hovered))
        {
            window.CloseFromTitleBar();
        }

        var mark = button * 0.42f;
        Glyphs.Cross(drawList, new Vector2(x, by) + new Vector2((button - mark) * 0.5f), mark, hovered ? Style.Text : Style.TextMuted, MathF.Max(1f, line * 1.5f));

        // The bar's size is what ImGui sizes the window to in compact mode.
        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(max - pos);
    }

    /// <summary>The button in the expanded title bar that folds the window.</summary>
    private void CompactButton(ArsenalWindow window, ImDrawListPtr drawList, Vector2 min, float size)
    {
        if (TitleBarButton("##compact", min, size, host.Texts.Compact, out var hovered))
        {
            window.SetCompact(true);
        }

        var c = min + new Vector2(size * 0.5f);
        var w = size * 0.2f;
        var ink = hovered ? Style.Text : Style.TextMuted;
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        drawList.AddLine(c + new Vector2(-w, w * 0.5f), c + new Vector2(0f, -w * 0.5f), ink, thickness);
        drawList.AddLine(c + new Vector2(0f, -w * 0.5f), c + new Vector2(w, w * 0.5f), ink, thickness);
    }

    private static Vector2 Measure(ReadOnlySpan<char> text, bool upper)
    {
        Span<char> buffer = stackalloc char[Math.Min(text.Length, MaxStackText)];
        scoped ReadOnlySpan<char> shown = text;
        if (upper && text.Length <= MaxStackText)
        {
            text.ToUpperInvariant(buffer);
            shown = buffer;
        }

        return ImGui.CalcTextSize(shown);
    }
}
