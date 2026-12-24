using System.Diagnostics;
using ArsenalUI.Core.Localization;
using ArsenalUI.Core.Themes;
using ArsenalUI.Core.Tokens;
using ArsenalUI.Drawing;
using Dalamud.Plugin;

namespace ArsenalUI;

/// <summary>
/// The one object a plugin creates to use ArsenalUI. It owns everything the library creates on
/// the plugin's behalf and releases it in <see cref="Dispose"/>, which the plugin calls in its own
/// teardown. Dalamud injects nothing into a library, so the plugin hands in what it needs here.
/// </summary>
/// <remarks>
/// Create exactly one per plugin, in the plugin's entry point, and dispose it in the same
/// reverse-order block as everything else the plugin registers. The library keeps no static
/// state: a second plugin using ArsenalUI has its own copy, its own host and its own theme.
/// </remarks>
/// <example>
/// <code>
/// ui = new ArsenalUi(pluginInterface, new ThemeOptions(BuiltinThemes.Forge));
/// // in a window's Draw():
/// using var ar = ui.BeginFrame();
/// if (ar.Button("Start")) { ... }
/// </code>
/// </example>
public sealed class ArsenalUi : IDisposable
{
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly List<ThemeDiagnostic> registryDiagnostics = [];
    private readonly List<ThemeDiagnostic> diagnostics = [];
    private readonly ArFrame frame;
    private readonly List<ServerInfoEntry> serverInfoEntries = [];
    private readonly List<LauncherIcon> launchers = [];
    private readonly Dictionary<string, ThemeStyle> previews = new(StringComparer.Ordinal);
    private ThemeOptions options;
    private ThemeSelection selection;
    private bool disposed;

    /// <summary>Creates the host and resolves the plugin's theme.</summary>
    /// <param name="pluginInterface">The plugin's own interface, as Dalamud handed it to the plugin.</param>
    /// <param name="options">The plugin's theme decisions: default theme, which themes a player may pick, accent.</param>
    /// <param name="selection">The player's stored choice, if the plugin allows one and has stored one.</param>
    public ArsenalUi(IDalamudPluginInterface pluginInterface, ThemeOptions options, ThemeSelection? selection = null)
    {
        ArgumentNullException.ThrowIfNull(pluginInterface);
        ArgumentNullException.ThrowIfNull(options);

        this.pluginInterface = pluginInterface;
        this.options = options;
        this.selection = selection ?? new ThemeSelection();

        // The plugin's internal name is unique among loaded plugins, so every root-level window or
        // identifier the library creates carries it (shared-library blueprint section 4).
        PluginId = pluginInterface.InternalName;

        Registry = new ThemeRegistry();
        BuiltinThemes.Register(Registry, TokenSchema.Default, registryDiagnostics);

        Style = Resolve();
        Fonts = new FontSet(pluginInterface.UiBuilder, Style, ReportFont);
        Language = LanguageResolver.Resolve(null, pluginInterface.UiLanguage, TextCatalog.Languages);
        Texts = new LibraryText(TextCatalog.Load(Language), pluginInterface.UiLanguage);
        pluginInterface.LanguageChanged += OnHostLanguageChanged;
        pluginInterface.UiBuilder.OpenMainUi += MarkOpenedByPlayer;
        pluginInterface.UiBuilder.OpenConfigUi += MarkOpenedByPlayer;
        frame = new ArFrame(this);
    }

    /// <summary>Raised after the active theme changed, so a plugin can store the selection.</summary>
    public event EventHandler? ThemeChanged;

    /// <summary>The consuming plugin's internal name; part of every root-level ImGui identifier the library creates.</summary>
    public string PluginId { get; }

    /// <summary>The plugin's version from its manifest, for diagnostics.</summary>
    internal string PluginVersion => pluginInterface.Manifest.AssemblyVersion?.ToString() ?? "?";

    /// <summary>The themes this host knows: the built-in presets and whatever the plugin added.</summary>
    public ThemeRegistry Registry { get; }

    /// <summary>The plugin's theme decisions.</summary>
    public ThemeOptions Options => options;

    /// <summary>The player's choice as currently applied.</summary>
    public ThemeSelection Selection => selection;

