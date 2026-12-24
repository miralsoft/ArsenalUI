# Changelog

All notable changes are recorded here for whoever works on ArsenalUI. The format follows Keep a
Changelog and the project uses Semantic Versioning. Release notes for plugin developers are written
separately for each release.

## [Unreleased]

## [1.3.0] - 2026-12-24 (published to nuget.org)

The addendum of Eorzea Arsenal (`arsenalui-1-2-0-addendum.md`) and its second review
(`arsenalui-1-3-0.md`, items 4 to 34), items 35 to 86 from its
previews, Complete Fishbook's A-10 to A-13 and the inventory, built on the branch `release/1.3.0`,
tried in the game and corrected there. A minor: new API, and defaults that change where the change
is the fix (listed under Changed).

### Added

- `WhatsNew(notes, lastSeen, openNewest)`: the newest versions and every unseen one stand open,
  each older one is a row with version and date that opens to its notes without repeating them.
- `NavItem.Action`: an entry of the rail that acts, for example opening a report window, and leaves
  the chosen page as it is.
- `ArsenalWindow.Page = -1` is a supported state: a page without a rail entry, nothing lit, the
  rail not scrolled.
- `ItemLocation(id, bagName, bag, slot, columns)`: where an item lies, the bag and the slot as the
  game counts it with row and column, and the bag at the game's slot size with the slot marked;
  for a tooltip or a small dialog. `InventoryGrid(id, slots, columns, markedSlot, cell)` marks one
  slot.
- `Inventory(id, bags, view, options)`: the inventory as the game shows it, one bag with tabs, two
  side by side or all at once, switched by the player and kept in an `InventoryView`; in three
  sizes (`InventorySize.Large`, `Medium`, `Compact`) for a window, a popover or dialog, and a
  tooltip; search, marked slots, the clicked slot as an `InventoryHit`, and the plugin's menu on a
  right-click of an item. Any bags work: the inventory's four, a saddlebag's two, a retainer's.
  Laid out as the game: one bag with a tab per bag, two side by side with a tab per pair, or all
  row by row, two side by side (bags 1 and 2 at the top), as the expanded inventory; slots as the game draws them (rounded, empty ones
  sunk in, large outlined counts). Key items (`InventoryOptions.KeyItems`) and the crystal table
  (`InventoryOptions.Crystals`, shard, crystal and cluster of each element) get tabs of their own.
- `Symbol(icon, color)`: a symbol inline on the centre line of the items beside it, for example the
  arrow between an item and what it becomes.
- `SettingRow(label, description, help, wideControl)`: the control starts right after the name and
  takes the row; `SettingTextField` uses it.
- `ConsentPanel(id, items, descriptionsAsHelp)`.
- `Value(have, need, color)`: a count, "3 of 7", numbers in the figure face and grouped for the
  interface language, the word in the body face.
- `DateField(label, ref value, width)`.
- `ArsenalWindow.FitToContent` with `ContentFit` (minimum height, largest share of the screen,
  width): a small dialog fits what it draws, re-fitted every frame, scrolling beyond the limit.
- `BadgeState.Owned` (a box) and `BadgeState.Best` (a dash), in badges, state lines, gear marks;
  `LegendSymbol.Owned`, `Best`, `StageHeld`, `StageTicked`, `StageMissing`.
- `GearCompare(id, current, target, GearCompareOptions)`: `Match`, `OnClick`, `ShowEmptyOffHand`.
- `MitTimelineOptions.PhaseTimes` with `MitMechanic.Phase`, `MitAction.Phase` and `MitPhase.Length`:
  times counted from each phase's start, all phases on one timeline.
- `BeginCompanion(id, position, pivot, width, title, interactive)` and `EndCompanion()`: a window
  the plugin places itself beside the game's interface, in the frame of tooltips and popovers.
- `SegmentedControl(id, ref int? index, items)`: an answer that can be taken back, null while none
  is chosen; a click on the chosen segment clears it.
- `Beside()`: a block of several lines beside a taller item, such as state lines next to a game
  icon, centred on it as one block, or level with its top when the block is taller.
- `TableColumn.Fit` (as wide as the widest cell or the header) and `TableColumn.Width` (fixed);
  the room left goes to the columns sized by weight, or stays free at the end.
- `FlowBlock(label, width, id)`: the id a block's width is kept under.
- `BeginCompanion(..., outerWidth)`: the width given is the whole window's, to match another frame.
- `MitTimelineOptions.Height = 0`: a vertical timeline fills the room left, at least 200 pixels.
- `ItemLocation(id, bags, where, ItemLocationOptions)`: where an item lies in the layout the
  player uses in the game, one bag, two or all four, the item's slot marked and the rest dimmed.
