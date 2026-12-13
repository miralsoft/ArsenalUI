using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const string CompactText = "Fold into a small bar";
    private const string ExpandText = "Unfold";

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
        var diamond = Px(10f);
        var buttons = (window.AllowPinning ? 3 : 2) * (button + gap);

        Vector2 titleSize;
        using (Font(FontRole.Heading))
        {
            titleSize = Measure(window.Title, Style.DisplayUpper);
        }

        var separator = pad;
        var width = pad + diamond + Px(Style.SpaceUnit * 2.5f) + titleSize.X + separator + buttons + (pad * 0.5f);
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
        Glyphs.Diamond(drawList, new Vector2(x, pos.Y + ((height - diamond) * 0.5f)), diamond, Style.House.Fill, filled: true, line);
        x += diamond + Px(Style.SpaceUnit * 2.5f);
        using (Font(FontRole.Heading))
        {
            ImGui.SetCursorScreenPos(new Vector2(x, pos.Y + ((height - titleSize.Y) * 0.5f)));
            Styled(window.Title, Style.Title, Style.DisplayUpper);
        }

        x += titleSize.X + (separator * 0.5f);
        drawList.AddLine(new Vector2(x, pos.Y + (height * 0.25f)), new Vector2(x, pos.Y + (height * 0.75f)), Style.Rule, line);
        x += separator * 0.5f;

        var by = pos.Y + ((height - button) * 0.5f);
        bool hovered;
        if (window.AllowPinning)
        {
            if (TitleBarButton("##options", new Vector2(x, by), button, OptionsText, out hovered))
            {
                ImGui.OpenPopup("##window-options");
            }

            DrawIcon(drawList, FontAwesomeIcon.EllipsisV, new Vector2(x, by) + new Vector2(button * 0.5f), window.IsPinned ? Style.AccentText : (hovered ? Style.Text : Style.TextMuted));
            DrawWindowOptions(window);
            x += button + gap;
        }

        if (TitleBarButton("##expand", new Vector2(x, by), button, ExpandText, out hovered))
        {
            window.SetCompact(false);
        }

        var c = new Vector2(x, by) + new Vector2(button * 0.5f);
        var t = button * 0.2f;
        drawList.AddTriangleFilled(c + new Vector2(-t * 0.6f, -t), c + new Vector2(t, 0f), c + new Vector2(-t * 0.6f, t), hovered ? Style.AccentText : Style.TextSecondary);
        x += button + gap;

        window.CloseButtonMin = new Vector2(x, by);
        window.CloseButtonSize = button;
        if (TitleBarButton("##close", new Vector2(x, by), button, CloseText, out hovered))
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
        if (TitleBarButton("##compact", min, size, CompactText, out var hovered))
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

    /// <summary>Toasts at the bottom right of the content region, newest at the bottom.</summary>
    private void DrawToasts(ArsenalWindow window)
    {
        var toasts = window.Toasts;
        var drawList = ImGui.GetWindowDrawList();
        var regionMin = ImGui.GetWindowPos();
        var regionMax = regionMin + ImGui.GetWindowSize();
        var margin = Px(Style.Gap);
        var width = MathF.Min(Px(320f), regionMax.X - regionMin.X - (margin * 2f));
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 6f);
        var y = regionMax.Y - margin;
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);

        for (var i = toasts.Length - 1; i >= 0; i--)
        {
            ref var toast = ref toasts[i];
            if (toast.Text is null)
            {
                continue;
            }

            if (toast.Start < 0)
            {
                toast.Start = Now;
            }

            var elapsed = (float)(Now - toast.Start);
            if (elapsed >= toast.Seconds)
            {
                toast = default;
                continue;
            }

            var min = new Vector2(regionMax.X - margin - width, y - height);
            var max = new Vector2(regionMax.X - margin, y);
            var (edge, ink) = toast.Kind switch
            {
                ToastKind.Warning => (Style.Wait.Fill, Style.Wait.Text),
                ToastKind.Error => (Style.Danger.Fill, Style.Danger.Text),
                ToastKind.Info => (Style.AccentLine, Style.TextSecondary),
                _ => (Style.Accent.Fill, Style.AccentText),
            };
            painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.ButtonCorner), Style.Popup, edge, Px(Style.LineWidth));

            var icon = lineHeight * 0.9f;
            var iconMin = new Vector2(min.X + Px(Style.SpaceUnit * 3f), min.Y + ((height - icon) * 0.5f) - Px(1f));
            switch (toast.Kind)
            {
                case ToastKind.Warning:
                    Glyphs.Clock(drawList, iconMin, icon, ink, thickness);
                    break;
                case ToastKind.Error:
                    Glyphs.Exclamation(drawList, iconMin, icon, ink, thickness);
                    break;
                case ToastKind.Info:
                    Glyphs.Diamond(drawList, iconMin, icon, ink, filled: false, thickness);
                    break;
                default:
                    Glyphs.Check(drawList, iconMin, icon, ink, thickness);
                    break;
            }

            drawList.AddText(new Vector2(iconMin.X + icon + Px(Style.SpaceUnit * 2.5f), min.Y + ((height - lineHeight) * 0.5f) - Px(1f)), Style.Text, toast.Text);

            // The remaining time as a bar along the bottom edge, so it can be read without the text.
            var left = 1f - (elapsed / toast.Seconds);
            var barY = max.Y - Px(Style.LineWidth) - Px(2f);
            drawList.AddRectFilled(new Vector2(min.X + Px(Style.SpaceUnit * 2f), barY), new Vector2(min.X + Px(Style.SpaceUnit * 2f) + ((width - Px(Style.SpaceUnit * 4f)) * left), barY + Px(2f)), edge);

            y -= height + Px(Style.SpaceUnit * 2f);
        }
    }
}
