using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A buff or debuff for <see cref="ArFrame.StatusEffects"/>.</summary>
/// <param name="IconId">The status icon from the game's Status sheet.</param>
/// <param name="Name">The name, shown on hover.</param>
/// <param name="Remaining">The time left, or null for a lasting effect.</param>
/// <param name="Stacks">The stack count; 0 or 1 shows none.</param>
/// <param name="Debuff">A debuff, framed in the danger colour.</param>
public sealed record StatusEffect(uint IconId, string Name, TimeSpan? Remaining = null, int Stacks = 0, bool Debuff = false);

/// <summary>An item's rarity, the colour of its name in the game.</summary>
public enum ItemRarity
{
    /// <summary>White.</summary>
    Basic,

    /// <summary>Green.</summary>
    Uncommon,

    /// <summary>Blue.</summary>
    Rare,

    /// <summary>Purple, relics.</summary>
    Relic,

    /// <summary>Pink, aetherial.</summary>
    Aetherial,
}

/// <summary>What <see cref="ArFrame.ItemCard"/> shows of an item; the plugin fills it from the Item sheet.</summary>
/// <param name="Name">The name.</param>
/// <param name="IconId">The item icon, or null.</param>
/// <param name="Category">The category line, for example "Fisher's Primary Tool".</param>
public sealed record ItemCardInfo(string Name, uint? IconId, string Category)
{
    /// <summary>The item level; 0 shows none.</summary>
    public int ItemLevel { get; init; }

    /// <summary>The level needed to equip; 0 shows none.</summary>
    public int EquipLevel { get; init; }

    /// <summary>Whether it is high quality.</summary>
    public bool HighQuality { get; init; }

    /// <summary>The rarity, the colour of the name.</summary>
    public ItemRarity Rarity { get; init; }

    /// <summary>Stat lines, label and value.</summary>
    public IReadOnlyList<(string Label, string Value)> Stats { get; init; } = [];

    /// <summary>A description below the stats, or null.</summary>
    public string? Description { get; init; }
}

public sealed partial class ArFrame
{
    // The game's rarity colours, ABGR. Game semantics like the job colours, so not theme tokens:
    // a blue item must read as blue in every theme.
    private static readonly uint[] RarityColors = [0xFFF3F3F3u, 0xFF8BE2C0u, 0xFFE8AE5Au, 0xFFE07EB4u, 0xFFC08BF8u];

    /// <summary>
    /// An action slot like the hotbar's: the icon, a cooldown that sweeps away clockwise with the
    /// seconds left in the middle, charges at the bottom right and the key at the top left.
    /// </summary>
    /// <param name="id">The identifier; not shown.</param>
    /// <param name="iconId">The action icon, or null.</param>
    /// <param name="cooldown">The share of the cooldown still to run, 0 when ready, 1 just used.</param>
    /// <param name="secondsLeft">The seconds left, shown in the middle while cooling down; 0 for none.</param>
    /// <param name="charges">Charges left; negative for an action without charges.</param>
    /// <param name="keybind">The key, for example "1" or "S+3", or null.</param>
    /// <param name="size">The side, unscaled.</param>
    /// <returns>True on the frame it was clicked.</returns>
    public bool ActionSlot(string id, uint? iconId, float cooldown = 0f, float secondsLeft = 0f, int charges = -1, string? keybind = null, float size = 44f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var side = Px(size);
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(side));
        var hovered = ImGui.IsItemHovered();
        var held = ImGui.IsItemActive();
        var max = min + new Vector2(side);
        var drawList = ImGui.GetWindowDrawList();
        var inset = held ? Px(1.5f) : 0f;
        DrawGameIcon(drawList, iconId, min + new Vector2(inset), side - (inset * 2f), null);

