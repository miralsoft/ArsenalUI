using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Core.Motion;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const string CloseContextText = "Close the side column";

    /// <summary>
    /// How wide the context column is this frame: its share eases towards open or closed, and it
    /// stays shut while the window is too narrow to give the content a usable width beside it.
    /// </summary>
    private float ContextWidthNow(ArsenalWindow window, float available)
    {
        if (!window.ContextColumn)
        {
            return 0f;
        }

        var target = window.ContextOpen ? 1f : 0f;
        if (window.ContextShown != target)
        {
            if (window.ContextChange < 0)
            {
                window.ContextChange = Now;
            }

            var duration = MathF.Max(0.18f, Style.TransitionSeconds * 1.4f);
            var t = ReducedMotion ? 1f : Easing.Progress(Now, window.ContextChange, duration, EasingKind.OutCubic);
            window.ContextShown = Lerp(window.ContextFrom, target, t);
            if (t >= 1f)
            {
                window.ContextShown = target;
                window.ContextFrom = target;
                window.ContextChange = -1;
            }
        }

        var width = Px(Style.ContextWidth);
        return available - width < Px(360f) ? 0f : width * window.ContextShown;
    }

    private void DrawContextColumn(ArsenalWindow window, Vector2 min, Vector2 max, float bottomRightCorner)
    {
        var drawList = ImGui.GetWindowDrawList();
        var line = Px(Style.LineWidth);
        var alpha = Math.Clamp(window.BgAlpha ?? 1f, 0f, 1f);
        painter.Fill(drawList, min, max + new Vector2(line, 0f), Style.Shape, new Corners(0f, 0f, bottomRightCorner, 0f), line, Faded(Style.Nav, alpha));
        drawList.AddLine(new Vector2(min.X, min.Y), new Vector2(min.X, max.Y), Style.Rule, line);

        var full = Px(Style.ContextWidth);
        ImGui.SetCursorScreenPos(min);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.Gap * 1.25f), Px(Style.Gap * 1.25f)));
        var open = ImGui.BeginChild("##context", Vector2.Max(max - min, Vector2.One), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoScrollbar);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor();
        if (open)
        {
            // Laid out at the full width while it slides, so its text does not rewrap every frame.
            ImGui.PushItemWidth(full - Px(Style.Gap * 2.5f));
            var headerStart = ImGui.GetCursorScreenPos();
            if (window.ContextTitle is { } title)
            {
                Heading(title);
            }

            var button = Px(Style.ChipHeight) * 0.8f;
            var buttonMin = new Vector2(headerStart.X + full - Px(Style.Gap * 2.5f) - button, headerStart.Y - Px(2f));
            if (TitleBarButton("##close-context", buttonMin, button, CloseContextText, out var hovered))
            {
                window.ContextOpen = false;
            }

            var mark = button * 0.4f;
            Glyphs.Cross(ImGui.GetWindowDrawList(), buttonMin + new Vector2((button - mark) * 0.5f), mark, hovered ? Style.Text : Style.TextMuted, MathF.Max(1f, line * 1.5f));
            ImGui.SetCursorScreenPos(new Vector2(headerStart.X, MathF.Max(ImGui.GetCursorScreenPos().Y, buttonMin.Y + button) + Px(Style.SpaceUnit * 3f)));

            window.DrawContext(this);
            ImGui.PopItemWidth();
        }

        ImGui.EndChild();
    }
}
