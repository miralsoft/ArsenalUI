using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    internal LibraryText LibraryTexts => host.Texts;

    internal void HoverTooltip(string text) => ShowTooltip(text);

    /// <summary>The launcher icon's face: the plugin's picture in the house frame, or the default.</summary>
    internal void DrawLauncherFace(Vector2 min, float size, bool hovered, ImTextureID? picture, string initial)
    {
        var drawList = ImGui.GetWindowDrawList();
        var max = min + new Vector2(size);
        var corners = Style.Shape == ShapeKind.Round ? Corners.All(size * 0.5f) : Style.Shape == ShapeKind.Cut ? Corners.Diagonal(size * 0.26f) : default;
        var edge = hovered ? Style.Accent.Fill : Style.House.Fill;
        if (picture is { } texture)
        {
            painter.Surface(drawList, min, max, Style.Shape, corners, Style.Window, edge, Px(2f));
            var inset = new Vector2(Px(4f));
            drawList.AddImage(texture, min + inset, max - inset);
            return;
        }

        painter.Surface(drawList, min, max, Style.Shape, corners, hovered ? Style.AccentHover : Style.Accent.Fill, edge, Px(2f));
        using (Font(FontRole.Heading))
        {
            var textSize = SafeText.Size(initial);
            SafeText.Draw(drawList, min + ((max - min - textSize) * 0.5f), Style.Accent.Text, initial);
        }
    }
}
