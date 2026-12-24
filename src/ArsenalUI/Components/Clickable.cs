using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// An invisible button that shows the hand cursor while it is hovered. Every element a player
    /// can click shows the hand, and nothing else does, so the cursor alone tells what acts.
    /// </summary>
    internal static bool Clickable(string id, Vector2 size)
    {
        var clicked = ImGui.InvisibleButton(id, size);
        HandOnHover();
        return clicked;
    }

    /// <summary>Whether the item before stands left of the cursor on its row, on the same line or in the cell before.</summary>
    private static bool ItemLeftOfCursor()
    {
        var cursor = ImGui.GetCursorScreenPos();
        var before = ImGui.GetItemRectMin();
        return ImGui.GetItemRectMax().X <= cursor.X + 0.5f && before.Y >= cursor.Y - 0.5f && before.Y < cursor.Y + ImGui.GetFrameHeight();
    }

    /// <summary>
    /// Moves the cursor down so an item of <paramref name="height"/> placed next to a taller item
    /// on the same line sits on that item's centre line rather than at its top.
    /// </summary>
    internal static void CentreOnLine(float height)
    {
        // The item before, when it stands left of the cursor on this line (it may itself have been
        // moved down to centre): this item takes the same centre line.
        var cursor = ImGui.GetCursorScreenPos();
        var before = ImGui.GetItemRectMin();
        var beforeMax = ImGui.GetItemRectMax();
        var top = ((before.Y + beforeMax.Y) * 0.5f) - (height * 0.5f);
        if (ItemLeftOfCursor() && top > cursor.Y + 0.5f)
        {
            ImGui.SetCursorScreenPos(new Vector2(cursor.X, top));
        }
    }

    /// <summary>
    /// Claims an inline item on the row's centre line: as tall as a control, or as its content when
    /// that is taller, centred on a taller item before it on the line, so buttons, fields and this
    /// item share one centre whichever comes first. Returns where the content of
    /// <paramref name="content"/> starts.
    /// </summary>
    internal Vector2 LineBox(Vector2 content)
    {
        var height = MathF.Max(ControlHeight, content.Y);
        CentreOnLine(height);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(content.X, height));
        return min + new Vector2(0f, MathF.Round((height - content.Y) * 0.5f));
    }

    /// <summary>Shows the hand cursor while the last item is hovered, for a clickable item placed another way.</summary>
    internal static void HandOnHover()
    {
        if (ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
    }
}
