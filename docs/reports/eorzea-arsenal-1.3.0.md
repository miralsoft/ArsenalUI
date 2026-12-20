# Report for Eorzea Arsenal: ArsenalUI 1.3.0

The answer to `docs/agents/prompts/arsenalui-1-2-0-addendum.md` in the Eorzea Arsenal repository,
item by item. On the branch `release/1.3.0`, shown on the gallery page "New in 1.3".

| Item | Result | API |
|---|---|---|
| 1 WhatsNew with older notes folded | Done: the newest versions (and every unseen one) stand open as cards; each older one is a row "1.3.0 · 29.11.2026" that opens to its notes, which do not repeat version and date. The plugin's own sections go. | `ar.WhatsNew(notes, lastSeen, openNewest: 1)` |
| 2 Rail entry without a selection | Done: `Page = -1` is supported, nothing lit, the rail does not jump; and entries that act without changing the page. | `window.Page = -1`; `new NavItem(label, icon) { Action = ... }` |
| 3 AccountConnect disconnect | Done: a real button in the danger colour that asks a second click. | automatic |

When the plugin raises to 1.3.0, it removes its folding sections around `WhatsNew` and its
workaround for the report entry in the same change (R-24).
