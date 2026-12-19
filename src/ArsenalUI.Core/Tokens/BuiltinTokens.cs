using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Typography;

namespace ArsenalUI.Core.Tokens;

/// <summary>
/// The token set of contract v1. The defaults form the library base theme: a neutral graphite
/// that every preset builds on, chosen so the base alone passes every contrast requirement.
/// Component tokens default to semantic ones, so a theme written before a component existed still
/// renders it coherently (UI-07).
/// </summary>
internal static class BuiltinTokens
{
    public static readonly string[] ShapeKinds = ["cut", "round", "square"];
    public static readonly string[] ParticleKinds = ["none", "embers", "shards", "bubbles", "dust"];
    public static readonly string[] TextCases = ["none", "upper"];

    public static IReadOnlyList<TokenDefinition> Definitions { get; } =
    [
        // Semantic: surfaces
        Color("surface.desk", "#0B0B0D", "Behind the window, where the window is translucent."),
        Color("surface.window", "#18191D", "The window background."),
        Derived("surface.titlebar", "surface.window", ColorOperation.Lighten, 0.02f, "The title bar."),
        Derived("surface.nav", "surface.window", ColorOperation.Lighten, -0.015f, "The navigation rail."),
        Color("surface.card", "#1E1F24", "Cards and panels."),
        Derived("surface.field", "surface.card", ColorOperation.Lighten, -0.04f, "Inside text fields and combos."),
        Derived("surface.popup", "surface.card", ColorOperation.Lighten, 0.03f, "Popups, tooltips, dialogs, toasts."),

        // Semantic: lines
        Color("line.edge", "#3A3A42", "The window edge and strong outlines."),
        Color("line.rule", "#2D2D33", "Dividers between regions and rows."),
        Mixed("line.card", "line.edge", "surface.card", 0.3f, "The outline of a card."),

        // Semantic: text
        Color("text.primary", "#ECEAE4", "Body text."),
        Color("text.secondary", "#C4C1BA", "Values and secondary text."),
        Color("text.muted", "#9A978F", "Hints, captions, inactive labels."),
        Color("text.faint", "#615F5B", "Decoration only; never the only carrier of information."),
        Reference("text.title", "text.primary", TokenKind.Color, TokenLayer.Semantic, "Window and page titles."),

        // Semantic: house colour (the theme's own) and accent (the plugin's)
        Color("house", "#D6B46E", "The theme's own colour for ornament, tangs and lines."),
        Mixed("house.soft", "house", "surface.card", 0.82f, "A quiet fill in the house colour."),
        Derived("house.text", "house", ColorOperation.Lighten, 0.1f, "Text in the house colour."),
        Derived("on.house", "house", ColorOperation.Readable, 0f, "Text on a filled house-colour shape."),
        Color("accent", "#3EC7B2", "The plugin's colour for interaction: selection, focus, primary action."),
        Derived("accent.hover", "accent", ColorOperation.Lighten, 0.06f, "A filled accent under the pointer."),
        Mixed("accent.soft", "accent", "surface.card", 0.8f, "A quiet fill in the accent."),
        Mixed("accent.line", "accent", "surface.card", 0.45f, "An outline in the accent."),
        Derived("accent.text", "accent", ColorOperation.Lighten, 0.15f, "Text in the accent."),
        Derived("on.accent", "accent", ColorOperation.Readable, 0f, "Text on a filled accent shape."),

        // Semantic: states. "Neutral" is the not-yet state and is grey by design (blueprint 9).
        Color("state.ok.bg", "#1D6B5E", "Fill of an ok marker."),
        Color("state.ok.fg", "#C4F5EA", "Text and icon on an ok marker."),
        Color("state.wait.bg", "#6B5420", "Fill of a waiting marker."),
        Color("state.wait.fg", "#FDE6B0", "Text and icon on a waiting marker."),
        Color("state.miss.bg", "#4B4F63", "Fill of a missing marker."),
        Color("state.miss.fg", "#ECEEFF", "Text and icon on a missing marker."),
        Color("state.neutral.bg", "#2F3036", "Fill of a not-yet marker."),
        Color("state.neutral.fg", "#C9C8C4", "Text and icon on a not-yet marker."),
        Color("state.danger.bg", "#7A2A22", "Fill of a destructive button or error marker."),
        Color("state.danger.fg", "#FFD9D3", "Text on a destructive fill."),

        // Shape: one kind for everything, a corner size per component
        Choice("shape.kind", "cut", ShapeKinds, TokenLayer.Shape, "Facet cut, round or square corners for every component."),
        Size("shape.window", 12f, TokenLayer.Shape, "Corner size of windows."),
        Size("shape.card", 12f, TokenLayer.Shape, "Corner size of cards."),
        Size("shape.button", 7f, TokenLayer.Shape, "Corner size of buttons."),
        Size("shape.chip", 7f, TokenLayer.Shape, "Corner size of chips and segmented controls."),
        Size("shape.badge", 5f, TokenLayer.Shape, "Corner size of markers and counters."),
        Size("shape.switch", 5f, TokenLayer.Shape, "Corner size of a switch track."),
        Size("shape.knob", 3f, TokenLayer.Shape, "Corner size of a switch knob."),
        Size("shape.field", 7f, TokenLayer.Shape, "Corner size of text fields and combos."),

        // Primitives and component sizes, in unscaled pixels
        Size("space.unit", 4f, TokenLayer.Primitive, "The spacing step everything else is a multiple of.", 1f, 16f),
        Size("space.tight", 4f, TokenLayer.Primitive, "Spacing scale, tight: between a heading and its content, a label and its control.", 0f, 32f),
        Size("space.item", 8f, TokenLayer.Primitive, "Spacing scale, normal: between rows, controls and the lines of a block.", 0f, 32f),
        Size("space.section", 24f, TokenLayer.Primitive, "Spacing scale, section: before a section heading, around a button row, under a progress bar.", 0f, 64f),
        Size("line.width", 1f, TokenLayer.Primitive, "Width of outlines and rules.", 1f, 4f),
        Size("card.padding", 20f, TokenLayer.Component, "Inner padding of a card."),
        Flag("card.seam", true, "Draw the accent seam along the top edge of an emphasised card."),
        Number("card.seamLength", 0.55f, TokenLayer.Component, "Length of the seam as a share of the card width.", 0f, 1f),
        Names("card.ornaments", "Named ornaments drawn on cards, for example rivets or facets."),
        Size("button.height", 34f, TokenLayer.Component, "Height of a normal button.", 16f, 64f),
        Size("button.paddingX", 18f, TokenLayer.Component, "Horizontal padding of a button."),
        Size("chip.height", 30f, TokenLayer.Component, "Height of a chip.", 16f, 64f),
        Size("badge.minWidth", 112f, TokenLayer.Component, "Minimum width of a marker, so a column of them lines up.", 0f, 400f),
        Size("switch.width", 46f, TokenLayer.Component, "Width of a switch track.", 24f, 96f),
        Size("switch.height", 26f, TokenLayer.Component, "Height of a switch track.", 14f, 48f),
        Size("table.rowHeight", 36f, TokenLayer.Component, "Height of a table row.", 18f, 80f),
        Size("nav.width", 214f, TokenLayer.Component, "Width of the open navigation rail.", 120f, 400f),
        Size("statusbar.height", 32f, TokenLayer.Component, "Height of the status bar.", 18f, 48f),
        Size("titlebar.height", 48f, TokenLayer.Component, "Height of the title bar.", 28f, 96f),
        Size("field.height", 36f, TokenLayer.Component, "Height of text fields, combos and sliders.", 20f, 64f),
        Size("nav.itemHeight", 38f, TokenLayer.Component, "Height of one entry of the navigation rail.", 20f, 72f),
        Size("context.width", 300f, TokenLayer.Component, "Width of the context column on the right of a window.", 160f, 480f),
        Size("layout.gap", 16f, TokenLayer.Component, "Space between cards and between regions of a window.", 0f, 64f),

        // Effects
        Flag("glint.enabled", true, "Let a light reflex travel along the header edge now and then.", TokenLayer.Effect),
        Number("glint.interval", 9f, TokenLayer.Effect, "Seconds between two glints.", 2f, 120f),
        Number("glint.duration", 1.4f, TokenLayer.Effect, "Seconds one glint takes to cross.", 0.2f, 10f),
        Number("transition.duration", 0.18f, TokenLayer.Effect, "Seconds of a hover or page transition.", 0f, 2f),
        Choice("particles.kind", "none", ParticleKinds, TokenLayer.Effect, "Background particles."),
        Number("particles.density", 0.3f, TokenLayer.Effect, "How many particles, 0 to 1.", 0f, 1f),

        // Typography
        Choice("font.body", FontFaces.Default, FontFaces.Ids, TokenLayer.Typography, "Face for body text and captions; 'default' is Dalamud's own font at the player's size."),
        Choice("font.display", FontFaces.Default, FontFaces.Ids, TokenLayer.Typography, "Face for the window title, page and card headings."),
        Choice("font.numeric", FontFaces.Default, FontFaces.Ids, TokenLayer.Typography, "Face for figures in tables, meters and counters."),
        Choice("type.display.case", "none", TextCases, TokenLayer.Typography, "Letter case of titles and headings."),
        Number("type.display.tracking", 0f, TokenLayer.Typography, "Extra letter spacing of headings, in pixels.", 0f, 6f),
        Number("type.scale", 1f, TokenLayer.Typography, "Body text as a multiple of Dalamud's own font size; captions, headings and titles follow it.", 0.8f, 1.5f),
        Size("type.size.body", 14f, TokenLayer.Typography, "Body text size the other sizes are drawn in proportion to; the body itself follows Dalamud's font size times type.scale.", 8f, 32f),
        Size("type.size.small", 12f, TokenLayer.Typography, "Captions and markers.", 8f, 32f),
        Size("type.size.heading", 16f, TokenLayer.Typography, "Card and section headings.", 8f, 40f),
        Size("type.size.display", 26f, TokenLayer.Typography, "Page headings at the top of a view.", 12f, 72f),
        Size("type.size.title", 19f, TokenLayer.Typography, "The window title in the title bar.", 12f, 64f),
    ];

