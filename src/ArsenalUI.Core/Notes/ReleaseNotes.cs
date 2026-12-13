using System.Text.Json;

namespace ArsenalUI.Core.Notes;

/// <summary>
/// Reads release notes from JSON in the shape the MIRAL plugins keep them: an object with
/// <c>versions</c>, or a bare array, of entries with <c>version</c>, <c>date</c>, an optional
/// <c>summary</c> and the lists <c>added</c>, <c>changed</c>, <c>fixed</c> and <c>removed</c>
/// (or a plain <c>items</c> list). Unknown fields are ignored; a broken file gives no notes and
/// the reason, never an exception.
/// </summary>
public static class ReleaseNotes
{
    private static readonly (string Key, ReleaseChange Kind)[] SectionKeys =
    [
        ("added", ReleaseChange.Added), ("changed", ReleaseChange.Changed), ("fixed", ReleaseChange.Fixed), ("removed", ReleaseChange.Removed),
    ];

    /// <summary>Reads the notes, newest first by version.</summary>
    public static IReadOnlyList<ReleaseNote> Parse(string json, out string? error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            error = "The release notes are empty.";
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("versions", out var versions))
            {
                root = versions;
            }

            if (root.ValueKind != JsonValueKind.Array)
            {
                error = "The release notes hold no list of versions.";
                return [];
            }

            var notes = new List<ReleaseNote>();
            foreach (var entry in root.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object || Text(entry, "version") is not { } version)
                {
                    continue;
                }

                var sections = new List<ReleaseSection>();
                foreach (var (key, kind) in SectionKeys)
                {
                    var items = List(entry, key);
                    if (items.Count > 0)
                    {
                        sections.Add(new ReleaseSection(kind, items));
                    }
                }

                notes.Add(new ReleaseNote(version, Text(entry, "date") ?? string.Empty, List(entry, "items"))
                {
                    Summary = Text(entry, "summary"),
                    Sections = sections,
                });
            }

            notes.Sort((a, b) => Compare(b.Version, a.Version));
            return notes;
        }
        catch (JsonException exception)
        {
            error = exception.Message;
            return [];
        }
    }

    /// <summary>The newest version among the notes, or null for none.</summary>
    public static string? Newest(IReadOnlyList<ReleaseNote> notes)
    {
        ArgumentNullException.ThrowIfNull(notes);
        string? newest = null;
        foreach (var note in notes)
        {
            if (newest is null || Compare(note.Version, newest) > 0)
            {
                newest = note.Version;
            }
        }

        return newest;
    }

    /// <summary>How many of the notes are newer than <paramref name="lastSeen"/>, for an unread mark.</summary>
    public static int Unread(IReadOnlyList<ReleaseNote> notes, string? lastSeen)
    {
        ArgumentNullException.ThrowIfNull(notes);
        return notes.Count(n => ReleaseNote.IsNewer(n.Version, lastSeen));
    }

    private static int Compare(string a, string b) =>
        Version.TryParse(a, out var va) && Version.TryParse(b, out var vb) ? va.CompareTo(vb) : string.CompareOrdinal(a, b);

    private static string? Text(JsonElement entry, string key) =>
        entry.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static List<string> List(JsonElement entry, string key)
    {
        var items = new List<string>();
        if (entry.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in value.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text)
                {
                    items.Add(text);
                }
            }
        }

        return items;
    }
}
