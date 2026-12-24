using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.AlignEnd"/>; ends the group flush with the right edge.</summary>
public readonly struct AlignEndScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly uint key;
    private readonly Drawing.ScopeMark mark;

    internal AlignEndScope(ArFrame frame, uint key, Drawing.ScopeMark mark)
    {
        this.mark = mark;
        this.frame = frame;
        this.key = key;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndAlignEnd(key, mark);
}

public sealed partial class ArFrame
{
    // The width each end-aligned group had when drawn last, by its ImGui id; kept with the host.
    private readonly Dictionary<uint, float> alignEndWidths = [];

    /// <summary>
    /// Continues the current line with a group set flush against the right edge, or starts the next
    /// line with it from the left where the line has no room left, for example the
    /// last items of a toolbar. The group takes the width it had last frame, so it stays right
    /// whatever the language or the font size; on its first frame it may stand a frame too far left.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <example><code>ar.Button("Sync"); using (ar.AlignEnd("toolbar-end")) { ar.Link("Help", LinkKind.Help); }</code></example>
    public AlignEndScope AlignEnd(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        var width = alignEndWidths.GetValueOrDefault(key);
        var x = RightEdge() - width;

        // No room left on this line: the group starts the next one from the left, under what came
        // before, rather than hanging at the right edge on a line of its own. Decided before the
        // cursor moves, so a wrapped group never widens the content (SameLine, then NewLine would).
        var after = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X;
        if (width > 0f && x < after)
        {
            return BeginAlignEnd(key);
        }

        ImGui.SameLine();
        if (x > ImGui.GetCursorScreenPos().X)
        {
            ImGui.SetCursorScreenPos(new Vector2(x, ImGui.GetCursorScreenPos().Y));
        }

        return BeginAlignEnd(key);
    }

    private AlignEndScope BeginAlignEnd(uint key)
    {
        ImGui.BeginGroup();
        return new AlignEndScope(this, key, Drawing.ScopeMark.Here());
    }

    internal void EndAlignEnd(uint key, Drawing.ScopeMark mark)
    {
        if (!mark.Return())
        {
            return;
        }

        ImGui.EndGroup();
        alignEndWidths[key] = ImGui.GetItemRectSize().X;
    }

    /// <summary>
    /// Continues the current line after a wider gap, the section step of the spacing scale, to set
    /// one group of a toolbar apart from the next.
    /// </summary>
    public void GroupGap()
    {
        ThrowIfClosed();
        ImGui.SameLine(0f, Px(Style.SpaceSection));
    }
}
