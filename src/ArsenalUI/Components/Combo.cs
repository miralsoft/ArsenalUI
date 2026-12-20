using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A dropdown with its label above it. The list itself is ImGui's popup, styled by the theme;
    /// the chosen entry carries a tick as well as the accent (UI-03).
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="index">The chosen entry.</param>
    /// <param name="items">The entries.</param>
    /// <returns>True on the frame the choice changed.</returns>
    public bool Combo(string label, ref int index, IReadOnlyList<string> items)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(items);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return false;
        }


        FieldLabel(label);
        var (min, max) = FieldRect(ComboContent(label, items));
        var size = max - min;
        var current = index >= 0 && index < items.Count ? items[index] : string.Empty;

        ImGui.PushID(label);
        var clicked = Clickable("##field", size);
        var hovered = ImGui.IsItemHovered();
        if (clicked)
        {
            ImGui.OpenPopup("##list");
        }

        var open = ImGui.IsPopupOpen("##list");
        var drawList = ImGui.GetWindowDrawList();
        var edge = open ? Style.Accent.Fill : (hovered ? Style.AccentLine : Style.CardLine);
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, edge, Px(Style.LineWidth) * (open ? 2f : 1f));

        var padX = Px(Style.SpaceUnit * 3f);
        var textHeight = ImGui.GetTextLineHeight();
        SafeText.Draw(drawList, new Vector2(min.X + padX, min.Y + ((size.Y - textHeight) * 0.5f)), Style.Text, current);
        var chevron = size.Y * 0.36f;
        Glyphs.ChevronDown(drawList, new Vector2(max.X - padX - chevron, min.Y + ((size.Y - chevron) * 0.5f)), chevron, open ? Style.Accent.Fill : Style.TextMuted, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));

        var changed = false;
        ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)));
        // At least as wide as the widest entry with its padding and room for the scrollbar, so no
        // entry is cut when the list scrolls; otherwise as wide as the field.
        var listWidth = MathF.Max(size.X, WidestEntry(label, items) + (Px(Style.SpaceUnit * 3f) * 1.6f) + (ImGui.GetTextLineHeight() * 0.8f) + Px(Style.SpaceUnit * 2f) + (Px(Style.SpaceUnit * 1.5f) * 2f) + ImGui.GetStyle().ScrollbarSize + Px(2f));
        ImGui.SetNextWindowSizeConstraints(new Vector2(listWidth, 0f), new Vector2(listWidth, Px(320f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 1.5f)));
        if (ImGui.BeginPopup("##list"))
        {
            ScaleText();
            var rowHeight = Px(Style.FieldHeight) * 0.9f;
            for (var i = 0; i < items.Count; i++)
            {
                ImGui.PushID(i);
                var rowMin = ImGui.GetCursorScreenPos();
                var rowSize = new Vector2(AvailableWidth(), rowHeight);
                if (Clickable("##row", rowSize))
                {
                    changed = i != index;
                    index = i;
                    ImGui.CloseCurrentPopup();
                }

                var rowHovered = ImGui.IsItemHovered();
                var chosen = i == index;
                var popupList = ImGui.GetWindowDrawList();
                if (rowHovered || chosen)
                {
                    popupList.AddRectFilled(rowMin, rowMin + rowSize, chosen ? Style.AccentSoft : Style.Card);
                }

                var mark = textHeight * 0.8f;
                if (chosen)
                {
                    Glyphs.Check(popupList, new Vector2(rowMin.X + padX * 0.6f, rowMin.Y + ((rowHeight - mark) * 0.5f)), mark, Style.AccentText, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));
                }

                SafeText.Draw(popupList, new Vector2(rowMin.X + (padX * 0.6f) + mark + Px(Style.SpaceUnit * 2f), rowMin.Y + ((rowHeight - textHeight) * 0.5f)), chosen ? Style.AccentText : Style.Text, items[i]);
                ImGui.PopID();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopID();
        return changed;
    }
}