    /// <summary>The active theme, read into fields for the draw path.</summary>
    public ThemeStyle Style { get; private set; }

    /// <summary>
    /// What went wrong or was ignored while loading themes and resolving the active one. Nothing in
    /// here stops drawing; a plugin may log it or show it in a developer view.
    /// </summary>
    public IReadOnlyList<ThemeDiagnostic> Diagnostics => diagnostics;

    /// <summary>Why a font face could not be loaded, if one could not; for a developer view. Empty when every face loaded.</summary>
    public IEnumerable<string> FontLoadErrors => Fonts.LoadErrors();

    /// <summary>How long the last frame scope was open, in microseconds. For the gallery's cost overlay.</summary>
    public double LastFrameMicroseconds { get; private set; }

    /// <summary>
    /// Whether effects run: hover and page transitions, the glint, particles, folding. A plugin binds
    /// this to a setting of its own; Dalamud's reduced-motion request switches them off as well.
    /// </summary>
    public bool EffectsEnabled { get; set; } = true;

    /// <summary>
    /// The plugin's own text size on top of Dalamud's scale, 0.8 to 1.6: text and the spacing
    /// around it grow together in this plugin's windows and overlays. Popups and tooltips keep the
    /// Dalamud size. Offer it with <see cref="ArFrame.TextScaleSetting"/> and store it.
    /// </summary>
    public float TextScale
    {
        get => textScale;
        set => textScale = Math.Clamp(float.IsFinite(value) ? value : 1f, 0.8f, 1.6f);
    }

    private float textScale = 1f;

    /// <summary>The plugin's interface to Dalamud, for components that look at other plugins.</summary>
    internal IDalamudPluginInterface PluginInterface => pluginInterface;

    /// <summary>Whether motion is off this frame: the player switched effects off or Dalamud asks for reduced motion.</summary>
    public bool ReducedMotion => !EffectsEnabled || pluginInterface.UiBuilder.ShouldUseReducedMotion;

    /// <summary>
    /// Dalamud's texture service, for game icons. Optional: without it, <c>GameIcon</c> draws a
    /// placeholder. The plugin hands in its injected <c>ITextureProvider</c>.
    /// </summary>
    public Dalamud.Plugin.Services.ITextureProvider? Textures { get; set; }

    /// <summary>
    /// Dalamud's client state, as injected into the plugin. While it is set, nothing of the library's
    /// own appears by itself before a character is logged in: no launcher icon, no server info bar
    /// entry, no <see cref="ArsenalOverlay"/>, and no <see cref="ArsenalWindow"/> that opened by itself.
    /// A window the player opens on purpose, from the plugin installer or after
    /// <see cref="MarkOpenedByPlayer"/>, shows at once, so the installer's buttons are never dead.
    /// What the player chose, such as a hidden launcher, is not touched. Null keeps everything drawn
    /// from the moment the plugin loads.
    /// </summary>
    public Dalamud.Plugin.Services.IClientState? ClientState { get; set; }

    /// <summary>
    /// The icon before the title of every window of this plugin that sets none of its own, for
    /// example the plugin's icon from <c>ITextureProvider.GetFromFile</c>; asked for every frame.
    /// Null for the theme's diamond.
    /// </summary>
    public Dalamud.Interface.Textures.ISharedImmediateTexture? WindowIcon { get; set; }

    /// <summary>True when a character is logged in, or when <see cref="ClientState"/> is not set.</summary>
    public bool CharacterLoaded => ClientState is not { IsLoggedIn: false };

    /// <summary>
    /// Says that the player just asked for a window, for example with the plugin's command. A window
    /// that opens within a moment of it may show before a character is logged in, as one opened from
    /// the plugin installer does on its own; a window that opens by itself still waits for a login.
    /// The installer's open and settings buttons are noted without this call.
    /// </summary>
    public void MarkOpenedByPlayer() => Interlocked.Exchange(ref lastPlayerRequest, Environment.TickCount64);

    // When the player last asked for a window, in milliseconds since system start; 0 for never.
    private long lastPlayerRequest;

