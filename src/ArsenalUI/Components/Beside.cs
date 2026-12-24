using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.Beside()"/>.</summary>
public readonly struct BesideScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly uint key;
    private readonly float shift;
    private readonly Drawing.ScopeMark mark;

    internal BesideScope(ArFrame frame, uint key, float shift, Drawing.ScopeMark mark)
    {
        this.mark = mark;
        this.frame = frame;
        this.key = key;
        this.shift = shift;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndBeside(key, shift, mark);
}

public sealed partial class ArFrame
{
    // The height each block's content took last frame, by its id; the blocks of this frame so far.
    private readonly Dictionary<uint, float> besideHeights = [];
    private int besideOrdinal;

    /// <summary>
    /// A block of several lines beside the item before it on the same line, for example state lines
    /// next to a game icon: the whole block centred on that item, or level with its top when the
    /// block is the taller one. Call it after <c>ImGui.SameLine()</c>; one line on its own needs no
    /// block, it centres by itself. Centring never makes the line taller than the taller of the
    /// item and the block. Its height is kept by its order in the window; use
    /// <see cref="Beside(string)"/> where blocks come and go above it.
    /// </summary>
    /// <example><code>ar.GameIcon(icon, 40f); ImGui.SameLine(); using (ar.Beside()) { ar.StateLine(BadgeState.Ok, "Equipped"); ar.StateLine(BadgeState.Miss, "Ring"); }</code></example>
    public BesideScope Beside()
    {
        ThrowIfClosed();
        return BesideCore((uint)HashCode.Combine(ImGui.GetID("##beside"), besideOrdinal++));
    }

    /// <summary><see cref="Beside()"/> with an id of its own, from the id stack like other components.</summary>
    /// <param name="id">An identifier unique within the current id scope, for example the row's.</param>
    public BesideScope Beside(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        return BesideCore(ImGui.GetID(id));
    }

    private BesideScope BesideCore(uint key)
    {
        var before = ImGui.GetItemRectMin();
        var beforeMax = ImGui.GetItemRectMax();
        var cursor = ImGui.GetCursorScreenPos();
        var height = besideHeights.GetValueOrDefault(key);
        var shift = 0f;
        var sameLine = beforeMax.X <= cursor.X + 0.5f && before.Y >= cursor.Y - 0.5f && before.Y < cursor.Y + ImGui.GetFrameHeight();
        if (sameLine && height > 0f)
        {
            var top = MathF.Max(before.Y, ((before.Y + beforeMax.Y) * 0.5f) - (height * 0.5f));
            shift = MathF.Round(MathF.Max(0f, top - cursor.Y));
        }

        // The group starts at the line's top and its content is moved down inside it, so the group
        // ends where the centred content ends: a centred block is never taller than the item.
        ImGui.BeginGroup();

        // A zero-size anchor at the block's top left is the item before its first line, so that
        // line is not centred on the item beside the block on its own.
        ImGui.Dummy(Vector2.Zero);
        ImGui.SetCursorScreenPos(new Vector2(cursor.X, cursor.Y + shift));
        return new BesideScope(this, key, shift, Drawing.ScopeMark.Here());
    }

    internal void EndBeside(uint key, float shift, Drawing.ScopeMark mark)
    {
        if (!mark.Return())
        {
            return;
        }

        ImGui.EndGroup();
        // Kept on whole pixels and only changed by a real change, so a block never moves by a
        // fraction of a pixel from one frame to the next.
        var height = MathF.Round(MathF.Max(0f, ImGui.GetItemRectSize().Y - shift));
        if (MathF.Abs(height - besideHeights.GetValueOrDefault(key)) >= 1f)
        {
            besideHeights[key] = height;
        }
    }
}
