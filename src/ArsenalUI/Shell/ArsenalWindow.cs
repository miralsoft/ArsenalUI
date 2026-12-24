using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace ArsenalUI;

/// <summary>
/// A Dalamud window drawn entirely in the theme: its own title bar with the window's title, the
/// plugin's buttons, Dalamud's title bar buttons and the pin and opacity options; an optional
/// navigation rail; the content; an optional status bar. Dalamud's window system still owns it,
/// so focus, the close hotkey and the remembered position and size work as for any window.
/// </summary>
/// <remarks>
/// The ImGui name is <c>title###PluginId.id</c>: the visible title can change while the window
/// keeps its identity, and the plugin's id keeps two plugins' windows apart in ImGui's shared
/// context (shared-library blueprint section 4).
/// </remarks>
public abstract partial class ArsenalWindow : Window
{
    private const ImGuiWindowFlags ShellFlags =
        ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoCollapse;

    private int pushedColors;
    private int pushedVars;

    /// <summary>Creates the window.</summary>
    /// <param name="ui">The plugin's ArsenalUI host.</param>
    /// <param name="title">The visible title.</param>
    /// <param name="id">A name unique among this plugin's windows; never shown.</param>
    /// <param name="flags">Further ImGui window flags.</param>
    protected ArsenalWindow(ArsenalUi ui, string title, string id, ImGuiWindowFlags flags = ImGuiWindowFlags.None)
        : base($"{title}###{ui?.PluginId}.{id}", flags | ShellFlags)
    {
        ArgumentNullException.ThrowIfNull(ui);
        Ui = ui;
        Title = title;
        HandleName = $"##{ui.PluginId}.{id}.click-through";
    }

    /// <summary>
    /// Whether the window may always draw before a character is logged in, for a window that has to
    /// work at the title screen. False by default: with the host's <see cref="ArsenalUi.ClientState"/>
    /// set, a window that opens by itself waits for a login, while one the player opens on purpose
    /// (from the plugin installer, or after <see cref="ArsenalUi.MarkOpenedByPlayer"/>) shows at once.
    /// </summary>
    protected virtual bool ShowBeforeLogin => false;

    /// <inheritdoc />
    /// <remarks>
    /// Call the base when overriding: it holds a window that opened by itself back before a login.
    /// </remarks>
    public override bool DrawConditions()
    {
        // DrawConditions runs every frame while the window is open, so a gap means it just opened;
        // whether the player asked for it is decided at that moment and kept until it closes.
        var frameNow = ImGui.GetFrameCount();
        if (frameNow != lastConditionFrame + 1)
        {
            openedByPlayer = Ui.AskedByPlayerJustNow();
        }

        lastConditionFrame = frameNow;
        return ShowBeforeLogin || openedByPlayer || Ui.CharacterLoaded;
    }

    private int lastConditionFrame = -2;
    private bool openedByPlayer;

    /// <summary>The plugin's ArsenalUI host.</summary>
    protected ArsenalUi Ui { get; }

    /// <summary>The title shown in the title bar.</summary>
    public string Title { get; set; }

    /// <summary>A short line beside the title, for example the plugin's version or the current view.</summary>
    public string? Subtitle { get; set; }

    /// <summary>The plugin's own title bar buttons, drawn right to left before Dalamud's.</summary>
    public IList<TitleButton> Buttons { get; } = new List<TitleButton>();

    /// <summary>
    /// The plugin's entries in the window options menu behind the three dots, drawn above pin,
    /// opacity and click-through; for example "Start fishing". With entries here the menu is offered
    /// even where pinning is not.
    /// </summary>
    public IList<WindowMenuItem> WindowMenuItems { get; } = new List<WindowMenuItem>();

    /// <summary>
    /// Whether the window offers its menu behind the three dots at all. Off for a small dialog where
    /// pinning, opacity and click-through have no use; on by default.
    /// </summary>
    public bool ShowWindowMenu { get; set; } = true;