    /// <summary>True when the player asked for a window within the last two seconds.</summary>
    internal bool AskedByPlayerJustNow()
    {
        var asked = Interlocked.Read(ref lastPlayerRequest);
        return asked != 0 && Environment.TickCount64 - asked <= 2000;
    }

    /// <summary>The language the library's own words are shown in, "en" or "de".</summary>
    public string Language { get; private set; }

    /// <summary>The player's language setting: a code, or "auto" (or null) to follow Dalamud.</summary>
    public string? LanguageSetting { get; private set; }

    /// <summary>
    /// Sets the language of the library's own words. A plugin with its own language setting passes
    /// the same value here; "auto" or null follows Dalamud and keeps following it.
    /// </summary>
    public void SetLanguage(string? setting)
    {
        ThrowIfDisposed();
        LanguageSetting = setting;
        ApplyLanguage();
    }

    /// <summary>Adds a theme the plugin wrote, for example its own on top of a preset, and re-resolves.</summary>
    /// <param name="document">The theme. A document with an id that already exists replaces it.</param>
    public void AddTheme(ThemeDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ThrowIfDisposed();
        Registry.Add(document, registryDiagnostics);
        Apply();
    }

    /// <summary>Changes the plugin's theme decisions and re-resolves.</summary>
    public void Configure(ThemeOptions newOptions)
    {
        ArgumentNullException.ThrowIfNull(newOptions);
        ThrowIfDisposed();
        options = newOptions;
        Apply();
    }

    /// <summary>Applies a player's choice. Ignored, with a diagnostic, where the plugin does not allow it.</summary>
    public void Select(ThemeSelection newSelection)
    {
        ArgumentNullException.ThrowIfNull(newSelection);
        ThrowIfDisposed();
        selection = newSelection;
        Apply();
    }

    /// <summary>
    /// Adds the plugin's entry to Dalamud's server info bar. The host removes it on dispose.
    /// </summary>
    /// <param name="dtrBar">Dalamud's server info bar service, as injected into the plugin.</param>
    /// <param name="title">The entry's unique title, usually the plugin's name.</param>
    /// <param name="text">The text shown in the bar.</param>
    /// <param name="onClick">What a click does, usually opening the main window.</param>
    public ServerInfoEntry AddServerInfoEntry(Dalamud.Plugin.Services.IDtrBar dtrBar, string title, string text, Action onClick)
    {
        ArgumentNullException.ThrowIfNull(dtrBar);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(onClick);
        ThrowIfDisposed();
        var entry = new ServerInfoEntry(dtrBar, title, text, onClick);
        if (serverInfoEntries.Count == 0)
        {
            pluginInterface.UiBuilder.Draw += SyncServerInfoEntries;
        }

        serverInfoEntries.Add(entry);
        entry.Sync(CharacterLoaded);
        return entry;
    }

    /// <summary>
    /// Creates the plugin's launcher icon. The host draws it from then on and removes it on dispose.
    /// Offer a way to show it again once the player hid it, for example a setting and the server
    /// info bar entry.
    /// </summary>
    /// <param name="tooltip">Shown on hover, usually the plugin's name; its first letter makes the default icon.</param>
    /// <param name="onClick">What a click does, usually opening the main window.</param>
    /// <param name="state">The saved state, or null for a new one.</param>
    public LauncherIcon CreateLauncher(string tooltip, Action onClick, LauncherState? state = null)
    {
        ArgumentNullException.ThrowIfNull(tooltip);
        ArgumentNullException.ThrowIfNull(onClick);
        ThrowIfDisposed();
        var launcher = new LauncherIcon(PluginId, tooltip, onClick, state ?? new LauncherState()) { Title = pluginInterface.Manifest.Name };
        if (launchers.Count == 0)
        {
            pluginInterface.UiBuilder.Draw += DrawLaunchers;
        }

        launchers.Add(launcher);
        return launcher;
    }

