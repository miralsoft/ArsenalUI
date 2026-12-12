using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Themes;

/// <summary>
/// Applies layers over the schema defaults and produces a <see cref="ResolvedTheme"/>. Runs once
/// per theme change, never per frame.
/// </summary>
/// <remarks>
/// Each layer is applied on top of the result so far and the contrast requirements are checked.
/// A layer that pushes any pair below its floor is dropped as a whole and the result stays what it
/// was before that layer, with an error naming the pair. Clamping the colour instead would invent
/// a value nobody chose (S-12). Between floor and target the layer is kept with a warning.
/// </remarks>
public static class ThemeResolver
{
    /// <summary>The dark candidate for text on a light fill: near-black, never pure black on a coloured shape.</summary>
    internal static readonly Rgba ReadableDark = new(0.05f, 0.055f, 0.065f);

    /// <summary>Resolves the layers in order.</summary>
    public static ResolvedTheme Resolve(TokenSchema schema, IEnumerable<ThemeLayer> layers)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(layers);

        var diagnostics = new List<ThemeDiagnostic>();
        var assigned = new Dictionary<string, TokenRule>(StringComparer.Ordinal);
        var values = Evaluate(schema, assigned);
        var applied = new List<string>();

        foreach (var layer in layers)
        {
            var candidate = new Dictionary<string, TokenRule>(assigned, StringComparer.Ordinal);
            foreach (var (key, rule) in layer.Tokens)
            {
                if (schema.TryGet(key, out _))
                {
                    candidate[key] = rule;
                }
            }

            var layerDiagnostics = new List<ThemeDiagnostic>();
            Sanitize(schema, candidate, layer.Source, layerDiagnostics);
            var candidateValues = Evaluate(schema, candidate);
            var failures = CheckContrast(schema, candidateValues, layer.Source, out var warnings);

            if (failures.Count > 0)
            {
                diagnostics.AddRange(failures);
                diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.ContrastRejected,
                    $"Layer '{layer.Source}' was not applied because text would become unreadable.", layer.Source));
                continue;
            }

            diagnostics.AddRange(layerDiagnostics);
            diagnostics.AddRange(warnings);
            assigned = candidate;
            values = candidateValues;
            applied.Add(layer.Source);
        }

        return new ResolvedTheme(schema, values, applied, diagnostics);
    }

    /// <summary>
    /// Removes assignments that cannot be evaluated: references to unknown tokens or tokens of
    /// another kind, and every assignment that takes part in a cycle. A cycle can run through the
    /// schema defaults too (a theme sets <c>accent</c> to <c>@accent.soft</c>, whose default derives
    /// from <c>accent</c>); since the defaults alone are acyclic, dropping the assignments on a
    /// cycle always breaks it. Afterwards evaluation needs no cycle checks at all.
    /// </summary>
    private static void Sanitize(TokenSchema schema, Dictionary<string, TokenRule> assigned, string source, List<ThemeDiagnostic> diagnostics)
    {
        foreach (var (key, rule) in assigned.ToList())
        {
            if (rule is ReferenceRule reference
                && (!schema.TryGet(reference.Key, out var target) || !schema.TryGet(key, out var own) || target.Kind != own.Kind))
            {
                assigned.Remove(key);
                diagnostics.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.BadReference,
                    $"'{key}' refers to '{reference.Key}', which is missing or of another kind; the default is used.", source, key));
            }
        }

        while (FindCycle(schema, assigned) is { } cycle)
        {
            foreach (var key in cycle.Where(assigned.ContainsKey))
            {
                assigned.Remove(key);
                diagnostics.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.ReferenceCycle,
                    $"'{key}' refers back to itself through {string.Join(" > ", cycle)}; its default is used.", source, key));
            }
        }
    }

    private static List<string>? FindCycle(TokenSchema schema, Dictionary<string, TokenRule> assigned)
    {
        var done = new HashSet<string>(StringComparer.Ordinal);
        var path = new List<string>();
        var onPath = new HashSet<string>(StringComparer.Ordinal);

        foreach (var definition in schema.Definitions)
        {
            if (Visit(definition.Key) is { } cycle)
            {
                return cycle;
            }
        }

        return null;

        List<string>? Visit(string key)
        {
            if (onPath.Contains(key))
            {
                return path.Skip(path.IndexOf(key)).ToList();
            }

            if (!done.Add(key))
            {
                return null;
            }

            path.Add(key);
            onPath.Add(key);
            var rule = assigned.TryGetValue(key, out var a) ? a : Definition(schema, key).Default;
            foreach (var next in TokenSchema.Dependencies(rule))
            {
                if (Visit(next) is { } cycle)
                {
                    return cycle;
                }
            }

            path.RemoveAt(path.Count - 1);
            onPath.Remove(key);
            return null;
        }
    }

    private static Dictionary<string, TokenValue> Evaluate(TokenSchema schema, Dictionary<string, TokenRule> assigned)
    {
        var values = new Dictionary<string, TokenValue>(StringComparer.Ordinal);
        foreach (var definition in schema.Definitions)
        {
            Get(definition.Key);
        }

        return values;

        TokenValue Get(string key)
        {
            if (values.TryGetValue(key, out var known))
            {
                return known;
            }

            var rule = assigned.TryGetValue(key, out var a) ? a : Definition(schema, key).Default;
            var value = rule switch
            {
                LiteralRule literal => literal.Value,
                ReferenceRule reference => Get(reference.Key),
                DerivedRule derived => Derive(derived),
                _ => default,
            };

            values[key] = value;
            return value;
        }

        TokenValue Derive(DerivedRule derived)
        {
            var color = Get(derived.SourceKey).Color;
            return TokenValue.FromColor(derived.Operation switch
            {
                ColorOperation.Mix => ColorMath.Mix(color, Get(derived.OtherKey!).Color, derived.Amount),
                ColorOperation.Lighten => ColorMath.Lighten(color, derived.Amount),
                ColorOperation.Alpha => color.WithAlpha(derived.Amount),
                ColorOperation.Readable => ColorMath.MostReadable(color, Rgba.White, ReadableDark),
                _ => color,
            });
        }
    }

    private static TokenDefinition Definition(TokenSchema schema, string key) =>
        schema.TryGet(key, out var definition) ? definition : throw new InvalidOperationException($"Unknown token '{key}' in a checked schema.");

    private static List<ThemeDiagnostic> CheckContrast(
        TokenSchema schema,
        Dictionary<string, TokenValue> values,
        string source,
        out List<ThemeDiagnostic> warnings)
    {
        var failures = new List<ThemeDiagnostic>();
        warnings = [];
        foreach (var pair in schema.Contrast)
        {
            var ratio = ColorMath.ContrastRatio(values[pair.ForegroundKey].Color, values[pair.BackgroundKey].Color);
            if (ratio < pair.Floor)
            {
                failures.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.ContrastLow,
                    $"'{pair.ForegroundKey}' on '{pair.BackgroundKey}' has contrast {ratio:0.00}:1, below the floor of {pair.Floor:0.0}:1.",
                    source, pair.ForegroundKey));
            }
            else if (ratio < pair.Target)
            {
                warnings.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.ContrastLow,
                    $"'{pair.ForegroundKey}' on '{pair.BackgroundKey}' has contrast {ratio:0.00}:1, below the target of {pair.Target:0.0}:1.",
                    source, pair.ForegroundKey));
            }
        }

        return failures;
    }
}
