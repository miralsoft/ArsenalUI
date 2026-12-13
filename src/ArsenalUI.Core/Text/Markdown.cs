namespace ArsenalUI.Core.Text;

/// <summary>The kinds of block a small Markdown text has.</summary>
public enum BlockKind
{
    /// <summary>A paragraph.</summary>
    Paragraph,

    /// <summary>A heading; <see cref="MarkdownBlock.Level"/> is 1 to 3.</summary>
    Heading,

    /// <summary>An item of a bulleted list.</summary>
    Bullet,

    /// <summary>An item of a numbered list; <see cref="MarkdownBlock.Number"/> is its number.</summary>
    Numbered,

    /// <summary>A horizontal rule.</summary>
    Rule,

    /// <summary>A quoted line.</summary>
    Quote,
}

/// <summary>How a run of text is set.</summary>
[Flags]
public enum SpanStyle
{
    /// <summary>Plain.</summary>
    None = 0,

    /// <summary>Bold, from <c>**text**</c>.</summary>
    Bold = 1,

    /// <summary>Italic, from <c>*text*</c> or <c>_text_</c>.</summary>
    Italic = 2,

    /// <summary>Code, from <c>`text`</c>.</summary>
    Code = 4,

    /// <summary>A link, from <c>[text](target)</c>.</summary>
    Link = 8,
}

/// <summary>A run of text with one style.</summary>
/// <param name="Text">The text.</param>
/// <param name="Style">How it is set.</param>
/// <param name="Target">A link's target, or null.</param>
public sealed record MarkdownSpan(string Text, SpanStyle Style, string? Target = null);

/// <summary>A block of a Markdown text.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Spans">Its text runs; empty for a rule.</param>
/// <param name="Level">A heading's level, a list item's nesting depth from 0.</param>
/// <param name="Number">A numbered item's number.</param>
public sealed record MarkdownBlock(BlockKind Kind, IReadOnlyList<MarkdownSpan> Spans, int Level = 0, int Number = 0);

/// <summary>
/// A small Markdown reader for help pages and release notes: headings (#, ##, ###), paragraphs,
/// bulleted and numbered lists with nesting by indentation, quotes, rules, and bold, italic, code
/// and links inside text. Parsed once, drawn every frame. Anything it does not know stays text.
/// </summary>
public static class Markdown
{
    /// <summary>Reads <paramref name="text"/> into blocks. Consecutive text lines form one paragraph.</summary>
    public static IReadOnlyList<MarkdownBlock> Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var blocks = new List<MarkdownBlock>();
        var paragraph = new List<string>();

        void Flush()
        {
            if (paragraph.Count > 0)
            {
                blocks.Add(new MarkdownBlock(BlockKind.Paragraph, Inline(string.Join(' ', paragraph))));
                paragraph.Clear();
            }
        }

        foreach (var raw in text.ReplaceLineEndings("\n").Split('\n'))
        {
            var indent = raw.Length - raw.TrimStart(' ').Length;
            var line = raw.Trim();
            if (line.Length == 0)
            {
                Flush();
                continue;
            }

            if (line is "---" or "***" or "___")
            {
                Flush();
                blocks.Add(new MarkdownBlock(BlockKind.Rule, []));
                continue;
            }

            var hashes = 0;
            while (hashes < line.Length && hashes < 4 && line[hashes] == '#')
            {
                hashes++;
            }

            if (hashes is > 0 and <= 3 && line.Length > hashes && line[hashes] == ' ')
            {
                Flush();
                blocks.Add(new MarkdownBlock(BlockKind.Heading, Inline(line[(hashes + 1)..].Trim()), hashes));
                continue;
            }

            if (line.Length > 2 && (line[0] is '-' or '*' or '+') && line[1] == ' ')
            {
                Flush();
                blocks.Add(new MarkdownBlock(BlockKind.Bullet, Inline(line[2..].Trim()), indent / 2));
                continue;
            }

            var dot = line.IndexOf(". ", StringComparison.Ordinal);
            if (dot is > 0 and < 4 && int.TryParse(line.AsSpan(0, dot), out var number))
            {
                Flush();
                blocks.Add(new MarkdownBlock(BlockKind.Numbered, Inline(line[(dot + 2)..].Trim()), indent / 2, number));
                continue;
            }

            if (line[0] == '>')
            {
                Flush();
                blocks.Add(new MarkdownBlock(BlockKind.Quote, Inline(line[1..].Trim())));
                continue;
            }

            paragraph.Add(line);
        }

        Flush();
        return blocks;
    }

    /// <summary>Splits a line into styled runs: bold, italic, code and links.</summary>
    public static IReadOnlyList<MarkdownSpan> Inline(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var spans = new List<MarkdownSpan>();
        var plain = new System.Text.StringBuilder();
        var i = 0;

        void Plain()
        {
            if (plain.Length > 0)
            {
                spans.Add(new MarkdownSpan(plain.ToString(), SpanStyle.None));
                plain.Clear();
            }
        }

        while (i < text.Length)
        {
            if (text[i] == '`' && text.IndexOf('`', i + 1) is var codeEnd and > 0)
            {
                Plain();
                spans.Add(new MarkdownSpan(text[(i + 1)..codeEnd], SpanStyle.Code));
                i = codeEnd + 1;
                continue;
            }

            if (i + 1 < text.Length && text[i] == '*' && text[i + 1] == '*' && text.IndexOf("**", i + 2, StringComparison.Ordinal) is var boldEnd and > 0)
            {
                Plain();
                spans.Add(new MarkdownSpan(text[(i + 2)..boldEnd], SpanStyle.Bold));
                i = boldEnd + 2;
                continue;
            }

            if ((text[i] == '*' || text[i] == '_') && (i == 0 || !char.IsLetterOrDigit(text[i - 1])) && text.IndexOf(text[i], i + 1) is var italicEnd and > 0 && italicEnd > i + 1)
            {
                Plain();
                spans.Add(new MarkdownSpan(text[(i + 1)..italicEnd], SpanStyle.Italic));
                i = italicEnd + 1;
                continue;
            }

            if (text[i] == '[' && text.IndexOf("](", i, StringComparison.Ordinal) is var mid and > 0 && text.IndexOf(')', mid) is var linkEnd and > 0)
            {
                Plain();
                spans.Add(new MarkdownSpan(text[(i + 1)..mid], SpanStyle.Link, text[(mid + 2)..linkEnd]));
                i = linkEnd + 1;
                continue;
            }

            plain.Append(text[i]);
            i++;
        }

        Plain();
        return spans;
    }
}
