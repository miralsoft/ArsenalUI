using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Time;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>How hard a fish pulls, as the game shows it over the character.</summary>
public enum BiteTug
{
    /// <summary>No bite yet.</summary>
    None,

    /// <summary>A light tug, one mark.</summary>
    Light,

    /// <summary>A medium tug, two marks.</summary>
    Medium,

    /// <summary>A heavy tug, three marks.</summary>
    Heavy,
}

/// <summary>A slot of <see cref="ArFrame.InventoryGrid(string, IReadOnlyList{InventorySlot}, int, string, float)"/>.</summary>
/// <param name="IconId">The item icon.</param>
/// <param name="Name">The item, shown on hover and matched by the search.</param>
/// <param name="Quantity">The stack size; 1 shows none.</param>
/// <param name="HighQuality">Whether it is high quality.</param>
public sealed record InventorySlot(uint IconId, string Name, int Quantity = 1, bool HighQuality = false)
{
    /// <summary>Whether it is a collectable, marked in the slot's corner as the game marks it.</summary>
    public bool Collectable { get; init; }
}

/// <summary>How an <see cref="ArFrame.InventoryGrid(string, IReadOnlyList{InventorySlot}, InventoryGridOptions)"/> is drawn.</summary>
public readonly struct InventoryGridOptions
{
    /// <summary>The defaults: five columns at the game's slot size, nothing marked, the usual dimming.</summary>
    public InventoryGridOptions()
    {
    }

    /// <summary>The columns as the game shows them; 5 for the inventory.</summary>
    public int Columns { get; init; } = 5;

    /// <summary>The side of a slot in unscaled pixels.</summary>
    public float Cell { get; init; } = 40f;

    /// <summary>A name to search: matching items stay bright, the rest are dimmed; null for none.</summary>
    public string? Highlight { get; init; }

    /// <summary>A slot to mark, framed in the accent with the rest dimmed; -1 for none.</summary>
    public int MarkedSlot { get; init; } = -1;

    /// <summary>
    /// How strongly the slots that are not sought are dimmed, in percent: 0 not at all, 100 to
    /// nothing; <see cref="InventoryDimming.Default"/> as the game's search dims.
    /// </summary>
    public int Dimming { get; init; } = InventoryDimming.Default;
}

/// <summary>How an item location is drawn: see <see cref="ArFrame.ItemLocation(string, IReadOnlyList{InventoryBag}, InventoryHit, ItemLocationOptions)"/>.</summary>
public readonly struct ItemLocationOptions
{
    /// <summary>The defaults: one bag at the game's slot size, the usual dimming.</summary>
    public ItemLocationOptions()
    {
    }

    /// <summary>The layout the player uses in the game: one bag, two side by side, or all four.</summary>
    public InventoryLayout Layout { get; init; } = InventoryLayout.One;

    /// <summary>The size of the slots; <see cref="InventorySize.Compact"/> for a tooltip with all bags.</summary>
    public InventorySize Size { get; init; } = InventorySize.Large;

    /// <summary>How strongly the other slots are dimmed, in percent; see <see cref="InventoryDimming"/>.</summary>
    public int Dimming { get; init; } = InventoryDimming.Default;
}

/// <summary>The dimming of slots that are not sought, in percent, for a plugin that lets its players set it.</summary>
public static class InventoryDimming
{
    /// <summary>The default, 75 percent: an item that is not sought keeps a quarter of its brightness.</summary>
    public const int Default = 75;
}

/// <summary>A colour of <see cref="ArFrame.DyePalette"/>.</summary>
/// <param name="Name">The dye, shown on hover.</param>
/// <param name="Color">The colour, packed ABGR as ImGui takes it.</param>
public sealed record DyeColor(string Name, uint Color);

/// <summary>A retainer for <see cref="ArFrame.RetainerList"/>.</summary>
/// <param name="Name">The name.</param>
/// <param name="JobId">The ClassJob id, for the icon.</param>
/// <param name="VentureDone">When the venture finishes, or null for none.</param>
/// <param name="Items">Items in the retainer's inventory.</param>
/// <param name="Capacity">Room in the inventory.</param>
public sealed record RetainerInfo(string Name, uint JobId, DateTimeOffset? VentureDone, int Items, int Capacity = 175);

