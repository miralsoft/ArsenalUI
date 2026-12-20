using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>Where the launcher icon was and whether it was shown; kept in the plugin's configuration.</summary>
public sealed class LauncherState
{
    /// <summary>The icon's position on screen; both 0 when never placed.</summary>
    public float X { get; set; }

    /// <summary>The icon's position on screen.</summary>
    public float Y { get; set; }

    /// <summary>Whether the player hid the icon.</summary>
    public bool Hidden { get; set; }

    /// <summary>Whether the icon follows its anchor, for example the minimap.</summary>
    public bool Anchored { get; set; }

    /// <summary>Whether the player locked the icon in place, so it cannot be dragged.</summary>
    public bool Locked { get; set; }
}

/// <summary>An entry the plugin adds to the launcher icon's right-click menu, above the standard ones.</summary>
/// <param name="Label">The text.</param>
/// <param name="Click">What it does.</param>
public sealed record LauncherMenuItem(string Label, Action Click)
{
    /// <summary>An icon before the text, from Dalamud's FontAwesome set, or null.</summary>
    public Dalamud.Interface.FontAwesomeIcon? Icon { get; init; }
}

/// <summary>
/// A screen point the launcher icon can attach to. ArsenalUI.GameUi offers the minimap; anything
/// that reads the game's own interface lives there, never in the main package.
/// </summary>
public interface ILauncherAnchor
{
    /// <summary>The bottom-left corner of what the icon attaches to, in screen pixels, or null while it is not on screen.</summary>
    Vector2? Position { get; }

    /// <summary>Whether the launcher should not be drawn this frame, for example while a game window covers its spot.</summary>
    bool Hidden => false;
}

/// <summary>
/// The plugin's icon on screen: one click opens the plugin, a drag moves it anywhere, a right click
/// offers hiding it, attaching it to an anchor and resetting it. Without a picture it draws a
/// default from the theme: the accent, the house frame and the plugin's initial.
/// </summary>
public sealed class LauncherIcon
{
    private readonly Action onClick;
    private readonly string windowName;
    private readonly string noticeName;
    private bool dragged;

    // When the icon was hidden from its own menu and where it stood, for the notice that says how
    // to bring it back; a negative time once the notice is over.
    private double hiddenAt = -1;
    private Vector2 hiddenWhere;

    internal LauncherIcon(string pluginId, string tooltip, Action onClick, LauncherState state)
    {
        this.onClick = onClick;
        Tooltip = tooltip;
        State = state;
        windowName = $"##{pluginId}.launcher";
        noticeName = $"##{pluginId}.launcher.hidden";
        Initial = tooltip.Length > 0 ? tooltip[..1].ToUpperInvariant() : "?";
    }

    /// <summary>Raised when the player moved, hid or attached the icon; save <see cref="State"/>.</summary>
    public event EventHandler? StateChanged;

    /// <summary>The saved state.</summary>
    public LauncherState State { get; }

    /// <summary>Shown on hover: the plugin's name, or what a player wants to see there, several lines allowed.</summary>
    public string Tooltip { get; set; }

    /// <summary>The header of the icon's menu, one line; the plugin's name from its manifest unless set.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The letter of the default icon.</summary>
    public string Initial { get; set; }

    /// <summary>
    /// The plugin's own picture as a handle, or null for the default icon. The texture behind it must
    /// stay valid for as long as the icon draws it: a handle taken once from a shared texture is freed
    /// by Dalamud after a few seconds without a request, and drawing it then crashes the game. Prefer
    /// <see cref="PictureSource"/>, which cannot go wrong that way.
    /// </summary>
    public ImTextureID? Picture { get; set; }

    /// <summary>
    /// The plugin's own picture as a shared texture, for example from
    /// <c>ITextureProvider.GetFromFile</c>. The icon asks it for its picture on every frame, which
    /// keeps it alive, and draws the default icon while it is loading or failed. Takes precedence
    /// over <see cref="Picture"/>.
    /// </summary>
    public ISharedImmediateTexture? PictureSource { get; set; }

    /// <summary>What the icon can attach to, or null to offer free placement only.</summary>
    public ILauncherAnchor? Anchor { get; set; }

