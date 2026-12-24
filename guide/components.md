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

## More inputs

| Call | Notes |
|---|---|
| `ar.Checkbox("Label", ref value)` | A box in the theme's shape with a tick. |
| `ar.RadioGroup("id", ref index, items, horizontal: true)` | One of several, marked with the Arsenal diamond. |
| `ar.RangeSlider("Level", ref low, ref high, 1, 100)` | Two knobs that cannot pass each other. |
| `ar.TagInput("Weather", tags, suggestions, "hint")` | Chips in a field, a cross to remove, suggestions while typing; without suggestions Enter adds anything. |
| `ar.AutoComplete("Bait", ref text, items)` | Closest matches beneath the field; returns true when one is taken. |
| `ar.ColorField("Colour", ref vector4)` | A swatch with its hex code; the picker offers the theme's colours. |
| `ar.TextArea("Notes", ref text, 2000, lines: 4)` | Several lines. |
| `ar.HotkeyField("Open", ref hotkey)` | Click and press keys; Escape cancels, Backspace clears. `hotkey.IsPressed()` checks it. |
| `ar.Kbd("Ctrl")`, `ar.Keys(hotkey)` | Key caps in text. |
| `ar.EorzeaClock()`, `ar.EorzeaWindow("Bite window", ref start, ref end)` | The Eorzea time; a window of Eorzean hours dragged on a 24-hour strip. |

Fields take an `error:` sentence that draws a red edge and a line with a mark beneath.

## Filters

Options are `FilterOption(label, icon, gameIcon) { Count = 412, ShortText = "FSH" }`.

| Call | Notes |
|---|---|
| `ar.FilterChips("id", options, flags)` | Several at once, with icons and counts; "Clear filters" at the end. |
| `ar.ChoiceChips("id", options, ref index)` | Exactly one. |
| `ar.TriStateChips("id", options, states)` | No matter, only these (tick), not these (cross, struck through). |
| `ar.IconToggleGrid("id", options, flags, 40)` | Icon tiles that toggle; the label as a tooltip. |
| `ar.JobPicker("id", selectedJobIds, JobGroups.All)` | The game's jobs by role, with all and none for everything offered and per role; names in the library's language. `Core.Game.Jobs` holds the list. |
| `ar.MultiSelect("Bait", options, flags, "Any bait")` | A dropdown with checkboxes, a search, all and none. |
| `ar.ActiveFilters("id", labels)` | The filters in force as removable chips; returns the index removed, or -2 for all. |

## Layout and navigation

| Call | Notes |
|---|---|
| `if (ar.Section("Title", badge: "6")) { ... }` | Collapsible; its state is kept. |
| `using (var grid = ar.Grid("id", 240)) { grid.Cell(); ... }` | As many columns as fit. |
| `using (var split = ar.Split("id", 0.4f)) { ...; split.Next(); ... }` | Two panes with a draggable divider. |
| `ar.Divider("Older entries")` | A line, with an optional label. |
| `ar.Breadcrumbs("id", path)` | Returns the step clicked, or -1. |
| `ar.Pagination("id", ref page, pageCount)` | Pages with previous and next; long runs fold. |
| `ar.MenuButton("Sort", "##menu")`, `ar.SplitButton("Start", "##more")` | Open the menu beneath them. |
| `if (ar.BeginMenu("##menu")) { ar.MenuItem(...); ar.MenuSeparator(); ar.EndMenu(); }` | Entries with icon, shortcut text, danger and disabled states. |
| `if (ar.BeginContextMenu("##row")) { ... ar.EndMenu(); }` | After an item: opens on a right click. |

## Display, more