/// <summary>A duty for <see cref="ArFrame.DutyCard"/>.</summary>
/// <param name="Name">The name.</param>
/// <param name="IconId">The duty's icon, or null.</param>
/// <param name="Category">The kind, for example "Dungeon".</param>
public sealed record DutyInfo(string Name, uint? IconId, string Category)
{
    /// <summary>The level needed; 0 shows none.</summary>
    public int Level { get; init; }

    /// <summary>The item level needed; 0 shows none.</summary>
    public int ItemLevel { get; init; }

    /// <summary>The party: tanks, healers and damage dealers; all 0 shows none.</summary>
    public (int Tanks, int Healers, int Damage) Party { get; init; }

    /// <summary>Icons of the rewards.</summary>
    public IReadOnlyList<uint> Rewards { get; init; } = [];

    /// <summary>The time limit, or null.</summary>
    public TimeSpan? TimeLimit { get; init; }
}

public sealed partial class ArFrame
{
    // Tug colours as fishing plugins show them: light green, medium yellow, heavy red. Fixed,
    // because anglers read them by colour across every tool.
    private static readonly uint[] TugColors = [0u, 0xFF6FD39Bu, 0xFF4FC8E8u, 0xFF4F5AE0u];

    /// <summary>
    /// The bite of a cast: the tug as one to three marks in its colour, pulsing when it comes, and
    /// a line of the seconds since the cast with the window in which the expected fish bites.
    /// </summary>
    /// <param name="tug">The tug, or none while waiting.</param>
    /// <param name="secondsSinceCast">The seconds since the line went out.</param>
    /// <param name="windowStart">From when the expected fish bites, in seconds after the cast, or null.</param>
    /// <param name="windowEnd">Until when it bites, or null.</param>
    /// <param name="maxSeconds">The length of the line, in seconds.</param>
    public void BiteIndicator(BiteTug tug, float secondsSinceCast, float? windowStart = null, float? windowEnd = null, float maxSeconds = 45f)
    {
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        float badge;
        using (Font(FontRole.Display))
        {
            badge = ImGui.GetTextLineHeight() * 1.3f;
        }

        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, badge));
        var drawList = ImGui.GetWindowDrawList();

        // The tug.
        var color = TugColors[(int)tug];
        var badgeMax = min + new Vector2(badge * 1.6f, badge);
        if (tug == BiteTug.None)
        {
            painter.Surface(drawList, min, badgeMax, Style.Shape, CornersFor(Style.CardCorner), Style.Field, Style.Edge, Px(1f));
        }
        else
        {
            var pulse = ReducedMotion ? 0f : 0.5f + (0.5f * MathF.Sin((float)Now * 12f));
            painter.Surface(drawList, min, badgeMax, Style.Shape, CornersFor(Style.CardCorner), (color & 0x00FFFFFFu) | 0x40000000u, color, Px(1.5f + pulse));
            Span<char> marks = stackalloc char[3];
            marks.Fill('!');
            using var font = Font(FontRole.Display);
            var size = SafeText.Size(marks[..(int)tug]);
            SafeText.Draw(drawList, min + ((badgeMax - min - size) * 0.5f), color, marks[..(int)tug]);
        }

        // The line: the bite window, the time since the cast, ticks every ten seconds.
        var lineLeft = badgeMax.X + Px(Style.Gap);
        var lineRight = min.X + width - Px(60f);
        var lineY = min.Y + (badge * 0.55f);
        float X(float seconds) => lineLeft + ((lineRight - lineLeft) * Math.Clamp(seconds / MathF.Max(1f, maxSeconds), 0f, 1f));
        drawList.AddRectFilled(new Vector2(lineLeft, lineY - Px(3f)), new Vector2(lineRight, lineY + Px(3f)), Style.Field, Px(3f));
        if (windowStart is { } from && windowEnd is { } to)
        {
            var inWindow = secondsSinceCast >= from && secondsSinceCast <= to;
            drawList.AddRectFilled(new Vector2(X(from), lineY - Px(6f)), new Vector2(X(to), lineY + Px(6f)), inWindow ? Style.House.Fill : Style.HouseSoft, Px(2f));
        }

        drawList.AddRectFilled(new Vector2(lineLeft, lineY - Px(2f)), new Vector2(X(secondsSinceCast), lineY + Px(2f)), Style.Accent.Fill, Px(2f));
        Span<char> text = stackalloc char[12];
        using (Font(FontRole.Small))
        {
            for (var s = 0; s <= maxSeconds; s += 10)
            {
                var x = X(s);
                drawList.AddLine(new Vector2(x, lineY + Px(5f)), new Vector2(x, lineY + Px(8f)), Style.TextFaint, Px(1f));
                s.TryFormat(text, out var w, provider: CultureInfo.InvariantCulture);
                var size = SafeText.Size(text[..w]);
                SafeText.Draw(drawList, new Vector2(x - (size.X * 0.5f), lineY + Px(9f)), Style.TextMuted, text[..w]);
            }
        }

        var markerX = X(secondsSinceCast);
        drawList.AddTriangleFilled(new Vector2(markerX - Px(5f), lineY - Px(12f)), new Vector2(markerX + Px(5f), lineY - Px(12f)), new Vector2(markerX, lineY - Px(4f)), Style.Title);
        secondsSinceCast.TryFormat(text, out var written, "0.0", InterfaceCulture());
        text[written++] = ' ';
        text[written++] = 's';
        using (Font(FontRole.Numeric))
        {
            var size = SafeText.Size(text[..written]);
            SafeText.Draw(drawList, new Vector2(min.X + width - size.X, lineY - (lineHeight * 0.5f)), Style.Title, text[..written]);
        }
    }

    /// <summary>
    /// Inventory slots as in the game's bags: item icons with stack counts and an HQ mark, empty
    /// slots as frames. With <paramref name="highlight"/> the matching items stay bright and the
    /// others are dimmed.
    /// </summary>
    /// <returns>The index of the slot clicked this frame, or -1.</returns>
    public int InventoryGrid(string id, IReadOnlyList<InventorySlot?> slots, int columns = 5, string? highlight = null, float cell = 40f) =>
        InventoryGridCore(id, slots, columns, highlight, cell, [], fit: true);

    /// <summary>
    /// Inventory slots with one slot marked, for example where an item lies: that slot framed in the
    /// accent and every other one dimmed.
    /// </summary>
    /// <returns>The index of the slot clicked this frame, or -1.</returns>
    public int InventoryGrid(string id, IReadOnlyList<InventorySlot?> slots, int columns, int markedSlot, float cell = 40f) =>
        InventoryGridCore(id, slots, columns, null, cell, [markedSlot], fit: true);

    /// <summary>Inventory slots with search, a marked slot and the dimming set as the plugin's players want it.</summary>
    /// <returns>The index of the slot clicked this frame, or -1.</returns>
    public int InventoryGrid(string id, IReadOnlyList<InventorySlot?> slots, InventoryGridOptions options)
    {
        gridDimming = options.Dimming;
        try
        {
            return options.MarkedSlot >= 0
                ? InventoryGridCore(id, slots, options.Columns, null, options.Cell, [options.MarkedSlot], fit: true)
                : InventoryGridCore(id, slots, options.Columns, options.Highlight, options.Cell, [], fit: true);
        }
        finally
        {
            gridDimming = InventoryDimming.Default;
        }
    }

    // The slot right-clicked in the grid drawn last, or -1, for a slot's menu.
    private int gridRightClicked = -1;

    // The dimming of the grid drawn now, in percent, and whether it dims although none of its own
    // slots is marked (a bag beside the one holding the item sought).
    private int gridDimming = InventoryDimming.Default;
    private bool gridDimAll;

    /// <summary>
    /// An alpha between <paramref name="lit"/> and <paramref name="dimmedAtDefault"/> (the look at the
    /// default dimming), scaled by the dimming set, so the default keeps exactly today's look.
    /// </summary>
    private float DimAlpha(float lit, float dimmedAtDefault)
    {
        var scale = Math.Clamp(gridDimming, 0, 100) / (float)InventoryDimming.Default;
        return Math.Clamp(lit + ((dimmedAtDefault - lit) * scale), 0f, 1f);
    }

    private static uint White(float alpha) => ((uint)MathF.Round(alpha * 255f) << 24) | 0x00FFFFFFu;

    /// <summary>The grid; <paramref name="fit"/> lets it shrink to a narrow page, never in a tooltip.</summary>
    private int InventoryGridCore(string id, IReadOnlyList<InventorySlot?> slots, int columns, string? highlight, float cell, ReadOnlySpan<int> marks, bool fit, int minRows = 0)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(slots);
        ThrowIfClosed();
        columns = Math.Max(1, columns);
        var gap = Px(3f);

        // Slots keep the game's size: they shrink to fit a narrow page, but never in a tooltip,
        // which sizes itself to what is drawn, and never below a readable size.
        var side = Px(cell);
        if (fit && tooltipDepth == 0)
        {
            side = MathF.Min(side, (AvailableWidth() - ((columns - 1) * gap)) / columns);
        }

        side = MathF.Max(side, Px(fit ? 32f : 20f));
        // At least minRows rows, the missing ones empty, so a short bag fills the raster beside it.
        var rows = Math.Max(minRows, (slots.Count + columns - 1) / columns);
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2((columns * (side + gap)) - gap, MathF.Max(1f, (rows * (side + gap)) - gap)));
        var hovered = ImGui.IsItemHovered();
        var clickedNow = ImGui.IsItemClicked();
        var mouse = ImGui.GetIO().MousePos;
        var drawList = ImGui.GetWindowDrawList();
        var searching = !string.IsNullOrWhiteSpace(highlight);
        var marking = !marks.IsEmpty || gridDimAll;
        gridRightClicked = -1;
        var clicked = -1;
        Span<char> text = stackalloc char[8];

        // The game's look: rounded tiles, an empty slot sunk into the panel, the item's icon with
        // rounded corners and a light edge on top, the count large and outlined in the slot's corner.
        var rounding = side * 0.14f;
        var small = side < Px(34f);
        for (var i = 0; i < rows * columns; i++)
        {
            var at = min + new Vector2((i % columns) * (side + gap), (i / columns) * (side + gap));
            var max = at + new Vector2(side);
            var over = hovered && mouse.X >= at.X && mouse.X < max.X && mouse.Y >= at.Y && mouse.Y < max.Y;
            if ((i < slots.Count ? slots[i] : null) is not { } slot)
            {
                drawList.AddRectFilled(at, max, Style.Field, rounding);
                drawList.AddLine(at + new Vector2(rounding, Px(1f)), new Vector2(max.X - rounding, at.Y + Px(1f)), PackedColor.Fade(0xFF000000u, 0.35f), Px(1.5f));
                drawList.AddRect(at, max, over ? Style.Edge : PackedColor.Fade(Style.Rule, 0.8f), rounding, ImDrawFlags.None, Px(1f));
                continue;
            }

            var match = marking ? marks.Contains(i) : !searching || slot.Name.Contains(highlight!.Trim(), StringComparison.CurrentCultureIgnoreCase);
            var lit = match || (!marking && !searching);
            var tint = lit ? 0xFFFFFFFFu : White(DimAlpha(1f, 0.25f));
            drawList.AddRectFilled(at, max, Style.Field, rounding);
            if (TryGameIcon(slot.IconId, true, out var handle))
            {
                drawList.AddImageRounded(handle, at + new Vector2(Px(1f)), max - new Vector2(Px(1f)), Vector2.Zero, Vector2.One, tint, rounding);
            }
            else
            {
                Glyphs.Diamond(drawList, at + new Vector2(side * 0.3f), side * 0.4f, Style.TextFaint, filled: false, Px(1f));
            }

            // The icon's frame: dark around it, a light line along its top, as on the game's items.
            drawList.AddRect(at, max, PackedColor.Fade(0xFF000000u, lit ? 0.55f : DimAlpha(0.55f, 0.3f)), rounding, ImDrawFlags.None, Px(1.5f));
            drawList.AddLine(at + new Vector2(rounding, Px(1.5f)), new Vector2(max.X - rounding, at.Y + Px(1.5f)), PackedColor.Fade(0xFFFFFFFFu, lit ? 0.35f : DimAlpha(0.35f, 0.12f)), Px(1f));
            if (slot.HighQuality)
            {
                var d = side * 0.24f;
                var hq = new Vector2(max.X - d - Px(3f), at.Y + Px(3f));
                Glyphs.Diamond(drawList, hq - new Vector2(Px(1f)), d + Px(2f), 0xC0000000u, filled: true, 1f);
                Glyphs.Diamond(drawList, hq, d, lit ? 0xFFFFFFFFu : White(DimAlpha(1f, 0.5f)), filled: true, 1f);
            }
            else if (slot.Collectable)
            {
                // The game's collectable mark in the same corner: a ring around a dot.
                var d = side * 0.26f;
                var c = new Vector2(max.X - (d * 0.5f) - Px(3f), at.Y + (d * 0.5f) + Px(3f));
                var ink = lit ? 0xFFFFFFFFu : White(DimAlpha(1f, 0.5f));
                drawList.AddCircleFilled(c, (d * 0.5f) + Px(1f), 0xC0000000u);
                drawList.AddCircle(c, d * 0.5f, ink, 0, MathF.Max(1f, Px(1.5f)));
                drawList.AddCircleFilled(c, d * 0.18f, ink);
            }

            if (slot.Quantity > 1)
            {
                // The count in the slot's lower right corner, clipped to the slot and scaled to it,
                // so a compact slot still shows its icon under the figures.
                slot.Quantity.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                var fontSize = MathF.Min(ImGui.GetFontSize(), side * 0.4f);
                var size = SafeText.Size(text[..written]) * (fontSize / ImGui.GetFontSize());
                drawList.PushClipRect(at, max, true);
                OutlinedText(drawList, fontSize, max - size - new Vector2(Px(small ? 2f : 3f), Px(small ? 0f : 1f)), lit ? 0xFFFFFFFFu : White(DimAlpha(1f, 0.56f)), text[..written]);
                drawList.PopClipRect();
            }

            if ((searching || marking) && match)
            {
                // The slot sought: a thick frame in the accent around it and a glow outside, so it
                // stands out by shape among dimmed neighbours, not by a thin line.
                drawList.AddRect(at - new Vector2(Px(3f)), max + new Vector2(Px(3f)), PackedColor.Fade(Style.Accent.Fill, 0.35f), rounding + Px(3f), ImDrawFlags.None, Px(4f));
                drawList.AddRect(at - new Vector2(Px(1f)), max + new Vector2(Px(1f)), Style.Accent.Fill, rounding + Px(1f), ImDrawFlags.None, Px(2.5f));
            }

            if (over)
            {
                drawList.AddRect(at, max, Style.HouseText, rounding, ImDrawFlags.None, Px(1.5f));
                if (tooltipDepth == 0)
                {
                    ShowTooltip(slot.Name);
                }

                if (clickedNow)
                {
                    clicked = i;
                }

                if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
                {
                    gridRightClicked = i;
                }
            }
        }

        return clicked;
    }

    /// <summary>
    /// Where an item lies: the item, the bag and the slot as the game counts it, with its row and
    /// column, and the bag drawn at the game's slot size with the slot marked. For a tooltip or a
    /// small dialog, for example on a bait no longer needed, to find it for selling.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="bagName">The bag as the player knows it, for example "Inventory 2" or "Saddlebag".</param>
    /// <param name="bag">The bag's slots in the game's order, null for an empty one.</param>
    /// <param name="slot">The item's slot in <paramref name="bag"/>, from 0.</param>
    /// <param name="columns">The bag's columns as the game shows them; 5 for the inventory.</param>
    public void ItemLocation(string id, string bagName, IReadOnlyList<InventorySlot?> bag, int slot, int columns = 5)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(bagName);
        ArgumentNullException.ThrowIfNull(bag);
        ThrowIfClosed();
        columns = Math.Max(1, columns);
        if (slot >= 0 && slot < bag.Count && bag[slot] is { } item)
        {
            ItemLocationHeader(item, bagName, slot, columns);
        }

        InventoryGridCore(id, bag, columns, null, 44f, [slot], fit: true);
    }

    /// <summary>
    /// Where an item lies, in the layout the player uses in the game: the item, its bag and slot,
    /// and below them one bag, the two side by side that hold it, or all of them row by row, two
    /// side by side, as the game's normal, large and expanded inventory show them, with the
    /// item's slot marked and every other slot dimmed. The plugin passes the layout; it can read it
    /// from the game's inventory size setting.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="bags">The bags in the game's order, each in the order the game's window shows it.</param>
    /// <param name="where">The item's bag and slot.</param>
    /// <param name="options">The layout, the slot size and the dimming.</param>
    public void ItemLocation(string id, IReadOnlyList<InventoryBag> bags, InventoryHit where, ItemLocationOptions options)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(bags);
        ThrowIfClosed();
        if (where.Bag < 0 || where.Bag >= bags.Count)
        {
            return;
        }

        var bag = bags[where.Bag];
        if (where.Slot >= 0 && where.Slot < bag.Slots.Count && bag.Slots[where.Slot] is { } item)
        {
            ItemLocationHeader(item, bag.Name, where.Slot, Math.Max(1, bag.Columns));
        }

        var cell = options.Size switch
        {
            InventorySize.Compact => 26f,
            InventorySize.Medium => 36f,
            _ => 44f,
        };

        var page = options.Layout switch
        {
            InventoryLayout.Two => where.Bag / 2,
            InventoryLayout.All => 0,
            _ => where.Bag,
        };

        locationMark[0] = where;
        var inventory = new InventoryOptions { Size = options.Size, ShowLayoutSwitch = false, Marked = locationMark, Dimming = options.Dimming };
        InventoryHit? clicked = null;
        ImGui.PushID(id);
        InventoryBags(bags, options.Layout, page, cell, inventory, ref clicked);
        ImGui.PopID();
    }

    // The one slot an item location marks, reused every frame (UI-05).
    private readonly InventoryHit[] locationMark = new InventoryHit[1];

    /// <summary>The item's icon and name, and its bag and slot as the game counts them.</summary>
    private void ItemLocationHeader(InventorySlot item, string bagName, int slot, int columns)
    {
        var lineHeight = ImGui.GetTextLineHeight();
        var min = ImGui.GetCursorScreenPos();
        var icon = lineHeight * 1.6f;
        ImGui.Dummy(new Vector2(icon, icon));
        DrawGameIcon(ImGui.GetWindowDrawList(), item.IconId, min, icon, null);
        ImGui.SameLine(0f, Px(Style.SpaceUnit * 3f));
        ImGui.BeginGroup();
        SafeText.Unformatted(item.Name);
        using (Font(FontRole.Small))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, Style.TextSecondary);
            SafeText.Unformatted(ItemPlaceText(bagName, slot, columns));
            ImGui.PopStyleColor();
        }

        ImGui.EndGroup();
        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
    }

    // "Inventory 2, slot 13 (row 3, column 3)" per bag and slot, made once rather than per frame.
    private readonly Dictionary<(string Language, string Bag, int Slot, int Columns), string> itemPlaceTexts = [];

    private string ItemPlaceText(string bagName, int slot, int columns)
    {
        if (!itemPlaceTexts.TryGetValue((host.Texts.Language, bagName, slot, columns), out var text))
        {
            text = string.Format(InterfaceCulture(), host.Texts.ItemPlace, bagName, slot + 1, (slot / columns) + 1, (slot % columns) + 1);
            itemPlaceTexts[(host.Texts.Language, bagName, slot, columns)] = text;
        }

        return text;
    }

    /// <summary>A palette of dyes as colour swatches: the chosen one ringed, the name on hover.</summary>
    /// <returns>True on the frame the choice changed.</returns>
    public bool DyePalette(string id, IReadOnlyList<DyeColor> dyes, ref int selected, float swatch = 24f)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(dyes);
        ThrowIfClosed();
        var side = Px(swatch);
        var gap = Px(4f);
        var perRow = Math.Max(1, (int)((AvailableWidth() + gap) / (side + gap)));
        var rows = (dyes.Count + perRow - 1) / perRow;
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton(id, new Vector2((perRow * (side + gap)) - gap, MathF.Max(1f, (rows * (side + gap)) - gap)));
        var hovered = ImGui.IsItemHovered();
        var clickedNow = ImGui.IsItemClicked();
        var mouse = ImGui.GetIO().MousePos;
        var drawList = ImGui.GetWindowDrawList();
        var changed = false;
        for (var i = 0; i < dyes.Count; i++)
        {
            var at = min + new Vector2((i % perRow) * (side + gap), (i / perRow) * (side + gap));
            var center = at + new Vector2(side * 0.5f);
            var over = hovered && Vector2.Distance(mouse, center) <= side * 0.5f;
            drawList.AddCircleFilled(center, (side * 0.5f) - Px(1f), dyes[i].Color | 0xFF000000u, 24);
            drawList.AddCircle(center, (side * 0.5f) - Px(1f), Style.Edge, 24, Px(1f));
            if (i == selected)
            {
                drawList.AddCircle(center, (side * 0.5f) + Px(1.5f), Style.Title, 24, Px(2f));
            }

            if (over)
            {
                ShowTooltip(dyes[i].Name);
                if (clickedNow)
                {
                    changed = selected != i;
                    selected = i;
                }
            }
        }

        return changed;
    }

    /// <summary>
    /// Retainers in rows: job icon, name, the venture's time left or that it is done, and how full
    /// the inventory is.
    /// </summary>
    public void RetainerList(IReadOnlyList<RetainerInfo> retainers)
    {
        ArgumentNullException.ThrowIfNull(retainers);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var icon = lineHeight + Px(6f);
        var rowHeight = icon + Px(Style.SpaceUnit * 3f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, retainers.Count * rowHeight));
        var drawList = ImGui.GetWindowDrawList();
        Span<char> text = stackalloc char[16];
        var now = DateTimeOffset.Now;
        var fillWidth = MathF.Min(Px(110f), width * 0.25f);
        for (var i = 0; i < retainers.Count; i++)
        {
            var retainer = retainers[i];
            var top = min.Y + (i * rowHeight);
            var textY = top + ((rowHeight - lineHeight) * 0.5f);
            DrawGameIcon(drawList, 62100 + retainer.JobId, new Vector2(min.X, top + ((rowHeight - icon) * 0.5f)), icon, null);
            SafeText.Draw(drawList, new Vector2(min.X + icon + Px(Style.SpaceUnit * 3f), textY), Style.Text, retainer.Name);

            // Inventory fill, at the right.
            var fillMin = new Vector2(min.X + width - fillWidth, top + (rowHeight * 0.5f) + Px(4f));
            var share = retainer.Capacity <= 0 ? 0f : Math.Clamp(retainer.Items / (float)retainer.Capacity, 0f, 1f);
            drawList.AddRectFilled(fillMin, fillMin + new Vector2(fillWidth, Px(4f)), Style.Field, Px(2f));
            drawList.AddRectFilled(fillMin, fillMin + new Vector2(fillWidth * share, Px(4f)), share > 0.9f ? Style.Danger.Fill : Style.Accent.Fill, Px(2f));
            using (Font(FontRole.Small))
            {
                retainer.Items.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                text[written++] = '/';
                retainer.Capacity.TryFormat(text[written..], out var w, provider: CultureInfo.InvariantCulture);
                written += w;
                var size = SafeText.Size(text[..written]);
                SafeText.Draw(drawList, new Vector2(min.X + width - size.X, fillMin.Y - size.Y - Px(2f)), Style.TextMuted, text[..written]);
            }

            // The venture, between name and fill.
            var ventureRight = min.X + width - fillWidth - Px(Style.Gap);
            if (retainer.VentureDone is { } done)
            {
                var left = done - now;
                using var font = Font(FontRole.Numeric);
                if (left <= TimeSpan.Zero)
                {
                    var label = host.Texts.VentureDone;
                    var size = SafeText.Size(label);
                    SafeText.Draw(drawList, new Vector2(ventureRight - size.X, textY), Style.Ok.Text, label);
                    var mark = lineHeight * 0.7f;
                    Glyphs.Check(drawList, new Vector2(ventureRight - size.X - mark - Px(4f), textY + ((lineHeight - mark) * 0.5f)), mark, Style.Ok.Text, Px(1.6f));
                }
                else
                {
                    var written = Durations.Format(left, text);
                    var size = SafeText.Size(text[..written]);
                    SafeText.Draw(drawList, new Vector2(ventureRight - size.X, textY), Style.TextSecondary, text[..written]);
                    var mark = lineHeight * 0.7f;
                    Glyphs.Clock(drawList, new Vector2(ventureRight - size.X - mark - Px(4f), textY + ((lineHeight - mark) * 0.5f)), mark, Style.TextMuted, Px(1.3f));
                }
            }

            drawList.AddLine(new Vector2(min.X, top + rowHeight), new Vector2(min.X + width, top + rowHeight), Style.Rule, Px(1f));
        }
    }

    /// <summary>
    /// The game's resets as one line each with the time left: daily (15:00 UTC), weekly (Tuesday
    /// 08:00 UTC) and the Grand Company deliveries (20:00 UTC).
    /// </summary>
    public void ResetTimers()
    {
        ThrowIfClosed();
        var now = DateTimeOffset.UtcNow;
        ResetLine(host.Texts.ResetDaily, ResetTimes.NextDaily(now) - now);
        ResetLine(host.Texts.ResetWeekly, ResetTimes.NextWeekly(now) - now);
        ResetLine(host.Texts.ResetGrandCompany, ResetTimes.NextGrandCompany(now) - now);
    }

    /// <summary>
    /// A duty as a card: its icon, name and kind, the level and item level needed, the party, the
    /// time limit and the rewards.
    /// </summary>
    /// <returns>True on the frame it was clicked.</returns>
    public bool DutyCard(string id, DutyInfo duty)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(duty);
        ThrowIfClosed();
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var pad = Px(Style.SpaceUnit * 3f);
        var icon = (lineHeight * 2f) + Px(Style.SpaceUnit);
        var height = (pad * 2f) + icon + Px(Style.SpaceUnit * 2f) + lineHeight;
        var min = ImGui.GetCursorScreenPos();
        var clicked = Clickable(id, new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        painter.Surface(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner), hovered ? Style.Card : Style.Field, hovered ? Style.HouseText : Style.CardLine, Px(1f));
        var iconMin = min + new Vector2(pad);
        DrawGameIcon(drawList, duty.IconId, iconMin, icon, null);
        var textX = iconMin.X + icon + Px(Style.SpaceUnit * 3f);
        SafeText.Draw(drawList, new Vector2(textX, iconMin.Y), Style.Title, duty.Name);
        Span<char> text = stackalloc char[48];
        using (Font(FontRole.Small))
        {
            SafeText.Draw(drawList, new Vector2(textX, iconMin.Y + lineHeight + Px(2f)), Style.TextMuted, duty.Category);

            // Level and item level at the top right.
            var written = 0;
            if (duty.Level > 0)
            {
                written = Compose(text, host.Texts.LevelShort, duty.Level);
            }

            if (duty.ItemLevel > 0)
            {
                if (written > 0)
                {
                    text[written++] = ' ';
                    text[written++] = '·';
                    text[written++] = ' ';
                }

                written += Compose(text[written..], host.Texts.ItemLevelShort, duty.ItemLevel);
            }

            var size = SafeText.Size(text[..written]);
            SafeText.Draw(drawList, new Vector2(min.X + width - pad - size.X, iconMin.Y + Px(2f)), Style.HouseText, text[..written]);

            if (duty.TimeLimit is { } limit)
            {
                var w = Durations.Format(limit, text);
                var limitSize = SafeText.Size(text[..w]);
                var at = new Vector2(min.X + width - pad - limitSize.X, iconMin.Y + lineHeight + Px(2f));
                SafeText.Draw(drawList, at, Style.TextMuted, text[..w]);
                var mark = ImGui.GetTextLineHeight() * 0.8f;
                Glyphs.Clock(drawList, at - new Vector2(mark + Px(4f), -Px(1f)), mark, Style.TextMuted, Px(1.2f));
            }
        }

        // The bottom line: party on the left, rewards on the right.
        var bottomY = iconMin.Y + icon + Px(Style.SpaceUnit * 2f);
        var (tanks, healers, damage) = duty.Party;
        var x = min.X + pad;
        var slot = lineHeight * 0.9f;
        void Role(int count, uint color)
        {
            for (var i = 0; i < count; i++)
            {
                drawList.AddRectFilled(new Vector2(x, bottomY), new Vector2(x + slot, bottomY + slot), color, Px(2f));
                x += slot + Px(2f);
            }

            x += Px(Style.SpaceUnit * 2f);
        }

        Role(tanks, TankColor);
        Role(healers, HealerColor);
        Role(damage, DamageColor);
        var rewardX = min.X + width - pad - lineHeight;
        for (var i = duty.Rewards.Count - 1; i >= 0; i--)
        {
            DrawGameIcon(drawList, duty.Rewards[i], new Vector2(rewardX, bottomY - Px(2f)), lineHeight, null);
            rewardX -= lineHeight + Px(3f);
        }

        return clicked;
    }

    private void ResetLine(string label, TimeSpan left)
    {
        var width = AvailableWidth();
        var lineHeight = ImGui.GetTextLineHeight();
        var rowHeight = lineHeight + Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(width, rowHeight));
        var drawList = ImGui.GetWindowDrawList();
        var y = min.Y + ((rowHeight - lineHeight) * 0.5f);
        SafeText.Draw(drawList, new Vector2(min.X, y), Style.TextSecondary, label);

        // Days and hours for a long wait, hours, minutes and seconds below a day.
        Span<char> text = stackalloc char[24];
        var written = 0;
        if (left.TotalDays >= 1)
        {
            left.Days.TryFormat(text, out written, provider: CultureInfo.InvariantCulture);
            text[written++] = 'd';
            text[written++] = ' ';
            left.Hours.TryFormat(text[written..], out var h, provider: CultureInfo.InvariantCulture);
            written += h;
            text[written++] = 'h';
        }
        else
        {
            written = Durations.Format(left, text);
        }

        using var font = Font(FontRole.Numeric);
        var size = SafeText.Size(text[..written]);
        var soon = left.TotalHours < 1;
        SafeText.Draw(drawList, new Vector2(min.X + width - size.X, y), soon ? Style.Wait.Text : Style.Title, text[..written]);
        drawList.AddLine(new Vector2(min.X, min.Y + rowHeight), new Vector2(min.X + width, min.Y + rowHeight), Style.Rule, Px(1f));
    }
}
