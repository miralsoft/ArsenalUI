# Report for Eorzea Arsenal: ArsenalUI 1.3.0

The answer to `docs/agents/prompts/arsenalui-1-2-0-addendum.md` and `arsenalui-1-3-0.md` in the
Eorzea Arsenal repository, item by item (same numbers in both). On the branch `release/1.3.0`, shown on the gallery page "New in 1.3".

| Item | Result | API |
|---|---|---|
| 1 WhatsNew with older notes folded | Done: the newest versions (and every unseen one) stand open as cards; each older one is a row "1.3.0 · 29.11.2026" that opens to its notes, which do not repeat version and date. The plugin's own sections go. | `ar.WhatsNew(notes, lastSeen, openNewest: 1)` |
| 2 Rail entry without a selection | Done: `Page = -1` is supported, nothing lit, the rail does not jump; and entries that act without changing the page. | `window.Page = -1`; `new NavItem(label, icon) { Action = ... }` |
| 3 AccountConnect disconnect | Done: a real button in the danger colour that asks a second click. | automatic |

When the plugin raises to 1.3.0, it removes its folding sections around `WhatsNew` and its
workaround for the report entry in the same change (R-24).

## The rest of the addendum and the second review (items 4 to 32)

All done in 1.3.0, shown on the gallery page "New in 1.3" below the inventory. Where the result
differs from what was asked, the row says how.

### Centre line

| Item | Result | API |
|---|---|---|
| 11 JobBadge, StageTrack on the centre line | Done: both take a line as high as a control and stand on its centre, before or after a button, segmented control or text. | automatic |
| 13 HelpMarker after a control | Done: centred on the control before it. | automatic |
| 17 StatusDot, TimeAgo | Done: as 11; the dot and the time share the toolbar's centre. | automatic |
| 7 Beside a taller game icon | Done: `StateLine`, `Paragraph`, captions, labels and `GameIcon` centre on a taller item before them; gear tiles centre name and item level on the icon; for the arrow between two icons there is a new `Symbol`. | `ar.Symbol(FontAwesomeIcon.ArrowRight)` |
| 29 Table cells | Done for `CellContent`: centred in the row by last frame's height. | automatic |

### Settings rows

| Item | Result | API |
|---|---|---|
| 20 Child rows in the parent's column | Done: only the name is indented, control and rule stay; also in `LauncherSettings`. | automatic |
| 21 SettingAction gap | Done: the toolbar's group gap. | automatic |
| 23 Text setting rows | Done: the field starts right after the name and takes the row. | `SettingTextField`, or `SettingRow(label, description, help, wideControl: true)` |
| 22 German launcher text | Done: "Starter-Symbol". | automatic |
| 26 ConsentPanel descriptions | Done: behind "?" by default, the old line on request. | `ConsentPanel(id, items, descriptionsAsHelp: false)` |

### Counts and values

| Item | Result | API |
|---|---|---|
| 19 "1 von 3" | Done, more widely than asked: every value slot (list values, progress values, `KeyValue`, `Value`) draws numbers in the figure face and words in the body face, so the plugin's strings read right unchanged; and a count helper writes it in the language. | `ar.Value(have, need)` |
| 30 Ingredient | Done: "0 von 20.000", grouped for the language, kept inside the card; a long name is cut before the count. | automatic |
| 8 KeyValue in the figure face | Done (see 19). | automatic |

### Layout

