namespace ArsenalUI.Core.Text;

/// <summary>What happened to a line between two versions.</summary>
public enum DiffKind
{
    /// <summary>In both.</summary>
    Same,

    /// <summary>Only in the old version.</summary>
    Removed,

    /// <summary>Only in the new version.</summary>
    Added,
}

/// <summary>A line of a comparison.</summary>
/// <param name="Kind">What happened to it.</param>
/// <param name="Text">The line.</param>
public readonly record struct DiffLine(DiffKind Kind, string Text);

/// <summary>
/// Compares two lists of lines by their longest common part, so lines that stayed are kept and
/// the rest show as removed or added. Meant for short texts such as settings or a gear set: the
/// table is old times new lines.
/// </summary>
public static class LineDiff
{
    /// <summary>The lines of both versions in order, each marked same, removed or added; removals before additions at a change.</summary>
    public static IReadOnlyList<DiffLine> Compare(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        var n = before.Count;
        var m = after.Count;
        var common = new int[n + 1, m + 1];
        for (var i = n - 1; i >= 0; i--)
        {
            for (var j = m - 1; j >= 0; j--)
            {
                common[i, j] = string.Equals(before[i], after[j], StringComparison.Ordinal)
                    ? common[i + 1, j + 1] + 1
                    : Math.Max(common[i + 1, j], common[i, j + 1]);
            }
        }

        var lines = new List<DiffLine>(n + m);
        int a = 0, b = 0;
        while (a < n || b < m)
        {
            if (a < n && b < m && string.Equals(before[a], after[b], StringComparison.Ordinal))
            {
                lines.Add(new DiffLine(DiffKind.Same, before[a]));
                a++;
                b++;
            }
            else if (b >= m || (a < n && common[a + 1, b] >= common[a, b + 1]))
            {
                lines.Add(new DiffLine(DiffKind.Removed, before[a]));
                a++;
            }
            else
            {
                lines.Add(new DiffLine(DiffKind.Added, after[b]));
                b++;
            }
        }

        return lines;
    }
}
