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
        currentWindow = window;
        ImGui.SetWindowFontScale(host.TextScale);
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
        windowMin = pos;
        windowMax = max;
        var drawList = ImGui.GetWindowDrawList();
        var alpha = Math.Clamp(window.BgAlpha ?? 1f, 0f, 1f);
        var line = Px(Style.LineWidth);
        var corners = WindowCorners();

        painter.Surface(drawList, pos, max, Style.Shape, corners, Faded(Style.Window, alpha), Style.Edge, line);

        var titleBottom = pos.Y + Px(Style.TitleBarHeight);
        DrawTitleBar(window, drawList, pos, max, titleBottom, corners, alpha);

        // The toolbar belongs to the window, not to a page: across the full width, above the rail.
        var bodyTop = window.ToolbarRegion ? DrawToolbarRegion(window, new Vector2(pos.X + line, titleBottom), max.X - line) : titleBottom;

        var statusHeight = window.StatusBar ? Px(Style.StatusBarHeight) : 0f;
        var bodyBottom = max.Y - statusHeight;
        var contentLeft = pos.X + line;
        if (window.Navigation.Count > 0)
        {
            contentLeft = DrawNavRail(window, drawList, pos.X, bodyTop, bodyBottom, line, alpha);
        }

        Particles(drawList, new Vector2(contentLeft, bodyTop + line), new Vector2(max.X - line, bodyBottom), alpha);
        DrawContentRegion(window, new Vector2(contentLeft, bodyTop), new Vector2(max.X - line, bodyBottom), window.StatusBar ? 0f : corners.BottomRight);

        if (window.StatusBar)
        {
            DrawStatusBar(window, drawList, pos, max, bodyBottom, corners, alpha);
        }

        DrawTour(window, pos, max);
        DrawCelebration(window, pos, max);
        DrawShortcuts(window, pos, max);
        PaletteKeys(window);
        DrawPalette(window, pos, max - pos);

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
        var diamond = TitleMarkSize(window, Px(11f));
        var x = pos.X + MathF.Max(pad, corners.TopLeft * 0.6f + pad * 0.5f);
        TitleMark(window, drawList, new Vector2(x, pos.Y + ((height - diamond) * 0.5f)), diamond, line);
        x += diamond + Px(Style.SpaceUnit * 2.5f);

        using (Font(FontRole.Title))
        {
            ImGui.SetCursorScreenPos(new Vector2(x, pos.Y + ((height - ImGui.GetTextLineHeight()) * 0.5f)));
            x += Styled(ShownTitle(window), Style.Title, TitleUpper(window)).X;
        }

        if (window.ShowTitleText && window.Subtitle is { } subtitle)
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

        if (window.HasWindowOptions)
        {
            bx -= button + gap;
            if (TitleBarButton("##options", new Vector2(bx, by), button, host.Texts.Options, out hovered))
            {
                ImGui.OpenPopup("##window-options");
            }

            DrawIcon(drawList, FontAwesomeIcon.EllipsisV, new Vector2(bx, by) + new Vector2(button * 0.5f), window.IsPinned ? Style.AccentText : (hovered ? Style.Text : Style.TextMuted));
            DrawWindowOptions(window);
        }

        if (window.ShowNotificationCenter)
        {
            bx -= button + gap;
            NotificationBell(window, drawList, new Vector2(bx, by), button);
        }

        if (window.Commands.Count > 0)
        {
            bx -= button + gap;
            if (TitleBarButton("##palette-open", new Vector2(bx, by), button, host.Texts.PaletteOpen, out hovered))
            {
                window.OpenPalette();
            }

            DrawIcon(drawList, FontAwesomeIcon.Search, new Vector2(bx, by) + new Vector2(button * 0.5f), hovered ? Style.Text : Style.TextMuted);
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
            bx -= button + gap;
            OwnTitleButton(window.Buttons[i], i, drawList, new Vector2(bx, by), button);
        }
    }

    private void OwnTitleButton(TitleButton own, int index, ImDrawListPtr drawList, Vector2 min, float button)
    {
        ImGui.PushID(1000 + index);
        var clicked = TitleBarButton("##plugin", min, button, own.Tooltip, out var hovered);
        ImGui.PopID();
        if (clicked)
        {
            own.Click();
        }

        // Its tooltip is shown once, by TitleBarButton.

        var color = own.Attention ? Style.HouseText : (hovered ? Style.Text : Style.TextMuted);
        DrawIcon(drawList, own.Icon, min + new Vector2(button * 0.5f), color);
        if (own.Attention)
        {
            drawList.AddCircleFilled(new Vector2(min.X + (button * 0.82f), min.Y + (button * 0.2f)), Px(3.2f), Style.House.Fill);
        }
    }

    private bool TitleBarButton(string id, Vector2 min, float size, string? tooltip, out bool hovered)
    {
        ImGui.SetCursorScreenPos(min);
        var clicked = Clickable(id, new Vector2(size));
        hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            painter.Fill(ImGui.GetWindowDrawList(), min, min + new Vector2(size), Style.Shape, CornersFor(Style.ButtonCorner), 0f, Style.Card);
            if (tooltip is not null)
            {
                ShowTooltip(tooltip);
            }
        }

        return clicked;
    }

    private void DrawWindowOptions(ArsenalWindow window)
    {
        // The same themed menu as every other: its frame, rows with the accent bar, the hand cursor.
        if (!BeginMenu("##window-options"))
        {
            return;
        }

        DrawWindowMenuItems(window);
        if (window.AllowPinning)
        {
            // The window's own settings below the plugin's entries, with the room switches need.
            var indent = Px(Style.SpaceUnit * 3f);
            ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Px(Style.SpaceUnit * 2f), Px(Style.SpaceItem)));
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            ImGui.Indent(indent);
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
            ImGui.Unindent(indent);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            ImGui.PopStyleVar();
        }

        EndMenu();
    }

    private void DrawWindowMenuItems(ArsenalWindow window)
    {
        var items = window.WindowMenuItems;
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            ImGui.PushID(i);
            if (item.IsChecked is { } isChecked)
            {
                if (MenuCheck(item.Label, isChecked(), item.Icon))
                {
                    item.Click();
                }
            }
            else if (MenuItem(item.Label, item.Icon))
            {
                item.Click();
                ImGui.CloseCurrentPopup();
            }

            ImGui.PopID();
        }

        if (items.Count > 0 && window.AllowPinning)
        {
            MenuSeparator();
        }
    }

    private float DrawNavRail(ArsenalWindow window, ImDrawListPtr drawList, float left, float top, float bottom, float line, float alpha)
    {
        var inset = Px(Style.SpaceUnit * 2.5f);
        var rowHeight = Px(Style.NavItemHeight);
        var narrow = rowHeight + (inset * 2f);

        // The rail folds to a strip of icons and back, over the transition time.
        ImGui.PushID("##rail");
        var fold = Animate(ImGui.GetID("##fold"), window.NavFolded, 1.3f);
        ImGui.PopID();
        var width = Lerp(Px(Style.NavWidth), narrow, fold);
        var right = left + width;
        var showLabels = fold < 0.5f;
        drawList.AddRectFilled(new Vector2(left + line, top + line), new Vector2(right, bottom), Faded(Style.Nav, alpha));
        drawList.AddLine(new Vector2(right, top + line), new Vector2(right, bottom), Style.Rule, line);
        // Clipped through ImGui, not only the draw list: ImGui restores the window's clip from the
        // draw list on a pop, so a draw-list-only push under an ImGui one would leave the rail's clip
        // on the window and the content child, begun next, would be cut away entirely.
        ImGui.PushClipRect(new Vector2(left, top), new Vector2(right, bottom), true);

        Span<char> digits = stackalloc char[12];
        var lineHeight = ImGui.GetTextLineHeight();
        var buttonSize = Px(Style.NavItemHeight) * 0.8f;
        var listTop = top + Px(Style.Gap);
        var listBottom = bottom - buttonSize - Px(Style.SpaceUnit * 4f);
        var step = rowHeight + Px(Style.SpaceUnit);
        // Group headings take room between the rows: a small label, or a thin rule while folded.
        float groupHeight;
        using (Font(FontRole.Small))
        {
            groupHeight = Lerp(ImGui.GetTextLineHeight() + Px(Style.SpaceUnit * 4f), Px(Style.SpaceUnit * 3f), fold);
        }

        var contentHeight = 0f;
        var pageTop = 0f;
        for (var i = 0; i < window.Navigation.Count; i++)
        {
            contentHeight += NavGroupStarts(window, i) ? groupHeight : 0f;
            if (i == window.Page)
            {
                pageTop = contentHeight;
            }

            contentHeight += step;
        }

        var scroll = NavRailScroll(window, new Vector2(left, listTop), new Vector2(right, listBottom), contentHeight, pageTop, step, out var scrollWidth);
        var y = listTop - scroll;
        ImGui.PushClipRect(new Vector2(left, listTop), new Vector2(right, listBottom), true);
        for (var i = 0; i < window.Navigation.Count; i++)
        {
            var item = window.Navigation[i];
            if (NavGroupStarts(window, i))
            {
                NavGroupHeading(drawList, item.Group!, i, new Vector2(left + inset, y), width - (inset * 2f), groupHeight, showLabels, fold);
                y += groupHeight;
            }

            var rowMin = new Vector2(left + inset, y);
            if (y + rowHeight < listTop || y > listBottom)
            {
                y += step;
                continue;
            }

            var rowSize = new Vector2(width - (inset * 2f) - scrollWidth, rowHeight);
            ImGui.SetCursorScreenPos(rowMin);
            ImGui.PushID(i);
            var rowId = ImGui.GetID("##nav");
            if (Clickable("##nav", rowSize))
            {
                // An action entry does its thing and leaves the chosen page as it is.
                if (item.Action is { } action)
                {
                    action();
                }
                else
                {
                    window.Page = i;
                }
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
            var iconX = showLabels ? rowMin.X + Px(Style.SpaceUnit * 3.5f) + (lineHeight * 0.5f) : rowMin.X + (rowSize.X * 0.5f);
            if (item.Icon is { } icon)
            {
                DrawIcon(drawList, icon, new Vector2(iconX, rowMin.Y + (rowHeight * 0.5f)), selected ? Style.AccentText : Style.TextMuted);
            }

            if (showLabels)
            {
                var x = rowMin.X + Px(Style.SpaceUnit * 3.5f) + (item.Icon is null ? 0f : lineHeight + Px(Style.SpaceUnit * 3f));
                SafeText.Draw(drawList, new Vector2(x, rowMin.Y + ((rowHeight - lineHeight) * 0.5f)), Core.Colors.PackedColor.Fade(ink, 1f - (fold * 2f)), item.Label);
            }
            else if (hovered)
            {
                ShowTooltip(item.Label);
            }

            if (item.Count is { } count && count.TryFormat(digits, out var written, provider: System.Globalization.CultureInfo.CurrentCulture))
            {
                using (Font(FontRole.Small))
                {
                    var text = digits[..written];
                    var size = SafeText.Size(text);
                    var at = showLabels
                        ? new Vector2(rowMin.X + rowSize.X - Px(Style.SpaceUnit * 3f) - size.X, rowMin.Y + ((rowHeight - size.Y) * 0.5f))
                        : new Vector2(rowMin.X + rowSize.X - size.X - Px(2f), rowMin.Y + Px(1f));
                    SafeText.Draw(drawList, at, selected ? Style.AccentText : Style.TextMuted, text);
                }
            }

            y += step;
        }

        NavRailFades(window, new Vector2(left + line, listTop), new Vector2(right, listBottom), contentHeight, scrollWidth);
        ImGui.PopClipRect();

        // The fold button at the foot of the rail.
        var buttonMin = new Vector2(left + ((width - buttonSize) * 0.5f), bottom - buttonSize - Px(Style.SpaceUnit * 2f));
        if (showLabels)
        {
            buttonMin.X = right - inset - buttonSize;
        }

        if (TitleBarButton("##fold-rail", buttonMin, buttonSize, window.NavFolded ? host.Texts.NavUnfold : host.Texts.NavFold, out var foldHovered))
        {
            window.NavFolded = !window.NavFolded;
        }

        var c = buttonMin + new Vector2(buttonSize * 0.5f);
        var w = buttonSize * 0.16f;
        var direction = window.NavFolded ? 1f : -1f;
        var chevronInk = foldHovered ? Style.Text : Style.TextMuted;
        var thickness = MathF.Max(1f, line * 1.5f);
        drawList.AddLine(c + new Vector2(-w * direction, -w * 1.5f), c + new Vector2(w * direction, 0f), chevronInk, thickness);
        drawList.AddLine(c + new Vector2(w * direction, 0f), c + new Vector2(-w * direction, w * 1.5f), chevronInk, thickness);

        ImGui.PopClipRect();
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

        if (window.HeaderRegion)
        {
            min = DrawHeaderRegion(window, min, contentMax.X);
        }

        if (window.Banner is not null)
        {
            min.Y = DrawBanner(window, min, contentMax.X);
        }

        // The scrollbars stay inside the frame: clear of the outline on the right, and above the
        // bevel and the resize grip in the bottom corner, which a scrollbar would cover.
        if (context <= 0.5f)
        {
            contentMax.X -= Px(Style.LineWidth) + Px(1f);
        }

        if (bottomRightCorner > 0f)
        {
            contentMax.Y -= MathF.Max(bottomRightCorner * 0.75f, ImGui.GetFontSize() * 0.9f);
        }

        var outerHeight = ImGui.GetWindowSize().Y;
        var childHeight = MathF.Max(1f, contentMax.Y - min.Y);
        window.LastWidth = ImGui.GetWindowSize().X;
        ImGui.SetCursorScreenPos(min);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.Gap * 1.5f), Px(Style.Gap * 1.25f)));
        // Content wider than the view, a row of stage circles or a long table, gets a horizontal
        // scrollbar like the vertical one rather than scrolling sideways unseen.
        // Only where the content was clearly wider last frame: a few pixels over, as when the
        // vertical scrollbar takes its width, are clipped rather than scrolled sideways.
        // With a margin each way, so the scrollbar does not switch on and off from frame to frame:
        // its own height changes the view, and the page would jump by a few pixels each time.
        if (window.ContentOverflowX > ImGui.GetStyle().ScrollbarSize + Px(2f))
        {
            window.SidewaysScroll = true;
        }
        else if (window.ContentOverflowX < 0.5f)
        {
            window.SidewaysScroll = false;
        }

        var sideways = window.SidewaysScroll;
        var open = ImGui.BeginChild("##content", Vector2.Max(contentMax - min, Vector2.One), false, ImGuiWindowFlags.AlwaysUseWindowPadding | (sideways ? ImGuiWindowFlags.HorizontalScrollbar : ImGuiWindowFlags.None));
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
            // A page that throws gets the error page; ImGui's recovery has then popped what was
            // pushed in the content area, these two included.
            if (!DrawPageGuarded(window))
            {
                ImGui.PopItemWidth();
                ImGui.PopStyleVar();
            }

            window.ContentOverflowX = ImGui.GetScrollMaxX();

            // The height the content used, for a window whose height follows it.
            window.FittedHeight = outerHeight - childHeight + ImGui.GetCursorPosY() + Px(Style.Gap * 1.25f);
        }

        ImGui.EndChild();
        DrawBulkBar(window, min, contentMax);
        DrawToastLayer(window, min, contentMax);
        DrawDrawer(window, min, contentMax);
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
        var size = SafeText.Size(glyph);
        SafeText.Draw(drawList, center - (size * 0.5f), color, glyph);
    }

    private static uint Faded(uint abgr, float alpha)
    {
        var a = (uint)MathF.Round((abgr >> 24) * alpha);
        return (abgr & 0x00FFFFFFu) | (a << 24);
    }
}