| Item | Result | API |
|---|---|---|
| 4 FlowBlock by its content | Done: the block takes its content's width (last frame) and never less than its label. The width parameter is now that of the controls inside, 0 by default for the label's width. Drop the guessed widths. | `ar.FlowBlock(label)` |
| 14 DateField width | Done: a width parameter; inside a flow block it takes the block's item width. | `ar.DateField(label, ref date, 160f)` |
| 24 Windows that fit their content | Done as an option: the height follows the content every frame between a minimum and a share of the screen, scrolling beyond; the width is given or the window's own. | `window.FitToContent = new ContentFit { MinHeight = 120f, MaxScreenShare = 0.6f, Width = 360f }` |
| 27 Calendar background | Done: a panel of its own (not inside the date field's popover). | automatic |
| 28 One fold style | Done: `TreeNode` uses the chevron of `Section`; counts and badges of both stand right after the title as a small badge. | automatic |
| 18 ListItem chevron | Done: larger, stronger on hover, and the right side stays within a readable line of the text. | automatic |
| 25 Log "Leeren" | Done: the cause was `ArmButton` taking the width of "Zum Bestätigen erneut klicken". It keeps its label's width and asks "Sicher?"; the full hint is its tooltip. Applies to every `ArmButton`. | automatic |

### States, legends, symbols

| Item | Result | API |
|---|---|---|
| 5 Owned | Done: a box, in badges, state lines, gear marks and legends. | `BadgeState.Owned`, `LegendSymbol.Owned` |
| 6 Already best possible | Done: a dash in the neutral colours. | `BadgeState.Best`, `LegendSymbol.Best` |
| 12 Legend and stage track agree | Done: legend symbols with the track's own marks. | `LegendSymbol.StageHeld`, `StageTicked`, `StageMissing` |
| 15 SourceStep with several counts | Done: ticks only when every count is covered. The plugin's own decision can go. | automatic |

### Components

| Item | Result | API |
|---|---|---|
| 10 GearCompare | Done: a new overload with options is quiet unless `OnClick` is given; the old overload stays clickable because it returns the clicked slot. Both leave out an empty off-hand row (`ShowEmptyOffHand` to keep it) and show a shortened name in full on hover. | `ar.GearCompare(id, worn, aimed, new GearCompareOptions { Match = ..., OnClick = ... })` |
| 9 Picker text size | Done: the cause was ImGui's text scale being per window; every popup, tooltip, menu, picker and dialog now takes the plugin's text scale. | automatic |
| 16 Phases timed from their own start | Done: times count from their phase's start when asked; all phases on one timeline, the axis reading from each phase's start. A phase without a start follows the one before by its length, or by its last entry and ten seconds. Keep the lists between frames: they are converted once. | `new MitTimelineOptions { Phases = phases, PhaseTimes = true }`, `MitMechanic.Phase`, `MitAction.Phase`, `MitPhase.Length` |
| 31 Visible phase boundary | Done: a strong line in the house colour with a soft edge and the phase's name on a plate, in both orientations. | automatic |
| 32 Frame for a plugin-placed window | Done: a companion window in the frame of tooltips and popovers, placed by the plugin every frame with a pivot, kept on the screen, not taking the pointer unless asked. | `if (ar.BeginCompanion("bis", pos, new Vector2(0, 1), 280f, "Best in slot")) { ...; ar.EndCompanion(); }` |

## Added after the prompt was handed over (items 33 and 34)

| Item | Answer | Public API |
| --- | --- | --- |
| 33 SourcingSteps count form | Done: every count, `Have`/`Need` and each `SourceCount`, reads "2 von 4" in the interface language, numbers in the figure face and the word in the body face, as `Value(have, need)` does. | automatic |
| 34 SegmentedControl that can be cleared | Done: an overload with a nullable index; null while none is chosen, and a click on the chosen segment clears it and returns true. The int overload is unchanged. The plugin's "take back" button can go. | `ar.SegmentedControl("##answer", ref int? answer, items)` |

## From testing 1.3.0-preview.1 (items 35 to 43)

Answered on `release/1.3.0` and packed as `1.3.0-preview.2`.

| Item | Answer | Public API |
| --- | --- | --- |
| 35 Timeline tooltip grows an empty area | Done. Cause: a mechanic's name and an action icon both under the pointer began two tooltips in one frame; ImGui puts both into one window, and the second frame was drawn over the first text. The timeline now shows one tooltip per frame, the action before the mechanic, and any second ArsenalUI tooltip in a frame no longer draws its frame again. | automatic |
| 36 ListItem hover inside a card | Done: a row under the pointer inside a card is filled a step lighter than the card; on the page it stays the card colour. The same for every row that hovered in the card colour: tables, tree and selectable rows, pickers, gear compare, listings. | automatic |
| 37 Wrapping inside words, separators at a line end | Done for paragraphs, captions, state lines, sourcing steps, list rows, item and listing descriptions and wrapping table cells: breaks at spaces and after hyphens; one word wider than the line is cut with "..." and shown in full on hover; a " · " at a break is dropped. Tooltips and callouts still use ImGui's own wrapping (prose at 360 pixels and more). | automatic |
| 38 FlowBlock with the same or no label | Done: a block keeps its width by its place in its flow, so blocks never share one; an id can be given; a label that is only "##id" draws no caption line. The plugin's id scopes can go. | `ar.FlowBlock("##month")`, `ar.FlowBlock(label, 0f, "from-month")` |
| 39 Combo or picker with width 0 in a flow block | Done: as wide as its widest entry with its icon and the arrow, within the room; measured again only when the list or the text size changes. The plugin's numbers (220, 320) can go. | `using (ar.FlowBlock("Set")) { ar.Combo(...); }` |
| 40 Table columns sized by content | Done: `Fit` makes a column as wide as its widest cell or its header, measured as drawn; `Width` fixes it; the room left goes to the weighted columns, or stays free at the end. Columns can still be dragged between two weighted ones. The plugin's measuring can go. | `new TableColumn("Boss") { Fit = true }`, `{ Width = 70f }` |
| 41 Timeline height and phase axis | Done: `Height = 0` fills the room left in the window or card, at least 200 pixels, so the plugin no longer copies the header formula; with `PhaseTimes` the ticks and labels restart at each phase's start (0:00, 0:30 from there). | `new MitTimelineOptions { Vertical = true, Height = 0f, PhaseTimes = true }` |
| 42 Companion window | Done: the ImGui window carries the plugin's internal name, so two plugins never share one; the whole window is kept on the screen at last frame's size; `outerWidth` makes the width the whole window's. | `ar.BeginCompanion(id, pos, pivot, width, title, outerWidth: true)` |
| 43 Several lines beside a taller icon | Done as a block: `Beside()` after `SameLine` centres the whole group on the item before it, or puts it level with its top when the group is taller. A group without it keeps today's behaviour (only its first line centres), because the library cannot tell where a group the plugin opens ends. | `using (ar.Beside()) { ar.StateLine(...); ar.StateLine(...); }` |

With preview 2 the plugin can also drop: its id scopes around flow blocks, the widths it passes to combos and pickers in flow blocks, its measuring of the bosses table, its timeline height formula, and its measuring of the game tooltip's padding.

When the plugin raises to 1.3.0 it can drop, in the same change (R-24): its guessed `FlowBlock`
widths, its own tick decision for sourcing steps, its one-timeline-per-phase workaround, its own
frame around the BiS window, the "take back" button after a yes / maybe / no control, and any padding it added to line badges up with buttons.

## Added after preview 2 (item 44)

Answered on `release/1.3.0` and packed as `1.3.0-preview.3`.

| Item | Answer | Public API |
| --- | --- | --- |
| 44 Legend entries from the states, and any symbol | Done. `LegendEntry.FromState` draws a state's mark through the same code as the state line (`StateMarkStyle.Line`) or the gear tiles (`StateMarkStyle.Disc`), so every state, `Partly` included and any added later, has its legend symbol and the two cannot differ; `FromStage` does the same for the stages of a stage track. For what is not a state: `FromIcon` (FontAwesome), `FromGameIcon` (by id) and `FromDrawing` (the plugin's callback with draw list, square and colour). The existing `LegendSymbol` values stay; `Owned`, `Best` and the three stage symbols now draw through the state and stage code when no colour is given. The documentation says that states are explained with `FromState`/`FromStage` and never redrawn with `FromDrawing`. | `ar.Legend([LegendEntry.FromState(BadgeState.Ok, "On BiS", StateMarkStyle.Disc), LegendEntry.FromState(BadgeState.Partly, "Partly"), ...])` |

