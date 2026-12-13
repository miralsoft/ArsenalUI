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

    private readonly HashSet<string> missingTextures = new(StringComparer.Ordinal);

    /// <summary>A texture from the game's files, without ever throwing; false while it loads or when it is missing.</summary>
    internal bool TryGamePath(string path, out ImTextureID handle) => TryTexture(path, false, out handle);

    /// <summary>A texture from a file on disk, without ever throwing; false while it loads or when it is missing.</summary>
    internal bool TryFile(string path, out ImTextureID handle) => TryTexture(path, true, out handle);

    private bool TryTexture(string path, bool file, out ImTextureID handle)
    {
        handle = default;
        if (host.Textures is not { } textures || missingTextures.Contains(path))
        {
            return false;
        }

        try
        {
            var shared = file ? textures.GetFromFileAbsolute(path) : textures.GetFromGame(path);
            if (shared.TryGetWrap(out var wrap, out var error) && wrap is not null)
            {
                handle = wrap.Handle;
                return true;
            }

            if (error is null)
            {
                return false;
            }
        }
        catch (Exception)
        {
            // Treated like a missing texture below.
        }

        missingTextures.Add(path);
        return false;
    }
}
