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
