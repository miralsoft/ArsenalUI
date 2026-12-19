# Report for Eorzea Arsenal: ArsenalUI 1.2.0

The answer to `docs/agents/prompts/arsenalui-1-2-0.md` and `arsenalui-gaps-2-0.md` in the Eorzea
Arsenal repository, item by item: done, changed differently (how), or not done (why), with the
public names the plugin adapts to. Everything is on the branch `release/1.2.0` and in the gallery's
page "New in 1.2". Nothing has been seen in the game yet.

## A. Foundations

| Item | Result | API |
|---|---|---|
| A1 One centre line per row | Done. Every inline control (button, switch, chip, segmented control, combo, fields, level chips) has one height and sets the row's centre line; badges and values after a taller item centre on it. Text *before* a control cannot be moved after it is drawn: use `RowText` there. Rows with a game icon centre their text block on it (`ListItem`). | `ar.ControlHeight`, `ar.RowText(text)`, `ar.Value(text)` |
| A2 Spacing scale | Done. Tokens `space.tight`, `space.item` (the item spacing), `space.section`; headings and sections keep the section step before them, a progress meter keeps air beneath. | `ar.Space(Spacing.Tight / Item / Section)` |
| A3 Hand cursor | Done for every clickable element, title bar buttons, tabs, chips, nav items, calendar days, stage steps and the search field's clear cross included. Plain list rows and table rows that only select keep the arrow; a row that opens something says so with `Opens`. A legend never reacts. | automatic |
| A4 Link with icon | Done. A link always has an icon; one colour for every link and text button. | `ar.Link(label, LinkKind.External / Help / Internal, tooltip)`, `ar.Link(label, FontAwesomeIcon, tooltip)` |
| A5 Font size | Done. Body follows Dalamud's size times `type.scale` (Arsenal 1.08); small, heading, title and display keep their proportion; captions at least 13 px. | token `type.scale` |
| A6 Value style | Done. | `ar.Value(text)`, `ar.ProgressBar`, numeric font in list values, table numbers, log times |
| A7 Max text width | Done: paragraphs, What's new, callouts, Markdown, state lines stop at about eighty characters. | automatic |

## B. Window shell

| Item | Result | API |
|---|---|---|
| B8 Scrollbar and frame | Done: inside the frame, clear of the bevel and the resize corner. | automatic |
| B9 Horizontal scrollbar | Done for the content area; the log without wrapping and the timeline have their own. | automatic |
| B10 Window icon | Done, open, folded and compact; diamond as default. | `ui.WindowIcon`, `window.TitleIcon` (shared textures) |
| B11 Unfold button | Done: a chevron. | automatic |
| B12 Title case | Done. | `window.KeepTitleCase = true` |
| B13 "More" menu optional | Done. | `window.ShowWindowMenu = false` |
| B14 Palette veil | Done: darkens, only the window, under the palette. | automatic |
| B15 Palette list | Done: scrolls with a scrollbar, every match, shortcut flush right. | automatic |
| B16 Rail groups | Done: small capitals above each group, a thin rule while folded. | `new NavItem(label, icon) { Group = "Charakter" }` |
| B17 Toolbar layout | Done. | `using (ar.AlignEnd("id")) { ... }`, `ar.GroupGap()` |

## C. Components

