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

    private readonly ArsenalWindow window;
    private AccountState account = new(AccountStatus.Connected) { AccountName = "Rotti Puppe" };

    public Release13Page(ArsenalWindow window) => this.window = window;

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
    }
}