    /// <summary>
    /// Opens the frame scope that every component is drawn through. Call it at the start of a
    /// window's <c>Draw</c> and dispose it at the end of the same call, with a <c>using</c>
    /// declaration: it pushes the theme onto ImGui's shared style stack and must pop it before
    /// another plugin draws.
    /// </summary>
    /// <exception cref="InvalidOperationException">A frame scope of this host is already open.</exception>
    public ArFrame BeginFrame()
    {
        ThrowIfDisposed();
        frame.Open(Style, ReducedMotion);
        return frame;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        // Reverse order of creation. Windows belong to the plugin's own window system, which
        // the plugin empties before it disposes this host.
        if (launchers.Count > 0)
        {
            pluginInterface.UiBuilder.Draw -= DrawLaunchers;
            launchers.Clear();
        }

        if (serverInfoEntries.Count > 0)
        {
            pluginInterface.UiBuilder.Draw -= SyncServerInfoEntries;
        }

        foreach (var entry in serverInfoEntries)
        {
            entry.Dispose();
        }

        serverInfoEntries.Clear();
        pluginInterface.LanguageChanged -= OnHostLanguageChanged;
        pluginInterface.UiBuilder.OpenMainUi -= MarkOpenedByPlayer;
        pluginInterface.UiBuilder.OpenConfigUi -= MarkOpenedByPlayer;
        ThemeChanged = null;
        Fonts.Dispose();
    }

    internal FontSet Fonts { get; }

    /// <summary>The themes a player may pick here, in the registry's order.</summary>
    public IReadOnlyList<string> OfferedThemes { get; private set; } = [];

    /// <summary>
    /// How a theme looks with this plugin's accent, for a picker tile. Resolved once and kept until
    /// the themes or the options change.
    /// </summary>
    internal ThemeStyle Preview(string id)
    {
        if (!previews.TryGetValue(id, out var style))
        {
            var layers = ThemeComposer.Compose(Registry, options with { DefaultThemeId = id, AllowPlayerChoice = false }, null, []);
            style = ThemeStyle.From(ThemeResolver.Resolve(TokenSchema.Default, layers));
            previews[id] = style;
        }

        return style;
    }

    internal LibraryText Texts { get; private set; }

    /// <summary>Dalamud's interface builder of the consuming plugin.</summary>
    internal Dalamud.Interface.IUiBuilder UiBuilder => pluginInterface.UiBuilder;

    internal void RecordFrame(long startTimestamp) =>
        LastFrameMicroseconds = Stopwatch.GetElapsedTime(startTimestamp).TotalMicroseconds;

    private void Apply()
    {
        previews.Clear();
        Style = Resolve();
        Fonts.Update(Style);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private ThemeStyle Resolve()
    {
        OfferedThemes = options.AllowPlayerChoice
            ? Registry.Ids.Where(id => id != ThemeDocument.BaseId && options.Allows(id)).ToList()
            : [];
        diagnostics.Clear();
        diagnostics.AddRange(registryDiagnostics);
        var layers = ThemeComposer.Compose(Registry, options, options.AllowPlayerChoice ? selection : null, diagnostics);
        var resolved = ThemeResolver.Resolve(TokenSchema.Default, layers);
        diagnostics.AddRange(resolved.Diagnostics);
        return ThemeStyle.From(resolved);
    }

    private void DrawLaunchers()
    {
        if (disposed || !CharacterLoaded)
        {
            return;
        }

        using var ar = BeginFrame();
        foreach (var launcher in launchers)
        {
            launcher.Draw(ar);
        }
    }

    private void SyncServerInfoEntries()
    {
        if (disposed)
        {
            return;
        }

        var loaded = CharacterLoaded;
        foreach (var entry in serverInfoEntries)
        {
            entry.Sync(loaded);
        }
    }

    private void ReportFont(string message)
    {
        if (!diagnostics.Exists(d => d.Message == message))
        {
            diagnostics.Add(new ThemeDiagnostic(DiagnosticSeverity.Warning, "font-unavailable", message, "fonts"));
        }
    }

    private void OnHostLanguageChanged(string language) => ApplyLanguage();

    private void ApplyLanguage()
    {
        Language = LanguageResolver.Resolve(LanguageSetting, pluginInterface.UiLanguage, TextCatalog.Languages);
        Texts = new LibraryText(TextCatalog.Load(Language), pluginInterface.UiLanguage);
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(disposed, this);
}
