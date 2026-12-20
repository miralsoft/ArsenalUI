using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>How many bags an <see cref="ArFrame.Inventory"/> shows at once, as the game's inventory settings do.</summary>
public enum InventoryLayout
{
    /// <summary>One bag, with tabs to change it, as the game's normal inventory.</summary>
    One,

    /// <summary>Two bags side by side, with tabs for the pair, as the game's large inventory.</summary>
    Two,

    /// <summary>Every bag at once, as the game's expanded inventory.</summary>
    All,
}

/// <summary>How large an <see cref="ArFrame.Inventory"/> draws its slots.</summary>
public enum InventorySize
{
    /// <summary>The game's slot size, for a main window.</summary>
    Large,

    /// <summary>A little smaller, for a side column or a popover.</summary>
    Medium,

    /// <summary>Small, for a dialog or a tooltip.</summary>
    Compact,
}

/// <summary>One bag of an <see cref="ArFrame.Inventory"/>.</summary>
/// <param name="Name">The bag as the player knows it, for example "Inventory 1" or "Saddlebag".</param>
/// <param name="Slots">Its slots in the game's order, null for an empty one.</param>
/// <param name="Columns">Its columns as the game shows them; 5 for the inventory.</param>
public readonly record struct InventoryBag(string Name, IReadOnlyList<InventorySlot?> Slots, int Columns = 5);

/// <summary>A slot of an <see cref="ArFrame.Inventory"/>: which bag and which place in it.</summary>
/// <param name="Bag">The bag's index in the list given.</param>
/// <param name="Slot">The slot in that bag, from 0.</param>
public readonly record struct InventoryHit(int Bag, int Slot);

/// <summary>What the player chose in an <see cref="ArFrame.Inventory"/>: kept in the plugin's configuration if it wants.</summary>
public sealed class InventoryView
{
    /// <summary>How many bags show at once.</summary>
    public InventoryLayout Layout { get; set; } = InventoryLayout.One;

    /// <summary>The bag shown first: the one of the One layout, the first of the pair of the Two layout.</summary>
    public int Bag { get; set; }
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

    /// <summary>A name to search: matching items stay bright, the rest are dimmed; null for none.</summary>
    public string? Highlight { get; init; }

    /// <summary>Slots to mark, for example where an item lies: framed in the accent, the rest dimmed; null for none.</summary>
    public IReadOnlyList<InventoryHit>? Marked { get; init; }

    /// <summary>Draws the entries of a slot's menu, opened by a right-click on an item, with the menu components; null for no menu.</summary>
    public Action<InventoryHit>? ContextMenu { get; init; }
}

public sealed partial class ArFrame
{
    // The slot whose menu is open, kept while the menu is open.
    private InventoryHit inventoryMenuSlot;

    /// <summary>
    /// The inventory as the game shows it: one bag with tabs, two side by side, or all at once, as
    /// the player switches above it; each slot with its item's icon, count and HQ mark, its name
    /// on hover, and the plugin's menu on a right-click. Draw it in a window at the game's size or
    /// in a dialog, popover or tooltip smaller; it never shrinks below its size in a tooltip.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <param name="bags">The bags, for example the four of the inventory, or a saddlebag's two.</param>
    /// <param name="view">The layout and the bag shown; changed by the player's switches.</param>
    /// <param name="options">Size, marks, search and the slot menu.</param>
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
        var layout = bags.Count == 1 ? InventoryLayout.One : view.Layout;
        if (options.ShowLayoutSwitch && bags.Count > 1)
        {
            var index = (int)layout;
            if (SegmentedControl("##layout", ref index, host.Texts.InventoryLayouts))
            {
                view.Layout = layout = (InventoryLayout)index;
            }
        }

        // Which bags show, and the tabs that choose them.
        var shown = layout switch
        {
            InventoryLayout.All => bags.Count,
            InventoryLayout.Two => Math.Min(2, bags.Count),
            _ => 1,
        };
        var first = Math.Clamp(view.Bag, 0, bags.Count - 1);
        if (shown < bags.Count)
        {
            first = (first / shown) * shown;
            var tab = first / shown;
            var tabCount = (bags.Count + shown - 1) / shown;
            Span<int> starts = stackalloc int[Math.Min(tabCount, 16)];
            for (var t = 0; t < starts.Length; t++)
            {
                starts[t] = t * shown;
            }

            if (BagTabs(bags, shown, ref tab, starts))
            {
                view.Bag = first = tab * shown;
            }
        }

