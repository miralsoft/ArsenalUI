using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Game;
using ArsenalUI.Core.Time;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

/// <summary>A hunt mark for <see cref="ArFrame.HuntTracker"/>.</summary>
/// <param name="Name">The mark.</param>
/// <param name="Rank">Its rank: S, A or B.</param>
/// <param name="Zone">Where it lives.</param>
/// <param name="LastKill">When it was last killed, or null when unknown.</param>
/// <param name="MinSpawn">The shortest time after a kill before it can spawn again.</param>
/// <param name="MaxSpawn">The time after a kill by which it has spawned.</param>
public sealed record HuntMark(string Name, char Rank, string Zone, DateTimeOffset? LastKill, TimeSpan MinSpawn, TimeSpan MaxSpawn);

/// <summary>An item of a gathering node for <see cref="ArFrame.GatheringNode"/>.</summary>
/// <param name="IconId">The item icon.</param>
/// <param name="Name">The item, shown on hover.</param>
/// <param name="Chance">The gathering chance in percent.</param>
/// <param name="Yield">How many one attempt gives.</param>
public sealed record NodeItem(uint IconId, string Name, int Chance, int Yield = 1);

/// <summary>A gathering node for <see cref="ArFrame.GatheringNode"/>.</summary>
/// <param name="Name">The node, for example "Mineral Deposit".</param>
/// <param name="IconId">The node's icon, or null.</param>
/// <param name="Level">Its level.</param>
/// <param name="Items">Its items, up to eight.</param>
public sealed record GatheringNodeInfo(string Name, uint? IconId, int Level, IReadOnlyList<NodeItem> Items);

/// <summary>An aetheryte for <see cref="ArFrame.TeleportList"/>.</summary>
/// <param name="Name">The aetheryte.</param>
/// <param name="Region">The region it is grouped under.</param>
/// <param name="Cost">The teleport cost in gil.</param>
public sealed record TeleportEntry(string Name, string Region, int Cost);

/// <summary>A chat channel, for <see cref="ArFrame.ChatLine"/>.</summary>
public enum ChatChannel
{
    /// <summary>Say.</summary>
    Say,

    /// <summary>Party.</summary>
    Party,

    /// <summary>A tell.</summary>
    Tell,

    /// <summary>The free company.</summary>
    FreeCompany,

    /// <summary>A linkshell.</summary>
    Linkshell,

    /// <summary>Shout.</summary>
    Shout,

    /// <summary>Yell.</summary>
    Yell,

    /// <summary>Echo, only the player sees it.</summary>
    Echo,

    /// <summary>A system message.</summary>
    System,
}

/// <summary>A glamour for one gear slot, for <see cref="ArFrame.GlamourSlots"/>.</summary>
/// <param name="Slot">The gear slot.</param>
/// <param name="IconId">The glamour item's icon.</param>
/// <param name="Name">The glamour item.</param>
public sealed record GlamourPiece(GearSlot Slot, uint IconId, string Name)
{
    /// <summary>The first dye, or null.</summary>
    public DyeColor? Dye1 { get; init; }

    /// <summary>The second dye, or null.</summary>
    public DyeColor? Dye2 { get; init; }
}

/// <summary>A party finder listing for <see cref="ArFrame.PartyFinderListing"/>.</summary>
/// <param name="Leader">Who leads it.</param>
/// <param name="World">The leader's world.</param>
/// <param name="Duty">The duty.</param>
/// <param name="Description">What the leader wrote.</param>
public sealed record PartyFinderInfo(string Leader, string World, string Duty, string Description)
{
    /// <summary>The duty's icon, or null.</summary>
    public uint? DutyIcon { get; init; }

    /// <summary>Places taken per role.</summary>
    public (int Tanks, int Healers, int Damage) Taken { get; init; }

    /// <summary>Places in all per role.</summary>
    public (int Tanks, int Healers, int Damage) Places { get; init; }

    /// <summary>How long the listing stays up.</summary>
    public TimeSpan? Remaining { get; init; }
}

