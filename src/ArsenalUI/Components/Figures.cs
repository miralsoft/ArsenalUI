using System.Globalization;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A count as a value, "3 of 7" in English and "3 von 7" in German, with the numbers in the
    /// figure face and grouped as the interface language groups them, the word in the body face; on
    /// the centre line of the items beside it.
    /// </summary>
    /// <param name="have">How many there are.</param>
    /// <param name="need">How many are needed.</param>
    /// <param name="color">The colour, or null for the body text colour.</param>
    public void Value(int have, int need, uint? color = null)
    {
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        Span<char> text = stackalloc char[48];
        var written = FormatCount(have, need, text);
        InlineFigures(text[..written], color ?? Style.Text);
    }

    /// <summary>Writes "have of need" in the interface language; returns the characters written.</summary>
    internal int FormatCount(int have, int need, Span<char> into)
    {
        var culture = InterfaceCulture();
        have.TryFormat(into, out var written, "N0", culture);
        into[written++] = ' ';
        var word = host.Texts.ChecklistOf.AsSpan(0, Math.Min(host.Texts.ChecklistOf.Length, into.Length - written - 14));
        word.CopyTo(into[written..]);
        written += word.Length;
        into[written++] = ' ';
        need.TryFormat(into[written..], out var n, "N0", culture);
        return written + n;
    }

    /// <summary>The culture of the interface language, for grouping numbers as its readers do.</summary>
    internal CultureInfo InterfaceCulture()
    {
        try
        {
            // Cached by the runtime after the first call for a name.
            return CultureInfo.GetCultureInfo(host.Texts.Language);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    /// <summary>Text with figures held by a dummy, centred on the item before it on the line.</summary>
    internal void InlineFigures(ReadOnlySpan<char> text, uint color)
    {
        var size = FiguresSize(text);
        CentreOnLine(size.Y);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        DrawFigures(ImGui.GetWindowDrawList(), min, color, text);
    }

    /// <summary>
    /// The size of a value written with its numbers in the figure face and the words between them,
    /// such as "von" in "1 von 3", in the current face, so the words do not stand with the wide
    /// gaps of a monospaced face.
    /// </summary>
    internal Vector2 FiguresSize(ReadOnlySpan<char> text)
    {
        var size = Vector2.Zero;
        var start = 0;
        while (start < text.Length)
        {
            var figure = IsFigure(text, start);
            var end = RunEnd(text, start, figure);
            Vector2 part;
            if (figure)
            {
                using var font = Font(FontRole.Numeric);
                part = SafeText.Size(text[start..end]);
            }
            else
            {
                part = SafeText.Size(text[start..end]);
            }

            size = new Vector2(size.X + part.X, MathF.Max(size.Y, part.Y));
            start = end;
        }

        return size;
    }

    /// <summary>Draws a value as <see cref="FiguresSize"/> measures it, each run centred on the line.</summary>
    internal void DrawFigures(ImDrawListPtr drawList, Vector2 at, uint color, ReadOnlySpan<char> text)
    {
        var height = FiguresSize(text).Y;
        var x = at.X;
        var start = 0;
        while (start < text.Length)
        {
            var figure = IsFigure(text, start);
            var end = RunEnd(text, start, figure);
            if (figure)
            {
                using var font = Font(FontRole.Numeric);
                x += DrawRun(drawList, new Vector2(x, at.Y), height, color, text[start..end]);
            }
            else
            {
                x += DrawRun(drawList, new Vector2(x, at.Y), height, color, text[start..end]);
            }

            start = end;
        }
    }

    private static float DrawRun(ImDrawListPtr drawList, Vector2 at, float height, uint color, ReadOnlySpan<char> run)
    {
        var size = SafeText.Size(run);
        SafeText.Draw(drawList, new Vector2(at.X, at.Y + MathF.Round((height - size.Y) * 0.5f)), color, run);
        return size.X;
    }

    /// <summary>A digit, or a sign that belongs to a number: a separator, slash or percent beside a digit.</summary>
    private static bool IsFigure(ReadOnlySpan<char> text, int i)
    {
        var c = text[i];
        if (char.IsDigit(c))
        {
            return true;
        }

        if (c is '.' or ',' or ':' or '/' or '%' or '+' or '-' or '\u2212' or '\u00D7' or '\u202F' or '\u00A0')
        {
            return (i > 0 && char.IsDigit(text[i - 1])) || (i + 1 < text.Length && char.IsDigit(text[i + 1]));
        }

        return false;
    }

    private static int RunEnd(ReadOnlySpan<char> text, int start, bool figure)
    {
        var end = start + 1;
        while (end < text.Length && IsFigure(text, end) == figure)
        {
            end++;
        }

        return end;
    }
}
