namespace ArsenalUI.Core.Search;

/// <summary>
/// The fuzzy match behind suggestions and the command palette: every character of the query must
/// appear in the text in order, case ignored. Consecutive characters, word starts and an early
/// first hit score higher, so "gbr" finds "GatherBuddy Reborn" and ranks it above a text where
/// the letters are scattered.
/// </summary>
public static class FuzzyMatch
{
    /// <summary>
    /// Marks the characters of <paramref name="text"/> that the match uses, for highlighting;
    /// returns false when it does not match. <paramref name="marks"/> needs one entry per character.
    /// </summary>
    public static bool Positions(ReadOnlySpan<char> query, ReadOnlySpan<char> text, Span<bool> marks)
    {
        marks[..Math.Min(marks.Length, text.Length)].Clear();
        var t = 0;
        foreach (var c in query)
        {
            if (char.IsWhiteSpace(c))
            {
                continue;
            }

            var wanted = char.ToLowerInvariant(c);
            while (t < text.Length && char.ToLowerInvariant(text[t]) != wanted)
            {
                t++;
            }

            if (t >= text.Length)
            {
                return false;
            }

            if (t < marks.Length)
            {
                marks[t] = true;
            }

            t++;
        }

        return true;
    }

    /// <summary>The score of <paramref name="text"/> for <paramref name="query"/>, or null when it does not match. An empty query matches everything with 0.</summary>
    public static int? Score(ReadOnlySpan<char> query, ReadOnlySpan<char> text)
    {
        if (query.IsEmpty)
        {
            return 0;
        }

        var score = 0;
        var t = 0;
        var previous = -2;
        for (var q = 0; q < query.Length; q++)
        {
            var wanted = char.ToLowerInvariant(query[q]);
            if (char.IsWhiteSpace(wanted))
            {
                continue;
            }

            while (t < text.Length && char.ToLowerInvariant(text[t]) != wanted)
            {
                t++;
            }

            if (t >= text.Length)
            {
                return null;
            }

            score += 1;
            if (t == previous + 1)
            {
                score += 5;
            }

            if (t == 0 || !char.IsLetterOrDigit(text[t - 1]) || (char.IsUpper(text[t]) && char.IsLower(text[t - 1])))
            {
                score += 8;
            }

            previous = t;
            t++;
        }

        return score - Math.Min(previous, 20) / 4;
    }
}
