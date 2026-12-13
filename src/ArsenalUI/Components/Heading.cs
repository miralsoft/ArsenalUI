using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const int MaxStackHeading = 256;

    /// <summary>
    /// A section heading with the tang, the short house-colour bar before it. Set in capitals where
    /// the theme asks for them, without allocating: the capitals are written into a stack buffer.
    /// </summary>
    /// <param name="text">The heading.</param>
    public void Heading(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();

        Span<char> upper = stackalloc char[Math.Min(text.Length, MaxStackHeading)];
        scoped ReadOnlySpan<char> shown = text;
        if (Style.DisplayUpper && text.Length <= MaxStackHeading)
        {
            text.AsSpan().ToUpperInvariant(upper);
            shown = upper;
        }

        var textSize = ImGui.CalcTextSize(shown);
        var tang = new Vector2(Px(3f), textSize.Y * 0.8f);
        var gap = Px(Style.SpaceUnit * 2f);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(new Vector2(tang.X + gap + textSize.X, textSize.Y));

        var drawList = ImGui.GetWindowDrawList();
        var tangMin = min + new Vector2(0f, (textSize.Y - tang.Y) * 0.5f);
        drawList.AddRectFilled(tangMin, tangMin + tang, Style.House.Fill);
        drawList.AddText(min + new Vector2(tang.X + gap, 0f), Style.Title, shown);
    }
}
