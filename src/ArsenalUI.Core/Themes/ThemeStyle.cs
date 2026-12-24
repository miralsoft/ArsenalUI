using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Core.Motion;

namespace ArsenalUI.Core.Themes;

/// <summary>A fill colour and the text colour that is readable on it, both packed for ImGui.</summary>
/// <param name="Fill">The fill, ABGR.</param>
/// <param name="Text">Text and icons on the fill, ABGR.</param>
public readonly record struct ColorPair(uint Fill, uint Text);

/// <summary>
/// A resolved theme read once into fields, so the draw path never looks a token up by name or
/// converts a colour (UI-05). Rebuilt whenever the theme changes, never per frame. Sizes are in
/// unscaled pixels; the ImGui layer multiplies them by Dalamud's global scale.
/// </summary>
public sealed class ThemeStyle
{
    private ThemeStyle(ResolvedTheme theme, float alpha)
    {
        Theme = theme;
        uint C(string key) => PackedColor.Fade(theme.Color(key).ToAbgr(), alpha);
        float N(string key) => theme.Number(key);

        Desk = C("surface.desk");
        Window = C("surface.window");
        TitleBar = C("surface.titlebar");
        Nav = C("surface.nav");
        Card = C("surface.card");
        Field = C("surface.field");
        Popup = C("surface.popup");

        Edge = C("line.edge");
        Rule = C("line.rule");
        CardLine = C("line.card");

        Title = C("text.title");
        Text = C("text.primary");
        TextSecondary = C("text.secondary");
        TextMuted = C("text.muted");
        TextFaint = C("text.faint");

        House = new(C("house"), C("on.house"));
        HouseSoft = C("house.soft");
        HouseText = C("house.text");
        Accent = new(C("accent"), C("on.accent"));
        AccentHover = C("accent.hover");
        AccentSoft = C("accent.soft");
        AccentLine = C("accent.line");
        AccentText = C("accent.text");

        Ok = new(C("state.ok.bg"), C("state.ok.fg"));
        Wait = new(C("state.wait.bg"), C("state.wait.fg"));
        Miss = new(C("state.miss.bg"), C("state.miss.fg"));
        Neutral = new(C("state.neutral.bg"), C("state.neutral.fg"));
        Danger = new(C("state.danger.bg"), C("state.danger.fg"));

        Shape = ShapeGeometry.ParseKind(theme.Text("shape.kind"));
        WindowCorner = N("shape.window");
        CardCorner = N("shape.card");
        ButtonCorner = N("shape.button");
        ChipCorner = N("shape.chip");
        BadgeCorner = N("shape.badge");
        SwitchCorner = N("shape.switch");
        KnobCorner = N("shape.knob");
        FieldCorner = N("shape.field");

        SpaceUnit = N("space.unit");
        LineWidth = N("line.width");
        CardPadding = N("card.padding");
        CardSeam = theme.Flag("card.seam");
        CardSeamLength = N("card.seamLength");
        CardOrnaments = theme.Names("card.ornaments");
        ButtonHeight = N("button.height");
        ButtonPaddingX = N("button.paddingX");
        ChipHeight = N("chip.height");
        BadgeMinWidth = N("badge.minWidth");
        SwitchWidth = N("switch.width");
        SwitchHeight = N("switch.height");
        TableRowHeight = N("table.rowHeight");
        NavWidth = N("nav.width");
        StatusBarHeight = N("statusbar.height");
        TitleBarHeight = N("titlebar.height");
        FieldHeight = N("field.height");
        NavItemHeight = N("nav.itemHeight");
        Gap = N("layout.gap");
        ContextWidth = N("context.width");
        BodySize = N("type.size.body");
        TypeScale = N("type.scale");
        SpaceTight = N("space.tight");
        SpaceItem = N("space.item");
        SpaceSection = N("space.section");
        SmallSize = N("type.size.small");
        HeadingSize = N("type.size.heading");
        DisplaySize = N("type.size.display");
        TitleSize = N("type.size.title");

        Glint = theme.Flag("glint.enabled")
            ? new GlintSchedule(N("glint.interval"), N("glint.duration"))
            : null;
        TransitionSeconds = N("transition.duration");
        Particles = theme.Text("particles.kind");
        ParticleDensity = N("particles.density");

        DisplayUpper = string.Equals(theme.Text("type.display.case"), "upper", StringComparison.Ordinal);
        DisplayTracking = N("type.display.tracking");
        FontBody = theme.Text("font.body");
        FontDisplay = theme.Text("font.display");
        FontNumeric = theme.Text("font.numeric");
    }

