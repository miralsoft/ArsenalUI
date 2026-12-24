using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const int MaxStackText = 256;

    /// <summary>
    /// Gives the window just begun, a popup, tooltip, menu or dialog, the text scale the plugin's
    /// windows have: ImGui keeps the scale per window, so a popup would otherwise fall back to 1.
    /// </summary>
    internal void ScaleText() => ImGui.SetWindowFontScale(host.TextScale);

    /// <summary>Pushes the font of a type role until the returned scope is disposed.</summary>
    /// <example><code>using (ar.Font(FontRole.Small)) { SafeText.Unformatted("caption"); }</code></example>
    public FontScope Font(FontRole role)
    {
        ThrowIfClosed();
        return new FontScope(host.Fonts.For(role));
    }

    /// <summary>A page heading at the top of a view, in the display size, with an optional line below it in muted text.</summary>
    public void Display(string text, string? subtitle = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();

        using (Font(FontRole.Display))
        {
            Styled(Label.Visible(text), Style.Title, Style.DisplayUpper);
        }

        if (subtitle is not null)
        {
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 0.5f)));
            Paragraph(subtitle, Style.TextMuted);
        }

        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 3f)));
    }

    /// <summary>
    /// Vertical space from the theme's spacing scale. Components already keep this spacing
    /// themselves; use it where a plugin's own layout needs a step of the same scale.
    /// </summary>
    /// <param name="size">The step: tight, normal or section.</param>
    public void Space(Spacing size = Spacing.Item)
    {
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        var step = size switch
        {
            Spacing.Tight => Style.SpaceTight,
            Spacing.Section => Style.SpaceSection,
            _ => Style.SpaceItem,
        };

        // ImGui adds the item spacing before and after the space, so only the rest is drawn.
        var rest = Px(step) - (ImGui.GetStyle().ItemSpacing.Y * 2f);
        if (rest > 0f)
        {
            ImGui.Dummy(new Vector2(0f, rest));
        }
    }

    /// <summary>
    /// The longest line running text should have, about eighty characters: a paragraph across a
    /// wide window is hard to follow from the end of one line to the start of the next.
    /// </summary>
    internal static float ReadableLine => ImGui.GetFontSize() * 40f;

    /// <summary>The wrap position for running text from the cursor: the available width, at most a readable line.</summary>
    internal float ReadableWrap() => ImGui.GetCursorPosX() + MathF.Min(AvailableWidth(), ReadableLine);

    /// <summary>Whether the next thing drawn opens its window, card, table cell, setting row or flow block.</summary>
    private bool AtTop()
    {
        var y = ImGui.GetCursorScreenPos().Y;
        if (settingOpen || MathF.Abs(y - flowBlockTop) < 1f || (InTableCell && MathF.Abs(y - tableContentTop) < 1f))
        {
            return true;
        }

        var top = CardLimits(WindowId(), 0)
            ? cards[cardDepth - 1].Min.Y + Px(Style.CardPadding)
            : ImGui.GetWindowPos().Y + ImGui.GetCursorStartPos().Y - ImGui.GetScrollY();
        return y <= top + Px(2f);
    }

    /// <summary>The section step before a heading, unless the heading opens its window or card.</summary>
    private void SpaceBeforeSection()
    {
        if (!AtTop())
        {
            Space(Spacing.Section);
        }
    }

    /// <summary>Vertical space of the theme's gap, between cards and sections.</summary>
    public void Gap()
    {
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        ImGui.Dummy(new Vector2(0f, Px(Style.Gap)));
    }

    /// <summary>
    /// Plain text on a row with controls: centred on the row's controls whether it comes before or
    /// after them, where <c>ImGui.TextUnformatted</c> would sit at the top of the row.
    /// </summary>
    /// <param name="text">The text; anything after "##" is not shown.</param>
    /// <param name="color">Its colour, or null for the body text colour.</param>
    public void RowText(string text, uint? color = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        // As tall as the row's controls with the text on their centre line, before or after them.
        var shown = Label.Visible(text);
        var size = SafeText.Size(shown);
        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();
        var height = MathF.Max(ControlHeight, size.Y);
        ImGui.Dummy(new Vector2(size.X, height));
        SafeText.Draw(ImGui.GetWindowDrawList(), min + new Vector2(0f, (height - size.Y) * 0.5f), color ?? Style.Text, shown);
    }

    /// <summary>
    /// One line of text drawn into the draw list and held by a dummy, centred on the item before it
    /// on the line: ImGui's text item would add the row's frame padding on top of that centring.
    /// </summary>
    private static void InlineText(ReadOnlySpan<char> text, uint color)
    {
        var size = SafeText.Size(text);
        CentreOnLine(size.Y);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        SafeText.Draw(ImGui.GetWindowDrawList(), min, color, text);
    }

    /// <summary>A small muted line, for captions and the labels above fields.</summary>
    public void Caption(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        using (Font(FontRole.Small))
        {
            var shown = Label.Visible(text);
            var size = SafeText.Size(shown);
            if (size.X > AvailableWidth())
            {
                Styled(shown, Style.TextMuted, upper: false);
                return;
            }

            // On the centre of what stands beside it, also when the caption comes first.
            SafeText.Draw(ImGui.GetWindowDrawList(), ShortBox(size), Style.TextMuted, shown);
        }
    }

    /// <summary>Body text that wraps at the available width.</summary>
    public void Paragraph(string text, uint? color = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }

        // Drawn into the draw list and held by a dummy, so the block can be centred on a taller item
        // before it on the line, such as a game icon.
        var wrap = MathF.Max(Px(40f), MathF.Min(AvailableWidth(), ReadableLine));
        var size = WrappedSize(text, wrap);
        CentreOnLine(size.Y);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        DrawWrapped(ImGui.GetWindowDrawList(), min, color ?? Style.TextSecondary, text, wrap, text);
    }

    /// <summary>
    /// Draws one line in the current font and claims its space, wrapped where it would pass the
    /// right edge of its window, card or row; in capitals when asked, written
    /// into a stack buffer so nothing is allocated.
    /// </summary>
    private Vector2 Styled(ReadOnlySpan<char> text, uint color, bool upper)
    {
        Span<char> buffer = stackalloc char[Math.Min(text.Length, MaxStackText)];
        scoped ReadOnlySpan<char> shown = text;
        if (upper && text.Length <= MaxStackText)
        {
            text.ToUpperInvariant(buffer);
            shown = buffer;
        }

        var size = SafeText.Size(shown);
        var room = AvailableWidth();
        if (size.X > room && room > Px(40f))
        {
            // Wider than the window, card or row it stands in: wrapped at that edge, never past it.
            var wrapped = WrappedSize(shown, room);
            var at = ImGui.GetCursorScreenPos();
            ImGui.Dummy(wrapped);
            DrawWrapped(ImGui.GetWindowDrawList(), at, color, shown, room);
            return wrapped;
        }

        CentreOnLine(size.Y);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        SafeText.Draw(ImGui.GetWindowDrawList(), min, color, shown);
        return size;
    }
}

/// <summary>The steps of the theme's spacing scale.</summary>
public enum Spacing
{
    /// <summary>A heading and its content, a label and its control.</summary>
    Tight,

    /// <summary>Rows, controls and the lines of a block.</summary>
    Item,

    /// <summary>Before a section heading, around a button row, under a progress bar.</summary>
    Section,
}
