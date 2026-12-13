namespace ArsenalUI.Core.Themes;

/// <summary>The ornaments this version draws on cards (token <c>card.ornaments</c>). Others are ignored.</summary>
public static class Ornaments
{
    /// <summary>Every ornament this version knows, in the order an editor offers them.</summary>
    public static IReadOnlyList<string> Known { get; } = ["rivets", "facets", "crosshair", "crest"];
}
