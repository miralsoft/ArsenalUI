using System.Text.Json;
using ArsenalUI.Core.Colors;
using ArsenalUI.Core.Tokens;

namespace ArsenalUI.Core.Themes;

/// <summary>
/// A theme as written: an id, what it extends, and the tokens it sets. Data only (UI-02): reading
/// one cannot execute anything, so a theme a player shares can be loaded without risk.
/// </summary>
public sealed record ThemeDocument
{
    /// <summary>The schema version this library writes and fully understands.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The id every chain ends in: the schema defaults.</summary>
    public const string BaseId = "base";

    /// <summary>The schema version the document was written for.</summary>
    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    /// <summary>The theme's id, unique within a registry.</summary>
    public required string Id { get; init; }

    /// <summary>The display name; for built-in presets a localisation key.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The theme's own version, so a plugin can tell which look it has.</summary>
    public string Version { get; init; } = "1.0.0";

    /// <summary>The id of the theme this one builds on; <see cref="BaseId"/> when it builds on the defaults.</summary>
    public string Extends { get; init; } = BaseId;

    /// <summary>The tokens this document sets, already validated against the schema.</summary>
    public IReadOnlyDictionary<string, TokenRule> Tokens { get; init; } = new Dictionary<string, TokenRule>(StringComparer.Ordinal);

    /// <summary>
    /// Reads a document. Never throws: a document that cannot be used at all returns null with an
    /// error diagnostic; individual bad tokens are dropped with a warning and the rest is kept.
    /// Unknown tokens are ignored with an info, so a theme written for a newer library still loads.
    /// </summary>
    public static ThemeDocument? Parse(string json, TokenSchema schema, ICollection<ThemeDiagnostic> diagnostics, string source = "document")
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(diagnostics);

        JsonDocument parsed;
        try
        {
            parsed = JsonDocument.Parse(json ?? string.Empty, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip,
            });
        }
        catch (JsonException ex)
        {
            diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.InvalidJson, $"Not valid JSON: {ex.Message}", source));
            return null;
        }

        using (parsed)
        {
            var root = parsed.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.InvalidJson, "The document is not a JSON object.", source));
                return null;
            }

            var id = ReadString(root, "id");
            if (string.IsNullOrWhiteSpace(id))
            {
                diagnostics.Add(new(DiagnosticSeverity.Error, DiagnosticCodes.MissingId, "The document has no id.", source));
                return null;
            }

            source = id;
            var schemaVersion = root.TryGetProperty("schemaVersion", out var sv) && sv.TryGetInt32(out var v) ? v : CurrentSchemaVersion;
            if (schemaVersion > CurrentSchemaVersion)
            {
                diagnostics.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.NewerSchema,
                    $"Written for schema {schemaVersion}, this library knows {CurrentSchemaVersion}; known tokens are used.", source));
            }

            var tokens = new Dictionary<string, TokenRule>(StringComparer.Ordinal);
            if (root.TryGetProperty("tokens", out var tokenObject) && tokenObject.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in tokenObject.EnumerateObject())
                {
                    if (!schema.TryGet(property.Name, out var definition))
                    {
                        diagnostics.Add(new(DiagnosticSeverity.Info, DiagnosticCodes.UnknownToken, $"Unknown token '{property.Name}' ignored.", source, property.Name));
                        continue;
                    }

                    if (TryReadRule(property.Value, definition, out var rule))
                    {
                        tokens[property.Name] = rule;
                    }
                    else
                    {
                        diagnostics.Add(new(DiagnosticSeverity.Warning, DiagnosticCodes.InvalidValue,
                            $"Value of '{property.Name}' is not a valid {definition.Kind}; the parent's value is used.", source, property.Name));
                    }
                }
            }

            return new ThemeDocument
            {
                SchemaVersion = schemaVersion,
                Id = id,
                Name = ReadString(root, "name") ?? id,
                Version = ReadString(root, "version") ?? "1.0.0",
                Extends = ReadString(root, "extends") ?? BaseId,
                Tokens = tokens,
            };
        }
    }

    /// <summary>Writes the document as indented JSON, the form the theme editor exports.</summary>
    public string ToJson()
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            writer.WriteNumber("schemaVersion", SchemaVersion);
            writer.WriteString("id", Id);
            writer.WriteString("name", Name);
            writer.WriteString("version", Version);
            writer.WriteString("extends", Extends);
            writer.WriteStartObject("tokens");
            foreach (var (key, rule) in Tokens.OrderBy(t => t.Key, StringComparer.Ordinal))
            {
                WriteRule(writer, key, rule);
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool TryReadRule(JsonElement element, TokenDefinition definition, out TokenRule rule)
    {
        rule = null!;

        // "@key" is a reference in every kind; whether it resolves is the resolver's business.
        if (element.ValueKind == JsonValueKind.String && element.GetString() is { Length: > 1 } s && s[0] == '@')
        {
            rule = new ReferenceRule(s[1..]);
            return true;
        }

        TokenValue value;
        switch (definition.Kind)
        {
            case TokenKind.Color when element.ValueKind == JsonValueKind.String && Rgba.TryParse(element.GetString(), out var color):
                value = TokenValue.FromColor(color);
                break;
            case TokenKind.Number when element.ValueKind == JsonValueKind.Number && element.TryGetSingle(out var number):
                value = TokenValue.FromNumber(number);
                break;
            case TokenKind.Flag when element.ValueKind is JsonValueKind.True or JsonValueKind.False:
                value = TokenValue.FromFlag(element.GetBoolean());
                break;
            case TokenKind.Choice when element.ValueKind == JsonValueKind.String:
                value = TokenValue.FromChoice(element.GetString()!);
                break;
            case TokenKind.Text when element.ValueKind == JsonValueKind.String:
                value = TokenValue.FromText(element.GetString()!);
                break;
            case TokenKind.Names when element.ValueKind == JsonValueKind.Array && element.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String):
                value = TokenValue.FromNames([.. element.EnumerateArray().Select(e => e.GetString()!)]);
                break;
            default:
                return false;
        }

        if (!definition.Accepts(value))
        {
            return false;
        }

        rule = new LiteralRule(value);
        return true;
    }

    private static void WriteRule(Utf8JsonWriter writer, string key, TokenRule rule)
    {
        switch (rule)
        {
            case ReferenceRule reference:
                writer.WriteString(key, "@" + reference.Key);
                break;
            case LiteralRule { Value: var value }:
                switch (value.Kind)
                {
                    case TokenKind.Color:
                        writer.WriteString(key, value.Color.ToHex());
                        break;
                    case TokenKind.Number:
                        writer.WriteNumber(key, Math.Round((decimal)value.Number, 4));
                        break;
                    case TokenKind.Flag:
                        writer.WriteBoolean(key, value.Flag);
                        break;
                    case TokenKind.Names:
                        writer.WriteStartArray(key);
                        foreach (var name in value.Names ?? [])
                        {
                            writer.WriteStringValue(name);
                        }

                        writer.WriteEndArray();
                        break;
                    default:
                        writer.WriteString(key, value.Text);
                        break;
                }

                break;
            case DerivedRule derived:
                // Derivations are schema defaults, not something a document can say. Writing the
                // source as a reference keeps the export loadable rather than dropping the token.
                writer.WriteString(key, "@" + derived.SourceKey);
                break;
        }
    }
}