| Call | Notes |
|---|---|
| `ar.GameIcon(iconId)` | Needs `ui.Textures = textureProvider`; a placeholder otherwise. |
| `ar.ListItem("Title", "subtitle", icon, gameIcon, "trailing", selected)` | A list row; returns true on click. |
| `ar.StatTile("Fish caught", "1,284", "+12 today", true, series)` | A figure with a change and a sparkline. |
| `ar.Sparkline(values)`, `ar.BarChart("id", values, labels)` | Small charts. |
| `ar.Gauge(0.91f, "Log")` | A half circle with the share. |
| `ar.Timeline(entries)` | Time, title and text along a line with state markers. |
| `ar.Countdown(remaining, "label")` | In the house colour in its last minute. |
| `ar.Heatmap("id", columns, values, columnLabels, rowLabels)` | Cells filled by value. |
| `ar.Skeleton(3)`, `ar.Spinner()` | Loading states; still under reduced motion. |
| `ar.Callout("Title", "Text", CalloutKind.Warning)` | A notice in the content. |

## Jobs and items

All draw game icons when the host has `ui.Textures`; without, a placeholder or the job's
abbreviation.

| Call | Notes |
|---|---|
| `ar.JobBadge(18, showName: true, level: 100)` | A job's icon, abbreviation or name, and level. |
| `ar.JobIcons([19, 21, 32], 24, max: 7)` | Small job icons in a row, the rest as "+3"; names on hover. |
| `ar.JobLevel(18, 100)` | A job with its level as a bar; the house colour at the maximum. |
| `ar.ItemLabel(iconId, "Name", quantity: 3, highQuality: true)` | An item on one line with its icon, the high-quality mark and the quantity. |
| `ar.IconLabel("Text", icon, gameIcon)` | Any icon with a text. |
| `ar.IconTile(iconId, "Caption", "sub", quantity, selected, owned)` | A tile for collection grids; dimmed when not owned. |
| `ar.IconStack(iconIds, 28, max: 6)` | Overlapping icons for a party or a reward set. |

## Eorzea

| Call | Notes |
|---|---|
| `ar.WeatherForecast(slots)` | Periods with Eorzean start hour, icon and name; the current one marked. `Core.Time.EorzeaWeather.Forecast` fills the periods from a zone's rate table. |
| `ar.WeatherBadge(iconId, name)` | A weather on one line. |
| `ar.MapLink("Zone", x, y)` | Returns true on click; open the map from the plugin. |
| `ar.Currency(iconId, amount, max, "Poetics")` | With a cap, a bar; the house colour when full. |
| `ar.GearSlots("id", pieces)` | Two columns and the soul crystal as in the character window; returns the slot clicked. |
| `ar.Ingredient(iconId, "Iron Ore", have, need)` | A tick when there is enough, a clock when not. |
| `ar.TimeWindow("Fish", start, end, iconId)` | In, left with a running bar, or ended. |
| `ar.CharacterCard("Name", "World", jobId, level)` | For retainers, alts and party members. |

## Interaction

| Call | Notes |
|---|---|
| `ar.ReorderList("id", items, item => item.Name)` | Drag the grip to reorder; the list changes in place. |
| `if (ar.TreeNode("Zone", icon, count)) { ar.TreeLeaf("Spot", selected); ar.TreePop(); }` | A tree with open state kept. |
| `ar.VirtualList("id", count, rowHeight, height, (i, ar) => ...)` | Thousands of rows; only those in view are drawn. Cache the delegate. |
| `ar.Favorite("##fav", ref on)` | A star in the house colour. |
| `ar.InlineEdit("id", ref text)` | Double-click to edit; Enter keeps, Escape drops. |
| `var step = ar.BeginWizard("id", steps); ...; ar.EndWizard("id", steps.Count, canContinue)` | Steps, content, Back and Next or Finish. |
| `ar.Kanban("id", columns, items, columnOf, move, title, subtitle)` | Cards dragged between columns. |
| `window.ShowBulkBar(count, actions, clear)` | Call each frame while something is selected. |

## Game HUD

