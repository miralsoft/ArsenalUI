using System.Numerics;
using ArsenalUI.Core.Typography;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A dropdown of the faces ArsenalUI offers, each entry written in its own face, with a line on
    /// what it suits. The faces for the previews are built when the list is first opened.
    /// </summary>
    /// <param name="label">The label; anything after "##" is identifier only.</param>
    /// <param name="faceId">The chosen face's id, as a theme writes it.</param>
    /// <returns>True on the frame the choice changed.</returns>
    public bool FontChoice(string label, ref string faceId)
    {
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(faceId);
        ThrowIfClosed();

        FieldLabel(label);
        var (min, max) = FieldRect();
        var size = max - min;
        var current = FontFaces.Find(faceId);

        ImGui.PushID(label);
        if (Clickable("##field", size))
        {
            ImGui.OpenPopup("##faces");
        }

        var hovered = ImGui.IsItemHovered();
        var open = ImGui.IsPopupOpen("##faces");
        var drawList = ImGui.GetWindowDrawList();
        var edge = open ? Style.Accent.Fill : (hovered ? Style.AccentLine : Style.CardLine);
        painter.Surface(drawList, min, max, Style.Shape, CornersFor(Style.FieldCorner), Style.Field, edge, Px(Style.LineWidth) * (open ? 2f : 1f));

        var padX = Px(Style.SpaceUnit * 3f);
        using (new FontScope(host.Fonts.Preview(current)))
        {
            var textHeight = ImGui.GetTextLineHeight();
            SafeText.Draw(drawList, new Vector2(min.X + padX, min.Y + ((size.Y - textHeight) * 0.5f)), Style.Text, current.Name);
        }

        var chevron = size.Y * 0.36f;
        Glyphs.ChevronDown(drawList, new Vector2(max.X - padX - chevron, min.Y + ((size.Y - chevron) * 0.5f)), chevron, open ? Style.Accent.Fill : Style.TextMuted, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));

        var changed = false;
        ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + Px(Style.SpaceUnit)));
        ImGui.SetNextWindowSizeConstraints(new Vector2(size.X, 0f), new Vector2(MathF.Max(size.X, Px(360f)), Px(420f)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Px(Style.SpaceUnit * 1.5f)));
        if (ImGui.BeginPopup("##faces"))
        {
            ScaleText();
            var smallHeight = 0f;
            using (Font(FontRole.Small))
            {
                smallHeight = ImGui.GetTextLineHeight();
            }

            for (var i = 0; i < FontFaces.All.Count; i++)
            {
                var face = FontFaces.All[i];
                var preview = host.Fonts.Preview(face);
                ImGui.PushID(i);
                var rowMin = ImGui.GetCursorScreenPos();
                float nameHeight;
                using (new FontScope(preview))
                {
                    nameHeight = ImGui.GetTextLineHeight();
                }

                var rowHeight = nameHeight + smallHeight + Px(Style.SpaceUnit * 3f);
                var rowSize = new Vector2(AvailableWidth(), rowHeight);
                if (Clickable("##face", rowSize))
                {
                    changed = !string.Equals(face.Id, faceId, StringComparison.Ordinal);
                    faceId = face.Id;
                    ImGui.CloseCurrentPopup();
                }

                var rowHovered = ImGui.IsItemHovered();
                var chosen = string.Equals(face.Id, current.Id, StringComparison.Ordinal);
                var list = ImGui.GetWindowDrawList();
                if (rowHovered || chosen)
                {
                    list.AddRectFilled(rowMin, rowMin + rowSize, chosen ? Style.AccentSoft : Style.Card);
                }

                var x = rowMin.X + padX;
                if (chosen)
                {
                    var mark = nameHeight * 0.6f;
                    Glyphs.Check(list, new Vector2(rowMin.X + (padX * 0.4f), rowMin.Y + Px(Style.SpaceUnit * 1.5f) + ((nameHeight - mark) * 0.5f)), mark, Style.AccentText, MathF.Max(1f, Px(Style.LineWidth) * 1.5f));
                    x += mark * 0.6f;
                }

                using (new FontScope(preview))
                {
                    SafeText.Draw(list, new Vector2(x, rowMin.Y + Px(Style.SpaceUnit * 1.5f)), chosen ? Style.AccentText : Style.Text, face.Name);
                }

                using (Font(FontRole.Small))
                {
                    SafeText.Draw(list, new Vector2(x, rowMin.Y + Px(Style.SpaceUnit * 1.5f) + nameHeight), Style.TextMuted, face.Character);
                }

                ImGui.PopID();
            }

            ImGui.EndPopup();
        }

        ImGui.PopStyleVar();
        ImGui.PopID();
        EndField(min, max);
        return changed;
    }
}