| Item | Result | API |
|---|---|---|
| C18 Themed tooltip | Done everywhere, help markers and rich tooltips included; wraps at a maximum width. | automatic |
| C19 Themed context menu | Done: frame, header, icon per entry, accent bar on hover, separators, hand cursor, disabled entries, check entries, submenus. The window menu and the launcher menu use it. | `ar.BeginMenu`, `ar.BeginContextMenu`, `ar.MenuHeader`, `ar.MenuItem`, `ar.MenuCheck`, `ar.BeginSubmenu`, `ar.MenuSeparator`, `ar.EndMenu` |
| C20 Section titles | Done. | automatic |
| C21 Clickable ListItem | Done: chevron, hover, hand, count badge; and D3. | `ar.ListItem(new ListEntry(title) { Opens, Count, Clickable, GameIcon, GameIconSize, Subtitle, Trailing, Selected })` |
| C22 Settings rows | Done: help after the name; child rows indent the name only; sliders show their value on the same line and start in the same column; text setting with the name on the left and a hint; an action on the row. | `ar.SettingRow(label, description, help)`, `ar.SettingAction(label)`, `ar.SettingTextField(label, description, ref value, hint)` |
| C23 Settings search | Done: only matching rows and registered blocks; empty cards and section headings stay away; "nothing found" as before; the clear cross has the hand. A plugin's own ImGui drawing is guarded with `IsSearchingSettings`. | `using (ar.SettingsBlock("keywords")) { ... }`, `ar.IsSearchingSettings` |
| C24 Log view | Done: newest first, selection by click, Ctrl and click, Shift and drag, Ctrl+C, copy selection and copy all, wrapping (or a horizontal scrollbar), tinted warning and error rows, level toggles with a tick, search hint, clear that asks twice. | `ar.LogView(id, log, new LogViewOptions { NewestFirst, Wrap, AllowClear, Height })` |
| C25 Legend | Done: real symbols, quiet frame, never interactive. | `ar.Legend(entries)` with `LegendEntry(LegendSymbol, label, color)` |
| C26 Progress with value | Done. | `ar.ProgressBar(share, value, widest)` |
| C27 Date field | Done: "30. Dezember 2026", from the language's pattern. | automatic |
| C28 Calendar size | Done: fills the width up to 840 px, more and larger marks per day; marks coloured from the series colours. | `ar.SeriesColor(i)` |
| C29 Mitigation timeline | Done: vertical as well as horizontal, phases as bands with names, mechanic names staggered so none overlaps another or the time scale, shortened with "..." and shown in full on hover, horizontal scrollbar; and D16. | `ar.MitigationTimeline(id, mechanics, lanes, seconds, new MitTimelineOptions { Vertical, Phases, PixelsPerSecond, Height })`, `MitPhase`, `MitMechanic.Kind` with `MechanicKind` |
| C30 Picker with search | Done: a panel with search, category chips, icon and second line, keyboard. | `ar.Picker("Label##id", ref index, items, hint, categories)` with `PickerItem` |
| C31 Wrapping block layout | Done. | `using (ar.Flow()) { using (ar.FlowBlock("Set", width)) { ... } }` |
| C32 Dialog button pair | Done: secondary as a quiet button, primary filled, flush right; `ConfirmDialog` uses it. | `ar.DialogButtons(primary, secondary, enabled, destructive)` returns `DialogChoice` |
| C33 ArmButton without shift | Done: one width for both texts, same kind. | `ar.ArmButton(label, enabled, seconds, kind)` |
| C34 Launcher icon | Done: `Locked` (saved), standard menu in the library's texts (open, lock, attach, reset, hide) with the plugin's entries above, a notice after hiding, a ready-made settings block. | `LauncherState.Locked`, `launcher.Locked`, `launcher.HiddenNotice`, `LauncherMenuItem.Icon`, `ar.LauncherSettings(launcher)` |
| C35 Segmented control | Done: the shared control height. | automatic |

## D. Earlier gaps

| Item | Result | API |
|---|---|---|
| D1 LogView cuts lines | Done with C24. | |
| D2 Section shows `##` | Done with C20. | |
| D3 ListItem icon, id, wrapping | Done: the icon is drawn, not placed, so the row is the last item; the title before `##` is shown; text wraps. | `ListEntry` |
| D4 Standalone state icon | Done. | `ar.StateLine(state, text)` |
| D5 Callout without title | Done. | `ar.Callout(text, kind)` |
| D6 Button icon and description; ArmButton enabled | Done. | `ar.Button(label, icon, kind, enabled, description)`, `ar.ArmButton(label, enabled, ...)` |
| D7 ConfirmDialog greyed | Done. | `ar.ConfirmDialog(id, title, text, confirm, destructive, confirmEnabled)` |
| D8 Submenus | Done with C19. | `ar.BeginSubmenu` |
| D9 Combo label and width | Done: the width set with `SetNextItemWidth` is read before the label. | automatic |
| D10 Tabs | Changed differently: they wrap to further rows rather than scroll, so every tab stays visible. | automatic |
| D11 Carousel | Done: as tall as the page or scrolling at a fixed height; stops at the ends unless it turns by itself or `Wrap`; page set from outside. | `ar.Carousel(id, count, draw, new CarouselOptions { Height, AutoSeconds, Wrap })`, `ar.SetCarouselPage(id, index)` |
| D12 Rich tooltip and cards | Done: cards open under a tooltip do not limit it. | automatic |
| D13 GearSlots | Done: state per slot as a mark, tooltip, menu per slot; two-set comparison. | `ar.GearSlots(id, pieces, new GearSlotsOptions { States, ContextMenu })`, `ar.GearCompare(id, current, target, match)` with `GearMatch` |
| D14 SourcingSteps | Done: done without a count, several counts, no longer obtainable, width floor (300 px in a tooltip by default). | `SourceStep.Done`, `Unavailable`, `Counts` with `SourceCount`; `ar.SourcingSteps(steps, minWidth)` |
| D15 Badge partly | Done: a half-filled diamond. | `BadgeState.Partly` |
| D16 Timeline gaps | Done with C29: times before the pull, a colour per kind, wrapping hover text. | `MechanicKind` |
| D17 Calendar month and colours | Done. | `ar.SetCalendarMonth(id, month)`, `ar.SetCalendarRange(id, first, last)`, `ar.SeriesColor(i)` |
| D18 AvailabilityGrid read only | Done. | `ar.AvailabilityGrid(id, slots, days, firstHalfHour, others, readOnly: true)` |

## What the plugin does when it raises to 1.2.0

Remove the workarounds named in its code for the items above, in the same change that raises the
pin (R-24). Behaviour that changed by default and may need a look: the row height and spacing, the
font size of the Arsenal theme, the carousel stopping at its ends, tabs wrapping, and settings
search leaving out ArsenalUI's own components outside rows and blocks.