    public static IReadOnlyList<ContrastRequirement> Contrast { get; } =
    [
        new("text.primary", "surface.window", 3f, 4.5f),
        new("text.primary", "surface.card", 3f, 4.5f),
        new("text.secondary", "surface.card", 3f, 4.5f),
        new("text.muted", "surface.card", 3f, 4.5f),
        new("accent.text", "surface.card", 3f, 4.5f),
        new("on.accent", "accent", 3f, 4.5f),
        new("on.house", "house", 3f, 4.5f),
        new("state.ok.fg", "state.ok.bg", 3f, 4.5f),
        new("state.wait.fg", "state.wait.bg", 3f, 4.5f),
        new("state.miss.fg", "state.miss.bg", 3f, 4.5f),
        new("state.neutral.fg", "state.neutral.bg", 3f, 4.5f),
        new("state.danger.fg", "state.danger.bg", 3f, 4.5f),
    ];

    private static TokenDefinition Color(string key, string hex, string description) =>
        new(key, TokenKind.Color, TokenLayer.Semantic, new LiteralRule(TokenValue.FromColor(ParseOrThrow(hex))), description);

    private static TokenDefinition Derived(string key, string source, ColorOperation operation, float amount, string description) =>
        new(key, TokenKind.Color, TokenLayer.Semantic, new DerivedRule(source, operation, amount), description);

