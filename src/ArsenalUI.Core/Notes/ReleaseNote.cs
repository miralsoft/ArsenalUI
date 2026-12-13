namespace ArsenalUI.Core.Notes;

/// <summary>One version's notes for the "What's new" view (blueprint section 5).</summary>
/// <param name="Version">The version, for example "1.4.0".</param>
/// <param name="Date">When it was released, as the plugin wants it shown.</param>
/// <param name="Items">What changed, one sentence each, in the player's words.</param>
public sealed record ReleaseNote(string Version, string Date, IReadOnlyList<string> Items)
{
    /// <summary>One or two sentences above the items that say what the version is about, or null.</summary>
    public string? Summary { get; init; }

    /// <summary>The changes grouped as added, changed, fixed and removed; empty when the note only has <see cref="Items"/>.</summary>
    public IReadOnlyList<ReleaseSection> Sections { get; init; } = [];

    /// <summary>
    /// True when <paramref name="version"/> is newer than <paramref name="lastSeen"/>. Nothing seen
    /// yet counts every version as new; a version that does not parse is never new.
    /// </summary>
    public static bool IsNewer(string version, string? lastSeen)
    {
        if (!System.Version.TryParse(version, out var current))
        {
            return false;
        }

        return lastSeen is null || !System.Version.TryParse(lastSeen, out var seen) || current > seen;
    }
}

/// <summary>What kind of change a release note section lists.</summary>
public enum ReleaseChange
{
    /// <summary>New.</summary>
    Added,

    /// <summary>Works differently now.</summary>
    Changed,

    /// <summary>A fault mended.</summary>
    Fixed,

    /// <summary>Taken away.</summary>
    Removed,
}

/// <summary>The changes of one kind in a release.</summary>
/// <param name="Kind">The kind.</param>
/// <param name="Items">One sentence per change.</param>
public sealed record ReleaseSection(ReleaseChange Kind, IReadOnlyList<string> Items);