- `LegendEntry.FromState(state, label, style)` and `FromStage(stage, label)`: a legend entry drawn
  by the same code as the state line, the gear tile mark or the stage track, so every state has
  its legend symbol; `FromIcon`, `FromGameIcon` and `FromDrawing` for symbols that are not states.
- `SameWidth(id)`: buttons drawn inside share the widest one's width, measured as drawn.
- `StageTrack(id, stages, StageTrackOptions)`: names, size, and `Collapse`/`CollapseFrom` for the
  leading done stages as one element where the room is short.
- `LauncherIcon.Title`: the header of the icon's menu.
- `Calendar(id, ref selected, marks, CalendarOptions)` with `DimPast`: the days before today muted,
  still clickable.
- An error page for a page that throws: the window stays, its content area shows what happened, that
  the game is not affected, "Try again", "Report a problem" (`ArsenalWindow.ReportProblem`) and
  "Copy details", the details folded; `ArsenalWindow.PageFailed` is raised once with the exception.
- `ArsenalWindow.ShowTitleText`: off, the title bar shows only the window's mark; saved in
  `WindowState.TitleTextHidden`.
- `InventorySlot.Collectable`, drawn in the slot's corner as the game marks a collectable.
- Dimming in percent on `InventoryGridOptions` (with a new `InventoryGrid` overload),
  `ItemLocationOptions` and `InventoryOptions`; `InventoryDimming.Default` (75) keeps today's look.
- `GearCompareOptions.SlotName`: the plugin's own names for the slots; the slot column grows with
  the longest one.
- `SettingAction(label, kind, enabled)`.
- `ThemeStyle.Disabled`: the theme with every colour faded, for controls that cannot be used.

### Changed

- `Heading`, `Spinner`, `ItemLabel`, `IconLabel`, `JobIcons`, `GameIcon`, `Caption`, `Symbol` and `StateLine`
  share one centre line with the controls, badges and text beside them, in either order; a list of
  nothing but labels stays as tight as before. First in a cell of a plain ImGui table they take the
  centre line of the item in the cell before.
- `FlowBlock` lays a block out the same way wherever it stands, so the same window width and
  content always give the same lines; a block is no longer cut to fit beside another.
- A field's label stands 4 pixels from its own field, the room saved above it. Same for the label
  of a `FlowBlock`.
- Components inside ImGui's `BeginDisabled` look disabled, and so do the rows of `DependsOn(false)`.
- Every number the library formats follows the host's language instead of the system's, and the
  word in a range is translated.
- `GearCompare` and the gear lists tell the two rings apart, "Ring (left)" and "Ring (right)".
- A popover is as high as its content and scrolls only where the screen is too short.
- Text in a rich tooltip wraps at its `maxWidth` from the first frame on, wherever it was opened.
- A fitted table column learns the full width of buttons, chips, links and state lines that were
  cut or wrapped in it, so it grows as soon as there is room.
- Mitigation timeline: actions at the very start and end are whole; in the vertical one the bars
  stand right beside their icon. The icon of a wrapped link stands at the middle of its lines.

- `Link` wraps within the room left on its line like other text, its lines under its first letter,
  the icon once, one hover and click area over all lines.
- `StageTrack` keeps to its room: shorter lines first, then (with `Collapse`) the leading done
  stages as one element that opens the full track on a click, then stages down to 22 pixels, and
  only then the track alone scrolls sideways, never the page.
- Tables: fitted and fixed columns shrink to leave the weighted ones a minimum, cells are clipped
  to their column and cut text shows in full on hover; buttons in a content cell wrap onto another
  line of the cell and the row grows to hold them.
- While the settings are searched, a heading stays as long as a row under it matched, so results
  keep their section; gaps, spaces and help markers outside setting rows are left out.
- `ListItem`: the chevron of an opening row stands at the row's right end again.
- Chips after `SameLine` wrap where the next would pass the edge, so a picker's source chips stay
  inside its popup.
- Menus are as wide as their longest entry, with icon, shortcut, check box or submenu arrow.
- An opened older version in `WhatsNew` starts with its first section, no empty strip above it.
- Wrapping never breaks at a no-break space (U+00A0).
- The command palette no longer opens with Ctrl+K: in the game Ctrl+K opens the game's own
  command window, so the key never reached the palette. The search button in the title bar opens
  it, and `OpenPalette()` does for a plugin; the list of shortcuts no longer names a palette key.
