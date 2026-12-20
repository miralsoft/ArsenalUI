using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// Opens the menu <paramref name="id"/> where the previous item is right-clicked and draws it
    /// while it is open: <c>if (ar.BeginContextMenu("row")) { ar.MenuItem(...); ar.EndMenu(); }</c>.
    /// </summary>
    public bool BeginContextMenu(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        if (ImGui.IsItemHovered() && ImGui.IsMouseReleased(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup(id);
        }

        return BeginMenu(id);
    }

    /// <summary>
    /// Draws the menu <paramref name="id"/> while it is open, in the theme's frame like a window's;
    /// close it with <see cref="EndMenu"/>. The same menu serves context menus, the launcher's and the
    /// window menu, with <see cref="MenuHeader"/>, <see cref="MenuItem(string, FontAwesomeIcon?, string?, bool, bool)"/>,
    /// <see cref="MenuSeparator"/> and <see cref="BeginSubmenu"/>.
    /// </summary>
    public bool BeginMenu(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 1.5f)));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0f, Px(1f)));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, 0u);
        if (ImGui.BeginPopup(id))
        {
            ScaleText();
            MenuFrame();
            menuDepth++;
            return true;
        }

        ImGui.PopStyleColor();
        ImGui.PopStyleVar(3);
        return false;
    }

    /// <summary>Ends a menu that <see cref="BeginMenu"/>, <see cref="BeginContextMenu"/> or <see cref="BeginSubmenu"/> opened.</summary>
    public void EndMenu()
    {
        ThrowIfClosed();

        // An entry chosen in a submenu closes the whole chain, as a menu does.
        if (closeMenus)
        {
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(3);
        menuDepth = Math.Max(0, menuDepth - 1);
        if (menuDepth == 0)
        {
            closeMenus = false;
        }
    }

    /// <summary>
    /// A submenu: an entry with a chevron that opens the menu beside it while hovered. Draw its
    /// entries and close it with <see cref="EndMenu"/> while it returns true. Choosing an entry in it
    /// closes every menu of the chain.
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="icon">An icon, or null.</param>
    /// <param name="enabled">Whether it can be opened.</param>
    public bool BeginSubmenu(string label, FontAwesomeIcon? icon = null, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var (min, max, hovered) = MenuRow(label, icon, null, false, enabled, out _, Px(Style.SpaceUnit * 6f));
        var c = new Vector2(max.X - Px(Style.SpaceUnit * 4f), (min.Y + max.Y) * 0.5f);
        var w = Px(3.5f);
        var ink = !enabled ? Style.TextFaint : hovered ? Style.AccentText : Style.TextMuted;
        var stroke = MathF.Max(1f, Px(Style.LineWidth) * 1.5f);
        ImGui.GetWindowDrawList().AddLine(c + new Vector2(-w * 0.5f, -w), c + new Vector2(w * 0.5f, 0f), ink, stroke);
        ImGui.GetWindowDrawList().AddLine(c + new Vector2(w * 0.5f, 0f), c + new Vector2(-w * 0.5f, w), ink, stroke);

        // The row and its popup share the label as id, as ImGui's own menus do.
        if (enabled && hovered && !ImGui.IsPopupOpen(label))
        {
            ImGui.SetNextWindowPos(new Vector2(max.X + Px(Style.SpaceUnit), min.Y - Px(Style.SpaceUnit * 1.5f)));
            ImGui.OpenPopup(label);
        }

        // Another entry of this menu hovered: the submenu closes from inside, the only way ImGui allows.
        var elsewhere = ImGui.IsWindowHovered() && !hovered;
        if (elsewhere && ImGui.BeginPopup(label))
        {
            ScaleText();
            ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
            return false;
        }

        return BeginMenu(label);
    }

    /// <summary>
    /// A small header at the top of a menu: an icon and a name in muted small capitals, for example
    /// the plugin a launcher menu belongs to; a separator follows it.
    /// </summary>
    /// <param name="title">The name.</param>
    /// <param name="icon">An icon, or null.</param>
    public void MenuHeader(string title, FontAwesomeIcon? icon = null)
    {
        ArgumentNullException.ThrowIfNull(title);
        ThrowIfClosed();
        using (Font(FontRole.Small))
        {
            var lineHeight = ImGui.GetTextLineHeight();
            var width = MathF.Max(Px(220f), AvailableWidth());
            var height = lineHeight + Px(Style.SpaceUnit * 3f);
            var min = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new Vector2(width, height));
            var drawList = ImGui.GetWindowDrawList();
            var x = min.X + Px(Style.SpaceUnit * 3f);
            if (icon is { } i)
            {
                DrawIconSized(drawList, i, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), Style.HouseText, lineHeight);
                x += lineHeight + Px(Style.SpaceUnit * 2f);
            }

            // One line: the first line of the title, cut with "..." where the menu is narrower.
            var first = title.AsSpan();
            var newline = first.IndexOfAny('\r', '\n');
            if (newline >= 0)
            {
                first = first[..newline];
            }

            Span<char> upper = stackalloc char[Math.Min(first.Length, MaxStackText)];
            first[..upper.Length].ToUpperInvariant(upper);
            Span<char> cut = stackalloc char[MaxStackText];
            Ellipsize(upper, MathF.Max(Px(20f), min.X + width - Px(Style.SpaceUnit * 3f) - x), cut, out var shown);
            SafeText.Draw(drawList, new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), Style.TextMuted, shown);
        }

        MenuSeparator();
    }

    /// <summary>The menu's frame: the theme's shape and popup colour with the house line, at last frame's size.</summary>
    private void MenuFrame()
    {
        var pos = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        FloatingFrame(ImGui.GetWindowDrawList(), pos, pos + size);
    }

    private int menuDepth;
    private bool closeMenus;

    /// <summary>
    /// An on/off entry of a menu: a row with a box on the right, a tick in it when on and empty when
    /// off, so the state reads by shape. A click flips it and leaves the menu open.
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="on">The current state.</param>
    /// <param name="icon">An icon, or null.</param>
    /// <param name="enabled">Whether it can be changed.</param>
    /// <returns>True on the frame it is clicked; flip the state then.</returns>
    public bool MenuCheck(string label, bool on, FontAwesomeIcon? icon = null, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var (min, max, hovered) = MenuRow(label, icon, null, false, enabled, out var clicked, (ImGui.GetTextLineHeight() * 0.8f) + Px(Style.SpaceUnit * 4f));
        var box = ImGui.GetTextLineHeight() * 0.8f;
        var boxMin = new Vector2(max.X - Px(Style.SpaceUnit * 3f) - box, ((min.Y + max.Y) * 0.5f) - (box * 0.5f));
        var drawList = ImGui.GetWindowDrawList();
        if (on)
        {
            painter.Fill(drawList, boxMin, boxMin + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), 0f, enabled ? Style.Accent.Fill : Style.Edge);
            Glyphs.Check(drawList, boxMin + new Vector2(box * 0.15f), box * 0.7f, Style.Accent.Text, Px(1.8f));
        }
        else
        {
            painter.Stroke(drawList, boxMin, boxMin + new Vector2(box), Style.Shape, CornersFor(Style.BadgeCorner * 0.5f), Px(0.5f), hovered ? Style.AccentLine : Style.Edge, Px(1.5f));
        }

        return clicked;
    }

    /// <summary>
    /// An entry of a menu: icon, text and an optional shortcut on the right. A click closes the menu.
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="icon">An icon, or null.</param>
    /// <param name="shortcut">A shortcut shown on the right, for example "Ctrl+D"; null for none.</param>
    /// <param name="danger">Draws it in the danger colour, for destructive actions.</param>
    /// <param name="enabled">Whether it can be chosen.</param>
    /// <returns>True on the frame it is chosen.</returns>
    public bool MenuItem(string label, FontAwesomeIcon? icon = null, string? shortcut = null, bool danger = false, bool enabled = true)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        MenuRow(label, icon, shortcut, danger, enabled, out var clicked);
        if (clicked)
        {
            ImGui.CloseCurrentPopup();
            closeMenus = menuDepth > 1;
        }

        return clicked;
    }

    /// <summary>
    /// One row of a menu: hover fill with the accent bar on the left like the navigation rail, the
    /// icon, the text and an optional shortcut on the right; the hand cursor where it can be chosen.
    /// </summary>
    private (Vector2 Min, Vector2 Max, bool Hovered) MenuRow(string label, FontAwesomeIcon? icon, string? shortcut, bool danger, bool enabled, out bool clicked, float trailing = 0f)
    {
        var text = Label.Visible(label);
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 3f);

        // As wide as the menu, and the menu as wide as its longest entry: icon, text, a shortcut,
        // a check box or a submenu arrow, never cut.
        var natural = Px(Style.SpaceUnit * 6f) + lineHeight + Px(Style.SpaceUnit * 3f) + SafeText.Size(text).X + trailing;
        if (shortcut is not null)
        {
            using var small = Font(FontRole.Small);
            natural += SafeText.Size(shortcut).X + Px(Style.SpaceUnit * 4f);
        }

        var width = MathF.Max(MathF.Max(Px(220f), AvailableWidth()), natural);
        var min = ImGui.GetCursorScreenPos();
        var max = min + new Vector2(width, height);
        if (!enabled)
        {
            ImGui.BeginDisabled();
        }

        clicked = Clickable(label, new Vector2(width, height)) && enabled;
        var hovered = enabled && ImGui.IsItemHovered();
        if (!enabled)
        {
            ImGui.EndDisabled();
        }

        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, min, max, Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, danger ? Style.Danger.Fill : Style.AccentSoft);
            drawList.AddRectFilled(min + new Vector2(0f, height * 0.2f), new Vector2(min.X + Px(3f), max.Y - (height * 0.2f)), danger ? Style.Danger.Text : Style.Accent.Fill);
        }

        var ink = !enabled ? Style.TextFaint : danger ? Style.Danger.Text : hovered ? Style.AccentText : Style.Text;
        var x = min.X + Px(Style.SpaceUnit * 3f);
        if (icon is { } i)
        {
            DrawIcon(drawList, i, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), ink);
        }

        x += lineHeight + Px(Style.SpaceUnit * 3f);
        SafeText.Draw(drawList, new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), ink, text);
        if (shortcut is not null)
        {
            using var font = Font(FontRole.Small);
            var size = SafeText.Size(shortcut);
            SafeText.Draw(drawList, new Vector2(max.X - size.X - Px(Style.SpaceUnit * 3f), min.Y + ((height - size.Y) * 0.5f)), Style.TextMuted, shortcut);
        }

        return (min, max, hovered);
    }

    /// <summary>A thin line between groups of menu entries.</summary>
    public void MenuSeparator()
    {
        ThrowIfClosed();
        var min = ImGui.GetCursorScreenPos();
        var width = MathF.Max(Px(220f), AvailableWidth());
        var y = min.Y + Px(Style.SpaceUnit);
        ImGui.GetWindowDrawList().AddLine(new Vector2(min.X + Px(Style.SpaceUnit * 2f), y), new Vector2(min.X + width - Px(Style.SpaceUnit * 2f), y), Style.Rule, Px(Style.LineWidth));
        ImGui.Dummy(new Vector2(width, Px(Style.SpaceUnit * 2f)));
    }

    /// <summary>
    /// A button with a chevron that opens the menu <paramref name="menuId"/> beneath it; draw the
    /// menu with <see cref="BeginMenu"/> right after.
    /// </summary>
    public bool MenuButton(string label, string menuId, ButtonKind kind = ButtonKind.Tonal)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(menuId);
        ThrowIfClosed();
        var chevron = Px(14f);
        var clicked = ButtonCore(label, kind, true, chevron + Px(Style.SpaceUnit), out var min, out var max);
        DrawChevron(new Vector2(max.X - Px(Style.ButtonPaddingX) - chevron, min.Y + (((max.Y - min.Y) - chevron) * 0.5f)), chevron, kind);
        if (clicked)
        {
            ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)));
            ImGui.OpenPopup(menuId);
        }

        return clicked;
    }

    /// <summary>
    /// A split button: the main part acts, the chevron part beside it opens the menu
    /// <paramref name="menuId"/> with further choices; draw the menu with <see cref="BeginMenu"/>.
    /// </summary>
    /// <returns>True on the frame the main part is clicked.</returns>
    public bool SplitButton(string label, string menuId, ButtonKind kind = ButtonKind.Fill)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(menuId);
        ThrowIfClosed();
        var clicked = ButtonCore(label, kind, true, 0f, out var min, out _);
        ImGui.SameLine(0f, Px(2f));
        ImGui.PushID(menuId);
        if (ButtonCore("##more", kind, true, 0f, out var moreMin, out var moreMax))
        {
            ImGui.SetNextWindowPos(new Vector2(min.X, moreMax.Y + Px(Style.SpaceUnit)));
            ImGui.OpenPopup(menuId);
        }

        ImGui.PopID();
        var chevron = (moreMax.Y - moreMin.Y) * 0.4f;
        DrawChevron(moreMin + (((moreMax - moreMin) - new Vector2(chevron)) * 0.5f), chevron, kind);
        return clicked;
    }

    private void DrawChevron(Vector2 min, float size, ButtonKind kind)
    {
        var ink = kind switch
        {
            ButtonKind.Fill => Style.Accent.Text,
            ButtonKind.Danger => Style.Danger.Text,
            ButtonKind.House => Style.HouseText,
            _ => Style.AccentText,
        };
        Glyphs.ChevronDown(ImGui.GetWindowDrawList(), min, size, ink, MathF.Max(1f, Px(Style.LineWidth) * 1.6f));
    }
}
