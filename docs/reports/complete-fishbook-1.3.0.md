# Report for Complete Fishbook: ArsenalUI 1.3.0

The answer to A-10 in `docs/upstream/arsenalui.md` of the Complete Fishbook repository.

| Item | Result | API |
|---|---|---|
| A-10 Where an item lies | Done as a component: the item, the bag and the slot as the game counts it with row and column ("Inventory 2, slot 8 (row 2, column 3)"), and the bag at 44 pixels a slot with the item's slot framed in the accent and glowing, the others dimmed. Works in a tooltip and in a small dialog. | `ar.ItemLocation(id, bagName, bag, slot, columns)` |
| `InventoryGrid` faults | The tiny grid was a fault: it shrank to the width of the tooltip it sat in; it now keeps its size there and never goes below 32 px. Counts ran into each other for the same reason and are now clipped to their slot. The lit slot is now a thick accent frame with a glow. | `ar.InventoryGrid(id, slots, columns, markedSlot)` |
| Missing icons | Not a fault of the grid: without `ui.Textures` set the library has no texture service and draws empty frames. Check that the plugin sets `ui.Textures = textures` and passes item icon ids (not item ids). | `ui.Textures` |
| Marking the slot in the game's inventory window | Not done: it needs the node trees of the normal, large and expanded inventory layouts; it would belong in `ArsenalUI.GameUi` and waits for a need the tooltip does not meet. | |

The plugin's bag tooltip goes back on with `ItemLocation`.

Also new in 1.3.0, at the owner's wish: `ar.Inventory(id, bags, view, options)`, the whole
inventory as the game shows it (one, two or all bags, in three sizes), with marked slots and a
menu per item; `ItemLocation` stays the small answer for one item. It follows the game's look and layouts,
with key items and the crystal table on tabs of their own when the plugin passes them.

## A-11, the inventory as the player sees it (answered for 1.3.0-preview.2)

| Wish | Answer | Public API |
| --- | --- | --- |
| The view as in the game | Done: a second `ItemLocation` takes all the bags and the item's bag and slot, and shows one bag, the two side by side that hold it, or all four row by row (A-12), as the game's normal, large and expanded inventory; the item's slot marked, every other slot of every bag shown dimmed. The plugin passes the layout: the library reads nothing from the game itself (it has no game services of its own outside `ArsenalUI.GameUi`), and the plugin already reads the game's inventory for the bags and their display order. It can take the layout from the game's inventory size setting. | `ar.ItemLocation(id, bags, new InventoryHit(bag, slot), new ItemLocationOptions { Layout = InventoryLayout.All, Size = InventorySize.Compact })` |
| The marks as in the game | Done for what helps finding an item: high quality (as before) and collectable, `InventorySlot.Collectable`, drawn in the slot's corner where the game puts it. Other marks the game draws (for example an item in use by a retainer or set) do not tell one stack from another and are left out. | `new InventorySlot(icon, name, count) { Collectable = true }` |
| Dimming in percent | Done: 0 to 100, default 75 (today's look exactly), on `InventoryGridOptions`, `ItemLocationOptions` and `InventoryOptions`; `InventoryDimming.Default` for a plugin's setting. | `Dimming = 60` |

What Complete Fishbook passes: the four bags in display order (it does so already), the item's bag and slot, the layout from the player's inventory size setting, `Collectable` from the item's flags, and the dimming its players set.

## A-12, the expanded inventory row by row (answered for 1.3.0-preview.3)

| Item | Answer | Public API |
| --- | --- | --- |
| A-12 Bags of the expanded inventory | Done: `InventoryLayout.All` puts the bags row by row, 1 and 2 at the top, 3 and 4 below, the same pairs as the large view, wherever it is drawn (`ItemLocation`, `Inventory`); its documentation says so. Nothing changes for the plugin. | automatic |

## A-13, title button tooltips and the launcher menu's header (answered for 1.3.0-preview.8)

| Item | Answer | Public API |
| --- | --- | --- |
| A title button's tooltip twice | Done: shown once, by the title button itself, for every plugin title button, folded or not. | automatic |
| The launcher menu's header is the hover text | Done: the header is the launcher's own `Title`, by default the plugin's name from its manifest, so the hover text can have as many lines as the plugin wants; `MenuHeader` keeps to the first line and cuts it with "..." where the menu is narrower. | `launcher.Title = "Complete Fishbook"` (optional) |