| Call | Notes |
|---|---|
| `ar.ActionSlot("id", iconId, cooldown, secondsLeft, charges, "1")` | A hotbar slot; returns true on a click. |
| `ar.StatusEffects(effects)` | Buffs and debuffs with time, stacks, the name on hover. |
| `ar.ItemCard(item)` / `ar.ItemTooltip(item)` | The game's item tooltip, as a card or on hover of the previous element. |
| `ar.EorzeaDial(windows)` | A 24-hour dial with time windows on the ring. |
| `ar.MarketPrice("World", nq, hq, trend)` | Prices in gil with the change. |
| `ar.PartyList(members)` | Job icon, name, level, health. |
| `ar.MapView("id", texturePath, markers)` | Pan, zoom, markers; returns the clicked marker. |

## Content

| Call | Notes |
|---|---|
| `ar.LineChart("id", series, labels)` | Axes with round ticks, tooltip under the pointer. |
| `ar.MarkdownText(text)` | Headings, lists, quotes, rules, bold, emphasis, code, links. |
| `ar.Checklist("id", items, done)` | "3 of 5 done" and ticking rows. |
| `window.ToggleShortcuts()` | The shortcut list; the ? key does the same. |
| `ar.CopyField("id", text)` | Text with a copy button. |
| `ar.HighlightedText(text, query)` | The matched letters in the accent. |
| `ar.StackedBar("id", values, labels)` | Shares in one bar with a legend. |
| `ar.CountUp("id", value)` | Counts to a new value. |
| `ar.IconToolbar("id", items, ref selected)` | Icon buttons, one chosen. |
| `ar.ImageGallery("id", images)` | Thumbnails, one large on a click. |
| `ar.UndoBar("id", history, apply)` | Undo, redo, history; Ctrl+Z, Ctrl+Y. |
| `ar.StarRating("id", ref rating)` | Stars, a click on the value clears it. |

## Gathering and crafting

| Call | Notes |
|---|---|
| `ar.GatheringSchedule(entries)` | Windows on a 24-hour line, the time now, when each opens. |
| `ar.RecipeTree(Recipes.Expand(recipe), have)` | Totals through every level; `Recipes.Materials` sums the bottom. |
| `ar.CollectionGrid("id", entries)` | Missing dimmed, a count; returns the clicked entry. |
| `ar.MateriaSlots(slots)` | Filled, empty, overmeld. |
| `ar.ItemLink(item)` | A chip in running text with the item card on hover. |
| `ar.TimePicker("Alarm", ref h, ref m, eorzea: true)` | Hour and minute; Eorzean with the next real time. |
| `ar.CraftRotation("id", steps)` | Numbered actions; drag to move, right-click to remove. |
| `ar.ResourceBar("GP", 650, 950, 100)` | A gauge with marks. |
| `ar.RoleSlots(1, 1, 1, 1, 1, 2)` | Taken and open places per role. |
| `ar.RadarChart("id", axes, series)` | Shapes over spokes. |
| `ar.GroupedBarChart("id", categories, series)` / `ar.HorizontalBars(values, labels)` | Bars with axes; a ranking. |
| `ar.CompareView(LineDiff.Compare(before, after))` | Side by side, changes marked. |
| `ar.SettingsSearch("id", ref query)` ... `ar.SettingsSearchEnd()` | Leaves out setting rows that do not match. |

## Tools

| Call | Notes |
|---|---|
| `ar.BiteIndicator(tug, seconds, 15, 25)` | Tug marks and the bite window on a line. |
| `ar.InventoryGrid("id", slots, 7, search)` | Bag slots; returns the clicked index. |
| `ar.LogView("id", logBuffer)` | Levels, search, follows new lines. |
| `ar.HoldButton("Delete")` | Acts after being held. |
| `ar.CooldownButton("Refresh", 5f)` | Rests after a click. |
| `ar.ResetTimers()` | Daily, weekly, Grand Company. |
| `ar.RetainerList(retainers)` | Venture and inventory per retainer. |
| `ar.DyePalette("id", dyes, ref selected)` | Colour swatches. |
| `ar.DutyCard("id", duty)` | Level, item level, party, time, rewards. |
| `ar.JsonView("id", json)` | Data as a tree. |
| `ar.DateField("Date", ref date)` | The calendar as a dropdown. |
| `ar.BusyOverlay(busy)` | After a card: dimmed with a spinner. |
| `ar.AreaChart("id", low, high, middle, labels)` | A band and a line. |

