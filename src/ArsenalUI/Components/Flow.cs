using System.Numerics;
using Dalamud.Bindings.ImGui;
using ArsenalUI.Drawing;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.Flow"/>.</summary>
public readonly struct FlowScope : IDisposable
{
    private readonly ArFrame? frame;

    internal FlowScope(ArFrame frame) => this.frame = frame;

    /// <inheritdoc />
    public void Dispose() => frame?.EndFlow();
}

/// <summary>The scope of <see cref="ArFrame.FlowBlock(string, float)"/>.</summary>
public readonly struct FlowBlockScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly uint key;

    internal FlowBlockScope(ArFrame frame, uint key)
    {
        this.frame = frame;
        this.key = key;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndFlowBlock(key);
}

public sealed partial class ArFrame
{
    private bool flowOpen;
    private bool flowFirst;
    private float flowRight;

    /// <summary>
    /// A flow of labelled blocks, for example the parts of a filter bar: side by side while they fit,
    /// wrapping to the next line when the window is narrow, with even gaps. Draw each part in a
    /// <see cref="FlowBlock(string, float)"/> inside it.
    /// </summary>
    /// <example><code>using (ar.Flow()) { using (ar.FlowBlock("Set")) { ar.Combo("##set", ref set, sets); } using (ar.FlowBlock("Order")) { ... } }</code></example>
    public FlowScope Flow()
    {
        ThrowIfClosed();
        flowOpen = true;
        flowFirst = true;
        flowRight = RightEdge();
        flowKey = HashCode.Combine(ImGui.GetID("##flow"), (int)MathF.Round(ImGui.GetCursorPosY()));
        flowIndex = 0;
        flowLine = 0;
        return new FlowScope(this);
    }

    /// <summary>
    /// One block of a <see cref="Flow"/>: a small label above its content, after the block before it
    /// or at the start of the next line. The block is as wide as its content: its label, its
    /// controls, and whatever it drew last frame, so a label in any language never wraps and the
    /// flow breaks a line only where the blocks really do not fit.
    /// </summary>
    /// <param name="label">The label above the block; empty, or only "##id", for none: then the label's line stays free only when a block beside it has a label, so their controls stand level.</param>
    /// <param name="width">The width of the controls inside in unscaled pixels; 0 for as wide as they are.</param>
    public FlowBlockScope FlowBlock(string label, float width = 0f) => FlowBlock(label, width, null);

    /// <summary>
    /// <see cref="FlowBlock(string, float)"/> with the id its width is kept under, for a block whose
    /// place in its flow changes.
    /// </summary>
    /// <param name="label">The label above the block; empty, or only "##id", for none: then the label's line stays free only when a block beside it has a label, so their controls stand level.</param>
    /// <param name="width">
    /// The width of the controls inside in unscaled pixels; 0 for as wide as they are: a combo or
    /// picker as its widest entry, other fields as the label, at least 120 pixels.
    /// </param>
    /// <param name="id">
    /// What the block's width is kept under from one frame to the next; null for its place in its
    /// flow, so blocks with the same label or none never share a width.
    /// </param>
    public FlowBlockScope FlowBlock(string label, float width, string? id)
    {
        ArgumentNullException.ThrowIfNull(label);
        ThrowIfClosed();
        var visible = Drawing.Label.Visible(label);
        float labelWidth;
        using (Font(FontRole.Small))
        {
            labelWidth = SafeText.Size(visible).X;
        }

        var controls = width > 0f ? Px(width) : MathF.Max(Px(120f), labelWidth);
        var key = id is not null ? ImGui.GetID(id) : (uint)HashCode.Combine(flowKey, flowIndex);
        flowIndex++;
        flowAutoWidth = width <= 0f;
        var size = MathF.Max(MathF.Max(controls, labelWidth), flowBlockWidths.GetValueOrDefault(key));
        if (flowOpen && !flowFirst)
        {
            // Decided before the cursor moves: a SameLine followed by a NewLine would leave a line
            // ending past the right edge in ImGui's content width, and the page would scroll sideways.
            // The block before ended its line, so not joining it starts the next line.
            var gap = Px(Style.SpaceSection);
            if (ImGui.GetItemRectMax().X + gap + size > flowRight + 0.5f)
            {
                flowLine++;
            }
            else
            {
                ImGui.SameLine(0f, gap);
            }
        }

        flowFirst = false;
        ImGui.BeginGroup();

        // A block is a column from the top of the line: a zero-size anchor at its top left is the
        // item before its label, so the label is not moved down to the centre of the block before.
        var top = ImGui.GetCursorScreenPos();
        ImGui.Dummy(Vector2.Zero);
        ImGui.SetCursorScreenPos(top);
        // Blocks on one line keep their controls level: one without a label holds the label's line
        // free when a block beside it has one (this frame or last), and takes none otherwise.
        var lineKey = HashCode.Combine(flowKey, flowLine);
        var frame = ImGui.GetFrameCount();
        if (!visible.IsEmpty)
        {
            flowLabelledLines[lineKey] = frame;
            Caption(label);
        }
        else if (flowLabelledLines.TryGetValue(lineKey, out var seen) && seen >= frame - 1)
        {
            using (Font(FontRole.Small))
            {
                ImGui.Dummy(new Vector2(0f, SafeText.Size(string.Empty).Y));
            }
        }

        ImGui.PushItemWidth(controls);
        return new FlowBlockScope(this, key);
    }

    // The width each block took last frame, by its id or its place in its flow, to break lines
    // where they do not fit.
    private readonly Dictionary<uint, float> flowBlockWidths = [];

    // The flow drawn now, by its window and its place in it, and the next block's number in it;
    // whether the block drawn now sizes its combo or picker to the widest entry.
    private int flowKey;
    private int flowIndex;

    // The line of the flow drawn now, and by flow and line the last frame a block on it had a label.
    private int flowLine;
    private readonly Dictionary<int, int> flowLabelledLines = [];
    private bool flowAutoWidth;

    internal void EndFlowBlock(uint key)
    {
        flowAutoWidth = false;
        ImGui.PopItemWidth();
        ImGui.EndGroup();
        flowBlockWidths[key] = ImGui.GetItemRectSize().X;
    }

    internal void EndFlow() => flowOpen = false;
}
