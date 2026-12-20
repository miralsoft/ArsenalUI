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

    /// <summary>The player's own theme changes as a theme document in JSON, or null.</summary>
    public string? PlayerTheme { get; set; }

    /// <summary>The main window's state.</summary>
    public WindowState Window { get; set; } = new();

    /// <summary>The language setting: "auto" or a language code.</summary>
    public string Language { get; set; } = "auto";

    /// <summary>The launcher icon's state.</summary>
    public LauncherState Launcher { get; set; } = new();

    /// <summary>The newest release note the player has seen.</summary>
    public string? LastSeenVersion { get; set; }

    /// <summary>Whether effects run.</summary>
    public bool Effects { get; set; } = true;

    /// <summary>Whether the gallery's entry stands in the server info bar.</summary>
    public bool ServerInfoShown { get; set; } = true;
}
