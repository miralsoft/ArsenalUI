# Theming

## Who decides what

| Who | Decides | How |
|---|---|---|
| The library | Which tokens exist, accessibility no theme can remove | The token schema and the components |
| The theme | Every colour, size, shape, ornament and effect | A theme document (JSON) |
| The plugin | Its default theme, which themes a player may pick, its accent | `ThemeOptions` |
| The player | The theme and their own changes, where the plugin allows it | `ThemeSelection`, stored by the plugin |

## Presets

| Id | Name | Character |
|---|---|---|
| `forge` | Schmiede | Dark iron, forge glow, cut corners, rivets, embers |
| `aetherite` | Ätherit | Violet crystal, facets, a seam through the spectrum, shards |
| `blueprint` | Blaupause | White on blue, square corners, crosshair marks |
| `heraldry` | Wappen | Gold on wine-red, softly round, a crest, gold dust |
| `arsenal` | Arsenal | Polished steel on gunmetal, cut corners, rivets and facets, sparks; the owner's theme, a first draft |

## The plugin's options

```csharp
var options = new ThemeOptions(BuiltinThemes.Forge)
{
    AllowPlayerChoice = true,
    AllowedThemeIds = [BuiltinThemes.Forge, BuiltinThemes.Aetherite],   // empty: all
    PluginOverride = myAccent,                                          // a ThemeDocument
};
```

On the default theme the plugin override applies in full. On another theme the player picked,
only its accent tokens apply, and only while the player keeps the plugin's accent.

## Writing a theme

A theme is a JSON document. It names the theme it builds on and sets only what differs; comments
and trailing commas are allowed.

```json
{
  "schemaVersion": 1,
  "id": "my-theme",
  "name": "My theme",
  "version": "1.0.0",
  "extends": "forge",
  "tokens": {
    "accent": "#5BB6FF",
    "shape.kind": "round",
    "card.ornaments": ["crest"],
    "line.card": "@line.edge"
  }
}
```

Read it with `ThemeDocument.Parse(json, TokenSchema.Default, diagnostics)` and add it with
`ui.AddTheme(document)`. Nothing in a document can break the plugin: unknown tokens are ignored,
wrong values fall back, cycles are cut, and a layer that would make text unreadable is not used.
Every such event is in `ui.Diagnostics`. All tokens: [reference/tokens.md](reference/tokens.md).

## Picker and editor

```csharp
ar.ThemePicker();                 // tiles for the themes the plugin offers
editor ??= new ThemeEditor(ui);
editor.Draw(ar);                  // every token, live, with copy and paste as JSON
```

Both change `ui.Selection`. Save it on `ui.ThemeChanged`; a player override is a theme document,
so store it with `ToJson()` and read it back with `ThemeDocument.Parse`.

## Fonts

Each theme picks a face for three roles: `font.display` (window title, page and card headings),
`font.body` (text and captions) and `font.numeric` (figures in tables, meters and counters).

| Face | Id | Source | Suits |
|---|---|---|---|
| Dalamud | `default` | Dalamud | Body text at the size the player set in Dalamud |
| Inter | `inter` | embedded | Body text |
| Rajdhani | `rajdhani` | embedded | Headings in capitals, figures |
| Oxanium | `oxanium` | embedded | Angular headings |
| Marcellus | `marcellus` | embedded | Calm roman headings |
| Chakra Petch | `chakra-petch` | embedded | Technical headings |
| Cinzel | `cinzel` | embedded | Roman capitals |
| JetBrains Mono | `jetbrains-mono` | embedded | Figures of equal width |
| IBM Plex Mono | `ibm-plex-mono` | embedded | Figures of equal width |
| Axis, Jupiter, TrumpGothic, Meidinger | `game-axis`, `game-jupiter`, `game-trumpgothic`, `game-meidinger` | the game, through Dalamud | The game's own look |

Only the faces the active theme names are loaded. An embedded face gets the glyphs it lacks, such
as Japanese, from Dalamud's font. A face that cannot be loaded falls back to Dalamud's font and
shows up in `ui.Diagnostics` or `ui.FontLoadErrors`. In the editor, the three tokens open a list in
which each face is written in itself.

## Motion

`ui.EffectsEnabled = false` stops transitions, the glint, particles and the fold animation; Dalamud's
reduced-motion setting does the same.
