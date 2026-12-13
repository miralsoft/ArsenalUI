using Dalamud.Configuration;

namespace ArsenalUI.Gallery;

/// <summary>
/// The gallery's saved settings. It shows how a plugin keeps ArsenalUI's state: the library
/// writes no file of its own, the plugin stores the theme choice and the window state here.
/// </summary>
public sealed class GalleryConfiguration : IPluginConfiguration
{
    /// <inheritdoc />
    public int Version { get; set; } = 1;

    /// <summary>The theme the player picked, or null for the plugin's default.</summary>
    public string? ThemeId { get; set; }

    /// <summary>Whether the round-shape override is on.</summary>
    public bool Round { get; set; }

    /// <summary>The main window's state.</summary>
    public WindowState Window { get; set; } = new();
}
