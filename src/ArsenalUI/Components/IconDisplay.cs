using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Game;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A job as a badge: its icon, its abbreviation or name, and optionally its level, on one line.
    /// Unknown ids show the id.
    /// </summary>
    /// <param name="jobId">The game's ClassJob id.</param>
    /// <param name="showName">Writes the name in the library's language instead of the abbreviation.</param>
    /// <param name="level">A level written after the name, or null.</param>
    public void JobBadge(uint jobId, bool showName = false, int? level = null)
    {
        ThrowIfClosed();
        var job = Jobs.Find(jobId);
        var text = job is null ? jobId.ToString(System.Globalization.CultureInfo.InvariantCulture) : showName ? job.Name(host.Texts.Language) : job.Abbreviation;
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(Style.SpaceUnit);
        var pad = Px(Style.SpaceUnit * 2f);
        var textSize = ImGui.CalcTextSize(text);
        Span<char> digits = stackalloc char[8];
        var levelWidth = 0f;
        var written = 0;
        if (level is { } l && l.TryFormat(digits, out written))
        {
            using var font = Font(FontRole.Numeric);
            levelWidth = ImGui.CalcTextSize(digits[..written]).X + (pad * 1.5f);
        }

        var height = icon + Px(Style.SpaceUnit);
        var size = new Vector2(Px(2f) + icon + pad + textSize.X + pad + levelWidth, height);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.BadgeCorner), Style.Card, Style.CardLine, Px(Style.LineWidth));
        var iconMin = min + new Vector2(Px(2f), (height - icon) * 0.5f);
        DrawGameIcon(drawList, job?.IconId, iconMin, icon, job?.Abbreviation);
        drawList.AddText(new Vector2(iconMin.X + icon + pad, min.Y + ((height - textSize.Y) * 0.5f)), Style.Text, text);
        if (written > 0)
        {
            using var font = Font(FontRole.Numeric);
            var levelText = digits[..written];
            var levelSize = ImGui.CalcTextSize(levelText);
            var levelMin = new Vector2(min.X + size.X - levelWidth + (pad * 0.5f), min.Y + Px(3f));
            painter.Fill(drawList, levelMin, new Vector2(min.X + size.X - Px(3f), min.Y + height - Px(3f)), Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), 0f, Style.AccentSoft);
            drawList.AddText(new Vector2(levelMin.X + ((min.X + size.X - Px(3f) - levelMin.X - levelSize.X) * 0.5f), min.Y + ((height - levelSize.Y) * 0.5f)), Style.AccentText, levelText);
        }

        if (ImGui.IsItemHovered() && job is not null && !showName)
        {
            ShowTooltip(job.Name(host.Texts.Language));
        }
    }

    /// <summary>
    /// A row of small job icons, for "which jobs can use this": at most <paramref name="max"/>, the
    /// rest as "+3". Names show on hover.
    /// </summary>
    /// <param name="jobIds">The jobs' ids.</param>
    /// <param name="size">The icon size in unscaled pixels.</param>
    /// <param name="max">How many icons at most; 0 for all.</param>
    public void JobIcons(ReadOnlySpan<uint> jobIds, float size = 24f, int max = 0)
    {
        ThrowIfClosed();
        var side = Px(size);
        var gap = Px(2f);
        var shown = max > 0 ? Math.Min(max, jobIds.Length) : jobIds.Length;
        var rest = jobIds.Length - shown;
        Span<char> more = stackalloc char[8];
        var moreWritten = 0;
        var moreWidth = 0f;
        if (rest > 0)
        {
            more[0] = '+';
            rest.TryFormat(more[1..], out moreWritten);
            moreWritten++;
            using var font = Font(FontRole.Small);
            moreWidth = ImGui.CalcTextSize(more[..moreWritten]).X + Px(Style.SpaceUnit * 2f);
        }

        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2((shown * (side + gap)) + moreWidth, side));
        var drawList = ImGui.GetWindowDrawList();
        for (var i = 0; i < shown; i++)
        {
            var job = Jobs.Find(jobIds[i]);
            var at = min + new Vector2(i * (side + gap), 0f);
            DrawGameIcon(drawList, job?.IconId, at, side, job?.Abbreviation);
            if (job is not null && ImGui.IsMouseHoveringRect(at, at + new Vector2(side)))
            {
                ShowTooltip(job.Name(host.Texts.Language));
            }
        }

        if (rest > 0)
        {
            using var font = Font(FontRole.Small);
            var textSize = ImGui.CalcTextSize(more[..moreWritten]);
            drawList.AddText(new Vector2(min.X + (shown * (side + gap)) + Px(Style.SpaceUnit), min.Y + ((side - textSize.Y) * 0.5f)), Style.TextMuted, more[..moreWritten]);
        }
    }

    /// <summary>
    /// A job with its level as a bar: icon, name, the bar and the figure, for an overview of a
    /// character's jobs.
    /// </summary>
    public void JobLevel(uint jobId, int level, int maxLevel = 100)
    {
        ThrowIfClosed();
        var job = Jobs.Find(jobId);
        var width = ImGui.CalcItemWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, icon));
        var drawList = ImGui.GetWindowDrawList();
        DrawGameIcon(drawList, job?.IconId, min, icon, job?.Abbreviation);
        var name = job?.Name(host.Texts.Language) ?? jobId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var x = min.X + icon + Px(Style.SpaceUnit * 3f);
        var nameWidth = MathF.Min(Px(150f), width * 0.35f);
        drawList.PushClipRect(new Vector2(x, min.Y), new Vector2(x + nameWidth, min.Y + icon), true);
        drawList.AddText(new Vector2(x, min.Y + ((icon - lineHeight) * 0.5f)), Style.Text, name);
        drawList.PopClipRect();
        x += nameWidth + Px(Style.SpaceUnit * 2f);

        Span<char> digits = stackalloc char[8];
        level.TryFormat(digits, out var written);
        float figureWidth;
        using (Font(FontRole.Numeric))
        {
            figureWidth = ImGui.CalcTextSize("000").X;
            var size = ImGui.CalcTextSize(digits[..written]);
            drawList.AddText(new Vector2(min.X + width - size.X, min.Y + ((icon - size.Y) * 0.5f)), level >= maxLevel ? Style.HouseText : Style.TextSecondary, digits[..written]);
        }

        var barMin = new Vector2(x, min.Y + (icon * 0.5f) - Px(3f));
        var barMax = new Vector2(min.X + width - figureWidth - Px(Style.SpaceUnit * 3f), min.Y + (icon * 0.5f) + Px(3f));
        drawList.AddRectFilled(barMin, barMax, Style.Field);
        var share = Math.Clamp(maxLevel > 0 ? (float)level / maxLevel : 0f, 0f, 1f);
        drawList.AddRectFilled(barMin, new Vector2(barMin.X + ((barMax.X - barMin.X) * share), barMax.Y), level >= maxLevel ? Style.House.Fill : Style.Accent.Fill);
    }

    /// <summary>
    /// An item on one line: its icon, its name, a high-quality mark and the quantity. For recipes,
    /// rewards, bait and the like.
    /// </summary>
    /// <param name="iconId">The item's icon id.</param>
    /// <param name="name">The item's name.</param>
    /// <param name="quantity">The quantity, written as "x3"; null for none.</param>
    /// <param name="highQuality">Draws the high-quality mark after the name.</param>
    public void ItemLabel(uint iconId, string name, int? quantity = null, bool highQuality = false)
    {
        ArgumentNullException.ThrowIfNull(name);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(Style.SpaceUnit * 1.5f);
        var nameSize = ImGui.CalcTextSize(name);
        var hq = highQuality ? lineHeight * 0.8f : 0f;
        Span<char> qty = stackalloc char[12];
        var written = 0;
        if (quantity is { } q)
        {
            qty[0] = 'x';
            q.TryFormat(qty[1..], out written);
            written++;
        }

        float qtyWidth = 0f;
        if (written > 0)
        {
            using var font = Font(FontRole.Numeric);
            qtyWidth = ImGui.CalcTextSize(qty[..written]).X + Px(Style.SpaceUnit * 2f);
        }

        var gap = Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(icon + gap + nameSize.X + (hq > 0 ? hq + Px(Style.SpaceUnit) : 0f) + qtyWidth, icon));
        var drawList = ImGui.GetWindowDrawList();
        DrawGameIcon(drawList, iconId, min, icon, null);
        var x = min.X + icon + gap;
        var textY = min.Y + ((icon - lineHeight) * 0.5f);
        drawList.AddText(new Vector2(x, textY), Style.Text, name);
        x += nameSize.X;
        if (hq > 0f)
        {
            // The high-quality mark: a small filled diamond in the house colour with a ring.
            x += Px(Style.SpaceUnit);
            var markMin = new Vector2(x, textY + ((lineHeight - hq) * 0.5f));
            Glyphs.Diamond(drawList, markMin, hq, Style.House.Fill, filled: false, Px(1.3f));
            Glyphs.Diamond(drawList, markMin + new Vector2(hq * 0.25f), hq * 0.5f, Style.House.Fill, filled: true, 1f);
            x += hq;
        }

        if (written > 0)
        {
            using var font = Font(FontRole.Numeric);
            drawList.AddText(new Vector2(x + Px(Style.SpaceUnit * 2f), min.Y + ((icon - ImGui.GetTextLineHeight()) * 0.5f)), Style.TextMuted, qty[..written]);
        }
    }

    /// <summary>An icon and a text on one line: a FontAwesome icon or, with <paramref name="gameIcon"/>, a game icon.</summary>
    public void IconLabel(string text, FontAwesomeIcon? icon = null, uint? gameIcon = null, uint? color = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        var lineHeight = ImGui.GetTextLineHeight();
        var side = gameIcon is null ? lineHeight : lineHeight + Px(Style.SpaceUnit);
        var textSize = ImGui.CalcTextSize(text);
        var gap = Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side + gap + textSize.X, side));
        var drawList = ImGui.GetWindowDrawList();
        if (gameIcon is { } id)
        {
            DrawGameIcon(drawList, id, min, side, null);
        }
        else if (icon is { } fa)
        {
            DrawIcon(drawList, fa, min + new Vector2(side * 0.5f), color ?? Style.AccentText);
        }

        drawList.AddText(new Vector2(min.X + side + gap, min.Y + ((side - lineHeight) * 0.5f)), color ?? Style.Text, text);
    }

    /// <summary>
    /// A tile with a big game icon and a caption beneath, for grids of items, mounts or anything
    /// collected; a quantity in the corner, a fill and edge when selected, dimmed when not owned.
    /// </summary>
    /// <returns>True on the frame the tile is clicked.</returns>
    public bool IconTile(uint iconId, string caption, string? subtitle = null, int? quantity = null, bool selected = false, bool owned = true, float size = 56f)
    {
        ArgumentNullException.ThrowIfNull(caption);
        ThrowIfClosed();
        var side = Px(size);
        var pad = Px(Style.SpaceUnit * 2f);
        float captionHeight;
        using (Font(FontRole.Small))
        {
            captionHeight = ImGui.GetTextLineHeight() * (subtitle is null ? 1 : 2);
        }

        var width = side + (pad * 4f);
        var tile = new Vector2(width, side + (pad * 3f) + captionHeight);
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(caption, tile);
        var hovered = ImGui.IsItemHovered();
        var lit = Animate(ImGui.GetID(caption), hovered || selected);
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + tile, Style.Shape, CornersFor(Style.ChipCorner), PackedColor.Lerp(Style.Card, selected ? Style.AccentSoft : Style.Popup, lit),
            selected ? Style.Accent.Fill : PackedColor.Lerp(Style.CardLine, Style.AccentLine, lit), Px(Style.LineWidth) * (selected ? 2f : 1f));
        var iconMin = new Vector2(min.X + ((width - side) * 0.5f), min.Y + pad);
        DrawGameIcon(drawList, iconId, iconMin, side, null, owned ? 0xFFFFFFFFu : 0x66FFFFFFu);
        if (quantity is { } q)
        {
            Span<char> digits = stackalloc char[12];
            q.TryFormat(digits, out var written);
            using var font = Font(FontRole.Numeric);
            var size2 = ImGui.CalcTextSize(digits[..written]);
            var at = iconMin + new Vector2(side - size2.X - Px(2f), side - size2.Y - Px(1f));
            drawList.AddRectFilled(at - new Vector2(Px(2f), 0f), at + size2 + new Vector2(Px(2f), 0f), PackedColor.Fade(0xFF000000u, 0.7f));
            drawList.AddText(at, 0xFFFFFFFFu, digits[..written]);
        }

        using (Font(FontRole.Small))
        {
            var y = iconMin.Y + side + pad;
            drawList.PushClipRect(new Vector2(min.X + Px(2f), y), new Vector2(min.X + width - Px(2f), min.Y + tile.Y), true);
            var captionSize = ImGui.CalcTextSize(caption);
            drawList.AddText(new Vector2(min.X + MathF.Max(Px(3f), (width - captionSize.X) * 0.5f), y), owned ? Style.Text : Style.TextMuted, caption);
            if (subtitle is not null)
            {
                var subSize = ImGui.CalcTextSize(subtitle);
                drawList.AddText(new Vector2(min.X + MathF.Max(Px(3f), (width - subSize.X) * 0.5f), y + (captionHeight * 0.5f)), Style.TextMuted, subtitle);
            }

            drawList.PopClipRect();
        }

        if (hovered && ImGui.CalcTextSize(caption).X > width)
        {
            ShowTooltip(caption);
        }

        return clicked;
    }

    /// <summary>
    /// Game icons overlapping in a row, for "who" or "what" at a glance (party members' jobs, a
    /// reward set); at most <paramref name="max"/>, the rest as "+3".
    /// </summary>
    public void IconStack(ReadOnlySpan<uint> iconIds, float size = 28f, int max = 6)
    {
        ThrowIfClosed();
        var side = Px(size);
        var step = side * 0.68f;
        var shown = Math.Min(max > 0 ? max : iconIds.Length, iconIds.Length);
        var rest = iconIds.Length - shown;
        var min = ImGui.GetCursorScreenPos();
        var width = shown > 0 ? ((shown - 1) * step) + side : 0f;
        Span<char> more = stackalloc char[8];
        var written = 0;
        if (rest > 0)
        {
            more[0] = '+';
            rest.TryFormat(more[1..], out written);
            written++;
            width += step + Px(4f);
        }

        ImGui.Dummy(new Vector2(width, side));
        var drawList = ImGui.GetWindowDrawList();
        for (var i = 0; i < shown; i++)
        {
            var at = min + new Vector2(i * step, 0f);
            drawList.AddCircleFilled(at + new Vector2(side * 0.5f), (side * 0.5f) + Px(1.5f), Style.Window, 24);
            DrawGameIcon(drawList, iconIds[i], at, side, null);
        }

        if (rest > 0)
        {
            var at = min + new Vector2(shown * step, 0f);
            var center = at + new Vector2(side * 0.5f);
            drawList.AddCircleFilled(center, side * 0.5f, Style.Card, 24);
            drawList.AddCircle(center, side * 0.5f, Style.CardLine, 24, Px(1f));
            using var font = Font(FontRole.Small);
            var textSize = ImGui.CalcTextSize(more[..written]);
            drawList.AddText(center - (textSize * 0.5f), Style.TextSecondary, more[..written]);
        }
    }

    /// <summary>A game icon at a place, without layout; a short text or a diamond when it cannot be drawn.</summary>
    private void DrawGameIcon(ImDrawListPtr drawList, uint? iconId, Vector2 min, float side, string? fallback, uint tint = 0xFFFFFFFFu)
    {
        var max = min + new Vector2(side);
        if (iconId is { } id && host.Textures is { } textures)
        {
            var wrap = textures.GetFromGameIcon(new GameIconLookup(id)).GetWrapOrEmpty();
            drawList.AddImage(wrap.Handle, min, max, Vector2.Zero, Vector2.One, tint);
            return;
        }

        painter.Fill(drawList, min, max, Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), 0f, Style.Field);
        if (fallback is not null)
        {
            using var font = Font(FontRole.Small);
            var size = ImGui.CalcTextSize(fallback);
            drawList.AddText(min + ((new Vector2(side) - size) * 0.5f), Style.TextSecondary, fallback);
        }
        else
        {
            Glyphs.Diamond(drawList, min + new Vector2(side * 0.3f), side * 0.4f, Style.TextFaint, filled: false, Px(1f));
        }
    }
}
