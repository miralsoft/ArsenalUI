using System.Globalization;
using System.Numerics;
using ArsenalUI.Core.Colors;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>How many bags an <see cref="ArFrame.Inventory"/> shows at once, as the game's inventory settings do.</summary>
public enum InventoryLayout
{
    /// <summary>One bag, a tab for each, as the game's normal inventory.</summary>
    One,

    /// <summary>Two bags side by side, a tab for each pair, as the game's large inventory.</summary>
    Two,

    /// <summary>Every bag at once, row by row, two side by side (bags 1 and 2 at the top), as the game's expanded inventory.</summary>
    All,
}

/// <summary>How large an <see cref="ArFrame.Inventory"/> draws its slots.</summary>
public enum InventorySize
{
    /// <summary>The game's slot size, for a main window.</summary>
    Large,

    /// <summary>A little smaller, for a side column, a popover or a dialog.</summary>
    Medium,

    /// <summary>Small, for a tooltip.</summary>
    Compact,
}

/// <summary>One bag of an <see cref="ArFrame.Inventory"/>.</summary>
/// <param name="Name">The bag as the player knows it, for example "Inventory 1" or "Saddlebag"; shown on hover of its tab.</param>
/// <param name="Slots">Its slots in the game's order, null for an empty one.</param>
/// <param name="Columns">Its columns as the game shows them; 5 for the inventory.</param>
public readonly record struct InventoryBag(string Name, IReadOnlyList<InventorySlot?> Slots, int Columns = 5);

/// <summary>A slot of an <see cref="ArFrame.Inventory"/>: which bag and which place in it.</summary>
/// <param name="Bag">The bag's index in the list given, or <see cref="KeyItems"/> or <see cref="Crystals"/>.</param>
/// <param name="Slot">The slot in that bag, from 0.</param>
public readonly record struct InventoryHit(int Bag, int Slot)
{
    /// <summary>The bag index of the key items.</summary>
    public const int KeyItems = -1;

    /// <summary>The bag index of the crystals; the slot is element times three plus the size.</summary>
    public const int Crystals = -2;
}

/// <summary>What the player chose in an <see cref="ArFrame.Inventory"/>: kept in the plugin's configuration if it wants.</summary>
public sealed class InventoryView
{
    /// <summary>How many bags show at once.</summary>
    public InventoryLayout Layout { get; set; } = InventoryLayout.One;

    /// <summary>The tab shown.</summary>
    public int Tab { get; set; }
}

/// <summary>How an <see cref="ArFrame.Inventory"/> is drawn and what it offers.</summary>
public readonly struct InventoryOptions
{
    /// <summary>The defaults: the game's slot size, the layout switch shown, nothing marked.</summary>
    public InventoryOptions()
    {
    }

    /// <summary>The size of the slots.</summary>
    public InventorySize Size { get; init; } = InventorySize.Large;

    /// <summary>Whether the switch between one, two and all bags is shown; off for a fixed view, for example in a tooltip.</summary>
    public bool ShowLayoutSwitch { get; init; } = true;

    /// <summary>The key items, as a bag of their own with its own tab; null for none.</summary>
    public InventoryBag? KeyItems { get; init; }

    /// <summary>
    /// The crystals, eighteen entries: for fire, ice, wind, earth, lightning and water in turn the
    /// shard, the crystal and the cluster; drawn as the game's table with its own tab. Null for none.
    /// </summary>
    public IReadOnlyList<InventorySlot?>? Crystals { get; init; }

    /// <summary>A name to search: matching items stay bright, the rest are dimmed; null for none.</summary>
    public string? Highlight { get; init; }

    /// <summary>Slots to mark, for example where an item lies: framed in the accent, the rest dimmed; null for none.</summary>
    public IReadOnlyList<InventoryHit>? Marked { get; init; }

    /// <summary>How strongly slots that are not searched for or marked are dimmed, in percent; see <see cref="InventoryDimming"/>.</summary>
    public int Dimming { get; init; } = InventoryDimming.Default;

    /// <summary>Draws the entries of a slot's menu, opened by a right-click on an item, with the menu components; null for no menu.</summary>
    public Action<InventoryHit>? ContextMenu { get; init; }
}

public sealed partial class ArFrame
{
    // The pages a tab can show: a page of bags from 0 up, or one of these.
    private const int KeyItemsPage = -1;
    private const int CrystalsPage = -2;
    private const int KeyAndCrystalsPage = -3;

    private InventoryHit inventoryMenuSlot;

