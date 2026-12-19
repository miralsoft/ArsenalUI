namespace ArsenalUI.Core.Typography;

/// <summary>
/// The pixel sizes of the type roles. The body follows Dalamud's own font size, which the player
/// sets, times the theme's <c>type.scale</c>; captions, headings, titles and page headings keep the
/// proportions the theme gives them against <c>type.size.body</c>. Captions never drop below a
/// readable minimum.
/// </summary>
/// <param name="Body">Body text.</param>
/// <param name="Small">Captions, hints, field labels.</param>
/// <param name="Heading">Card and section headings.</param>
/// <param name="Title">The window title.</param>
/// <param name="Display">Page headings.</param>
public readonly record struct TypeSizes(float Body, float Small, float Heading, float Title, float Display)
{
    /// <summary>The smallest caption size in pixels, before Dalamud's global scale.</summary>
    public const float ReadableMinimum = 13f;

    /// <summary>Derives the sizes from Dalamud's body size and the theme's proportions.</summary>
    /// <param name="hostBody">Dalamud's default font size in pixels.</param>
    /// <param name="scale">The theme's <c>type.scale</c>.</param>
    /// <param name="body">The theme's <c>type.size.body</c>, the reference of the proportions.</param>
    /// <param name="small">The theme's <c>type.size.small</c>.</param>
    /// <param name="heading">The theme's <c>type.size.heading</c>.</param>
    /// <param name="title">The theme's <c>type.size.title</c>.</param>
    /// <param name="display">The theme's <c>type.size.display</c>.</param>
    public static TypeSizes Derive(float hostBody, float scale, float body, float small, float heading, float title, float display)
    {
        var size = MathF.Round(hostBody * Math.Clamp(scale, 0.5f, 3f), 1);
        var reference = body > 0f ? body : 14f;
        float Of(float token) => MathF.Round(size * token / reference, 1);
        return new TypeSizes(size, MathF.Max(ReadableMinimum, Of(small)), Of(heading), Of(title), Of(display));
    }
}
