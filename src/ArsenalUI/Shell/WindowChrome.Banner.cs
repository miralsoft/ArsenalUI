using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>The banner strip across the top of the content; returns where the content starts below it.</summary>
    private float DrawBanner(ArsenalWindow window, Vector2 min, float right)
    {
        var banner = window.Banner!;
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 4f);
        var max = new Vector2(right, min.Y + height);
        var drawList = ImGui.GetWindowDrawList();
        var (fill, ink) = banner.Kind switch
        {
            ToastKind.Warning => (Style.Wait.Fill, Style.Wait.Text),
            ToastKind.Error => (Style.Danger.Fill, Style.Danger.Text),
            ToastKind.Success => (Style.Ok.Fill, Style.Ok.Text),
            _ => (Style.AccentSoft, Style.AccentText),
        };
        drawList.AddRectFilled(min, max, (fill & 0x00FFFFFFu) | 0x50000000u);
        drawList.AddRectFilled(min, new Vector2(min.X + Px(3f), max.Y), ink);
        drawList.AddLine(new Vector2(min.X, max.Y), max, Style.Rule, Px(1f));

        var icon = lineHeight * 0.85f;
        var iconMin = new Vector2(min.X + Px(Style.SpaceUnit * 4f), min.Y + ((height - icon) * 0.5f));
        var thickness = MathF.Max(1f, Px(1.4f));
        switch (banner.Kind)
        {
            case ToastKind.Warning:
            case ToastKind.Error:
                Glyphs.Exclamation(drawList, iconMin, icon, ink, thickness);
                break;
            case ToastKind.Success:
                Glyphs.Check(drawList, iconMin, icon, ink, thickness);
                break;
            default:
                Glyphs.Diamond(drawList, iconMin, icon, ink, filled: false, thickness);
                break;
        }

        var textRight = right - Px(Style.SpaceUnit * 3f);
        var textY = min.Y + ((height - lineHeight) * 0.5f);
        if (banner.Dismissible)
        {
            var side = height;
            var closeMin = new Vector2(right - side, min.Y);
            if (TitleBarButton("##banner-close", closeMin, side, host.Texts.Close, out var hovered))
            {
                window.HideBanner();
            }

            var c = closeMin + new Vector2(side * 0.5f);
            var s = side * 0.12f;
            var cross = hovered ? Style.Text : Style.TextMuted;
            drawList.AddLine(c - new Vector2(s), c + new Vector2(s), cross, thickness);
            drawList.AddLine(c + new Vector2(-s, s), c + new Vector2(s, -s), cross, thickness);
            textRight = closeMin.X;
        }

        if (banner.ActionLabel is { } label && banner.Action is { } action)
        {
            var size = ImGui.CalcTextSize(label);
            var actionMin = new Vector2(textRight - size.X - Px(Style.SpaceUnit * 4f), min.Y);
            ImGui.SetCursorScreenPos(actionMin);
            if (ImGui.InvisibleButton("##banner-action", new Vector2(textRight - actionMin.X, height)))
            {
                action();
            }

            var actionHovered = ImGui.IsItemHovered();
            drawList.AddText(new Vector2(actionMin.X + Px(Style.SpaceUnit * 2f), textY), ink, label);
            if (actionHovered)
            {
                drawList.AddLine(new Vector2(actionMin.X + Px(Style.SpaceUnit * 2f), textY + lineHeight), new Vector2(actionMin.X + Px(Style.SpaceUnit * 2f) + size.X, textY + lineHeight), ink, Px(1f));
            }

            textRight = actionMin.X;
        }

        drawList.PushClipRect(min, new Vector2(textRight, max.Y), true);
        drawList.AddText(new Vector2(iconMin.X + icon + Px(Style.SpaceUnit * 3f), textY), Style.Text, banner.Text);
        drawList.PopClipRect();
        return max.Y + Px(1f);
    }
}
