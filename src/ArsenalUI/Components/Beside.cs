using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.Beside"/>.</summary>
public readonly struct BesideScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly uint key;

    internal BesideScope(ArFrame frame, uint key)
    {
        this.frame = frame;
        this.key = key;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndBeside(key);
}

public sealed partial class ArFrame
{
    // The height each block beside an item took last frame, by its place in the window.
    private readonly Dictionary<uint, float> besideHeights = [];

    /// <summary>
    /// A block of several lines beside the item before it on the same line, for example state lines
    /// next to a game icon: the whole block centred on that item, or level with its top when the
    /// block is the taller one. Call it after <c>ImGui.SameLine()</c>; one line on its own needs no
    /// block, it centres by itself.
    /// </summary>
    /// <example><code>ar.GameIcon(icon, 40f); ImGui.SameLine(); using (ar.Beside()) { ar.StateLine(BadgeState.Ok, "Equipped"); ar.StateLine(BadgeState.Miss, "Ring"); }</code></example>
    public BesideScope Beside()
    {
        ThrowIfClosed();
        var before = ImGui.GetItemRectMin();
        var beforeMax = ImGui.GetItemRectMax();
        var cursor = ImGui.GetCursorScreenPos();
        var local = ImGui.GetCursorPos();
        var key = (uint)HashCode.Combine(ImGui.GetID("##beside"), (int)MathF.Round(local.X), (int)MathF.Round(local.Y));
        var height = besideHeights.GetValueOrDefault(key);
        var top = cursor.Y;
        var sameLine = beforeMax.X <= cursor.X + 0.5f && before.Y >= cursor.Y - 0.5f && before.Y < cursor.Y + ImGui.GetFrameHeight();
        if (sameLine && height > 0f)
        {
            top = MathF.Max(before.Y, ((before.Y + beforeMax.Y) * 0.5f) - (height * 0.5f));
        }

        ImGui.SetCursorScreenPos(new Vector2(cursor.X, top));
        ImGui.BeginGroup();

        // A zero-size anchor at the block's top left is the item before its first line, so that
        // line is not centred on the item beside the block on its own.
        ImGui.Dummy(Vector2.Zero);
        ImGui.SetCursorScreenPos(new Vector2(cursor.X, top));
        return new BesideScope(this, key);
    }

    internal void EndBeside(uint key)
    {
        ImGui.EndGroup();
        besideHeights[key] = ImGui.GetItemRectSize().Y;
    }
}
