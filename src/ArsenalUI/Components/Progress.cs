using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A progress bar spanning the available width, with an optional label and the share in
    /// figures above it, so the amount is never told by length alone.
    /// </summary>
    /// <param name="fraction">Done, from 0 to 1.</param>
    /// <param name="label">A caption above the bar, or null.</param>
    /// <param name="segments">Splits the bar into this many blocks, for counts such as 7 of 12; 0 for a continuous bar.</param>
    public void ProgressMeter(float fraction, string? label = null, int segments = 0)
    {
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        fraction = Math.Clamp(float.IsNaN(fraction) ? 0f : fraction, 0f, 1f);
        var min = ImGui.GetCursorScreenPos();
        var width = MathF.Max(Px(40f), ImGui.CalcItemWidth());
        var drawList = ImGui.GetWindowDrawList();

        using (Font(FontRole.Numeric))
        {
            Span<char> text = stackalloc char[16];
            if (fraction.TryFormat(text, out var written, "P0", System.Globalization.CultureInfo.CurrentCulture))
            {
                var share = text[..written];
                var size = ImGui.CalcTextSize(share);
                drawList.AddText(new Vector2(min.X + width - size.X, min.Y), Style.AccentText, share);
            }

            if (label is not null)
            {
                drawList.AddText(min, Style.TextMuted, label);
            }

            ImGui.Dummy(new Vector2(width, ImGui.GetTextLineHeight() + Px(Style.SpaceUnit)));
        }

        var barMin = ImGui.GetCursorScreenPos();
        var height = Px(8f);
        var barMax = barMin + new Vector2(width, height);
        if (segments <= 0)
        {
            drawList.AddRectFilled(barMin, barMax, Style.Field);
            var end = barMin.X + (width * fraction);
            drawList.AddRectFilled(barMin, new Vector2(end, barMax.Y), Style.Accent.Fill);
            if (fraction > 0f && fraction < 1f)
            {
                // The tip: a light edge where the fill ends.
                drawList.AddRectFilled(new Vector2(end - Px(2f), barMin.Y), new Vector2(end, barMax.Y), Style.AccentText);
            }
        }
        else
        {
            var gap = Px(2f);
            var block = (width - (gap * (segments - 1))) / segments;
            var filled = (int)MathF.Round(fraction * segments);
            for (var i = 0; i < segments; i++)
            {
                var x = barMin.X + ((block + gap) * i);
                drawList.AddRectFilled(new Vector2(x, barMin.Y), new Vector2(x + block, barMax.Y), i < filled ? Style.Accent.Fill : Style.Field);
            }
        }

        ImGui.Dummy(new Vector2(width, height));

        // Air under the bar, so the list or text below does not touch it.
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceTight)));
    }

    /// <summary>
    /// A bar with its value on the same line at its right, for a row of progress that should stay
    /// one line high. The value column is as wide as <paramref name="widest"/>, so the bar does not
    /// jump as the value grows.
    /// </summary>
    /// <param name="fraction">Done, from 0 to 1.</param>
    /// <param name="value">The value shown, or null for the share in percent.</param>
    /// <param name="widest">The widest value the bar will show, for example "100 %" or "40/40"; null for the share at 100 %.</param>
    public void ProgressBar(float fraction, string? value = null, string? widest = null)
    {
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        fraction = Math.Clamp(float.IsNaN(fraction) ? 0f : fraction, 0f, 1f);
        var drawList = ImGui.GetWindowDrawList();
        var width = MathF.Max(Px(60f), ImGui.CalcItemWidth());
        using var figures = Font(FontRole.Numeric);
        Span<char> share = stackalloc char[16];
        Span<char> full = stackalloc char[16];
        scoped ReadOnlySpan<char> shown = value;
        if (value is null && fraction.TryFormat(share, out var written, "P0", System.Globalization.CultureInfo.CurrentCulture))
        {
            shown = share[..written];
        }

        scoped ReadOnlySpan<char> reserve = widest;
        if (widest is null && 1f.TryFormat(full, out var fullWritten, "P0", System.Globalization.CultureInfo.CurrentCulture))
        {
            reserve = full[..fullWritten];
        }

        // As tall as the row's controls, bar and value on its centre line, so a bar in a toolbar or
        // next to a switch sits on the same line as they do.
        ImGui.AlignTextToFramePadding();
        var lineHeight = MathF.Max(ControlHeight, ImGui.GetTextLineHeight());
        var textHeight = ImGui.GetTextLineHeight();
        var column = MathF.Max(ImGui.CalcTextSize(reserve).X, ImGui.CalcTextSize(shown).X);
        var gap = Px(Style.SpaceUnit * 3f);
        var min = ImGui.GetCursorScreenPos();
        var barWidth = MathF.Max(Px(20f), width - column - gap);
        var barHeight = Px(8f);
        var barMin = min + new Vector2(0f, (lineHeight - barHeight) * 0.5f);
        var barMax = barMin + new Vector2(barWidth, barHeight);
        drawList.AddRectFilled(barMin, barMax, Style.Field);
        drawList.AddRectFilled(barMin, new Vector2(barMin.X + (barWidth * fraction), barMax.Y), Style.Accent.Fill);
        var textWidth = ImGui.CalcTextSize(shown).X;
        drawList.AddText(new Vector2(min.X + width - textWidth, min.Y + ((lineHeight - textHeight) * 0.5f)), Style.AccentText, shown);
        ImGui.Dummy(new Vector2(width, lineHeight));
    }

    /// <summary>
    /// A number that stands as a value, such as "6/11", "x3" or "55 %", in the theme's figure face
    /// with digits of equal width, so values in a column line up. A number inside a sentence stays
    /// in the body text.
    /// </summary>
    /// <param name="text">The value.</param>
    /// <param name="color">Its colour, or null for the body text colour.</param>
    public void Value(string text, uint? color = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        using var figures = Font(FontRole.Numeric);
        InlineText(text, color ?? Style.Text);
    }

    /// <summary>A ring that fills clockwise) from the top, with the share or a short text in its middle.</summary>
    /// <param name="fraction">Done, from 0 to 1.</param>
    /// <param name="diameter">The ring's size in unscaled pixels.</param>
    /// <param name="center">Text in the middle, for example "7/12"; null shows the share in percent.</param>
    public void ProgressRing(float fraction, float diameter = 64f, string? center = null)
    {
        ThrowIfClosed();
        fraction = Math.Clamp(float.IsNaN(fraction) ? 0f : fraction, 0f, 1f);
        var size = Px(diameter);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));

        var drawList = ImGui.GetWindowDrawList();
        var thickness = MathF.Max(Px(4f), size * 0.09f);
        var mid = min + new Vector2(size * 0.5f);
        var radius = (size - thickness) * 0.5f;
        drawList.AddCircle(mid, radius, Style.Field, 48, thickness);
        if (fraction > 0f)
        {
            var start = -MathF.PI / 2f;
            drawList.PathClear();
            drawList.PathArcTo(mid, radius, start, start + (MathF.Tau * fraction), Math.Max(8, (int)(48 * fraction)));
            drawList.PathStroke(Style.Accent.Fill, ImDrawFlags.None, thickness);
        }

        Span<char> text = stackalloc char[16];
        scoped ReadOnlySpan<char> shown = center;
        if (center is null && fraction.TryFormat(text, out var written, "P0", System.Globalization.CultureInfo.CurrentCulture))
        {
            shown = text[..written];
        }

        using (Font(center is null && size >= Px(56f) ? FontRole.Numeric : size >= Px(56f) ? FontRole.Heading : FontRole.Small))
        {
            var textSize = ImGui.CalcTextSize(shown);
            drawList.AddText(mid - (textSize * 0.5f), Style.Title, shown);
        }
    }
}
