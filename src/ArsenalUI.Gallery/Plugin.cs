using ArsenalUI.Core.Themes;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace ArsenalUI.Gallery;

/// <summary>
/// The gallery plugin. It is also the reference for how a plugin wires ArsenalUI in: one host
/// created here, disposed in <see cref="Dispose"/> after everything that draws with it.
/// </summary>
public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/arsenalgallery";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly ArsenalUi ui;
    private readonly WindowSystem windows;
    private readonly GalleryWindow gallery;
    private readonly GalleryConfiguration configuration;
    private bool disposed;

    /// <summary>Wires the gallery up. Services arrive through Dalamud's constructor injection.</summary>
    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commands, IPluginLog log)
    {
        ArgumentNullException.ThrowIfNull(pluginInterface);
        ArgumentNullException.ThrowIfNull(commands);
        ArgumentNullException.ThrowIfNull(log);

        this.pluginInterface = pluginInterface;
        this.commands = commands;

        configuration = pluginInterface.GetPluginConfig() as GalleryConfiguration ?? new GalleryConfiguration();

        ui = new ArsenalUi(pluginInterface, new ThemeOptions(BuiltinThemes.Forge)
        {
            AllowPlayerChoice = true,
            AllowedThemeIds = BuiltinThemes.Ids,
        }, new ThemeSelection { ThemeId = configuration.ThemeId });
        foreach (var diagnostic in ui.Diagnostics)
        {
            log.Warning("{Code}: {Message}", diagnostic.Code, diagnostic.Message);
        }

        // The window system's name carries the plugin's internal name, like every root identifier.
        windows = new WindowSystem(pluginInterface.InternalName);
        gallery = new GalleryWindow(ui) { IsOpen = true, AllowPinning = true, AllowClickthrough = true };
        gallery.RestoreState(configuration.Window);
        gallery.Round = configuration.Round;
        gallery.StateChanged += OnChanged;
        ui.ThemeChanged += OnChanged;
        windows.AddWindow(gallery);

        commands.AddHandler(Command, new CommandInfo(OnCommand) { HelpMessage = "Opens or closes the ArsenalUI gallery." });
        pluginInterface.UiBuilder.Draw += windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += gallery.Toggle;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        // The draw callback first, then everything else in reverse order of registration, and the
        // ArsenalUI host last, because everything above draws with it.
        pluginInterface.UiBuilder.Draw -= windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi -= gallery.Toggle;
        ui.ThemeChanged -= OnChanged;
        gallery.StateChanged -= OnChanged;
        Save();
        commands.RemoveHandler(Command);
        windows.RemoveAllWindows();
        ui.Dispose();
    }

    private void OnCommand(string command, string arguments) => gallery.Toggle();

    private void OnChanged(object? sender, EventArgs e) => Save();

    private void Save()
    {
        configuration.ThemeId = ui.Selection.ThemeId;
        configuration.Round = gallery.Round;
        configuration.Window = gallery.CaptureState();
        pluginInterface.SavePluginConfig(configuration);
    }
}