## The walk-through of preview 3 (items 45 to 56)

Answered on `release/1.3.0` and packed as `1.3.0-preview.5`: the prompt asked for `preview.4`, but
that number was already packed for another change (Ctrl+K removed from the command palette, owner
decision), and a preview number is never used twice. `preview.5` holds both.

| Item | Answer | Public API |
| --- | --- | --- |
| 45 Buttons of one width | Done: buttons inside a `SameWidth` block take the widest one's width, measured as drawn, so the statuses after them start on one line. | `using (ar.SameWidth("actions")) { ... }` |
| 46 ListItem chevron | Done: at the row's right end again, the end of the lit area; trailing text and the count stay within reach of the text. | automatic |
| 47 Picker chips | Done: a chip after `SameLine` wraps where it would pass the edge, so the source chips wrap inside the popup. | automatic |
| 48 StageTrack when the room is short | Done in the agreed order: the lines shorten to 4 pixels; with `Collapse` (from `CollapseFrom` done stages, 3 by default) the leading done run becomes one element, "1-10" with a tick, or "14 von 14" when all are done, which opens the full track for that row on a click and says so on hover; the stages shrink to 22 pixels; only then the track alone scrolls sideways. Never wraps. Inside the element held and ticked are one. | `ar.StageTrack(id, stages, new StageTrackOptions { Names = names, Collapse = true })` |
| 49 Fitted columns never overlap | Done: fitted and fixed columns shrink together to leave each weighted column 48 pixels, every cell is clipped to its column, and cut text is shown in full on hover (also `CellMuted` now). | automatic |
| 50 Buttons in a cell | Done: inside `CellContent` the right edge is the cell's, a button that would pass it goes to the cell's next line, and the row grows to its tallest content (measured last frame). | automatic |
| 51 Settings search keeps the context | Done as agreed: a heading outside setting rows stays while a row under it, up to the next heading or the end of its card, matched last frame; `Gap`, `Space` and `HelpMarker` outside setting rows are left out while searching. | automatic |
| 52 WhatsNew empty strip | Done: an opened older version starts with its first part; the space above it is only kept under a heading. | automatic |
| 53 Launcher menu width | Done for every menu: a menu row is as wide as its icon, text, shortcut, check box or submenu arrow need, and the menu takes the longest. | automatic |
| 54 No-break space | Done: the library's wrapping breaks only at spaces (U+0020) and after hyphens, never at U+00A0; the library's fonts load Latin-1, which includes it and draws it as a space. | write "iLvl\u00A0780" |
| 55 Settings search field width | Done: `SettingsSearch` always takes the full width; a width a label noted is used only by the field right under it, and it is cleared each frame. | automatic |
| 56 Table cell ids | Done: ids by row and column, the same every frame, so content is centred, the stored heights stay one per cell, and clicks hold. Checked: `Table` pushed its own id and never popped it; it is popped in `EndTable` now. | automatic |