        // The bags side by side as far as there is room; in a tooltip, two to a row.
        var side = Px(cell);
        var gap = Px(3f);
        var bagGap = Px(Style.SpaceSection);
        var bagWidth = (bags[first].Columns * (side + gap)) - gap;
        var perRow = tooltipDepth > 0
            ? Math.Min(shown, 2)
            : Math.Clamp((int)((AvailableWidth() + bagGap) / (bagWidth + bagGap)), 1, shown);

        InventoryHit? clicked = null;
        Span<int> marks = stackalloc int[64];
        for (var n = 0; n < shown && first + n < bags.Count; n++)
        {
            var b = first + n;
            var bag = bags[b];
            if (n % perRow != 0)
            {
                ImGui.SameLine(0f, bagGap);
            }

            ImGui.BeginGroup();
            using (Font(FontRole.Small))
            {
                Styled(bag.Name, Style.TextMuted, upper: true);
            }

            var count = 0;
            if (options.Marked is { } marked)
            {
                for (var m = 0; m < marked.Count && count < marks.Length; m++)
                {
                    if (marked[m].Bag == b)
                    {
                        marks[count++] = marked[m].Slot;
                    }
                }
            }

            ImGui.PushID(b);
            var hit = InventoryGridCore("##bag", bag.Slots, bag.Columns, options.Highlight, cell, marks[..count], fit: false);
            ImGui.PopID();
            if (hit >= 0)
            {
                clicked = new InventoryHit(b, hit);
            }

            if (gridRightClicked >= 0 && options.ContextMenu is not null)
            {
                inventoryMenuSlot = new InventoryHit(b, gridRightClicked);
                ImGui.OpenPopup("##slot-menu");
            }

            ImGui.EndGroup();
        }

        if (options.ContextMenu is { } menu && BeginMenu("##slot-menu"))
        {
            var slot = inventoryMenuSlot;
            if (slot.Bag < bags.Count && slot.Slot < bags[slot.Bag].Slots.Count && bags[slot.Bag].Slots[slot.Slot] is { } item)
            {
                MenuHeader(item.Name);
            }

            menu(slot);
            EndMenu();
        }

        ImGui.PopID();
        return clicked;
    }

    /// <summary>The tabs above the bags: the bag's number, or the pair's "1-2".</summary>
    private bool BagTabs(IReadOnlyList<InventoryBag> bags, int shown, ref int tab, ReadOnlySpan<int> starts)
    {
        var changed = false;
        var height = ImGui.GetFrameHeight();
        Span<char> label = stackalloc char[16];
        for (var t = 0; t < starts.Length; t++)
        {
            if (t > 0)
            {
                ImGui.SameLine(0f, Px(Style.SpaceUnit));
            }

            var from = starts[t] + 1;
            var to = Math.Min(starts[t] + shown, bags.Count);
            from.TryFormat(label, out var written);
            if (to > from)
            {
                label[written++] = '-';
                to.TryFormat(label[written..], out var more);
                written += more;
            }

            var text = label[..written];
            var size = new Vector2(MathF.Max(height, ImGui.CalcTextSize(text).X + Px(Style.SpaceUnit * 5f)), height);
            ImGui.AlignTextToFramePadding();
            var min = ImGui.GetCursorScreenPos();
            ImGui.PushID(t);
            if (Clickable("##bag-tab", size) && t != tab)
            {
                tab = t;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            ImGui.PopID();
            var chosen = t == tab;
            var drawList = ImGui.GetWindowDrawList();
            painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), chosen ? Style.AccentSoft : Style.Card, chosen ? Style.Accent.Fill : hovered ? Style.AccentLine : Style.CardLine, Px(Style.LineWidth));
            var textSize = ImGui.CalcTextSize(text);
            drawList.AddText(min + ((size - textSize) * 0.5f), chosen ? Style.AccentText : Style.Text, text);
        }

        return changed;
    }
}