        cooldown = Math.Clamp(cooldown, 0f, 1f);
        if (cooldown > 0f)
        {
            // The part still cooling is darkened; the cleared part sweeps clockwise from the top.
            var center = min + new Vector2(side * 0.5f);
            var radius = side * 0.75f;
            drawList.PushClipRect(min, max, true);
            var a0 = (-MathF.PI / 2f) + ((1f - cooldown) * MathF.Tau);
            var a1 = (-MathF.PI / 2f) + MathF.Tau;
            var shade = 0xA0000000u;
            var mid = cooldown > 0.5f ? a0 + ((a1 - a0) * 0.5f) : a1;
            FillSlice(drawList, center, radius, a0, mid, shade, 24);
            if (cooldown > 0.5f)
            {
                FillSlice(drawList, center, radius, mid, a1, shade, 24);
            }

            drawList.PopClipRect();
            if (secondsLeft > 0f)
            {
                Span<char> text = stackalloc char[8];
                var whole = (int)MathF.Ceiling(secondsLeft);
                if (whole.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture))
                {
                    using var font = Font(FontRole.Heading);
                    var textSize = SafeText.Size(text[..written]);
                    OutlinedText(drawList, center - (textSize * 0.5f), Style.Title, text[..written]);
                }
            }
        }

        var frame = hovered ? Style.HouseText : Style.Edge;
        painter.Stroke(drawList, min, max, Style.Shape, CornersFor(Style.BadgeCorner * 0.6f), Px(0.5f), frame, Px(hovered ? 2f : 1f));

        using (Font(FontRole.Small))
        {
            if (keybind is not null)
            {
                OutlinedText(drawList, min + new Vector2(Px(3f), Px(1f)), Style.Text, keybind);
            }

            if (charges >= 0)
            {
                Span<char> text = stackalloc char[4];
                charges.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                var textSize = SafeText.Size(text[..written]);
                OutlinedText(drawList, max - textSize - new Vector2(Px(3f), Px(1f)), charges == 0 ? Style.Danger.Text : Style.Title, text[..written]);
            }
        }

        return clicked;
    }

    /// <summary>
    /// Buffs and debuffs in a row, as above the game's health bar: the icon, the time left below,
    /// the stacks at the top right, a debuff framed in the danger colour, the name on hover.
    /// </summary>
    public void StatusEffects(IReadOnlyList<StatusEffect> effects, float size = 26f)
    {
        ArgumentNullException.ThrowIfNull(effects);
        ThrowIfClosed();
        var width = Px(size);
        var iconHeight = width * 4f / 3f;
        using var font = Font(FontRole.Small);
        var lineHeight = ImGui.GetTextLineHeight();
        var gap = Px(Style.SpaceUnit);
        var min = ImGui.GetCursorScreenPos();
        var height = iconHeight + lineHeight;
        ImGui.Dummy(new Vector2(MathF.Max(0f, (effects.Count * (width + gap)) - gap), height));
        var drawList = ImGui.GetWindowDrawList();
        var mouse = ImGui.GetIO().MousePos;
        var hoveredArea = ImGui.IsItemHovered();
        Span<char> text = stackalloc char[8];
        for (var i = 0; i < effects.Count; i++)
        {
            var effect = effects[i];
            var at = min + new Vector2(i * (width + gap), 0f);
            var max = at + new Vector2(width, iconHeight);
            if (TryGameIcon(effect.IconId, false, out var handle))
            {
                drawList.AddImage(handle, at, max);
            }
            else
            {
                painter.Fill(drawList, at, max, Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, Style.Field);
            }

            if (effect.Debuff)
            {
                drawList.AddRect(at, max, Style.Danger.Text, 0f, ImDrawFlags.None, Px(1.5f));
            }

            if (effect.Stacks > 1)
            {
                effect.Stacks.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                var textSize = SafeText.Size(text[..written]);
                OutlinedText(drawList, new Vector2(max.X - textSize.X, at.Y), Style.Title, text[..written]);
            }

            if (effect.Remaining is { } left)
            {
                var written = ShortDuration(left, text);
                var textSize = SafeText.Size(text[..written]);
                var urgent = left.TotalSeconds < 10;
                SafeText.Draw(drawList, new Vector2(at.X + ((width - textSize.X) * 0.5f), max.Y), urgent ? Style.Danger.Text : Style.Text, text[..written]);
            }

            if (hoveredArea && mouse.X >= at.X && mouse.X < at.X + width)
            {
                ShowTooltip(effect.Name);
            }
        }
    }

    /// <summary>
    /// An item's card in the style of the game's item tooltip: icon, name in its rarity colour, HQ,
    /// category, item and equip level, stat lines and a description.
    /// </summary>
    public void ItemCard(ItemCardInfo item, float width = 300f)
    {
        ArgumentNullException.ThrowIfNull(item);
        ThrowIfClosed();
        var w = Px(width);
        var lineHeight = ImGui.GetTextLineHeight();
        var pad = Px(Style.SpaceUnit * 3f);
        var icon = (lineHeight * 2f) + Px(4f);
        var min = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();

        // Measured first, so the frame is drawn below the text.
        var descriptionHeight = 0f;
        if (item.Description is not null)
        {
            descriptionHeight = WrappedSize(item.Description, w - (pad * 2f)).Y + Px(Style.SpaceUnit * 2f);
        }

        var statsHeight = item.Stats.Count * lineHeight;
        var levelHeight = item.ItemLevel > 0 || item.EquipLevel > 0 ? lineHeight + Px(Style.SpaceUnit * 2f) : 0f;
        var height = pad + icon + Px(Style.SpaceUnit * 2f) + levelHeight + statsHeight + descriptionHeight + pad;
        painter.Surface(drawList, min, min + new Vector2(w, height), Style.Shape, CornersFor(Style.CardCorner), Style.Popup, Style.CardLine, Px(Style.LineWidth));

        var iconMin = min + new Vector2(pad);
        DrawGameIcon(drawList, item.IconId, iconMin, icon, null);
        var textX = iconMin.X + icon + Px(Style.SpaceUnit * 3f);
        var nameColor = RarityColors[Math.Clamp((int)item.Rarity, 0, RarityColors.Length - 1)];
        SafeText.Draw(drawList, new Vector2(textX, iconMin.Y), nameColor, item.Name);
        if (item.HighQuality)
        {
            var nameWidth = SafeText.Size(item.Name).X;
            var hq = lineHeight * 0.7f;
            var at = new Vector2(textX + nameWidth + Px(5f), iconMin.Y + (lineHeight * 0.15f));
            Glyphs.Diamond(drawList, at, hq, nameColor, filled: false, Px(1.2f));
            Glyphs.Diamond(drawList, at + new Vector2(hq * 0.25f), hq * 0.5f, nameColor, filled: true, 1f);
        }

        using (Font(FontRole.Small))
        {
            SafeText.Draw(drawList, new Vector2(textX, iconMin.Y + lineHeight + Px(2f)), Style.TextMuted, item.Category);
        }

        var y = iconMin.Y + icon + Px(Style.SpaceUnit * 2f);
        drawList.AddLine(new Vector2(min.X + pad, y - Px(Style.SpaceUnit)), new Vector2(min.X + w - pad, y - Px(Style.SpaceUnit)), Style.Rule, Px(Style.LineWidth));
        Span<char> number = stackalloc char[24];
        if (levelHeight > 0f)
        {
            if (item.ItemLevel > 0)
            {
                var written = Compose(number, host.Texts.ItemLevelShort, item.ItemLevel);
                SafeText.Draw(drawList, new Vector2(min.X + pad, y), Style.HouseText, number[..written]);
            }

            if (item.EquipLevel > 0)
            {
                var written = Compose(number, host.Texts.LevelShort, item.EquipLevel);
                var textWidth = SafeText.Size(number[..written]).X;
                SafeText.Draw(drawList, new Vector2(min.X + w - pad - textWidth, y), Style.TextSecondary, number[..written]);
            }

            y += levelHeight;
        }

        foreach (var (label, value) in item.Stats)
        {
            SafeText.Draw(drawList, new Vector2(min.X + pad, y), Style.TextMuted, label);
            using var font = Font(FontRole.Numeric);
            var valueWidth = SafeText.Size(value).X;
            SafeText.Draw(drawList, new Vector2(min.X + w - pad - valueWidth, y), Style.Text, value);
            y += lineHeight;
        }

        if (item.Description is not null)
        {
            y += Px(Style.SpaceUnit * 2f);
            DrawWrapped(drawList, new Vector2(min.X + pad, y), Style.TextSecondary, item.Description, w - (pad * 2f));
        }

        ImGui.Dummy(new Vector2(w, height));
    }

    /// <summary>Shows <see cref="ItemCard"/> as the tooltip of the previous element while it is hovered.</summary>
    public void ItemTooltip(ItemCardInfo item)
    {
        ArgumentNullException.ThrowIfNull(item);
        ThrowIfClosed();
        if (!ImGui.IsItemHovered())
        {
            return;
        }

        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.BeginTooltip();
        ScaleText();
        ItemCard(item);
        ImGui.EndTooltip();

        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar();
    }

    /// <summary>
    /// An analog Eorzea clock: a 24-hour dial with midnight at the top, day lighter than night, the
    /// given time windows as arcs on the ring, the hand on the current time and the time in the
    /// middle. Windows are start and end hours and may cross midnight.
    /// </summary>
    public void EorzeaDial(IReadOnlyList<(int Start, int End)>? windows = null, float diameter = 140f)
    {
        ThrowIfClosed();
        var size = Px(diameter);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(size));
        var drawList = ImGui.GetWindowDrawList();
        var center = min + new Vector2(size * 0.5f);
        var radius = size * 0.5f;
        var now = EorzeaTime.At(DateTimeOffset.Now);

        static float Angle(float hour) => (-MathF.PI / 2f) + (hour / 24f * MathF.Tau);

        drawList.AddCircleFilled(center, radius, Style.Field, 64);

        // Day from 06:00 to 18:00, a lighter half.
        drawList.PathClear();
        drawList.PathLineTo(center);
        drawList.PathArcTo(center, radius - Px(1f), Angle(6f), Angle(18f), 48);
        drawList.PathFillConvex(Style.Card);
        drawList.AddCircle(center, radius, Style.Edge, 64, Px(1.5f));

        // The windows, on the ring; the one the hand is in is bright.
        var ring = radius - Px(5f);
        if (windows is not null)
        {
            foreach (var (start, end) in windows)
            {
                var to = end <= start ? end + 24 : end;
                var open = EorzeaTime.InWindow(now.Hour, start, end);
                drawList.PathClear();
                drawList.PathArcTo(center, ring, Angle(start), Angle(to), 32);
                drawList.PathStroke(open ? Style.House.Fill : PackedColor.Fade(Style.House.Fill, 0.45f), ImDrawFlags.None, Px(6f));
            }
        }

        // Hour marks, long every six hours.
        for (var h = 0; h < 24; h++)
        {
            var direction = new Vector2(MathF.Cos(Angle(h)), MathF.Sin(Angle(h)));
            var length = h % 6 == 0 ? Px(9f) : Px(4f);
            drawList.AddLine(center + (direction * (radius - Px(10f) - length)), center + (direction * (radius - Px(10f))), h % 6 == 0 ? Style.TextSecondary : Style.TextFaint, Px(h % 6 == 0 ? 1.5f : 1f));
        }

        DrawIcon(drawList, FontAwesomeIcon.Moon, center + new Vector2(0f, -radius * 0.55f), Style.TextMuted);
        DrawIcon(drawList, FontAwesomeIcon.Sun, center + new Vector2(0f, radius * 0.55f), Style.HouseText);

        var hand = new Vector2(MathF.Cos(Angle(now.Hour + (now.Minute / 60f))), MathF.Sin(Angle(now.Hour + (now.Minute / 60f))));
        drawList.AddLine(center, center + (hand * (radius - Px(12f))), Style.Accent.Fill, Px(2.5f));
        drawList.AddCircleFilled(center, Px(4f), Style.Accent.Fill, 16);

        Span<char> time = stackalloc char[5];
        time[0] = (char)('0' + (now.Hour / 10));
        time[1] = (char)('0' + (now.Hour % 10));
        time[2] = ':';
        time[3] = (char)('0' + (now.Minute / 10));
        time[4] = (char)('0' + (now.Minute % 10));
        using var font = Font(FontRole.Numeric);
        var timeSize = SafeText.Size(time);
        var timeAt = center + new Vector2(-timeSize.X * 0.5f, radius * 0.18f);
        painter.Fill(drawList, timeAt - new Vector2(Px(4f), Px(1f)), timeAt + timeSize + new Vector2(Px(4f), Px(1f)), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, Style.Window);
        SafeText.Draw(drawList, timeAt, Style.Title, time);
    }

    /// <summary>Text with a dark edge, readable over any icon.</summary>
    /// <summary>Light text with a dark edge at a size of its own, for counts on small icons.</summary>
    private static void OutlinedText(ImDrawListPtr drawList, float size, Vector2 at, uint color, ReadOnlySpan<char> text)
    {
        const uint Edge = 0xE0000000u;
        var font = ImGui.GetFont();
        SafeText.Draw(drawList, font, size, at + new Vector2(-1f, 0f), Edge, text);
        SafeText.Draw(drawList, font, size, at + new Vector2(1f, 0f), Edge, text);
        SafeText.Draw(drawList, font, size, at + new Vector2(0f, -1f), Edge, text);
        SafeText.Draw(drawList, font, size, at + new Vector2(0f, 1f), Edge, text);
        SafeText.Draw(drawList, font, size, at, color, text);
    }

    private static void OutlinedText(ImDrawListPtr drawList, Vector2 at, uint color, ReadOnlySpan<char> text)
    {
        const uint Edge = 0xE0000000u;
        SafeText.Draw(drawList, at + new Vector2(-1f, 0f), Edge, text);
        SafeText.Draw(drawList, at + new Vector2(1f, 0f), Edge, text);
        SafeText.Draw(drawList, at + new Vector2(0f, -1f), Edge, text);
        SafeText.Draw(drawList, at + new Vector2(0f, 1f), Edge, text);
        SafeText.Draw(drawList, at, color, text);
    }

    /// <summary>"12" seconds, "3m" minutes, "2h" hours, as the game shows a status timer.</summary>
    private static int ShortDuration(TimeSpan time, Span<char> destination)
    {
        var seconds = Math.Max(0, (int)Math.Ceiling(time.TotalSeconds));
        var (value, unit) = seconds < 60 ? (seconds, '\0') : seconds < 3600 ? ((seconds + 59) / 60, 'm') : ((seconds + 3599) / 3600, 'h');
        value.TryFormat(destination, out var written, provider: CultureInfo.InvariantCulture);
        if (unit != '\0')
        {
            destination[written++] = unit;
        }

        return written;
    }

    /// <summary>A prefix and a number, for example "iLv 710".</summary>
    private static int Compose(Span<char> destination, string prefix, int value)
    {
        var length = Math.Min(prefix.Length, destination.Length - 12);
        prefix.AsSpan(0, length).CopyTo(destination);
        destination[length++] = ' ';
        value.TryFormat(destination[length..], out var written, provider: CultureInfo.InvariantCulture);
        return length + written;
    }
}