    /// <summary>
    /// The icon before the title, in the open title bar and in the folded and compact bars, for
    /// example the plugin's icon from <c>ITextureProvider.GetFromFile</c>; asked for every frame. Null
    /// for the host's <see cref="ArsenalUi.WindowIcon"/>, and the diamond where that is null too.
    /// </summary>
    public Dalamud.Interface.Textures.ISharedImmediateTexture? TitleIcon { get; set; }

    /// <summary>
    /// Keeps the title as written where the theme sets titles in capitals, for a title such as a
    /// file name whose case matters. Off by default.
    /// </summary>
    public bool KeepTitleCase { get; set; }

    internal bool HasWindowOptions => ShowWindowMenu && (AllowPinning || WindowMenuItems.Count > 0);

    /// <summary>The entries of the navigation rail; empty for a window without one.</summary>
    public IList<NavItem> Navigation { get; } = new List<NavItem>();

    /// <summary>
    /// Whether the window has a header region above the content: a fixed strip for search, filters
    /// and a view switch that stays while the content scrolls. <see cref="DrawHeader"/> fills it.
    /// </summary>
    protected virtual bool HasHeader => false;

    /// <summary>
    /// Whether the window has a toolbar: a band across the whole window under the title bar, above
    /// the navigation rail and the content, for what belongs to the window on every page, such as its
    /// progress and its main switch. <see cref="DrawToolbar"/> fills it. Unlike the header region it
    /// is not part of a page. Hidden while the window is folded, where the compact bar takes over.
    /// </summary>
    protected virtual bool HasToolbar => false;

    /// <summary>Whether the window has a status bar; <see cref="DrawStatus"/> fills it.</summary>
    protected virtual bool HasStatusBar => false;

