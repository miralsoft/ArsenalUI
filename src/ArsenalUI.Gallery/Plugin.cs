using ArsenalUI.Core.Themes;
using ArsenalUI.GameUi;
using Dalamud.Game.Command;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace ArsenalUI.Gallery;

/// <summary>
/// The gallery plugin. It is also the reference for how a plugin wires ArsenalUI in: one host
/// created here, the plugin's state kept in its own configuration, and the host disposed in
/// <see cref="Dispose"/> after everything that draws with it.
/// </summary>
public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/arsenalgallery";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly ArsenalUi ui;
    private readonly WindowSystem windows;
    private readonly GalleryWindow gallery;
    private bool disposed;

    /// <summary>Wires the gallery up. Services arrive through Dalamud's constructor injection.</summary>
    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commands, IDtrBar dtrBar, IGameGui gameGui, ITextureProvider textures, IPluginLog log, IChatGui chat, INotificationManager notifications, ICondition condition, IClientState clientState)
    {
        ArgumentNullException.ThrowIfNull(pluginInterface);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(dtrBar);
        ArgumentNullException.ThrowIfNull(gameGui);
        ArgumentNullException.ThrowIfNull(log);

        this.pluginInterface = pluginInterface;
        this.commands = commands;

        Configuration = pluginInterface.GetPluginConfig() as GalleryConfiguration ?? new GalleryConfiguration();

        ui = new ArsenalUi(pluginInterface, new ThemeOptions(BuiltinThemes.Forge)
        {
            AllowPlayerChoice = true,
            AllowedThemeIds = BuiltinThemes.Ids,
        }, new ThemeSelection { ThemeId = Configuration.ThemeId, PlayerOverride = ReadPlayerTheme(Configuration.PlayerTheme) });
        ui.SetLanguage(Configuration.Language);
        ui.Textures = textures;
        Textures = textures;
        ui.ClientState = clientState;
        ui.WindowIcon = textures.GetFromGameIcon(new GameIconLookup(62118));
        ui.EffectsEnabled = Configuration.Effects;
        foreach (var diagnostic in ui.Diagnostics)
        {
            log.Warning("{Code}: {Message}", diagnostic.Code, diagnostic.Message);
        }

        // The window system's name carries the plugin's internal name, like every root identifier.
        windows = new WindowSystem(pluginInterface.InternalName);
        Overlay = new GalleryOverlay(ui);
        windows.AddWindow(Overlay);
        TooltipOverlay = new TooltipOverlay(ui, gameGui);
        windows.AddWindow(TooltipOverlay);
        Messenger = new PluginMessenger(chat, "Gallery", notifications);
        GameState = new GameState(condition, clientState);
        Fitted = new FittedWindow(ui);
        windows.AddWindow(Fitted);
        // Closed at load: the gallery opens from the command, the launcher, the server info bar or the
        // plugin installer, never by itself, and so never on the title screen before a login.
        gallery = new GalleryWindow(ui, this) { AllowPinning = true, AllowClickthrough = true };
        gallery.RestoreState(Configuration.Window);
        windows.AddWindow(gallery);

        // The launcher icon and the server info bar entry: each is the other's way back.
        Launcher = ui.CreateLauncher("ArsenalUI Gallery", gallery.Toggle, Configuration.Launcher);
        Launcher.Anchor = new MinimapAnchor(gameGui, log);
        ServerEntry = ui.AddServerInfoEntry(dtrBar, "ArsenalUI Gallery", "Gallery", () =>
        {
            Launcher.Visible = true;
            gallery.Toggle();
        });
        ServerEntry.Tooltip = "Opens the ArsenalUI gallery and shows its launcher icon.";
        ServerEntry.Shown = Configuration.ServerInfoShown;

        gallery.StateChanged += OnChanged;
        ui.ThemeChanged += OnChanged;
        Launcher.StateChanged += OnChanged;

        commands.AddHandler(Command, new CommandInfo(OnCommand) { HelpMessage = "Opens or closes the ArsenalUI gallery." });
        pluginInterface.UiBuilder.Draw += windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += gallery.Toggle;
    }

    /// <summary>The saved settings.</summary>
    internal GalleryConfiguration Configuration { get; }

    /// <summary>The frameless overlay of the workshop page.</summary>
    internal GalleryOverlay Overlay { get; }

    /// <summary>The overlay beside the game's item tooltip.</summary>
    internal TooltipOverlay TooltipOverlay { get; }

    /// <summary>Chat lines and notifications.</summary>
    internal PluginMessenger Messenger { get; }

    /// <summary>Whether the game allows an action now.</summary>
    internal GameState GameState { get; }

    /// <summary>The window whose height follows its content.</summary>
    internal FittedWindow Fitted { get; }

    /// <summary>The server info bar entry.</summary>
    internal ServerInfoEntry ServerEntry { get; }

    /// <summary>The launcher icon.</summary>
    internal LauncherIcon Launcher { get; }

    /// <summary>Dalamud's texture service, for the launcher picture demo.</summary>
    internal ITextureProvider Textures { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        // The draw callback first, then everything else in reverse order of registration, and the
        // ArsenalUI host last, because everything above draws with it and it owns the launcher
        // and the server info bar entry.
        pluginInterface.UiBuilder.Draw -= windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi -= gallery.Toggle;
        commands.RemoveHandler(Command);
        Launcher.StateChanged -= OnChanged;
        ui.ThemeChanged -= OnChanged;
        gallery.StateChanged -= OnChanged;
        Save();
        Messenger.Dispose();
        windows.RemoveAllWindows();
        ui.Dispose();
    }

    /// <summary>Applies and saves the language setting.</summary>
    internal void SetServerInfoShown(bool shown)
    {
        Configuration.ServerInfoShown = shown;
        ServerEntry.Shown = shown;
        Save();
    }

    internal void SetLanguage(string language)
    {
        Configuration.Language = language;
        ui.SetLanguage(language);
        Save();
    }

    /// <summary>Records that the player has seen the release notes up to <paramref name="version"/>.</summary>
    internal void MarkSeen(string version)
    {
        Configuration.LastSeenVersion = version;
        Save();
    }

    private static ThemeDocument? ReadPlayerTheme(string? json) =>
        json is null ? null : ThemeDocument.Parse(json, Core.Tokens.TokenSchema.Default, new List<ThemeDiagnostic>(), "saved player theme");

    private void OnCommand(string command, string arguments)
    {
        // Typed by the player: the gallery may open even before a character is logged in.
        ui.MarkOpenedByPlayer();
        gallery.Toggle();
    }

    private void OnChanged(object? sender, EventArgs e) => Save();

    private void Save()
    {
        Configuration.ThemeId = ui.Selection.ThemeId;
        Configuration.PlayerTheme = ui.Selection.PlayerOverride?.ToJson();
        Configuration.Effects = ui.EffectsEnabled;
        Configuration.Window = gallery.CaptureState();
        pluginInterface.SavePluginConfig(Configuration);
    }
}
