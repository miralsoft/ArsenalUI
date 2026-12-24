using System.Numerics;
using ArsenalUI.Core.Geometry;
using ArsenalUI.Drawing;
using Dalamud.Bindings.ImGui;

namespace ArsenalUI;

/// <summary>Closes a card at the end of its <c>using</c> block.</summary>
public readonly struct CardScope : IDisposable
{
    private readonly ArFrame? frame;

    internal CardScope(ArFrame frame) => this.frame = frame;

    /// <inheritdoc />
    public void Dispose() => frame?.EndCard();
}

public sealed partial class ArFrame
{
    /// <summary>
    /// A card: a panel spanning the available width, sized to its content, with the theme's
    /// ornaments. Draw its content inside the <c>using</c> block.
    /// </summary>
    /// <param name="title">An optional heading drawn at the top of the card.</param>
    /// <param name="emphasis">Draws the accent seam along the top edge, for the card that matters most in a view.</param>
    /// <remarks>
    /// The background is drawn after the content, into a lower channel of the window's draw list,
    /// so the card can size itself to whatever was drawn. A card inside a card draws its outline
    /// only, because a draw list cannot split channels twice. ImGui's legacy columns use the same
    /// channels and are not supported inside a card; tables are.
    /// </remarks>
    /// <example><code>using (ar.Card("Today")) { ar.Badge("ready", BadgeState.Ok); }</code></example>
    public CardScope Card(string? title = null, bool emphasis = false)
    {
        ThrowIfClosed();
        if (cardDepth >= MaxCardDepth)
        {
            throw new InvalidOperationException($"Cards nest at most {MaxCardDepth} deep.");
        }

        var min = ImGui.GetCursorScreenPos();
        var width = AvailableWidth();

        // While the settings are searched, a card none of whose rows matched last frame is left out:
        // drawn under an empty clip and given back its space, as a row is.
        var key = cardOrdinal++;
        var hidden = settingsQuery.Length > 0 && !settingOpen && cardMatches.TryGetValue(key, out var matched) && matched == 0;
        if (hidden)
        {
            ImGui.PushClipRect(min, min, false);
        }

        var split = cardDepth == cardFloor && !hidden;
        if (split)
        {
            var drawList = ImGui.GetWindowDrawList();
            drawList.ChannelsSplit(2);
            drawList.ChannelsSetCurrent(1);
        }

        cards[cardDepth++] = new CardState { Min = min, Line = LineState.Here(), Mark = Drawing.ScopeMark.Here(), Width = width, Window = WindowId(), Emphasis = emphasis, Split = split, Hidden = hidden, Key = key, ShownAtStart = settingsShown };

        var padding = Px(Style.CardPadding);
        ImGui.SetCursorScreenPos(min + new Vector2(padding));
        ImGui.BeginGroup();
        ImGui.PushItemWidth(width - (padding * 2f));
        if (title is not null)
        {
            // A card shown during a settings search keeps its title.
            settingsBlockDepth++;
            Heading(title);
            settingsBlockDepth--;
            ImGui.Dummy(new Vector2(0f, Px(Style.SpaceUnit)));
        }

        return new CardScope(this);
    }

    internal void EndCard()
    {
        if (cardDepth == 0)
        {
            return;
        }

        var card = cards[--cardDepth];
        if (openHeadingDepth > cardDepth)
        {
            // A heading inside this card ends with it.
            CloseSearchHeading();
        }

        // Closed by an exception with a window open inside it: that window first.
        if (!card.Mark.Return())
        {
            return;
        }

        ImGui.PopItemWidth();
        ImGui.EndGroup();
        if (settingsQuery.Length > 0)
        {
            cardMatches[card.Key] = settingsShown - card.ShownAtStart;
        }

        if (card.Hidden)
        {
            ImGui.PopClipRect();
            card.Line.Restore();
            TakeBackSameLine();
            return;
        }

        var padding = Px(Style.CardPadding);
        var contentMax = ImGui.GetItemRectMax();
        var min = card.Min;
        var max = new Vector2(min.X + card.Width, contentMax.Y + padding);

        // Reserve the card's full rectangle in the layout, so whatever follows starts below it.
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);

        var drawList = ImGui.GetWindowDrawList();
        var corners = CornersFor(Style.CardCorner);
        var line = Px(Style.LineWidth);