    /// <inheritdoc />
    public sealed override void PreDraw()
    {
        if (FitToContent is { } fit && !IsCompact && Fold == FoldState.None)
        {
            // Fitted to what was drawn last frame, within the limits; taller content scrolls.
            var scale = Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale * Ui.TextScale;
            var screen = ImGui.GetMainViewport().WorkSize;
            var width = fit.Width is { } w ? w * scale : LastWidth > 0f ? LastWidth : Size?.X * scale ?? 400f * scale;
            var minimum = MathF.Min(fit.MinHeight * scale, screen.Y);
            var height = Math.Clamp(FittedHeight > 0f ? FittedHeight : minimum, minimum, MathF.Max(minimum, screen.Y * Math.Clamp(fit.MaxScreenShare, 0.2f, 1f)));
            FitSize(new Vector2(MathF.Min(width, screen.X), height));
        }
        else if (FitHeightToContent && FittedHeight > 0f && !IsCompact && Fold == FoldState.None)
        {
            FitSize(new Vector2(LastWidth, FittedHeight));
        }

        // The window's own background, border and padding are replaced by the shell, so they are
        // switched off for the ImGui window and drawn in the theme's shape instead. Popped in
        // PostDraw, which Dalamud calls in the same draw call (UI-04).
        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0u);
        ImGui.PushStyleColor(ImGuiCol.Border, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, 0u);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, Ui.Style.AccentLine);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, Ui.Style.Accent.Fill);
        pushedColors = 5;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        pushedVars = 3;
        PreDrawShell();
    }

    // Dalamud applies Size and SizeCondition after PreDraw, so a size set straight on ImGui here
    // would be replaced by the window's own Size (often FirstUseEver, then never again). The
    // fitted size goes through those properties instead; Dalamud scales Size by the global scale.
    private void FitSize(Vector2 pixels)
    {
        Size = pixels / Dalamud.Interface.Utility.ImGuiHelpers.GlobalScale;
        SizeCondition = ImGuiCond.Always;
    }

    /// <inheritdoc />
    public sealed override void PostDraw()
    {
        PostDrawShell();
        ImGui.PopStyleVar(pushedVars);
        ImGui.PopStyleColor(pushedColors);
        pushedVars = 0;
        pushedColors = 0;
    }

    /// <inheritdoc />
    public sealed override void Draw()
    {
        using var ar = Ui.BeginFrame();
        ar.DrawWindow(this);
    }

    /// <summary>Draws the content of the current page. The cursor starts inside the content region's padding.</summary>
    protected internal abstract void DrawContent(ArFrame ar);

    /// <summary>Draws the header region; its height follows what is drawn.</summary>
    protected internal virtual void DrawHeader(ArFrame ar)
    {
    }

    /// <summary>Draws the toolbar; its height follows what is drawn.</summary>
    protected internal virtual void DrawToolbar(ArFrame ar)
    {
    }

    /// <summary>Draws the status bar's content, left to right on one line.</summary>
    protected internal virtual void DrawStatus(ArFrame ar)
    {
    }

    /// <summary>For a subclass that needs its own pushes before the window begins; popped in <see cref="PostDrawShell"/>.</summary>
    protected virtual void PreDrawShell()
    {
    }

    /// <summary>Pops whatever <see cref="PreDrawShell"/> pushed.</summary>
    protected virtual void PostDrawShell()
    {
    }

    internal string HandleName { get; }

    internal System.Numerics.Vector2 CloseButtonMin { get; set; }

    internal float CloseButtonSize { get; set; }

    internal bool StatusBar => HasStatusBar;

    internal bool HeaderRegion => HasHeader;

    internal bool ToolbarRegion => HasToolbar;

    /// <summary>The toolbar's height as measured last frame.</summary>
    internal float ToolbarHeight { get; set; }

    /// <summary>The header's height as measured last frame.</summary>
    internal float HeaderHeight { get; set; }

    internal void CloseFromTitleBar() => IsOpen = false;

    /// <summary>
    /// Whether the window's height follows its content, for a compact view whose length changes:
    /// the player sets the width, the height fits what is drawn.
    /// </summary>
    public bool FitHeightToContent { get; set; }

    /// <summary>
    /// Whether the window fits its content, for a small dialog that should neither open too small
    /// nor show a scrollbar: the height follows what is drawn, every frame, between the minimum and
    /// the share of the screen given; content taller than that scrolls. The width is the one given,
    /// or the window's own, which the player may still change. While it fits, the window sets its own
    /// <c>Size</c> and <c>SizeCondition</c>. Null to size the window as usual.
    /// </summary>
    public ContentFit? FitToContent { get; set; }

    internal float FittedHeight { get; set; }

    /// <summary>Raised once when a page throws while it is drawn: log it, offer a report. The page shows the error page until the player tries again.</summary>
    public event EventHandler<PageFailedEventArgs>? PageFailed;

    /// <summary>What "Report a problem" on the error page does, for example opening the plugin's report window; null hides the button.</summary>
    public Action<PageFailure>? ReportProblem { get; set; }

    /// <summary>The error page's title instead of the library's, or null.</summary>
    public string? ErrorPageTitle { get; set; }

    // The pages that threw, by page, until the player tries again.
    internal Dictionary<int, PageFailure> PageFailures { get; } = [];

    internal void RaisePageFailed(PageFailure failure) => PageFailed?.Invoke(this, new PageFailedEventArgs(failure));

    // How far the content reached past the view sideways last frame, for its scrollbar.
    internal float ContentOverflowX { get; set; }

    // Whether the content area offers a sideways scrollbar, switched with a margin each way.
    internal bool SidewaysScroll { get; set; }

    internal float LastWidth { get; set; }
}

/// <summary>How an <see cref="ArsenalWindow"/> fits its content: see <see cref="ArsenalWindow.FitToContent"/>.</summary>
public sealed record ContentFit
{
    /// <summary>The smallest height in unscaled pixels.</summary>
    public float MinHeight { get; init; } = 120f;

    /// <summary>The largest share of the screen's height, from 0.2 to 1.</summary>
    public float MaxScreenShare { get; init; } = 0.85f;

    /// <summary>The width in unscaled pixels, or null for the window's own width.</summary>
    public float? Width { get; init; }
}