    // How much of its colour a control keeps while it cannot be used, as ImGui's own controls do.
    private const float DisabledAlpha = 0.5f;

    /// <summary>The same theme with every colour faded, for controls that cannot be used; null on that one itself.</summary>
    public ThemeStyle? Disabled { get; private init; }

    /// <summary>The resolved theme this style was read from.</summary>
    public ResolvedTheme Theme { get; }

    /// <summary>Behind a translucent window.</summary>
    public uint Desk { get; }

    /// <summary>The window background.</summary>
    public uint Window { get; }

    /// <summary>The title bar.</summary>
    public uint TitleBar { get; }

    /// <summary>The navigation rail.</summary>
    public uint Nav { get; }

    /// <summary>Cards and panels.</summary>
    public uint Card { get; }

    /// <summary>Inside text fields and combos.</summary>
    public uint Field { get; }

    /// <summary>Popups, tooltips, dialogs.</summary>
    public uint Popup { get; }

    /// <summary>Strong outlines and the window edge.</summary>
    public uint Edge { get; }

    /// <summary>Dividers.</summary>
    public uint Rule { get; }

    /// <summary>The outline of a card.</summary>
    public uint CardLine { get; }

    /// <summary>Titles.</summary>
    public uint Title { get; }

    /// <summary>Body text.</summary>
    public uint Text { get; }

    /// <summary>Values and secondary text.</summary>
    public uint TextSecondary { get; }

    /// <summary>Hints and captions.</summary>
    public uint TextMuted { get; }

    /// <summary>Decoration only.</summary>
    public uint TextFaint { get; }

    /// <summary>The theme's own colour and the text on it.</summary>
    public ColorPair House { get; }

    /// <summary>A quiet house-colour fill.</summary>
    public uint HouseSoft { get; }

    /// <summary>Text in the house colour.</summary>
    public uint HouseText { get; }

    /// <summary>The plugin's accent and the text on it.</summary>
    public ColorPair Accent { get; }

    /// <summary>A filled accent under the pointer.</summary>
    public uint AccentHover { get; }

    /// <summary>A quiet accent fill.</summary>
    public uint AccentSoft { get; }

    /// <summary>An accent outline.</summary>
    public uint AccentLine { get; }

    /// <summary>Text in the accent.</summary>
    public uint AccentText { get; }

    /// <summary>The ok state.</summary>
    public ColorPair Ok { get; }

    /// <summary>The waiting state.</summary>
    public ColorPair Wait { get; }

    /// <summary>The missing state.</summary>
    public ColorPair Miss { get; }

    /// <summary>The not-yet state.</summary>
    public ColorPair Neutral { get; }

    /// <summary>Destructive actions and errors.</summary>
    public ColorPair Danger { get; }

    /// <summary>The corner treatment of every component.</summary>
    public ShapeKind Shape { get; }

    /// <summary>Corner size of windows.</summary>
    public float WindowCorner { get; }

    /// <summary>Corner size of cards.</summary>
    public float CardCorner { get; }

    /// <summary>Corner size of buttons.</summary>
    public float ButtonCorner { get; }

    /// <summary>Corner size of chips.</summary>
    public float ChipCorner { get; }

    /// <summary>Corner size of markers.</summary>
    public float BadgeCorner { get; }

    /// <summary>Corner size of a switch track.</summary>
    public float SwitchCorner { get; }

    /// <summary>Corner size of a switch knob.</summary>
    public float KnobCorner { get; }

    /// <summary>Corner size of fields.</summary>
    public float FieldCorner { get; }

