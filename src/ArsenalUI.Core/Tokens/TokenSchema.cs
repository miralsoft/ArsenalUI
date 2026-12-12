namespace ArsenalUI.Core.Tokens;

/// <summary>
/// The complete set of token definitions and contrast requirements. Immutable once created, so a
/// single instance can be shared; it holds no state that changes at run time (UI-01).
/// </summary>
public sealed class TokenSchema
{
    private readonly Dictionary<string, TokenDefinition> definitions;

    private TokenSchema(Dictionary<string, TokenDefinition> definitions, IReadOnlyList<ContrastRequirement> contrast)
    {
        this.definitions = definitions;
        Definitions = [.. definitions.Values];
        Contrast = contrast;
    }

    /// <summary>The schema the library ships.</summary>
    public static TokenSchema Default { get; } = Create(BuiltinTokens.Definitions, BuiltinTokens.Contrast);

    /// <summary>Every definition, in declaration order.</summary>
    public IReadOnlyList<TokenDefinition> Definitions { get; }

    /// <summary>The guarded foreground and background pairs.</summary>
    public IReadOnlyList<ContrastRequirement> Contrast { get; }

    /// <summary>
    /// Builds a schema and checks it: unique keys, every reference pointing at a defined token of
    /// the right kind, and no cycle among the defaults. A broken schema is a defect in the library
    /// rather than in somebody's theme, so this throws, and a test calls it.
    /// </summary>
    public static TokenSchema Create(IEnumerable<TokenDefinition> definitions, IEnumerable<ContrastRequirement> contrast)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        ArgumentNullException.ThrowIfNull(contrast);

        var map = new Dictionary<string, TokenDefinition>(StringComparer.Ordinal);
        foreach (var definition in definitions)
        {
            if (!map.TryAdd(definition.Key, definition))
            {
                throw new ArgumentException($"Token '{definition.Key}' is defined twice.", nameof(definitions));
            }
        }

        foreach (var definition in map.Values)
        {
            CheckDefault(map, definition);
        }

        foreach (var definition in map.Values)
        {
            CheckAcyclic(map, definition.Key, []);
        }

        var pairs = contrast.ToList();
        foreach (var pair in pairs)
        {
            foreach (var key in new[] { pair.ForegroundKey, pair.BackgroundKey })
            {
                if (!map.TryGetValue(key, out var d) || d.Kind != TokenKind.Color)
                {
                    throw new ArgumentException($"Contrast pair names '{key}', which is not a colour token.", nameof(contrast));
                }
            }
        }

        return new TokenSchema(map, pairs);
    }

    /// <summary>Looks up a definition by key.</summary>
    public bool TryGet(string key, out TokenDefinition definition) =>
        definitions.TryGetValue(key, out definition!);

    private static void CheckDefault(Dictionary<string, TokenDefinition> map, TokenDefinition definition)
    {
        switch (definition.Default)
        {
            case LiteralRule literal when !definition.Accepts(literal.Value):
                throw new ArgumentException($"Default of '{definition.Key}' does not fit its own definition.");
            case ReferenceRule reference:
                RequireKind(map, definition.Key, reference.Key, definition.Kind);
                break;
            case DerivedRule derived:
                if (definition.Kind != TokenKind.Color)
                {
                    throw new ArgumentException($"'{definition.Key}' is derived but is not a colour.");
                }

                RequireKind(map, definition.Key, derived.SourceKey, TokenKind.Color);
                if (derived.OtherKey is not null)
                {
                    RequireKind(map, definition.Key, derived.OtherKey, TokenKind.Color);
                }

                break;
        }
    }

    private static void RequireKind(Dictionary<string, TokenDefinition> map, string owner, string key, TokenKind kind)
    {
        if (!map.TryGetValue(key, out var target) || target.Kind != kind)
        {
            throw new ArgumentException($"'{owner}' refers to '{key}', which is not a {kind} token.");
        }
    }

    private static void CheckAcyclic(Dictionary<string, TokenDefinition> map, string key, HashSet<string> path)
    {
        if (!path.Add(key))
        {
            throw new ArgumentException($"The defaults form a cycle through '{key}'.");
        }

        foreach (var next in Dependencies(map[key].Default))
        {
            CheckAcyclic(map, next, path);
        }

        path.Remove(key);
    }

    internal static IEnumerable<string> Dependencies(TokenRule rule)
    {
        switch (rule)
        {
            case ReferenceRule reference:
                yield return reference.Key;
                break;
            case DerivedRule derived:
                yield return derived.SourceKey;
                if (derived.OtherKey is not null)
                {
                    yield return derived.OtherKey;
                }

                break;
        }
    }
}
