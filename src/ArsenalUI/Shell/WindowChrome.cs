using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{

    /// <summary>Draws an <see cref="ArsenalWindow"/>: background, title bar, rail, content, status bar.</summary>
    internal void DrawWindow(ArsenalWindow window)
    {
        if (window.Fold != FoldState.None)
        {
            DrawFold(window);
            return;
        }

        if (window.IsCompact)
        {
            DrawCompact(window);
            window.ReportSizeWhenSettled();
            DrawClickThroughHandle(window);
            return;
        }

        window.TrackExpandedSize();
        var pos = ImGui.GetWindowPos();
        var max = pos + ImGui.GetWindowSize();
        var drawList = ImGui.GetWindowDrawList();
        var alpha = Math.Clamp(window.BgAlpha ?? 1f, 0f, 1f);
        var line = Px(Style.LineWidth);
        var corners = WindowCorners();

        painter.Surface(drawList, pos, max, Style.Shape, corners, Faded(Style.Window, alpha), Style.Edge, line);

        var titleBottom = pos.Y + Px(Style.TitleBarHeight);
        DrawTitleBar(window, drawList, pos, max, titleBottom, corners, alpha);

        var statusHeight = window.StatusBar ? Px(Style.StatusBarHeight) : 0f;
        var bodyBottom = max.Y - statusHeight;
        var contentLeft = pos.X + line;
        if (window.Navigation.Count > 0)
        {
            contentLeft = DrawNavRail(window, drawList, pos.X, titleBottom, bodyBottom, line, alpha);
        }

        Particles(drawList, new Vector2(contentLeft, titleBottom + line), new Vector2(max.X - line, bodyBottom), alpha);
        DrawContentRegion(window, new Vector2(contentLeft, titleBottom), new Vector2(max.X - line, bodyBottom), window.StatusBar ? 0f : corners.BottomRight);

        if (window.StatusBar)
        {
            DrawStatusBar(window, drawList, pos, max, bodyBottom, corners, alpha);
        }

        DrawClickThroughHandle(window);
    }

    private Corners WindowCorners()
    {
        var size = Px(Style.WindowCorner);
        return Style.Shape switch
        {
            ShapeKind.Cut => Corners.Diagonal(size),
            ShapeKind.Round => Corners.All(size),
            _ => default,
        };
    }

    private void DrawTitleBar(ArsenalWindow window, ImDrawListPtr drawList, Vector2 pos, Vector2 max, float bottom, Corners corners, float alpha)
    {
        var line = Px(Style.LineWidth);
        var height = bottom - pos.Y;
        painter.Fill(drawList, pos, new Vector2(max.X, bottom), Style.Shape, new Corners(corners.TopLeft, corners.TopRight, 0f, 0f), line, Faded(Style.TitleBar, alpha));
        drawList.AddLine(new Vector2(pos.X + line, bottom), new Vector2(max.X - line, bottom), Style.Rule, line);

        // The house seam under the title: light along the edge, fading out towards the buttons.
        var seamStart = pos.X + MathF.Max(corners.TopLeft, line);
        var seamEnd = pos.X + ((max.X - pos.X) * 0.45f);
        var solid = Style.House.Fill;
        var clear = solid & 0x00FFFFFFu;
        drawList.AddRectFilledMultiColor(new Vector2(seamStart, bottom - Px(1.5f)), new Vector2(seamEnd, bottom + Px(0.5f)), solid, clear, clear, solid);
        Glint(drawList, seamStart, max.X - line, bottom - Px(0.5f), 0f);

        // Title: a filled diamond in the house colour, then the title in the title size.
        var pad = Px(Style.SpaceUnit * 4f);
        var diamond = Px(11f);
        var x = pos.X + MathF.Max(pad, corners.TopLeft * 0.6f + pad * 0.5f);
        Glyphs.Diamond(drawList, new Vector2(x, pos.Y + ((height - diamond) * 0.5f)), diamond, Style.House.Fill, filled: true, line);
        x += diamond + Px(Style.SpaceUnit * 2.5f);

        using (Font(FontRole.Title))
        {
            ImGui.SetCursorScreenPos(new Vector2(x, pos.Y + ((height - ImGui.GetTextLineHeight()) * 0.5f)));
            x += Styled(window.Title, Style.Title, Style.DisplayUpper).X;
        }

        if (window.Subtitle is { } subtitle)
        {
            using (Font(FontRole.Small))
            {
                x += Px(Style.SpaceUnit * 3f);
                ImGui.SetCursorScreenPos(new Vector2(x, pos.Y + ((height - ImGui.GetTextLineHeight()) * 0.5f)));
                Styled(subtitle, Style.TextMuted, upper: false);
            }
        }

        // Buttons from the right: close, the window options, Dalamud's own, then the plugin's.
        var button = height * 0.64f;
        var gap = Px(Style.SpaceUnit);
        var bx = max.X - MathF.Max(pad * 0.5f, corners.TopRight * 0.5f) - button;
        var by = pos.Y + ((height - button) * 0.5f);

        window.CloseButtonMin = new Vector2(bx, by);
        window.CloseButtonSize = button;
        if (TitleBarButton("##close", new Vector2(bx, by), button, host.Texts.Close, out var hovered))
        {
            window.CloseFromTitleBar();
        }

        var mark = button * 0.42f;
        Glyphs.Cross(drawList, new Vector2(bx, by) + new Vector2((button - mark) * 0.5f), mark, hovered ? Style.Text : Style.TextMuted, MathF.Max(1f, line * 1.5f));

        if (window.AllowCompact)
        {
            bx -= button + gap;
            CompactButton(window, drawList, new Vector2(bx, by), button);
        }

        if (window.AllowPinning)
        {
            bx -= button + gap;
            if (TitleBarButton("##options", new Vector2(bx, by), button, host.Texts.Options, out hovered))
            {
                ImGui.OpenPopup("##window-options");
            }

            DrawIcon(drawList, FontAwesomeIcon.EllipsisV, new Vector2(bx, by) + new Vector2(button * 0.5f), window.IsPinned ? Style.AccentText : (hovered ? Style.Text : Style.TextMuted));
            DrawWindowOptions(window);
        }

        var dalamudButtons = window.TitleBarButtons;
        for (var i = 0; i < dalamudButtons.Count; i++)
        {
            var dalamud = dalamudButtons[i];
            bx -= button + gap;
            ImGui.PushID(i);
            var clicked = TitleBarButton("##dalamud", new Vector2(bx, by), button, null, out hovered);
            ImGui.PopID();
            if (clicked)
            {
                dalamud.Click?.Invoke(ImGuiMouseButton.Left);
            }

            if (hovered)
            {
                dalamud.ShowTooltip?.Invoke();
            }

            DrawIcon(drawList, dalamud.Icon, new Vector2(bx, by) + new Vector2(button * 0.5f) + dalamud.IconOffset, hovered ? Style.Text : Style.TextMuted);
        }

        for (var i = 0; i < window.Buttons.Count; i++)
        {
            var own = window.Buttons[i];
            bx -= button + gap;
            ImGui.PushID(1000 + i);
            var clicked = TitleBarButton("##plugin", new Vector2(bx, by), button, own.Tooltip, out hovered);
            ImGui.PopID();
            if (clicked)
            {
                own.Click();
            }

            var color = own.Attention ? Style.HouseText : (hovered ? Style.Text : Style.TextMuted);
            DrawIcon(drawList, own.Icon, new Vector2(bx, by) + new Vector2(button * 0.5f), color);
            if (own.Attention)
            {
                drawList.AddCircleFilled(new Vector2(bx + (button * 0.82f), by + (button * 0.2f)), Px(3.2f), Style.House.Fill);
            }
        }
    }

    private bool TitleBarButton(string id, Vector2 min, float size, string? tooltip, out bool hovered)
    {
        ImGui.SetCursorScreenPos(min);
        var clicked = ImGui.InvisibleButton(id, new Vector2(size));
        hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            painter.Fill(ImGui.GetWindowDrawList(), min, min + new Vector2(size), Style.Shape, CornersFor(Style.ButtonCorner), 0f, Style.Card);
            if (tooltip is not null)
            {
                ImGui.SetTooltip(tooltip);
            }
        }

        return clicked;
    }

    private void DrawWindowOptions(ArsenalWindow window)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 4f)));
        if (ImGui.BeginPopup("##window-options"))
        {
            ImGui.PushItemWidth(Px(220f));
            var pinned = window.IsPinned;
            if (Switch(host.Texts.Pin, ref pinned))
            {
                window.IsPinned = pinned;
                window.NotifyStateChanged();
            }

            if (window.AllowClickthrough)
            {
                var through = window.ClickThrough;
                if (Switch(host.Texts.ClickThrough, ref through))
                {
                    window.ClickThrough = through;
                }

                Caption(host.Texts.ClickThroughHint);
            }

            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
            var opacity = window.BgAlpha ?? 1f;
            if (Slider(host.Texts.Opacity, ref opacity, 0.2f, 1f, "P0"))
            {
                window.BgAlpha = opacity;
                window.NotifyWhenSettled();
            }

            ImGui.PopItemWidth();
            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
    }

    private float DrawNavRail(ArsenalWindow window, ImDrawListPtr drawList, float left, float top, float bottom, float line, float alpha)
    {
        var width = Px(Style.NavWidth);
        var right = left + width;
        drawList.AddRectFilled(new Vector2(left + line, top + line), new Vector2(right, bottom), Faded(Style.Nav, alpha));
        drawList.AddLine(new Vector2(right, top + line), new Vector2(right, bottom), Style.Rule, line);

        var inset = Px(Style.SpaceUnit * 2.5f);
        var rowHeight = Px(Style.NavItemHeight);
        Span<char> digits = stackalloc char[12];
        var y = top + Px(Style.Gap);
        for (var i = 0; i < window.Navigation.Count; i++)
        {
            var item = window.Navigation[i];
            var rowMin = new Vector2(left + inset, y);
            var rowSize = new Vector2(width - (inset * 2f), rowHeight);
            ImGui.SetCursorScreenPos(rowMin);
            ImGui.PushID(i);
            var rowId = ImGui.GetID("##nav");
            if (ImGui.InvisibleButton("##nav", rowSize))
            {
                window.Page = i;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();

            var selected = i == window.Page;
            var lit = Animate(rowId, selected || hovered);
            if (lit > 0f)
            {
                var target = selected ? Style.AccentSoft : Style.Card;
                painter.Fill(drawList, rowMin, rowMin + rowSize, Style.Shape, CornersFor(Style.ChipCorner), 0f, Core.Colors.PackedColor.Fade(target, lit));
            }

            if (selected)
            {
                // A bar on the left edge as well as the fill, so the current page is not told by colour alone.
                drawList.AddRectFilled(rowMin + new Vector2(0f, rowHeight * 0.22f), rowMin + new Vector2(Px(3f), rowHeight * 0.78f), Style.Accent.Fill);
            }

            var ink = selected ? Style.AccentText : (hovered ? Style.Text : Style.TextSecondary);
            var lineHeight = ImGui.GetTextLineHeight();
            var x = rowMin.X + Px(Style.SpaceUnit * 3.5f);
            if (item.Icon is { } icon)
            {
                DrawIcon(drawList, icon, new Vector2(x + (lineHeight * 0.5f), rowMin.Y + (rowHeight * 0.5f)), selected ? Style.AccentText : Style.TextMuted);
                x += lineHeight + Px(Style.SpaceUnit * 3f);
            }

            drawList.AddText(new Vector2(x, rowMin.Y + ((rowHeight - lineHeight) * 0.5f)), ink, item.Label);

            if (item.Count is { } count)
            {
                if (count.TryFormat(digits, out var written, provider: System.Globalization.CultureInfo.CurrentCulture))
                {
                    using (Font(FontRole.Small))
                    {
                        var text = digits[..written];
                        var size = ImGui.CalcTextSize(text);
                        drawList.AddText(new Vector2(rowMin.X + rowSize.X - Px(Style.SpaceUnit * 3f) - size.X, rowMin.Y + ((rowHeight - size.Y) * 0.5f)), selected ? Style.AccentText : Style.TextMuted, text);
                    }
                }
            }

            y += rowHeight + Px(Style.SpaceUnit);
        }

        return right;
    }

    private void DrawContentRegion(ArsenalWindow window, Vector2 min, Vector2 max, float bottomRightCorner)
    {
        var context = ContextWidthNow(window, max.X - min.X);
        var contentMax = new Vector2(max.X - context, max.Y);
        if (context > 0.5f)
        {
            DrawContextColumn(window, new Vector2(contentMax.X, min.Y), max, bottomRightCorner);
        }

        ImGui.SetCursorScreenPos(min);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.Gap * 1.5f), Px(Style.Gap * 1.25f)));
        var open = ImGui.BeginChild("##content", Vector2.Max(contentMax - min, Vector2.One), false, ImGuiWindowFlags.AlwaysUseWindowPadding);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        if (open)
        {
            // A new page fades in over the transition time.
            if (window.PageSwitchStart == -1)
            {
                window.PageSwitchStart = Now;
            }

            var fade = window.PageSwitchStart < 0 || ReducedMotion
                ? 1f
                : Core.Motion.Easing.Progress(Now, window.PageSwitchStart, MathF.Max(0.12f, Style.TransitionSeconds * 1.2f), Core.Motion.EasingKind.OutCubic);
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, MathF.Max(0.05f, fade));
            ImGui.PushItemWidth(-1f);
            window.DrawContent(this);
            ImGui.PopItemWidth();
            ImGui.PopStyleVar();
            DrawToasts(window);
        }

        ImGui.EndChild();
    }

    private void DrawStatusBar(ArsenalWindow window, ImDrawListPtr drawList, Vector2 pos, Vector2 max, float top, Corners corners, float alpha)
    {
        var line = Px(Style.LineWidth);
        painter.Fill(drawList, new Vector2(pos.X, top), max, Style.Shape, new Corners(0f, 0f, corners.BottomRight, corners.BottomLeft), line, Faded(Style.TitleBar, alpha));
        drawList.AddLine(new Vector2(pos.X + line, top), new Vector2(max.X - line, top), Style.Rule, line);

        using (Font(FontRole.Small))
        {
            var pad = Px(Style.SpaceUnit * 4f);
            ImGui.SetCursorScreenPos(new Vector2(pos.X + MathF.Max(pad, corners.BottomLeft), top + ((max.Y - top - ImGui.GetTextLineHeight()) * 0.5f)));
            ImGui.PushStyleColor(ImGuiCol.Text, Style.TextMuted);
            window.DrawStatus(this);
            ImGui.PopStyleColor();
        }
    }

    private void DrawIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, uint color)
    {
        using var font = new FontScope(host.Fonts.Icons);
        Span<char> glyph = stackalloc char[1];
        glyph[0] = (char)(int)icon;
        var size = ImGui.CalcTextSize(glyph);
        drawList.AddText(center - (size * 0.5f), color, glyph);
    }

    private static uint Faded(uint abgr, float alpha)
    {
        var a = (uint)MathF.Round((abgr >> 24) * alpha);
        return (abgr & 0x00FFFFFFu) | (a << 24);
    }
}
