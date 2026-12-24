using System.Numerics;
using ArsenalUI.Core.Colors;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A filter chip that toggles. A selected chip carries a tick before its text as well as the
    /// accent fill, so selection does not rest on colour alone (UI-03).
    /// </summary>
    /// <param name="label">The text; anything after "##" is identifier only.</param>
    /// <param name="selected">Whether the chip is on; flipped on click.</param>
    /// <returns>True on the frame it changed.</returns>
    public bool Chip(string label, ref bool selected)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();

        var text = Label.Visible(label);
        var textSize = SafeText.Size(text);
        var height = MathF.Max(ControlHeight, textSize.Y + Px(Style.SpaceUnit));
        var padX = Px(Style.SpaceUnit * 3f);
        var mark = textSize.Y * 0.8f;
        var markSpace = selected ? mark + Px(Style.SpaceUnit) : 0f;
        var size = new Vector2((padX * 2f) + markSpace + textSize.X, height);

        CellItemNeeds(size.X);

        // A row of chips wraps onto the next line where the next one would pass the edge.
        WrapIfNeeded(size.X);
        ImGui.AlignTextToFramePadding();
        var min = ImGui.GetCursorScreenPos();

        var changed = Clickable(label, size);
        CellItemDrawn();
        if (changed)
        {
            selected = !selected;
        }

        var hovered = ImGui.IsItemHovered();
        var id = ImGui.GetID(label);
        var on = Animate(id, selected);
        var hover = Animate(id + 1, hovered);
        var drawList = ImGui.GetWindowDrawList();
        var fill = PackedColor.Lerp(Style.Card, Style.AccentSoft, on);
        var edge = PackedColor.Lerp(PackedColor.Lerp(Style.CardLine, Style.AccentLine, hover), Style.Accent.Fill, on);
        painter.Surface(drawList, min, min + size, Style.Shape, CornersFor(Style.ChipCorner), fill, edge, Px(Style.LineWidth));

        var x = min.X + padX;
        var textY = min.Y + ((height - textSize.Y) * 0.5f);
        if (selected)
        {
            Glyphs.Check(drawList, new Vector2(x, min.Y + ((height - mark) * 0.5f)), mark, Style.AccentText, MathF.Max(1f, Px(Style.LineWidth) * 1.6f));
            x += markSpace;
        }

        SafeText.Draw(drawList, new Vector2(x, textY), selected ? Style.AccentText : Style.TextSecondary, text);
        return changed;
    }
}
