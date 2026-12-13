using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;

namespace ArsenalUI;

public sealed partial class ArFrame
{
    // Icons the game does not have, so they are not looked up again every frame. Kept with the
    // host's frame scope, small: one entry per wrong id a plugin passes.
    private readonly HashSet<(uint Id, bool HighQuality)> missingIcons = [];

    /// <summary>
    /// Looks up a game icon without ever throwing: an id the game does not have, or a lookup that
    /// fails, gives false and the caller draws its placeholder. A library must not take a plugin's
    /// window down because of a wrong icon id.
    /// </summary>
    internal bool TryGameIcon(uint iconId, bool highQuality, out ImTextureID handle)
    {
        handle = default;
        if (host.Textures is not { } textures || missingIcons.Contains((iconId, highQuality)))
        {
            return false;
        }

        try
        {
            if (textures.TryGetFromGameIcon(new GameIconLookup(iconId, highQuality), out var texture) && texture is not null)
            {
                handle = texture.GetWrapOrEmpty().Handle;
                return true;
            }
        }
        catch (Exception)
        {
            // Treated like a missing icon: the placeholder is drawn and the id is not asked again.
        }

        missingIcons.Add((iconId, highQuality));
        return false;
    }
}