    /// <summary>
    /// The inventory as the game shows it: one bag with a tab for each, two side by side, or all
    /// row by row with two side by side, as the player switches; key items and crystals on
    /// tabs of their own as in the game. Each slot has its item's icon, count and HQ mark, its name
    /// on hover, and the plugin's menu on a right-click. Large in a window, smaller in a popover,
    /// dialog or tooltip.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="bags">The bags, for example the four of the inventory, or a retainer's.</param>
    /// <param name="view">The layout and the tab shown; changed by the player.</param>
    /// <param name="options">Size, key items, crystals, marks, search and the slot menu.</param>
    /// <returns>The slot clicked this frame, or null.</returns>
    public InventoryHit? Inventory(string id, IReadOnlyList<InventoryBag> bags, InventoryView view, InventoryOptions options)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(bags);
        ArgumentNullException.ThrowIfNull(view);
        ThrowIfClosed();
        if (bags.Count == 0)
        {
            return null;
        }

        var cell = options.Size switch
        {
            InventorySize.Compact => 26f,
            InventorySize.Medium => 36f,
            _ => 44f,
        };

        ImGui.PushID(id);
        if (options.ShowLayoutSwitch && bags.Count > 1)
        {
            var index = (int)view.Layout;
            if (SegmentedControl("##layout", ref index, host.Texts.InventoryLayouts))
            {
                view.Layout = (InventoryLayout)index;
                view.Tab = 0;
            }
        }

        // The tabs, in the game's order for each layout.
        Span<int> pages = stackalloc int[24];
        var count = InventoryPages(bags.Count, view.Layout, options, pages);
        view.Tab = Math.Clamp(view.Tab, 0, count - 1);
        var tab = view.Tab;
        if (count > 1 && InventoryTabs(pages[..count], view.Layout, bags, ref tab))
        {
            view.Tab = tab;
        }

        InventoryHit? clicked = null;
        var page = pages[view.Tab];
        var gap = Px(Style.SpaceUnit * 3f);
        switch (page)
        {
            case KeyItemsPage when options.KeyItems is { } keyItems:
                InventoryBagGrid(keyItems, InventoryHit.KeyItems, cell, options, ref clicked, BagRows(bags[0]));
                break;
            case CrystalsPage when options.Crystals is { } crystals:
                CrystalTable(crystals, cell);
                break;
            case KeyAndCrystalsPage:
                ImGui.BeginGroup();
                if (options.KeyItems is { } keys)
                {
                    InventoryBagGrid(keys, InventoryHit.KeyItems, cell, options, ref clicked, BagRows(bags[0]));
                }

                ImGui.EndGroup();
                if (options.Crystals is { } table)
                {
                    ImGui.SameLine(0f, gap);
                    CrystalTable(table, cell);
                }

                break;
            default:
                InventoryBags(bags, view.Layout, page, cell, options, ref clicked);
                break;
        }

        if (options.ContextMenu is { } menu && BeginMenu("##slot-menu"))
        {
            var slot = inventoryMenuSlot;
            var bag = slot.Bag == InventoryHit.KeyItems ? options.KeyItems : slot.Bag >= 0 && slot.Bag < bags.Count ? bags[slot.Bag] : null;
            if (bag is { } open && slot.Slot < open.Slots.Count && open.Slots[slot.Slot] is { } item)
            {
                MenuHeader(item.Name);
            }

            menu(slot);
            EndMenu();
        }