- Wrapped text breaks at spaces and after hyphens, never inside a word while one of those allows
  a break; a single word wider than its line is cut with "..." and shown in full on hover; a
  separator " · " at a break is dropped. In paragraphs, captions, state lines, sourcing steps,
  list rows, item and listing descriptions, table cells that wrap.
- Mitigation timeline with `PhaseTimes`: the ticks and their labels restart at each phase's start.
- A row under the pointer inside a card is filled a step lighter than the card, so the hover
  shows there as it does on the page (list rows, tables, tree and selectable rows, pickers).
- `FlowBlock` without a width: a combo or picker in it is as wide as its widest entry; a block
  keeps its width by its place in its flow, so blocks with the same label or none no longer share
  one; a label that is only "##id" draws no caption line.
- `BeginCompanion`: the whole window is kept on the screen, not only its anchor; its ImGui window
  carries the plugin's name, so two plugins with the same id do not share a window.
- `SourcingSteps`: each count reads "2 of 4" in the interface language, numbers in the figure face
  and the word in the body face, for `Have`/`Need` and every `SourceCount`; it wrote "2/4".
- `AccountConnect`: disconnecting is a real button in the danger colour that asks a second click,
  not a text link.
- `InventoryGrid` keeps the game's slot size in a tooltip instead of shrinking to it, never goes
  below 32 pixels, clips each count to its slot, and marks the matching slot with a thick accent
  frame and a glow while the others are dimmed further.
- Popovers open above their element where the screen ends below, stay inside the screen to the
  right, and grow up to the screen's size; one taller than that scrolls instead of being cut off.
  Its scrollbar is drawn over the popover's frame, outside the content's clip, so it shows.
- Captions, labels and headings wrap at the right edge of the window, card or setting row they
  stand in instead of running past it.
- Counts on inventory slots are scaled to the slot, smaller on compact ones. The crystal table
  keeps the slots' rows with smaller icons and count tiles, and the key items are filled with
  empty rows to the height of a bag, so both stand on one raster.
- Centre line: `JobBadge`, `StageTrack`, `StatusDot` and `TimeAgo` take a line as high as a control
  and stand on its centre; `HelpMarker`, `StateLine`, `Paragraph`, captions, labels and `GameIcon`
  centre on a taller item before them on the line; gear tiles centre name and item level on the
  icon; table cells from `CellContent` are centred in their row.
- A child row of `DependsOn` indents only its name: its control and rule stay in the parent's
  column. `SettingAction` stands the toolbar's group gap from its control. `ConsentPanel` puts
  each description behind a "?" after the name. German: "Starter-Symbol" for the launcher icon.
- List values, progress values and `KeyValue` values draw numbers in the figure face and words in
  the body face. `Ingredient` counts read "0 of 20,000", grouped for the language, inside the card.
- `FlowBlock(label, width)`: the width is that of the controls inside, 0 by default for as wide as
  the label; the block takes its content's width, so labels never wrap.
