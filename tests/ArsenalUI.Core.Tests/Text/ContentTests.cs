using ArsenalUI.Core.Charts;
using ArsenalUI.Core.Editing;
using ArsenalUI.Core.Search;
using ArsenalUI.Core.Text;
using Xunit;

namespace ArsenalUI.Core.Tests.Text;

public class ContentTests
{
    [Fact]
    public void Markdown_reads_headings_lists_quotes_rules_and_paragraphs()
    {
        var blocks = Markdown.Parse("""
            # Fishing
            Some **bold** text
            continues here.

            - first
              - nested
            2. second
            > a quote
            ---
            """);

        Assert.Equal(BlockKind.Heading, blocks[0].Kind);
        Assert.Equal(1, blocks[0].Level);
        Assert.Equal(BlockKind.Paragraph, blocks[1].Kind);
        Assert.Contains(blocks[1].Spans, s => s.Style == SpanStyle.Bold && s.Text == "bold");
        Assert.EndsWith("continues here.", blocks[1].Spans[^1].Text, StringComparison.Ordinal);
        Assert.Equal((BlockKind.Bullet, 0), (blocks[2].Kind, blocks[2].Level));
        Assert.Equal((BlockKind.Bullet, 1), (blocks[3].Kind, blocks[3].Level));
        Assert.Equal((BlockKind.Numbered, 2), (blocks[4].Kind, blocks[4].Number));
        Assert.Equal(BlockKind.Quote, blocks[5].Kind);
        Assert.Equal(BlockKind.Rule, blocks[6].Kind);
    }

    [Fact]
    public void Inline_styles_are_split_and_unknown_marks_stay_text()
    {
        var spans = Markdown.Inline("Use `/fish` or *quick* [the guide](https://example.org) now, 2*3");
        Assert.Contains(spans, s => s.Style == SpanStyle.Code && s.Text == "/fish");
        Assert.Contains(spans, s => s.Style == SpanStyle.Italic && s.Text == "quick");
        Assert.Contains(spans, s => s.Style == SpanStyle.Link && s.Text == "the guide" && s.Target == "https://example.org");
        Assert.EndsWith("2*3", spans[^1].Text, StringComparison.Ordinal);
    }

    [Fact]
    public void Ticks_fall_on_round_steps_and_cover_the_range()
    {
        Span<float> ticks = stackalloc float[16];
        var count = ChartMath.NiceTicks(new ChartRange(3f, 97f), 5, ticks, out var nice);
        Assert.Equal(new ChartRange(0f, 100f), nice);
        Assert.Equal([0f, 20f, 40f, 60f, 80f, 100f], ticks[..count].ToArray());
    }

    [Fact]
    public void Match_positions_mark_the_letters_used()
    {
        Span<bool> marks = stackalloc bool[18];
        Assert.True(FuzzyMatch.Positions("gbr", "GatherBuddy Reborn", marks));
        Assert.True(marks[0] && marks[6] && marks[12]);
        Assert.False(marks[1]);
        Assert.False(FuzzyMatch.Positions("xyz", "GatherBuddy Reborn", marks));
    }

    [Fact]
    public void Undo_and_redo_walk_the_history_and_a_new_change_drops_the_redo()
    {
        var history = new UndoHistory<int>(0, capacity: 3);
        history.Record("one", 1);
        history.Record("two", 2);
        Assert.Equal(1, history.Undo());
        Assert.True(history.CanRedo);
        history.Record("three", 3);
        Assert.False(history.CanRedo);
        Assert.Equal(3, history.Entries.Count);

        history.Record("four", 4);
        Assert.Equal(3, history.Entries.Count);
        Assert.Equal(1, history.JumpTo(0));
        Assert.Equal(1, history.Undo());
    }
}
