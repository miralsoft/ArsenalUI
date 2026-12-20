using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>What a row of a list shows and does, for <see cref="ArFrame.ListItem(ListEntry)"/>; a struct, so a row drawn every frame allocates nothing.</summary>
/// <param name="Title">The title; anything after "##" is identifier only, and the whole string is the row's id.</param>
public readonly record struct ListEntry(string Title)
{
    /// <summary>A line beneath the title, in the small size, or null.</summary>
    public string? Subtitle { get; init; }

    /// <summary>An icon from Dalamud's FontAwesome set, or null.</summary>
    public FontAwesomeIcon? Icon { get; init; }

    /// <summary>A game icon id, drawn instead of <see cref="Icon"/>, or null.</summary>
    public uint? GameIcon { get; init; }

    /// <summary>The size of a game icon in unscaled pixels; the text block is centred on it.</summary>
    public float GameIconSize { get; init; } = 40f;

    /// <summary>A short value on the right, in the figure face, or null.</summary>
    public string? Trailing { get; init; }

    /// <summary>A count shown as a small badge on the right, or null.</summary>
    public int? Count { get; init; }

    /// <summary>Whether the row is the selected one: a fill and the accent bar on its left.</summary>
    public bool Selected { get; init; }

    /// <summary>
    /// Whether clicking the row does something. A row that acts shows the hand cursor and lights up
    /// on hover; one that does not reacts to nothing.
    /// </summary>
    public bool Clickable { get; init; } = true;

    /// <summary>Whether the row opens something, a page or a detail: a chevron on the right says so.</summary>
    public bool Opens { get; init; }
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A row of a list: an icon or game icon, a title and a line beneath that wrap at the row's
    /// width, a value and a count on the right, and a chevron when it opens something. The whole
    /// row is one item, so <c>ImGui.IsItemHovered</c> and a context menu after it refer to the row.
    /// </summary>
    /// <returns>True on the frame the row is clicked; never for a row that is not clickable.</returns>
    public bool ListItem(ListEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry.Title);
        ThrowIfClosed();
        var title = Label.Visible(entry.Title);
        var width = AvailableWidth();
        var pad = Px(Style.SpaceUnit * 3f);
        var gap = Px(Style.SpaceUnit * 3f);
        var lineHeight = ImGui.GetTextLineHeight();

        // The lead: a game icon at its size, or a FontAwesome icon at the line height.
        var lead = entry.GameIcon is not null ? Px(entry.GameIconSize) : entry.Icon is not null ? lineHeight : 0f;

        // The right side: value, count and chevron, measured before the text so the text wraps short of them.
        Vector2 trailingSize = default;
        if (entry.Trailing is not null)
        {
            trailingSize = FiguresSize(entry.Trailing);
        }

        Span<char> digits = stackalloc char[12];
        var countLength = 0;
        Vector2 countSize = default;
        if (entry.Count is { } count && count.TryFormat(digits, out countLength, provider: System.Globalization.CultureInfo.CurrentCulture))
        {
            using var small = Font(FontRole.Small);
            countSize = ImGui.CalcTextSize(digits[..countLength]) + new Vector2(Px(Style.SpaceUnit * 3f), Px(Style.SpaceUnit));
        }

        var chevron = entry.Opens ? lineHeight * 0.8f : 0f;
        var right = (trailingSize.X > 0f ? trailingSize.X + gap : 0f) + (countSize.X > 0f ? countSize.X + gap : 0f) + (chevron > 0f ? chevron + gap : 0f);
        var textX = pad + (lead > 0f ? lead + gap : 0f);
        // The right side stays within reach of the text: on a wide page it stands a readable line
        // after the text's start instead of at the far edge, where a chevron gets lost.
        var reach = MathF.Min(width, textX + ReadableLine + right + pad);
        var wrap = MathF.Max(Px(40f), reach - textX - right - pad);

        var titleSize = WrappedSize(title, wrap);
        Vector2 subtitleSize = default;
        if (entry.Subtitle is not null)
        {
            using var small = Font(FontRole.Small);
            subtitleSize = WrappedSize(entry.Subtitle, wrap);
        }

        var block = titleSize.Y + subtitleSize.Y;
        var height = MathF.Max(block, entry.GameIcon is not null ? lead : 0f) + (Px(Style.SpaceUnit * 2f) * 2f);
        var min = ImGui.GetCursorScreenPos();
        var max = min + new Vector2(width, height);

        bool clicked;
        bool hovered;
        if (entry.Clickable)
        {
            clicked = Clickable(entry.Title, new Vector2(width, height));
            hovered = ImGui.IsItemHovered();
        }
        else
        {
            ImGui.Dummy(new Vector2(width, height));
            clicked = false;
            hovered = false;
        }

        var lit = Animate(ImGui.GetID(entry.Title), hovered || entry.Selected);
        var drawList = ImGui.GetWindowDrawList();
        if (lit > 0f)
        {
            painter.Fill(drawList, min, max, Style.Shape, CornersFor(Style.ChipCorner), 0f, PackedColor.Fade(entry.Selected ? Style.AccentSoft : RowHover, lit));
        }

        if (entry.Selected)
        {
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), new Vector2(min.X + Px(3f), max.Y - (height * 0.2f)), Style.Accent.Fill);
        }

        var middle = min.Y + (height * 0.5f);
        var x = min.X + pad;
        if (entry.GameIcon is { } gameIcon)
        {
            // Drawn into the draw list, not as an item: the row stays the last item.
            var iconMin = new Vector2(x, middle - (lead * 0.5f));
            if (TryGameIcon(gameIcon, true, out var handle))
            {
                drawList.AddImage(handle, iconMin, iconMin + new Vector2(lead));
            }
            else
            {
                painter.Stroke(drawList, iconMin, iconMin + new Vector2(lead), Style.Shape, CornersFor(Style.BadgeCorner), Px(0.5f), Style.Edge, Px(1f));
            }
        }
        else if (entry.Icon is { } icon)
        {
            DrawIcon(drawList, icon, new Vector2(x + (lead * 0.5f), middle), entry.Selected ? Style.AccentText : Style.TextMuted);
        }

        // The text block centred on the row, and so on a large icon.
        var top = middle - (block * 0.5f);
        DrawWrapped(drawList, new Vector2(min.X + textX, top), entry.Selected ? Style.AccentText : Style.Text, title, wrap);
        if (entry.Subtitle is not null)
        {
            using var small = Font(FontRole.Small);
            DrawWrapped(drawList, new Vector2(min.X + textX, top + titleSize.Y), Style.TextMuted, entry.Subtitle, wrap);
        }

        var edge = min.X + reach - pad;
        if (chevron > 0f)
        {
            // At the row's right end, where the lit area ends; larger than a text mark and stronger
            // on hover, moving a little towards where it leads. Trailing text and the count stay
            // within reach of the text.
            var rowEnd = min.X + width - pad;
            var c = new Vector2(rowEnd - (chevron * 0.5f) + (lit * Px(2f)), middle);
            var w = chevron * 0.4f;
            var ink = hovered ? Style.AccentText : Style.TextSecondary;
            var stroke = MathF.Max(1f, Px(Style.LineWidth) * (hovered ? 2.2f : 1.7f));
            drawList.AddLine(c + new Vector2(-w * 0.5f, -w), c + new Vector2(w * 0.5f, 0f), ink, stroke);
            drawList.AddLine(c + new Vector2(w * 0.5f, 0f), c + new Vector2(-w * 0.5f, w), ink, stroke);
            edge = MathF.Min(edge, rowEnd - chevron - gap);
        }

        if (countSize.X > 0f)
        {
            using var small = Font(FontRole.Small);
            var badgeMin = new Vector2(edge - countSize.X, middle - (countSize.Y * 0.5f));
            painter.Fill(drawList, badgeMin, badgeMin + countSize, Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Field);
            var text = digits[..countLength];
            var textSize = ImGui.CalcTextSize(text);
            drawList.AddText(badgeMin + ((countSize - textSize) * 0.5f), Style.TextSecondary, text);
            edge -= countSize.X + gap;
        }

        if (entry.Trailing is not null)
        {
            DrawFigures(drawList, new Vector2(edge - trailingSize.X, middle - (trailingSize.Y * 0.5f)), Style.TextSecondary, entry.Trailing);
        }

        return clicked;
    }
}
