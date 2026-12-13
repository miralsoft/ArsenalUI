# Components

Every component is a method on the frame scope `ar` (`using var ar = ui.BeginFrame();`, or the
`ArFrame` an `ArsenalWindow` hands you). Labels follow ImGui's rule: text after `##` is part of the
identifier only. Every state is shown by shape or icon as well as by colour.

## Text and layout

| Call | What it draws |
|---|---|
| `ar.Display("Today", "subtitle")` | A page heading in the display size, with a muted line. |
| `ar.Heading("Filters")` | A section heading with the house-colour tang. |
| `ar.Paragraph(text)` | Wrapping body text in the secondary colour. |
| `ar.Caption(text)` | A small muted line. |
| `ar.Gap()` | The theme's space between cards and sections. |
| `using (ar.Font(FontRole.Heading)) { ... }` | Text in one of the type roles. |
| `using (ar.Card("Title", emphasis: true)) { ... }` | A panel sized to its content, with the theme's ornaments; `emphasis` adds the accent seam and its glint. A card inside a card draws its outline only. |

## Actions

| Call | Notes |
|---|---|
| `ar.Button("Start")` | Returns true when clicked. Kinds: `Fill`, `Tonal`, `House`, `Text`, `Danger`; `enabled: false` removes the fill. |
| `ar.SegmentedControl("view", ref index, items)` | A few exclusive choices side by side. |
| `ar.Tabs("tabs", ref index, items)` | Tabs on a rule with an accent bar under the current one. |

## Input

| Call | Notes |
|---|---|
| `ar.Switch("Label", ref value)` | On and off by the knob's side and a tick; the label is clickable. |
| `ar.Chip("Ocean", ref selected)` | A toggle chip with a tick when on. |
| `ar.FilterChips("places", labels, flags)` | A wrapping row of chips with "Clear filters". |
| `ar.TextField("Name", ref text, 64, "hint")` | Label above the field; focus shows as a heavier accent edge. |
| `ar.SearchField("search", ref text, "Search")` | A magnifier and a clear button. |
| `ar.NumberField("Bait", ref count, 0, 999)` | Whole numbers with minus and plus. |
| `ar.Combo("City", ref index, items)` | A dropdown with a tick on the chosen entry. |
| `ar.Slider("Volume", ref value, 0, 100, "0")` | The value above the track; arrow keys move it. |

## Display

| Call | Notes |
|---|---|
| `ar.Badge("ready", BadgeState.Ok)` | A state marker with its own icon: `Ok`, `Wait`, `Miss`, `Neutral` (grey, never red), `Danger`. `compact: true` sizes it to its text. |
| `ar.NewBadge()` | A small "new" marker in the house colour. |
| `ar.ProgressMeter(0.62f, "Fishing log")` | A bar with the share written out; `segments: 12` for counts. |
| `ar.ProgressRing(0.58f, 64, "7/12")` | A ring with text in the middle. |
| `ar.Steps(names, current)` | Steps as diamonds: done, current, to come. |
| `ar.KeyValue("Place", "Moonlit Shallows")` | One row of a key and value list. |
| `ar.EmptyState("Nothing here", "What to do next.", FontAwesomeIcon.Fish)` | What a view shows when it is empty. |

## Table

```csharp
using (var table = ar.Table("fish", columns, ref sortColumn, ref ascending, bodyHeight: 300))
{
    if (table.SortChanged) { Sort(); }
    foreach (var fish in rows)
    {
        if (table.Row(fish == selected, fish.Progress)) { selected = fish; }
        table.Cell(fish.Name);
        table.CellMuted(fish.Place);
        table.Cell(fish.Minutes);
        table.CellBadge("ready", BadgeState.Ok);
    }
}
```

Columns are `TableColumn("Fish", weight)`, with `Sortable` and `AlignRight`. The table sorts
nothing itself: it tells you when the player clicked a header.

## Feedback

| Call | Notes |
|---|---|
| `ar.Tooltip(text)` | After an item: a themed tooltip while it is hovered. |
| `ar.HelpMarker(text)` | A question mark that explains the item before it. |
| `ar.OpenConfirm("##reset")` then `ar.ConfirmDialog("##reset", title, text, "Reset", destructive: true)` | A modal question; returns `Confirmed`, `Cancelled` or `None`. Call `ConfirmDialog` every frame. |
| `window.ShowToast(text, ToastKind.Warning)` | See [the window shell](window-shell.md). |

## Stock ImGui widgets

Inside a frame scope, ImGui's own widgets are coloured by the theme as well. They are the fallback
for anything ArsenalUI has no component for, and they will not match the components exactly.