public sealed partial class ArFrame
{
    // Chat channel colours as the game's defaults, ABGR: game meaning, like the job colours.
    private static readonly uint[] ChannelColors =
    [
        0xFFF7F7F7u, 0xFFFFE066u, 0xFFE59EFFu, 0xFFC5F09Eu, 0xFF96E6D4u, 0xFF66A6FFu, 0xFF33F2FFu, 0xFFC0C0C0u, 0xFFB0B0B0u,
    ];

    private static readonly string[] ChannelNames = ["Say", "Party", "Tell", "FC", "LS", "Shout", "Yell", "Echo", "System"];

    private readonly Dictionary<uint, string> coordinateText = [];

    /// <summary>
    /// Hunt marks in rows: a rank badge (S in the house colour), name and zone, and the spawn cycle
    /// as a bar: how long until the window opens, how far through it, or overdue.
    /// </summary>
    public void HuntTracker(IReadOnlyList<HuntMark> marks)
    {
        ArgumentNullException.ThrowIfNull(marks);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = (lineHeight * 2f) + Px(Style.SpaceUnit * 3f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, marks.Count * rowHeight));
        var drawList = ImGui.GetWindowDrawList();
        var now = DateTimeOffset.Now;
        Span<char> text = stackalloc char[16];
        var barWidth = MathF.Min(Px(220f), width * 0.45f);
        for (var i = 0; i < marks.Count; i++)
        {
            var mark = marks[i];
            var top = min.Y + (i * rowHeight);
            var badge = lineHeight + Px(6f);
            var badgeMin = new Vector2(min.X, top + ((rowHeight - badge) * 0.5f));
            var (fill, ink) = char.ToUpperInvariant(mark.Rank) switch
            {
                'S' => (Style.House.Fill, Style.House.Text),
                'A' => (Style.Accent.Fill, Style.Accent.Text),
                _ => (Style.Field, Style.TextSecondary),
            };
            painter.Fill(drawList, badgeMin, badgeMin + new Vector2(badge), Style.Shape, CornersFor(Style.BadgeCorner), 0f, fill);
            Span<char> rank = [char.ToUpperInvariant(mark.Rank)];
            using (Font(FontRole.Heading))
            {
                var size = ImGui.CalcTextSize(rank);
                drawList.AddText(badgeMin + ((new Vector2(badge) - size) * 0.5f), ink, rank);
            }

            var textX = badgeMin.X + badge + Px(Style.SpaceUnit * 3f);
            drawList.AddText(new Vector2(textX, top + Px(Style.SpaceUnit * 1.5f)), Style.Title, mark.Name);
            using (Font(FontRole.Small))
            {
                drawList.AddText(new Vector2(textX, top + Px(Style.SpaceUnit * 1.5f) + lineHeight), Style.TextMuted, mark.Zone);
            }

            // The cycle bar on the right.
            var barMin = new Vector2(min.X + width - barWidth, top + (rowHeight * 0.62f));
            var barMax = barMin + new Vector2(barWidth, Px(5f));
            drawList.AddRectFilled(barMin, barMax, Style.Field, Px(2.5f));
            string? label = null;
            uint labelInk = Style.TextMuted;
            var written = 0;
            if (mark.LastKill is not { } kill)
            {
                label = host.Texts.HuntUnknown;
            }
            else
            {
                var spawn = HuntSpawn.At(now, kill, mark.MinSpawn, mark.MaxSpawn);
                switch (spawn.Phase)
                {
                    case HuntPhase.Waiting:
                        written = Durations.Format(spawn.UntilOpen, text);
                        label = host.Texts.HuntOpensIn;
                        break;
                    case HuntPhase.Window:
                        drawList.AddRectFilled(barMin, new Vector2(barMin.X + (barWidth * spawn.Share), barMax.Y), Style.House.Fill, Px(2.5f));
                        ((int)MathF.Round(spawn.Share * 100f)).TryFormat(text, out written, provider: CultureInfo.InvariantCulture);
                        text[written++] = '%';
                        label = host.Texts.HuntInWindow;
                        labelInk = Style.HouseText;
                        break;
                    default:
                        drawList.AddRectFilled(barMin, barMax, Style.Danger.Fill, Px(2.5f));
                        label = host.Texts.HuntOverdue;
                        labelInk = Style.Danger.Text;
                        break;
                }
            }

            using (Font(FontRole.Small))
            {
                var labelY = barMin.Y - ImGui.GetTextLineHeight() - Px(2f);
                drawList.AddText(new Vector2(barMin.X, labelY), labelInk, label);
                if (written > 0)
                {
                    using var numeric = Font(FontRole.Numeric);
                    var size = ImGui.CalcTextSize(text[..written]);
                    drawList.AddText(new Vector2(barMax.X - size.X, labelY), Style.Title, text[..written]);
                }
            }

            drawList.AddLine(new Vector2(min.X, top + rowHeight), new Vector2(min.X + width, top + rowHeight), Style.Rule, Px(1f));
        }
    }

    /// <summary>
    /// A macro editor: the text, a count of lines against the game's 15 and of the waits, the
    /// lines over 180 characters named, and a preview with commands and waits picked out.
    /// </summary>
    /// <returns>True on the frame the text changed.</returns>
    public bool MacroEditor(string label, ref string macro)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(macro);
        ThrowIfClosed();
        var changed = TextArea(label, ref macro, 4000, Macros.MaxLines);
        var check = Macros.Check(macro);
        Span<char> text = stackalloc char[48];
        var written = Compose(text, host.Texts.MacroLines, check.Lines);
        text[written++] = '/';
        Macros.MaxLines.TryFormat(text[written..], out var w, provider: CultureInfo.InvariantCulture);
        written += w;
        text[written++] = ' ';
        text[written++] = '·';
        text[written++] = ' ';
        written += Compose(text[written..], host.Texts.MacroWaits, check.TotalWait);
        text[written++] = ' ';
        text[written++] = 's';
        using (Font(FontRole.Small))
        {
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(check.TooManyLines ? Style.Danger.Text : Style.TextMuted), text[..written]);
            foreach (var line in check.TooLong)
            {
                written = Compose(text, host.Texts.MacroTooLong, line + 1);
                ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.Danger.Text), text[..written]);
            }
        }

        // The preview, a line per row with its number.
        var lines = macro.AsSpan();
        var drawList = ImGui.GetWindowDrawList();
        var lineHeight = ImGui.GetTextLineHeight();
        var number = 0;
        using var font = Font(FontRole.Numeric);
        var gutter = ImGui.CalcTextSize("00").X + Px(Style.SpaceUnit * 3f);
        while (!lines.IsEmpty)
        {
            var end = lines.IndexOf('\n');
            var line = (end < 0 ? lines : lines[..end]).TrimEnd('\r');
            lines = end < 0 ? [] : lines[(end + 1)..];
            number++;
            var at = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(AvailableWidth(), lineHeight));
            (number).TryFormat(text, out var n, provider: CultureInfo.InvariantCulture);
            drawList.AddText(at, number > Macros.MaxLines ? Style.Danger.Text : Style.TextFaint, text[..n]);
            var x = at.X + gutter;
            var rest = line;
            var first = true;
            while (!rest.IsEmpty)
            {
                var cut = rest.IndexOf(' ');
                var word = cut < 0 ? rest : rest[..(cut + 1)];
                rest = cut < 0 ? [] : rest[(cut + 1)..];
                var ink = first && word.StartsWith("/") ? Style.AccentText
                    : word.StartsWith("<wait", StringComparison.OrdinalIgnoreCase) ? Style.HouseText
                    : word.StartsWith("<") ? Style.Wait.Text
                    : Style.Text;
                drawList.AddText(new Vector2(x, at.Y), ink, word);
                x += ImGui.CalcTextSize(word).X;
                first = false;
            }
        }

        return changed;
    }

    /// <summary>
    /// Map coordinates typed or pasted, for example a flag from the chat: the field reads X and Y
    /// from the text and says what it understood, or that it could not.
    /// </summary>
    /// <returns>True on the frame valid coordinates were entered.</returns>
    public bool CoordinateField(string label, ref Vector2? coordinates)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var key = ImGui.GetID(label);
        if (!coordinateText.TryGetValue(key, out var text))
        {
            text = coordinates is { } c ? string.Create(CultureInfo.InvariantCulture, $"X: {c.X:0.0} Y: {c.Y:0.0}") : string.Empty;
        }

        var valid = MapCoordinates.TryParse(text, out var x, out var y);
        var error = text.Length > 0 && !valid ? host.Texts.CoordinatesInvalid : null;
        var changed = false;
        if (TextField(label, ref text, 64, "X: 12.3 Y: 4.5", error))
        {
            coordinateText[key] = text;
            if (MapCoordinates.TryParse(text, out x, out y))
            {
                coordinates = new Vector2(x, y);
                changed = true;
            }
        }

        coordinateText[key] = text;
        if (valid)
        {
            Span<char> shown = stackalloc char[32];
            var written = 0;
            "X ".AsSpan().CopyTo(shown);
            written = 2;
            x.TryFormat(shown[written..], out var w, "0.0", CultureInfo.InvariantCulture);
            written += w;
            "  Y ".AsSpan().CopyTo(shown[written..]);
            written += 4;
            y.TryFormat(shown[written..], out w, "0.0", CultureInfo.InvariantCulture);
            written += w;
            using var font = Font(FontRole.Small);
            ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.Ok.Text), shown[..written]);
        }

        return changed;
    }

    /// <summary>
    /// A gathering node as the game's window shows it: the node with its level, then its items in
    /// two columns of four with icon, chance (green at 100, yellow under 50) and yield.
    /// </summary>
    public void GatheringNode(GatheringNodeInfo node)
    {
        ArgumentNullException.ThrowIfNull(node);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var drawList = ImGui.GetWindowDrawList();
        var min = ImGui.GetCursorScreenPos();
        var head = lineHeight + Px(Style.SpaceUnit * 3f);
        var x = min.X;
        if (node.IconId is { } icon)
        {
            DrawGameIcon(drawList, icon, new Vector2(x, min.Y + Px(2f)), lineHeight, null);
            x += lineHeight + Px(Style.SpaceUnit * 2f);
        }

        drawList.AddText(new Vector2(x, min.Y + Px(2f)), Style.Title, node.Name);
        Span<char> text = stackalloc char[24];
        using (Font(FontRole.Small))
        {
            var written = Compose(text, host.Texts.LevelShort, node.Level);
            var size = ImGui.CalcTextSize(text[..written]);
            drawList.AddText(new Vector2(min.X + width - size.X, min.Y + Px(4f)), Style.HouseText, text[..written]);
        }

        var count = Math.Min(8, node.Items.Count);
        var columnWidth = (width - Px(Style.SpaceUnit * 2f)) * 0.5f;
        var slot = lineHeight * 1.6f;
        var rowHeight = slot + Px(Style.SpaceUnit * 2f);
        var rows = (count + 1) / 2;
        ImGui.Dummy(new Vector2(width, head + (rows * rowHeight)));
        var hovered = ImGui.IsItemHovered();
        var mouse = ImGui.GetIO().MousePos;
        for (var i = 0; i < count; i++)
        {
            var item = node.Items[i];
            var cellMin = new Vector2(min.X + ((i % 2) * (columnWidth + Px(Style.SpaceUnit * 2f))), min.Y + head + ((i / 2) * rowHeight));
            var cellMax = cellMin + new Vector2(columnWidth, slot);
            painter.Fill(drawList, cellMin, cellMax, Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Field);
            DrawGameIcon(drawList, item.IconId, cellMin + new Vector2(Px(2f)), slot - Px(4f), null);
            using (Font(FontRole.Numeric))
            {
                item.Chance.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                text[written++] = '%';
                var size = ImGui.CalcTextSize(text[..written]);
                var ink = item.Chance >= 100 ? Style.Ok.Text : item.Chance < 50 ? Style.Wait.Text : Style.Title;
                drawList.AddText(new Vector2(cellMax.X - size.X - Px(Style.SpaceUnit * 2f), cellMin.Y + ((slot - size.Y) * 0.5f)), ink, text[..written]);
                if (item.Yield > 1)
                {
                    text[0] = '×';
                    item.Yield.TryFormat(text[1..], out var y, provider: CultureInfo.InvariantCulture);
                    using var small = Font(FontRole.Small);
                    var yieldSize = ImGui.CalcTextSize(text[..(y + 1)]);
                    drawList.AddText(new Vector2(cellMin.X + slot + Px(Style.SpaceUnit), cellMin.Y + ((slot - yieldSize.Y) * 0.5f)), Style.HouseText, text[..(y + 1)]);
                }
            }

            if (hovered && mouse.X >= cellMin.X && mouse.X < cellMax.X && mouse.Y >= cellMin.Y && mouse.Y < cellMax.Y)
            {
                ShowTooltip(item.Name);
            }
        }
    }

    /// <summary>
    /// Aetherytes grouped by region, favourites on top: a star to mark one, the name, the cost in
    /// gil. Give the entries sorted by region.
    /// </summary>
    /// <returns>The entry clicked this frame, or null.</returns>
    public TeleportEntry? TeleportList(string id, IReadOnlyList<TeleportEntry> entries, ISet<string> favourites)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(favourites);
        ThrowIfClosed();
        TeleportEntry? clicked = null;
        ImGui.PushID(id);
        if (favourites.Count > 0)
        {
            TeleportHeading(host.Texts.Favourites);
            for (var i = 0; i < entries.Count; i++)
            {
                if (favourites.Contains(entries[i].Name) && TeleportRow(i, entries[i], favourites, true))
                {
                    clicked = entries[i];
                }
            }
        }

        string? region = null;
        for (var i = 0; i < entries.Count; i++)
        {
            if (!string.Equals(region, entries[i].Region, StringComparison.Ordinal))
            {
                region = entries[i].Region;
                TeleportHeading(region);
            }

            if (TeleportRow(i + 10000, entries[i], favourites, favourites.Contains(entries[i].Name)))
            {
                clicked = entries[i];
            }
        }

        ImGui.PopID();
        return clicked;
    }

    /// <summary>
    /// A chat message in the game's style: the time, the channel in its colour, the sender and the
    /// text, wrapped to the width.
    /// </summary>
    public void ChatLine(ChatChannel channel, string sender, string message, DateTimeOffset? at = null)
    {
        ArgumentNullException.ThrowIfNull(sender);
        ArgumentNullException.ThrowIfNull(message);
        ThrowIfClosed();
        var color = ChannelColors[Math.Clamp((int)channel, 0, ChannelColors.Length - 1)];
        Span<char> prefix = stackalloc char[48];
        var written = 0;
        if (at is { } time)
        {
            var local = time.ToLocalTime();
            prefix[written++] = '[';
            Two(prefix, written, local.Hour);
            written += 2;
            prefix[written++] = ':';
            Two(prefix, written, local.Minute);
            written += 2;
            prefix[written++] = ']';
            prefix[written++] = ' ';
        }

        var timeLength = written;
        prefix[written++] = '[';
        var name = ChannelNames[(int)channel];
        name.AsSpan().CopyTo(prefix[written..]);
        written += name.Length;
        prefix[written++] = ']';
        prefix[written++] = ' ';

        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddText(min, Style.TextFaint, prefix[..timeLength]);
        var x = min.X + ImGui.CalcTextSize(prefix[..timeLength]).X;
        drawList.AddText(new Vector2(x, min.Y), color, prefix[timeLength..written]);
        x += ImGui.CalcTextSize(prefix[timeLength..written]).X;
        if (sender.Length > 0)
        {
            drawList.AddText(new Vector2(x, min.Y), PackedColorBright(color), sender);
            x += ImGui.CalcTextSize(sender).X;
            drawList.AddText(new Vector2(x, min.Y), color, ": ");
            x += ImGui.CalcTextSize(": ").X;
        }

        // The message wraps under itself, indented to where it starts on the first line.
        var indent = MathF.Min(x - min.X, width * 0.5f);
        var wrapWidth = MathF.Max(Px(40f), width - indent);
        var size = ImGui.CalcTextSize(message, false, wrapWidth);
        drawList.AddText(ImGui.GetFont(), ImGui.GetFontSize(), new Vector2(min.X + indent, min.Y), color, message, wrapWidth);
        ImGui.Dummy(new Vector2(width, MathF.Max(ImGui.GetTextLineHeight(), size.Y)));
    }

    /// <summary>
    /// A glamour plate: per gear slot the glamour item with its icon and its two dyes as colour
    /// dots, the dye names on hover.
    /// </summary>
    public void GlamourSlots(IReadOnlyList<GlamourPiece> pieces)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(8f);
        var rowHeight = icon + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, pieces.Count * rowHeight));
        var hovered = ImGui.IsItemHovered();
        var mouse = ImGui.GetIO().MousePos;
        var drawList = ImGui.GetWindowDrawList();
        var dot = lineHeight * 0.7f;
        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            var top = min.Y + (i * rowHeight);
            DrawGameIcon(drawList, piece.IconId, new Vector2(min.X, top + Px(Style.SpaceUnit)), icon, null);
            var textX = min.X + icon + Px(Style.SpaceUnit * 3f);
            drawList.AddText(new Vector2(textX, top + Px(Style.SpaceUnit)), Style.Text, piece.Name);
            using (Font(FontRole.Small))
            {
                drawList.AddText(new Vector2(textX, top + Px(Style.SpaceUnit) + lineHeight), Style.TextMuted, host.Texts.GearSlots[(int)piece.Slot]);
            }

            var x = min.X + width - dot;
            for (var d = 1; d >= 0; d--)
            {
                var dye = d == 0 ? piece.Dye1 : piece.Dye2;
                var center = new Vector2(x + (dot * 0.5f), top + (rowHeight * 0.5f));
                if (dye is null)
                {
                    drawList.AddCircle(center, dot * 0.5f, Style.Edge, 16, Px(1f));
                }
                else
                {
                    drawList.AddCircleFilled(center, dot * 0.5f, dye.Color | 0xFF000000u, 16);
                    drawList.AddCircle(center, dot * 0.5f, Style.Edge, 16, Px(1f));
                    if (hovered && Vector2.Distance(mouse, center) <= dot * 0.6f)
                    {
                        ShowTooltip(dye.Name);
                    }
                }

                x -= dot + Px(4f);
            }
        }
    }

    /// <summary>
    /// A party finder listing: the duty with its icon, the leader and world, the description, the
    /// places per role taken or open, and how long it stays up.
    /// </summary>
    /// <returns>True on the frame it was clicked.</returns>
    public bool PartyFinderListing(string id, PartyFinderInfo listing)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(listing);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var pad = Px(Style.SpaceUnit * 3f);
        var icon = (lineHeight * 2f) + Px(4f);
        var textWidth = width - (pad * 2f) - icon - Px(Style.SpaceUnit * 3f);
        float descriptionHeight;
        using (Font(FontRole.Small))
        {
            descriptionHeight = ImGui.CalcTextSize(listing.Description, false, textWidth).Y;
        }

        var height = pad + MathF.Max(icon, (lineHeight * 2f) + descriptionHeight + Px(4f)) + Px(Style.SpaceUnit * 2f) + lineHeight + pad;
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(id, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), hovered ? Style.Card : Style.Field, hovered ? Style.HouseText : Style.CardLine, Px(1f));
        var iconMin = min + new Vector2(pad);
        DrawGameIcon(drawList, listing.DutyIcon, iconMin, icon, null);
        var textX = iconMin.X + icon + Px(Style.SpaceUnit * 3f);
        drawList.AddText(new Vector2(textX, iconMin.Y), Style.Title, listing.Duty);
        Span<char> text = stackalloc char[16];
        using (Font(FontRole.Small))
        {
            drawList.AddText(new Vector2(textX, iconMin.Y + lineHeight), Style.HouseText, listing.Leader);
            var leaderWidth = ImGui.CalcTextSize(listing.Leader).X;
            drawList.AddText(new Vector2(textX + leaderWidth + Px(Style.SpaceUnit * 2f), iconMin.Y + lineHeight), Style.TextMuted, listing.World);
            drawList.AddText(ImGui.GetFont(), ImGui.GetFontSize(), new Vector2(textX, iconMin.Y + (lineHeight * 2f) + Px(4f)), Style.TextSecondary, listing.Description, textWidth);
            if (listing.Remaining is { } left)
            {
                var written = Durations.Format(left, text);
                var size = ImGui.CalcTextSize(text[..written]);
                drawList.AddText(new Vector2(min.X + width - pad - size.X, iconMin.Y + Px(2f)), Style.TextMuted, text[..written]);
            }
        }

        // Places: filled for taken, outlined for open, per role.
        var y = min.Y + height - pad - lineHeight;
        var x = textX;
        var place = lineHeight * 0.85f;
        void Role(int taken, int places, uint color)
        {
            for (var i = 0; i < places; i++)
            {
                var at = new Vector2(x, y);
                if (i < taken)
                {
                    drawList.AddRectFilled(at, at + new Vector2(place), color, Px(2f));
                }
                else
                {
                    drawList.AddRect(at, at + new Vector2(place), color, Px(2f), ImDrawFlags.None, Px(1.5f));
                }

                x += place + Px(3f);
            }

            x += Px(Style.SpaceUnit * 2f);
        }

        Role(listing.Taken.Tanks, listing.Places.Tanks, TankColor);
        Role(listing.Taken.Healers, listing.Places.Healers, HealerColor);
        Role(listing.Taken.Damage, listing.Places.Damage, DamageColor);
        return clicked;
    }

    private static uint PackedColorBright(uint color) => Core.Colors.PackedColor.Lerp(color, 0xFFFFFFFFu, 0.35f);

    private void TeleportHeading(string text)
    {
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
        using var font = Font(FontRole.Small);
        ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Style.HouseText), text);
    }

    private bool TeleportRow(int index, TeleportEntry entry, ISet<string> favourites, bool favourite)
    {
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 2.5f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.PushID(index);
        var star = rowHeight;
        if (RowIcon("##star", FontAwesomeIcon.Star, star, favourite ? Style.House.Fill : Style.TextFaint))
        {
            if (!favourites.Remove(entry.Name))
            {
                favourites.Add(entry.Name);
            }
        }

        ImGui.SetCursorScreenPos(min + new Vector2(star, 0f));
        var clicked = ImGui.InvisibleButton("##row", new Vector2(width - star, rowHeight));
        var hovered = ImGui.IsItemHovered();
        ImGui.PopID();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, min + new Vector2(star, 0f), min + new Vector2(width, rowHeight), Style.Shape, CornersFor(Style.BadgeCorner), 0f, Style.Card);
        }

        var textY = min.Y + ((rowHeight - lineHeight) * 0.5f);
        drawList.AddText(new Vector2(min.X + star + Px(Style.SpaceUnit * 2f), textY), hovered ? Style.Title : Style.Text, entry.Name);
        Span<char> cost = stackalloc char[16];
        entry.Cost.TryFormat(cost, out var written, "N0", CultureInfo.CurrentCulture);
        using (Font(FontRole.Numeric))
        {
            var size = ImGui.CalcTextSize(cost[..written]);
            var x = min.X + width - size.X - Px(Style.SpaceUnit * 2f);
            drawList.AddText(new Vector2(x, textY), Style.TextSecondary, cost[..written]);
            DrawGameIcon(drawList, GilIcon, new Vector2(x - lineHeight - Px(3f), textY), lineHeight, null);
        }

        return clicked;
    }
}
