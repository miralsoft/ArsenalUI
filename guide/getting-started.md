# Getting started

## Install

Reference the package with an exact version. Each plugin ships its own copy, and the exact pin
means your plugin changes its look when you decide, not when a restore runs.

```xml
<PackageReference Include="ArsenalUI" Version="[1.3.0]" />
```

The package carries `ArsenalUI.dll` and `ArsenalUI.Core.dll`. It contains no Dalamud assembly and
declares no dependency: Dalamud comes from the game, as for every plugin. Ship the licence texts
with your plugin (see the README's licence section).

## One host per plugin

Create one `ArsenalUi` in your plugin's constructor and dispose it last in your plugin's
`Dispose`. Everything the library creates for you (fonts, the launcher, the server info bar
entry, its draw callbacks) hangs off this object and goes away with it.

```csharp
public sealed class Plugin : IDalamudPlugin
{
    private readonly ArsenalUi ui;
    private readonly WindowSystem windows;
    private readonly MainWindow main;

    public Plugin(IDalamudPluginInterface pluginInterface)
    {
        ui = new ArsenalUi(pluginInterface, new ThemeOptions(BuiltinThemes.Forge));
        windows = new WindowSystem(pluginInterface.InternalName);
        main = new MainWindow(ui);
        windows.AddWindow(main);
        pluginInterface.UiBuilder.Draw += windows.Draw;
        // ...
    }

    public void Dispose()
    {
        // the draw callback first, the host last
        pluginInterface.UiBuilder.Draw -= windows.Draw;
        windows.RemoveAllWindows();
        ui.Dispose();
    }
}
```

## A first window

Derive from `ArsenalWindow`. It draws the title bar, the frame and the optional regions; you fill
the content.

```csharp
internal sealed class MainWindow : ArsenalWindow
{
    private bool onlyAvailable;

    public MainWindow(ArsenalUi ui)
        : base(ui, "Complete Fishbook", "main")
    {
        Size = new Vector2(900, 640);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    protected override void DrawContent(ArFrame ar)
    {
        ar.Display("Today", "What you can fish right now.");
        using (ar.Card("Filters"))
        {
            ar.Switch("Only fish available now", ref onlyAvailable);
        }
    }
}
```

## Drawing in a window of your own

Any draw call can use the components through a frame scope. The scope pushes the theme onto
ImGui's style stack and pops it when it is disposed, so open it with `using` at the start of the
draw call and let it close at the end of the same call.

```csharp
public override void Draw()
{
    using var ar = ui.BeginFrame();
    if (ar.Button("Start")) { Start(); }
}
```
