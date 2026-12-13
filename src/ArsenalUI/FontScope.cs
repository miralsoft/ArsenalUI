using Dalamud.Interface.ManagedFontAtlas;

namespace ArsenalUI;

/// <summary>The type roles a component can ask for.</summary>
public enum FontRole
{
    /// <summary>Body text: Dalamud's default font at the size the player chose in Dalamud.</summary>
    Body,

    /// <summary>Captions, markers, labels above fields.</summary>
    Small,

    /// <summary>Card and section headings.</summary>
    Heading,

    /// <summary>The window title.</summary>
    Title,

    /// <summary>Page headings at the top of a view.</summary>
    Display,

    /// <summary>Figures in tables, meters and counters, at the body size.</summary>
    Numeric,
}

/// <summary>
/// Pops a font at the end of its <c>using</c> block. ImGui's font stack is shared by every plugin,
/// so a push never outlives the call that made it (UI-04).
/// </summary>
public readonly struct FontScope : IDisposable
{
    private readonly IFontHandle? handle;

    internal FontScope(IFontHandle? handle)
    {
        if (handle is { Available: true })
        {
            handle.Push();
            this.handle = handle;
        }
    }

    /// <inheritdoc />
    public void Dispose() => handle?.Pop();
}
