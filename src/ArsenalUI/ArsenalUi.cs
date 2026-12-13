using System.Diagnostics;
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
        Fonts = new FontSet(pluginInterface.UiBuilder, Style);
        frame = new ArFrame(this);
    }

    /// <summary>Raised after the active theme changed, so a plugin can store the selection.</summary>
    public event EventHandler? ThemeChanged;

    /// <summary>The consuming plugin's internal name; part of every root-level ImGui identifier the library creates.</summary>
    public string PluginId { get; }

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

    /// <summary>How long the last frame scope was open, in microseconds. For the gallery's cost overlay.</summary>
    public double LastFrameMicroseconds { get; private set; }

    /// <summary>Whether Dalamud asks for reduced motion; every effect stops when it does.</summary>
    public bool ReducedMotion => pluginInterface.UiBuilder.ShouldUseReducedMotion;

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
        ThemeChanged = null;
        Fonts.Dispose();
    }

    internal FontSet Fonts { get; }

    /// <summary>Dalamud's interface builder of the consuming plugin.</summary>
    internal Dalamud.Interface.IUiBuilder UiBuilder => pluginInterface.UiBuilder;

    internal void RecordFrame(long startTimestamp) =>
        LastFrameMicroseconds = Stopwatch.GetElapsedTime(startTimestamp).TotalMicroseconds;

    private void Apply()
    {
        Style = Resolve();
        Fonts.Update(Style);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private ThemeStyle Resolve()
    {
        diagnostics.Clear();
        diagnostics.AddRange(registryDiagnostics);
        var layers = ThemeComposer.Compose(Registry, options, options.AllowPlayerChoice ? selection : null, diagnostics);
        var resolved = ThemeResolver.Resolve(TokenSchema.Default, layers);
        diagnostics.AddRange(resolved.Diagnostics);
        return ThemeStyle.From(resolved);
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(disposed, this);
}