With preview 5 the plugin can drop: equal widths it measured for buttons, any id scopes around
table cells, and its own heading logic for the settings search.

## After preview 5 (56 confirmed in game, 57)

Packed as `1.3.0-preview.6`.

| Item | Answer | Public API |
| --- | --- | --- |
| 53 Every menu | Already answered in preview 5 for every menu, not only the launcher's: a menu row is as wide as its entry needs, the menu takes the longest. | automatic |
| 56 Buttons in tables do nothing | The ids of preview 5 were one cause; the other: the row's own click area (an invisible button over the whole row) was submitted before the cells, and ImGui gives a press to the first item under the pointer, so the row took it. The row's click area is now submitted after its cells; buttons, check boxes and stars in cells take the click, and a click on the row itself reaches the plugin one frame later. | automatic |
| 57 Combo list width | Done: the open list is at least as wide as its widest entry with the check mark, padding and the scrollbar; otherwise as wide as the field. | automatic |

## After preview 6 (item 58)

Packed as `1.3.0-preview.7`.

| Item | Answer | Public API |
| --- | --- | --- |
| 58 Beside changes its height every frame | Done, both causes as measured: the group now starts at the line's top and its content is moved down inside it, so a centred block ends where its content ends and the line is the taller of item and block, never more; and the remembered height is the content's (without the shift), kept by the block's order in the window under the id stack instead of its position, so blocks below no longer lose theirs when one above changes. Where blocks come and go above, `Beside(id)` takes an id. | `using (ar.Beside()) { ... }`, `using (ar.Beside("slot")) { ... }` |

## After preview 7 (items 59 to 61)

Packed as `1.3.0-preview.8`.