        if (card.Split)
        {
            drawList.ChannelsSetCurrent(0);
            painter.Surface(drawList, min, max, Style.Shape, corners, Style.Card, Style.CardLine, line);
            DrawOrnaments(drawList, min, max, corners);
            if (card.Emphasis && Style.CardSeam)
            {
                DrawSeam(drawList, min, max, corners);
            }

            drawList.ChannelsMerge();
        }
        else
        {
            painter.Stroke(drawList, min, max, Style.Shape, corners, line * 0.5f, Style.CardLine, line);
        }
    }

    private void DrawSeam(ImDrawListPtr drawList, Vector2 min, Vector2 max, Corners corners)
    {
        // The seam starts where the top-left corner ends and fades out over the theme's share of
        // the width, so it reads as light along the edge rather than as a bar.
        var start = min.X + corners.TopLeft;
        var length = (max.X - min.X) * Style.CardSeamLength;
        var end = MathF.Min(max.X - corners.TopRight, start + length);
        if (end <= start)
        {
            return;
        }

        var height = Px(2f);
        var solid = Style.Accent.Fill;
        var clear = solid & 0x00FFFFFFu;
        drawList.AddRectFilledMultiColor(new Vector2(start, min.Y), new Vector2(end, min.Y + height), solid, clear, clear, solid);
        Glint(drawList, start, end, min.Y + (height * 0.5f), 0.5f);
    }

    private void DrawOrnaments(ImDrawListPtr drawList, Vector2 min, Vector2 max, Corners corners)
    {
        foreach (var ornament in Style.CardOrnaments)
        {
            switch (ornament)
            {
                case "rivets":
                    DrawRivets(drawList, min, max, corners);
                    break;
                case "facets":
                    DrawFacets(drawList, min, max, corners);
                    break;
                case "crosshair":
                    DrawCrosshairs(drawList, min, max);
                    break;
                case "crest":
                    DrawCrest(drawList, min, max);
                    break;
                default:
                    // An ornament this version does not know is skipped, as an unknown token is.
                    break;
            }
        }
    }

    private void DrawRivets(ImDrawListPtr drawList, Vector2 min, Vector2 max, Corners corners)
    {
        var inset = Px(7f);
        var radius = Px(1.6f);
        var color = Style.Edge;

        // Rivets sit in the two square corners; the cut ones carry the facet instead.
        if (corners.TopRight <= 0f)
        {
            drawList.AddCircleFilled(new Vector2(max.X - inset, min.Y + inset), radius, color);
        }

        if (corners.BottomLeft <= 0f)
        {
            drawList.AddCircleFilled(new Vector2(min.X + inset, max.Y - inset), radius, color);
        }
    }

    private void DrawCrosshairs(ImDrawListPtr drawList, Vector2 min, Vector2 max)
    {
        // Registration marks of a technical drawing: a short cross just inside each corner.
        var inset = Px(6f);
        var arm = Px(4f);
        var line = Px(Style.LineWidth);
        var color = Style.House.Fill & 0x99FFFFFFu;
        Span<Vector2> points = [min + new Vector2(inset), new Vector2(max.X - inset, min.Y + inset), max - new Vector2(inset), new Vector2(min.X + inset, max.Y - inset)];
        foreach (var p in points)
        {
            drawList.AddLine(p - new Vector2(arm, 0f), p + new Vector2(arm, 0f), color, line);
            drawList.AddLine(p - new Vector2(0f, arm), p + new Vector2(0f, arm), color, line);
        }
    }

    private void DrawCrest(ImDrawListPtr drawList, Vector2 min, Vector2 max)
    {
        // A small crest in the house colour, centred on the top edge, with a thin line either side.
        var size = Px(9f);
        var center = new Vector2((min.X + max.X) * 0.5f, min.Y);
        var line = Px(Style.LineWidth);
        drawList.AddLine(center - new Vector2(Px(42f), 0f), center - new Vector2(size, 0f), Style.House.Fill, line);
        drawList.AddLine(center + new Vector2(size, 0f), center + new Vector2(Px(42f), 0f), Style.House.Fill, line);
        drawList.AddQuadFilled(center - new Vector2(0f, size * 0.7f), center + new Vector2(size * 0.7f, 0f), center + new Vector2(0f, size * 0.7f), center - new Vector2(size * 0.7f, 0f), Style.Card);
        Glyphs.Diamond(drawList, center - new Vector2(size * 0.5f), size, Style.House.Fill, filled: true, line);
    }

    private void DrawFacets(ImDrawListPtr drawList, Vector2 min, Vector2 max, Corners corners)
    {
        if (Style.Shape != ShapeKind.Cut)
        {
            return;
        }

        // A second, finer cut line inside each facet corner, in the house colour: light caught on
        // the bevel of a crystal.
        var offset = Px(4f);
        var line = Px(Style.LineWidth);
        var color = Style.House.Fill & 0x99FFFFFFu;
        var tl = corners.TopLeft;
        if (tl > offset)
        {
            drawList.AddLine(new Vector2(min.X + offset, min.Y + tl), new Vector2(min.X + tl, min.Y + offset), color, line);
        }

        var br = corners.BottomRight;
        if (br > offset)
        {
            drawList.AddLine(new Vector2(max.X - offset, max.Y - br), new Vector2(max.X - br, max.Y - offset), color, line);
        }
    }
}
