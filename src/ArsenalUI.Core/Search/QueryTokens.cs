using System.Text;

namespace ArsenalUI.Core.Search;

/// <summary>A filter of a search: <c>key:value</c>, for example <c>lvl:90</c>.</summary>
/// <param name="Key">The key, lower case.</param>
/// <param name="Value">The value, without quotes.</param>
public readonly record struct QueryToken(string Key, string Value);

/// <summary>A search split into its filters and the free text around them.</summary>
/// <param name="Tokens">The filters in the order written.</param>
/// <param name="Text">The free text, words joined by one space.</param>
public sealed record ParsedQuery(IReadOnlyList<QueryToken> Tokens, string Text);

/// <summary>
/// Reads searches with filters: <c>lvl:90 type:"big fish" kelp</c> gives the filters lvl=90 and
/// type=big fish and the free text "kelp". Only the keys a caller knows become filters; anything
/// else stays text, so a colon in a name does no harm.
/// </summary>
public static class QueryTokens
{
    /// <summary>Splits <paramref name="query"/>; <paramref name="keys"/> are the filter keys known, any case.</summary>
    public static ParsedQuery Parse(string query, IReadOnlyCollection<string> keys)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(keys);
        var tokens = new List<QueryToken>();
        var text = new List<string>();
        var i = 0;
        while (i < query.Length)
        {
            while (i < query.Length && char.IsWhiteSpace(query[i]))
            {
                i++;
            }

            if (i >= query.Length)
            {
                break;
            }

            var start = i;
            var colon = -1;
            while (i < query.Length && !char.IsWhiteSpace(query[i]))
            {
                if (query[i] == ':' && colon < 0)
                {
                    colon = i;
                    if (i + 1 < query.Length && query[i + 1] == '"')
                    {
                        // A quoted value runs to the closing quote, spaces and all.
                        var close = query.IndexOf('"', i + 2);
                        i = close < 0 ? query.Length : close + 1;
                        break;
                    }
                }

                i++;
            }

            var word = query[start..i];
            if (colon > start)
            {
                var key = query[start..colon].ToLowerInvariant();
                var value = query[(colon + 1)..i].Trim('"');
                if (value.Length > 0 && keys.Any(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase)))
                {
                    tokens.Add(new QueryToken(key, value));
                    continue;
                }
            }

            text.Add(word);
        }

        return new ParsedQuery(tokens, string.Join(' ', text));
    }

    /// <summary>Writes filters and text back into one search, quoting values with spaces.</summary>
    public static string Compose(IEnumerable<QueryToken> tokens, string text)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var builder = new StringBuilder();
        foreach (var token in tokens)
        {
            builder.Append(token.Key).Append(':');
            builder.Append(token.Value.Contains(' ', StringComparison.Ordinal) ? $"\"{token.Value}\"" : token.Value);
            builder.Append(' ');
        }

        builder.Append(text ?? string.Empty);
        return builder.ToString().Trim();
    }
}
