using ArsenalUI.Core.Notes;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class ReleaseNotesTests
{
    [Fact]
    public void Notes_in_the_plugins_shape_are_read_with_their_sections_newest_first()
    {
        const string Json = """
            {
              "versions": [
                { "version": "0.1.0", "date": "2026-11-01", "added": ["First."] },
                {
                  "version": "0.2.0", "date": "2026-12-12", "summary": "Now it fishes.",
                  "added": ["A switch."], "changed": ["Faster."], "fixed": ["A crash."], "removed": [],
                  "unknown": 1
                }
              ]
            }
            """;
        var notes = ReleaseNotes.Parse(Json, out var error);
        Assert.Null(error);
        Assert.Equal(["0.2.0", "0.1.0"], notes.Select(n => n.Version).ToArray());
        Assert.Equal("Now it fishes.", notes[0].Summary);
        Assert.Equal([ReleaseChange.Added, ReleaseChange.Changed, ReleaseChange.Fixed], notes[0].Sections.Select(s => s.Kind).ToArray());
        Assert.Equal("0.2.0", ReleaseNotes.Newest(notes));
        Assert.Equal(1, ReleaseNotes.Unread(notes, "0.1.0"));
    }

    [Fact]
    public void A_bare_array_with_items_is_read_and_broken_json_gives_the_reason()
    {
        var notes = ReleaseNotes.Parse("""[{ "version": "1.0", "date": "x", "items": ["One", "Two"] }]""", out var error);
        Assert.Null(error);
        Assert.Equal(2, notes[0].Items.Count);
        Assert.Empty(notes[0].Sections);

        Assert.Empty(ReleaseNotes.Parse("{ broken", out error));
        Assert.NotNull(error);
    }
}
