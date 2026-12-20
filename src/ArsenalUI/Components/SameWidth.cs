using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>The scope of <see cref="ArFrame.SameWidth"/>.</summary>
public readonly struct SameWidthScope : IDisposable
{
    private readonly ArFrame? frame;
    private readonly uint key;

    internal SameWidthScope(ArFrame frame, uint key)
    {
        this.frame = frame;
        this.key = key;
    }

    /// <inheritdoc />
    public void Dispose() => frame?.EndSameWidth(key);
}

public sealed partial class ArFrame
{
    // The widest button of each group last frame, by its id; the group drawn now.
    private readonly Dictionary<uint, float> sameWidths = [];
    private bool sameWidthOpen;
    private float sameWidthNow;
    private float sameWidthTarget;

    /// <summary>
    /// Buttons of one width: every button with a label drawn inside takes the width of the widest
    /// of them, so buttons under each other line up and what follows them, a status, starts on one
    /// line. Measured as drawn, so it holds in any language and text size.
    /// </summary>
    /// <param name="id">An identifier unique within the window.</param>
    /// <example><code>using (ar.SameWidth("actions")) { ar.Button("Sync inventory"); ImGui.SameLine(); ar.TimeAgo(...); ar.Button("Sync checklist"); }</code></example>
    public SameWidthScope SameWidth(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        ThrowIfClosed();
        var key = ImGui.GetID(id);
        sameWidthOpen = true;
        sameWidthNow = 0f;
        sameWidthTarget = sameWidths.GetValueOrDefault(key);
        return new SameWidthScope(this, key);
    }

    internal void EndSameWidth(uint key)
    {
        sameWidths[key] = sameWidthNow;
        sameWidthOpen = false;
        sameWidthNow = 0f;
        sameWidthTarget = 0f;
    }
}
