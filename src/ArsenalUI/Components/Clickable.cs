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

    /// <summary>
    /// Moves the cursor down so an item of <paramref name="height"/> placed next to a taller item
    /// on the same line sits on that item's centre line rather than at its top.
    /// </summary>
    internal static void CentreOnLine(float height)
    {
        var cursor = ImGui.GetCursorScreenPos();
        var before = ImGui.GetItemRectMin();
        var beforeMax = ImGui.GetItemRectMax();
        var tall = beforeMax.Y - before.Y;
        if (MathF.Abs(before.Y - cursor.Y) < 0.5f && beforeMax.X <= cursor.X + 0.5f && tall > height + 0.5f)
        {
            ImGui.SetCursorScreenPos(cursor + new Vector2(0f, (tall - height) * 0.5f));
        }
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
