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

    /// <summary>Draws the menu <paramref name="id"/> while it is open; close it with <see cref="EndMenu"/>.</summary>
    public bool BeginMenu(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 1.5f)));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0f, Px(1f)));
        if (ImGui.BeginPopup(id))
        {
            return true;
        }

        ImGui.PopStyleVar(2);
        return false;
    }

    /// <summary>Ends a menu that <see cref="BeginMenu"/> or <see cref="BeginContextMenu"/> opened.</summary>
    public void EndMenu()
    {
        ThrowIfClosed();
        ImGui.EndPopup();
        ImGui.PopStyleVar(2);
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
        var text = Label.Visible(label);
        var lineHeight = ImGui.GetTextLineHeight();
        var height = lineHeight + Px(Style.SpaceUnit * 3f);
        var width = MathF.Max(Px(220f), ImGui.GetContentRegionAvail().X);
        var min = ImGui.GetCursorScreenPos();
        var clicked = ImGui.InvisibleButton(label, new Vector2(width, height)) && enabled;
        var hovered = enabled && ImGui.IsItemHovered();
        var drawList = ImGui.GetWindowDrawList();
        if (hovered)
        {
            painter.Fill(drawList, min, min + new Vector2(width, height), Style.Shape, CornersFor(Style.ChipCorner * 0.6f), 0f, danger ? Style.Danger.Fill : Style.AccentSoft);
        }

        var ink = !enabled ? Style.TextFaint : danger ? (hovered ? Style.Danger.Text : Style.Danger.Text) : hovered ? Style.AccentText : Style.Text;
        var x = min.X + Px(Style.SpaceUnit * 3f);
        if (icon is { } i)
        {
            DrawIcon(drawList, i, new Vector2(x + (lineHeight * 0.5f), min.Y + (height * 0.5f)), ink);
        }

        x += lineHeight + Px(Style.SpaceUnit * 3f);
        drawList.AddText(new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), ink, text);
        if (shortcut is not null)
        {
            using var font = Font(FontRole.Small);
            var size = ImGui.CalcTextSize(shortcut);
            drawList.AddText(new Vector2(min.X + width - size.X - Px(Style.SpaceUnit * 3f), min.Y + ((height - size.Y) * 0.5f)), Style.TextMuted, shortcut);
        }

        if (clicked)
        {
            ImGui.CloseCurrentPopup();
        }

        return clicked;
    }

    /// <summary>A thin line between groups of menu entries.</summary>
    public void MenuSeparator()
    {
        ThrowIfClosed();
        var min = ImGui.GetCursorScreenPos();
        var width = MathF.Max(Px(220f), ImGui.GetContentRegionAvail().X);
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
