namespace ArsenalUI.Core.Typography;

/// <summary>Where a face comes from.</summary>
public enum FontSource
{
    /// <summary>Dalamud's own interface font.</summary>
    Default,

    /// <summary>A file embedded in ArsenalUI, under the SIL Open Font License.</summary>
    Embedded,

    /// <summary>One of the game's own fonts, loaded through Dalamud; nothing is shipped.</summary>
    Game,
}

/// <summary>A face a theme can name in <c>font.body</c>, <c>font.display</c> or <c>font.numeric</c>.</summary>
/// <param name="Id">What a theme writes.</param>
/// <param name="Name">What a picker shows.</param>
/// <param name="Source">Where it comes from.</param>
/// <param name="File">The embedded file, for <see cref="FontSource.Embedded"/>.</param>
/// <param name="GameFamily">The game's font family, for <see cref="FontSource.Game"/>.</param>
/// <param name="Character">One line on what it suits, for the editor.</param>
public sealed record FontFace(string Id, string Name, FontSource Source, string? File, string? GameFamily, string Character);

/// <summary>
/// The faces this version offers. Only the faces the active theme names are ever loaded, and a
/// face that cannot be loaded falls back to Dalamud's own font.
/// </summary>
public static class FontFaces
{
    /// <summary>Dalamud's own font, the default of every role.</summary>
    public const string Default = "default";

    /// <summary>Every face, in the order a picker shows them.</summary>
    public static IReadOnlyList<FontFace> All { get; } =
    [
        new(Default, "Dalamud", FontSource.Default, null, null, "Dalamud's own font, at the size the player set"),
        new("inter", "Inter", FontSource.Embedded, "Inter.ttf", null, "Clear text at small sizes"),
        new("rajdhani", "Rajdhani", FontSource.Embedded, "Rajdhani-Bold.ttf", null, "Technical, narrow, made for capitals"),
        new("oxanium", "Oxanium", FontSource.Embedded, "Oxanium.ttf", null, "Angular, like a facet cut"),
        new("marcellus", "Marcellus", FontSource.Embedded, "Marcellus-Regular.ttf", null, "A calm roman, elegant"),
        new("chakra-petch", "Chakra Petch", FontSource.Embedded, "ChakraPetch-SemiBold.ttf", null, "Bevelled, like a drawing"),
        new("cinzel", "Cinzel", FontSource.Embedded, "Cinzel.ttf", null, "Roman capitals, like a crest"),
        new("jetbrains-mono", "JetBrains Mono", FontSource.Embedded, "JetBrainsMono.ttf", null, "Figures of equal width"),
        new("ibm-plex-mono", "IBM Plex Mono", FontSource.Embedded, "IBMPlexMono-Medium.ttf", null, "Figures of equal width, technical"),
        new("game-axis", "Axis (game)", FontSource.Game, null, "Axis", "The game's own text font"),
        new("game-jupiter", "Jupiter (game)", FontSource.Game, null, "Jupiter", "The game's title font"),
        new("game-trumpgothic", "TrumpGothic (game)", FontSource.Game, null, "TrumpGothic", "The game's narrow headings"),
        new("game-meidinger", "Meidinger (game)", FontSource.Game, null, "MiedingerMid", "The game's figures"),
    ];

    /// <summary>Every id, for the token schema.</summary>
    public static string[] Ids { get; } = [.. All.Select(f => f.Id)];

    /// <summary>The face with this id, or Dalamud's own font for anything unknown.</summary>
    public static FontFace Find(string? id)
    {
        foreach (var face in All)
        {
            if (string.Equals(face.Id, id, StringComparison.Ordinal))
            {
                return face;
            }
        }

        return All[0];
    }
}