## Workshop

| Call | Notes |
|---|---|
| `class MyOverlay : ArsenalOverlay` | A frameless window for the game screen; `Locked`, `BackgroundOpacity`. |
| `ar.AlarmList("id", alarms)` | Eorzean alarms with switch, next time, sound, remove. |
| `ar.DiagnosticsPanel(extra, log)` | Versions and settings, copied for a bug report. |
| `ar.FateCard("id", fate)` / `ar.WeatherChange(...)` | A FATE row; a weather change chip. |
| `window.ShowProgress("key", text, share)` / `window.ShowBanner(text)` | A toast with progress; a strip over the content. |
| `ar.HuntTracker(marks)` | Spawn window per mark. |
| `ar.MacroEditor("Macro", ref text)` | The game's limits, waits, a preview. |
| `ar.CoordinateField("Flag", ref coords)` | Reads pasted coordinates. |
| `ar.GatheringNode(node)` / `ar.TeleportList(...)` | A node's items; aetherytes with favourites. |
| `ar.ChatLine(channel, sender, text)` | A chat message. |
| `ar.GlamourSlots(pieces)` / `ar.PartyFinderListing(...)` | Glamour with dyes; a listing. |
| `ar.IconPicker("Icon", ref icon)` / `ar.GameIconBrowser(...)` | Choose a FontAwesome or game icon. |
| `ar.PropertyGrid(settingsObject)` | Editors for an object's properties. |
| `ar.Carousel("id", count, drawPage)` | Pages to leaf through. |
| `ar.TokenSearch("id", ref query, keys)` | Filters as chips. |
| `ar.FormErrors(errors)` with `ar.FormAnchor("key")` | Errors that scroll to their field. |
| `ar.DocumentTabs("id", tabs, ref index)` | Closable, movable tabs. |
| `ar.FloatingActions("id", actions)` | A round button that fans out actions. |

## Plugin kit

| Call | Notes |
|---|---|
| `ReleaseNotes.Parse(json, out error)` + `ar.WhatsNew(notes, lastSeen)` | Sections New, Changed, Fixed, Removed. |
| `ar.DependencyPanel(dependencies)` | Other plugins and how to fix them. |
| `using (ar.DependsOn(enabled, reason))` | Indented, greyed settings. |
| `ar.TextScaleSetting(label, ref scale)` + `ui.TextScale` | The plugin's own text size. |
| `table.Row(selected, progress, dimmed, pinned)` | Greyed and pinned rows. |
| `ar.Select(selection, key, order)` / `ar.SelectAllShortcut(...)` | Click, Ctrl, Shift, Ctrl+A over `MultiSelection`. |
| `ar.SavedViews("id", views, state)` | Named filter sets. |
| `ar.CompassNeedle(angle)` | Points to a target. |
| `ar.GameTile("id", icon, marks)` / `ar.TileGrid(count, draw)` | Icon tiles with marks, laid out. |
| `ar.TileStrip("id", count, draw, pinnedRight: 2)` | A scrolling strip. |
| `ar.LayeredIcon(base, fill, overlay)` | An icon from layers. |
| `ar.StageTrack("id", stages, names)` | Stages held, ticked, missing. |
| `ar.Calendar("id", ref day, date => colours)` + `ar.CalendarLegend(...)` | Coloured marks. |
| `ar.AvailabilityGrid("id", slots, days)` | Mark half hours by dragging. |
| `ar.MitigationTimeline("id", mechanics, lanes, seconds)` | A plan over time. |
| `ar.SourcingSteps(steps)` | How to get an item. |
| `ar.AccountConnect("id", state)` / `ar.SecretField(...)` | Device-code connection; an API key. |
| `ar.ArmButton("Delete")` | Asks with a second click. |

## Everyday

