using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>What a link leads to, which picks its icon: a link never stands without one.</summary>
public enum LinkKind
{
    /// <summary>A page outside the game, such as a website or Discord: an arrow out of a box.</summary>
    External,

    /// <summary>Help about the thing beside it: a question mark.</summary>
    Help,

    /// <summary>Another place in the plugin: an arrow to the right.</summary>
    Internal,
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A link: an icon, the text in the link colour, an underline that grows on hover and the hand
    /// cursor. Returns true on the frame it is clicked. Every link of every plugin has the same
    /// colour and always an icon, so a link reads as one before it is read.
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="kind">What it leads to, which picks the icon.</param>
    /// <param name="tooltip">Shown on hover, for example the address; null for none.</param>
    public bool Link(string label, LinkKind kind = LinkKind.External, string? tooltip = null) =>
        Link(label, kind switch
        {
            LinkKind.Help => FontAwesomeIcon.QuestionCircle,
            LinkKind.Internal => FontAwesomeIcon.ArrowRight,
            _ => FontAwesomeIcon.ExternalLinkAlt,
        }, tooltip);

    /// <summary>A link with an icon of the plugin's choice, otherwise as <see cref="Link(string, LinkKind, string?)"/>.</summary>
    public bool Link(string label, FontAwesomeIcon icon, string? tooltip = null)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }

        var text = Label.Visible(label);
        var textSize = SafeText.Size(text);
        var iconSize = textSize.Y * 0.8f;
        var gap = Px(Style.SpaceUnit * 1.5f);
        var room = AvailableWidth() - iconSize - gap;
        CellItemNeeds(iconSize + gap + textSize.X);
        if (textSize.X > room && room > Px(40f))
        {
            return WrappedLink(label, text, icon, tooltip, iconSize, gap, room);
        }

        // As tall as the row's controls, the icon and text on its centre line, so a link before or
        // after a button or a switch sits on the same line as they do.
        var size = new Vector2(iconSize + gap + textSize.X, MathF.Max(ControlHeight, textSize.Y));
        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(label, size);
        CellItemDrawn();
        min.Y += (size.Y - textSize.Y) * 0.5f;
        var hovered = ImGui.IsItemHovered();
        var hover = Animate(ImGui.GetID(label), hovered);
        var drawList = ImGui.GetWindowDrawList();
        var ink = LinkInk;
        DrawIconSized(drawList, icon, min + new Vector2(iconSize * 0.5f, textSize.Y * 0.5f), ink, iconSize);
        var textMin = min + new Vector2(iconSize + gap, 0f);
        SafeText.Draw(drawList, textMin, ink, text);
        if (hover > 0f)
        {
            // The underline grows from the middle, as on a text button (UI-03: hover is not colour alone).
            var y = textMin.Y + textSize.Y + Px(1f);
            var half = textSize.X * 0.5f * hover;
            var mid = textMin.X + (textSize.X * 0.5f);
            drawList.AddLine(new Vector2(mid - half, y), new Vector2(mid + half, y), ink, Px(Style.LineWidth));
        }

        if (hovered && tooltip is not null)
        {
            ShowTooltip(tooltip);
        }

        return clicked;
    }

    /// <summary>
    /// A link wider than the room left on its line: wrapped like the library's other text (at spaces
    /// and after hyphens, never at a no-break space), the lines after the first under the label's
    /// first letter, the icon once at the middle of all lines, one hover and click area over all lines.
    /// </summary>
    private bool WrappedLink(string label, ReadOnlySpan<char> text, FontAwesomeIcon icon, string? tooltip, float iconSize, float gap, float room)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var widest = 0f;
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

            widest = MathF.Max(widest, SafeText.Size(line).X);
            lines++;
        }

        var size = new Vector2(iconSize + gap + widest, lines * lineHeight);
        CentreOnLine(size.Y);
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(label, size);
        CellItemDrawn();
        var hovered = ImGui.IsItemHovered();
        var hover = Animate(ImGui.GetID(label), hovered);
        var drawList = ImGui.GetWindowDrawList();
        var ink = LinkInk;
        DrawIconSized(drawList, icon, min + new Vector2(iconSize * 0.5f, size.Y * 0.5f), ink, iconSize);
        rest = text;
        for (var i = 0; i < lines; i++)
        {
            var line = NextWrapLine(ref rest, room, i > 0, out var word);
            if (word)
            {
                Ellipsize(line, room, buffer, out line);
            }

            var at = min + new Vector2(iconSize + gap, i * lineHeight);
            SafeText.Draw(drawList, at, ink, line);
            if (hover > 0f)
            {
                var width = SafeText.Size(line).X;
                var y = at.Y + lineHeight + Px(1f) - Px(2f);
                var half = width * 0.5f * hover;
                var mid = at.X + (width * 0.5f);
                drawList.AddLine(new Vector2(mid - half, y), new Vector2(mid + half, y), ink, Px(Style.LineWidth));
            }
        }

        if (hovered && tooltip is not null)
        {
            ShowTooltip(tooltip);
        }

        return clicked;
    }

    /// <summary>The one colour of every link and text button.</summary>
    internal uint LinkInk => Style.AccentText;

    /// <summary>Draws an icon of the icon font scaled to <paramref name="size"/> pixels, centred on <paramref name="center"/>.</summary>
    private void DrawIconSized(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, uint color, float size)
    {
        using var font = new FontScope(host.Fonts.Icons);
        Span<char> glyph = stackalloc char[1];
        glyph[0] = (char)(int)icon;
        var natural = SafeText.Size(glyph);
        var scale = natural.Y > 0f ? size / natural.Y : 1f;
        var fontSize = ImGui.GetFontSize() * scale;
        var drawn = natural * scale;
        SafeText.Draw(drawList, ImGui.GetFont(), fontSize, center - (drawn * 0.5f), color, glyph);
    }
}
