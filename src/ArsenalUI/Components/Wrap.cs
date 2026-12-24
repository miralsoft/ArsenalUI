using System.Numerics;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // A separator between parts of a line, dropped where a line breaks next to it.
    private const char Separator = '\u00B7';

    /// <summary>The size <paramref name="text"/> takes wrapped at <paramref name="room"/> by <see cref="DrawWrapped"/>.</summary>
    internal Vector2 WrappedSize(ReadOnlySpan<char> text, float room)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var width = 0f;
        var lines = 0;
        var rest = text;
        Span<char> buffer = stackalloc char[MaxStackText];
        while (lines == 0 || !rest.TrimStart(' ').IsEmpty)
        {
            var line = NextWrapLine(ref rest, room, lines > 0, out var word);
            if (word)
            {
                Ellipsize(line, room, buffer, out line);
            }

            width = MathF.Max(width, SafeText.Size(line).X);
            lines++;
        }

        return new Vector2(width, lines * lineHeight);
    }

    /// <summary>
    /// Draws <paramref name="text"/> wrapped at <paramref name="room"/>: broken at spaces and after
    /// hyphens, never inside a word while one of those allows a break; a single word wider than the
    /// line cut with "..." rather than broken into letters, the full text then shown on hover when
    /// <paramref name="full"/> is given; a separator " · " at a break dropped, so no line ends in it. A no-break space
    /// (U+00A0) never breaks, for "iLvl 780"; the library's fonts draw it as a space.
    /// Returns the size drawn.
    /// </summary>
    internal Vector2 DrawWrapped(ImDrawListPtr drawList, Vector2 at, uint color, ReadOnlySpan<char> text, float room, string? full = null)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var width = 0f;
        var lines = 0;
        var cut = false;
        var rest = text;
        Span<char> buffer = stackalloc char[MaxStackText];
        while (lines == 0 || !rest.TrimStart(' ').IsEmpty)
        {
            var line = NextWrapLine(ref rest, room, lines > 0, out var word);
            if (word)
            {
                cut |= Ellipsize(line, room, buffer, out line);
            }

            SafeText.Draw(drawList, new Vector2(at.X, at.Y + (lines * lineHeight)), color, line);
            width = MathF.Max(width, SafeText.Size(line).X);
            lines++;
        }

        var size = new Vector2(width, lines * lineHeight);
        if (cut && full is not null && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(at, at + size))
        {
            ShowTooltip(full);
        }

        return size;
    }

    /// <summary>
    /// The next line of <paramref name="rest"/> at <paramref name="room"/>, and <paramref name="rest"/>
    /// moved past it. <paramref name="word"/> is true when the line is one word wider than the room,
    /// for the caller to cut.
    /// </summary>
    private static ReadOnlySpan<char> NextWrapLine(ref ReadOnlySpan<char> rest, float room, bool continued, out bool word)
    {
        word = false;
        if (continued)
        {
            // A line after a break starts at its first word: no spaces, no separator left over.
            rest = rest.TrimStart(' ');
            if (!rest.IsEmpty && rest[0] == Separator)
            {
                rest = rest[1..].TrimStart(' ');
            }
        }

        var newline = rest.IndexOf('\n');
        var segment = newline >= 0 ? rest[..newline] : rest;
        if (SafeText.Size(segment).X <= room)
        {
            rest = newline >= 0 ? rest[(newline + 1)..] : [];
            return segment;
        }

        // The last space or hyphen within what fits: a space breaks before itself, a hyphen after.
        var fit = Math.Min(FitLength(segment, room), segment.Length - 1);
        var end = -1;
        var next = -1;
        for (var i = fit; i > 0; i--)
        {
            if (segment[i] == ' ')
            {
                end = i;
                next = i + 1;
                break;
            }

            if (segment[i - 1] == '-')
            {
                end = i;
                next = i;
                break;
            }
        }

        if (end > 0)
        {
            var line = segment[..end].TrimEnd(' ');
            if (!line.IsEmpty && line[^1] == Separator)
            {
                line = line[..^1].TrimEnd(' ');
            }

            rest = rest[next..];
            return line;
        }

        // One word wider than the line: the whole word, up to the next space or after the next hyphen.
        var stop = segment.IndexOfAny(' ', '-');
        var length = stop < 0 ? segment.Length : segment[stop] == '-' ? stop + 1 : stop;
        word = true;
        var whole = segment[..Math.Max(1, length)];
        rest = rest[whole.Length..];
        return whole;
    }
}
