using System.Numerics;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    private const int MaxStackText = 256;

    /// <summary>Pushes the font of a type role until the returned scope is disposed.</summary>
    /// <example><code>using (ar.Font(FontRole.Small)) { ImGui.TextUnformatted("caption"); }</code></example>
    public FontScope Font(FontRole role)
    {
        ThrowIfClosed();
        return new FontScope(host.Fonts.For(role));
    }

    /// <summary>A page heading at the top of a view, in the display size, with an optional line below it in muted text.</summary>
    public void Display(string text, string? subtitle = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();

        using (Font(FontRole.Display))
        {
            Styled(text, Style.Title, Style.DisplayUpper);
        }

        if (subtitle is not null)
        {
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 0.5f)));
            Paragraph(subtitle, Style.TextMuted);
        }

        ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit * 3f)));
    }

    /// <summary>Vertical space of the theme's gap, between cards and sections.</summary>
    public void Gap()
    {
        ThrowIfClosed();
        ImGui.Dummy(new Vector2(0f, Px(Style.Gap)));
    }

    /// <summary>A small muted line, for captions and the labels above fields.</summary>
    public void Caption(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        using (Font(FontRole.Small))
        {
            Styled(Label.Visible(text), Style.TextMuted, upper: false);
        }
    }

    /// <summary>Body text that wraps at the available width.</summary>
    public void Paragraph(string text, uint? color = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        ThrowIfClosed();
        ImGui.PushStyleColor(ImGuiCol.Text, color ?? Style.TextSecondary);
        ImGui.PushTextWrapPos(0f);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
    }

    /// <summary>
    /// Draws one line in the current font and claims its space; in capitals when asked, written
    /// into a stack buffer so nothing is allocated.
    /// </summary>
    private Vector2 Styled(ReadOnlySpan<char> text, uint color, bool upper)
    {
        Span<char> buffer = stackalloc char[Math.Min(text.Length, MaxStackText)];
        scoped ReadOnlySpan<char> shown = text;
        if (upper && text.Length <= MaxStackText)
        {
            text.ToUpperInvariant(buffer);
            shown = buffer;
        }

        var size = ImGui.CalcTextSize(shown);
        var min = ImGui.GetCursorScreenPos();
        ImGui.Dummy(size);
        ImGui.GetWindowDrawList().AddText(min, color, shown);
        return size;
    }
}