| Call | Notes |
|---|---|
| `table.CellStar(ref fav)`, `CellIcon`, `CellButton`, `CellCheckbox`, `CellProgress`, `CellContent()` | Controls inside table cells. |
| `ar.SaveWhenSettled("config", changed)` | True once, when the player lets go. |
| `ar.TimeAgo(moment, "Last sync")` | "5 min ago", exact time on hover. |
| `ar.Button(label, ar.BlockText(gameState.Check()))` | Greyed with the reason. |
| `if (ar.BeginRichTooltip()) { ...; ar.EndRichTooltip(); }` | Any components in a tooltip. |
| `launcher.RightClick`, `launcher.Dimmed`, `serverEntry.RightClick` | Automation toggles. |
| `window.FitHeightToContent = true` | Height follows the content. |
| `messenger.PrintWithLink(...)` / `PrintItem(...)` | Clickable chat lines. |
| `ar.MenuItem(label, gameIcon, selected)` | Menu rows with game icons. |
| `ar.GroupedReorder("id", groups, text)` | Lists per group with a reset. |
| `ar.Picture(texture, size, maxHeight)` | A loaded image. |
| `ar.ConsentPanel("id", items)` | What may be shared, with examples. |

## New in 1.2

| Call | Notes |
|---|---|
| `ar.RowText(text)`, `ar.Value("6/11")` | Text and values on a row of controls, on the controls' centre line; values in the figure face. Every inline control shares `ar.ControlHeight`. |
| `ar.Space(Spacing.Tight / Item / Section)` | A step of the theme's spacing scale; headings, sections and progress bars keep it themselves. |
| `ar.Link("Help", LinkKind.Help)`, `LinkKind.External`, `LinkKind.Internal`, or with any icon | A link always has an icon; one link colour everywhere. |
| `ar.Button(label, FontAwesomeIcon.Sync, kind, enabled, description)` | A button with an icon and a description on hover. |
| `ar.ProgressBar(share, "6/11", "11/11")` | The value at the right of the bar, its column as wide as the widest value. |
| `ar.Legend(entries)` | Symbols and what they mean, in a quiet frame; never reacts to the pointer. |
| `ar.StateLine(BadgeState.Partly, text)` | A sentence led by a state's icon, wrapping beneath itself. `BadgeState.Partly` is new. |
| `ar.Callout(text, CalloutKind.Info)` | A notice without a title. |
| `ar.ListItem(new ListEntry(title) { Opens = true, Count = 3, GameIcon = id })` | A row that wraps, centres on a large icon, shows a chevron when it opens something, and is one item for hover and context menus. |
| `ar.SettingRow(label, description, help)`, `ar.SettingAction("Test")`, `ar.SettingTextField(...)`, `ar.LauncherSettings(launcher)` | Help after the name; child rows keep the parent's control column; an action on the row; a text setting; the launcher's settings ready-made. |
| `ar.IsSearchingSettings`, `using (ar.SettingsBlock("keywords")) { ... }` | While the settings are searched only matching rows and blocks show; cards without a match and empty sections stay away. |
| `ar.LogView(id, log, new LogViewOptions { NewestFirst = true, AllowClear = true })` | Selectable lines (click, Shift, drag, Ctrl+C), wrapping, tinted warnings and errors, level toggles with a tick, a search hint, copy and a clear that asks twice. |
| `ar.Picker("Item##id", ref index, items, hint, categories)` | A choice out of a long list: search, category chips, icons and second lines, keyboard. |
| `using (ar.Flow()) { using (ar.FlowBlock("Set")) { ... } }` | Labelled blocks side by side that wrap on a narrow window. |
| `ar.DialogButtons("Save", "Cancel", enabled)` | The pair that ends a dialog; `ConfirmDialog(..., confirmEnabled)` greys its confirm. |
| `ar.ArmButton(label, enabled, seconds, kind)` | Keeps its size when armed. |
| `ar.BeginMenu`, `ar.MenuHeader`, `ar.MenuCheck`, `ar.BeginSubmenu` | Menus in the window frame's look, with a header, check entries and submenus. |
| `ar.MitigationTimeline(id, mechanics, lanes, seconds, new MitTimelineOptions { Vertical = true, Phases = phases })` | Both directions, phases, names that never overlap, times before the pull, a colour per `MechanicKind`. |
| `ar.GearSlots(id, pieces, new GearSlotsOptions { States = ..., ContextMenu = ... })`, `ar.GearCompare(id, current, target, match)` | States, tooltips and a menu per slot; two sets compared slot by slot. |
| `ar.SourcingSteps(steps, minWidth)` with `Done`, `Unavailable`, `Counts` | Done without a count, no longer possible, several counts; a width floor in tooltips. |
| `ar.SetCalendarMonth`, `ar.SetCalendarRange`, `ar.SeriesColor(i)` | The calendar fills the width; its month set and limited from outside; the colour sequence of marks. |
| `ar.Carousel(id, count, draw, new CarouselOptions())`, `ar.SetCarouselPage` | As tall as the page or scrolling, stops at the ends unless it wraps, the page set from outside. |
| `ar.AvailabilityGrid(..., readOnly: true)` | Shown, not edited. |
| `using (ar.AlignEnd("id")) { ... }`, `ar.GroupGap()` | The rest of a line flush right; a wider gap between groups, for toolbars. |