| Item | Answer | Public API |
| --- | --- | --- |
| 59 SettingRow throws while searching | Done: the name column's minimum never exceeds its maximum, so `Math.Clamp` cannot throw for any width, and a row whose item width comes in below 120 pixels takes the room it has instead. Why the item width was 1 there could not be reproduced outside the plugin; the row now lays out the same with and without the search. If it shows again with a different symptom, the plugin's frame (which components ran before that card while searching) would tell. | automatic |
| 60 Buttons in a narrow cell | Done: a button that does not fit beside the one before it goes to the cell's next line (as in preview 5); a button wider than the whole cell shows its icon only when it has one, otherwise its label cut with "...", the full label on hover. `CellButton` cuts its label the same way. | automatic |
| 61 Sideways scrollbar of a few pixels | Done: the window's content area offers a sideways scrollbar only when last frame's content was wider than the view by more than a scrollbar's width; a few pixels over are clipped. | automatic |

## Items 62 and 63

Packed as `1.3.0-preview.9`.

| Item | Answer | Public API |
| --- | --- | --- |
| 62 A link that wraps | Done: where its label is wider than the room left on its line, `Link` wraps like the library's other text (spaces, after hyphens, never at a no-break space), the lines after the first under the label's first letter, the icon once before the first line, one hover underline and one click area over all lines. | automatic |
| 63 An error page | Done for `ArsenalWindow` pages: a page that throws is caught by the library, which closes what it left open (its own scopes, then ImGui's windows, groups, ids and style pushes down to the content area) so the rest of the window draws on. The content area shows the error page in the theme: the mark, "Diese Seite konnte nicht angezeigt werden.", that the game is not affected, "Erneut versuchen", "Problem melden" (only when `ReportProblem` is set; it gets the page and the exception) and "Details kopieren" (type, message and stack); the details are folded under "Technische Details". The rail, toolbar and status stay usable; only the failing page shows the error page until it is tried again or the plugin is reloaded. `PageFailed` is raised once per failure. Texts in the host's language; the title can be replaced with `ErrorPageTitle`. Not for companion windows and overlays: their content is the plugin's own drawing between begin and end, which the plugin wraps itself. | `window.ReportProblem = failure => report.Open(failure.Error);`, `window.PageFailed += (_, e) => log.Error(e.Failure.Error, "Page failed");` |

Note to item 38 (preview 13, owner): a block whose label is only "##id" takes no caption line only
when no block on the same line of its flow has a label. Beside a labelled block it holds the label's
line free, so the controls of one line stand level.

## After preview 13 (items 64 and 65)

Packed as `1.3.0-preview.14`.

| Item | Answer | Public API |
| --- | --- | --- |
| 64 "Nothing found" off to the right | Done: `EmptyState`, which `SettingsSearchEnd` draws, starts on a line of its own (after hidden rows the cursor could be left at the right of the last one), centred in the content area under the search field; its title wraps where the room is short. | automatic |
| 65 The "?" under the control | Done: the name wraps short of its help marker, so the "?" after its last line stays in the name column and the control never covers it, at any width. | automatic |

## After preview 14 (items 66 and 67)

Packed as `1.3.0-preview.15`.

| Item | Answer | Public API |
| --- | --- | --- |
| 66 Days before today dimmed | Done: `CalendarOptions.DimPast` mutes the number and fades the marks of every day before today (the chosen day keeps its fill); they stay clickable. For both calendars, with counted and with coloured marks. | `ar.Calendar(id, ref selected, marks, new CalendarOptions { DimPast = true })` |
| 67 Sideways scrollbar from SameLine and NewLine | Done as analysed: `FlowBlock` and `AlignEnd` now decide from the item before (its right edge plus the gap) whether they fit before moving the cursor; a block that does not fit simply starts the next line, so it never leaves a line end past the right edge in ImGui's content width. | automatic |

## After preview 15 (item 68)

Packed as `1.3.0-preview.16`.

| Item | Answer | Public API |
| --- | --- | --- |
| 68 A compact badge first on a line | Done as for item 11: `Badge` takes a line as high as a control and stands on its centre, so `[Vergangen]  Deine Antwort: Ja  (?)` shares one centre line whether or not a control comes before. `CellBadge` keeps the badge centred in its row. | automatic |

## After preview 16 (items 69 to 81)

Packed as `1.3.0-preview.17`. The causes named in the prompt were checked and held, with additions
where noted. Every item was drawn before and after with the library's own code in a test program
outside the game (real ImGui, Dalamud replaced), together with all gallery pages at scale 1.00 and
1.17. Nothing of it has been seen in the game yet. Gallery: "New in 1.3", card "From the help
pictures".

| Item | Answer | Public API |
| --- | --- | --- |
| 69 Spinner above its text | Done: beside other items it stands on their centre line, before or after them. Alone it takes its own height as before. | automatic |
| 70 ItemLabel, IconLabel, JobIcons, GameIcon, Caption | Done, each checked with a badge, a row text and a button in both orders. After an item they centre on it; first on a line they take the height of the tallest item that followed them last frame, so the line settles in its second frame. A list of nothing but labels is as tight as before. `Symbol` and `StateLine` do the same. Not changed: `Checkbox` first on a line before a taller field still stands at the line's top. | automatic |
| 71 FlowBlock's kept width | Done. Cause confirmed: a combo beside another block was cut to the rest of the line, and that cut width was kept. A block sized by its content is now laid out in the flow's whole width wherever it stands, so the width kept is what it needs; one with a width given gets the rest of the line, as before. Checked by narrowing and widening to the same width from both sides: one layout. Consequence: a block that used to be squeezed in beside another now goes to the next line. | automatic |
| 72 A field's label | Done: 4 pixels to its own field (was 18), the room saved stands above the label, except where the field is the first thing in its card, window, cell or block. Heights are the same, a first field is a little lower. Text, multi-line, combo, picker, slider, range, date and the label of a `FlowBlock`. | automatic |
| 73 Slot names | Done. The slot column grows with the longest name, up to 30 percent of the width, then cuts it. The library's own rings read "Ring (left)" and "Ring (right)", "Ring (links)" and "Ring (rechts)". | `new GearCompareOptions { SlotName = slot => ... }` |
| 74 Popover scrollbar | Done, two causes: ImGui rounds a fitted window down to whole pixels while the scaled padding had a fraction, which left less than a pixel to scroll at every text scale but 1; and a popover that was cut remembered the cut height, so it never moved to the side with room. Of 648 combinations of scale, place and content, 588 scrolled before; now 9 do, all where neither side has room for the content. | automatic |
| 75 Icon of a wrapped link | Done: at the middle of all lines, and the link as a whole on the line's centre. | automatic |
| 76 Action at 0:00 | Done: both timelines begin and end with room for half an icon, so the first and the last action are whole with their hover area. | automatic |
| 77 Bars far from their icon | Done: right beside the icon, whatever the lane's width; lanes do not touch, checked with eight of them. | automatic |
| 78 Text in a rich tooltip | Done: a tooltip gives its content `maxWidth` from its first frame on. Card, cell and setting row now limit only the window they were opened in, so they do not reach into a tooltip, popover or menu and are in force again after it. Short content still makes a small tooltip; a `Divider` in one is as wide as the content. | automatic |
| 79 Cut button in a Fit column | Done: a cell notes what its content needs on one line, several buttons at their full widths with the gaps, whether or not they were cut or wrapped; also chips, links, state lines and `CellButton`, whose width was not noted at all. The icon-only form appears only where the table is too narrow. | automatic |
| 80 SettingAction disabled | Done, and the general case as well: inside `ImGui.BeginDisabled` every component of the library draws with its colours at half strength, and a button takes the look of `enabled: false`. Not covered: pictures (game icons, textures) and text the plugin draws itself keep their strength. `DependsOn(false)` uses the same mechanism, so its rows now look disabled too. | `ar.SettingAction(label, kind, enabled: false)` |
| 81 Numbers in the host's language | Done for every number the library formats: sliders, ranges, percentages, counts, prices, the cast time, charts, the theme editor. The word between two values of a range is translated as well ("1,50 bis 2,25"). The time of day in the notification list still follows the system's 12 or 24 hour setting on purpose. | automatic |

## After preview 17 (items 82 to 84)

Packed as `1.3.0-preview.18`. All three were reproduced with preview 17 in the test program outside
the game, with the causes the prompt names, and are gone there. Not seen in the game yet. Every
gallery page that was there before draws as in preview 17.

| Item | Answer | Public API |
| --- | --- | --- |
| 82 ImGui's "Debug" window | Done: the library no longer calls `ImGuiP.GetCurrentWindow()` anywhere, which marks the window as written to; it reads the current window from ImGui's context (`CurrentWindow`), so `Dispose` outside of every window touches nothing. That covers `Room.cs`, `ShortLine.cs`, `Field.cs`, companions, the error page and the launchers. Checked with companions ending in a `StateLine`, in a label with a badge, holding many components, two in one scope, and a plugin's own window inside the scope: "Debug##Default" was written to in all of these companion and window cases before and in none now. `DrawLaunchers` was run as well: clean, and already so in preview 17. The asked test needs ImGui itself, which the unit tests do not load: it runs in the test program only. In the repository a test fails the build when the library calls `GetCurrentWindow` again. Found on the way: a line now ends with its window, and a tooltip opened in the middle of a line no longer ends the line around it, which made a label before a button jump by 6 pixels while hovered. | automatic |
| 83 StateLine and Symbol in a table's cell | Done: first in a cell, everything that goes through `ShortBox` takes the centre line of the item left of it on the row, as in preview 16, now also `ItemLabel`, `IconLabel`, `JobIcons`, `GameIcon` and `Spinner`. Cells of the library's own `Table` are centred as a whole, as before. `RowText` in such a cell is as in preview 16: at a control's height from the row's top. | automatic |
| 84 A badge after a heading | Done: heading and badge share one centre line, also with a button or another control after the heading. A heading alone, or with a caption, keeps its height and distances. | automatic |

## After preview 18 (items 85 and 86)

Packed as `1.3.0-preview.19`, published in 1.3.0 on nuget.org (2026-12-24). Both were reproduced with preview 18 in the test program outside the
game and are gone there. Both are confirmed in the game (2026-12-24, preview 19): the settings search
stands and moves as it should, and the error page leaves no ImGui warning in the log. Eorzea Arsenal has
no open items left. Every gallery page that was there before draws as in preview 18, apart from running
clocks. Gallery: "New in 1.3", card "Settings under headings" (the
search starts with "su") and the button "Throw an error on this page", which now also leaves a style
variable, a colour, an id and a group open.

| Item | Answer | Public API |
| --- | --- | --- |
| 85 A match beside its heading | Cause confirmed: the `HelpMarker` returned at once, the `SameLine` before it stayed open, and since preview 18 the heading took the row's height, which moved the row, which changed the height. The jump appears with rows without a description; with one, the row only stood beside the heading. Done, all three points: 1. a `HelpMarker` right after a heading that stays, stays. 2. Every component the search leaves out takes the `SameLine` before it back, checked with `HelpMarker`, `Badge`, `Button`, `ButtonIcon`, `Caption`, `Link`, `StateLine`, `Paragraph`, `RowText`, `Switch`, `Gap`, `Space`, `Divider`, `Progress` and a hidden heading; the next row stands where it would without the two, with no extra room. Hidden rows, settings blocks and cards leave the line as it was, too. A test keeps new components to this. 3. A setting row is never the neighbour a heading or label takes its height from, also without a search. Not changed: a plugin that itself writes `SameLine` directly before a `SettingRow`, without a search, still gets the row beside the item before. | automatic |
| 86 Style mismatch after a page error | Cause confirmed: one style variable too many stayed, in every case tried. The colour (`ChildBg`) can do the same: it stayed when the page had left a colour open; a font left open stayed as well. Done: the library notes every stack before the page and takes each back to exactly that after an error: style variables, colours, fonts, item flags, groups, disabled, ids, item widths, text wrapping, clipping. A page that popped one too many is evened out, too. Checked with 34 pages that throw with something left open. Found on the way, and worse: an exception inside a child window begun within a `Card`, a table cell or a `FlowBlock` ended the test program with an access violation, as it could end the game, because the scope popped its width in the wrong window before the error page could recover. Every scope of the library now ends what is open inside it first. Not covered: an ImGui call the plugin makes in its own `finally` or scope, in the wrong window. | automatic |