    /// <summary>The spacing step.</summary>
    public float SpaceUnit { get; }

    /// <summary>Width of outlines.</summary>
    public float LineWidth { get; }

    /// <summary>Inner padding of a card.</summary>
    public float CardPadding { get; }

    /// <summary>Whether an emphasised card draws its accent seam.</summary>
    public bool CardSeam { get; }

    /// <summary>Seam length as a share of the card width.</summary>
    public float CardSeamLength { get; }

    /// <summary>Ornaments drawn on cards.</summary>
    public IReadOnlyList<string> CardOrnaments { get; }

    /// <summary>Height of a normal button.</summary>
    public float ButtonHeight { get; }

    /// <summary>Horizontal padding of a button.</summary>
    public float ButtonPaddingX { get; }

    /// <summary>Height of a chip.</summary>
    public float ChipHeight { get; }

    /// <summary>Minimum width of a marker.</summary>
    public float BadgeMinWidth { get; }

    /// <summary>Width of a switch track.</summary>
    public float SwitchWidth { get; }

    /// <summary>Height of a switch track.</summary>
    public float SwitchHeight { get; }

    /// <summary>Height of a table row.</summary>
    public float TableRowHeight { get; }

    /// <summary>Width of the open navigation rail.</summary>
    public float NavWidth { get; }

    /// <summary>Height of the status bar.</summary>
    public float StatusBarHeight { get; }

    /// <summary>Height of the title bar.</summary>
    public float TitleBarHeight { get; }

    /// <summary>Height of text fields, combos and sliders.</summary>
    public float FieldHeight { get; }

    /// <summary>Height of one navigation entry.</summary>
    public float NavItemHeight { get; }

    /// <summary>Width of the context column.</summary>
    public float ContextWidth { get; }

    /// <summary>Space between cards and regions.</summary>
    public float Gap { get; }

    /// <summary>The body size the other sizes are drawn in proportion to.</summary>
    public float BodySize { get; }

    /// <summary>Body text as a multiple of Dalamud's own font size.</summary>
    public float TypeScale { get; }

    /// <summary>Spacing scale, tight: a heading and its content, a label and its control.</summary>
    public float SpaceTight { get; }

    /// <summary>Spacing scale, normal: rows, controls, the lines of a block.</summary>
    public float SpaceItem { get; }

    /// <summary>Spacing scale, section: before a section heading, around a button row, under a bar.</summary>
    public float SpaceSection { get; }

    /// <summary>Size of captions and markers.</summary>
    public float SmallSize { get; }

    /// <summary>Size of card and section headings.</summary>
    public float HeadingSize { get; }

    /// <summary>Size of page headings.</summary>
    public float DisplaySize { get; }

    /// <summary>Size of the window title.</summary>
    public float TitleSize { get; }

    /// <summary>When the glint runs, or null when the theme switches it off.</summary>
    public GlintSchedule? Glint { get; }

    /// <summary>Seconds of a hover or page transition.</summary>
    public float TransitionSeconds { get; }

    /// <summary>The background particle kind.</summary>
    public string Particles { get; }

    /// <summary>Particle density, 0 to 1.</summary>
    public float ParticleDensity { get; }

    /// <summary>Whether titles and headings are set in capitals.</summary>
    public bool DisplayUpper { get; }

    /// <summary>Extra letter spacing of headings.</summary>
    public float DisplayTracking { get; }

    /// <summary>The face of body text and captions, an id from <c>FontFaces</c>.</summary>
    public string FontBody { get; }

    /// <summary>The face of titles and headings.</summary>
    public string FontDisplay { get; }

    /// <summary>The face of figures.</summary>
    public string FontNumeric { get; }

    /// <summary>Reads <paramref name="theme"/> into a style.</summary>
    public static ThemeStyle From(ResolvedTheme theme)
    {
        ArgumentNullException.ThrowIfNull(theme);
        return new ThemeStyle(theme, 1f) { Disabled = new ThemeStyle(theme, DisabledAlpha) };
    }
}