## Visuals

| Call | Notes |
|---|---|
| `ar.DonutChart("id", values, labels, "980", pie: false)` | A ring or pie with a legend. |
| `ar.Calendar("id", ref selectedDay, date => marks)` | A month, weeks from Monday, today outlined, marks as dots. |
| `ar.Compare("Item level", "690", "710", 20)` | Before, after and the change, coloured by better or worse. |
| `ar.Achievement("Title", "Text", unlocked, icon, unlockedAt: when)` | Locked ones dimmed with a lock; a fresh unlock shines. |
| `ar.StatusDot(StatusKind.Online, "label")` | Each status has its own shape. |
| `window.Celebrate()` | Confetti over the window for a milestone. |

## Overlays

| Call | Notes |
|---|---|
| `if (ar.BeginPopover("id", onHover: false)) { ...; ar.EndPopover(); }` | A panel at the previous element. |
| `window.OpenDrawer("Title", ar => ...)` | A panel sliding in from the right; Escape or a click outside closes it. |
| `window.ShowToast(text, kind, seconds, "Undo", undo)` | A toast with an action; it waits while hovered. |
| `window.ShowNotificationCenter = true` | A bell in the title bar with the last thirty toasts. |
| `ar.TourTarget("id")`, `window.StartTour(steps)` | A guided tour over marked elements. |

## Stock ImGui widgets

Inside a frame scope, ImGui's own widgets are coloured by the theme as well. They are the fallback
for anything ArsenalUI has no component for, and they will not match the components exactly.

## New in 1.3

