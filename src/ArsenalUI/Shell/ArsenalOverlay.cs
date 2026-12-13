using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace ArsenalUI;

/// <summary>
/// A frameless window for the game screen, such as a timer or a bite indicator: no title bar,
/// sized to its content, on a background in the theme whose opacity can be lowered or switched
/// off. Unlocked, it is moved by dragging and right-click offers locking and the background;
/// locked, it stays put and lets every click through to the game. Register it with the plugin's
/// WindowSystem like any window; Escape does not close it.
/// </summary>
public abstract class ArsenalOverlay : Window
{
    private const ImGuiWindowFlags OverlayFlags =
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse
        | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing
        | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking;

    private int pushed;

    /// <summary>An overlay of <paramref name="ui"/>; <paramref name="id"/> keeps its place between sessions.</summary>
    protected ArsenalOverlay(ArsenalUi ui, string title, string id)
        : base($"{title}###{ui?.PluginId}.overlay.{id}", OverlayFlags)
    {
        ArgumentNullException.ThrowIfNull(ui);
        Ui = ui;
        RespectCloseHotkey = false;
        DisableWindowSounds = true;
    }

    /// <summary>The host it draws with.</summary>
    protected ArsenalUi Ui { get; }

    /// <summary>Whether it is fixed in place and lets clicks through to the game. Store it in the plugin's configuration.</summary>
    public bool Locked { get; set; }

    /// <summary>The opacity of the background, 0 for none to 1 for solid. Store it in the plugin's configuration.</summary>
    public float BackgroundOpacity { get; set; } = 0.8f;

    /// <summary>
    /// Where the overlay goes, for example next to a game window: while set, it is placed there
    /// every frame and not drawn while the placement says no (the game window is closed, or
    /// something covers the spot). Null for a free overlay the player moves.
    /// </summary>
    public IOverlayPlacement? Placement { get; set; }

    /// <summary>
    /// Whether the overlay may draw before a character is logged in. False by default: with the
    /// host's <see cref="ArsenalUi.ClientState"/> set, it waits for a login.
    /// </summary>
    protected virtual bool ShowBeforeLogin => false;

    internal Vector2 LastSize { get; set; } = new(64f, 64f);

    /// <inheritdoc />
    public override bool DrawConditions()
    {
        if (!ShowBeforeLogin && !Ui.CharacterLoaded)
        {
            return false;
        }

        if (Placement is not { } placement)
        {
            Position = null;
            return true;
        }

        if (!placement.TryPlace(LastSize, out var position))
        {
            return false;
        }

        Position = position;
        PositionCondition = ImGuiCond.Always;
        return true;
    }

    /// <summary>Raised when the overlay's own menu changed <see cref="Locked"/> or <see cref="BackgroundOpacity"/>, so the plugin can save them.</summary>
    public event Action? SettingsChanged;

    /// <inheritdoc />
    public sealed override void PreDraw()
    {
        Flags = OverlayFlags | (Locked ? ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        pushed = 1;
    }

    /// <inheritdoc />
    public sealed override void PostDraw()
    {
        if (pushed == 0)
        {
            return;
        }

        ImGui.PopStyleVar(3);
        ImGui.PopStyleColor(2);
        pushed = 0;
    }

    /// <inheritdoc />
    public sealed override void Draw()
    {
        using var ar = Ui.BeginFrame();
        ar.DrawOverlay(this);
    }

    /// <summary>Draws the overlay's content with the library; it is sized to what is drawn.</summary>
    protected internal abstract void DrawContent(ArFrame ar);

    internal void RaiseSettingsChanged() => SettingsChanged?.Invoke();
}

/// <summary>Places an <see cref="ArsenalOverlay"/>; <c>ArsenalUI.GameUi</c> has placements next to game windows.</summary>
public interface IOverlayPlacement
{
    /// <summary>The top left corner for an overlay of <paramref name="size"/>, in screen pixels; false to hide it this frame.</summary>
    bool TryPlace(Vector2 size, out Vector2 position);
}