    private static TokenDefinition Mixed(string key, string source, string other, float amount, string description) =>
        new(key, TokenKind.Color, TokenLayer.Semantic, new DerivedRule(source, ColorOperation.Mix, amount, other), description);

    private static TokenDefinition Reference(string key, string target, TokenKind kind, TokenLayer layer, string description) =>
        new(key, kind, layer, new ReferenceRule(target), description);

    private static TokenDefinition Size(string key, float value, TokenLayer layer, string description, float min = 0f, float max = 40f) =>
        new(key, TokenKind.Number, layer, new LiteralRule(TokenValue.FromNumber(value)), description) { Min = min, Max = max };

    private static TokenDefinition Number(string key, float value, TokenLayer layer, string description, float min, float max) =>
        new(key, TokenKind.Number, layer, new LiteralRule(TokenValue.FromNumber(value)), description) { Min = min, Max = max };

    private static TokenDefinition Flag(string key, bool value, string description, TokenLayer layer = TokenLayer.Component) =>
        new(key, TokenKind.Flag, layer, new LiteralRule(TokenValue.FromFlag(value)), description);

    private static TokenDefinition Choice(string key, string value, string[] choices, TokenLayer layer, string description) =>
        new(key, TokenKind.Choice, layer, new LiteralRule(TokenValue.FromChoice(value)), description) { Choices = choices };

    private static TokenDefinition Text(string key, string value, string description) =>
        new(key, TokenKind.Text, TokenLayer.Typography, new LiteralRule(TokenValue.FromText(value)), description);

    private static TokenDefinition Names(string key, string description) =>
        new(key, TokenKind.Names, TokenLayer.Component, new LiteralRule(TokenValue.FromNames([])), description);

    private static Rgba ParseOrThrow(string hex) =>
        Rgba.TryParse(hex, out var color) ? color : throw new ArgumentException($"Not a colour: {hex}", nameof(hex));
}