| Call | Notes |
|---|---|
| `ar.WhatsNew(notes, lastSeen, openNewest: 1)` | Older versions folded into rows with version and date. |
| `ar.ItemLocation(id, "Inventory 2", bag, slot)` | Where an item lies: bag, slot, row and column, and the bag with the slot marked; works in a tooltip. |
| `ar.InventoryGrid(id, slots, columns, markedSlot)` | One slot marked, the others dimmed. |
| `ar.AccountConnect(id, state)` | Disconnecting is a danger button that asks a second click. |
| `ar.Inventory(id, bags, view, new InventoryOptions { Size = InventorySize.Compact, ContextMenu = ... })` | The inventory as the game lays it out: one bag with a tab each, two side by side, or all in two columns, switched by the player and kept in `view`; key items (`KeyItems`) and the crystal table (`Crystals`, 18 slots: fire, ice, wind, earth, lightning, water, each shard, crystal, cluster) on tabs of their own; large in a window, medium in a popover, compact in a tooltip; a menu per item for an inventory of your own. |
| `ar.Symbol(FontAwesomeIcon.ArrowRight)` | A symbol inline on the centre line, for example between an item and what it becomes. |
| `ar.SettingRow(label, null, help, wideControl: true)` | The control starts right after the name and takes the row; `SettingTextField` does this. |
| `ar.ConsentPanel(id, items, descriptionsAsHelp: false)` | Descriptions as a line under the name instead of behind "?". |
| `ar.Value(have, need)` | "3 of 7": numbers in the figure face, grouped for the language, the word in the body face. |
| `ar.DateField(label, ref date, 160f)` | A date field at a width of its own, for example in a `Flow`. |
| `ar.FlowBlock(label)` | As wide as its content; a width given is that of the controls inside. |
| `window.FitToContent = new ContentFit { MinHeight = 120f, MaxScreenShare = 0.6f }` | A small dialog fits its content within limits and scrolls beyond them. |
| `BadgeState.Owned`, `BadgeState.Best` | A box for "owned, not in use", a dash for "already the best"; also as `LegendSymbol`. |
| `LegendSymbol.StageHeld`, `StageTicked`, `StageMissing` | A legend for a stage track with the track's own marks. |
| `ar.GearCompare(id, worn, aimed, new GearCompareOptions { OnClick = ... })` | Rows react only with a click handler; the off-hand row only when needed (`ShowEmptyOffHand`). |
| `new MitTimelineOptions { Phases = phases, PhaseTimes = true }` | Times counted from each phase's start (`MitMechanic.Phase`, `MitAction.Phase`, `MitPhase.Length`): all phases on one timeline. |
| `if (ar.BeginCompanion(id, pos, new Vector2(0, 1), 280f, "Best in slot")) { ...; ar.EndCompanion(); }` | A window the plugin places beside the game's interface every frame, in the frame of tooltips and popovers. |
| `ar.SegmentedControl("##answer", ref answer, items)` with `int? answer` | An answer that can be taken back: none chosen while null, a click on the chosen segment clears it. |
| `using (ar.Beside()) { ... }` after `ImGui.SameLine()` | Several lines beside a taller item, centred on it as one block. |
| `new TableColumn("Boss") { Fit = true }`, `{ Width = 70f }` | A column as wide as its widest cell, or fixed; the rest goes to the weighted columns. |
| `ar.FlowBlock("##month", 0f, "from-month")` | A block without a caption line, its width kept under its own id. |
| `ar.BeginCompanion(id, pos, pivot, 300f, title, outerWidth: true)` | The width given is the whole window's, to match the game's tooltip. |
| `new MitTimelineOptions { Vertical = true, Height = 0f }` | A vertical timeline down to the bottom of the room left. |
| `ar.ItemLocation(id, bags, where, new ItemLocationOptions { Layout = InventoryLayout.All })` | Where an item lies, in the player's inventory layout; the plugin passes the layout. |
| `new InventorySlot(icon, name, count) { Collectable = true }` | The collectable mark in the slot's corner. |
| `Dimming = 60` on `InventoryGridOptions`, `ItemLocationOptions`, `InventoryOptions` | How strongly the other slots are dimmed, in percent; 75 by default. |
| `LegendEntry.FromState(BadgeState.Partly, "Partly", StateMarkStyle.Disc)` | A legend entry drawn by the state's own code; `FromStage`, `FromIcon`, `FromGameIcon`, `FromDrawing` for the rest. |
| `using (ar.SameWidth("actions")) { ar.Button(...); ... }` | Buttons under each other at the widest one's width. |
| `ar.StageTrack(id, stages, new StageTrackOptions { Collapse = true, CollapseFrom = 3 })` | A track that keeps to its room: shorter lines, done stages collapsed, smaller stages, then its own scrollbar. |
| `ar.Calendar(id, ref day, marks, new CalendarOptions { DimPast = true })` | The days before today muted, still clickable. |
| `new GearCompareOptions { SlotName = slot => MyNames[slot] }` | The plugin's own slot names; null for the library's. |
| `ar.SettingAction("Sync again", enabled: false)` | An action that cannot be used now; components inside `ImGui.BeginDisabled` look disabled as well. |
