using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Themes;

/// <summary>
/// The changes a theme editor holds on top of a theme: one rule per changed token, checked against
/// the schema, turned into a theme document on demand. Pure, so the editor's logic is tested
/// without a game.
/// </summary>
public sealed class ThemeEdit
{
    private readonly TokenSchema schema;
    private readonly Dictionary<string, TokenRule> changes = new(StringComparer.Ordinal);

    /// <summary>Starts an edit, optionally from an existing override such as the player's.</summary>
    public ThemeEdit(TokenSchema schema, IReadOnlyDictionary<string, TokenRule>? start = null)
    {
        ArgumentNullException.ThrowIfNull(schema);
        this.schema = schema;
        if (start is not null)
        {
            foreach (var (key, rule) in start)
            {
                if (schema.TryGet(key, out _))
                {
                    changes[key] = rule;
                }
            }
        }
    }

    /// <summary>How many tokens are changed.</summary>
    public int Count => changes.Count;

    /// <summary>The changes, keyed by token.</summary>
    public IReadOnlyDictionary<string, TokenRule> Changes => changes;

    /// <summary>Whether <paramref name="key"/> is changed.</summary>
    public bool IsChanged(string key) => changes.ContainsKey(key);

    /// <summary>Sets a token to a value. Refused, returning false, for an unknown token or a value the token does not accept.</summary>
    public bool Set(string key, TokenValue value)
    {
        if (!schema.TryGet(key, out var definition) || !definition.Accepts(value))
        {
            return false;
        }

        changes[key] = new LiteralRule(value);
        return true;
    }

    /// <summary>Takes back the change to one token.</summary>
    public bool Reset(string key) => changes.Remove(key);

    /// <summary>Takes back every change.</summary>
    public void ResetAll() => changes.Clear();

    /// <summary>
    /// Replaces the changes with the tokens of <paramref name="document"/> that this schema knows.
    /// Returns how many were taken.
    /// </summary>
    public int Import(ThemeDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        changes.Clear();
        foreach (var (key, rule) in document.Tokens)
        {
            if (schema.TryGet(key, out _))
            {
                changes[key] = rule;
            }
        }

        return changes.Count;
    }

    /// <summary>The changes as a theme document that extends <paramref name="extends"/>.</summary>
    public ThemeDocument ToDocument(string id, string name, string extends) => new()
    {
        Id = id,
        Name = name,
        Extends = extends,
        Tokens = new Dictionary<string, TokenRule>(changes, StringComparer.Ordinal),
    };
}
