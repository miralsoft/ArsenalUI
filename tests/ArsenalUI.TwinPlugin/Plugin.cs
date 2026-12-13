using System.Numerics;
using System.Reflection;
using System.Runtime.Loader;
using ArsenalUI.Core.Themes;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Interface;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace ArsenalUI.TwinPlugin;

/// <summary>The twin: one window in Ätherit that says which ArsenalUI it runs on.</summary>
public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/arsenaltwin";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly ArsenalUi ui;
    private readonly WindowSystem windows;
    private readonly TwinWindow window;

    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commands)
    {
        ArgumentNullException.ThrowIfNull(pluginInterface);
        ArgumentNullException.ThrowIfNull(commands);
        this.pluginInterface = pluginInterface;
        this.commands = commands;

        ui = new ArsenalUi(pluginInterface, new ThemeOptions(BuiltinThemes.Aetherite));
        windows = new WindowSystem(pluginInterface.InternalName);
        window = new TwinWindow(ui) { IsOpen = true, AllowPinning = true };
        windows.AddWindow(window);
        commands.AddHandler(Command, new CommandInfo((_, _) => window.Toggle()) { HelpMessage = "Opens or closes the ArsenalUI twin." });
        pluginInterface.UiBuilder.Draw += windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi += window.Toggle;
    }

    public void Dispose()
    {
        pluginInterface.UiBuilder.Draw -= windows.Draw;
        pluginInterface.UiBuilder.OpenMainUi -= window.Toggle;
        commands.RemoveHandler(Command);
        windows.RemoveAllWindows();
        ui.Dispose();
    }
}

/// <summary>Shows the ArsenalUI this plugin loaded and a few components to compare with the gallery.</summary>
internal sealed class TwinWindow : ArsenalWindow
{
    private readonly string version;
    private readonly string context;
    private readonly string location;
    private bool on = true;
    private int clicks;

    public TwinWindow(ArsenalUi ui)
        : base(ui, "ArsenalUI Twin", "main")
    {
        Size = new Vector2(620f, 520f);
        SizeCondition = ImGuiCond.FirstUseEver;
        var assembly = typeof(ArsenalUi).Assembly;
        version = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? assembly.GetName().Version?.ToString() ?? "?";
        context = AssemblyLoadContext.GetLoadContext(assembly)?.Name ?? "?";
        location = assembly.Location;
        Buttons.Add(new TitleButton(FontAwesomeIcon.InfoCircle, "The twin of the two-version test", () => ShowToast("Hello from the twin.", ToastKind.Info)));
    }

    protected override bool HasStatusBar => true;

    protected override void DrawContent(ArFrame ar)
    {
        ar.Display("Twin", "A second plugin with its own copy of ArsenalUI. Compare with the gallery's Diagnostics page.");
        using (ar.Card("This plugin's ArsenalUI", emphasis: true))
        {
            ar.KeyValue("Version", version);
            ar.KeyValue("Load context", context);
            ar.KeyValue("Plugin id", ar.PluginId);
            ar.Caption(location);
        }

        ar.Gap();
        using (ar.Card("Components"))
        {
            if (ar.Button("Count"))
            {
                clicks++;
            }

            ImGui.SameLine();
            ar.Badge($"{clicks} clicks", BadgeState.Ok, compact: true);
            ar.Switch("A switch in the twin", ref on);
            ar.ProgressMeter(0.42f, "A meter in the twin");
        }
    }

    protected override void DrawStatus(ArFrame ar) => ImGui.TextUnformatted($"ArsenalUI {version}");
}