        ImGui.PopID();
        return clicked;
    }

    /// <summary>The pages of the tabs: bag pages, then key items and crystals as the game orders them.</summary>
    private static int InventoryPages(int bagCount, InventoryLayout layout, InventoryOptions options, Span<int> pages)
    {
        var count = 0;
        var keys = options.KeyItems is not null;
        var crystals = options.Crystals is not null;
        switch (layout)
        {
            case InventoryLayout.All:
                pages[count++] = 0;
                if (keys || crystals)
                {
                    pages[count++] = KeyAndCrystalsPage;
                }

                return count;
            case InventoryLayout.Two:
                for (var p = 0; p < (bagCount + 1) / 2 && count < pages.Length - 2; p++)
                {
                    pages[count++] = p;
                }

                if (keys)
                {
                    pages[count++] = KeyItemsPage;
                }

                if (crystals)
                {
                    pages[count++] = CrystalsPage;
                }

                return count;
            default:
                for (var b = 0; b < bagCount && count < pages.Length - 2; b++)
                {
                    pages[count++] = b;
                }

                if (crystals)
                {
                    pages[count++] = CrystalsPage;
                }

                if (keys)
                {
                    pages[count++] = KeyItemsPage;
                }

                return count;
        }
    }

    /// <summary>The bags of a page: one, two side by side, or all row by row, two side by side.</summary>
    private void InventoryBags(IReadOnlyList<InventoryBag> bags, InventoryLayout layout, int page, float cell, InventoryOptions options, ref InventoryHit? clicked)
    {
        var across = Px(Style.SpaceUnit * 3f);
        var down = Px(Style.SpaceUnit * 2f);
        switch (layout)
        {
            case InventoryLayout.One:
                InventoryBagGrid(bags[Math.Clamp(page, 0, bags.Count - 1)], page, cell, options, ref clicked);
                break;
            case InventoryLayout.Two:
                for (var n = 0; n < 2 && (page * 2) + n < bags.Count; n++)
                {
                    if (n > 0)
                    {
                        ImGui.SameLine(0f, across);
                    }

                    ImGui.BeginGroup();
                    InventoryBagGrid(bags[(page * 2) + n], (page * 2) + n, cell, options, ref clicked);
                    ImGui.EndGroup();
                }

                break;
            default:
                // Row by row as the game's expanded inventory: bags 1 and 2 at the top, 3 and 4
                // below, the same pairs as the large inventory.
                for (var row = 0; row * 2 < bags.Count; row++)
                {
                    if (row > 0)
                    {
                        ImGui.Dummy(new Vector2(0f, down - ImGui.GetStyle().ItemSpacing.Y));
                    }

                    for (var n = 0; n < 2 && (row * 2) + n < bags.Count; n++)
                    {
                        if (n > 0)
                        {
                            ImGui.SameLine(0f, across);
                        }

                        ImGui.BeginGroup();
                        InventoryBagGrid(bags[(row * 2) + n], (row * 2) + n, cell, options, ref clicked);
                        ImGui.EndGroup();
                    }
                }

                break;
        }
    }

    /// <summary>The rows of a bag as the game shows it.</summary>
    private static int BagRows(InventoryBag bag) => (bag.Slots.Count + Math.Max(1, bag.Columns) - 1) / Math.Max(1, bag.Columns);

    /// <summary>One bag as the game draws it, filled with empty rows up to minRows so it keeps the raster of the bags.</summary>
    private void InventoryBagGrid(InventoryBag bag, int index, float cell, InventoryOptions options, ref InventoryHit? clicked, int minRows = 0)
    {
        Span<int> marks = stackalloc int[64];
        var count = 0;
        if (options.Marked is { } marked)
        {
            for (var m = 0; m < marked.Count && count < marks.Length; m++)
            {
                if (marked[m].Bag == index)
                {
                    marks[count++] = marked[m].Slot;
                }
            }
        }

        // A bag without the item sought is dimmed like the rest of the bag that holds it.
        ImGui.PushID(index);
        gridDimming = options.Dimming;
        gridDimAll = options.Marked is { Count: > 0 };
        var hit = InventoryGridCore("##bag", bag.Slots, bag.Columns, options.Highlight, cell, marks[..count], fit: false, minRows);
        gridDimming = InventoryDimming.Default;
        gridDimAll = false;
        ImGui.PopID();
        if (hit >= 0)
        {
            clicked = new InventoryHit(index, hit);
        }

        if (gridRightClicked >= 0 && options.ContextMenu is not null)
        {
            inventoryMenuSlot = new InventoryHit(index, gridRightClicked);
            ImGui.OpenPopup("##slot-menu");
        }
    }

    /// <summary>
    /// The crystals as the game's table, in the sizes of the inventory's slots beside it: the
    /// shard, crystal and cluster above their columns, each element's shard at the start of its
    /// row, and the counts in tiles as high as a slot.
    /// </summary>
    private void CrystalTable(IReadOnlyList<InventorySlot?> crystals, float cell)
    {
        var side = Px(cell);
        var gap = Px(3f);
        // Rows on the slots' raster, so the table lines up with the bags beside it, but lighter:
        // the icons and the count tiles smaller than a slot and centred in its row.
        var icon = MathF.Round(side * 0.72f);
        var inset = (side - icon) * 0.5f;
        var box = new Vector2(MathF.Round(side * 1.35f), icon);
        var rounding = icon * 0.2f;
        var rows = Math.Min(6, crystals.Count / 3);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side + gap + (3 * (box.X + gap)) - gap, ((rows + 1) * (side + gap)) - gap));
        var drawList = ImGui.GetWindowDrawList();
        var fontSize = MathF.Min(ImGui.GetFontSize(), icon * 0.55f);
        var scale = fontSize / ImGui.GetFontSize();
        Span<char> text = stackalloc char[12];

        // The column heads: the shard, the crystal and the cluster of the first element.
        for (var c = 0; c < 3 && c < crystals.Count; c++)
        {
            var head = new Vector2(min.X + side + gap + (c * (box.X + gap)) + ((box.X - side) * 0.5f), min.Y);
            if (crystals[c] is { } first && TryGameIcon(first.IconId, true, out var handle))
            {
                drawList.AddImageRounded(handle, head + new Vector2(inset), head + new Vector2(inset + icon), Vector2.Zero, Vector2.One, 0xFFFFFFFFu, rounding);
            }
        }

        for (var r = 0; r < rows; r++)
        {
            var y = min.Y + ((r + 1) * (side + gap));
            if (crystals[r * 3] is { } shard && TryGameIcon(shard.IconId, true, out var rowIcon))
            {
                drawList.AddImageRounded(rowIcon, new Vector2(min.X + inset, y + inset), new Vector2(min.X + inset + icon, y + inset + icon), Vector2.Zero, Vector2.One, 0xFFFFFFFFu, rounding);
            }

            for (var c = 0; c < 3; c++)
            {
                var at = new Vector2(min.X + side + gap + (c * (box.X + gap)), y + inset);
                var hovered = ImGui.IsMouseHoveringRect(at, at + box);
                drawList.AddRectFilled(at, at + box, Style.Field, rounding);
                drawList.AddRect(at, at + box, hovered ? Style.Edge : PackedColor.Fade(Style.Rule, 0.8f), rounding, ImDrawFlags.None, Px(1f));
                var quantity = crystals[(r * 3) + c]?.Quantity ?? 0;
                quantity.TryFormat(text, out var written, provider: CultureInfo.InvariantCulture);
                var size = SafeText.Size(text[..written]) * scale;
                SafeText.Draw(drawList, ImGui.GetFont(), fontSize, new Vector2(at.X + box.X - size.X - Px(Style.SpaceUnit * 2f), at.Y + ((box.Y - size.Y) * 0.5f)), quantity > 0 ? Style.Text : Style.TextFaint, text[..written]);
                if (hovered && crystals[(r * 3) + c] is { } crystal && tooltipDepth == 0)
                {
                    ShowTooltip(crystal.Name);
                }
            }
        }
    }

    /// <summary>The tabs above the inventory, as the game's: numbers for bags, symbols for key items and crystals.</summary>
    private bool InventoryTabs(ReadOnlySpan<int> pages, InventoryLayout layout, IReadOnlyList<InventoryBag> bags, ref int tab)
    {
        var changed = false;
        var height = ImGui.GetFrameHeight();
        var gap = Px(Style.SpaceUnit);
        var width = MathF.Min(Px(140f), (AvailableWidth() - (gap * (pages.Length - 1))) / pages.Length);
        Span<char> label = stackalloc char[8];
        for (var t = 0; t < pages.Length; t++)
        {
            if (t > 0)
            {
                ImGui.SameLine(0f, gap);
            }

            var size = new Vector2(MathF.Max(height, width), height);
            ImGui.AlignTextToFramePadding();
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(t);
            if (Clickable("##tab", size) && t != tab)
            {
                tab = t;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var chosen = t == tab;
            var drawList = ImGui.GetWindowDrawList();
            painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), chosen ? Style.AccentSoft : Style.Card, chosen ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth));
            if (chosen)
            {
                drawList.AddRectFilled(new Vector2(min.X + Px(6f), min.Y + size.Y - Px(2.5f)), new Vector2(min.X + size.X - Px(6f), min.Y + size.Y), Style.Accent.Fill);
            }

            var ink = chosen ? Style.AccentText : hovered ? Style.Text : Style.TextSecondary;
            var centre = min + (size * 0.5f);
            var page = pages[t];
            switch (page)
            {
                case KeyItemsPage:
                    DrawIcon(drawList, FontAwesomeIcon.Key, centre, ink);
                    break;
                case CrystalsPage:
                    DrawIcon(drawList, FontAwesomeIcon.Gem, centre, ink);
                    break;
                case KeyAndCrystalsPage:
                    DrawIcon(drawList, FontAwesomeIcon.Key, centre - new Vector2(height * 0.35f, 0f), ink);
                    DrawIcon(drawList, FontAwesomeIcon.Gem, centre + new Vector2(height * 0.35f, 0f), ink);
                    break;
                default:
                    if (layout == InventoryLayout.All)
                    {
                        DrawIcon(drawList, FontAwesomeIcon.BoxOpen, centre, ink);
                        break;
                    }

                    (page + 1).TryFormat(label, out var written, provider: CultureInfo.InvariantCulture);
                    var textSize = SafeText.Size(label[..written]);
                    SafeText.Draw(drawList, centre - (textSize * 0.5f), ink, label[..written]);
                    break;
            }

            if (hovered && layout == InventoryLayout.One && page >= 0 && page < bags.Count)
            {
                ShowTooltip(bags[page].Name);
            }
        }

        return changed;
    }
}
