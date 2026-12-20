using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Motion;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const ImGuiWindowFlags OverlayFlags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoSavedSettings;

    /// <summary>Marks the previous element as the target <paramref name="id"/> of a guided tour.</summary>
    public void TourTarget(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        if (currentWindow is not null)
        {
            currentWindow.TourTargets[id] = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        }
    }

    // The ArsenalWindow being drawn, for tour targets; null outside a window's draw.
    private ArsenalWindow? currentWindow;

    // The rectangle of the window drawn last in this frame, for a dialog's veil.
    private System.Numerics.Vector2 windowMin;
    private System.Numerics.Vector2 windowMax;

    /// <summary>
    /// The toasts at the bottom right of the content, in a layer of their own above it, so their
    /// action is clickable and a toast waits while the pointer is over it.
    /// </summary>
    private void DrawToastLayer(ArsenalWindow window, Vector2 contentMin, Vector2 contentMax)
    {
        var toasts = window.Toasts;
        var any = false;
        foreach (var t in toasts)
        {
            any |= t.Text is not null;
        }

        if (!any)
        {
            return;
        }

        var margin = Px(Style.Gap);
        var width = MathF.Min(Px(340f), contentMax.X - contentMin.X - (margin * 2f));
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 6f);
        var gap = Px(Style.SpaceUnit * 2f);
        var count = 0;
        foreach (var t in toasts)
        {
            count += t.Text is null ? 0 : 1;
        }

        var layer = new Vector2(width, (count * (height + gap)) - gap);
        var layerMin = new Vector2(contentMax.X - margin - width, contentMax.Y - margin - layer.Y);
        ImGui.SetCursorScreenPos(layerMin);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild("##toasts", layer, false, OverlayFlags);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();

        var drawList = ImGui.GetWindowDrawList();
        var thickness = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        var y = layerMin.Y + layer.Y;
        for (var i = toasts.Length - 1; i >= 0; i--)
        {
            ref var toast = ref toasts[i];
            if (toast.Text is null)
            {
                continue;
            }

            var min = new Vector2(layerMin.X, y - height);
            var max = new Vector2(layerMin.X + width, y);
            var hovered = ImGui.IsMouseHoveringRect(min, max) && ImGui.IsWindowHovered();
            if (!hovered)
            {
                toast.Elapsed += DeltaSeconds;
            }

            if (toast.Elapsed >= toast.Seconds)
            {
                toast = default;
                continue;
            }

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

            var textY = min.Y + ((height - lineHeight) * 0.5f) - Px(1f);
            var textRight = max.X - Px(Style.SpaceUnit * 3f);
            if (toast.ActionLabel is { } label && toast.Action is { } action)
            {
                var labelSize = SafeText.Size(label);
                var actionMin = new Vector2(max.X - labelSize.X - Px(Style.SpaceUnit * 6f), min.Y);
                ImGui.SetCursorScreenPos(actionMin);
                ImGui.PushID(i);
                if (Clickable("##action", new Vector2(max.X - actionMin.X, height)))
                {
                    action();
                    toast = default;
                    ImGui.PopID();
                    y -= height + gap;
                    continue;
                }

                var actionHovered = ImGui.IsItemHovered();
                ImGui.PopID();
                SafeText.Draw(drawList, new Vector2(actionMin.X + Px(Style.SpaceUnit * 3f), textY), Style.AccentText, label);
                if (actionHovered)
                {
                    drawList.AddLine(new Vector2(actionMin.X + Px(Style.SpaceUnit * 3f), textY + lineHeight), new Vector2(actionMin.X + Px(Style.SpaceUnit * 3f) + labelSize.X, textY + lineHeight), Style.AccentText, Px(Style.LineWidth));
                }

                textRight = actionMin.X;
            }

            drawList.PushClipRect(min, new Vector2(textRight, max.Y), true);
            SafeText.Draw(drawList, new Vector2(iconMin.X + icon + Px(Style.SpaceUnit * 2.5f), textY), Style.Text, toast.Text);
            drawList.PopClipRect();

            // The remaining time as a bar along the bottom edge, so it can be read without the text;
            // for a progress toast the work done instead, thicker.
            var left = toast.HasProgress ? toast.Progress : 1f - (toast.Elapsed / toast.Seconds);
            if (toast.HasProgress)
            {
                var track = max.Y - Px(Style.LineWidth) - Px(4f);
                drawList.AddRectFilled(new Vector2(min.X + Px(Style.SpaceUnit * 2f), track), new Vector2(max.X - Px(Style.SpaceUnit * 2f), track + Px(3f)), Style.Field);
                drawList.AddRectFilled(new Vector2(min.X + Px(Style.SpaceUnit * 2f), track), new Vector2(min.X + Px(Style.SpaceUnit * 2f) + ((width - Px(Style.SpaceUnit * 4f)) * left), track + Px(3f)), edge);
                y -= height + gap;
                continue;
            }

            var barY = max.Y - Px(Style.LineWidth) - Px(2f);
            drawList.AddRectFilled(new Vector2(min.X + Px(Style.SpaceUnit * 2f), barY), new Vector2(min.X + Px(Style.SpaceUnit * 2f) + ((width - Px(Style.SpaceUnit * 4f)) * left), barY + Px(2f)), edge);
            y -= height + gap;
        }

        ImGui.EndChild();
    }

    /// <summary>The drawer: the content dimmed, a panel sliding in from the right.</summary>
    private void DrawDrawer(ArsenalWindow window, Vector2 contentMin, Vector2 contentMax)
    {
        var target = window.DrawerOpen ? 1f : 0f;
        if (window.DrawerShown != target)
        {
            if (window.DrawerChange < 0)
            {
                window.DrawerChange = Now;
            }

            var from = 1f - target;
            var t = ReducedMotion ? 1f : Easing.Progress(Now, window.DrawerChange, MathF.Max(0.18f, Style.TransitionSeconds * 1.4f), EasingKind.OutCubic);
            window.DrawerShown = Lerp(from, target, t);
            if (t >= 1f)
            {
                window.DrawerShown = target;
                window.DrawerChange = -1;
            }
        }

        window.ForgetDrawer();
        if (window.DrawerShown <= 0f || window.Drawer is not { } draw)
        {
            return;
        }

        var shown = window.DrawerShown;
        var size = contentMax - contentMin;

        // The scrim: dims the content and closes the drawer on a click.
        ImGui.SetCursorScreenPos(contentMin);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, PackedColor.Fade(0xFF000000u, 0.45f * shown));
        ImGui.BeginChild("##scrim", size, false, OverlayFlags);
        ImGui.PopStyleColor();
        if (ImGui.InvisibleButton("##scrim-close", size) || ImGui.IsKeyPressed(ImGuiKey.Escape))
        {
            window.CloseDrawer();
        }

        ImGui.EndChild();

        var width = MathF.Min(Px(380f), size.X * 0.85f);
        var left = contentMax.X - (width * shown);
        var panelMin = new Vector2(left, contentMin.Y);
        ImGui.SetCursorScreenPos(panelMin);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Style.Popup);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.Gap * 1.25f)));
        ImGui.BeginChild("##drawer", new Vector2(width, size.Y), false, ImGuiWindowFlags.AlwaysUseWindowPadding);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        var inner = ImGui.GetWindowDrawList();
        inner.AddLine(new Vector2(left, contentMin.Y), new Vector2(left, contentMax.Y), Style.Edge, Px(Style.LineWidth));
        var headerStart = ImGui.GetCursorScreenPos();
        Heading(window.DrawerTitle);
        var button = Px(Style.ChipHeight) * 0.8f;
        var buttonMin = new Vector2(left + width - Px(Style.Gap * 1.25f) - button, headerStart.Y - Px(2f));
        if (TitleBarButton("##drawer-close", buttonMin, button, host.Texts.Close, out var hovered))
        {
            window.CloseDrawer();
        }

        var mark = button * 0.4f;
        Glyphs.Cross(inner, buttonMin + new Vector2((button - mark) * 0.5f), mark, hovered ? Style.Text : Style.TextMuted, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));
        ImGui.SetCursorScreenPos(new Vector2(headerStart.X, MathF.Max(ImGui.GetCursorScreenPos().Y, buttonMin.Y + button) + Px(Style.SpaceUnit * 3f)));
        ImGui.PushItemWidth(-1f);
        draw(this);
        ImGui.PopItemWidth();
        ImGui.EndChild();
    }

    /// <summary>
    /// The guided tour: everything outside the current target dimmed, the target outlined in the
    /// accent, and a card beside it with the step, back, next and skip.
    /// </summary>
    private void DrawTour(ArsenalWindow window, Vector2 windowMin, Vector2 windowMax)
    {
        if (window.Tour is not { } steps)
        {
            return;
        }

        if (window.TourIndex >= steps.Count)
        {
            window.Tour = null;
            return;
        }

        var step = steps[window.TourIndex];
        if (!window.TourTargets.TryGetValue(step.Target, out var target))
        {
            target = (windowMin + ((windowMax - windowMin) * 0.4f), windowMin + ((windowMax - windowMin) * 0.6f));
        }

        var pad = new Vector2(Px(6f));
        var a = Vector2.Max(windowMin, target.Min - pad);
        var b = Vector2.Min(windowMax, target.Max + pad);
        ImGui.SetCursorScreenPos(windowMin);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.BeginChild("##tour", windowMax - windowMin, false, OverlayFlags);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        // A click on the darkened window, anywhere but the card, ends the tour.
        if (ImGui.InvisibleButton("##tour-block", windowMax - windowMin))
        {
            window.Tour = null;
        }

        var drawList = ImGui.GetWindowDrawList();
        var dim = PackedColor.Fade(0xFF000000u, 0.55f);
        drawList.AddRectFilled(windowMin, new Vector2(windowMax.X, a.Y), dim);
        drawList.AddRectFilled(new Vector2(windowMin.X, b.Y), windowMax, dim);
        drawList.AddRectFilled(new Vector2(windowMin.X, a.Y), new Vector2(a.X, b.Y), dim);
        drawList.AddRectFilled(new Vector2(b.X, a.Y), new Vector2(windowMax.X, b.Y), dim);
        painter.Stroke(drawList, a, b, Style.Shape, CornersFor(Style.ChipCorner), 0f, Style.Accent.Fill, Px(2f));

        // The card: below the target where there is room, else above it.
        var cardWidth = MathF.Min(Px(340f), windowMax.X - windowMin.X - Px(32f));
        var cardX = Math.Clamp(a.X, windowMin.X + Px(16f), windowMax.X - cardWidth - Px(16f));
        var below = b.Y + Px(12f);
        // As tall as its content was last frame: the step's text and buttons always fit.
        var cardHeight = window.TourCardHeight > 0f ? window.TourCardHeight : Px(150f);
        var cardY = below + cardHeight < windowMax.Y ? below : MathF.Max(windowMin.Y + Px(8f), a.Y - cardHeight - Px(12f));
        ImGui.SetCursorScreenPos(new Vector2(cardX, cardY));
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 4f)));
        ImGui.BeginChild("##tour-card", new Vector2(cardWidth, cardHeight), false, ImGuiWindowFlags.AlwaysUseWindowPadding | OverlayFlags);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        var cardMin = ImGui.GetWindowPos();
        FloatingFrame(ImGui.GetWindowDrawList(), cardMin, cardMin + ImGui.GetWindowSize(), (a + b) * 0.5f);
        Caption(string.Format(CultureInfo.CurrentCulture, host.Texts.TourStep, window.TourIndex + 1, steps.Count));
        Heading(step.Title);
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
        Paragraph(step.Text);
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 2f)));
        var last = window.TourIndex == steps.Count - 1;
        if (window.TourIndex > 0 && Button(host.Texts.TourBack, ButtonKind.Tonal))
        {
            window.TourIndex--;
        }

        if (window.TourIndex > 0)
        {
            ImGui.SameLine();
        }

        if (Button(last ? host.Texts.TourDone : host.Texts.TourNext))
        {
            window.TourIndex++;
        }

        if (!last)
        {
            ImGui.SameLine();
            if (Button(host.Texts.TourSkip, ButtonKind.Text) || ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                window.Tour = null;
            }
        }

        window.TourCardHeight = ImGui.GetCursorPosY() + Px(Style.SpaceUnit * 4f) - ImGui.GetStyle().ItemSpacing.Y;

        ImGui.EndChild();
        ImGui.EndChild();
    }

    /// <summary>The bell in the title bar and its popover with the window's past toasts.</summary>
    private void NotificationBell(ArsenalWindow window, ImDrawListPtr drawList, Vector2 min, float size)
    {
        if (TitleBarButton("##bell", min, size, host.Texts.NotificationsOpen, out var hovered))
        {
            ImGui.OpenPopup("##notifications");
            window.UnreadNotifications = 0;
        }

        var unread = window.UnreadNotifications > 0;
        DrawIcon(drawList, FontAwesomeIcon.Bell, min + new Vector2(size * 0.5f), unread ? Style.HouseText : hovered ? Style.Text : Style.TextMuted);
        if (unread)
        {
            drawList.AddCircleFilled(new Vector2(min.X + (size * 0.82f), min.Y + (size * 0.2f)), Px(3.2f), Style.House.Fill);
        }

        ImGui.SetNextWindowPos(new Vector2(min.X + size, min.Y + size + Px(10f)), ImGuiCond.Always, new Vector2(1f, 0f));
        ImGui.SetNextWindowSizeConstraints(new Vector2(Px(320f), 0f), new Vector2(Px(320f), Px(420f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 3f)));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        var bellOpen = ImGui.BeginPopup("##notifications");
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
        if (bellOpen)
        {
            ScaleText();
            FloatingFrame(ImGui.GetWindowDrawList(), ImGui.GetWindowPos(), ImGui.GetWindowPos() + ImGui.GetWindowSize(), min + new Vector2(size * 0.5f, size));
            Heading(host.Texts.NotificationsOpen);
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
            if (window.Notifications.Count == 0)
            {
                Caption(host.Texts.NotificationsEmpty);
            }

            foreach (var entry in window.Notifications)
            {
                var state = entry.Kind switch
                {
                    ToastKind.Success => BadgeState.Ok,
                    ToastKind.Warning => BadgeState.Wait,
                    ToastKind.Error => BadgeState.Danger,
                    _ => BadgeState.Neutral,
                };
                ListItem(entry.Text, entry.At.ToString("t", CultureInfo.CurrentCulture), state switch
                {
                    BadgeState.Ok => FontAwesomeIcon.Check,
                    BadgeState.Wait => FontAwesomeIcon.Clock,
                    BadgeState.Danger => FontAwesomeIcon.ExclamationTriangle,
                    _ => FontAwesomeIcon.InfoCircle,
                });
            }

            if (window.Notifications.Count > 0)
            {
                ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
                if (Button(host.Texts.NotificationsClear, ButtonKind.Text))
                {
                    window.ClearNotifications();
                }
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
    }
}
