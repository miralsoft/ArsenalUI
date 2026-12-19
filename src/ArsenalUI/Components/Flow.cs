using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.Flow"/>.</summary>
public readonly struct FlowScope : IDisposable
{
    private readonly ArFrame? frame;

    internal FlowScope(ArFrame frame) => this.frame = frame;

    /// <inheritdoc />
    public void Dispose() => frame?.EndFlow();
}

/// <summary>The scope of <see cref="ArFrame.FlowBlock"/>.</summary>
public readonly struct FlowBlockScope : IDisposable
{
    private readonly ArFrame? frame;

    internal FlowBlockScope(ArFrame frame) => this.frame = frame;

    /// <inheritdoc />
    public void Dispose()
    {
        if (frame is not null)
        {
            ArFrame.EndFlowBlock();
        }
    }
}

public sealed partial class ArFrame
{
    private bool flowOpen;
    private bool flowFirst;
    private float flowRight;

    /// <summary>
    /// A flow of labelled blocks, for example the parts of a filter bar: side by side while they fit,
    /// wrapping to the next line when the window is narrow, with even gaps. Draw each part in a
    /// <see cref="FlowBlock"/> inside it.
    /// </summary>
    /// <example><code>using (ar.Flow()) { using (ar.FlowBlock("Set")) { ar.Combo("##set", ref set, sets); } using (ar.FlowBlock("Order")) { ... } }</code></example>
    public FlowScope Flow()
    {
        ThrowIfClosed();
        flowOpen = true;
        flowFirst = true;
        flowRight = RightEdge();
        return new FlowScope(this);
    }

    /// <summary>
    /// One block of a <see cref="Flow"/>: a small label above its content, both
    /// <paramref name="width"/> wide, after the block before it or at the start of the next line.
    /// </summary>
    /// <param name="label">The label above the block, or empty for none.</param>
    /// <param name="width">The block's width in unscaled pixels; controls inside take it.</param>
    public FlowBlockScope FlowBlock(string label, float width = 200f)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var size = Px(width);
        if (flowOpen && !flowFirst)
        {
            ImGui.SameLine(0f, Px(Style.SpaceSection));
            if (ImGui.GetCursorScreenPos().X + size > flowRight + 0.5f)
            {
                ImGui.NewLine();
            }
        }

        flowFirst = false;
        ImGui.BeginGroup();
        if (label.Length > 0)
        {
            Caption(label);
        }

        ImGui.PushItemWidth(size);
        return new FlowBlockScope(this);
    }

    internal static void EndFlowBlock()
    {
        ImGui.PopItemWidth();
        ImGui.EndGroup();
    }

    internal void EndFlow() => flowOpen = false;
}
