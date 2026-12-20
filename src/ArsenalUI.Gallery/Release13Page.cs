using ArsenalUI.Core.Notes;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>Everything new or changed in 1.3, in one place, to check it in the game.</summary>
internal sealed class Release13Page
{
    private const string NotesJson = """
        {
          "versions": [
            {
              "version": "1.3.0", "date": "20.12.2026",
              "summary": "The newest version stands open.",
              "added": ["Older versions fold into rows with version and date."],
              "fixed": ["The card inside a folded version does not repeat them."]
            },
            { "version": "1.2.0", "date": "13.12.2026", "added": ["A folded version opens to its notes."] },
            { "version": "1.1.0", "date": "29.11.2026", "changed": ["Each older version is a row of its own."] }
          ]
        }
        """;

    private static readonly IReadOnlyList<ReleaseNote> Notes = ReleaseNotes.Parse(NotesJson, out _);

    private static readonly InventorySlot?[] Bag =
    [
        new InventorySlot(27023, "Versatile Lure", 12), new InventorySlot(27004, "Moth Pupa", 99), null, new InventorySlot(27002, "Lugworm", 3), null,
        new InventorySlot(4869, "Merlthor Goby", 7, true), null, new InventorySlot(27005, "Little Wobbler", 156), new InventorySlot(5057, "Iron Ore", 99), null,
        null, new InventorySlot(27007, "Glowworm", 24), null, null, new InventorySlot(5111, "Earth Shard", 999),
        null, null, null, new InventorySlot(4850, "Raw Kyanite", 2), null,
    ];

    private static readonly InventoryBag[] Bags =
    [
        new("Inventory 1", Fill(0)), new("Inventory 2", Fill(1)), new("Inventory 3", Fill(2)), new("Inventory 4", Fill(3)),
    ];

    private static readonly InventoryHit[] WhereTheLureLies = [new(1, 7), new(3, 12)];

    private readonly ArsenalWindow window;
    private readonly InventoryView mainView = new() { Layout = InventoryLayout.All };
    private readonly InventoryView popoverView = new() { Layout = InventoryLayout.Two };
    private readonly InventoryView tooltipView = new() { Layout = InventoryLayout.One, Bag = 1 };
    private string search = string.Empty;
    private AccountState account = new(AccountStatus.Connected) { AccountName = "Rotti Puppe" };

    public Release13Page(ArsenalWindow window) => this.window = window;

    /// <summary>A bag of 35 slots with a few items, different per bag.</summary>
    private static InventorySlot?[] Fill(int bag)
    {
        uint[] icons = [27023, 27004, 27002, 4869, 27005, 5057, 27007, 5111, 4850];
        string[] names = ["Versatile Lure", "Moth Pupa", "Lugworm", "Merlthor Goby", "Little Wobbler", "Iron Ore", "Glowworm", "Earth Shard", "Raw Kyanite"];
        var slots = new InventorySlot?[35];
        for (var i = 0; i < slots.Length; i++)
        {
            if ((i * 7 + bag * 3) % 4 == 0)
            {
                var k = (i + bag) % icons.Length;
                slots[i] = new InventorySlot(icons[k], names[k], 1 + ((i * 13 + bag) % 120), k == 3);
            }
        }

        if (bag == 1)
        {
            slots[7] = new InventorySlot(27023, "Versatile Lure", 12);
        }

        return slots;
    }

    public void Draw(ArFrame ar)
    {
        ar.Display("New in 1.3", "The addendum of Eorzea Arsenal and Complete Fishbook's A-10.");

        using (ar.Card("What's new with older versions folded"))
        {
            ar.WhatsNew(Notes, "1.2.0", 1);
        }

        ar.Gap();
        using (ar.Card("The navigation rail"))
        {
            ar.Paragraph("The book button in the title bar shows a page without an entry: no entry is lit and the rail stays where it is scrolled. The entry \"Report a problem\" at the end of the rail acts and leaves the page as it is.");
        }

        ar.Gap();
        using (ar.Card("Account connection"))
        {
            switch (ar.AccountConnect("##account13", account))
            {
                case AccountAction.Disconnect:
                    account = new AccountState(AccountStatus.Disconnected);
                    window.ShowToast("Disconnected.", ToastKind.Info);
                    break;
                case AccountAction.Connect:
                    account = new AccountState(AccountStatus.Connected) { AccountName = "Rotti Puppe" };
                    break;
            }

            ar.Caption("Disconnecting is a real button in the danger colour and asks a second click.");
        }

        ar.Gap();
        using (ar.Card("Where an item lies"))
        {
            ar.ItemLocation("##where13", "Inventory 2", Bag, 7);
            ar.Space(Spacing.Section);
            ImGui.Button("Hover a bait no longer needed");
            if (ar.BeginRichTooltip(420f))
            {
                ar.ItemLocation("##where-tooltip", "Inventory 2", Bag, 7);
                ar.EndRichTooltip();
            }
        }

        ar.Gap();
        using (ar.Card("Inventory"))
        {
            ImGui.PushItemWidth(ar.Px(260f));
            ar.SearchField("##inventory-search", ref search, "Light up items by name");
            ImGui.PopItemWidth();
            var hit = ar.Inventory("##main", Bags, mainView, new InventoryOptions
            {
                Highlight = search.Length > 0 ? search : null,
                ContextMenu = slot =>
                {
                    if (ar.MenuItem("Sell", Dalamud.Interface.FontAwesomeIcon.Coins))
                    {
                        window.ShowToast("Sell from bag " + (slot.Bag + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ".", ToastKind.Info);
                    }

                    ar.MenuItem("Move to the saddlebag", Dalamud.Interface.FontAwesomeIcon.ArrowRight);
                    ar.MenuSeparator();
                    ar.MenuItem("Discard", Dalamud.Interface.FontAwesomeIcon.Trash, danger: true);
                },
            });
            if (hit is { } slot)
            {
                window.ShowToast("Bag " + (slot.Bag + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", slot " + (slot.Slot + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + ".", ToastKind.Info);
            }

            ar.Caption("Large, in a window: switch between one, two and all bags, right-click an item for its menu.");
            ar.Space(Spacing.Section);
            ar.Button("Medium, in a popover (click)", ButtonKind.Tonal);
            if (ar.BeginPopover("##inventory-popover"))
            {
                ar.Inventory("##popover", Bags, popoverView, new InventoryOptions { Size = InventorySize.Medium, Marked = WhereTheLureLies });
                ar.EndPopover();
            }

            ImGui.SameLine();
            ar.Button("Compact, in a tooltip (hover)", ButtonKind.Tonal);
            if (ar.BeginRichTooltip(520f))
            {
                ar.Inventory("##tooltip", Bags, tooltipView, new InventoryOptions { Size = InventorySize.Compact, ShowLayoutSwitch = false, Marked = WhereTheLureLies });
                ar.EndRichTooltip();
            }
        }
    }
}
