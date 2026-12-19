using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    /// <summary>
    /// A section heading in the heading size with the tang, the short house-colour bar before it.
    /// Set in capitals where the theme asks for them.
    /// </summary>
    /// <param name="text">The heading.</param>
    public void Heading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        if (SuppressedBySearch)
        {
            return;
        }


        SpaceBeforeSection();
        using var font = Font(FontRole.Heading);
        var lineHeight = ImGui.GetTextLineHeight();
        var tang = new Vector2(Px(3f), lineHeight * 0.72f);
        var gap = Px(Style.SpaceUnit * 2.5f);
        var min = ImGui.GetCursorScreenPos();

        ImGui.GetWindowDrawList().AddRectFilled(
            min + new Vector2(0f, (lineHeight - tang.Y) * 0.5f),
            min + new Vector2(tang.X, (lineHeight + tang.Y) * 0.5f),
            Style.House.Fill);

        ImGui.SetCursorScreenPos(min + new Vector2(tang.X + gap, 0f));
        Styled(Label.Visible(text), Style.Title, Style.DisplayUpper);
    }
}