- The calendar stands on a panel of its own (not inside the date field's popover).
- `TreeNode` folds with the chevron of `Section`; counts and badges of both stand right after the
  title as a small badge instead of at the far right.
- `ListItem`: the chevron is larger, stronger on hover, and the right side stays within a readable
  line of the text instead of at the far edge of a wide page.
- `ArmButton` (the log's "Clear" among others) keeps the width of its label and asks "Sure?"; the
  full hint is in its tooltip.
- Popups, tooltips, menus, pickers and dialogs take the plugin's text scale, as its windows do.
- `GearCompare` draws the off-hand row only when either set has an off hand, and shows a shortened
  name in full on hover; with `GearCompareOptions` rows are quiet unless `OnClick` is given.
- Phases on the mitigation timeline begin with a strong line in the house colour and a name plate.

### Fixed

- `Badge` takes a line as high as a control and stands on its centre, so a badge first on a line
  shares the centre line with the text and the "?" after it.
- A `FlowBlock` or `AlignEnd` group that wraps to the next line no longer widens the content (it
  joined the line first and then broke it, which ImGui counted as width): the page no longer
  scrolls sideways with nothing to the right.
- The settings search's "nothing found" (and every `EmptyState`) starts on a line of its own,
  centred in the content area, its title wrapping instead of being cut.
- A setting row's name wraps short of its "?", so the control never covers the help marker.
- Flow blocks on one line keep their controls level: a block without a label holds the label's
  line free when a block beside it has a label, and takes none when no block on its line has one.
- The page jumped by a few pixels every frame when its content was just about as wide as the view:
  the sideways scrollbar of preview 8 switched on and off from frame to frame. It now switches with
  a margin each way.
- `Table` is never wider than the room it has (an indent or a narrow column); it took the item
  width and ran past a card's edge.
- `Beside` keeps its block on whole pixels and changes its remembered height only by a real
  change, so a block never shimmers by a fraction of a pixel.
- The game crashed when a window's title text was switched off (preview 9): an empty text from an
  empty `stackalloc` reached ImGui as NULL through Dalamud's bindings. Every text the library
  measures or draws now goes through one safe layer that never hands ImGui an empty span, and a
  test fails the build on any text call that bypasses it.
- Window title buttons of a plugin showed their tooltip twice; once now.
- The launcher icon's menu header is its own `Title`, the plugin's name from its manifest, not the
  hover text; `MenuHeader` keeps to one line, cut with "..." where too long.
- `SettingRow(..., wideControl: true)` no longer throws when the item width is tiny (seen while
  searching); the row then takes the room it has.
- A button wider than its table cell shows its icon only or its label cut with "...", the full label
  on hover; `CellButton` cuts its label the same way.
- A window's content shows a sideways scrollbar only when it is clearly wider than the view; a few
  pixels over, as when the vertical scrollbar takes its width, are clipped.
- `Beside`: a centred block no longer makes its line taller (the group starts at the line's top
  and its content moves down inside it), and its height is kept by its order in the window or an
  id, not by its position, so a page of such blocks settles instead of changing height every frame.
  `Beside(id)` added.
- Tables: a button or check box in a cell did nothing, because the row's own click area was
  submitted before the cells and took the press. It is now submitted after them; a click on the
  row itself reaches the plugin one frame later.
- `Combo`: the open list is at least as wide as its widest entry with its mark, padding and the
  scrollbar, so a scrolling list no longer cuts "00:00" to "00:0".
- Tables: the table's own ImGui id was pushed and never popped; cells with controls or content
  took a new id every frame, so content was never centred, the stored heights grew without end and
  a click could be lost. Cell ids are now by row and column.
- A field's width set under a label no longer carries over to the next field elsewhere (the
  settings search field took the control column's width); `SettingsSearch` always takes the full
  width.
- Mitigation timeline: one tooltip per frame, the action under the pointer before a mechanic's
  name; two in one frame went into one ImGui window, the second frame drawn over the first text.
  A second ArsenalUI tooltip in the same frame no longer draws its frame over the first.
- `SourcingSteps`: a step with several counts ticks only when every count is covered.
- `Ingredient`: beside a taller item on the same line, on its centre line.
- `FlowBlock`: every block starts at the top of the line; a label no longer moves down to the centre of the block before it.
- `DateField`: at least as wide as the longest date the interface language writes, with room for the cross, so it neither runs out of the field nor changes width when a date is set or cleared.
- `Calendar`: the marks sit between the number and the bottom edge, clear of the outline round today.
- `FitToContent` and `FitHeightToContent`: the fitted size is no longer replaced by the window's own `Size`, which Dalamud applies after `PreDraw`; a window with a `Size` set first use only now fits as well.
- `BeginCompanion` and the launcher icon's notice: in front of every window each time they show; before, a window the player had clicked stayed in front and hid them.
- `BeginCompanion`: as wide as the width given, the height of its content; before, the window followed its own wrapped text and stayed a few letters wide.
- `InventoryLayout.All` places the bags row by row, 1 and 2 at the top, 3 and 4 below, as the
  game's expanded inventory; it put them two above each other per column (Complete Fishbook A-12).
- Settings search: a component that is left out takes a `SameLine` before it back, so the next row
  starts under the heading instead of beside it, without extra room, and nothing jumps; the "?"
  right after a heading that stays is kept. Hidden rows, blocks and cards leave the line as it was.
  A setting row is never the neighbour a heading takes its height from (Eorzea Arsenal 85).
- A page that throws: afterwards every ImGui stack (style variables, colours, fonts, item flags,
  groups, disabled, ids, item widths, wrapping, clipping) stands exactly where it stood before the
  page, whatever the page left open or popped too often; before, one style variable stayed and Dalamud
  reported "PushStyleVar/PopStyleVar Mismatch!" (Eorzea Arsenal 86).
- An exception inside a child window or table begun within a card, a table cell or a flow block no
  longer ends the process: the scopes popped their item width in the window still open inside them.
  Every scope of the library now returns to its own window first.

## [1.2.0] - 2026-12-20 (published to nuget.org)

What Eorzea Arsenal 2.0 found after moving its whole interface onto 1.1.0 (its prompts
`arsenalui-1-2-0.md` and `arsenalui-gaps-2-0.md`, items A1 to A7, B8 to B17, C18 to C35 and the
earlier gaps D1 to D18). Built on the branch `release/1.2.0`, one feature branch per group, then tried in the game by the owner and corrected there. A minor:
new API and visible changes; where a changed default is the fix, it is listed here.

### Added

- `ArFrame.ControlHeight`, `RowText`, `Value`, `Space(Spacing)`, `Link` with `LinkKind`, `Button`
  with an icon and a description, `ProgressBar`, `Legend`, `StateLine`, `Callout` without a title,
  `ListItem(ListEntry)`, `SettingRow` with help, `SettingAction`, `SettingTextField`,
  `LauncherSettings`, `SettingsBlock`, `IsSearchingSettings`, `LogView` with `LogViewOptions`,
  `Picker` with `PickerItem`, `Flow` and `FlowBlock`, `DialogButtons` with `DialogChoice`,
  `ConfirmDialog` with `confirmEnabled`, `ArmButton` with `enabled`, `MenuHeader`, `MenuCheck`,
  `BeginSubmenu`, `MitigationTimeline` with `MitTimelineOptions`, `MitPhase` and `MechanicKind`,
  `GearSlots` with `GearSlotsOptions`, `GearCompare` with `GearMatch`, `SourceStep.Done`,
  `Unavailable` and `Counts`, `SourcingSteps` with a width floor, `SetCalendarMonth`,
  `SetCalendarRange`, `SeriesColor`, `Carousel` with `CarouselOptions`, `SetCarouselPage`,
  `AvailabilityGrid` read only, `AlignEnd`, `GroupGap`, `BadgeState.Partly`.
- Window shell: `ArsenalUi.WindowIcon`, `ArsenalWindow.TitleIcon`, `KeepTitleCase`,
  `ShowWindowMenu`, `NavItem.Group`.
- Launcher: `LauncherState.Locked`, `LauncherIcon.Locked`, `HiddenNotice`, `LauncherMenuItem.Icon`.
- Tokens `type.scale` (Arsenal 1.08), `space.tight`, `space.item`, `space.section`.
- Tests: the derived type sizes, and that every library text is drawn somewhere.

### Changed

- Every inline control shares one height and sets the row's centre line; plain text placed with
  `RowText` or after a control sits on it. ImGui's frame padding and item spacing follow the theme.
- Headings and sections keep the section step before them; a progress meter keeps air beneath it.
- Every clickable element shows the hand cursor, nothing else does.
- Text buttons and links share one colour.
- Body text follows Dalamud's size times `type.scale`; captions, headings and titles keep their
  proportion to it, captions never below 13 pixels.
- Running text, What's new, callouts and Markdown stop at a readable line length.
- Tooltips, the window menu, the launcher menu and context menus draw in the theme's frame.
- `Section` shows its title without the `##` part. `Combo` and the other fields keep a width set
  with `ImGui.SetNextItemWidth`.
- Settings search: while searching only matching rows and blocks show, empty cards and sections
  stay away.
- The content's scrollbars stay inside the frame and clear of the resize corner; content wider than
  the window gets a horizontal scrollbar.
- The unfold button of a folded window is a chevron. The command palette darkens only its window
  and scrolls.
- Sliders without a label show their value on the same line.
- The calendar fills the width, up to 840 pixels, with more marks per day.
- Long dates follow the language: "30. Dezember 2026".
- Tabs wrap to further rows.
- The carousel stops at the first and the last page unless it turns by itself or wraps, and an
  automatic height follows the page.
- The arm-to-confirm button keeps its size when armed.
- A setting row with an action keeps room for it: the control before it ends short of the action.
- `AlignEnd` starts the next line with its group, from the left, when the line has no room left for it.
- The log selects single lines with Ctrl and a click, as well as ranges with Shift and a drag.
- The confirm dialog darkens only its plugin window, not the whole game, and stays clear itself. It is a window of its own: a click beside it does nothing, only cancel, confirm or Escape close it, and the darkening is there every time it opens. It takes the focus only on the frame it opens, so its own buttons and every other window keep working, and it counts as cancelled when its window is closed from outside, by the launcher or a command.
- The vertical mitigation timeline keeps its time column free: no line crosses the times, and the phase names stand there under their start.
- Sourcing steps put their counts and link on a line under the text where the text would be too narrow beside them.
- The line between sourcing steps runs from one circle to the next, however tall a step is.
- A hover popover opens again every time the pointer comes back to its element and always stands above every window; it shows, and an action belongs in a click popover.
- The guided tour's card grows to its content, so its buttons are always there; a click on the darkened window or closing the window ends the tour.
- Everything that floats over a window, tooltips, popovers, menus, the confirm dialog, the command palette, the notification list and the tour's card, shares one frame: a soft shadow, the theme's shape, the two cut corners traced in the accent, and a pointer to the element it belongs to.
- A progress bar with its value is as tall as the row's controls, on their centre line.
- A cursor on a launcher icon is the hand, the four arrows while it is dragged; a locked icon
  cannot be dragged.

### Removed

- The texts `launcher.free` and `launcher.hidden`, which nothing drew any more.

## [1.1.0] - 2026-12-19 (published to nuget.org)

What Complete Fishbook found as the pilot migration (its `docs/upstream/arsenalui.md`, A-1 to
A-9), released together at the owner's decision. A minor: new API and visible changes, nothing
removed from the public API and no behaviour a plugin has to change for.

### Added

- `LauncherIcon.PictureSource` (A-5): the picture as an `ISharedImmediateTexture`, asked for on
  every frame, so Dalamud cannot free it under the icon; the default face while it loads or failed.
- `ArsenalUi.ClientState` and `CharacterLoaded` (A-4): with the client state set, the host draws no
  launcher, keeps the server info bar entry out of the bar, and holds back every `ArsenalOverlay`
  and every `ArsenalWindow` that opened by itself until a character is logged in. A window the player
  opens on purpose shows at once: from the installer's buttons, noted by the host, or after
  `MarkOpenedByPlayer()` from a command (foundation 6.0.0). `ShowBeforeLogin` lets a window or
  overlay always draw on the title screen. What the player chose is left alone: `LauncherIcon.Visible` and
  `ServerInfoEntry.Shown` keep their values and no `StateChanged` is raised.
- `ArsenalWindow.DrawCompactStatus` and `TitleButton.ShowWhenCompact` (A-2): the folded bar shows
  the plugin's state and its main switch, and grows to fit them.
- `ArsenalWindow.WindowMenuItems` with `WindowMenuItem` (A-3): the plugin's entries above pin,
  opacity and click-through, as a switch with `IsChecked` or as a menu row; the menu is offered when
  there are entries even where pinning is not.
- `TableScope.CellWrapped` and `TableScope.RowHeight` (A-7): a cell that wraps, and taller rows for it.
- `DependsOn(enabled, reason, indent)` (A-6): the same greying without the indent.
- `DependencyPanel(dependencies, checks)` with `DependencyCheck` and `CheckState` (A-8): the
  plugin's own checks as rows of the same list, with help text and a fix button.
- `ArsenalWindow.HasToolbar` and `DrawToolbar` (A-9): a band across the whole window under the
  title bar, above the rail and the content, for what belongs to the window on every page.
- `LauncherIcon.Anchored` and `LauncherIcon.Reset()` (A-9): the menu's actions for a settings
  page, each raising `StateChanged` once; the icon's own menu uses them too.

### Changed

- Foundation declaration raised to 6.2.0 (M-17).
- Table headers and text cells too long for their column end in "..." and show in full as a tooltip,
  instead of running into the next header or being cut off (A-7).
- Title buttons show their tooltip on hover.
- Guide: `migrating.md` describes one main window whose navigation rail holds Settings,
  Requirements and What's new (A-1); `plugin-parts.md` and `window-shell.md` describe the above.
- `Picture` and `GalleryImage.Texture` say that their texture must be valid while drawn.

### Removed

- The catalogue texts `picker.title` and `editor.title`, which nothing drew; found by the new test
  that every declared key is read somewhere (blueprint section 6, foundation 6.0.0).

### Fixed

- The gallery no longer opens itself when it loads.
- The summaries of `ILauncherAnchor` and `ArFrame.DependsOn`'s scope had slipped or become
  ambiguous; each type has its own again.

## [1.0.1] - 2026-12-13 (published to nuget.org)

A patch at the owner's decision: it brings the code in line with what `architecture.md` already
promised, and changes no API. The proposal was 1.1.0, since our own rule makes a visible change to a
preset at least a minor; the owner chose 1.0.1.

### Fixed

- `Switch` draws a cross in the knob when off, in the field colour on the muted knob, a pair the
  contrast guard already holds; the tick when on is unchanged. The two cross over at the middle of
  the slide and jump under reduced motion.
- `Favorite` is a hollow outlined star when off instead of the same filled star in a faint colour.

### Changed

- Foundation declaration raised to 5.6.0 (M-17).
- README: the Dalamud API level table names 1.x.

## [1.0.0] - 2026-12-13 (published to nuget.org)

First release, published as 1.0.0 at the owner's decision: the public API is stable from here,
and a breaking change means 2.0.0.

### Added

- Repository skeleton from the MIRAL Soft foundation template: project memory in `docs/`, build
  settings, enforcement configuration, CI with build, tests, layout check and dependency audit.
- Design rounds 1 to 3 as HTML sources and renders in `art/mockups/`.
- `ArsenalUI.Core`: colour maths (sRGB, OKLab, WCAG contrast), the token schema of contract v1,
  theme documents (tolerant JSON reading, export), registry with `extends` chains, composition of
  preset, plugin override and player choice, the resolver with derived defaults, reference and
  cycle handling and contrast guards, shape geometry for cut, round and square corners, easing and
  the glint schedule.
- Tests for all of the above.
- `ArsenalUI`, the ImGui layer, built against Dalamud API level 15: the `ArsenalUi` host object
  each plugin creates and disposes, the frame scope that maps the theme onto the stock ImGui
  widgets and pops it in the same draw call, the shape painter (edge plus inset fill for cut,
  round and square corners), and the first components: `Button` (fill, tonal, house, text,
  danger, disabled), `Switch`, `Chip`, `Badge` (five states, each with its own icon), `Card` (accent
  seam, rivet and facet ornaments) and `Heading` (with the house-colour tang).
- Presets Schmiede (`forge`) and Ätherit (`aetherite`) as embedded theme documents; both pass
  every contrast target. `ThemeStyle`, the resolved theme read into fields for the draw path.
- A non-allocating outline in `ShapeGeometry` for the draw path.
- `ArsenalUI.Gallery`, a development plugin showing every component under both presets, a round
  shape override, the stock widgets under the theme, and the cost of the library's frame scope.
- One package `ArsenalUI` carrying both assemblies, their XML documentation and the licence texts;
  CI packs it and refuses a package with any foreign assembly or a declared dependency.
- PowerShell checks for `build.ps1` (analyzer and Pester tests on Windows PowerShell 5.1).

### Changed

- Declared foundation version raised to 5.5.0; the project follows the shared-library blueprint.
- `ArsenalWindow`: a window with its own title bar (title in the title size, house seam, plugin
  buttons with an attention marker, Dalamud's title bar buttons, pin and opacity), a navigation
  rail with icons and counts, a padded scrolling content region and a status bar.
- Type roles (small, heading, title, display) with font handles from the plugin's font atlas;
  `Display`, `Caption`, `Paragraph`, `Gap`.
- `TextField` and `SearchField` (label above, focus edge, clear button), `Combo` (themed list with a
  tick on the chosen entry), `Slider` (value above the track, arrow keys).
- The gallery uses the shell: pages Overview, Buttons, Inputs, Markers, Theme, Diagnostics.

### Changed (since the first in-game look)

- More air and a clearer size hierarchy in the base theme; headings in their own size.
- `SegmentedControl`, `Tabs`, `Steps`, `ProgressMeter` (continuous or segmented), `ProgressRing`,
  `NumberField`, `KeyValue`, `EmptyState`, `Tooltip`, `HelpMarker`, `ConfirmDialog`, and toasts on
  `ArsenalWindow` (success, info, warning, error, with a running time bar).
- Compact mode for `ArsenalWindow`: the window folds into a small bar and unfolds again, animated.
- `Table`: sortable header, selection, row progress, text, number and marker cells, optional
  scrolling body. The gallery's Table page shows it with search and an empty state.
- `FilterChips`: a wrapping row of filter chips with "Clear filters".
- Context column for `ArsenalWindow`: details on the right, sliding in and out, with a close
  button; the gallery's table opens it on selection.
- `WindowState` with `CaptureState`, `RestoreState` and `StateChanged`; click-through with an
  always clickable hand to turn it off. The gallery saves theme and window state.
- Localisation of the library's own words in English and German, following Dalamud's language
  unless the player chose one.
- Plugin parts: `SettingRow`, `LanguageSetting`, `NewBadge`, `WhatsNew`, `ServerInfoEntry`,
  `LauncherIcon`; the optional package `ArsenalUI.GameUi` with `MinimapAnchor`.
- Effects: hover and state transitions, a sliding switch knob, the glint on title bar and
  emphasised cards, page fade, theme particles (embers for Schmiede, shards for Ätherit), and
  `EffectsEnabled`; all off under reduced motion.
- Presets Blaupause and Wappen; ornaments `crosshair` and `crest`.
- `ThemePicker` with preview tiles and the keep-accent option; `ThemeEditor` over the player's
  override layer, with JSON copy and paste.

### Fixed

- A folded window no longer keeps its old area: it takes the clicks only of the bar you see.
- Developer guide, generated token reference (`tools/ArsenalUI.DocGen`, checked in CI), release
  notes per version, `tools/Test-Package.ps1` for both packages, `release.yml` with nuget.org
  trusted publishing, and `docs/release.md`.
- Migration guide with Complete Fishbook as the worked example; `LauncherIcon.MenuItems` and
  `ReleaseNote.Summary`.
- Owner theme Arsenal, first draft.
- Fonts: eight embedded OFL faces, the game's fonts and Dalamud's font as choices for headings,
  text and figures; presets name their faces; the theme editor offers a font picker with
  previews; a numbers role for figures.
- Navigation rail folds to icons; field error state; window header region; resizable table
  columns.
- Inputs: checkbox, radio group, range slider, tag input, autocomplete, colour field, text area,
  hotkey field with key caps, Eorzea clock and Eorzea time window.
- Layout and navigation: sections, card grid, split pane, dividers, breadcrumbs, pagination,
  context menu, menu button, split button, and a command palette on the window (Ctrl+K).
- Display: game icons, list rows, figure tiles, sparkline, bar chart, gauge, timeline,
  countdown, heat map, loading skeleton, spinner and callouts.
- Overlays: popover, drawer, toasts with an action, notification history, guided tour.
- Filters: chips with icons and counts, one-of chips, three-way chips, icon toggle grid, a job
  picker by role, a multi-select dropdown with search, and the filters in force; a job list in
  Core.
- Job picker: all and none across every group offered, besides those per role.
- Beastmaster in the job list; limited jobs marked.
- Display with icons: job badge, job icons, job level, item label, icon label, icon tile, icon stack.
- FFXIV pieces: weather forecast, map link, currency, gear slots, ingredients, time windows, character card; Eorzea weather in Core.
- Modern controls: reorder list, tree, virtual list, favourite star, inline edit, wizard, kanban, bulk action bar.
- Display and feedback: ring and pie chart, calendar, comparison, achievement, status dot, and a confetti celebration on the window.

### Fixed

- A game icon id the game does not have no longer stops the window; a placeholder is drawn.
- The reorder grip shows a hand, and the move cursor while dragging.

### Added (later)

- Game HUD: action slot with cooldown, status effects, item card and tooltip, Eorzea dial with time windows, market price, party list, map with markers.
- Content: line chart with axes, formatted text from Markdown, checklist, keyboard shortcut list (?), copy field, search highlighting, stacked bar, counting number, icon toolbar, image gallery, undo bar with history, star rating.
- Gathering and crafting: gathering schedule, recipe tree, collection grid, materia slots, item link, time picker, crafting rotation, resource bar, role slots, radar chart, grouped and horizontal bar charts, comparison view, settings search.
- The navigation rail scrolls when its pages do not fit, with a scroll bar.
- Components no longer run over a card's right edge; item links wrap to the next line.
- The content area stays visible beside the scrolling navigation rail.
- Tools: fishing bite indicator, inventory grid, log view, hold-to-confirm and cooldown buttons, reset timers, retainer list, dye palette, duty card, JSON view, date field, busy overlay, area chart with a band.
- Workshop: frameless overlay window (`ArsenalOverlay`), alarm list, diagnostics panel, FATE card, weather change chip, progress toasts, banner, hunt tracker, macro editor, coordinate field, gathering node, teleport list, chat line, glamour slots, party finder listing, icon picker, game icon browser, property grid, carousel, search with filter tokens, form error summary, document tabs, floating action button.
- Plugin kit: release notes with sections and a JSON reader, dependency panel, dependent settings, the plugin's own text size, greyed and pinned table rows, multi-selection, saved views, compass needle, game tiles and tile grid, tile strip, layered icon, stage track, coloured calendar marks and legend, availability grid, mitigation timeline, sourcing steps, account connection, secret field, arm-to-confirm button.
- GameUi: overlays placed beside game windows (`AddonAnchor`), stepping aside when a game window covers them, the launcher hiding when covered, and `PluginMessenger` for chat lines and notifications.
- Everyday: controls in table cells, saving once when let go, relative times, buttons blocked with a reason and the game state behind it, rich tooltips, launcher and server info right-click and dimming, windows whose height follows their content, chat lines with links and items, menu items with game icons, grouped reorder lists, pictures from textures, a consent panel.
