using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A symbol inline, for example the arrow between an item and what it becomes: in the text size,
    /// on the centre line of the items beside it, however tall they are.
    /// </summary>
    /// <param name="icon">The symbol.</param>
    /// <param name="color">Its colour, or null for the muted text colour.</param>
    public void Symbol(FontAwesomeIcon icon, uint? color = null)
    {
        ThrowIfClosed();
        var side = ImGui.GetTextLineHeight();
        CentreOnLine(side);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(side));
        DrawIcon(ImGui.GetWindowDrawList(), icon, min + new Vector2(side * 0.5f), color ?? Style.TextMuted);
    }
}
