using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Core.Motion;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// The fold between the full window and its compact bar: the window's size eases from one to
    /// the other while only its frame and title are drawn. Time-based, so it takes as long at 30
    /// frames per second as at 144 (UI-06); at once under reduced motion.
    /// </summary>
    private void DrawFold(ArsenalWindow window)
    {
        var current = ImGui.GetWindowSize();
        if (window.FoldStart < 0)
        {
            window.FoldStart = Now;
            window.FoldFrom = current;
        }

        var folding = window.Fold == FoldState.Folding;
        var target = folding ? CompactBarSize(window) : Vector2.Max(window.ExpandedSize, CompactBarSize(window));
        var duration = MathF.Max(0.22f, Style.TransitionSeconds * 1.6f);
        var t = ReducedMotion ? 1f : Easing.Progress(Now, window.FoldStart, duration, EasingKind.InOutSine);
        ImGui.SetWindowSize(Vector2.Lerp(window.FoldFrom, target, t));

        // Drawn at the size the window has this frame; the size set above applies from the next.
        var pos = ImGui.GetWindowPos();
        var max = pos + current;
        var drawList = ImGui.GetWindowDrawList();
        var line = Px(Style.LineWidth);
        var alpha = Math.Clamp(window.BgAlpha ?? 1f, 0f, 1f);
        var corners = WindowCorners();
        var barShare = folding ? t : 1f - t;
        var barHeight = Lerp(Px(Style.TitleBarHeight), CompactBarSize(window).Y, barShare);

        painter.Surface(drawList, pos, max, Style.Shape, corners, Faded(Style.Window, alpha), Style.Edge, line);
        var barMax = new Vector2(max.X, MathF.Min(max.Y, pos.Y + barHeight));
        painter.Fill(drawList, pos, barMax, Style.Shape, new Corners(corners.TopLeft, corners.TopRight, 0f, 0f), line, Faded(Style.TitleBar, alpha));

        var pad = Px(Style.SpaceUnit * 3.5f);
        var diamond = Px(10f);
        Glyphs.Diamond(drawList, new Vector2(pos.X + pad, pos.Y + ((barHeight - diamond) * 0.5f)), diamond, Style.House.Fill, filled: true, line);
        using (Font(FontRole.Heading))
        {
            var size = Measure(window.Title, Style.DisplayUpper);
            ImGui.SetCursorScreenPos(new Vector2(pos.X + pad + diamond + Px(Style.SpaceUnit * 2.5f), pos.Y + ((barHeight - size.Y) * 0.5f)));
            ImGui.PushClipRect(pos, max, true);
            Styled(window.Title, Style.Title, Style.DisplayUpper);
            ImGui.PopClipRect();
        }

        if (t >= 1f)
        {
            window.FinishFold();
        }
    }

    /// <summary>The size of the compact bar, measured the way <see cref="DrawCompact"/> lays it out.</summary>
    private Vector2 CompactBarSize(ArsenalWindow window)
    {
        var height = Px(Style.TitleBarHeight) * 0.8f;
        var pad = Px(Style.SpaceUnit * 3.5f);
        var button = height * 0.72f;
        var buttons = (window.AllowPinning ? 3 : 2) * (button + Px(Style.SpaceUnit));
        Vector2 titleSize;
        using (Font(FontRole.Heading))
        {
            titleSize = Measure(window.Title, Style.DisplayUpper);
        }

        return new Vector2(pad + Px(10f) + Px(Style.SpaceUnit * 2.5f) + titleSize.X + pad + buttons + (pad * 0.5f), height);
    }

    private static float Lerp(float a, float b, float t) => a + ((b - a) * t);
}
