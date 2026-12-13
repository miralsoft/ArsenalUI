using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI.Gallery;

/// <summary>Game pieces: action slots, status effects, item cards, the Eorzea dial, prices, party and map.</summary>
internal sealed class GameHudPage
{
    private static readonly StatusEffect[] Effects =
    [
        new(10405, "Gathering Fortune Up", TimeSpan.FromSeconds(42)),
        new(10408, "Patience", TimeSpan.FromSeconds(7)),
        new(10433, "Chum", TimeSpan.FromMinutes(3)),
        new(10412, "Identical Cast", Stacks: 3),
        new(15020, "Weakness", TimeSpan.FromMinutes(4), Debuff: true),
    ];

    private static readonly (int Start, int End)[] Windows = [(4, 8), (16, 20), (22, 2)];

    private static readonly PartyMember[] Party =
    [
        new("Sanaka Sundream", 18, 1f, 100),
        new("Tank Friend", 21, 0.62f, 100),
        new("Healer Friend", 24, 0.31f, 100),
        new("Dps Friend", 38, 0.12f, 100),
    ];

    private static readonly MapMarker[] Markers =
    [
        new(new Vector2(0.32f, 0.41f), "Fishing hole: Costa del Sol", 60465),
        new(new Vector2(0.58f, 0.66f), "Mining spot"),
        new(new Vector2(0.71f, 0.28f), "Aetheryte", 60453),
    ];

    private static readonly ItemCardInfo Rod = new("Rod of the Exarch", 38402, "Fisher's Primary Tool")
    {
        ItemLevel = 710,
        EquipLevel = 100,
        HighQuality = true,
        Rarity = ItemRarity.Rare,
        Stats = [("Gathering", "4,960"), ("Perception", "4,100"), ("GP", "+12")],
        Description = "A rod said to have been carried by a fisher of another world.",
    };

    private static readonly ItemCardInfo Fish = new("Crimson Kelp", 29723, "Seafood")
    {
        Rarity = ItemRarity.Uncommon,
        Description = "A deep red seaweed that grows only in warm, sunlit waters.",
    };

    private readonly ArsenalWindow window;
    private double castAt = -100;
    private int charges = 2;

    public GameHudPage(ArsenalWindow window) => this.window = window;

    public void Draw(ArFrame ar)
    {
        ar.Display("Game HUD", "Action slots, status effects, item cards, the Eorzea dial, market prices, the party and a map.");

        using (ar.Card("Action slots"))
        {
            var since = ar.Now - castAt;
            var cooldown = (float)Math.Clamp(1.0 - (since / 15.0), 0.0, 1.0);
            if (ar.ActionSlot("cast", 1001, cooldown, (float)Math.Max(0.0, 15.0 - since), keybind: "1"))
            {
                if (cooldown <= 0f)
                {
                    castAt = ar.Now;
                }
            }

            ImGui.SameLine();
            if (ar.ActionSlot("hook", 1002, keybind: "2"))
            {
                window.ShowToast("Hook!", ToastKind.Success);
            }

            ImGui.SameLine();
            if (ar.ActionSlot("chum", 1006, charges: charges, keybind: "S+3"))
            {
                charges = charges == 0 ? 2 : charges - 1;
            }

            ImGui.SameLine();
            ar.ActionSlot("missing", 999999, 0.4f, 6f, keybind: "4");
            ar.Caption("Click the first slot for a 15 second cooldown; the third uses a charge. The last one has an icon id the game does not have.");
        }

        ar.Gap();
        using (ar.Card("Status effects"))
        {
            ar.StatusEffects(Effects);
            ar.Caption("Time left below, stacks top right, the debuff framed; under 10 seconds in red.");
        }

        ar.Gap();
        using (var grid = ar.Grid("items", 320f))
        {
            grid.Cell();
            using (ar.Card("Item card"))
            {
                ar.ItemCard(Rod);
            }

            grid.Cell();
            using (ar.Card("Item tooltip"))
            {
                ar.Paragraph("Hover the names:");
                ar.Button(Rod.Name, ButtonKind.Text);
                ar.ItemTooltip(Rod);
                ar.Button(Fish.Name, ButtonKind.Text);
                ar.ItemTooltip(Fish);
            }
        }

        ar.Gap();
        using (var grid = ar.Grid("clock", 300f))
        {
            grid.Cell();
            using (ar.Card("Eorzea dial"))
            {
                ar.EorzeaDial(Windows);
                ar.Caption("Fish windows 4-8, 16-20 and 22-2 on the ring; the open one is bright.");
            }

            grid.Cell();
            using (ar.Card("Party"))
            {
                ar.PartyList(Party);
            }
        }

        ar.Gap();
        using (ar.Card("Market prices"))
        {
            ar.MarketPrice("Shiva", 12400, 15800, 4.5f);
            ar.MarketPrice("Odin", 11950, 15100, -2.1f);
            ar.MarketPrice("Twintania", 13100);
        }

        ar.Gap();
        using (ar.Card("Map"))
        {
            if (ar.MapView("map", "ui/map/s1f1/00/s1f100_m.tex", Markers) is { } marker)
            {
                window.ShowToast(marker.Label);
            }

            ar.Caption("Drag to pan, scroll to zoom, double-click to reset; click a marker.");
        }
    }
}