    /// <summary>The plugin's own entries, shown above hide, attach and reset; for example "Automation on".</summary>
    public IList<LauncherMenuItem> MenuItems { get; } = new List<LauncherMenuItem>();

    /// <summary>The icon's size in unscaled pixels.</summary>
    public float Size { get; set; } = 40f;

    /// <summary>
    /// What a right-click does, for example switching the plugin's automation; null opens the
    /// launcher's menu. With an action set, Ctrl and a right-click open the menu.
    /// </summary>
    public Action? RightClick { get; set; }

    /// <summary>Draws the icon dimmed, for example while the plugin's automation is off.</summary>
    public bool Dimmed { get; set; }

    /// <summary>Whether the icon is shown.</summary>
    public bool Visible
    {
        get => !State.Hidden;
        set
        {
            if (State.Hidden == value)
            {
                State.Hidden = !value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Whether the icon follows its <see cref="Anchor"/>, for example the minimap; false places it
    /// freely. Raises <see cref="StateChanged"/> once when it changes, as the icon's own menu does,
    /// so a settings page can offer it without touching <see cref="State"/>.
    /// </summary>
    public bool Anchored
    {
        get => State.Anchored;
        set
        {
            if (State.Anchored != value)
            {
                State.Anchored = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Whether the icon is locked in place and cannot be dragged. Raises <see cref="StateChanged"/>
    /// once when it changes, as the icon's own menu does.
    /// </summary>
    public bool Locked
    {
        get => State.Locked;
        set
        {
            if (State.Locked != value)
            {
                State.Locked = value;
                Changed();
            }
        }
    }

    /// <summary>
    /// Says where the player brings the icon back after hiding it, shown for a few seconds when it is
    /// hidden from its menu, for example "Settings > General > Launcher". Null for the library's
    /// general sentence.
    /// </summary>
    public string? HiddenNotice { get; set; }

    /// <summary>
    /// Puts the icon back where it starts: detached, at its default free place. Raises
    /// <see cref="StateChanged"/> once when anything changed, as the icon's own menu does.
    /// </summary>
    public void Reset()
    {
        if (State.X == 0f && State.Y == 0f && !State.Anchored)
        {
            return;
        }

        State.X = State.Y = 0f;
        State.Anchored = false;
        Changed();
    }

    internal void Draw(ArFrame ar)
    {
        if (State.Hidden)
        {
            HiddenNoticeBubble(ar);
            return;
        }

        var size = ar.Px(Size);
        var viewport = ImGuiHelpers.MainViewport;
        Vector2 pos;
        if (State.Anchored && Anchor is { Hidden: true })
        {
            return;
        }

        if (State.Anchored && Anchor?.Position is { } anchor)
        {
            pos = viewport.Pos + anchor - new Vector2(size + ar.Px(6f), size);
        }
        else
        {
            if (State.X == 0f && State.Y == 0f)
            {
                State.X = viewport.Size.X - size - ar.Px(240f);
                State.Y = viewport.Size.Y * 0.35f;
            }

            pos = viewport.Pos + new Vector2(State.X, State.Y);
        }

        ImGui.SetNextWindowPos(pos);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.AlwaysAutoResize
            | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoDocking | ImGuiWindowFlags.NoMove;
        if (ImGui.Begin(windowName, flags))
        {
            DrawIcon(ar, size);
        }

        ImGui.End();
        ImGui.PopStyleVar(2);
    }

    private void DrawIcon(ArFrame ar, float size)
    {
        var min = ImGui.GetCursorScreenPos();
        ImGui.InvisibleButton("##icon", new Vector2(size));
        var hovered = ImGui.IsItemHovered();
        if (hovered)
        {
            ImGui.SetMouseCursor(dragged ? ImGuiMouseCursor.ResizeAll : ImGuiMouseCursor.Hand);
        }

        if (!State.Locked && ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left, ar.Px(3f)))
        {
            dragged = true;
            State.Anchored = false;
            var delta = ImGui.GetIO().MouseDelta;
            State.X += delta.X;
            State.Y += delta.Y;
        }

        if (ImGui.IsItemDeactivated())
        {
            if (dragged)
            {
                Changed();
            }
            else if (hovered)
            {
                onClick();
            }

            dragged = false;
        }

        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            if (RightClick is { } rightClick && !ImGui.GetIO().KeyCtrl)
            {
                rightClick();
            }
            else
            {
                ImGui.OpenPopup("##menu");
            }
        }

        ar.DrawLauncherFace(min, size, hovered, CurrentPicture(), Initial);
        if (Dimmed)
        {
            ImGui.GetWindowDrawList().AddRectFilled(min, min + new Vector2(size), 0x99000000u, size * 0.2f);
        }
        if (hovered && !dragged)
        {
            ar.HoverTooltip(Tooltip);
        }

        DrawMenu(ar);
    }

    private ImTextureID? CurrentPicture()
    {
        if (PictureSource is not { } source)
        {
            return Picture;
        }

        // Asked every frame, so Dalamud keeps the texture; a wrap that is not ready yet, or failed,
        // leaves the default face rather than a handle that might be gone.
        return source.TryGetWrap(out var wrap, out _) && wrap is not null ? wrap.Handle : null;
    }

    /// <summary>
    /// The launcher's menu, the same in every plugin: the plugin's name as its header, the plugin's
    /// own entries, then open, lock in place, attach to the minimap where there is an anchor, reset
    /// the position, and hide.
    /// </summary>
    private void DrawMenu(ArFrame ar)
    {
        if (!ar.BeginMenu("##menu"))
        {
            return;
        }

        var texts = ar.LibraryTexts;
        ar.MenuHeader(Title.Length > 0 ? Title : Tooltip);
        for (var i = 0; i < MenuItems.Count; i++)
        {
            var item = MenuItems[i];
            ImGui.PushID(i);
            if (ar.MenuItem(item.Label, item.Icon))
            {
                item.Click();
            }

            ImGui.PopID();
        }

        if (MenuItems.Count > 0)
        {
            ar.MenuSeparator();
        }

        if (ar.MenuItem(texts.LauncherOpen, Dalamud.Interface.FontAwesomeIcon.WindowMaximize))
        {
            onClick();
        }

        if (ar.MenuCheck(texts.LauncherLock, State.Locked, Dalamud.Interface.FontAwesomeIcon.Lock))
        {
            Locked = !Locked;
        }

        if (Anchor is not null && ar.MenuCheck(texts.LauncherAnchor, State.Anchored, Dalamud.Interface.FontAwesomeIcon.MapMarkerAlt))
        {
            Anchored = !Anchored;
        }

        if (ar.MenuItem(texts.LauncherReset, Dalamud.Interface.FontAwesomeIcon.Undo))
        {
            Reset();
        }

        ar.MenuSeparator();
        if (ar.MenuItem(texts.LauncherHide, Dalamud.Interface.FontAwesomeIcon.EyeSlash))
        {
            hiddenAt = ar.Now;
            hiddenWhere = ImGui.GetWindowPos();
            Visible = false;
        }

        ar.EndMenu();
    }

    /// <summary>For a few seconds after the icon was hidden: a small notice where it stood, saying how to bring it back.</summary>
    private void HiddenNoticeBubble(ArFrame ar)
    {
        if (hiddenAt < 0 || ar.Now - hiddenAt > 6)
        {
            hiddenAt = -1;
            return;
        }

        ImGui.SetNextWindowPos(hiddenWhere);
        ImGui.SetNextWindowSizeConstraints(Vector2.Zero, new Vector2(ar.Px(320f), float.MaxValue));
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoInputs;
        if (ImGui.Begin(noticeName, flags))
        {
            // In front each time it appears, also over a window the player clicked since the last time.
            ImGuiP.BringWindowToDisplayFront(ImGuiP.GetCurrentWindow());
            ImGui.PushTextWrapPos(ar.Px(300f));
            SafeText.Unformatted(HiddenNotice ?? ar.LibraryTexts.LauncherHiddenNotice);
            ImGui.PopTextWrapPos();
        }

        ImGui.End();
    }

    private void Changed() => StateChanged?.Invoke(this, EventArgs.Empty);
}
